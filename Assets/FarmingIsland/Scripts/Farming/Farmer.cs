using System.Collections;
using UnityEngine;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Animator), typeof(AudioSource))]
    public class Farmer : MonoBehaviour
    {
        [Tooltip("Farmer's movement speed in units per second.")]
        [SerializeField] private float moveSpeed = 3f;

        [Tooltip("Farmer's rotation speed in degrees per second.")]
        [SerializeField] private float turnSpeed = 360f;

        [Tooltip("References to the tools used by the farmer when working (e.g., seed bag, watering can, scythe).")]
        [SerializeField] private GameObject[] farmTools;

        [Header("VFX and SFX")]
        [SerializeField] private ParticleSystem seedsParticle;
        [SerializeField] private ParticleSystem waterParticle;
        [SerializeField] private ParticleSystem leavesParticle;
        [SerializeField] private AudioClip seedSound;
        [SerializeField] private AudioClip waterSound;
        [SerializeField] private AudioClip scytheSound;

        private Animator animator;
        private AudioSource audioSource;

        private FarmerData data;
        private Inventory inventory;
        private State currentState;

        private bool isMoving;
        private bool isWorking;
        private bool isWatering;

        public void Initialize(FarmerData data) => this.data = data;

        void Awake()
        {
            animator = GetComponent<Animator>();
            audioSource = GetComponent<AudioSource>();
            inventory = GetComponent<Inventory>();
        }

        IEnumerator Start()
        {
            // Start state update after a random delay
            yield return new WaitForSeconds(Random.Range(0.5f, 2.5f));
            StartCoroutine(UpdateState());
        }

        IEnumerator UpdateState()
        {
            // State machine to handle the farmer's behavior
            switch (currentState)
            {
                case State.Idle:
                    yield return TravelToFarm();
                    currentState = State.AtFarm;
                    break;

                case State.AtFarm:
                    yield return Work();
                    currentState = State.FullBag;
                    break;

                case State.FullBag:
                    yield return TravelToSilo();
                    currentState = State.AtSilo;
                    break;

                case State.AtSilo:
                    yield return Deposit();
                    currentState = State.Idle;
                    break;

                default:
                    break;
            }

            // Recursively call to continue updating states
            StartCoroutine(UpdateState());
        }

        IEnumerator TravelToFarm()
        {
            if (data.Route != null && data.Route.IsValid)
            {
                yield return MoveAlongRoute(0, data.Route.Count - 1, 1);
                yield break;
            }

            yield return MoveTo(data.FarmIslandPosition);
        }

        IEnumerator TravelToSilo()
        {
            if (data.Route != null && data.Route.IsValid)
            {
                yield return MoveAlongRoute(data.Route.Count - 1, 0, -1);
                yield break;
            }

            yield return MoveTo(data.SiloIslandPosition);
        }

        IEnumerator MoveAlongRoute(int startIndex, int endIndex, int step)
        {
            if (step == 0) yield break;

            for (int i = startIndex; ; i += step)
            {
                yield return MoveTo(data.Route.GetPoint(i), useHeight: true);

                if (i == endIndex) break;
            }
        }

        // Handle movement within the farm area
        IEnumerator Move(Vector3 destination)
        {
            isMoving = true;
            yield return MoveTo(destination, () => currentState == State.FullBag);
            isMoving = false;
        }

        private IEnumerator MoveTo(Vector3 destination, System.Func<bool> stopCondition = null, bool useHeight = false)
        {
            animator.SetBool("IsMoving", true);

            if (!useHeight)
                destination.y = transform.position.y;

            while (GetMoveDelta(destination, useHeight).sqrMagnitude > 0.01f)
            {
                if (stopCondition != null && stopCondition()) break;

                Vector3 direction = GetMoveDelta(destination, false);

                if (direction.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(direction);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
                    transform.position = Vector3.MoveTowards(transform.position, destination, CurrentMoveSpeed * Time.deltaTime);
                }

                yield return null;
            }

            animator.SetBool("IsMoving", false);
        }

        private Vector3 GetMoveDelta(Vector3 destination, bool useHeight)
        {
            Vector3 delta = destination - transform.position;
            return useHeight ? delta : delta.Flatten();
        }

        IEnumerator Work()
        {
            SetWorking(true);

            // Continue working until the inventory is full
            while (inventory.SumItems() < data.Capacity)
            {
                var farmState = data.Farm.GetState();

                // Activate the correct farm tool based on the farm state
                for (int i = 0; i < farmTools.Length; i++)
                {
                    farmTools[i].SetActive(i == (int)farmState);
                }

                animator.SetInteger("FarmState", (int)farmState);

                if (!isMoving)
                {
                    Vector3 targetPos = data.Farm.GetTargetSoilPosition();

                    // Adjust target position if it's too close
                    if (Vector3.Distance(transform.position, targetPos) < 0.5f)
                        targetPos = data.Farm.transform.position;

                    StartCoroutine(Move(targetPos));
                }

                // Start watering plants if the farm is in the planted state
                if (farmState == Farm.State.Planted && !isWatering)
                {
                    StartCoroutine(WaterPlants());
                }

                yield return null;
            }

            // Deactivate tools and reset animations after work is done
            foreach (var tool in farmTools) tool.SetActive(false);
            animator.SetInteger("FarmState", -1);
            SetWorking(false);
        }

        void SetWorking(bool working)
        {
            isWorking = working;

            animator.SetFloat("Speed", isWorking ? 0f : 1f);

            // Smooth transition for layer weights in animation
            float startValue = animator.GetLayerWeight(1);
            float endValue = isWorking ? 1f : 0f;
            DOVirtual.Float(startValue, endValue, 0.5f, value => animator.SetLayerWeight(1, value));
        }

        IEnumerator Deposit()
        {
            string itemId = data.Farm.CropData.ItemId;
            float timer = 0f;
            float deltaTime = 0.02f;
            float spawnTime = 0.05f;

            FullMessage fullMessage = null;

            // Continue depositing until inventory is empty
            while (inventory.SumItems() > 0)
            {
                timer += deltaTime;

                if (data.Silo.DepositCrop(itemId))
                {
                    inventory.SubtractItem(itemId);

                    if (timer >= spawnTime)
                    {
                        AnimateCrop();
                        timer = 0f;
                    }

                    if (fullMessage != null) Destroy(fullMessage.gameObject);
                }
                else if (fullMessage == null)
                {
                    // Display message when silo is full
                    Vector3 displayPosition = transform.TransformPoint(Vector3.up * 2.5f);
                    fullMessage = UIManager.Instance.DisplayFullMessage(displayPosition);
                }

                yield return new WaitForSeconds(deltaTime);
            }
        }

        void AnimateCrop()
        {
            var crop = PoolManager.Instance.SpawnObject(data.Farm.CropData.Drop.name).transform;
            crop.position = transform.TransformPoint(Vector3.up * 2f);

            var randomPos = transform.position + Random.insideUnitSphere.Flatten();

            crop.DOJump(randomPos, 2f, 1, 0.5f)
                .SetEase(Ease.InQuad)
                .OnComplete(() =>
                {
                    crop.DOJump(crop.position, 1f, 1, 0.5f)
                        .SetEase(Ease.OutBounce)
                        .OnComplete(() =>
                        {
                            PoolManager.Instance.ReturnObject(crop.gameObject);
                        });
                });
        }

        // Event handler for footstep sounds or effects (not used here)
        public void OnStep() { }

        // Event handler for planting seeds
        public void OnPlant(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight < 0.5f) return;

            if (data.Farm != null)
            {
                seedsParticle.Play();
                audioSource.PlayOneShot(seedSound);
                data.Farm.PlantSeeds(transform);
            }
        }

        private IEnumerator WaterPlants()
        {
            isWatering = true;
            waterParticle.Play();
            audioSource.loop = true;
            audioSource.clip = waterSound;
            audioSource.Play();

            // Watering loop until the farm state changes
            while (data.Farm.GetState() == Farm.State.Planted)
            {
                data.Farm.WaterPlants(transform);
                yield return new WaitForSeconds(0.5f);
            }

            isWatering = false;
            waterParticle.Stop();
            audioSource.Stop();
            audioSource.clip = null;
            audioSource.loop = false;
        }

        // Event handler for harvesting crops
        public void OnHarvest(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight < 0.5f) return;

            if (data.Farm.HarvestPlants(transform) > 0)
            {
                leavesParticle.Play();
                audioSource.PlayOneShot(scytheSound);
            }
        }

        // Enumeration for different farmer states
        public enum State
        {
            Idle,
            AtFarm,
            FullBag,
            AtSilo
        }

        private float CurrentMoveSpeed => isWorking ? moveSpeed / 2f : moveSpeed;
    }
}
