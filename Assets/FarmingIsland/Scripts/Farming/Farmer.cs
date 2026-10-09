using System.Collections;
using DG.Tweening;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(
        typeof(Animator),
        typeof(AudioSource),
        typeof(Inventory))]
    public class Farmer : MonoBehaviour
    {
        [Tooltip("Legacy movement speed used by silo workers.")]
        [SerializeField] private float moveSpeed = 3f;

        [Tooltip("Farmer's rotation speed in degrees per second.")]
        [SerializeField] private float turnSpeed = 360f;

        [Tooltip("References to the tools used by the farmer when working.")]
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
        private FarmerAppearance appearance;

        private FarmerData legacyData;
        private FarmWorkerHouse workerHouse;
        private Inventory inventory;
        private State currentState;

        private bool isMoving;
        private bool isWorking;
        private bool isWatering;

        public Inventory Inventory => inventory;

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || ActiveFarm == null) return;
            FarmWorkerStats stats = CurrentStats;
            ActiveFarm.DrawWorkAreas(
                transform, stats.PlantingRadius, stats.WateringRadius, stats.HarvestRadius);
        }
#endif

        private Farm ActiveFarm =>
            workerHouse != null
                ? workerHouse.Farm
                : legacyData?.Farm;

        private WaypointPath ActiveRoute =>
            workerHouse != null
                ? workerHouse.Route
                : legacyData?.Route;

        private int CarryCapacity =>
            workerHouse != null
                ? workerHouse.CarryCapacity
                : legacyData != null
                    ? PerkEffects.ApplyRoundedMultiplier(
                        legacyData.Capacity,
                        PerkEffects.GetMultiplier(
                            PerkEffectType.WorkerCarryCapacityMultiplier))
                    : PerkEffects.ApplyRoundedMultiplier(
                        30,
                        PerkEffects.GetMultiplier(
                            PerkEffectType.WorkerCarryCapacityMultiplier));

        private FarmWorkerStats CurrentStats =>
            workerHouse != null
                ? workerHouse.GetWorkerStats()
                : new FarmWorkerStats(
                    moveSpeed,
                    ActiveFarm != null ? ActiveFarm.PlantingRadius : 1.2f,
                    ActiveFarm != null ? ActiveFarm.WateringRadius : 1f,
                    1f,
                    ActiveFarm != null ? ActiveFarm.HarvestingRadius : 0.9f,
                    2,
                    4);

        private float CurrentMoveSpeed =>
            (isWorking
                ? CurrentStats.MoveSpeed * 0.5f
                : CurrentStats.MoveSpeed);

        private bool HasValidContext =>
            ActiveFarm != null
            && (workerHouse != null || legacyData != null);

        public void Initialize(FarmerData data)
        {
            legacyData = data;
            workerHouse = null;
            appearance?.ApplyForFarm(
                data?.Farm != null
                    ? GetStableTransformPath(data.Farm.transform)
                    : gameObject.name,
                FarmerAppearanceVariant.Automatic);
        }

        public void Initialize(FarmWorkerHouse house)
        {
            workerHouse = house;
            legacyData = null;
            appearance?.ApplyForFarm(
                house != null ? house.HouseId : gameObject.name,
                house != null
                    ? house.AppearanceVariant
                    : FarmerAppearanceVariant.Automatic,
                house != null ? house.CustomAppearance : null);
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            audioSource = GetComponent<AudioSource>();
            inventory = GetComponent<Inventory>();
            appearance = GetComponent<FarmerAppearance>();
        }

        private static string GetStableTransformPath(Transform target)
        {
            if (target == null) return string.Empty;

            string path = target.name;
            Transform parent = target.parent;
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }

            return path;
        }

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(Random.Range(0.5f, 2.5f));

            while (isActiveAndEnabled)
            {
                if (!HasValidContext)
                {
                    yield return new WaitForSeconds(0.5f);
                    continue;
                }

                yield return UpdateState();
            }
        }

        private void OnDestroy()
        {
            DOTween.Kill(animator);
        }

        private IEnumerator UpdateState()
        {
            switch (currentState)
            {
                case State.Idle:
                    if (workerHouse != null
                        && !workerHouse.HasStorageSpace
                        && inventory.SumItems() <= 0)
                    {
                        workerHouse.SetWorkerStatus(
                            FarmWorkerHouse.WorkerStatus.StorageFull);
                        yield return new WaitForSeconds(0.5f);
                        yield break;
                    }

                    SetStatus(FarmWorkerHouse.WorkerStatus.GoingToFarm);
                    yield return TravelToFarm();
                    currentState = State.AtFarm;
                    break;

                case State.AtFarm:
                    SetStatus(FarmWorkerHouse.WorkerStatus.Working);
                    yield return Work();
                    currentState = State.FullBag;
                    break;

                case State.FullBag:
                    SetStatus(FarmWorkerHouse.WorkerStatus.ReturningHome);
                    yield return TravelHome();
                    currentState = State.AtHome;
                    break;

                case State.AtHome:
                    yield return Deposit();
                    currentState = State.Idle;
                    SetStatus(FarmWorkerHouse.WorkerStatus.Idle);
                    break;
            }
        }

        private IEnumerator TravelToFarm()
        {
            if (ActiveRoute != null && ActiveRoute.IsValid)
            {
                yield return MoveAlongRoute(
                    0,
                    ActiveRoute.Count - 1,
                    1);
                yield break;
            }

            Vector3 destination =
                ActiveFarm != null
                    ? ActiveFarm.GetTargetSoilPosition()
                    : transform.position;
            yield return MoveTo(destination);
        }

        private IEnumerator TravelHome()
        {
            if (ActiveRoute != null && ActiveRoute.IsValid)
            {
                yield return MoveAlongRoute(
                    ActiveRoute.Count - 1,
                    0,
                    -1);
                yield break;
            }

            Vector3 destination =
                workerHouse != null
                    ? workerHouse.GetHomePosition()
                    : legacyData != null
                        ? legacyData.SiloIslandPosition
                        : transform.position;
            yield return MoveTo(destination);
        }

        private IEnumerator MoveAlongRoute(
            int startIndex,
            int endIndex,
            int step)
        {
            if (step == 0) yield break;

            for (int i = startIndex; ; i += step)
            {
                yield return MoveTo(
                    ActiveRoute.GetPoint(i),
                    useHeight: true);

                if (i == endIndex) break;
            }
        }

        private IEnumerator Move(Vector3 destination)
        {
            isMoving = true;
            yield return MoveTo(
                destination,
                () => inventory.SumItems() >= CarryCapacity);
            isMoving = false;
        }

        private IEnumerator MoveTo(
            Vector3 destination,
            System.Func<bool> stopCondition = null,
            bool useHeight = false)
        {
            animator.SetBool("IsMoving", true);

            if (!useHeight)
                destination.y = transform.position.y;

            while (GetMoveDelta(destination, useHeight).sqrMagnitude
                   > 0.01f)
            {
                if (stopCondition != null && stopCondition())
                    break;

                Vector3 direction =
                    GetMoveDelta(destination, false);

                if (direction.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRotation =
                        Quaternion.LookRotation(direction);
                    transform.rotation =
                        Quaternion.RotateTowards(
                            transform.rotation,
                            targetRotation,
                            turnSpeed * Time.deltaTime);
                    transform.position =
                        Vector3.MoveTowards(
                            transform.position,
                            destination,
                            CurrentMoveSpeed * Time.deltaTime);
                }

                yield return null;
            }

            animator.SetBool("IsMoving", false);
        }

        private Vector3 GetMoveDelta(
            Vector3 destination,
            bool useHeight)
        {
            Vector3 delta = destination - transform.position;
            return useHeight ? delta : delta.Flatten();
        }

        private IEnumerator Work()
        {
            SetWorking(true);

            while (inventory.SumItems() < CarryCapacity)
            {
                Farm activeFarm = ActiveFarm;
                if (activeFarm == null || !activeFarm.IsReady)
                {
                    yield return new WaitForSeconds(0.25f);
                    continue;
                }

                if (workerHouse != null
                    && !workerHouse.HasStorageSpace
                    && inventory.SumItems() <= 0)
                {
                    break;
                }

                Farm.State farmState = activeFarm.GetState();

                for (int i = 0; i < farmTools.Length; i++)
                    farmTools[i].SetActive(i == (int)farmState);

                animator.SetInteger("FarmState", (int)farmState);

                if (!isMoving)
                {
                    Vector3 targetPos =
                        activeFarm.GetTargetSoilPosition();

                    if (Vector3.Distance(
                            transform.position,
                            targetPos) < 0.5f)
                    {
                        targetPos = activeFarm.transform.position;
                    }

                    StartCoroutine(Move(targetPos));
                }

                if (farmState == Farm.State.Planted
                    && !isWatering)
                {
                    StartCoroutine(WaterPlants());
                }

                yield return null;
            }

            foreach (GameObject tool in farmTools)
                tool.SetActive(false);

            animator.SetInteger("FarmState", -1);
            SetWorking(false);
        }

        private void SetWorking(bool working)
        {
            isWorking = working;

            animator.speed =
                working ? CurrentStats.WorkSpeed : 1f;
            animator.SetFloat("Speed", working ? 0f : 1f);

            float startValue = animator.GetLayerWeight(1);
            float endValue = working ? 1f : 0f;
            DOVirtual.Float(
                startValue,
                endValue,
                0.5f,
                value => animator.SetLayerWeight(1, value))
                .SetTarget(animator);
        }

        private IEnumerator Deposit()
        {
            Farm activeFarm = ActiveFarm;
            if (activeFarm == null) yield break;

            string itemId = activeFarm.CropData.ItemId;
            SetStatus(FarmWorkerHouse.WorkerStatus.Depositing);

            while (inventory.CountItem(itemId) > 0)
            {
                if (workerHouse != null)
                {
                    int carriedAmount =
                        inventory.CountItem(itemId);
                    int accepted =
                        workerHouse.DepositCrop(
                            itemId,
                            carriedAmount);

                    if (accepted > 0)
                    {
                        inventory.SubtractItem(itemId, accepted);
                        yield return new WaitForSeconds(0.08f);
                        continue;
                    }

                    SetStatus(
                        FarmWorkerHouse.WorkerStatus.StorageFull);
                    yield return new WaitForSeconds(0.5f);
                    continue;
                }

                if (legacyData != null
                    && legacyData.Silo != null
                    && legacyData.Silo.DepositCrop(itemId))
                {
                    inventory.SubtractItem(itemId);
                    yield return new WaitForSeconds(0.02f);
                    continue;
                }

                yield return new WaitForSeconds(0.5f);
            }
        }

        public void OnStep()
        {
        }

        public void OnPlant(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight < 0.5f)
                return;

            Farm activeFarm = ActiveFarm;
            if (activeFarm == null) return;

            seedsParticle?.Play();
            if (seedSound != null)
                audioSource.PlayOneShot(seedSound);

            activeFarm.PlantSeeds(
                transform,
                CurrentStats.PlantingRadius);
        }

        private IEnumerator WaterPlants()
        {
            isWatering = true;
            waterParticle?.Play();
            audioSource.loop = true;
            audioSource.clip = waterSound;
            if (waterSound != null)
                audioSource.Play();

            Farm activeFarm = ActiveFarm;
            while (activeFarm != null
                   && activeFarm.GetState() == Farm.State.Planted
                   && inventory.SumItems() < CarryCapacity)
            {
                activeFarm.WaterPlants(
                    transform,
                    CurrentStats.WateringRadius);
                yield return new WaitForSeconds(
                    0.5f
                    / Mathf.Max(0.1f, CurrentStats.WorkSpeed));
            }

            isWatering = false;
            waterParticle?.Stop();
            audioSource.Stop();
            audioSource.clip = null;
            audioSource.loop = false;
        }

        public void OnHarvest(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight < 0.5f)
                return;

            Farm activeFarm = ActiveFarm;
            if (activeFarm == null) return;

            if (activeFarm.HarvestPlants(
                    transform,
                    CurrentStats.HarvestRadius) > 0)
            {
                leavesParticle?.Play();
                if (scytheSound != null)
                    audioSource.PlayOneShot(scytheSound);
            }
        }

        public int RollHarvestAmount()
        {
            FarmWorkerStats stats = CurrentStats;
            return Random.Range(
                stats.MinHarvestYield,
                stats.MaxHarvestYield + 1);
        }

        private void SetStatus(
            FarmWorkerHouse.WorkerStatus status)
        {
            workerHouse?.SetWorkerStatus(status);
        }

        private enum State
        {
            Idle,
            AtFarm,
            FullBag,
            AtHome
        }
    }
}
