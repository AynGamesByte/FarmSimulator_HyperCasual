using System.Collections;
using UnityEngine;
using Cinemachine;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(SphereCollider), typeof(CapsuleCollider))]
    public class FruitTree : MonoBehaviour, IProp, IQuestContentSource
    {
        [Tooltip("The type of fruit item this tree produces.")]
        [SerializeField] private ItemData fruitItem;

        [Tooltip("The minimum shake intensity required to start shaking the tree.")]
        [SerializeField] private float shakeThreshold = 0.3f;

        [Tooltip("The total amount of shaking required to collect the fruits.")]
        [SerializeField] private float shakeRequired = 50f;

        [Tooltip("The time it takes for the fruits to regrow after collection.")]
        [SerializeField] private float regrowTime = 10f;

        [Tooltip("The target position for the camera when focusing on this tree.")]
        [SerializeField] private Transform cameraTarget;

        [Header("Interaction")]
        [SerializeField] private Transform interactionPoint;

        [Tooltip("The transforms representing each fruit on the tree.")]
        [SerializeField] private Transform[] fruits;

        [Header("Animation Settings")]
        [Tooltip("Duration of the tree shaking animation.")]
        [SerializeField] private float duration = 0.3f;

        [Tooltip("Strength of the shake during the tree shaking animation.")]
        [SerializeField] private float strength = 10f;

        [Tooltip("Vibrato factor for the shake animation.")]
        [SerializeField] private int vibrato = 15;

        [Tooltip("Randomness factor for the shake animation.")]
        [SerializeField] private float randomness = 45f;

        [Tooltip("Whether the shake animation should fade out gradually.")]
        [SerializeField] private bool fadeOut = true;

        [Header("Special Effects")]
        [Tooltip("Particle effect to simulate leaves falling when the tree shakes.")]
        [SerializeField] private ParticleSystem leavesParticle;

        [Tooltip("Sound effect played when the tree rustles.")]
        [SerializeField] private AudioClip rustleSound;

        [Tooltip("Sound effect played when fruits bounce after falling.")]
        [SerializeField] private AudioClip bouncingSound;

        [Header("IK Targets")]
        [Tooltip("Distance from the player to the hand grip plane while shaking, in player-local units.")]
        [SerializeField, Min(0.1f)] private float gripReach = 0.35f;

        [Tooltip("Parent transform for hand targets, used for player IK when shaking the tree.")]
        [SerializeField] private Transform handTargetsParent;

        [Tooltip("Target transform for the left hand IK.")]
        [SerializeField] private Transform leftHandTarget;

        [Tooltip("Target transform for the right hand IK.")]
        [SerializeField] private Transform rightHandTarget;

        public Location Location => Location.Fruit;

        private SphereCollider treeTrigger;
        private CapsuleCollider treeCollider;
        private CinemachineVirtualCamera virtualCamera;
        private bool lastCollectionEmptiedTree;
        private float shakeAmount;
        private PlayerController nearbyPlayer;

        void Awake()
        {
            // Cache the tree's colliders and set up the trigger.
            treeTrigger = GetComponent<SphereCollider>();
            treeCollider = GetComponent<CapsuleCollider>();
            treeTrigger.isTrigger = true;

            // Create the virtual camera that focuses on this tree.
            CreateVirtualCamera();

            // Set the tree's initial scale to zero for animation.
            transform.localScale = Vector3.zero;

            // Set the tree's layer to obstacle for navigation system.
            gameObject.layer = LayerMask.NameToLayer("Obstacle");
        }

        void OnTriggerEnter(Collider other)
        {
            // Check if the player has entered the trigger area.
            if (other.CompareTag("Player"))
            {
                nearbyPlayer = other.GetComponent<PlayerController>();
                RefreshInteraction();
            }
        }

        void OnTriggerExit(Collider other)
        {
            // Reset shake amount and hide the action button when the player leaves the trigger area.
            if (other.CompareTag("Player"))
            {
                shakeAmount = 0f;
                nearbyPlayer = null;
                PlayerInteraction.Unregister(this);
            }
        }

        private void OnDisable()
        {
            nearbyPlayer = null;
            PlayerInteraction.Unregister(this);
        }

        void IProp.Animate(bool instant, System.Action onFinished)
        {
            if (instant)
            {
                transform.localScale = Vector3.one;
                onFinished?.Invoke();
            }
            else
            {
                transform.DOScale(Vector3.one, 1f)
                    .SetEase(Ease.OutBounce)
                    .OnComplete(() => onFinished?.Invoke());
            }
        }

        void CreateVirtualCamera()
        {
            var vCamObj = new GameObject("Fruit Tree vCam");
            vCamObj.SetActive(false);
            vCamObj.transform.SetParent(transform.parent, false);

            virtualCamera = vCamObj.AddComponent<CinemachineVirtualCamera>();
            virtualCamera.gameObject.SetActive(false);
            virtualCamera.m_Lens.FieldOfView = 60;
            virtualCamera.m_Lens.FarClipPlane = 500;
        }

        IEnumerator ShakeTree(PlayerController player)
        {
            // The activity trigger is much wider than the trunk. Always approach
            // from the player's side before enabling the shaking pose or hand IK.
            Vector3 trunkCenter = transform.TransformPoint(treeCollider.center);
            trunkCenter.y = player.transform.position.y;
            Vector3 direction = Vector3.ProjectOnPlane(
                trunkCenter - player.transform.position, Vector3.up);
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up);
            direction.Normalize();
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            Vector3 treeScale = transform.lossyScale;
            float trunkRadius = treeCollider.radius
                * Mathf.Max(Mathf.Abs(treeScale.x), Mathf.Abs(treeScale.z));
            var playerCollider = player.GetComponent<CharacterController>();
            Vector3 playerScale = player.transform.lossyScale;
            float playerRadius = playerCollider.radius
                * Mathf.Max(Mathf.Abs(playerScale.x), Mathf.Abs(playerScale.z));
            Vector3 releasePosition = trunkCenter - direction
                * (trunkRadius + playerRadius + playerCollider.skinWidth + 0.02f);
            // The movement capsule is wider than the character's torso. The tree
            // collider is disabled during the grip, so stand at actual hand reach.
            float gripDepth = GetGripOffset(trunkRadius);
            Vector3 destination = trunkCenter - direction
                * (gripDepth + gripReach * Mathf.Abs(playerScale.z));

            // Disable the tree's colliders to prevent interactions during the shaking process.
            PlayerInteraction.Unregister(this);
            treeTrigger.enabled = false;
            treeCollider.enabled = false;

            // Release the virtual joystick controls.
            UIManager.Instance.ReleaseJoystick();
            UIManager.Instance.ToggleHUD(false);

            // Walk into reach, retaining collision with the rest of the island.
            player.IsControllable = false;
            yield return player.SetDestination(destination, 0.02f);
            if (Vector3.ProjectOnPlane(player.transform.position - destination, Vector3.up).sqrMagnitude > 0.01f)
            {
                // A blocked approach must not start a remote grab.
                player.IsControllable = true;
                UIManager.Instance.ToggleHUD(true);
                virtualCamera.gameObject.SetActive(false);
                treeCollider.enabled = true;
                treeTrigger.enabled = true;
                nearbyPlayer = player;
                RefreshInteraction();
                yield break;
            }

            // Smoothly rotate the player towards the tree.
            yield return player.transform.DORotateQuaternion(lookRotation, 0.3f).WaitForCompletion();

            // Keep the grip attached to the trunk, including while it shakes.
            // Retain the authored hand heights and rotations, but place the wrists
            // around the near side of the trunk instead of relative to the player.
            trunkCenter.y = player.transform.position.y;
            handTargetsParent.SetPositionAndRotation(trunkCenter, lookRotation);
            PositionHandOnTrunk(leftHandTarget, -1f, trunkRadius);
            PositionHandOnTrunk(rightHandTarget, 1f, trunkRadius);
            player.SetAnimatorBool("IsShaking", true);
            player.SetIK(leftHandTarget, rightHandTarget, 1f);

            // Display the progress bar UI for shaking the tree.
            ProgressBar progressBar = UIManager.Instance.ProgressBar;
            if (progressBar != null)
                progressBar.SetTreeShakeVisible(true);

            // Continue shaking until the required shake amount is reached.
            bool mobileControls = GameplayInput.UsesMobileControls;
            while (shakeAmount < shakeRequired)
            {
                if (Time.deltaTime <= 0f)
                {
                    yield return null;
                    continue;
                }

                // Get the intensity of the player's joystick shaking.
                float shakeIntensity = UIManager.Instance.GetJoystickShakeIntensity();

                // Mouse delta can be arbitrarily large; cap progress per second.
                // Mobile joystick deltas are normalized and need a lower threshold.
                float threshold = mobileControls
                    ? 0.04f
                    : shakeThreshold;
                if (shakeIntensity > threshold)
                {
                    float inputAmount = mobileControls
                        ? shakeIntensity * 2f
                        : shakeIntensity;
                    shakeAmount += Mathf.Min(
                        inputAmount,
                        shakeRequired * 0.25f * Time.deltaTime)
                        * 1.5f
                        * PerkEffects.GetMultiplier(
                            PerkEffectType.FruitShakeSpeedMultiplier);

                    // Update the progress bar display based on the current shake progress.
                    if (progressBar != null)
                        progressBar.UpdateDisplay(shakeAmount / shakeRequired);

                    // Ensure the tree is not already in the process of shaking before triggering another shake animation.
                    if (!DOTween.IsTweening(transform))
                    {
                        // Perform the shake animation, spawn leaf particles, and play a rustling sound.
                        transform.DOShakeRotation(duration, strength, vibrato, randomness, fadeOut);
                        Instantiate(leavesParticle, transform.position, Quaternion.identity);
                        AudioManager.Instance.PlaySFX(rustleSound);
                        Vibration.Vibrate();
                    }
                }

                // Wait until the next frame before repeating the loop.
                yield return null;
            }

            // Reset shake amount and hide the progress bar once shaking is complete.
            shakeAmount = 0f;
            if (progressBar != null)
                progressBar.SetTreeShakeVisible(false);

            // Re-enable the HUD and quit the shaking animation.
            UIManager.Instance.ToggleHUD(true);
            player.SetAnimatorBool("IsShaking", false);
            player.SetIK(null, null, 0f);

            // Collect the fruits directly without spawning physical drop prefabs.
            yield return CollectFruits(player);

            // Leave room for the movement capsule before restoring trunk collision.
            yield return player.SetDestination(releasePosition, 0.02f);

            // Re-enable player control and deactivate the virtual camera.
            player.IsControllable = true;
            virtualCamera.gameObject.SetActive(false);

            // Re-enable the tree's colliders.
            treeCollider.enabled = true;

            if (lastCollectionEmptiedTree)
            {
                // Regrowth starts once the tree has been fully emptied. A
                // partial harvest leaves the remaining fruit collectable.
                StartCoroutine(Regrow());
            }
            else
            {
                treeTrigger.enabled = true;
                nearbyPlayer = player;
                RefreshInteraction();
            }
        }

        private void RefreshInteraction()
        {
            if (nearbyPlayer == null
                || fruitItem == null
                || GetActiveFruitCount() <= 0)
            {
                PlayerInteraction.Unregister(this);
                return;
            }

            PlayerInteraction.Register(
                this,
                nearbyPlayer,
                interactionPoint != null ? interactionPoint : cameraTarget,
                GetInteractionLabel,
                StartShaking);
        }

        private string GetInteractionLabel()
        {
            if (fruitItem == null)
            {
                return LocalizationManager.Tr(
                    "ui.interaction.shake",
                    "Трясти");
            }

            return LocalizationManager.TrFormat(
                "ui.interaction.shake_resource",
                fruitItem.DisplayName);
        }

        private void StartShaking()
        {
            PlayerController player = nearbyPlayer;
            int fruitCount = GetActiveFruitCount();
            if (player == null || fruitCount <= 0)
            {
                PlayerInteraction.Unregister(this);
                return;
            }

            if (player.Inventory.GetAddableAmount(
                    fruitItem.ItemId,
                    fruitCount) <= 0)
            {
                UIManager.Instance?.ShowInventoryFullMessage();
                PlayerInteraction.Resume(this);
                return;
            }

            // Awake may run while the island is collapsed for its unlock animation.
            // Read the authored camera target only now, once the island has its actual pose.
            virtualCamera.transform.SetPositionAndRotation(cameraTarget.position, cameraTarget.rotation);
            virtualCamera.gameObject.SetActive(true);
            StartCoroutine(ShakeTree(player));
        }

        private void PositionHandOnTrunk(Transform target, float side, float trunkRadius)
        {
            // Wrists sit on the near quarters of the trunk, with room for the palm.
            float offset = GetGripOffset(trunkRadius);
            Vector3 position = handTargetsParent.position
                + handTargetsParent.right * (side * offset)
                - handTargetsParent.forward * offset;
            position.y = target.position.y;
            target.position = position;
        }

        private static float GetGripOffset(float trunkRadius)
        {
            const float palmOffset = 0.03f;
            return (trunkRadius + palmOffset) * Mathf.Sqrt(0.5f);
        }

        IEnumerator CollectFruits(PlayerController player)
        {
            lastCollectionEmptiedTree = false;
            int fruitCount = GetActiveFruitCount();
            if (fruitCount <= 0)
                yield break;

            int collectedCount = player.Inventory.AddItemUpTo(
                fruitItem.ItemId,
                fruitCount);
            if (collectedCount <= 0)
            {
                UIManager.Instance?.ShowInventoryFullMessage();
                yield break;
            }

            QuestEvents.ReportPlayerItemProgress(
                QuestType.CollectItem,
                fruitItem.ItemId,
                collectedCount);

            int fruitToHide = collectedCount;
            foreach (Transform fruit in fruits)
            {
                if (fruit != null
                    && fruit.gameObject.activeSelf
                    && fruitToHide > 0)
                {
                    fruit.gameObject.SetActive(false);
                    fruitToHide--;
                }
            }

            lastCollectionEmptiedTree = GetActiveFruitCount() == 0;
            if (collectedCount < fruitCount)
                UIManager.Instance?.ShowInventoryFullMessage();

            UIManager.Instance?.ShowHarvestPopup(
                fruitItem,
                collectedCount,
                transform.position + Vector3.up * 2f);
            AudioManager.Instance?.PlaySFX(AudioID.Pop);
            yield return null;
        }

        private int GetActiveFruitCount()
        {
            if (fruits == null)
                return 0;

            int count = 0;
            for (int i = 0; i < fruits.Length; i++)
            {
                if (fruits[i] != null
                    && fruits[i].gameObject.activeSelf)
                {
                    count++;
                }
            }

            return count;
        }

        IEnumerator Regrow()
        {
            if (fruits == null || fruits.Length == 0)
            {
                treeTrigger.enabled = true;
                yield break;
            }

            float regrowthSpeed = PerkEffects.GetMultiplier(
                PerkEffectType.FruitRegrowthSpeedMultiplier);
            float fruitRegrowDelay = regrowTime / fruits.Length / regrowthSpeed;
            foreach (Transform fruit in fruits)
            {
                yield return new WaitForSeconds(fruitRegrowDelay);
                if (fruit != null)
                    fruit.gameObject.SetActive(true);
            }

            treeTrigger.enabled = true;
        }

        public bool TryCreateQuestStep(out QuestStep questStep)
        {
            int targetAmount = fruits != null && fruits.Length > 0 ? fruits.Length : 3;
            questStep = QuestStep.CreateCollectItem(fruitItem, targetAmount, 150);
            return questStep != null;
        }
    }
}
