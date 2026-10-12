using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(AudioSource))]
    [RequireComponent(typeof(Inventory))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField, Tooltip("Speed at which the player moves (units per second)")]
        private float moveSpeed = 3.5f;

        [SerializeField, Tooltip("Speed at which the player turns (degrees per second)")]
        private float turnSpeed = 360f;

        [Header("Jump & Swimming")]
        [SerializeField, Tooltip("Maximum height of a jump in world units.")]
        private float jumpHeight = 1.25f;

        [SerializeField, Min(0.01f), Tooltip("Upward burst height above the purchased island surface, in world units. At least Jump Height.")]
        private float islandEmergenceHeight = 2.6f;

        [SerializeField, Tooltip("Movement speed while swimming.")]
        private float swimSpeed = 2.8f;

        [SerializeField, Tooltip("Name of the scene object whose collider represents the water surface.")]
        private string waterObjectName = "Water";

        [SerializeField, Tooltip("How far below the water surface the character model is displayed while swimming.")]
        private float swimmingVisualOffset = -0.65f;

        [SerializeField, Tooltip("Local X tilt applied to the character model while swimming.")]
        private float swimmingVisualTilt = -35f;

        [SerializeField, Tooltip("How quickly the character model blends between its walking and swimming heights.")]
        private float swimmingVisualBlendSpeed = 8f;

        [SerializeField, Tooltip("Footstep sounds for walking on islands")]
        private AudioClip[] islandFootsteps;

        [SerializeField, Tooltip("Footstep sounds for walking on bridges")]
        private AudioClip[] bridgeFootsteps;

        [SerializeField, Tooltip("Array of farm tool GameObjects used when working")]
        private GameObject[] farmTools;

        [SerializeField, Tooltip("Axe GameObject used when gathering wood.")]
        private GameObject axeTool;

        [SerializeField, Tooltip("Pickaxe GameObject used when gathering stone.")]
        private GameObject pickaxeTool;

        [SerializeField, Tooltip("How long one click keeps the farming action active so animation events can fire once.")]
        private float minimumFarmActionSeconds = 0.45f;

        [SerializeField, Tooltip("Delay between watering ticks while the mouse button is held.")]
        private float wateringTickSeconds = 0.5f;

        [SerializeField, Tooltip("Fishing rod GameObject for fishing mini game")]
        private GameObject fishingRod;

        [SerializeField, Tooltip("Visual mesh variants matched to each tool's original mesh. Attachment transforms and materials are preserved.")]
        private SpecialGoodsToolAppearance.MeshVariants[] toolMeshVariants;

        [Header("Visual & Sound Effects")]
        [SerializeField, Tooltip("Material for the player when fully visible")]
        private Material opaqueMaterial;

        [SerializeField, Tooltip("Material for the player when transparent")]
        private Material transparentMaterial;

        [SerializeField, Tooltip("Particle system for planting seeds")]
        private ParticleSystem seedsParticle;

        [SerializeField, Tooltip("Particle system for watering plants")]
        private ParticleSystem waterParticle;

        [SerializeField, Tooltip("Particle system for harvesting plants")]
        private ParticleSystem leavesParticle;

        [SerializeField, Tooltip("Sound played when planting seeds")]
        private AudioClip seedSound;

        [SerializeField, Tooltip("Sound played when watering plants")]
        private AudioClip waterSound;

        [SerializeField, Tooltip("Sound played when harvesting plants")]
        private AudioClip scytheSound;

        // Public Getters
        public bool IsWorking => isFarmActionActive || isResourceActionActive;
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || farm == null) return;
            farm.DrawWorkAreas(
                transform,
                farm.PlantingRadius * PerkEffects.GetMultiplier(PerkEffectType.PlayerPlantingRadiusMultiplier),
                ToolProgression.GetStats(ToolType.WateringCan).SafeRadius,
                ToolProgression.GetStats(ToolType.Scythe).SafeRadius);
        }
