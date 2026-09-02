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
        private static readonly HashSet<PlayerController> GatheringPlayers = new HashSet<PlayerController>();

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

        [Header("Tree Feedback")]
        [SerializeField, Min(0.01f)] private float hitShakeDuration = 0.18f;
        [SerializeField, Min(0f)] private float hitShakeStrength = 4f;
        [SerializeField, Min(1)] private int hitShakeVibrato = 8;
        [SerializeField, Range(0f, 180f)] private float hitShakeRandomness = 30f;

        private PlayerController currentPlayer;
        private Transform runtimeVisualRoot;
        private Renderer sourceRenderer;
        private Vector3 originalVisualScale = Vector3.one;
        private Quaternion originalVisualRotation = Quaternion.identity;
        private NodeState state = NodeState.Active;
        private int currentDurability;
        private bool isGathering;
        private float nextInventoryFullMessageTime;
        private Coroutine partialRecoveryCoroutine;
        private PlayerController gatheringPlayerClaim;

        private bool HasSegmentedVisual => durabilitySections != null && durabilitySections.Length > 0;

        public ItemData ResourceItem => resourceItem;
        public ToolType RequiredTool => requiredTool;
        public int MaxDurability => Mathf.Max(1, maxDurability);
        public int CurrentDurability => Mathf.Clamp(currentDurability, 0, MaxDurability);
        public float Durability01 => MaxDurability > 0 ? (float)CurrentDurability / MaxDurability : 0f;
        public bool IsDepleted => state != NodeState.Active;

        private bool SupportsMultiHit => requiredTool == ToolType.Axe || requiredTool == ToolType.Pickaxe;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ActiveNodes.Clear();
            GatheringPlayers.Clear();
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

            if (sourceRenderer != null)
                sourceRenderer.enabled = true;
        }

        private void OnDisable()
        {
            ActiveNodes.Remove(this);
            ReleaseGatheringClaim();
            partialRecoveryCoroutine = null;
            ResetHitShake();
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
                currentPlayer.SetResourceToolContext(requiredTool);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (currentPlayer == null) return;

            currentPlayer.ClearResourceToolContext(requiredTool);
            currentPlayer = null;
        }

        private void Update()
        {
            if (currentPlayer == null || !currentPlayer.IsControllable)
                return;

            if (!Input.GetMouseButton(0) || IsPointerOverUI())
                return;

            if (!isGathering)
                TryStartGathering();
        }

        private void TryStartGathering()
        {
            if (currentPlayer == null || isGathering || currentPlayer.IsWorking ||
                GatheringPlayers.Contains(currentPlayer))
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
                ShowInventoryFullMessage();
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
                int addableAmount = player.Inventory.GetAddableAmount(resourceItem.ItemId, rewardAmount);
                if (addableAmount <= 0)
                    return false;

                rewardAmount = addableAmount;
            }

            CancelPartialRecovery();
            ApplyHit(player, appliedDamage, rewardAmount, playSharedFeedback);
            return true;
        }

        private void ApplyHit(
            PlayerController player,
            int damage,
            int rewardAmount,
            bool playSharedFeedback)
        {
            int durabilityBeforeHit = CurrentDurability;
            currentDurability = Mathf.Max(0, currentDurability - Mathf.Max(1, damage));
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
            List<ResourceNode> targets = new List<ResourceNode>();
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
                runtimeVisualRoot.gameObject.SetActive(false);

            float delay = SupportsMultiHit ? resourceRecoveryDelay : respawnSeconds;
            yield return new WaitForSeconds(Mathf.Max(0.1f, delay));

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
            yield return new WaitForSeconds(Mathf.Max(0.1f, resourceRecoveryDelay));

            if (state != NodeState.Active || currentDurability <= 0 || currentDurability >= MaxDurability)
            {
                partialRecoveryCoroutine = null;
                yield break;
            }

            state = NodeState.Respawning;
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

                int sectionToAnimate = -1;
                if (animateHiddenSections && durabilityBeforeHit > CurrentDurability)
                {
                    int hitIndex = Mathf.Clamp(
                        durabilitySections.Length - durabilityBeforeHit,
                        0,
                        durabilitySections.Length - 1);
                    sectionToAnimate = hitIndex;
                }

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
                    else if (i == sectionToAnimate && section.gameObject.activeSelf)
                    {
                        StartCoroutine(ScaleSectionAndDisable(
                            section,
                            section.localScale,
                            Mathf.Max(0.01f, sectionHideSeconds)));
                    }
                    else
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
            if (requiredTool != ToolType.Axe || runtimeVisualRoot == null || hitShakeStrength <= 0f)
                return;

            runtimeVisualRoot.DOKill();
            runtimeVisualRoot.localRotation = originalVisualRotation;
            runtimeVisualRoot
                .DOShakeRotation(
                    Mathf.Max(0.01f, hitShakeDuration),
                    hitShakeStrength,
                    Mathf.Max(1, hitShakeVibrato),
                    hitShakeRandomness,
                    true)
                .SetEase(Ease.OutQuad)
                .OnComplete(ResetVisualRotation);
        }

        private void ResetHitShake()
        {
            if (runtimeVisualRoot == null) return;

            runtimeVisualRoot.DOKill();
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

        private static IEnumerator ScaleSectionAndDisable(
            Transform section,
            Vector3 from,
            float duration)
        {
            yield return ScaleSection(section, from, Vector3.zero, duration);
            if (section != null)
                section.gameObject.SetActive(false);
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
