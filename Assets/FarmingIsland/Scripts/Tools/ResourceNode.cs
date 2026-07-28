using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Collider))]
    public class ResourceNode : MonoBehaviour, IQuestContentSource
    {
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

        [Header("Temporary Visual")]
        [SerializeField] private Transform visualRoot;
        [SerializeField, Range(0.05f, 0.95f)] private float minimumHitScale = 0.35f;
        [SerializeField, Min(0.05f)] private float respawnGrowSeconds = 0.45f;
        [SerializeField] private Vector3 popupOffset = new Vector3(0f, 1.5f, 0f);

        private PlayerController currentPlayer;
        private Transform runtimeVisualRoot;
        private Renderer sourceRenderer;
        private Vector3 originalVisualScale = Vector3.one;
        private NodeState state = NodeState.Active;
        private int currentDurability;
        private bool isGathering;
        private bool isPointerHeld;
        private float nextInventoryFullMessageTime;

        public ItemData ResourceItem => resourceItem;
        public ToolType RequiredTool => requiredTool;
        public int MaxDurability => Mathf.Max(1, maxDurability);
        public int CurrentDurability => Mathf.Clamp(currentDurability, 0, MaxDurability);
        public float Durability01 => MaxDurability > 0 ? (float)CurrentDurability / MaxDurability : 0f;
        public bool IsDepleted => state != NodeState.Active;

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
            if (sourceRenderer != null)
                sourceRenderer.enabled = true;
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
            isPointerHeld = false;
            currentPlayer = null;
        }

        private void Update()
        {
            if (currentPlayer == null || !currentPlayer.IsControllable || state != NodeState.Active)
                return;

            if (IsPointerOverUI())
            {
                if (!Input.GetMouseButton(0))
                    isPointerHeld = false;

                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                isPointerHeld = true;
                TryStartGathering();
            }

            if (Input.GetMouseButtonUp(0))
                isPointerHeld = false;

            if (isPointerHeld && !isGathering)
                TryStartGathering();
        }

        private void TryStartGathering()
        {
            if (currentPlayer == null || isGathering || currentPlayer.IsWorking || state != NodeState.Active)
                return;

            if (resourceItem == null)
            {
                Debug.LogWarning($"{name} has no resource item assigned.");
                return;
            }

            ToolStats stats = ToolProgression.GetStats(requiredTool);
            int damage = stats.SafeDamage;
            int appliedDamage = Mathf.Min(damage, currentDurability);
            int rewardAmount = RollHitReward(stats, appliedDamage);

            if (rewardAmount > 0)
            {
                int addableAmount = currentPlayer.Inventory.GetAddableAmount(resourceItem.ItemId, rewardAmount);
                if (addableAmount <= 0)
                {
                    if (UIManager.Instance != null && Time.unscaledTime >= nextInventoryFullMessageTime)
                    {
                        UIManager.Instance.ShowInventoryFullMessage();
                        nextInventoryFullMessageTime = Time.unscaledTime + 0.5f;
                    }

                    return;
                }

                rewardAmount = addableAmount;
            }

            float hitDuration = 1f / stats.SafeSpeed;
            StartCoroutine(GatherRoutine(appliedDamage, rewardAmount, hitDuration));
        }

        private IEnumerator GatherRoutine(int damage, int rewardAmount, float hitDuration)
        {
            PlayerController player = currentPlayer;
            if (player == null) yield break;

            isGathering = true;
            yield return player.PlayResourceGatherAction(requiredTool, hitDuration);

            if (state == NodeState.Active)
                ApplyHit(player, damage, rewardAmount);

            isGathering = false;
        }

        private void ApplyHit(PlayerController player, int damage, int rewardAmount)
        {
            currentDurability = Mathf.Max(0, currentDurability - Mathf.Max(1, damage));
            ApplyDurabilityVisual();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Pop);

            Vibration.Vibrate();

            if (rewardAmount > 0)
            {
                bool added = player.Inventory.AddItem(resourceItem.ItemId, rewardAmount);
                if (added && UIManager.Instance != null)
                    UIManager.Instance.ShowHarvestPopup(resourceItem, rewardAmount, transform.TransformPoint(popupOffset));
            }

            if (currentDurability > 0)
                return;

            StartCoroutine(RespawnRoutine());
        }

        private static int RollHitReward(ToolStats stats, int appliedDamage)
        {
            int rewardAmount = 0;
            int rewardRolls = Mathf.Max(1, appliedDamage);

            for (int i = 0; i < rewardRolls; i++)
                rewardAmount += Random.Range(stats.SafeMinYield, stats.SafeMaxYield + 1);

            return rewardAmount;
        }

        private IEnumerator RespawnRoutine()
        {
            state = NodeState.Depleted;

            if (runtimeVisualRoot != null)
                runtimeVisualRoot.gameObject.SetActive(false);

            yield return new WaitForSeconds(Mathf.Max(0.1f, respawnSeconds));

            state = NodeState.Respawning;
            currentDurability = MaxDurability;

            if (runtimeVisualRoot != null)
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

        private void ApplyDurabilityVisual()
        {
            if (runtimeVisualRoot == null) return;

            float scaleFactor = Mathf.Lerp(minimumHitScale, 1f, Durability01);
            runtimeVisualRoot.localScale = originalVisualScale * scaleFactor;
        }

        private void PrepareVisualRoot()
        {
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

            if (runtimeVisualRoot != null)
                originalVisualScale = runtimeVisualRoot.localScale;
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
