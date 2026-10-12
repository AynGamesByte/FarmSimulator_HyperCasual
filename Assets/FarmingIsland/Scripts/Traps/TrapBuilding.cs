using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Collider))]
    public sealed class TrapBuilding : MonoBehaviour
    {
        private const float ProductionRefreshInterval = 0.25f;
        private const int LegacyPassiveSlotCapacity = 5;
        private const string WindowResourcePath = "UI/TrapWindow";

        [Header("Configuration")]
        [SerializeField] private BuildSite requiredBuildSite;
        [SerializeField] private TrapConfig config;

        [Header("UI")]
        [SerializeField] private TrapWindow windowPrefab;
        [SerializeField] private TrapWindow existingWindow;

        [Header("Interaction")]
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private Vector3 collectionPopupOffset = new Vector3(0f, 2f, 0f);

        private PlayerController currentPlayer;
        private TrapWindow activeWindow;
        private TrapBuildingProgressData progressData;
        private float productionRefreshTimer;
        private bool progressLoaded;

        public TrapConfig Config => config;
        public int StoredCount
        {
            get
            {
                EnsureReady();
                return CountStoredItems();
            }
        }
        public int SlotCapacity => config != null
            ? config.GetSlotCapacity(GetUpgradeLevel(
                TrapUpgradeType.SlotCapacity))
            : 1;
        public int CollectionSlotCount
        {
            get
            {
                EnsureReady();
                int capacity = SlotCapacity;
                if (progressData == null || progressData.SlotItemIds == null)
                    return capacity;

                // Keep already saved loot beyond the new limit collectable.
                for (int i = progressData.SlotItemIds.Count - 1; i >= capacity; i--)
                {
                    if (!string.IsNullOrEmpty(progressData.SlotItemIds[i]))
                        return i + 1;
                }

                return capacity;
            }
        }
        public float RareChance => config != null
            ? config.GetRareChance(GetUpgradeLevel(
                TrapUpgradeType.RareChance))
            : 0f;
        public float ProductionSeconds => config != null
            ? config.GetProductionSeconds(GetUpgradeLevel(
                TrapUpgradeType.ProductionTime))
            : 180f;
        public bool IsFull => StoredCount >= SlotCapacity;
        public float ProductionProgress01
        {
            get
            {
                EnsureReady();
                if (IsFull || progressData == null)
                    return 1f;

                return Mathf.Clamp01(
                    progressData.ProductionProgressSeconds
                    / Mathf.Max(1f, ProductionSeconds));
            }
        }
        public float RemainingProductionSeconds
        {
            get
            {
                EnsureReady();
                if (IsFull || progressData == null)
                    return 0f;

                return Mathf.Max(
                    0f,
                    ProductionSeconds
                    - progressData.ProductionProgressSeconds);
            }
        }

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;
        }

        private System.Collections.IEnumerator Start()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            SubscribeToEvents();
            EnsureReady();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void OnDisable()
        {
            PlayerInteraction.Unregister(this);
            CloseWindow();
        }

        private void Update()
        {
            if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded) return;
            if (!CanUseTrap())
                return;

            productionRefreshTimer -= Time.unscaledDeltaTime;
            if (productionRefreshTimer > 0f)
                return;

            productionRefreshTimer = ProductionRefreshInterval;
            EnsureReady();
            RefreshWindow();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
                return;

            currentPlayer = other.GetComponent<PlayerController>();
            TryRegisterInteraction();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player"))
                return;

            PlayerController leavingPlayer =
                other.GetComponent<PlayerController>();
            if (currentPlayer != null && leavingPlayer != currentPlayer)
                return;

            PlayerInteraction.Unregister(this);
            CloseWindow();
            currentPlayer = null;
        }

        public ItemData GetSlotItem(int slotIndex)
        {
            EnsureReady();
            if (progressData == null
                || slotIndex < 0
                || slotIndex >= progressData.SlotItemIds.Count)
            {
                return null;
            }

            string itemId = progressData.SlotItemIds[slotIndex];
            return string.IsNullOrEmpty(itemId)
                ? null
                : ItemDatabase.GetItemDataById(itemId);
        }

        public bool IsSlotRare(int slotIndex)
        {
            ItemData item = GetSlotItem(slotIndex);
            return item != null
                && config != null
                && config.IsRare(item.ItemId);
        }

        public int GetUpgradeLevel(TrapUpgradeType type)
        {
            LoadProgress();
            if (progressData == null)
                return 1;

            return progressData.GetUpgradeLevel(type);
        }

        public TrapUpgradeLevel GetCurrentUpgrade(
            TrapUpgradeType type)
        {
            return config != null
                ? config.GetLevel(type, GetUpgradeLevel(type))
                : null;
        }

        public TrapUpgradeLevel GetNextUpgrade(
            TrapUpgradeType type)
        {
            return config != null
                ? config.GetNextLevel(type, GetUpgradeLevel(type))
                : null;
        }

        public bool TryCollectSlot(
            int slotIndex,
            Inventory inventory,
            out ItemData collectedItem)
        {
            collectedItem = null;
            EnsureReady();

            if (!CanUseTrap()
                || progressData == null
                || inventory == null
                || slotIndex < 0
                || slotIndex >= progressData.SlotItemIds.Count)
            {
                return false;
            }

            string itemId = progressData.SlotItemIds[slotIndex];
            if (string.IsNullOrEmpty(itemId))
                return false;

            collectedItem = ItemDatabase.GetItemDataById(itemId);
            if (collectedItem == null)
                return false;

            if (!inventory.CanAddItem(itemId, 1))
            {
                UIManager.Instance?.ShowInventoryFullMessage();
                collectedItem = null;
                return false;
            }

            if (!inventory.AddItem(itemId, 1))
            {
                collectedItem = null;
                return false;
            }

            progressData.SlotItemIds[slotIndex] = string.Empty;
            ReportLegacyCollection(itemId);
            MarkProgressChanged();
            AudioManager.Instance?.PlaySFX(AudioID.Pop);
            RefreshWindow();
            return true;
        }

        public bool TryCollectAll(
            Inventory inventory,
            List<int> collectedSlotIndices = null)
        {
            EnsureReady();
            collectedSlotIndices?.Clear();
            if (!CanUseTrap()
                || progressData == null
                || inventory == null)
            {
                return false;
            }

            int capacity = progressData.SlotItemIds.Count;
            bool hadStoredItem = false;
            bool leftStoredItem = false;
            int collectedCount = 0;
            for (int i = 0;
                 i < capacity && i < progressData.SlotItemIds.Count;
                 i++)
            {
                string itemId = progressData.SlotItemIds[i];
                if (string.IsNullOrEmpty(itemId))
                    continue;

                hadStoredItem = true;
                if (inventory.GetAddableAmount(itemId, 1) <= 0
                    || !inventory.AddItem(itemId, 1))
                {
                    leftStoredItem = true;
                    continue;
                }

                progressData.SlotItemIds[i] = string.Empty;
                ReportLegacyCollection(itemId);
                collectedSlotIndices?.Add(i);
                collectedCount++;
            }

            if (!hadStoredItem)
                return false;

            if (leftStoredItem)
                UIManager.Instance?.ShowInventoryFullMessage();

            if (collectedCount <= 0)
                return false;

            MarkProgressChanged();
            AudioManager.Instance?.PlaySFX(AudioID.Pop);
            RefreshWindow();
            return true;
        }

        private void ReportLegacyCollection(string itemId)
        {
            if (config == null || config.LegacyResourceItem == null)
                return;

            QuestEvents.ReportPlayerItemProgress(QuestType.CollectItem, itemId, 1);
            UIManager.Instance?.ShowHarvestPopup(
                ItemDatabase.GetItemDataById(itemId),
                1,
                transform.TransformPoint(collectionPopupOffset));
        }

        public bool TryUpgrade(
            TrapUpgradeType type,
            Inventory inventory)
        {
            EnsureReady();
            if (!CanUseTrap()
                || progressData == null
                || config == null
                || inventory == null)
            {
                return false;
            }

            TrapUpgradeLevel next = GetNextUpgrade(type);
            if (next == null)
                return false;

            if (!next.HasEnough(inventory))
            {
                UIManager.Instance?.ShowNotEnoughResourcesMessage();
                AudioManager.Instance?.PlaySFX(AudioID.UI_Decline);
                return false;
            }

            float oldProductionSeconds = ProductionSeconds;
            if (!next.Spend(inventory))
                return false;

            progressData.SetUpgradeLevel(type, next.Level);

            if (type == TrapUpgradeType.ProductionTime
                && oldProductionSeconds > 0f)
            {
                float progressRatio = Mathf.Clamp01(
                    progressData.ProductionProgressSeconds
                    / oldProductionSeconds);
                progressData.ProductionProgressSeconds =
                    ProductionSeconds * progressRatio;
            }

            EnsureSlotCount();
            MarkProgressChanged();
            RefreshWindow();
            return true;
        }

        public void CloseWindow()
        {
            bool wasOpen = activeWindow != null
                && activeWindow.gameObject.activeSelf;

            if (activeWindow != null)
                activeWindow.Hide();

            if (wasOpen && currentPlayer != null)
                currentPlayer.IsControllable = true;

            currentPlayer = null;

            PlayerInteraction.Resume(this);
        }

        private void EnsureReady()
        {
            if (!CanUseTrap())
                return;

            LoadProgress();
            UpdateProduction();
        }

        private void UpdateProduction()
        {
            if (progressData == null || config == null)
                return;

            EnsureSlotCount();

            long nowTicks = DateTime.UtcNow.Ticks;
            if (progressData.LastUpdateUtcTicks <= 0L
                || progressData.LastUpdateUtcTicks > nowTicks)
            {
                progressData.LastUpdateUtcTicks = nowTicks;
                SaveManager.Instance?.MarkDirty();
                return;
            }

            double elapsedSeconds = new TimeSpan(
                nowTicks - progressData.LastUpdateUtcTicks)
                .TotalSeconds;
            progressData.LastUpdateUtcTicks = nowTicks;

            if (CountStoredItems() >= SlotCapacity)
            {
                progressData.ProductionProgressSeconds = 0f;
                return;
            }

            if (elapsedSeconds > 0d) SaveManager.Instance?.MarkDirty();
            progressData.ProductionProgressSeconds += Mathf.Max(
                0f,
                (float)elapsedSeconds);

            float interval = Mathf.Max(1f, ProductionSeconds);
            int remainingSlots = Mathf.Max(
                0,
                SlotCapacity - CountStoredItems());
            int completedCycles = Mathf.Min(
                remainingSlots,
                Mathf.FloorToInt(
                    progressData.ProductionProgressSeconds
                    / interval));

            for (int i = 0; i < completedCycles; i++)
            {
                if (!TryFillFirstEmptySlot())
                    break;

                progressData.ProductionProgressSeconds -= interval;
            }

            if (CountStoredItems() >= SlotCapacity)
                progressData.ProductionProgressSeconds = 0f;
        }

        private bool TryFillFirstEmptySlot()
        {
            ItemData loot = config.RollLoot(RareChance);
            if (loot == null)
                return false;

            for (int i = 0; i < SlotCapacity; i++)
            {
                if (!string.IsNullOrEmpty(progressData.SlotItemIds[i]))
                    continue;

                progressData.SlotItemIds[i] = loot.ItemId;
                return true;
            }

            return false;
        }

        private int CountStoredItems()
        {
            if (progressData == null || progressData.SlotItemIds == null)
                return 0;

            int count = 0;
            int capacity = progressData.SlotItemIds.Count;
            for (int i = 0; i < capacity; i++)
            {
                if (!string.IsNullOrEmpty(progressData.SlotItemIds[i]))
                    count++;
            }

            return count;
        }

        private void EnsureSlotCount()
        {
            if (progressData == null)
                return;

            progressData.EnsureDefaults();
            int capacity = SlotCapacity;
            while (progressData.SlotItemIds.Count < capacity)
                progressData.SlotItemIds.Add(string.Empty);
        }

        private void LoadProgress()
        {
            if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded) return;
            if (progressLoaded || !CanUseTrap())
                return;

            progressLoaded = true;
            BuildingProgressData buildingProgress =
                IslandManager.Instance != null
                    ? IslandManager.Instance.LoadBuildingProgressData()
                    : null;

            if (buildingProgress != null)
            {
                buildingProgress.EnsureDefaults();
                progressData = FindProgressData(buildingProgress);
            }

            if (progressData == null)
            {
                progressData = CreateInitialProgress(
                    buildingProgress,
                    DateTime.UtcNow.Ticks);
                buildingProgress?.TrapBuildings.Add(progressData);
            }

            progressData.EnsureDefaults();
            // Old apiary/crab saves reached six slots at their second level.
            if (config.LegacyResourceItem != null
                && progressData.SlotCapacityLevel == 2
                && progressData.SlotItemIds.Count == 6)
            {
                progressData.SlotCapacityLevel = 3;
            }
            progressData.SlotCapacityLevel = Mathf.Min(
                progressData.SlotCapacityLevel,
                config.GetMaxLevel(TrapUpgradeType.SlotCapacity));
            EnsureSlotCount();
        }

        private TrapBuildingProgressData CreateInitialProgress(
            BuildingProgressData buildingProgress,
            long nowTicks)
        {
            var initial = new TrapBuildingProgressData(ResolveTrapId(), nowTicks);
            if (config == null
                || string.IsNullOrEmpty(config.LegacyProducerId)
                || config.LegacyResourceItem == null)
            {
                return initial;
            }

            // Import the old timestamp only when no slotted trap save exists.
            float interval = config.GetProductionSeconds(1);
            int capacity = config.GetSlotCapacity(1);
            long lastCollectionTicks = nowTicks
                - (long)(interval * TimeSpan.TicksPerSecond);
            if (buildingProgress != null && buildingProgress.PassiveResources != null)
            {
                for (int i = 0; i < buildingProgress.PassiveResources.Count; i++)
                {
                    PassiveResourceProgressData legacy = buildingProgress.PassiveResources[i];
                    if (legacy != null && legacy.ProducerId == config.LegacyProducerId)
                    {
                        lastCollectionTicks = legacy.LastCollectionUtcTicks;
                        capacity = LegacyPassiveSlotCapacity;
                        break;
                    }
                }
            }

            double elapsed = new TimeSpan(Math.Max(0L, nowTicks - lastCollectionTicks))
                .TotalSeconds;
            int completed = (int)Math.Min(capacity, Math.Floor(elapsed / interval));
            for (int i = 0; i < completed; i++)
                initial.SlotItemIds.Add(config.LegacyResourceItem.ItemId);

            initial.ProductionProgressSeconds = completed >= capacity
                ? 0f
                : (float)(elapsed - completed * interval);
            return initial;
        }

        private TrapBuildingProgressData FindProgressData(
            BuildingProgressData buildingProgress)
        {
            if (buildingProgress == null
                || buildingProgress.TrapBuildings == null)
            {
                return null;
            }

            string id = ResolveTrapId();
            for (int i = 0; i < buildingProgress.TrapBuildings.Count; i++)
            {
                TrapBuildingProgressData candidate =
                    buildingProgress.TrapBuildings[i];
                if (candidate != null && candidate.TrapId == id)
                    return candidate;
            }

            return null;
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null || progressData == null)
                return;

            UpdateProduction();
            gameData.EnsureDefaults();

            BuildingProgressData buildingProgress = gameData.BuildingProgress;
            TrapBuildingProgressData saved = FindProgressData(
                buildingProgress);
            if (saved == null)
            {
                buildingProgress.TrapBuildings.Add(progressData);
                return;
            }

            saved.CopyFrom(progressData);
        }

        private void MarkProgressChanged()
        {
            if (IslandManager.Instance != null)
                IslandManager.Instance.RequestSaveCheckpoint();
        }

        private void SubscribeToEvents()
        {
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnSaveGame += SaveProgress;

            if (BuildingManager.Instance != null)
                BuildingManager.Instance.OnChanged += HandleBuildingsChanged;
        }

        private void UnsubscribeFromEvents()
        {
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnSaveGame -= SaveProgress;

            if (BuildingManager.Instance != null)
                BuildingManager.Instance.OnChanged -= HandleBuildingsChanged;
        }

        private void HandleBuildingsChanged()
        {
            EnsureReady();
            TryRegisterInteraction();
        }

        private bool CanUseTrap()
        {
            if (config == null)
                return false;

            if (requiredBuildSite == null || requiredBuildSite.IsBuilt)
                return true;

            return BuildingManager.Instance != null
                && BuildingManager.Instance.IsSiteBuilt(
                    requiredBuildSite.SiteId);
        }

        private void TryRegisterInteraction()
        {
            if (currentPlayer == null || !CanUseTrap())
                return;

            PlayerController interactionPlayer = currentPlayer;
            PlayerInteraction.Register(
                this,
                interactionPlayer,
                interactionPoint,
                () => config != null
                    ? config.InteractionLabel
                    : LocalizationManager.Tr(
                        "ui.trap.open",
                        "Open trap"),
                () =>
                {
                    currentPlayer = interactionPlayer;
                    OpenWindow();
                });
        }

        private void OpenWindow()
        {
            if (currentPlayer == null || !CanUseTrap())
            {
                PlayerInteraction.Resume(this);
                return;
            }

            TrapWindow window = GetWindow();
            if (window == null)
            {
                PlayerInteraction.Resume(this);
                return;
            }

            EnsureReady();
            activeWindow = window;
            currentPlayer.IsControllable = false;

            if (UIManager.Instance != null)
                UIManager.Instance.ReleaseJoystick();

            activeWindow.transform.SetAsLastSibling();
            activeWindow.Show(this, currentPlayer);
            if (currentPlayer != null)
                currentPlayer.IsControllable = false;
        }

        private TrapWindow GetWindow()
        {
            if (existingWindow != null)
                return existingWindow;

            if (activeWindow != null)
                return activeWindow;

            if (UIManager.Instance != null)
            {
                existingWindow = UIManager.Instance
                    .GetComponentInChildren<TrapWindow>(true);
                if (existingWindow != null)
                    return existingWindow;
            }

            existingWindow = FindFirstObjectByType<TrapWindow>(
                FindObjectsInactive.Include);
            if (existingWindow != null)
                return existingWindow;

            TrapWindow prefab = windowPrefab;
            if (prefab == null)
                prefab = Resources.Load<TrapWindow>(WindowResourcePath);

            if (prefab == null)
            {
                Debug.LogWarning(
                    "Trap window is not assigned and the shared UI prefab was not found.");
                return null;
            }

            Transform parent = UIManager.Instance != null
                ? UIManager.Instance.UiRoot
                : null;
            activeWindow = Instantiate(prefab, parent);
            return activeWindow;
        }

        private void RefreshWindow()
        {
            if (activeWindow != null
                && activeWindow.gameObject.activeInHierarchy)
            {
                activeWindow.Refresh();
            }
        }

        private string ResolveTrapId()
        {
            if (config != null && !string.IsNullOrWhiteSpace(config.TrapId))
                return config.TrapId;

            if (requiredBuildSite != null)
                return requiredBuildSite.SiteId;

            return gameObject.name;
        }

#if UNITY_EDITOR
        public void ConfigureEditor(
            BuildSite buildSite,
            TrapConfig trapConfig,
            TrapWindow trapWindowPrefab)
        {
            requiredBuildSite = buildSite;
            config = trapConfig;
            windowPrefab = trapWindowPrefab;
        }
#endif
    }
}
