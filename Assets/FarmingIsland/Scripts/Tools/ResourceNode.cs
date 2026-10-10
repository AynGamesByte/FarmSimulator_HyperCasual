using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Collider))]
    public class ResourceNode : MonoBehaviour, IQuestContentSource
    {
        private static readonly HashSet<ResourceNode> ActiveNodes = new HashSet<ResourceNode>();
        private static readonly HashSet<ResourceNode> NearbyNodes = new HashSet<ResourceNode>();
        private static readonly HashSet<PlayerController> GatheringPlayers = new HashSet<PlayerController>();
        internal static event System.Action<PlayerController, ToolType> OnPlayerGatherHit;

        private enum NodeState
        {
            Active,
            Depleted,
            Respawning
        }

        [Header("Resource")]
        [SerializeField] private ItemData resourceItem;
        [SerializeField] private ToolType requiredTool;
        [SerializeField, Min(1)] private int maxDurability = 5;
        [SerializeField, Min(0.1f)] private float respawnSeconds = 3f;

        [Header("Multi Hit")]
        [SerializeField, Min(0.1f), Tooltip("Minimum radius around the player affected by one axe or pickaxe swing.")]
        private float minimumMultiHitRadius = 2f;
        [SerializeField, Min(0f), Tooltip("Prevents resource nodes on a different height level from being hit.")]
        private float multiHitHeightTolerance = 2f;

        [Header("Temporary Visual")]
        [SerializeField] private Transform visualRoot;
        [SerializeField, Range(0.05f, 0.95f)] private float minimumHitScale = 0.35f;
        [SerializeField, Min(0.05f)] private float respawnGrowSeconds = 0.45f;
        [SerializeField] private Vector3 popupOffset = new Vector3(0f, 1.5f, 0f);

        [Header("Optional Segmented Visual")]
        [SerializeField, Tooltip("Parts disappear in this order as durability is lost. Leave empty for the legacy whole-object scaling behavior.")]
        private Transform[] durabilitySections;
        [SerializeField, Tooltip("Visual that remains while the node is depleted, for example a tree stump.")]
        private Transform persistentVisual;
        [SerializeField, Min(0.01f), Tooltip("How long a segmented part takes to shrink after a hit.")]
        private float sectionHideSeconds = 0.12f;

        [Header("Recovery")]
        [FormerlySerializedAs("treeRecoveryDelay")]
        [SerializeField, Min(0.1f), Tooltip("How long a damaged tree or rock waits without another attack before it starts recovering.")]
        private float resourceRecoveryDelay = 1f;

        [Header("Tree Spring Feedback")]
        [SerializeField, Range(0f, 12f)] private float treeSwayDegrees = 6f;
        [SerializeField, Range(0.25f, 1f)] private float treeSwayPeriod = 0.48f;
        [SerializeField, Range(0.2f, 0.8f)] private float treeSwayDamping = 0.42f;
        [SerializeField, Range(0f, 0.1f)] private float treeSquash = 0.035f;

        [Header("Rock Hit Feedback")]
        [SerializeField, Min(0.01f)] private float hitShakeDuration = 0.18f;
        [SerializeField, Min(0f)] private float hitShakeStrength = 4f;
        [SerializeField, Min(1)] private int hitShakeVibrato = 8;
        [SerializeField, Range(0f, 180f)] private float hitShakeRandomness = 30f;
        [SerializeField, Range(0f, 0.3f)] private float hitScalePunch = 0.08f;

        [Header("Section Disappearance")]
        [SerializeField, Range(0f, 0.5f)] private float sectionPopScale = 0.16f;
        [SerializeField, Min(0.01f)] private float sectionPopSeconds = 0.075f;

        private PlayerController currentPlayer;
        private Transform runtimeVisualRoot;
        private Renderer sourceRenderer;
        private Vector3 originalVisualScale = Vector3.one;
        private Quaternion originalVisualRotation = Quaternion.identity;
        private NodeState state = NodeState.Active;
        private int currentDurability;
        private bool isGathering;
        private float nextInventoryFullMessageTime;
        private float nextFailedGatherAttemptTime;
        private List<ResourceNode> multiHitTargets;
        private Coroutine partialRecoveryCoroutine;
        private PlayerController gatheringPlayerClaim;
        private Tween hitRotationTween;
        private Tween hitScaleTween;
        private Vector3 hitRestScale;
        private Vector3 treeBend;
        private Vector3 treeBendVelocity;
        private Vector3 treeScaleOffset;
        private Vector3 treeScaleVelocity;
        private bool treeSpringActive;
        private bool treeScaleApplied;
        private readonly Dictionary<Transform, Tween> hidingSections = new Dictionary<Transform, Tween>();

        private bool HasSegmentedVisual => durabilitySections != null && durabilitySections.Length > 0;

        public ItemData ResourceItem => resourceItem;
        public ToolType RequiredTool => requiredTool;
        public int MaxDurability => Mathf.Max(1, maxDurability);
        public int CurrentDurability => Mathf.Clamp(currentDurability, 0, MaxDurability);
        public float Durability01 => MaxDurability > 0 ? (float)CurrentDurability / MaxDurability : 0f;
        public bool IsDepleted => state != NodeState.Active;

        private bool SupportsMultiHit => requiredTool == ToolType.Axe || requiredTool == ToolType.Pickaxe;
        private bool UsesTreeSpring => requiredTool == ToolType.Axe;
        private float PopDuration => UsesTreeSpring ? Mathf.Max(0.1f, sectionPopSeconds) : sectionPopSeconds;
        private float HideDuration => Mathf.Max(UsesTreeSpring ? 0.22f : 0.01f, sectionHideSeconds);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ActiveNodes.Clear();
            NearbyNodes.Clear();
            GatheringPlayers.Clear();
            OnPlayerGatherHit = null;
        }

        private void OnEnable()
        {
            ActiveNodes.Add(this);
        }

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;

            currentDurability = MaxDurability;
            PrepareVisualRoot();
            ApplyDurabilityVisual();
        }

        private void OnDestroy()
        {
            ResetHitShake();
            StopSectionFeedback();

            if (sourceRenderer != null)
                sourceRenderer.enabled = true;
        }

        private void OnDisable()
        {
            ActiveNodes.Remove(this);
            NearbyNodes.Remove(this);
            ReleaseGatheringClaim();
            partialRecoveryCoroutine = null;
            ResetHitShake();
            StopSectionFeedback();
        }

        private void OnValidate()
        {
            maxDurability = Mathf.Max(1, maxDurability);
            respawnSeconds = Mathf.Max(0.1f, respawnSeconds);
            minimumMultiHitRadius = Mathf.Max(0.1f, minimumMultiHitRadius);
            multiHitHeightTolerance = Mathf.Max(0f, multiHitHeightTolerance);
            respawnGrowSeconds = Mathf.Max(0.05f, respawnGrowSeconds);
            sectionHideSeconds = Mathf.Max(0.01f, sectionHideSeconds);
            resourceRecoveryDelay = Mathf.Max(0.1f, resourceRecoveryDelay);
            hitShakeDuration = Mathf.Max(0.01f, hitShakeDuration);
            hitShakeStrength = Mathf.Max(0f, hitShakeStrength);
            hitShakeVibrato = Mathf.Max(1, hitShakeVibrato);
            sectionPopSeconds = Mathf.Max(0.01f, sectionPopSeconds);

            if (durabilitySections == null) return;

            for (int i = 0; i < durabilitySections.Length; i++)
            {
                Transform section = durabilitySections[i];
                if (section == null) continue;

                if (section == persistentVisual)
                    Debug.LogWarning($"{name}: persistentVisual must not also be a durability section.", this);

                for (int j = i + 1; j < durabilitySections.Length; j++)
                {
                    if (section == durabilitySections[j])
                        Debug.LogWarning($"{name}: durabilitySections contains duplicate '{section.name}'.", this);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer != null)
            {
                NearbyNodes.Add(this);
                currentPlayer.SetResourceToolContext(requiredTool);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (currentPlayer == null) return;

            currentPlayer.ClearResourceToolContext(requiredTool);
            NearbyNodes.Remove(this);
            currentPlayer = null;
        }

        internal static bool TryGetAvailableAction(PlayerController player, out MobileControlsUI.ActionKind icon)
        {
            return TryGetNearbyAction(player, true, out icon);
        }

        internal static bool TryGetNearbyHintAction(PlayerController player, out MobileControlsUI.ActionKind icon)
        {
            return TryGetNearbyAction(player, false, out icon);
        }

        private static bool TryGetNearbyAction(PlayerController player, bool requireInventorySpace,
            out MobileControlsUI.ActionKind icon)
        {
            icon = MobileControlsUI.ActionKind.Axe;
            if (player == null) return false;
            foreach (ResourceNode node in NearbyNodes)
            {
                if (node == null || node.currentPlayer != player || !node.isActiveAndEnabled
                    || node.state != NodeState.Active || node.resourceItem == null
                    || (requireInventorySpace && (player.Inventory == null
                        || player.Inventory.GetAddableAmount(node.resourceItem.ItemId, 1) <= 0)))
                    continue;
                switch (node.requiredTool)
                {
                    case ToolType.Pickaxe: icon = MobileControlsUI.ActionKind.Pickaxe; break;
                    case ToolType.Scythe: icon = MobileControlsUI.ActionKind.Scythe; break;
                    case ToolType.WateringCan: icon = MobileControlsUI.ActionKind.WateringCan; break;
                    default: icon = MobileControlsUI.ActionKind.Axe; break;
                }
                return true;
            }
            return false;
        }

        private void Update()
        {
            if (currentPlayer == null || !currentPlayer.IsControllable)
                return;

            if (!GameplayInput.ActionHeld || IsPointerOverUI())
                return;

            if (!isGathering)
                TryStartGathering();
        }

        private void TryStartGathering()
        {
            if (currentPlayer == null || isGathering || currentPlayer.IsWorking ||
                GatheringPlayers.Contains(currentPlayer) ||
                Time.unscaledTime < nextFailedGatherAttemptTime)
                return;

            if (resourceItem == null)
            {
                Debug.LogWarning($"{name} has no resource item assigned.");
                return;
            }

            PlayerController player = currentPlayer;
            ToolStats stats = ToolProgression.GetStats(requiredTool);
            List<ResourceNode> targets = CollectMultiHitTargets(player, stats);
            if (targets.Count > 0)
            {
                bool hasInventorySpace = false;
                for (int i = 0; i < targets.Count; i++)
                {
                    ResourceNode target = targets[i];
                    if (target.resourceItem != null &&
                        player.Inventory.GetAddableAmount(target.resourceItem.ItemId, 1) > 0)
                    {
                        hasInventorySpace = true;
                        break;
                    }
                }

                if (!hasInventorySpace)
                {
                    ShowInventoryFullMessage();
                    DelayFailedGatherAttempts();
                    return;
                }
            }

            for (int i = 0; i < targets.Count; i++)
                targets[i].CancelPartialRecovery();

            float hitDuration = 1f / stats.SafeSpeed;
            isGathering = true;
            gatheringPlayerClaim = player;
            GatheringPlayers.Add(player);
            StartCoroutine(GatherRoutine(player, stats, hitDuration));
        }

        private IEnumerator GatherRoutine(
            PlayerController player,
            ToolStats stats,
            float hitDuration)
        {
            yield return player.PlayResourceGatherAction(
                requiredTool,
                hitDuration,
                () => ApplyGatherImpact(player, stats));

            ReleaseGatheringClaim();
        }

        private void ApplyGatherImpact(
            PlayerController player,
            ToolStats stats)
        {
            List<ResourceNode> targets = CollectMultiHitTargets(player, stats);
            bool playedSharedFeedback = false;
            for (int i = 0; i < targets.Count; i++)
            {
                ResourceNode target = targets[i];
                if (target == null) continue;

                if (target.TryApplyHit(player, stats, !playedSharedFeedback))
                    playedSharedFeedback = true;
            }

            if (targets.Count > 0 && !playedSharedFeedback)
            {
                ShowInventoryFullMessage();
                DelayFailedGatherAttempts();
            }
        }

        private bool TryApplyHit(PlayerController player, ToolStats stats, bool playSharedFeedback)
        {
            if (player == null || state != NodeState.Active || resourceItem == null)
                return false;

            int appliedDamage = Mathf.Min(stats.SafeDamage, currentDurability);
            int rewardAmount = RollHitReward(stats, appliedDamage);
            if (rewardAmount > 0
                && IsWoodOrStone(resourceItem)
                && PerkEffects.Roll(
                    PerkEffectType.GatherExtraResourceChance))
            {
                rewardAmount++;
            }

            if (rewardAmount > 0)
            {
                int requestedAmount = rewardAmount;
                int addableAmount = player.Inventory.GetAddableAmount(resourceItem.ItemId, rewardAmount);
                if (addableAmount <= 0)
                    return false;

                rewardAmount = addableAmount;
                if (rewardAmount < requestedAmount)
                    ShowInventoryFullMessage();
            }

            CancelPartialRecovery();
            ApplyHit(player, appliedDamage, rewardAmount, playSharedFeedback);
            OnPlayerGatherHit?.Invoke(player, requiredTool);
            return true;
        }

        private void ApplyHit(
            PlayerController player,
            int damage,
            int rewardAmount,
            bool playSharedFeedback)
        {
            int durabilityBeforeHit = CurrentDurability;
            if (!UsesTreeSpring) ResetHitShake();
            // Axe and pickaxe upgrades affect rewards and speed, not hits to depletion.
            int durabilityLoss = SupportsMultiHit ? 1 : Mathf.Max(1, damage);
            currentDurability = Mathf.Max(0, currentDurability - durabilityLoss);
            ApplyDurabilityVisual(true, durabilityBeforeHit);
            PlayHitShake();

            if (playSharedFeedback)
            {
                if (AudioManager.Instance != null)
                {
                    if (requiredTool == ToolType.Axe)
                        AudioManager.Instance.PlayRandomSFX(SFXVariantGroup.AxeHit);
                    else if (requiredTool == ToolType.Pickaxe)
                        AudioManager.Instance.PlayRandomSFX(SFXVariantGroup.PickaxeHit);
                    else
                        AudioManager.Instance.PlaySFX(AudioID.Pop);
                }

                Vibration.Vibrate();
            }

            if (rewardAmount > 0)
            {
                bool added = player.Inventory.AddItem(resourceItem.ItemId, rewardAmount);
                if (added)
                {
                    QuestEvents.ReportPlayerItemProgress(
                        QuestType.CollectItem,
                        resourceItem.ItemId,
                        rewardAmount);

                    if (UIManager.Instance != null)
                        UIManager.Instance.ShowHarvestPopup(resourceItem, rewardAmount, transform.TransformPoint(popupOffset));
                }
            }

            if (currentDurability > 0)
            {
                StartPartialRecovery();
                return;
            }

            CancelPartialRecovery();
            StartCoroutine(RespawnRoutine());
        }

        private List<ResourceNode> CollectMultiHitTargets(PlayerController player, ToolStats stats)
        {
            if (multiHitTargets == null)
                multiHitTargets = new List<ResourceNode>();

            List<ResourceNode> targets = multiHitTargets;
            targets.Clear();
            if (player == null)
                return targets;

            if (!SupportsMultiHit)
            {
                if (state == NodeState.Active && resourceItem != null)
                    targets.Add(this);

                return targets;
            }

            float radius = Mathf.Max(minimumMultiHitRadius, stats.SafeRadius);
            float radiusSqr = radius * radius;
            Vector3 playerPosition = player.transform.position;

            foreach (ResourceNode node in ActiveNodes)
            {
                if (node == null || !node.isActiveAndEnabled ||
                    node.state != NodeState.Active || node.requiredTool != requiredTool ||
                    node.resourceItem == null)
                    continue;

                Vector3 offset = node.transform.position - playerPosition;
                if (Mathf.Abs(offset.y) > multiHitHeightTolerance)
                    continue;

                offset.y = 0f;
                if (offset.sqrMagnitude <= radiusSqr)
                    targets.Add(node);
            }

            return targets;
        }

        private void DelayFailedGatherAttempts()
        {
            nextFailedGatherAttemptTime = Time.unscaledTime + 0.25f;
        }

        private void ShowInventoryFullMessage()
        {
            if (UIManager.Instance == null || Time.unscaledTime < nextInventoryFullMessageTime)
                return;

            UIManager.Instance.ShowInventoryFullMessage();
            nextInventoryFullMessageTime = Time.unscaledTime + 0.5f;
        }

        private void ReleaseGatheringClaim()
        {
            if (gatheringPlayerClaim != null)
                GatheringPlayers.Remove(gatheringPlayerClaim);

            gatheringPlayerClaim = null;
            isGathering = false;
        }

        private static int RollHitReward(ToolStats stats, int appliedDamage)
        {
            int rewardAmount = 0;
            int rewardRolls = Mathf.Max(1, appliedDamage);

            for (int i = 0; i < rewardRolls; i++)
                rewardAmount += Random.Range(stats.SafeMinYield, stats.SafeMaxYield + 1);

            return rewardAmount;
        }

        private static bool IsWoodOrStone(ItemData item)
        {
            return item != null
                && (item.ItemId == CoreResourceCatalog.Wood
                    || item.ItemId == CoreResourceCatalog.Stone);
        }

        private IEnumerator RespawnRoutine()
        {
            state = NodeState.Depleted;

            if (!HasSegmentedVisual && runtimeVisualRoot != null)
                yield return PopAndHide(runtimeVisualRoot).WaitForCompletion();

            float delay = SupportsMultiHit ? resourceRecoveryDelay : respawnSeconds;
            yield return new WaitForSeconds(Mathf.Max(delay, PopDuration + HideDuration));
            ResetHitShake();
            StopSectionFeedback();

            state = NodeState.Respawning;
            currentDurability = MaxDurability;

            if (HasSegmentedVisual)
            {
                if (persistentVisual != null)
                {
                    persistentVisual.gameObject.SetActive(true);
                    persistentVisual.localScale = Vector3.one;
                }

                float sectionDuration = Mathf.Max(0.05f, respawnGrowSeconds);
                for (int i = durabilitySections.Length - 1; i >= 0; i--)
                {
                    Transform section = durabilitySections[i];
                    if (section == null) continue;

                    section.gameObject.SetActive(true);
                    yield return ScaleSection(section, Vector3.zero, Vector3.one, sectionDuration);
                }
            }
            else if (runtimeVisualRoot != null)
            {
                runtimeVisualRoot.gameObject.SetActive(true);
                Vector3 startScale = originalVisualScale * minimumHitScale;
                runtimeVisualRoot.localScale = startScale;

                float duration = Mathf.Max(0.05f, respawnGrowSeconds);
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float progress = Mathf.Clamp01(elapsed / duration);
                    runtimeVisualRoot.localScale = Vector3.LerpUnclamped(
                        startScale,
                        originalVisualScale,
                        Mathf.SmoothStep(0f, 1f, progress));
                    yield return null;
                }

                runtimeVisualRoot.localScale = originalVisualScale;
            }

            state = NodeState.Active;
        }

        private void StartPartialRecovery()
        {
            if (!SupportsMultiHit || currentDurability <= 0 || currentDurability >= MaxDurability)
                return;

            CancelPartialRecovery();
            partialRecoveryCoroutine = StartCoroutine(PartialRecoveryRoutine());
        }

        private void CancelPartialRecovery()
        {
            if (partialRecoveryCoroutine == null) return;

            StopCoroutine(partialRecoveryCoroutine);
            partialRecoveryCoroutine = null;
        }

        private IEnumerator PartialRecoveryRoutine()
        {
            yield return new WaitForSeconds(Mathf.Max(resourceRecoveryDelay, PopDuration + HideDuration));

            if (state != NodeState.Active || currentDurability <= 0 || currentDurability >= MaxDurability)
            {
                partialRecoveryCoroutine = null;
                yield break;
            }

            state = NodeState.Respawning;
            ResetHitShake();
            StopSectionFeedback();
            currentDurability = MaxDurability;

            if (HasSegmentedVisual)
            {
                float sectionDuration = Mathf.Max(0.05f, respawnGrowSeconds);
                for (int i = durabilitySections.Length - 1; i >= 0; i--)
                {
                    Transform section = durabilitySections[i];
                    if (section == null || section.gameObject.activeSelf) continue;

                    section.gameObject.SetActive(true);
                    yield return ScaleSection(section, Vector3.zero, Vector3.one, sectionDuration);
                }
            }
            else if (runtimeVisualRoot != null)
            {
                Vector3 startScale = runtimeVisualRoot.localScale;
                yield return ScaleSection(
                    runtimeVisualRoot,
                    startScale,
                    originalVisualScale,
                    Mathf.Max(0.05f, respawnGrowSeconds));
            }

            state = NodeState.Active;
            partialRecoveryCoroutine = null;
        }

        private void ApplyDurabilityVisual(
            bool animateHiddenSections = false,
            int durabilityBeforeHit = -1)
        {
            if (HasSegmentedVisual)
            {
                int visibleSections = Mathf.CeilToInt(
                    Durability01 * durabilitySections.Length);
                visibleSections = Mathf.Clamp(visibleSections, 0, durabilitySections.Length);

                int previousVisibleSections = animateHiddenSections
                    ? Mathf.Clamp(Mathf.CeilToInt((float)durabilityBeforeHit / MaxDurability
                        * durabilitySections.Length), 0, durabilitySections.Length)
                    : visibleSections;

                for (int i = 0; i < durabilitySections.Length; i++)
                {
                    Transform section = durabilitySections[i];
                    if (section == null) continue;

                    bool shouldBeVisible = i >= durabilitySections.Length - visibleSections;
                    if (shouldBeVisible)
                    {
                        section.gameObject.SetActive(true);
                        section.localScale = Vector3.one;
                    }
                    else if (animateHiddenSections
                        && i >= durabilitySections.Length - previousVisibleSections
                        && section.gameObject.activeSelf && !hidingSections.ContainsKey(section))
                    {
                        PopAndHide(section);
                    }
                    else if (!hidingSections.ContainsKey(section))
                    {
                        section.localScale = Vector3.zero;
                        section.gameObject.SetActive(false);
                    }
                }

                if (persistentVisual != null)
                {
                    persistentVisual.gameObject.SetActive(true);
                    persistentVisual.localScale = Vector3.one;
                }

                return;
            }

            if (runtimeVisualRoot == null) return;
            // Let the final hit swell from the current size before disappearing.
            if (animateHiddenSections && currentDurability <= 0) return;

            float scaleFactor = Mathf.Lerp(minimumHitScale, 1f, Durability01);
            runtimeVisualRoot.localScale = originalVisualScale * scaleFactor;
        }

        private void PrepareVisualRoot()
        {
            if (HasSegmentedVisual)
            {
                runtimeVisualRoot = visualRoot;
                RememberVisualTransform();
                return;
            }

            runtimeVisualRoot = visualRoot;

            if (runtimeVisualRoot == null)
            {
                Renderer childRenderer = GetComponentInChildren<Renderer>();
                if (childRenderer != null && childRenderer.transform != transform)
                {
                    runtimeVisualRoot = childRenderer.transform;
                    while (runtimeVisualRoot.parent != null && runtimeVisualRoot.parent != transform)
                        runtimeVisualRoot = runtimeVisualRoot.parent;
                }
            }

            if (runtimeVisualRoot == null)
                runtimeVisualRoot = CreateRuntimeMeshVisual();

            RememberVisualTransform();
        }

        private void RememberVisualTransform()
        {
            if (runtimeVisualRoot == null) return;

            originalVisualScale = runtimeVisualRoot.localScale;
            originalVisualRotation = runtimeVisualRoot.localRotation;
        }

        private void PlayHitShake()
        {
            if (!SupportsMultiHit || runtimeVisualRoot == null)
                return;

            if (UsesTreeSpring)
            {
                AddTreeImpulse();
                return;
            }

            runtimeVisualRoot.localRotation = originalVisualRotation;
            if (hitShakeStrength > 0f)
            {
                hitRotationTween = runtimeVisualRoot.DOShakeRotation(
                    Mathf.Max(0.01f, hitShakeDuration),
                    hitShakeStrength,
                    Mathf.Max(1, hitShakeVibrato),
                    hitShakeRandomness,
                    true)
                    .SetEase(Ease.OutQuad)
                    .OnComplete(() =>
                    {
                        hitRotationTween = null;
                        ResetVisualRotation();
                    });
            }

            // Whole-object depletion owns its own pop-to-zero animation.
            if (hitScalePunch <= 0f || (!HasSegmentedVisual && currentDurability <= 0)) return;
            hitRestScale = runtimeVisualRoot.localScale;
            Vector3 squashed = Vector3.Scale(hitRestScale,
                new Vector3(1f + hitScalePunch, 1f - hitScalePunch, 1f + hitScalePunch));
            hitScaleTween = DOTween.Sequence()
                .Append(runtimeVisualRoot.DOScale(squashed, 0.055f).SetEase(Ease.OutQuad))
                .Append(runtimeVisualRoot.DOScale(hitRestScale, 0.22f).SetEase(Ease.OutBack))
                .OnComplete(() => hitScaleTween = null);
        }

        private void AddTreeImpulse()
        {
            // Pick one of eight horizontal directions for each hit, spaced 45 degrees apart.
            float angle = Random.Range(0, 8) * 45f;
            Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;
            Vector3 bendAxis = Vector3.Cross(Vector3.up, direction);
            if (runtimeVisualRoot.parent != null)
                bendAxis = runtimeVisualRoot.parent.InverseTransformDirection(bendAxis);

            // An impulse changes velocity, preserving the pose and momentum of earlier hits.
            float frequency = 2f * Mathf.PI / treeSwayPeriod;
            float peakTime = Mathf.Acos(treeSwayDamping)
                / (frequency * Mathf.Sqrt(1f - treeSwayDamping * treeSwayDamping));
            float impulse = frequency * Mathf.Exp(treeSwayDamping * frequency * peakTime);
            treeBendVelocity = Vector3.ClampMagnitude(
                treeBendVelocity + bendAxis * (treeSwayDegrees * impulse),
                treeSwayDegrees * impulse * 1.6f);
            treeScaleVelocity = Vector3.ClampMagnitude(
                treeScaleVelocity + new Vector3(0.5f, -1f, 0.5f) * (treeSquash * impulse),
                treeSquash * impulse * 1.8f);
            treeSpringActive = true;
        }

        private void LateUpdate()
        {
            if (!treeSpringActive || runtimeVisualRoot == null) return;

            StepTreeSpring(ref treeBend, ref treeBendVelocity, Time.deltaTime);
            StepTreeSpring(ref treeScaleOffset, ref treeScaleVelocity, Time.deltaTime);
            runtimeVisualRoot.localRotation = Quaternion.Euler(treeBend) * originalVisualRotation;

            // Depletion and regrowth own the scale of non-segmented trees.
            treeScaleApplied = HasSegmentedVisual || state == NodeState.Active;
            if (treeScaleApplied)
                runtimeVisualRoot.localScale = Vector3.Scale(TreeRestScale, Vector3.one + treeScaleOffset);

            if (treeBend.sqrMagnitude < 0.000001f && treeBendVelocity.sqrMagnitude < 0.0001f
                && treeScaleOffset.sqrMagnitude < 0.00000001f && treeScaleVelocity.sqrMagnitude < 0.000001f)
                ResetHitShake();
        }

        private Vector3 TreeRestScale => originalVisualScale
            * (HasSegmentedVisual ? 1f : Mathf.Lerp(minimumHitScale, 1f, Durability01));

        private void StepTreeSpring(ref Vector3 offset, ref Vector3 velocity, float deltaTime)
        {
            // Exact damped-spring integration keeps the motion consistent at different frame rates.
            float frequency = 2f * Mathf.PI / treeSwayPeriod;
            float decay = treeSwayDamping * frequency;
            float dampedFrequency = frequency * Mathf.Sqrt(1f - treeSwayDamping * treeSwayDamping);
            float envelope = Mathf.Exp(-decay * deltaTime);
            float cosine = Mathf.Cos(dampedFrequency * deltaTime);
            float sine = Mathf.Sin(dampedFrequency * deltaTime) / dampedFrequency;
            Vector3 previousOffset = offset;
            offset = envelope * (previousOffset * cosine + (velocity + decay * previousOffset) * sine);
            velocity = envelope * (velocity * cosine
                - (decay * velocity + frequency * frequency * previousOffset) * sine);
        }

        private void ResetHitShake()
        {
            if (runtimeVisualRoot == null) return;

            if (treeScaleApplied) runtimeVisualRoot.localScale = TreeRestScale;
            treeSpringActive = false;
            treeScaleApplied = false;
            treeBend = treeBendVelocity = treeScaleOffset = treeScaleVelocity = Vector3.zero;
            hitRotationTween?.Kill();
            hitRotationTween = null;
            if (hitScaleTween != null)
            {
                hitScaleTween.Kill();
                hitScaleTween = null;
                runtimeVisualRoot.localScale = hitRestScale;
            }
            ResetVisualRotation();
        }

        private void ResetVisualRotation()
        {
            if (runtimeVisualRoot != null)
                runtimeVisualRoot.localRotation = originalVisualRotation;
        }

        private static IEnumerator ScaleSection(
            Transform section,
            Vector3 from,
            Vector3 to,
            float duration)
        {
            section.localScale = from;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                section.localScale = Vector3.LerpUnclamped(
                    from,
                    to,
                    Mathf.SmoothStep(0f, 1f, progress));
                yield return null;
            }

            section.localScale = to;
        }

        private Tween PopAndHide(Transform section)
        {
            Vector3 from = section.localScale;
            float popScale = UsesTreeSpring ? sectionPopScale * 0.65f : sectionPopScale;
            Tween tween = DOTween.Sequence()
                .Append(section.DOScale(from * (1f + popScale), PopDuration)
                    .SetEase(UsesTreeSpring ? Ease.OutSine : Ease.OutQuad))
                .Append(section.DOScale(Vector3.zero, HideDuration)
                    .SetEase(UsesTreeSpring ? Ease.InOutSine : Ease.InCubic))
                .OnComplete(() =>
                {
                    hidingSections.Remove(section);
                    if (section != null) section.gameObject.SetActive(false);
                });
            hidingSections[section] = tween;
            return tween;
        }

        private void StopSectionFeedback()
        {
            foreach (var entry in hidingSections)
            {
                entry.Value.Kill();
                if (entry.Key == null) continue;
                entry.Key.localScale = Vector3.zero;
                entry.Key.gameObject.SetActive(false);
            }
            hidingSections.Clear();
        }

        private Transform CreateRuntimeMeshVisual()
        {
            MeshFilter sourceFilter = GetComponent<MeshFilter>();
            sourceRenderer = GetComponent<Renderer>();
            if (sourceFilter == null || sourceRenderer == null)
                return null;

            GameObject visualObject = new GameObject("ResourceNodeVisual");
            visualObject.transform.SetParent(transform, false);

            MeshFilter visualFilter = visualObject.AddComponent<MeshFilter>();
            visualFilter.sharedMesh = sourceFilter.sharedMesh;

            MeshRenderer visualRenderer = visualObject.AddComponent<MeshRenderer>();
            visualRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
            visualRenderer.shadowCastingMode = sourceRenderer.shadowCastingMode;
            visualRenderer.receiveShadows = sourceRenderer.receiveShadows;
            visualRenderer.lightProbeUsage = sourceRenderer.lightProbeUsage;
            visualRenderer.reflectionProbeUsage = sourceRenderer.reflectionProbeUsage;

            sourceRenderer.enabled = false;
            return visualObject.transform;
        }

        private bool IsPointerOverUI()
        {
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

        public bool TryCreateQuestStep(out QuestStep questStep)
        {
            ToolStats stats = ToolProgression.GetStats(requiredTool);
            questStep = QuestStep.CreateCollectItem(resourceItem, Mathf.Max(1, stats.SafeMaxYield), 150);
            return questStep != null;
        }
    }
}