#endif
        public bool IsSwimming => isSwimming;
        internal bool IsShakingTree => animator != null && animator.GetBool("IsShaking");
        public bool IsControllable { get; set; } = true;
        public Inventory Inventory { get; private set; }
        public GameObject FishingRod => fishingRod;

        internal bool TryGetActionIcon(out MobileControlsUI.ActionKind icon)
        {
            icon = MobileControlsUI.ActionKind.Seed;
            if (!IsControllable) return false;
            if (farm != null && !isSwimming && controller.isGrounded
                && farm.CanPerformAction(transform))
            {
                icon = GetFarmActionKind(farm.GetState());
                return true;
            }
            return ResourceNode.TryGetAvailableAction(this, out icon);
        }

        internal bool TryGetActionHint(out MobileControlsUI.ActionKind icon)
        {
            if (farm != null && farm.isActiveAndEnabled && farm.IsReady)
            {
                icon = GetFarmActionKind(farm.GetState());
                return true;
            }

            if (ResourceNode.TryGetAvailableAction(this, out icon))
                return true;
            return ResourceNode.TryGetNearbyHintAction(this, out icon);
        }

        private static MobileControlsUI.ActionKind GetFarmActionKind(Farm.State state)
        {
            switch (state)
            {
                case Farm.State.Planted: return MobileControlsUI.ActionKind.WateringCan;
                case Farm.State.Grown: return MobileControlsUI.ActionKind.Scythe;
                default: return MobileControlsUI.ActionKind.Seed;
            }
        }

        // Component References
        private Animator animator;
        private CharacterController controller;
        private AudioSource audioSource;
        private AudioSource swimmingAudioSource;
        private int lastIslandFootstepIndex = -1;
        private int lastBridgeFootstepIndex = -1;
        private Renderer[] visualRenderers;
        private Material[][] visibleMaterials;
        private Transform visualRoot;
        private Vector3 visualRootDefaultLocalPosition;
        private Quaternion visualRootDefaultLocalRotation;
        private IPlayerMovementProvider movementProvider;
        private SpecialGoodsToolAppearance specialGoodsToolAppearance;
        private float specialGoodsMovementMultiplier = 1f;

        // Inverse Kinematics
        private float ik_weight;
        private Transform leftHandTarget;
        private Transform rightHandTarget;
        private Tween handIKTween;

        // Movement Variables
        private float speedFactor;
        private Vector3 movement;
        private Vector3 velocity;
        private bool isGrounded;
        private bool isSwimming;
        private bool hasDestination;
        private Collider waterCollider;
        private readonly RaycastHit[] surfaceProbeHits = new RaycastHit[8];
        private readonly List<Collider> islandEmergenceColliders = new List<Collider>();
        private LocomotionMode locomotionMode = LocomotionMode.Grounded;

        // The current farm instance that the player is standing near.
        private Farm farm;
        private bool isFarmActionActive;
        private bool isResourceActionActive;
        private bool hasResourceToolContext;
        private ToolType resourceToolContext;
        private bool isFarmActionHeld;
        private float farmActionCanStopTime;
        private Coroutine wateringRoutine;
        private Tween farmLayerTween;
        private float baseAnimatorSpeed = 1f;
        private System.Action resourceGatherImpactCallback;
        private bool resourceGatherImpactTriggered;

        const float gravityValue = -9.81f;
        private const float groundedVelocity = -2f;
        private const float waterEnterHeight = 0.15f;
        private const float waterExitHeight = 0.35f;
        private const float surfaceProbeHeight = 0.3f;
        private const float surfaceProbeDistance = 1.75f;

        private static readonly int jumpStateHash = Animator.StringToHash("Base Layer.Jump");
        private static readonly int swimmingStateHash = Animator.StringToHash("Base Layer.Swimming");
        private static readonly int idleStateHash = Animator.StringToHash("Base Layer.Idle");
        private static readonly int moveStateHash = Animator.StringToHash("Base Layer.Move");
        private static readonly int harvestingWorkStateHash =
            Animator.StringToHash("Work Layer.Harvesting");

        private enum LocomotionMode
        {
            Grounded,
            Jumping,
            Swimming
        }

        private void Awake()
        {
            // Cache the essential components
            animator = GetComponent<Animator>();
            baseAnimatorSpeed = animator != null ? animator.speed : 1f;
            controller = GetComponent<CharacterController>();
            audioSource = GetComponent<AudioSource>();
            Inventory = GetComponent<Inventory>();
            movementProvider = GetComponent<IPlayerMovementProvider>();
            CacheVisualRenderers();
            ResolveWaterCollider();
            SetGatherToolActive(ToolType.Axe, false);
            specialGoodsToolAppearance = new SpecialGoodsToolAppearance(toolMeshVariants);
            if (farmTools != null)
            {
                foreach (GameObject tool in farmTools)
                    specialGoodsToolAppearance.AddTool(tool);
            }
            specialGoodsToolAppearance.AddTool(axeTool);
            specialGoodsToolAppearance.AddTool(pickaxeTool);
            specialGoodsToolAppearance.AddTool(fishingRod);
        }

        private void OnEnable()
        {
            SpecialGoodsProgression.Changed += RefreshSpecialGoodsBonuses;
            RefreshSpecialGoodsBonuses();
        }

        private void Start()
        {
            // IslandManager may load the save after this player's Awake.
            RefreshSpecialGoodsBonuses();
        }

        private void RefreshSpecialGoodsBonuses()
        {
            specialGoodsMovementMultiplier = SpecialGoodsProgression.MovementSpeedMultiplier;
            specialGoodsToolAppearance?.Apply(SpecialGoodsProgression.ToolStyle);
        }

        private void OnDisable()
        {
            RestoreIslandEmergenceCollisions();
            SpecialGoodsProgression.Changed -= RefreshSpecialGoodsBonuses;
            handIKTween?.Kill();
            ik_weight = 0f;
            leftHandTarget = null;
            rightHandTarget = null;
            if (swimmingAudioSource != null)
                swimmingAudioSource.Stop();
        }

        private void Update()
        {
            if (SaveManager.Instance != null && !SaveManager.Instance.CanPlay) return;
            // Check if the player is grounded and reset vertical velocity if falling.
            isGrounded = controller.isGrounded;
            if (!isSwimming && isGrounded && velocity.y < 0f)
            {
                velocity.y = groundedVelocity;
            }

            UpdateSwimmingState();

            // Update movement input based on player control status
            if (IsControllable)
            {
                if (movementProvider != null)
                {
                    movement = movementProvider.GetMovement();
                }
                else
                {
                    movement.x = SimpleInput.GetAxis("Horizontal");
                    movement.z = SimpleInput.GetAxis("Vertical");
                    movement.Normalize(); // Normalize movement vector to ensure consistent speed
                }
            }
            else if (!hasDestination)
            {
                movement = Vector3.zero; // Disable movement if not controllable
            }

            HandleFarmActionInput();

            // Adjust movement speed factor based on working status
            speedFactor = Mathf.Lerp(speedFactor, IsWorking ? 0.5f : 1f, 0.1f);
            float currentMoveSpeed = isSwimming ? swimSpeed : moveSpeed;
            currentMoveSpeed *= PerkEffects.GetMultiplier(
                PerkEffectType.MovementSpeedMultiplier);
            currentMoveSpeed *= specialGoodsMovementMultiplier;
            controller.Move(movement * currentMoveSpeed * speedFactor * Time.deltaTime); // Move player based on input and speed factor

            // Rotate player towards movement direction
            if (movement != Vector3.zero)
            {
                var lookRotation = Quaternion.LookRotation(movement); // Calculate desired rotation
                transform.rotation = Quaternion.RotateTowards(transform.rotation, lookRotation, Time.deltaTime * turnSpeed); // Smoothly rotate towards target direction
            }

            bool jumpPressed = IsControllable && GameplayInput.JumpDown;

            if (isSwimming)
            {
                velocity.y = 0f;

                // The same jump button lets the player leave the water and climb onto an island.
                if (jumpPressed)
                {
                    SetSwimming(false);
                    velocity.y = CalculateJumpVelocity();
                    AudioManager.Instance?.PlaySFX(AudioID.Jump, waitForCooldown: false);
                }
            }
            else
            {
                if (jumpPressed && isGrounded && !IsWorking)
                {
                    velocity.y = CalculateJumpVelocity();
                    AudioManager.Instance?.PlaySFX(AudioID.Jump, waitForCooldown: false);
                }

                velocity.y += gravityValue * Time.deltaTime;
            }

            controller.Move(velocity * Time.deltaTime); // Move player with applied gravity

            isGrounded = controller.isGrounded;
            UpdateSwimmingState();
            UpdateSwimmingVisual();

            // Update animator parameters based on movement status
            UpdateLocomotionAnimator();
            UpdateSwimmingAudio();
        }

        public System.Action TryEmergeFromIsland(Bounds islandBounds, Collider[] islandColliders)
        {
            if (controller == null || !controller.enabled || !gameObject.activeInHierarchy)
                return null;

            Bounds playerBounds = controller.bounds;
            Vector3 closest = islandBounds.ClosestPoint(playerBounds.center);
            Vector2 horizontalOffset = new Vector2(
                closest.x - playerBounds.center.x, closest.z - playerBounds.center.z);
            float radius = Mathf.Max(playerBounds.extents.x, playerBounds.extents.z);
            if (horizontalOffset.sqrMagnitude > radius * radius
                || (!isSwimming && playerBounds.min.y > islandBounds.max.y + controller.skinWidth))
                return null;

            var ignoredColliders = new List<Collider>();
            foreach (Collider islandCollider in islandColliders)
            {
                if (islandCollider == null || islandCollider.isTrigger
                    || !islandCollider.enabled || !islandCollider.gameObject.activeInHierarchy
                    || islandCollider == controller || Physics.GetIgnoreCollision(controller, islandCollider))
                    continue;

                Physics.IgnoreCollision(controller, islandCollider, true);
                islandEmergenceColliders.Add(islandCollider);
                ignoredColliders.Add(islandCollider);
            }

            // Clear any depth below the future surface before applying a real jump impulse.
            // Keep facing and movement input; normal gravity provides the landing.
            float surfaceOffset = islandBounds.max.y + controller.skinWidth + 0.05f - playerBounds.min.y;
            if (surfaceOffset > 0f)
            {
                controller.Move(Vector3.up * surfaceOffset);
            }

            SetSwimming(false);
            StopFarmAction();
            isGrounded = false;
            velocity.y = Mathf.Sqrt(Mathf.Max(jumpHeight, islandEmergenceHeight) * -2f * gravityValue);
            UpdateLocomotionAnimator();

            return () =>
            {
                if (this == null) return;
                foreach (Collider islandCollider in ignoredColliders)
                {
                    if (islandEmergenceColliders.Remove(islandCollider)
                        && controller != null && islandCollider != null)
                        Physics.IgnoreCollision(controller, islandCollider, false);
                }
                ignoredColliders.Clear();
            };
        }

        private void RestoreIslandEmergenceCollisions()
        {
            if (controller != null)
            {
                foreach (Collider islandCollider in islandEmergenceColliders)
                    if (islandCollider != null)
                        Physics.IgnoreCollision(controller, islandCollider, false);
            }
            islandEmergenceColliders.Clear();
        }

        private float CalculateJumpVelocity()
        {
            return Mathf.Sqrt(Mathf.Max(0.01f, jumpHeight) * -2f * gravityValue);
        }

        private void ResolveWaterCollider()
        {
            GameObject waterObject = GameObject.Find(waterObjectName);
            waterCollider = waterObject != null ? waterObject.GetComponent<Collider>() : null;

            if (waterCollider == null)
                Debug.LogWarning($"PlayerController could not find a water collider on '{waterObjectName}'. Swimming is disabled.", this);
        }

        private void UpdateSwimmingState()
        {
            if (waterCollider == null) return;

            bool waterIsClosestSurface = TryGetSurfaceBelow(out RaycastHit surfaceHit)
                && surfaceHit.collider == waterCollider;
            float waterSurfaceY = waterCollider.bounds.max.y;

            if (isSwimming)
            {
                if (!waterIsClosestSurface || transform.position.y > waterSurfaceY + waterExitHeight)
                    SetSwimming(false);

                return;
            }

            if (velocity.y <= 0f
                && waterIsClosestSurface
                && transform.position.y <= waterSurfaceY + waterEnterHeight)
            {
                SetSwimming(true);
            }
        }

        private bool TryGetSurfaceBelow(out RaycastHit closestHit)
        {
            Vector3 origin = transform.position + Vector3.up * surfaceProbeHeight;
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                surfaceProbeHits,
                surfaceProbeDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            closestHit = default;
            float closestDistance = float.PositiveInfinity;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = surfaceProbeHits[i];
                if (hit.collider == null) continue;
                if (hit.collider == controller || hit.transform.IsChildOf(transform)) continue;
                if (hit.distance >= closestDistance) continue;

                closestDistance = hit.distance;
                closestHit = hit;
            }

            return closestDistance < float.PositiveInfinity;
        }

        private void SetSwimming(bool value)
        {
            if (isSwimming == value) return;

            isSwimming = value;

            if (!isSwimming)
            {
                if (swimmingAudioSource != null)
                    swimmingAudioSource.Stop();

                return;
            }

            velocity.y = 0f;
            isFarmActionHeld = false;
            StopFarmAction();
            ClearFarmTools();

            if (hasResourceToolContext)
                SetGatherToolActive(resourceToolContext, false);
        }

        private void UpdateSwimmingAudio()
        {
            bool shouldPlay = isSwimming && movement.sqrMagnitude > 0.0001f;
            if (!shouldPlay)
            {
                if (swimmingAudioSource != null && swimmingAudioSource.isPlaying)
                    swimmingAudioSource.Stop();

                return;
            }

            if (swimmingAudioSource == null && AudioManager.Instance != null)
            {
                swimmingAudioSource = AudioManager.Instance.CreateLoopingSFXSource(
                    gameObject,
                    AudioID.Swimming,
                    0.65f,
                    spatial: false);
            }

            if (swimmingAudioSource != null && !swimmingAudioSource.isPlaying)
                swimmingAudioSource.Play();
        }

        private void UpdateSwimmingVisual()
        {
            if (visualRoot == null) return;

            Vector3 targetPosition = visualRootDefaultLocalPosition
                + Vector3.up * (isSwimming ? swimmingVisualOffset : 0f);
            Quaternion targetRotation = isSwimming
                ? visualRootDefaultLocalRotation * Quaternion.Euler(swimmingVisualTilt, 0f, 0f)
                : visualRootDefaultLocalRotation;
            float blend = 1f - Mathf.Exp(-Mathf.Max(0.01f, swimmingVisualBlendSpeed) * Time.deltaTime);
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, targetPosition, blend);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRotation, blend);
        }

        private void UpdateLocomotionAnimator()
        {
            bool isMoving = movement.sqrMagnitude > 0.0001f;
            LocomotionMode nextMode = isSwimming
                ? LocomotionMode.Swimming
                : (!isGrounded ? LocomotionMode.Jumping : LocomotionMode.Grounded);

            if (nextMode != locomotionMode)
            {
                locomotionMode = nextMode;

                switch (locomotionMode)
                {
                    case LocomotionMode.Jumping:
                        animator.CrossFade(jumpStateHash, 0.08f, 0);
                        break;
                    case LocomotionMode.Swimming:
                        animator.CrossFade(swimmingStateHash, 0.15f, 0);
                        break;
                    default:
                        animator.CrossFade(isMoving ? moveStateHash : idleStateHash, 0.12f, 0);
                        break;
                }
            }

            animator.SetBool("IsMoving", isMoving);
            animator.SetFloat("Speed", IsWorking ? 0f : 1f);
        }

        public void SetWorking(Farm farm)
        {
            if (farm == null)
                ClearFarmContext(null);
            else
                SetFarmContext(farm);
        }

        public void SetFarmContext(Farm farm)
        {
            // Assign the provided farm to the class variable
            this.farm = farm;

            // If there is a valid farm instance, configure the farm tools and animator
            if (farm != null)
            {
                // Get the current state of the farm
                var farmState = farm.GetState();

                SetFarmTool(farmState);
                // Update the animator with the current farm state
                animator.SetInteger("FarmState", (int)farmState);
                if (isFarmActionActive)
                    animator.speed = baseAnimatorSpeed * (farmState == Farm.State.Grown
                        ? ToolProgression.GetStats(ToolType.Scythe).SafeSpeed : 1f);

                if (isFarmActionActive && farmState == Farm.State.Planted)
                    StartWateringRoutine();
                else if (isFarmActionActive)
                    StopWateringRoutine();
            }
            else
            {
                ClearFarmContext(null);
            }
        }

        public void ClearFarmContext(Farm farm)
        {
            if (farm != null && this.farm != farm) return;

            isFarmActionHeld = false;
            StopFarmAction();

            this.farm = null;
            ClearFarmTools();
            animator.SetInteger("FarmState", -1);
        }

        public void StopFarmAction()
        {
            isFarmActionActive = false;
            StopWateringRoutine();
            SetFarmAnimationLayerWeight(0f);
            RestoreAnimatorSpeed();
        }

        public void SetResourceToolContext(ToolType toolType)
        {
            hasResourceToolContext = true;
            resourceToolContext = toolType;

            ClearFarmTools();
            SetGatherToolActive(toolType, true);
            animator.SetInteger("FarmState", (int)Farm.State.Grown);
        }

        public void ClearResourceToolContext(ToolType toolType)
        {
            if (!hasResourceToolContext || resourceToolContext != toolType) return;

            hasResourceToolContext = false;

            if (!isResourceActionActive)
            {
                SetGatherToolActive(toolType, false);
                RestoreFarmToolContext();
            }
        }

        public IEnumerator PlayResourceGatherAction(
            ToolType toolType,
            float duration,
            System.Action onImpact)
        {
            if (isResourceActionActive) yield break;

            isResourceActionActive = true;
            resourceGatherImpactCallback = onImpact;
            resourceGatherImpactTriggered = false;
            isFarmActionHeld = false;
            StopFarmAction();
            ClearFarmTools();

            SetGatherToolActive(toolType, true);
            animator.SetInteger("FarmState", (int)Farm.State.Grown);
            animator.speed = baseAnimatorSpeed / Mathf.Max(0.05f, duration);

            int workLayerIndex = animator.GetLayerIndex("Work Layer");
            if (workLayerIndex >= 0)
                animator.Play(harvestingWorkStateHash, workLayerIndex, 0f);

            SetFarmAnimationLayerWeight(1f);

            yield return new WaitForSeconds(Mathf.Max(0.05f, duration));

            // Animation events are the source of truth for impact timing. Keep a
            // fallback so a changed animation clip cannot silently lose rewards.
            TriggerResourceGatherImpact();

            SetFarmAnimationLayerWeight(0f);
            RestoreAnimatorSpeed();

            if (isSwimming)
            {
                SetGatherToolActive(toolType, false);
            }
            else if (hasResourceToolContext && resourceToolContext == toolType)
            {
                SetGatherToolActive(toolType, true);
            }
            else
            {
                SetGatherToolActive(toolType, false);
                RestoreFarmToolContext();
            }

            resourceGatherImpactCallback = null;
            isResourceActionActive = false;
        }

        private void TriggerResourceGatherImpact()
        {
            if (!isResourceActionActive || resourceGatherImpactTriggered)
                return;

            resourceGatherImpactTriggered = true;
            resourceGatherImpactCallback?.Invoke();
        }

        private void HandleFarmActionInput()
        {
            if (isResourceActionActive) return;

            if (isSwimming || !isGrounded)
            {
                isFarmActionHeld = false;

                if (isFarmActionActive)
                    StopFarmAction();

                return;
            }

            if (farm == null)
            {
                if (isFarmActionActive)
                    StopFarmAction();

                return;
            }

            if (!IsControllable)
            {
                isFarmActionHeld = false;
                StopFarmAction();
                return;
            }

            if (IsPointerOverUI())
            {
                if (!GameplayInput.ActionHeld)
                    isFarmActionHeld = false;

                if (!GameplayInput.ActionHeld && isFarmActionActive && Time.time >= farmActionCanStopTime)
                    StopFarmAction();

                return;
            }

            // Read the current hold instead of waiting for another press after
            // entering a field, changing tools, or waiting for crops to grow.
            isFarmActionHeld = GameplayInput.ActionHeld;
            if (isFarmActionHeld && !isFarmActionActive && farm.CanPerformAction(transform))
            {
                farmActionCanStopTime = Time.time + Mathf.Max(0.05f, minimumFarmActionSeconds);
                StartFarmAction();
            }

            if (isFarmActionActive && !isFarmActionHeld && Time.time >= farmActionCanStopTime)
                StopFarmAction();
        }

        private void StartFarmAction()
        {
            if (farm == null) return;

            var farmState = farm.GetState();
            SetFarmTool(farmState);
            animator.SetInteger("FarmState", (int)farmState);

            if (isFarmActionActive) return;

            isFarmActionActive = true;

            if (farmState == Farm.State.Grown)
                animator.speed = baseAnimatorSpeed * ToolProgression.GetStats(ToolType.Scythe).SafeSpeed;

            SetFarmAnimationLayerWeight(1f);

            if (farmState == Farm.State.Planted)
                StartWateringRoutine();
        }

        private void SetFarmTool(Farm.State farmState)
        {
            for (int i = 0; i < farmTools.Length; i++)
            {
                if (farmTools[i] != null)
                    farmTools[i].SetActive(i == (int)farmState);
            }
        }

        private void ClearFarmTools()
        {
            foreach (var tool in farmTools)
            {
                if (tool != null)
                    tool.SetActive(false);
            }
        }

        private void SetGatherToolActive(ToolType toolType, bool active)
        {
            if (axeTool != null)
                axeTool.SetActive(active && toolType == ToolType.Axe);

            if (pickaxeTool != null)
                pickaxeTool.SetActive(active && toolType == ToolType.Pickaxe);
        }

        private void RestoreFarmToolContext()
        {
            if (farm == null)
            {
                animator.SetInteger("FarmState", -1);
                return;
            }

            var farmState = farm.GetState();
            SetFarmTool(farmState);
            animator.SetInteger("FarmState", (int)farmState);
        }

        private void SetFarmAnimationLayerWeight(float targetWeight)
        {
            if (animator.layerCount <= 1) return;

            farmLayerTween?.Kill();
            float startValue = animator.GetLayerWeight(1);
            farmLayerTween = DOVirtual.Float(startValue, targetWeight, 0.2f, value => animator.SetLayerWeight(1, value));
        }

        private void RestoreAnimatorSpeed()
        {
            if (animator != null)
                animator.speed = baseAnimatorSpeed;
        }

        private bool IsPointerOverUI()
        {
            // Mobile Action was explicitly captured on its button, independently of other fingers.
            if (GameplayInput.UsesMobileControls) return false;
            if (EventSystem.current == null) return false;
            if (EventSystem.current.IsPointerOverGameObject()) return true;

            for (int i = 0; i < Input.touchCount; i++)
            {
                if (EventSystem.current.IsPointerOverGameObject(Input.GetTouch(i).fingerId))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Sets the visibility of the player and adjusts the material and transparency accordingly.
        /// </summary>
        /// <param name="visible">Whether the player should be visible (true) or invisible (false).</param>
        public void SetVisible(bool visible)
        {
            if (visualRenderers == null || visualRenderers.Length == 0)
                CacheVisualRenderers();

            for (int i = 0; i < visualRenderers.Length; i++)
            {
                var visualRenderer = visualRenderers[i];
                if (visualRenderer == null) continue;

                if (!visible)
                {
                    Material[] transparentMaterials = new Material[visualRenderer.sharedMaterials.Length];
                    for (int j = 0; j < transparentMaterials.Length; j++)
                        transparentMaterials[j] = transparentMaterial;

                    visualRenderer.materials = transparentMaterials;
                }

                foreach (var material in visualRenderer.materials)
                    material.DOFade(visible ? 1f : 0f, 1f);
            }

            if (visible)
                DOVirtual.DelayedCall(1f, RestoreVisibleMaterials);

            // Set the player's controllability based on visibility
            IsControllable = visible;
        }

        private void CacheVisualRenderers()
        {
            visualRoot = transform.Find("Visual");
            if (visualRoot == null) visualRoot = transform.Find("Base_Model");
            if (visualRoot == null) visualRoot = transform.Find("Stickman");
            if (visualRoot == null) visualRoot = transform.Find("Armature");

            if (visualRoot != null)
            {
                visualRootDefaultLocalPosition = visualRoot.localPosition;
                visualRootDefaultLocalRotation = visualRoot.localRotation;
            }

            visualRenderers = visualRoot != null
                ? visualRoot.GetComponentsInChildren<Renderer>(true)
                : GetComponentsInChildren<SkinnedMeshRenderer>(true);

            visibleMaterials = new Material[visualRenderers.Length][];

            for (int i = 0; i < visualRenderers.Length; i++)
                visibleMaterials[i] = visualRenderers[i].sharedMaterials;
        }

        private void RestoreVisibleMaterials()
        {
            if (visualRenderers == null || visibleMaterials == null) return;

            for (int i = 0; i < visualRenderers.Length && i < visibleMaterials.Length; i++)
            {
                if (visualRenderers[i] == null || visibleMaterials[i] == null) continue;
                visualRenderers[i].sharedMaterials = visibleMaterials[i];
            }
        }

        /// <summary>
        /// Moves the player towards the specified destination until close enough.
        /// Terminates if a timeout is reached before arriving.
        /// </summary>
        /// <param name="destination">The target position to move towards.</param>
        /// <returns>IEnumerator for coroutine handling.</returns>
        public IEnumerator SetDestination(Vector3 destination, float stoppingDistance = 0.1f)
        {
            // Mark that the player currently has a destination to reach
            hasDestination = true;

            // Set a maximum time limit for reaching the destination
            float timeout = 5f;

            // Continue moving until the player is close enough to the destination
            while (Vector3.ProjectOnPlane(destination - transform.position, Vector3.up).magnitude > stoppingDistance)
            {
                // Calculate the movement direction towards the destination
                Vector3 remaining = Vector3.ProjectOnPlane(destination - transform.position, Vector3.up);
                float step = (isSwimming ? swimSpeed : moveSpeed) * speedFactor
                    * PerkEffects.GetMultiplier(PerkEffectType.MovementSpeedMultiplier)
                    * specialGoodsMovementMultiplier * Time.deltaTime;
                movement = remaining.normalized * Mathf.Min(1f, remaining.magnitude / Mathf.Max(step, 0.001f));

                // Decrease the timeout as time passes
                timeout -= Time.deltaTime;
                // Exit the loop if the timeout has elapsed, preventing indefinite movement
                if (timeout <= 0f) break;

                yield return null;
            }

            // Mark that the destination has been reached
            hasDestination = false;
            movement = Vector3.zero;
        }

        /// <summary>
        /// Handles the player's footstep sound when stepping on a surface.
        /// </summary>
        /// <param name="animationEvent">The animation event that triggers this method.</param>
        public void OnStep(AnimationEvent animationEvent)
        {
            if (isSwimming || !isGrounded) return;

            // Check if the animation clip weight is below 0.5; if so, exit early
            if (animationEvent.animatorClipInfo.weight < 0.5f) return;

            // Get the current island at the player's position
            var currentIsland = IslandManager.Instance.GetCurrentIsland(transform.position);

            // Exit if no island is found
            if (currentIsland == null) return;

            // Play the appropriate footstep sound based on whether the island is a bridge
            bool isBridge = currentIsland.IsBridge;
            AudioClip[] footstepSounds = isBridge ? bridgeFootsteps : islandFootsteps;
            if (footstepSounds == null || footstepSounds.Length == 0) return;

            int previousIndex = isBridge
                ? lastBridgeFootstepIndex
                : lastIslandFootstepIndex;
            int randomIndex = ChooseNonRepeatingIndex(footstepSounds.Length, previousIndex);

            if (isBridge)
                lastBridgeFootstepIndex = randomIndex;
            else
                lastIslandFootstepIndex = randomIndex;

            audioSource.PlayOneShot(footstepSounds[randomIndex]);
        }

        private static int ChooseNonRepeatingIndex(int count, int previousIndex)
        {
            if (count <= 1) return 0;
            if (previousIndex < 0 || previousIndex >= count)
                return Random.Range(0, count);

            int index = Random.Range(0, count - 1);
            return index >= previousIndex ? index + 1 : index;
        }

        /// <summary>
        /// Handles the planting action when the player performs a planting animation.
        /// </summary>
        /// <param name="animationEvent">The animation event that triggers this method.</param>
        public void OnPlant(AnimationEvent animationEvent)
        {
            // Check if the animation clip weight is below 0.5; if so, exit early
            if (animationEvent.animatorClipInfo.weight < 0.5f) return;

            // Proceed only while the player is actively holding/clicking the farm action.
            if (farm != null && isFarmActionActive)
            {
                // Play particle effect and sound for planting
                seedsParticle.Play();
                audioSource.PlayOneShot(seedSound);

                // Call the farm's method to plant seeds
                farm.PlantSeeds(transform);
            }
        }

        /// <summary>
        /// Coroutine to water plants while the player is working.
        /// </summary>
        /// <returns>IEnumerator for coroutine execution.</returns>
        private IEnumerator WaterPlants()
        {
            // Play the water particle effect and start playing the water sound in a loop
            waterParticle.Play();
            audioSource.loop = true;
            audioSource.clip = waterSound;
            audioSource.Play();

            // Continue watering plants while the player is actively holding/clicking.
            float wateringSpeed = PerkEffects.GetMultiplier(
                PerkEffectType.WateringSpeedMultiplier);
            WaitForSeconds wait = new WaitForSeconds(
                Mathf.Max(0.05f, wateringTickSeconds / wateringSpeed));
            while (isFarmActionActive && farm != null && farm.GetState() == Farm.State.Planted)
            {
                // Call the farm's method to water plants
                farm.WaterPlants(transform);

                yield return wait;
            }

            wateringRoutine = null;

            // Stop the water particle effect and sound when done
            StopWateringEffects();
        }

        private void StartWateringRoutine()
        {
            if (wateringRoutine != null) return;
            wateringRoutine = StartCoroutine(WaterPlants());
        }

        private void StopWateringRoutine()
        {
            if (wateringRoutine != null)
            {
                StopCoroutine(wateringRoutine);
                wateringRoutine = null;
            }

            StopWateringEffects();
        }

        private void StopWateringEffects()
        {
            waterParticle.Stop();

            if (audioSource.clip == waterSound)
            {
                audioSource.Stop();
                audioSource.clip = null;
                audioSource.loop = false;
            }
        }

        /// <summary>
        /// Called when the player harvests plants.
        /// </summary>
        /// <param name="animationEvent">Animation event containing information about the current animation state.</param>
        public void OnHarvest(AnimationEvent animationEvent)
        {
            // Axe and pickaxe reuse the harvesting clip. Its event is placed on
            // the exact contact frame, so damage, visuals and sound stay synced
            // at every upgraded animation speed.
            if (isResourceActionActive)
            {
                TriggerResourceGatherImpact();
                return;
            }

            // Check if the animation weight is sufficient to trigger harvesting
            if (animationEvent.animatorClipInfo.weight < 0.5f) return;

            // Ensure there is a farm instance to work with and the action is currently pressed.
            if (farm != null && isFarmActionActive)
            {
                // Harvest plants and get the count of harvested items
                int harvestCount = farm.HarvestPlants(transform);

                // If any plants were harvested, play the leaves particle effect and harvest sound
                if (harvestCount > 0)
                {
                    leavesParticle.Play();
                    audioSource.PlayOneShot(scytheSound);
                    Vibration.Vibrate();
                }
            }
        }

        /// <summary>
        /// Teleports the player to a specified destination.
        /// </summary>
        /// <param name="destination">The new position to which the player will be teleported.</param>
        public void Teleport(Vector3 destination)
        {
            // Temporarily disable the CharacterController to allow for instant position change.
            // This prevents any interference from CharacterController.Move, which is physics-based,
            // and could otherwise impact the direct setting of the transform position.
            controller.enabled = false;

            // Set the player's position and reset their rotation
            transform.position = destination;
            transform.rotation = Quaternion.identity;

            // Re-enable the CharacterController after teleporting
            controller.enabled = true;
        }

        public void SetAnimatorBool(string parameter, bool value)
        {
            animator.SetBool(parameter, value);
        }

        public void SetAnimatorInt(string parameter, int value)
        {
            animator.SetInteger(parameter, value);
        }

        public void StopFishing()
        {
            animator.SetInteger("FishingIndex", 0);
            if (fishingRod != null) fishingRod.SetActive(false);
            // The reeling state only exits through the landing animation. Cancel
            // directly to locomotion so an interrupted catch cannot leave it stuck.
            animator.CrossFade(isSwimming ? swimmingStateHash : idleStateHash, 0.15f, 0);
        }

        /// <summary>
        /// Sets the targets for inverse kinematics (IK) and adjusts the weight of the IK effect.
        /// </summary>
        /// <param name="leftHandTarget">The target position and rotation for the left hand.</param>
        /// <param name="rightHandTarget">The target position and rotation for the right hand.</param>
        /// <param name="weight">The weight of the IK effect, controlling the influence of the IK targets.</param>
        public void SetIK(Transform leftHandTarget, Transform rightHandTarget, float weight)
        {
            handIKTween?.Kill();
            // Retain the current targets until the release blend has finished.
            if (weight > 0f)
            {
                this.leftHandTarget = leftHandTarget;
                this.rightHandTarget = rightHandTarget;
            }

            // Smoothly interpolate the IK weight over 0.5 seconds.
            handIKTween = DOVirtual.Float(ik_weight, Mathf.Clamp01(weight), 0.5f, x => ik_weight = x)
                .OnComplete(() =>
                {
                    if (weight <= 0f)
                    {
                        this.leftHandTarget = null;
                        this.rightHandTarget = null;
                    }
                });
        }

        /// <summary>
        /// Updates the inverse kinematics (IK) settings for the Animator component each frame.
        /// This method is called by Unity during the IK pass of animation to set the IK targets and weights.
        /// </summary>
        void OnAnimatorIK()
        {
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, leftHandTarget != null ? ik_weight : 0f);
            animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, leftHandTarget != null ? ik_weight : 0f);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, rightHandTarget != null ? ik_weight : 0f);
            animator.SetIKRotationWeight(AvatarIKGoal.RightHand, rightHandTarget != null ? ik_weight : 0f);
            // If a target is assigned for the left hand, set its IK position and rotation weights.
            if (leftHandTarget != null)
            {
                animator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandTarget.position);
                animator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandTarget.rotation);
            }

            // If a target is assigned for the right hand, set its IK position and rotation weights.
            if (rightHandTarget != null)
            {
                animator.SetIKPosition(AvatarIKGoal.RightHand, rightHandTarget.position);
                animator.SetIKRotation(AvatarIKGoal.RightHand, rightHandTarget.rotation);
            }
        }
    }
}
