using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Collider))]
    public class FarmWorkerHouse : MonoBehaviour, IProp
    {
        private const string WindowResourcePath = "UI/WorkerHouseWindow";

        public enum WorkerStatus
        {
            NotHired,
            Idle,
            GoingToFarm,
            Working,
            ReturningHome,
            Depositing,
            StorageFull
        }

        [Header("Configuration")]
        [SerializeField] private WorkerHouseConfig config;
        [SerializeField] private BuildSite requiredBuildSite;
        [SerializeField] private Farm farm;
        [SerializeField] private WaypointPath route;

        [Header("Worker")]
        [SerializeField] private Transform workerSpawnPoint;
        [SerializeField] private Transform workerHomePoint;

        [Header("Worker Appearance")]
        [SerializeField] private FarmerAppearanceVariant appearanceVariant =
            FarmerAppearanceVariant.Automatic;
        [SerializeField] private FarmerAppearancePreset customAppearance =
            new FarmerAppearancePreset();

        [Header("UI")]
        [SerializeField] private WorkerHouseWindow windowPrefab;
        [SerializeField] private WorkerHouseWindow existingWindow;

        [Header("Interaction")]
        [SerializeField] private string interactionLabelOverride;
        [SerializeField] private Transform interactionPoint;

        public event System.Action Changed;

        private Collider interactionTrigger;
        private Island parentIsland;
        private FarmWorkerHouseProgressData progressData;
        private WorkerHouseWindow activeWindow;
        private PlayerController currentPlayer;
        private Farmer spawnedWorker;
        private bool progressLoaded;
        private bool lastAvailability;
        private WorkerStatus workerStatus = WorkerStatus.NotHired;

        public Location Location => Location.None;
        public WorkerHouseConfig Config => config;
        public Farm Farm => farm;
        public WaypointPath Route => route;
        public string HouseId =>
            requiredBuildSite != null
                ? requiredBuildSite.SiteId
                : gameObject.name;
        public string DisplayName =>
            config != null
                ? config.DisplayName
                : LocalizationManager.Tr(
                    "ui.worker_house.title",
                    "Домик фермера");
        public int HouseLevel =>
            progressData != null ? Mathf.Max(1, progressData.HouseLevel) : 1;
        public int WorkerLevel =>
            progressData != null ? Mathf.Max(0, progressData.WorkerLevel) : 0;
        public int StorageAmount =>
            progressData != null ? Mathf.Max(0, progressData.StoredAmount) : 0;
        public int StorageCapacity =>
            config != null ? config.GetStorageCapacity(HouseLevel) : 500;
        public int CarryCapacity =>
            PerkEffects.ApplyRoundedMultiplier(
                config != null ? config.CarryCapacity : 30,
                PerkEffects.GetMultiplier(
                    PerkEffectType.WorkerCarryCapacityMultiplier));
        public int MaxHouseLevel =>
            config != null ? config.MaxHouseLevel : 1;
        public int MaxWorkerLevel =>
            config != null ? config.MaxWorkerLevel : 1;
        public int HirePrice =>
            config != null ? config.HirePrice : 0;
        public bool IsWorkerHired => WorkerLevel > 0;
        public bool HasHiredWorker()
        {
            LoadProgress();
            return IsWorkerHired;
        }
        public bool HasStorageSpace => StorageAmount < StorageCapacity;
        public bool IsAutoSellUnlocked =>
            IslandManager.Instance != null
            && IslandManager.Instance.IsAutoSellUnlocked;
        public bool AutoSellEnabled =>
            progressData != null
            && progressData.AutoSellEnabled
            && IsAutoSellUnlocked;
        public bool IsAvailable => CanUseHouse();
        public WorkerStatus Status =>
            IsWorkerHired ? workerStatus : WorkerStatus.NotHired;
        public CropData CropData => farm != null ? farm.CropData : null;
        public Farmer SpawnedWorker => spawnedWorker;
        public FarmerAppearanceVariant AppearanceVariant =>
            appearanceVariant;
        public FarmerAppearancePreset CustomAppearance =>
            appearanceVariant == FarmerAppearanceVariant.Custom
                ? customAppearance
                : null;
        internal PlayerController CurrentWindowPlayer => currentPlayer;

        private void Awake()
        {
            interactionTrigger = GetComponent<Collider>();
            interactionTrigger.isTrigger = true;

            if (requiredBuildSite == null)
                requiredBuildSite = GetComponentInParent<BuildSite>();

            parentIsland = GetComponentInParent<Island>();

            if (requiredBuildSite != null)
                requiredBuildSite.transform.localScale = Vector3.zero;
        }

        private System.Collections.IEnumerator Start()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            LoadProgress();
            RefreshAvailability(force: true);

            if (BuildingManager.Instance != null)
                BuildingManager.Instance.OnChanged += HandleBuildingChanged;

            if (IslandManager.Instance != null)
            {
                IslandManager.Instance.OnSaveGame += SaveProgress;
                IslandManager.Instance.OnAutoSellEntitlementChanged +=
                    HandleAutoSellEntitlementChanged;
            }

            TryAutoSellFullStorage();
        }

        private void Update()
        {
            if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded) return;
            RefreshAvailability(force: false);
        }

        private void OnDestroy()
        {
            if (BuildingManager.Instance != null)
                BuildingManager.Instance.OnChanged -= HandleBuildingChanged;

            if (IslandManager.Instance != null)
            {
                IslandManager.Instance.OnSaveGame -= SaveProgress;
                IslandManager.Instance.OnAutoSellEntitlementChanged -=
                    HandleAutoSellEntitlementChanged;
            }
        }

        private void OnDisable()
        {
            PlayerInteraction.Unregister(this);
            CloseWindow();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!CanUseHouse()) return;

            PlayerController player =
                other.GetComponentInParent<PlayerController>();
            if (player == null || !player.CompareTag("Player")) return;

            currentPlayer = player;
            RegisterInteraction(player);
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerController player =
                other.GetComponentInParent<PlayerController>();
            if (player == null || !player.CompareTag("Player")) return;

            PlayerInteraction.Unregister(this);
            CloseWindow();
        }

        public void Configure(
            WorkerHouseConfig houseConfig,
            BuildSite buildSite,
            Farm assignedFarm,
            WaypointPath assignedRoute,
            Transform spawnPoint,
            Transform homePoint,
            WorkerHouseWindow assignedWindowPrefab)
        {
            if (houseConfig != null)
                config = houseConfig;
            if (buildSite != null)
                requiredBuildSite = buildSite;
            if (assignedFarm != null)
                farm = assignedFarm;

            route = assignedRoute;

            if (spawnPoint != null)
                workerSpawnPoint = spawnPoint;
            if (homePoint != null)
                workerHomePoint = homePoint;
            if (assignedWindowPrefab != null)
                windowPrefab = assignedWindowPrefab;
        }

        public void Animate(bool instant, System.Action onFinished)
        {
            Transform animatedRoot =
                requiredBuildSite != null
                    ? requiredBuildSite.transform
                    : transform;

            DOTween.Kill(animatedRoot);

            if (instant)
            {
                animatedRoot.localScale = Vector3.one;
                onFinished?.Invoke();
                return;
            }

            animatedRoot.localScale = Vector3.zero;
            animatedRoot.DOScale(Vector3.one, 0.65f)
                .SetEase(Ease.OutBack)
                .OnComplete(() => onFinished?.Invoke());
        }

        public FarmWorkerStats GetWorkerStats()
        {
            if (config != null)
                return config.GetStats(Mathf.Max(1, WorkerLevel));

            return new FarmWorkerStats(
                3f,
                farm != null ? farm.PlantingRadius : 1.2f,
                farm != null ? farm.WateringRadius : 1f,
                1f,
                farm != null ? farm.HarvestingRadius : 0.9f,
                2,
                4);
        }

        public FarmWorkerLevelUpgrade GetNextWorkerUpgrade()
        {
            return config != null && WorkerLevel < MaxWorkerLevel
                ? config.GetWorkerUpgrade(WorkerLevel + 1)
                : null;
        }

        public WorkerHouseUpgradeCost GetNextHouseUpgrade()
        {
            return config != null && HouseLevel < MaxHouseLevel
                ? config.GetHouseUpgrade(HouseLevel + 1)
                : null;
        }

        public bool TryHireWorker()
        {
            LoadProgress();

            if (!CanUseHouse() || IsWorkerHired || config == null)
                return false;

            if (IslandManager.Instance == null
                || IslandManager.Instance.Coin < HirePrice)
            {
                UIManager.Instance?.ShowNotEnoughCoinsMessage();
                PlayDecline();
                return false;
            }

            IslandManager.Instance.Coin -= HirePrice;
            progressData.WorkerLevel = 1;
            workerStatus = WorkerStatus.Idle;

            SpawnWorker();
            QuestEvents.ReportPlayerAction(QuestType.HireFarmer);
            Changed?.Invoke();
            IslandManager.Instance.RequestSaveCheckpoint();
            return true;
        }

        public bool TryUpgradeWorker()
        {
            LoadProgress();

            FarmWorkerLevelUpgrade upgrade = GetNextWorkerUpgrade();
            if (!CanUseHouse()
                || !IsWorkerHired
                || upgrade == null)
            {
                return false;
            }

            if (IslandManager.Instance == null
                || IslandManager.Instance.Coin < upgrade.CoinCost)
            {
                UIManager.Instance?.ShowNotEnoughCoinsMessage();
                PlayDecline();
                return false;
            }

            IslandManager.Instance.Coin -= upgrade.CoinCost;
            progressData.WorkerLevel =
                Mathf.Clamp(
                    progressData.WorkerLevel + 1,
                    1,
                    MaxWorkerLevel);

            Changed?.Invoke();
            IslandManager.Instance.RequestSaveCheckpoint();
            return true;
        }

        public bool TryUpgradeHouse(Inventory inventory)
        {
            LoadProgress();

            WorkerHouseUpgradeCost upgrade = GetNextHouseUpgrade();
            if (!CanUseHouse() || upgrade == null)
                return false;

            if (!upgrade.HasEnough(inventory))
            {
                ShowMissingCostMessage(upgrade, inventory);
                PlayDecline();
                return false;
            }

            upgrade.Spend(inventory);
            progressData.HouseLevel =
                Mathf.Clamp(
                    progressData.HouseLevel + 1,
                    1,
                    MaxHouseLevel);

            Changed?.Invoke();
            IslandManager.Instance?.RequestSaveCheckpoint();
            return true;
        }

        public int CollectStoredCrop(PlayerController player)
        {
            LoadProgress();

            if (player == null
                || player.Inventory == null
                || CropData == null
                || StorageAmount <= 0)
            {
                return 0;
            }

            int storedBeforeCollection = StorageAmount;
            int collected = player.Inventory.GetAddableAmount(
                CropData.ItemId,
                storedBeforeCollection);
            collected = Mathf.Min(collected, storedBeforeCollection);

            if (collected <= 0)
            {
                UIManager.Instance?.ShowInventoryFullMessage();
                PlayDecline();
                return 0;
            }

            if (!player.Inventory.AddItem(CropData.ItemId, collected))
                return 0;

            progressData.StoredAmount -= collected;
            QuestEvents.ReportPlayerItemProgress(
                QuestType.CollectHouseCrop, HouseId, collected);
            if (collected < storedBeforeCollection)
                UIManager.Instance?.ShowInventoryFullMessage();
            PlayCollectionFeedback(collected);
            Changed?.Invoke();
            IslandManager.Instance?.RequestSaveCheckpoint();
            return collected;
        }

        public int DepositCrop(string itemId, int requestedAmount)
        {
            LoadProgress();

            if (CropData == null
                || itemId != CropData.ItemId
                || requestedAmount <= 0)
            {
                return 0;
            }

            int acceptedAmount = Mathf.Min(
                requestedAmount,
                Mathf.Max(0, StorageCapacity - StorageAmount));
            if (acceptedAmount <= 0)
                return 0;

            progressData.StoredAmount += acceptedAmount;
            SaveManager.Instance?.MarkDirty();
            if (!TryAutoSellFullStorage())
                Changed?.Invoke();

            return acceptedAmount;
        }

        public void SetAutoSellEnabled(bool enabled)
        {
            LoadProgress();
            if (enabled && !IsAutoSellUnlocked)
                return;

            if (progressData.AutoSellEnabled == enabled) return;

            progressData.AutoSellEnabled = enabled;
            SaveManager.Instance?.MarkDirty();
            if (!TryAutoSellFullStorage())
                Changed?.Invoke();
        }

        private void HandleAutoSellEntitlementChanged()
        {
            if (!TryAutoSellFullStorage())
                Changed?.Invoke();
        }

        public void SetWorkerStatus(WorkerStatus status)
        {
            if (workerStatus == status) return;

            workerStatus = status;
            Changed?.Invoke();
        }

        private bool TryAutoSellFullStorage()
        {
            if (!AutoSellEnabled
                || CropData == null
                || CropData.Price <= 0
                || StorageAmount < StorageCapacity
                || IslandManager.Instance == null)
            {
                return false;
            }

            int soldAmount = StorageAmount;
            int saleValue = EconomyModifiers.GetMerchantSaleValue(
                CropData,
                soldAmount);
            int currentCoins = IslandManager.Instance.Coin;
            int maxEarnable = Mathf.Max(0, int.MaxValue - currentCoins);
            int earnedCoins =
                Mathf.Min(saleValue, maxEarnable);
            if (earnedCoins <= 0)
                return false;

            progressData.StoredAmount = 0;
            IslandManager.Instance.Coin += earnedCoins;
            QuestEvents.Report(QuestType.SellItem, soldAmount);
            QuestEvents.Report(QuestType.EarnCoins, earnedCoins);
            Changed?.Invoke();
            return true;
        }

        public Vector3 GetHomePosition()
        {
            if (workerHomePoint != null)
                return workerHomePoint.position;
            if (requiredBuildSite != null)
                return requiredBuildSite.transform.position;

            return transform.position;
        }

        public Vector3 GetSpawnPosition()
        {
            return workerSpawnPoint != null
                ? workerSpawnPoint.position
                : GetHomePosition();
        }

        public void CloseWindow()
        {
            bool wasOpen = activeWindow != null
                && activeWindow.gameObject.activeSelf;

            if (activeWindow != null)
                activeWindow.Hide();

            if (wasOpen && currentPlayer != null)
            {
                currentPlayer.IsControllable = true;
            }
            currentPlayer = null;

            PlayerInteraction.Resume(this);
        }

        private void RegisterInteraction(PlayerController player)
        {
            PlayerInteraction.Register(
                this,
                player,
                interactionPoint,
                () => PlayerInteraction.ResolveLabel(
                    interactionLabelOverride,
                    DisplayName),
                () =>
                {
                    currentPlayer = player;
                    OpenWindow();
                });
        }

        private void OpenWindow()
        {
            activeWindow = GetWindow();
            if (activeWindow == null)
            {
                CloseWindow();
                return;
            }

            currentPlayer.IsControllable = false;

            if (UIManager.Instance != null)
                UIManager.Instance.ReleaseJoystick();

            activeWindow.transform.SetAsLastSibling();
            activeWindow.Show(this, currentPlayer);
            if (currentPlayer != null)
                currentPlayer.IsControllable = false;

            if (!activeWindow.gameObject.activeInHierarchy)
            {
                Debug.LogError(
                    $"Worker house window failed to open for '{HouseId}'.",
                    this);
                CloseWindow();
            }
        }

        private WorkerHouseWindow GetWindow()
        {
            if (existingWindow != null)
                return existingWindow;
            if (activeWindow != null)
                return activeWindow;

            if (UIManager.Instance != null)
            {
                existingWindow =
                    UIManager.Instance.GetComponentInChildren<WorkerHouseWindow>(
                        true);
                if (existingWindow != null)
                    return existingWindow;
            }

            existingWindow = FindFirstObjectByType<WorkerHouseWindow>(
                FindObjectsInactive.Include);
            if (existingWindow != null)
                return existingWindow;

            WorkerHouseWindow prefab = windowPrefab;
            if (prefab == null)
            {
                GameObject prefabObject =
                    Resources.Load<GameObject>(WindowResourcePath);
                prefab = prefabObject != null
                    ? prefabObject.GetComponent<WorkerHouseWindow>()
                    : null;
            }

            Transform parent = UIManager.Instance != null
                ? UIManager.Instance.UiRoot
                : null;

            if (prefab != null)
            {
                activeWindow = Instantiate(prefab, parent);
                return activeWindow;
            }

            GameObject runtimeWindow = new GameObject(
                "WorkerHouseWindow",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            runtimeWindow.transform.SetParent(parent, false);
            activeWindow = runtimeWindow.AddComponent<WorkerHouseWindow>();
            return activeWindow;
        }

        private void LoadProgress()
        {
            if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded) return;
            if (progressLoaded) return;
            progressLoaded = true;

            if (IslandManager.Instance == null)
            {
                progressData =
                    new FarmWorkerHouseProgressData(HouseId);
                return;
            }

            BuildingProgressData buildingProgress =
                IslandManager.Instance.LoadBuildingProgressData();

            for (int i = 0;
                 i < buildingProgress.WorkerHouses.Count;
                 i++)
            {
                FarmWorkerHouseProgressData saved =
                    buildingProgress.WorkerHouses[i];
                if (saved != null && saved.HouseId == HouseId)
                {
                    progressData = saved;
                    break;
                }
            }

            if (progressData == null)
            {
                progressData =
                    new FarmWorkerHouseProgressData(HouseId);
                buildingProgress.WorkerHouses.Add(progressData);
            }

            progressData.EnsureDefaults();
            progressData.HouseLevel =
                Mathf.Clamp(
                    progressData.HouseLevel,
                    1,
                    MaxHouseLevel);
            progressData.WorkerLevel =
                Mathf.Clamp(
                    progressData.WorkerLevel,
                    0,
                    MaxWorkerLevel);
            progressData.StoredAmount =
                Mathf.Clamp(
                    progressData.StoredAmount,
                    0,
                    StorageCapacity);
        }

        private void SaveProgress(GameData _)
        {
            if (progressData == null) return;

            if (spawnedWorker != null
                && spawnedWorker.Inventory != null
                && CropData != null)
            {
                progressData.CarriedAmount =
                    spawnedWorker.Inventory.CountItem(CropData.ItemId);
            }

            progressData.EnsureDefaults();
        }

        private void RefreshAvailability(bool force)
        {
            bool available = CanUseHouse();
            if (!force && available == lastAvailability) return;

            lastAvailability = available;

            if (interactionTrigger != null)
                interactionTrigger.enabled = available;

            if (!available)
            {
                PlayerInteraction.Unregister(this);
                CloseWindow();
                return;
            }

            LoadProgress();
            if (IsWorkerHired)
                SpawnWorker();
        }

        private bool CanUseHouse()
        {
            bool islandAvailable =
                parentIsland == null || parentIsland.IsUnlocked;
            if (!islandAvailable) return false;

            if (requiredBuildSite == null) return true;
            if (requiredBuildSite.IsBuilt) return true;

            return BuildingManager.Instance != null
                && BuildingManager.Instance.IsSiteBuilt(
                    requiredBuildSite.SiteId);
        }

        private void SpawnWorker()
        {
            if (spawnedWorker != null
                || config == null
                || config.FarmerPrefab == null
                || farm == null)
            {
                return;
            }

            Transform parent = requiredBuildSite != null
                ? requiredBuildSite.transform.parent
                : transform.parent;

            spawnedWorker = Instantiate(
                config.FarmerPrefab,
                GetSpawnPosition(),
                requiredBuildSite != null
                    ? requiredBuildSite.transform.rotation
                    : transform.rotation,
                parent);
            spawnedWorker.gameObject.name =
                $"Farmer_{HouseId}";
            spawnedWorker.Initialize(this);

            if (progressData.CarriedAmount > 0
                && CropData != null
                && spawnedWorker.Inventory != null)
            {
                spawnedWorker.Inventory.AddItem(
                    CropData.ItemId,
                    progressData.CarriedAmount);
            }

            workerStatus = WorkerStatus.Idle;
            Changed?.Invoke();
        }

        private void HandleBuildingChanged()
        {
            RefreshAvailability(force: true);
        }

        private void PlayCollectionFeedback(int amount)
        {
            if (amount <= 0 || CropData == null) return;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Pop);

            Vector3 feedbackPosition =
                requiredBuildSite != null
                    ? requiredBuildSite.transform.TransformPoint(
                        Vector3.up * 1.8f)
                    : transform.TransformPoint(Vector3.up * 1.8f);

            GameFeelManager gameFeel =
                UIManager.Instance != null
                    ? GameFeelManager.Ensure(UIManager.Instance)
                    : GameFeelManager.Instance;

            if (gameFeel == null
                || !gameFeel.FlyItemToInventory(
                    CropData,
                    amount,
                    feedbackPosition))
            {
                UIManager.Instance?.ShowHarvestPopup(
                    CropData,
                    amount,
                    feedbackPosition);
            }
        }

        private static void ShowMissingCostMessage(
            WorkerHouseUpgradeCost upgrade,
            Inventory inventory)
        {
            if (UIManager.Instance == null || upgrade == null) return;

            IReadOnlyList<BuildingCost> costs = upgrade.Costs;
            for (int i = 0; i < costs.Count; i++)
            {
                BuildingCost cost = costs[i];
                if (UpgradeCostUtility.HasEnoughBuildingUpgrade(
                        cost,
                        inventory))
                {
                    continue;
                }

                if (cost.Type == BuildingCostType.Coins)
                {
                    UIManager.Instance.ShowNotEnoughCoinsMessage();
                    return;
                }
            }

            UIManager.Instance.ShowNotEnoughResourcesMessage();
        }

        private static void PlayDecline()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.UI_Decline);
        }
    }
}
