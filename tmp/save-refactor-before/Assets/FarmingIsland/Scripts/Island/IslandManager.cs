using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    public class IslandManager : MonoBehaviour
    {
        public static IslandManager Instance { get; private set; }

        public event System.Action<int> OnCoinChanged;
        public event System.Action<int> OnDiamondsChanged;
        public event System.Action<string, int> OnCoreResourceChanged;
        public event System.Action OnAutoSellEntitlementChanged;
        public event System.Action<GameData> OnSaveGame;

        #region Serialized Fields
        [Header("Settings")]
        [SerializeField, Tooltip("The size of each island, used to determine spacing and placement.")]
        private int islandSize = 8;

        [SerializeField, Tooltip("The base price for unlocking an island, which increases with each subsequent purchase.")]
        private int baseUnlockPrice = 100;

        [SerializeField, Tooltip("The factor by which the unlock price increases for each island.")]
        private float unlockGrowthFactor = 1.1f;

        [SerializeField, Tooltip("The starting amount of money the player begins with.")]
        private int startingMoney = 500;

        [SerializeField, Min(5f), Tooltip("Seconds between full progress checkpoints.")]
        private float autosaveIntervalSeconds = 30f;

        [Header("References")]
        [SerializeField, Tooltip("List of meshes used to represent different island configurations.")]
        private List<Mesh> islandMeshes;

        [SerializeField, Tooltip("List of meshes used to represent different road configurations connecting islands.")]
        private List<Mesh> roadMeshes;

        [SerializeField, Tooltip("Prefab used to display purchasing option when an island is available for unlocking.")]
        private Purchaser purchaserPrefab;

#if UNITY_EDITOR
        [Header("Editor Tool")]
        [SerializeField, Tooltip("Whether to draw road connections between islands in the editor for debugging.")]
        private bool drawRoads = true;
#endif
        #endregion

        #region Private Fields
        private string saveFileName;
        private GameData data;

        private List<Island> islands = new List<Island>();
        private List<bool> authoredIslandUnlocks = new List<bool>();

        private Dictionary<Vector3Int, Island> islandGrid = new Dictionary<Vector3Int, Island>();
        private Dictionary<Vector3Int, Purchaser> activePurchasers = new Dictionary<Vector3Int, Purchaser>();
        private bool isReloadingFromCloudSave;
        private bool saveCheckpointPending;
        private bool isSaving;
        private string lastSyncedGameplayJson;
        private string lastQueuedGameplayJson;
        private int pendingCloudSyncCount;
        private Coroutine autosaveCoroutine;

        private readonly Dictionary<int, int> tileIndexMap = new Dictionary<int, int>
        {
            { 2, 1 }, { 8, 2 }, { 10, 3 }, { 11, 4 }, { 16, 5 },
            { 18, 6 }, { 22, 7 }, { 24, 8 }, { 26, 9 }, { 27, 10 },
            { 30, 11 }, { 31, 12 }, { 64, 13 }, { 66, 14 }, { 72, 15 },
            { 74, 16 }, { 75, 17 }, { 80, 18 }, { 82, 19 }, { 86, 20 },
            { 88, 21 }, { 90, 22 }, { 91, 23 }, { 94, 24 }, { 95, 25 },
            { 104, 26 }, { 106, 27 }, { 107, 28 }, { 120, 29 }, { 122, 30 },
            { 123, 31 }, { 126, 32 }, { 127, 33 }, { 208, 34 }, { 210, 35 },
            { 214, 36 }, { 216, 37 }, { 218, 38 }, { 219, 39 }, { 222, 40 },
            { 223, 41 }, { 248, 42 }, { 250, 43 }, { 251, 44 }, { 254, 45 },
            { 255, 46 }, { 0, 47 }
        };

        // Frozen order used by saves created before GameData v6. Coordinates
        // identify the original Level01 zones without relying on hierarchy order.
        private static readonly Vector2Int[] LegacyIslandPositionsV5 =
        {
            new Vector2Int(8, 0), new Vector2Int(0, 0),
            new Vector2Int(0, 8), new Vector2Int(8, 8),
            new Vector2Int(0, 16), new Vector2Int(-8, 16),
            new Vector2Int(-8, 8), new Vector2Int(-8, 0),
            new Vector2Int(-8, -8), new Vector2Int(8, 16),
            new Vector2Int(16, 16), new Vector2Int(16, 8),
            new Vector2Int(16, 0), new Vector2Int(16, -8),
            new Vector2Int(8, -8), new Vector2Int(0, -8),
            new Vector2Int(24, 0), new Vector2Int(32, 0),
            new Vector2Int(32, 8), new Vector2Int(32, -8),
            new Vector2Int(40, 0), new Vector2Int(40, -8),
            new Vector2Int(40, 8), new Vector2Int(56, 16),
            new Vector2Int(48, 0), new Vector2Int(48, 8),
            new Vector2Int(48, 16), new Vector2Int(56, 8),
            new Vector2Int(56, 0), new Vector2Int(56, -8),
            new Vector2Int(56, -16), new Vector2Int(64, -24),
            new Vector2Int(56, -24), new Vector2Int(48, -24),
            new Vector2Int(40, -24), new Vector2Int(40, -32),
            new Vector2Int(32, -24), new Vector2Int(48, -32),
            new Vector2Int(56, -32), new Vector2Int(64, -32),
            new Vector2Int(32, -32), new Vector2Int(32, -40),
            new Vector2Int(40, -40), new Vector2Int(48, -40),
            new Vector2Int(56, -40), new Vector2Int(8, 24),
            new Vector2Int(8, 32), new Vector2Int(0, 32),
            new Vector2Int(-8, 32), new Vector2Int(0, 40),
            new Vector2Int(0, 48), new Vector2Int(8, 40),
            new Vector2Int(16, 40), new Vector2Int(8, 48),
            new Vector2Int(16, 48), new Vector2Int(24, 40),
            new Vector2Int(24, 48), new Vector2Int(8, -16),
            new Vector2Int(8, -24), new Vector2Int(16, -24),
            new Vector2Int(0, -24), new Vector2Int(-8, -24),
            new Vector2Int(8, -32), new Vector2Int(16, -32),
            new Vector2Int(0, -32), new Vector2Int(-8, -32),
            new Vector2Int(0, -40), new Vector2Int(8, -40),
            new Vector2Int(16, -40), new Vector2Int(-16, 8),
            new Vector2Int(-24, 8), new Vector2Int(-24, 16),
            new Vector2Int(-24, 0), new Vector2Int(-32, 8),
            new Vector2Int(-32, 16), new Vector2Int(-32, 0),
            new Vector2Int(-40, 8), new Vector2Int(-32, -8),
            new Vector2Int(-40, 0), new Vector2Int(-40, -8),
            new Vector2Int(-40, 16), new Vector2Int(-48, 16),
            new Vector2Int(-48, 8), new Vector2Int(-32, -16),
            new Vector2Int(-32, -24), new Vector2Int(-40, -24),
            new Vector2Int(-24, -24), new Vector2Int(-24, -32),
            new Vector2Int(-32, -32), new Vector2Int(-40, -32),
            new Vector2Int(-48, -24), new Vector2Int(-48, -32),
            new Vector2Int(-56, -32), new Vector2Int(-48, -40),
            new Vector2Int(-40, -40), new Vector2Int(-56, -24),
            new Vector2Int(-40, 24), new Vector2Int(-40, 32),
            new Vector2Int(-48, 32), new Vector2Int(-40, 40),
            new Vector2Int(-48, 40), new Vector2Int(-32, 40),
            new Vector2Int(-32, 32), new Vector2Int(-24, 32),
            new Vector2Int(-24, 40), new Vector2Int(-32, 48),
            new Vector2Int(-24, 48), new Vector2Int(8, 56),
            new Vector2Int(8, 64), new Vector2Int(0, 64),
            new Vector2Int(0, 72), new Vector2Int(8, 72),
            new Vector2Int(16, 64), new Vector2Int(16, 72),
            new Vector2Int(24, 64), new Vector2Int(24, 72),
            new Vector2Int(16, 80), new Vector2Int(8, 80),
            new Vector2Int(0, 80), new Vector2Int(24, 80),
            new Vector2Int(0, 88), new Vector2Int(8, 88)
        };
        #endregion

        #region Public Properties
        public int IslandSize => islandSize;
        public bool IsGameDataLoaded => data != null;
        public bool HasPendingControlHints => data != null && data.ControlHintsState == 1;

        public void CompleteControlHints()
        {
            if (!HasPendingControlHints) return;
            data.ControlHintsState = 2;
            SaveGameNow();
        }

        public List<Island> UnlockedIslands { get; private set; } = new List<Island>();
        public int InitiallyUnlockedIslandCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < authoredIslandUnlocks.Count; i++)
                    if (authoredIslandUnlocks[i] && !islands[i].IsBridge)
                        count++;
                return count;
            }
        }

        public int UnlockedIslandCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < UnlockedIslands.Count; i++)
                    if (!UnlockedIslands[i].IsBridge)
                        count++;
                return count;
            }
        }

        public bool WasInitiallyUnlocked(Island island)
        {
            int index = islands.IndexOf(island);
            return index >= 0 && index < authoredIslandUnlocks.Count
                && authoredIslandUnlocks[index];
        }
        public List<PurchaserData> Purchasers { get; private set; } = new List<PurchaserData>();
        public List<(Vector3Int, Location)> PropLocations { get; private set; } = new List<(Vector3Int, Location)>();

        public int Coin
        {
            get => data.Coin;
            set
            {
                data.Coin = value;
                OnCoinChanged?.Invoke(value);
            }
        }

        public int Diamonds
        {
            get => data.Diamonds;
            set
            {
                data.Diamonds = Mathf.Max(0, value);
                OnDiamondsChanged?.Invoke(data.Diamonds);
            }
        }

        public bool CoreResourceInventoryMigrationCompleted =>
            data != null
            && data.CoreResources != null
            && data.CoreResources.InventoryMigrationCompleted;
        public bool IsAutoSellUnlocked =>
            (data != null
             && data.MonetizationProgress != null
             && data.MonetizationProgress.AutoSellUnlocked)
            || (GamePushService.Instance != null
                && GamePushService.Instance.HasVerifiedAutoSellPurchase);
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            Instance = this;
            islands = GetComponentsInChildren<Island>().ToList();
            authoredIslandUnlocks = islands
                .Select(island => island.IsUnlocked)
                .ToList();

            foreach (var island in islands)
            {
                Vector3Int pos = island.GetPosition();
                if (!islandGrid.ContainsKey(pos))
                {
                    islandGrid.Add(pos, island);
                }
            }

            ItemDatabase.Initialize();
            saveFileName = SceneManager.GetActiveScene().name;
            LoadGameData();
            GamePushService.Instance?.ApplyKnownPurchaseEntitlements();
            ApplyLoadedIslandVisibility();
            RegisterGamePushSaveCallbacks();
        }

        private void Start()
        {
            // Events Subscription
            islands.ForEach(island =>
            {
                island.OnActivated += () => OnIslandUnlocked(island);
            });

            // Islands Initialization
            islands.ForEach(island => RefreshIsland(island));

            AudioManager.Instance.PlayBGMPlaylist();
            autosaveCoroutine = StartCoroutine(AutosaveRoutine());
        }

        private void OnDisable()
        {
            if (autosaveCoroutine != null)
            {
                StopCoroutine(autosaveCoroutine);
                autosaveCoroutine = null;
            }

            saveCheckpointPending = false;

            if (GamePushService.Instance != null)
                GamePushService.Instance.Ready -= HandleGamePushReady;

            if (!isReloadingFromCloudSave)
                SaveGameData();

            DOTween.KillAll();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveGameData();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) SaveGameData();
        }

        private void OnApplicationQuit()
        {
            SaveGameData();
        }
        #endregion

        #region Core Logic
        private void OnIslandUnlocked(Island newlyUnlockedIsland)
        {
            // 1. Refresh the island we just bought (to update its visual mesh)
            RefreshIsland(newlyUnlockedIsland);

            // 2. Refresh neighbors to update the Coastline/Road connections of adjacent UNLOCKED islands.
            Vector3Int center = newlyUnlockedIsland.GetPosition();
            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0) continue;

                    Vector3Int neighborPos = center + new Vector3Int(x, 0, z) * islandSize;
                    if (islandGrid.TryGetValue(neighborPos, out Island neighbor))
                    {
                        RefreshIsland(neighbor);
                    }
                }
            }

            // 3. Check ALL Locked Islands.
            // Why? An island far away might have a "Constraint" that requires the island 
            // we just bought. Since it's not a neighbor, the loop above missed it.
            foreach (var island in islands)
            {
                // We only need to check Locked islands here. 
                // Unlocked islands were handled by the neighbor loop if they needed mesh updates.
                if (!island.IsUnlocked)
                {
                    RefreshIsland(island);
                }
            }

            RequestSaveCheckpoint();
        }

        private void RefreshIsland(Island island)
        {
            Vector3Int islandPos = island.GetPosition();

            // 1. Get all 8 neighbors for Tiling (Corners require diagonal data)
            var allNeighbors = CheckIslandsFast(islandPos);

            // 2. Extract ONLY Cardinal Neighbors for Colliders [North, West, East, South]
            // Indices from CheckIslandsFast: 0=NW, 1=N, 2=NE, 3=W, 4=E, 5=SW, 6=S, 7=SE
            bool[] cardinalNeighbors = new bool[]
            {
                allNeighbors[1].exists, // North
                allNeighbors[3].exists, // West
                allNeighbors[4].exists, // East
                allNeighbors[6].exists  // South
            };

            if (island.IsUnlocked)
            {
                // Keep the visual state consistent with the gameplay state.
                // This also recovers an island that was disabled by a refresh
                // while its unlock animation was still running.
                island.gameObject.SetActive(true);

                if (!UnlockedIslands.Contains(island)) UnlockedIslands.Add(island);

                RemovePurchaserAt(islandPos);

                // Update Meshes (Uses all 8 neighbors for correct corner tiling)
                int islandMeshIndex = GetIslandTileIndex(islandPos, allNeighbors);
                if (islandMeshIndex >= islandMeshes.Count) islandMeshIndex = 0;

                Mesh islandMesh = island.IsBridge ? islandMeshes[0] : islandMeshes[islandMeshIndex];

                int roadTileIndex = GetRoadTileIndex(islandPos);
                Mesh roadMesh = roadMeshes[roadTileIndex];

                // Pass the "cardinalNeighbors" array (4 items) instead of "allNeighbors" (8 items)
                island.ConfigureIsland(islandMesh, roadMesh, cardinalNeighbors);
            }
            else
            {
                island.gameObject.SetActive(false);

                // Use the cardinal check for purchasing logic (we can only buy from cardinal adjacency)
                if (cardinalNeighbors.Any(x => x))
                {
                    if (island.Constraint != null && !island.Constraint.IsUnlocked) return;

                    int price = CalculateIslandPrice(island.transform.GetSiblingIndex());
                    SpawnPurchaserFor(island, price);
                }
                else
                {
                    RemovePurchaserAt(islandPos);
                }
            }
        }

        private void SpawnPurchaserFor(Island island, int price)
        {
            Vector3Int pos = island.GetPosition();

            if (activePurchasers.ContainsKey(pos)) return;

            var purchaser = Instantiate(purchaserPrefab, pos, Quaternion.identity);
            var newPurchaserData = new PurchaserData(pos, price);

            purchaser.Init(island, price, newPurchaserData);

            activePurchasers.Add(pos, purchaser);
            Purchasers.Add(newPurchaserData);
        }

        private void RemovePurchaserAt(Vector3Int position)
        {
            if (activePurchasers.TryGetValue(position, out Purchaser purchaser))
            {
                if (purchaser != null) Destroy(purchaser.gameObject);
                activePurchasers.Remove(position);

                // Also sync the data list
                Purchasers.RemoveAll(p => p.Position == position);
            }
        }

        private int GetIslandTileIndex(Vector3Int position, (bool exists, bool isBridge)[] adj = null)
        {
            int index = 0;

            // If we didn't pass cached neighbors, calculate them now
            if (adj == null) adj = CheckIslandsFast(position);

            // Mapping results to readable booleans
            // adj index: 0=NW, 1=N, 2=NE, 3=W, 4=E, 5=SW, 6=S, 7=SE
            bool nw = adj[0].exists && !adj[0].isBridge;
            bool n = adj[1].exists && !adj[1].isBridge;
            bool ne = adj[2].exists && !adj[2].isBridge;
            bool w = adj[3].exists && !adj[3].isBridge;
            bool e = adj[4].exists && !adj[4].isBridge;
            bool sw = adj[5].exists && !adj[5].isBridge;
            bool s = adj[6].exists && !adj[6].isBridge;
            bool se = adj[7].exists && !adj[7].isBridge;

            if (nw && n && w) index += 1;
            if (n) index += 2;
            if (ne && n && e) index += 4;
            if (w) index += 8;
            if (e) index += 16;
            if (sw && s && w) index += 32;
            if (s) index += 64;
            if (se && s && e) index += 128;

            return tileIndexMap.TryGetValue(index, out int mappedIndex) ? mappedIndex : -1;
        }

        private (bool exists, bool isBridge)[] CheckIslandsFast(Vector3Int position)
        {
            // Standardizes the order for the whole system:
            // 0:NW, 1:N, 2:NE, 3:W, 4:E, 5:SW, 6:S, 7:SE
            Vector3Int[] offsets = {
                new Vector3Int(-1, 0, 1), new Vector3Int(0, 0, 1), new Vector3Int(1, 0, 1),
                new Vector3Int(-1, 0, 0),                          new Vector3Int(1, 0, 0),
                new Vector3Int(-1, 0, -1), new Vector3Int(0, 0, -1), new Vector3Int(1, 0, -1)
            };

            var results = new (bool, bool)[8];

            for (int i = 0; i < 8; i++)
            {
                Vector3Int checkPos = position + (offsets[i] * islandSize);
                // Important: We only consider the neighbor "Existing" if it is UNLOCKED
                if (islandGrid.TryGetValue(checkPos, out Island island) && island.IsUnlocked)
                {
                    results[i] = (true, island.IsBridge);
                }
                else
                {
                    results[i] = (false, false);
                }
            }
            return results;
        }

        private int GetRoadTileIndex(Vector3Int position)
        {
            int index = 0;

            // Check N, W, E, S
            if (HasRoadAt(position + new Vector3Int(0, 0, 1) * islandSize)) index += 1;
            if (HasRoadAt(position + new Vector3Int(-1, 0, 0) * islandSize)) index += 2;
            if (HasRoadAt(position + new Vector3Int(1, 0, 0) * islandSize)) index += 4;
            if (HasRoadAt(position + new Vector3Int(0, 0, -1) * islandSize)) index += 8;

            return index;
        }

        private bool HasRoadAt(Vector3Int pos)
        {
            if (islandGrid.TryGetValue(pos, out Island island))
            {
                // A road connects if the island is there, has a road, AND is unlocked
                return island.IsUnlocked && island.HasRoad;
            }
            return false;
        }
        #endregion

        #region Data Handling
        public InventoryData LoadInventoryData(string inventoryId) => data.InventoryDatabase.FirstOrDefault(data => data.InventoryId == inventoryId);
        public SiloData LoadSiloData(string siloId) => data.SiloDatabase.FirstOrDefault(data => data.SiloId == siloId);

        public QuestProgressData LoadQuestProgressData()
        {
            if (data.QuestProgress == null)
                data.QuestProgress = new QuestProgressData();

            return data.QuestProgress;
        }

        public DailyLoginProgressData LoadDailyLoginProgressData()
        {
            if (data.DailyLoginProgress == null)
                data.DailyLoginProgress = new DailyLoginProgressData();

            return data.DailyLoginProgress;
        }

        public PlaytimeRewardProgressData LoadPlaytimeRewardProgressData()
        {
            if (data.PlaytimeRewardProgress == null)
                data.PlaytimeRewardProgress = new PlaytimeRewardProgressData();

            return data.PlaytimeRewardProgress;
        }

        public DailyQuestProgressData LoadDailyQuestProgressData()
        {
            if (data.DailyQuestProgress == null)
                data.DailyQuestProgress = new DailyQuestProgressData();

            return data.DailyQuestProgress;
        }

        public OrderBoardProgressData LoadOrderBoardProgressData()
        {
            if (data.OrderBoardProgress == null)
                data.OrderBoardProgress = new OrderBoardProgressData();

            data.OrderBoardProgress.EnsureDefaults();
            return data.OrderBoardProgress;
        }

        public List<string> LoadDiscoveredItemIds()
        {
            if (data.DiscoveredItemIds == null)
                data.DiscoveredItemIds = new List<string>();

            return data.DiscoveredItemIds;
        }

        public ExperienceProgressData LoadExperienceProgressData()
        {
            if (data.ExperienceProgress == null)
                data.ExperienceProgress = new ExperienceProgressData();

            data.ExperienceProgress.EnsureDefaults();
            return data.ExperienceProgress;
        }

        public CustomizationProgressData LoadCustomizationProgressData()
        {
            if (data.CustomizationProgress == null)
                data.CustomizationProgress = new CustomizationProgressData();

            if (data.CustomizationProgress.OwnedItemIds == null)
                data.CustomizationProgress.OwnedItemIds = new List<string>();

            if (data.CustomizationProgress.EquippedItems == null)
                data.CustomizationProgress.EquippedItems = new List<CustomizationEquippedItemData>();

            return data.CustomizationProgress;
        }

        public ToolProgressData LoadToolProgressData()
        {
            if (data.ToolProgress == null)
                data.ToolProgress = new ToolProgressData();

            data.ToolProgress.EnsureDefaults();
            return data.ToolProgress;
        }

        public BuildingProgressData LoadBuildingProgressData()
        {
            if (data.BuildingProgress == null)
                data.BuildingProgress = new BuildingProgressData();

            data.BuildingProgress.EnsureDefaults();

            return data.BuildingProgress;
        }

        public PerkProgressData LoadPerkProgressData()
        {
            if (data.PerkProgress == null)
                data.PerkProgress = new PerkProgressData();

            data.PerkProgress.EnsureDefaults();
            return data.PerkProgress;
        }

        public MonetizationProgressData LoadMonetizationProgressData()
        {
            if (data.MonetizationProgress == null)
                data.MonetizationProgress = new MonetizationProgressData();

            data.MonetizationProgress.EnsureDefaults();
            return data.MonetizationProgress;
        }

        /// <summary>
        /// Persists an entitlement after either a confirmed GamePush purchase
        /// or the configured premium diamond fallback has completed.
        /// Entitlements are intentionally never revoked because a temporary
        /// network/catalog failure must not take away a paid feature.
        /// </summary>
        public bool GrantAutoSellEntitlement()
        {
            if (data == null)
                return false;

            MonetizationProgressData progress =
                LoadMonetizationProgressData();
            if (progress.AutoSellUnlocked)
                return false;

            progress.AutoSellUnlocked = true;
            OnAutoSellEntitlementChanged?.Invoke();
            SaveGameData();
            return true;
        }

        public void AddDiamonds(int amount)
        {
            if (amount <= 0) return;
            Diamonds += amount;
        }

        public int GetCoreResourceAmount(string itemId)
        {
            if (data == null || data.CoreResources == null)
                return 0;

            return data.CoreResources.GetAmount(itemId);
        }

        public bool AddCoreResource(string itemId, int amount)
        {
            if (!CoreResourceCatalog.Contains(itemId)
                || amount <= 0
                || data == null
                || data.CoreResources == null)
            {
                return false;
            }

            int currentAmount = data.CoreResources.GetAmount(itemId);
            long total = (long)currentAmount + amount;
            int nextAmount = total >= int.MaxValue
                ? int.MaxValue
                : (int)total;

            data.CoreResources.SetAmount(itemId, nextAmount);
            OnCoreResourceChanged?.Invoke(itemId, nextAmount);
            return true;
        }

        public bool SpendCoreResource(string itemId, int amount)
        {
            if (!CoreResourceCatalog.Contains(itemId)
                || amount <= 0
                || data == null
                || data.CoreResources == null)
            {
                return false;
            }

            int currentAmount = data.CoreResources.GetAmount(itemId);
            if (currentAmount < amount)
                return false;

            int nextAmount = currentAmount - amount;
            data.CoreResources.SetAmount(itemId, nextAmount);
            OnCoreResourceChanged?.Invoke(itemId, nextAmount);
            return true;
        }

        public void CompleteCoreResourceInventoryMigration()
        {
            if (data == null || data.CoreResources == null)
                return;

            data.CoreResources.InventoryMigrationCompleted = true;
        }

        public bool CanSpendDiamonds(int amount)
        {
            return amount > 0 && Diamonds >= amount;
        }

        public bool SpendDiamonds(int amount)
        {
            if (!CanSpendDiamonds(amount)) return false;

            Diamonds -= amount;
            return true;
        }

        public void SaveGameNow()
        {
            saveCheckpointPending = false;
            SaveGameData();
        }

        public bool SaveGameNow(Action<bool> onCloudSyncCompleted)
        {
            saveCheckpointPending = false;
            return SaveGameData(onCloudSyncCompleted);
        }

        public void RequestSaveCheckpoint()
        {
            if (data == null || saveCheckpointPending)
                return;

            if (!isActiveAndEnabled)
            {
                SaveGameData();
                return;
            }

            saveCheckpointPending = true;
            StartCoroutine(SaveCheckpointAtEndOfFrame());
        }

        private IEnumerator SaveCheckpointAtEndOfFrame()
        {
            yield return new WaitForEndOfFrame();

            if (!saveCheckpointPending)
                yield break;

            saveCheckpointPending = false;
            SaveGameData();
        }

        private IEnumerator AutosaveRoutine()
        {
            var wait = new WaitForSecondsRealtime(
                Mathf.Max(5f, autosaveIntervalSeconds));

            while (true)
            {
                yield return wait;
                SaveGameData();
            }
        }

        private void LoadGameData()
        {
            GameData localData = SaveSystem.LoadData<GameData>(saveFileName);
            GameData cloudData = LoadCloudGameData();
            lastSyncedGameplayJson = GetGameplayJson(cloudData);
            data = SelectPreferredData(localData, cloudData);

            if (data == null)
            {
                data = CreateNewGameData();
                WriteIslandUnlockProgress();
            }
            else
            {
                data.EnsureDefaults();
                bool metadataChanged = EnsureSaveIdentity(data);

                if (ReferenceEquals(data, cloudData) || metadataChanged)
                    SaveSystem.SaveData(data, saveFileName);

                ApplyIslandUnlockProgress();

                // Spawn Saved Purchasers
                foreach (var pData in data.Purchasers)
                {
                    if (islandGrid.TryGetValue(pData.Position, out Island island))
                    {
                        // Ensure we don't spawn purchasers on already unlocked islands (save file mismatch protection)
                        if (!island.IsUnlocked)
                        {
                            SpawnPurchaserFor(island, pData.Price);
                        }
                    }
                }
            }
        }

        private void ApplyIslandUnlockProgress()
        {
            if (data.IslandUnlocks.Count > 0)
            {
                var savedStates = new Dictionary<string, bool>(
                    data.IslandUnlocks.Count,
                    StringComparer.Ordinal);

                for (int i = 0; i < data.IslandUnlocks.Count; i++)
                {
                    IslandUnlockData savedIsland = data.IslandUnlocks[i];
                    if (savedIsland == null
                        || string.IsNullOrWhiteSpace(savedIsland.IslandId))
                    {
                        continue;
                    }

                    savedStates[savedIsland.IslandId] =
                        savedIsland.IsUnlocked;
                }

                if (savedStates.Count > 0)
                {
                    for (int i = 0; i < islands.Count; i++)
                    {
                        Island island = islands[i];
                        if (savedStates.TryGetValue(
                            GetIslandSaveId(island),
                            out bool isUnlocked))
                        {
                            island.IsUnlocked = isUnlocked;
                        }
                    }

                    return;
                }
            }

            ApplyLegacyIslandUnlockProgress();
            WriteIslandUnlockProgress();
        }

        private void ApplyLegacyIslandUnlockProgress()
        {
            if (data.UnlockedIslands == null
                || data.UnlockedIslands.Count == 0)
            {
                return;
            }

            var currentIslandsById = new Dictionary<string, Island>(
                islands.Count,
                StringComparer.Ordinal);
            for (int i = 0; i < islands.Count; i++)
            {
                Island island = islands[i];
                currentIslandsById[GetIslandSaveId(island)] = island;
            }

            int legacyCount = Mathf.Min(
                data.UnlockedIslands.Count,
                LegacyIslandPositionsV5.Length);
            for (int i = 0; i < legacyCount; i++)
            {
                Vector2Int position = LegacyIslandPositionsV5[i];
                string islandId = GetIslandSaveId(position.x, position.y);
                if (currentIslandsById.TryGetValue(
                    islandId,
                    out Island island))
                {
                    island.IsUnlocked = data.UnlockedIslands[i];
                }
            }
        }

        private void WriteIslandUnlockProgress()
        {
            if (data.IslandUnlocks == null)
                data.IslandUnlocks = new List<IslandUnlockData>();
            else
                data.IslandUnlocks.Clear();

            for (int i = 0; i < islands.Count; i++)
            {
                Island island = islands[i];
                data.IslandUnlocks.Add(new IslandUnlockData(
                    GetIslandSaveId(island),
                    island.IsUnlocked));
            }

            // Continue writing the old field for downgrade compatibility. New
            // versions never read it when stable-ID records are available.
            data.UnlockedIslands = islands
                .Select(island => island.IsUnlocked)
                .ToList();
        }

        private static string GetIslandSaveId(Island island)
        {
            Vector3Int position = island.GetPosition();
            return GetIslandSaveId(position.x, position.z);
        }

        private static string GetIslandSaveId(int x, int z)
        {
            return string.Concat(
                "island:",
                x.ToString(CultureInfo.InvariantCulture),
                ":",
                z.ToString(CultureInfo.InvariantCulture));
        }

        private void ApplyLoadedIslandVisibility()
        {
            // Apply the inexpensive saved-state invariant during Awake, before
            // child Start methods can run. Detailed meshes, roads and purchase
            // points are configured later in Start.
            for (int i = 0; i < islands.Count; i++)
            {
                Island island = islands[i];
                if (island != null && !island.IsUnlocked)
                    island.gameObject.SetActive(false);
            }
        }

        private bool SaveGameData(Action<bool> onCloudSyncCompleted = null)
        {
            if (data == null || isSaving)
            {
                onCloudSyncCompleted?.Invoke(false);
                return false;
            }

            saveCheckpointPending = false;
            isSaving = true;
            try
            {
                data.EnsureDefaults();
                WriteIslandUnlockProgress();
                data.Purchasers = Purchasers; // This list is kept in sync in Spawn/Remove methods
                OnSaveGame?.Invoke(data);
                EnsureSaveIdentity(data);
                bool canUploadToCurrentPlayer =
                    UpdateCurrentCloudMetadata(data);
                string gameplayJson = GetGameplayJson(data);
                data.SaveRevision = data.SaveRevision < long.MaxValue
                    ? data.SaveRevision + 1L
                    : long.MaxValue;
                data.LastSavedUtcTicks = DateTime.UtcNow.Ticks;

                string json = SaveSystem.SerializeData(data);
                if (!SaveSystem.SaveJson(saveFileName, json))
                {
                    onCloudSyncCompleted?.Invoke(false);
                    return false;
                }

                bool shouldSyncCloud = onCloudSyncCompleted != null
                    || !string.Equals(
                        gameplayJson,
                        pendingCloudSyncCount > 0
                            ? lastQueuedGameplayJson
                            : lastSyncedGameplayJson,
                        StringComparison.Ordinal);
                bool cloudSyncStarted = false;
                if (shouldSyncCloud
                    && canUploadToCurrentPlayer
                    && GamePushService.Instance != null)
                {
                    string previouslyQueuedGameplayJson = lastQueuedGameplayJson;
                    lastQueuedGameplayJson = gameplayJson;
                    pendingCloudSyncCount++;
                    cloudSyncStarted = GamePushService.Instance.SaveCloudJson(
                        json,
                        onCompleted: success =>
                        {
                            pendingCloudSyncCount--;
                            if (pendingCloudSyncCount == 0)
                                lastQueuedGameplayJson = null;
                            if (success)
                            {
                                lastSyncedGameplayJson = gameplayJson;
                            }
                            else
                            {
                                Debug.LogWarning(
                                    "Cloud save sync failed. The atomic local "
                                    + "save remains authoritative and the next "
                                    + "checkpoint will retry.");
                            }

                            onCloudSyncCompleted?.Invoke(success);
                        });
                    if (!cloudSyncStarted)
                    {
                        pendingCloudSyncCount--;
                        lastQueuedGameplayJson = previouslyQueuedGameplayJson;
                    }
                }
                if (!cloudSyncStarted)
                    onCloudSyncCompleted?.Invoke(false);

                return true;
            }
            finally
            {
                isSaving = false;
            }
        }

        private void RegisterGamePushSaveCallbacks()
        {
            if (GamePushService.Instance == null) return;

            GamePushService.Instance.Ready -= HandleGamePushReady;
            GamePushService.Instance.Ready += HandleGamePushReady;

            if (GamePushService.Instance.IsReady)
                HandleGamePushReady();
        }

        private void HandleGamePushReady()
        {
            GameData cloudData = LoadCloudGameData();
            lastSyncedGameplayJson = GetGameplayJson(cloudData);
            GameData preferredData = SelectPreferredData(data, cloudData);

            if (preferredData == null)
            {
                preferredData = CreateNewGameData();
                WriteSaveIdentityForCurrentPlayer(preferredData);
                string freshJson = SaveSystem.SerializeData(
                    preferredData,
                    true);
                if (!SaveSystem.SaveJson(saveFileName, freshJson))
                    return;

                isReloadingFromCloudSave = true;
                SceneManager.LoadScene(
                    SceneManager.GetActiveScene().buildIndex);
                return;
            }

            if (ReferenceEquals(preferredData, cloudData)
                && !ReferenceEquals(preferredData, data))
            {
                WriteSaveIdentityForCurrentPlayer(preferredData);
                string cloudJson = SaveSystem.SerializeData(
                    preferredData,
                    true);
                if (!SaveSystem.SaveJson(saveFileName, cloudJson))
                    return;

                isReloadingFromCloudSave = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }

            if (data == null) return;

            if (!WriteSaveIdentityForCurrentPlayer(data))
            {
                Debug.LogWarning(
                    "Local save belongs to another GamePush player and will "
                    + "not be uploaded to the current account.");
                return;
            }

            string localJson = SaveSystem.SerializeData(data, true);
            SaveSystem.SaveJson(saveFileName, localJson);
        }

        private static string GetGameplayJson(GameData save)
        {
            if (save == null)
                return null;

            long revision = save.SaveRevision;
            long savedAt = save.LastSavedUtcTicks;
            long serverTime = save.LastServerUtcTicks;
            try
            {
                save.SaveRevision = 0L;
                save.LastSavedUtcTicks = 0L;
                save.LastServerUtcTicks = 0L;
                return SaveSystem.SerializeData(save);
            }
            finally
            {
                save.SaveRevision = revision;
                save.LastSavedUtcTicks = savedAt;
                save.LastServerUtcTicks = serverTime;
            }
        }

        private GameData LoadCloudGameData()
        {
            if (GamePushService.Instance == null) return null;
            if (!GamePushService.Instance.TryGetCloudSaveJson(out string cloudJson)) return null;

            GameData cloudData = SaveSystem.DeserializeData<GameData>(cloudJson);
            if (cloudData == null) return null;

            cloudData.EnsureDefaults();
            return cloudData;
        }

        private GameData SelectPreferredData(
            GameData localData,
            GameData cloudData)
        {
            int currentPlayerId = GetCurrentCloudPlayerId();

            if (!IsSaveCompatibleWithPlayer(localData, currentPlayerId))
            {
                Debug.LogWarning(
                    "Ignoring a local save bound to another GamePush player.");
                localData = null;
            }

            if (!IsSaveCompatibleWithPlayer(cloudData, currentPlayerId))
            {
                Debug.LogWarning(
                    "Ignoring cloud data bound to another GamePush player.");
                cloudData = null;
            }

            if (localData == null) return cloudData;
            if (cloudData == null) return localData;

            localData.EnsureDefaults();
            cloudData.EnsureDefaults();

            long serverNowUtcTicks = GetCurrentServerUtcTicks();
            return CompareSavePriority(
                cloudData,
                localData,
                serverNowUtcTicks) > 0
                ? cloudData
                : localData;
        }

        private static int CompareSavePriority(
            GameData left,
            GameData right,
            long serverNowUtcTicks)
        {
            bool sameLineage = !string.IsNullOrWhiteSpace(left.SaveLineageId)
                && string.Equals(
                    left.SaveLineageId,
                    right.SaveLineageId,
                    StringComparison.Ordinal);
            int progressDominance = CompareProgressDominance(left, right);

            if (sameLineage && left.SaveRevision != right.SaveRevision)
            {
                int revisionComparison =
                    left.SaveRevision.CompareTo(right.SaveRevision);

                // A lower revision that is richer in every monotonic progress
                // signal is safer than a newer but evidently incomplete save.
                if (progressDominance != 0
                    && Math.Sign(progressDominance)
                        != Math.Sign(revisionComparison))
                {
                    return progressDominance;
                }

                return revisionComparison;
            }

            if (progressDominance != 0)
                return progressDominance;

            if (left.LastServerUtcTicks != right.LastServerUtcTicks)
            {
                return left.LastServerUtcTicks.CompareTo(
                    right.LastServerUtcTicks);
            }

            long leftClientTicks = GetTrustedClientTicks(
                left.LastSavedUtcTicks,
                serverNowUtcTicks);
            long rightClientTicks = GetTrustedClientTicks(
                right.LastSavedUtcTicks,
                serverNowUtcTicks);
            if (leftClientTicks != rightClientTicks)
                return leftClientTicks.CompareTo(rightClientTicks);

            if (sameLineage && left.SaveRevision != right.SaveRevision)
                return left.SaveRevision.CompareTo(right.SaveRevision);

            return CompareProgressTieBreak(left, right);
        }

        private static int CompareProgressDominance(
            GameData left,
            GameData right)
        {
            SaveProgressRank leftRank = GetProgressRank(left);
            SaveProgressRank rightRank = GetProgressRank(right);
            bool leftBetter = false;
            bool rightBetter = false;

            CompareProgressValue(
                leftRank.TotalExperience,
                rightRank.TotalExperience,
                ref leftBetter,
                ref rightBetter);
            CompareProgressValue(
                leftRank.UnlockedIslands,
                rightRank.UnlockedIslands,
                ref leftBetter,
                ref rightBetter);
            CompareProgressValue(
                leftRank.BuiltSites,
                rightRank.BuiltSites,
                ref leftBetter,
                ref rightBetter);
            CompareProgressValue(
                leftRank.CompletedQuests,
                rightRank.CompletedQuests,
                ref leftBetter,
                ref rightBetter);
            CompareProgressValue(
                leftRank.UpgradeLevels,
                rightRank.UpgradeLevels,
                ref leftBetter,
                ref rightBetter);
            CompareProgressValue(
                leftRank.DiscoveredItems,
                rightRank.DiscoveredItems,
                ref leftBetter,
                ref rightBetter);
            CompareProgressValue(
                leftRank.PermanentPurchases,
                rightRank.PermanentPurchases,
                ref leftBetter,
                ref rightBetter);

            if (leftBetter == rightBetter)
                return 0;

            return leftBetter ? 1 : -1;
        }

        private static int CompareProgressTieBreak(
            GameData left,
            GameData right)
        {
            SaveProgressRank leftRank = GetProgressRank(left);
            SaveProgressRank rightRank = GetProgressRank(right);

            int comparison = leftRank.TotalExperience.CompareTo(
                rightRank.TotalExperience);
            if (comparison != 0) return comparison;

            comparison = leftRank.UnlockedIslands.CompareTo(
                rightRank.UnlockedIslands);
            if (comparison != 0) return comparison;

            comparison = leftRank.BuiltSites.CompareTo(
                rightRank.BuiltSites);
            if (comparison != 0) return comparison;

            comparison = leftRank.UpgradeLevels.CompareTo(
                rightRank.UpgradeLevels);
            if (comparison != 0) return comparison;

            comparison = leftRank.PermanentPurchases.CompareTo(
                rightRank.PermanentPurchases);
            if (comparison != 0) return comparison;

            return leftRank.CompletedQuests.CompareTo(
                rightRank.CompletedQuests);
        }

        private static SaveProgressRank GetProgressRank(GameData save)
        {
            int unlockedIslands = save.IslandUnlocks.Count > 0
                ? save.IslandUnlocks.Count(item => item != null && item.IsUnlocked)
                : save.UnlockedIslands.Count(item => item);
            int builtSites = save.BuildingProgress.BuiltSiteIds.Count;
            int upgradeLevels = 0;
            int permanentPurchases =
                save.MonetizationProgress.OwnedSpecialGoodsOfferIds.Count
                + save.MonetizationProgress.BonusBackpackSlots;

            if (save.MonetizationProgress.AutoSellUnlocked)
                permanentPurchases++;
            if (save.MonetizationProgress.RareToolSetUnlocked)
                permanentPurchases++;
            if (save.MonetizationProgress.SpeedPotionUnlocked)
                permanentPurchases++;
            if (save.MonetizationProgress.PremiumToolSetUnlocked)
                permanentPurchases++;
            if (save.MonetizationProgress.SpecialGoodsMoveSpeedBonus > 0f)
                permanentPurchases++;
            if (save.MonetizationProgress.SpecialGoodsHarvestSpeedBonus > 0f)
                permanentPurchases++;

            for (int i = 0;
                 i < save.ToolProgress.ToolLevels.Count;
                 i++)
            {
                ToolLevelProgressData tool =
                    save.ToolProgress.ToolLevels[i];
                if (tool != null)
                    upgradeLevels += Mathf.Max(0, tool.Level - 1);
            }

            for (int i = 0;
                 i < save.BuildingProgress.ProductionBuildings.Count;
                 i++)
            {
                ProductionBuildingProgressData production =
                    save.BuildingProgress.ProductionBuildings[i];
                if (production == null) continue;

                upgradeLevels += Mathf.Max(
                    0,
                    production.ProductionLevel - 1);
                upgradeLevels += Mathf.Max(
                    0,
                    production.KitchenLevel - 1);
            }

            for (int i = 0;
                 i < save.BuildingProgress.AnimalHabitats.Count;
                 i++)
            {
                AnimalHabitatProgressData habitat =
                    save.BuildingProgress.AnimalHabitats[i];
                if (habitat == null) continue;

                upgradeLevels += Mathf.Max(0, habitat.Level - 1);
                for (int animalIndex = 0;
                     animalIndex < habitat.Animals.Count;
                     animalIndex++)
                {
                    AnimalSpeciesProgressData animal =
                        habitat.Animals[animalIndex];
                    if (animal != null && animal.Owned)
                    {
                        upgradeLevels += Mathf.Max(1, animal.Level);
                    }
                }
            }

            return new SaveProgressRank(
                save.ExperienceProgress.TotalExperience,
                unlockedIslands,
                builtSites,
                save.QuestProgress.CompletedQuestCount,
                upgradeLevels,
                save.DiscoveredItemIds.Count,
                permanentPurchases);
        }

        private static void CompareProgressValue(
            long left,
            long right,
            ref bool leftBetter,
            ref bool rightBetter)
        {
            if (left > right)
                leftBetter = true;
            else if (right > left)
                rightBetter = true;
        }

        private static long GetTrustedClientTicks(
            long clientTicks,
            long serverNowUtcTicks)
        {
            if (clientTicks <= 0L
                || clientTicks > DateTime.MaxValue.Ticks)
            {
                return 0L;
            }

            if (serverNowUtcTicks <= 0L)
                return clientTicks;

            long maximumTrustedTicks = serverNowUtcTicks
                > DateTime.MaxValue.Ticks - TimeSpan.TicksPerDay
                ? DateTime.MaxValue.Ticks
                : serverNowUtcTicks + TimeSpan.TicksPerDay;
            return clientTicks <= maximumTrustedTicks
                ? clientTicks
                : 0L;
        }

        private static bool IsSaveCompatibleWithPlayer(
            GameData save,
            int currentPlayerId)
        {
            return save == null
                || currentPlayerId <= 0
                || save.CloudPlayerId <= 0
                || save.CloudPlayerId == currentPlayerId;
        }

        private bool EnsureSaveIdentity(GameData save)
        {
            if (save == null) return false;

            bool changed = false;
            if (string.IsNullOrWhiteSpace(save.SaveLineageId))
            {
                save.SaveLineageId = Guid.NewGuid().ToString("N");
                changed = true;
            }

            int currentPlayerId = GetCurrentCloudPlayerId();
            if (currentPlayerId > 0 && save.CloudPlayerId == 0)
            {
                save.CloudPlayerId = currentPlayerId;
                changed = true;
            }

            return changed;
        }

        private bool UpdateCurrentCloudMetadata(GameData save)
        {
            if (save == null) return false;

            int currentPlayerId = GetCurrentCloudPlayerId();
            if (currentPlayerId > 0)
            {
                if (save.CloudPlayerId > 0
                    && save.CloudPlayerId != currentPlayerId)
                {
                    return false;
                }

                save.CloudPlayerId = currentPlayerId;
            }

            long serverUtcTicks = GetCurrentServerUtcTicks();
            if (serverUtcTicks > 0L)
                save.LastServerUtcTicks = serverUtcTicks;

            return true;
        }

        private bool WriteSaveIdentityForCurrentPlayer(GameData save)
        {
            EnsureSaveIdentity(save);
            return UpdateCurrentCloudMetadata(save);
        }

        private int GetCurrentCloudPlayerId()
        {
            return GamePushService.Instance != null
                && GamePushService.Instance.TryGetCloudPlayerId(
                    out int playerId)
                ? playerId
                : 0;
        }

        private long GetCurrentServerUtcTicks()
        {
            return GamePushService.Instance != null
                && GamePushService.Instance.TryGetServerUtcTicks(
                    out long utcTicks)
                ? utcTicks
                : 0L;
        }

        private GameData CreateNewGameData()
        {
            var createdData = new GameData(
                startingMoney,
                new List<bool>(authoredIslandUnlocks));
            createdData.ControlHintsState = 1;
            EnsureSaveIdentity(createdData);
            return createdData;
        }

        private readonly struct SaveProgressRank
        {
            public readonly long TotalExperience;
            public readonly int UnlockedIslands;
            public readonly int BuiltSites;
            public readonly int CompletedQuests;
            public readonly int UpgradeLevels;
            public readonly int DiscoveredItems;
            public readonly int PermanentPurchases;

            public SaveProgressRank(
                long totalExperience,
                int unlockedIslands,
                int builtSites,
                int completedQuests,
                int upgradeLevels,
                int discoveredItems,
                int permanentPurchases)
            {
                TotalExperience = Math.Max(0L, totalExperience);
                UnlockedIslands = Mathf.Max(0, unlockedIslands);
                BuiltSites = Mathf.Max(0, builtSites);
                CompletedQuests = Mathf.Max(0, completedQuests);
                UpgradeLevels = Mathf.Max(0, upgradeLevels);
                DiscoveredItems = Mathf.Max(0, discoveredItems);
                PermanentPurchases = Mathf.Max(0, permanentPurchases);
            }
        }
        #endregion

        #region Helpers & Debug
        public Island GetCurrentIsland(Vector3 currentPosition)
        {
            // Simple spatial check - Grid check would be harder here due to float-to-int conversion
            // sticking to bounds check is fine for player position
            foreach (var island in islands)
            {
                Bounds islandBounds = new Bounds((Vector3)island.GetPosition(), Vector3.one * islandSize);
                if (islandBounds.Contains(currentPosition)) return island;
            }
            return null;
        }

        public Island GetRandomIsland()
        {
            return UnlockedIslands.Where(i => !i.IsBridge).ToList().SelectRandom();
        }

        public void RegisterLocation(Vector3Int position, Location location)
        {
            PropLocations.Add((position, location));
        }

        private int CalculateIslandPrice(int islandIndex)
        {
            return Mathf.RoundToInt(Mathf.Round(baseUnlockPrice * Mathf.Pow(unlockGrowthFactor, islandIndex)) / 5f) * 5;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!drawRoads) return;

            // In Editor, islandGrid might not be populated if game isn't running
            var debugIslands = GetComponentsInChildren<Island>().ToList();

            foreach (var island in debugIslands)
            {
                if (!island.HasRoad) continue;

                Vector3Int islandPos = island.GetPosition();
                float radius = 0.3f;
                Vector3 offset = Vector3.up * radius;

                // Simple Check for Gizmos
                var dirs = new[] { Vector3.forward, Vector3.left, Vector3.right, Vector3.back };
                var neighbors = new[] {
                    islandPos + new Vector3Int(0,0,1)*islandSize,
                    islandPos + new Vector3Int(-1,0,0)*islandSize,
                    islandPos + new Vector3Int(1,0,0)*islandSize,
                    islandPos + new Vector3Int(0,0,-1)*islandSize
                };

                for (int i = 0; i < 4; i++)
                {
                    var neighbor = debugIslands.FirstOrDefault(x => x.GetPosition() == neighbors[i]);
                    if (neighbor != null && neighbor.HasRoad)
                    {
                        Debug.DrawLine(islandPos + offset, islandPos + offset + dirs[i] * 4, Color.blue);
                    }
                }

                Gizmos.color = island.IsBridge ? Color.red : Color.yellow;
                Gizmos.DrawWireSphere(islandPos + (island.IsBridge ? offset * 2 : offset), radius);
            }
        }
#endif
        #endregion
    }
}
