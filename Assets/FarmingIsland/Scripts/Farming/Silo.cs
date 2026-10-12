using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    public class Silo : MonoBehaviour, IProp
    {
        private const string SiloUpgradeRewardTag = "SILO_UPGRADE";
        private const string FarmerUpgradeRewardTag = "FARMER_UPGRADE";

        [Tooltip("The minimum distance between the player and the silo for the upgrade menu to appear.")]
        [SerializeField] private float nearDistance = 2.5f;

        [Tooltip("The maximum level the silo can reach through upgrades.")]
        [SerializeField] private int maxLevel = 20;

        [Tooltip("The base capacity for storing crops in the silo (per crop).")]
        [SerializeField] private int baseCapacity = 100;

        [Tooltip("The base price for upgrading the silo (increases exponentially).")]
        [SerializeField] private int basePrice = 1500;

        [Tooltip("The price increase factor for upgrades.")]
        [SerializeField] private float priceFactor = 1.1f;

        [Tooltip("The maximum time required for the player to withdraw all crops from the silo.")]
        [SerializeField] private float maxWithdrawTime = 5f;

        [Tooltip("How often the silo checks player distance and opens/closes interaction UI.")]
        [SerializeField, Min(0.02f)] private float interactionCheckInterval = 0.1f;

        [Header("Interaction")]
        [SerializeField] private string interactionLabelOverride;
        [SerializeField] private Transform interactionPoint;

        [Header("Farmer Settings")]
        [SerializeField, Tooltip(
            "Legacy compatibility only. New workers are managed by FarmWorkerHouse.")]
        private bool enableLegacyWorkerSystem;

        [Tooltip("Prefab of the farmer that will be instantiated based on the number of farms assigned to this silo.")]
        [SerializeField] private Farmer farmerPrefab;

        [Tooltip("The maximum level each farmer can achieve through upgrades.")]
        [SerializeField] private int farmerMaxLevel = 10;

        [Tooltip("The base capacity for crops that each farmer can carry from the farm to the silo.")]
        [SerializeField] private int farmerBaseCapacity = 50;

        [Tooltip("The base price for upgrading each farmer (price increases exponentially).")]
        [SerializeField] private int farmerBasePrice = 1200;

        [Tooltip("The factor by which the price increases for each farmer upgrade.")]
        [SerializeField] private float farmerPriceFactor = 1.2f;

        [SerializeField, HideInInspector] private List<Farm> farms = new List<Farm>();

        [Tooltip("Pairs of farm and route from this silo to that farm.")]
        [SerializeField] private List<FarmerRoute> farmerRoutes = new List<FarmerRoute>();

        private PlayerController player;
        private Transform playerTransform;
        private Inventory inventory;

        private string siloId;
        private SiloData data;
        private IslandManager saveEventSource;
        private float nextInteractionCheckTime;

        private int capacity => baseCapacity * data.SiloLevel;
        private int upgradePrice => data.SiloLevel < maxLevel
            ? PerkEffects.ApplyDiscount(
                (int)(basePrice * Mathf.Pow(priceFactor, data.SiloLevel - 1)),
                PerkEffects.GetDiscount(
                    PerkEffectType.BuildingUpgradeDiscount))
            : -1;

        public Location Location => Location.Silo;

        // For storing all farmers data
        private List<FarmerData> farmerDatabase = new List<FarmerData>();

        private bool isWithdrawing;
        private bool isUpgrading;
        private bool rewardedUpgradeInProgress;

        void Awake()
        {
            transform.localScale = Vector3.zero;
            inventory = GetComponent<Inventory>();
        }

        private void OnDisable()
        {
            PlayerInteraction.Unregister(this);
        }

        private void OnValidate()
        {
            PopulateRoutesFromLegacyFarms();
        }

        System.Collections.IEnumerator Start()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            saveEventSource = IslandManager.Instance;

            // Generate a unique identifier for the silo
            siloId = $"{gameObject.name} {(transform.parent != null ? transform.parent.name : "")}";

            // Load silo data using the generated siloId
            data = saveEventSource.LoadSiloData(siloId);

            // If no data is found for this siloId, create new silo data with default values
            if (data == null)
            {
                // Initialize farmer levels to 0 (not hired) for each configured route.
                var farmerLevels = Enumerable.Repeat(
                    0,
                    ActiveFarmerCount).ToList();

                // Create new SiloData with an initial level of 1 and the initialized farmer levels
                data = new SiloData(siloId, 1, farmerLevels);
            }

            // Iterate through each configured farm to set up the corresponding farmer.
            for (int index = 0; index < ActiveFarmerCount; index++)
            {
                var farm = GetFarmerFarm(index);
                if (farm == null) continue;

                int level = 0; // Default level for a new farmer

                // Check if the current index has a level assigned in the loaded data
                if (index < data.FarmerLevels.Count)
                {
                    level = data.FarmerLevels[index]; // Use the existing level
                }
                else
                {
                    data.FarmerLevels.Add(level); // Add the default level if not present
                }

                // Create a FarmerData object with the relevant parameters
                var farmerData = new FarmerData(
                    level,                      // Current level of the farmer
                    farmerMaxLevel,             // Maximum level the farmer can achieve
                    farmerBaseCapacity,         // Base capacity for carrying crops
                    farmerBasePrice,            // Base price for upgrading the farmer
                    farmerPriceFactor,          // Price increase factor for upgrades
                    farm,                       // The farm assigned to the farmer
                    this,                       // Reference to the current silo
                    GetFarmerPath(index)        // Optional path from silo to farm
                );

                // Add the created FarmerData to the farmer database
                farmerDatabase.Add(farmerData);

                // Add an initial entry for the crop associated with the farm to the inventory with a count of 0.
                // This allows the SiloInfo to display the items that might be stored in this silo.
                inventory.AddItem(farm.CropData.ItemId, 0);

                // If the farmer level is greater than 0 (already hired), start a coroutine to spawn the farmer
                if (data.FarmerLevels[index] > 0) StartCoroutine(SpawnFarmer(index));
            }

            saveEventSource.OnSaveGame += SaveProgress;
        }

        private void OnDestroy()
        {
            if (saveEventSource != null)
                saveEventSource.OnSaveGame -= SaveProgress;
        }

        private void SaveProgress(GameData gameData)
        {
            int savedIndex = gameData.SiloDatabase.FindIndex(
                savedData => savedData.SiloId == siloId);

            if (savedIndex >= 0)
                gameData.SiloDatabase[savedIndex] = data;
            else
                gameData.SiloDatabase.Add(data);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                // Retrieve the PlayerController component
                player = other.GetComponent<PlayerController>();
                playerTransform = player != null ? player.transform : null;
                nextInteractionCheckTime = 0f;

                // Display the silo information UI (SiloInfo) at the current position of the silo.
                UIManager.Instance?.SiloInfo?.Show(transform.position, inventory.Items, capacity);
            }
        }

        void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                PlayerInteraction.Unregister(this);

                if (isUpgrading)
                    HideUpgrade(false);

                // Set the player reference to null, as the player is no longer within the trigger.
                player = null;
                playerTransform = null;

                // Hide the silo information UI, as the player has exited the trigger area.
                UIManager.Instance?.SiloInfo?.Hide();
            }
        }

        void Update()
        {
            // Exit early if no player is currently assigned.
            if (player == null) return;

            if (Time.time < nextInteractionCheckTime) return;
            nextInteractionCheckTime = Time.time + interactionCheckInterval;

            // Check if the player is near the silo (within nearDistance).
            if (IsPlayerNear())
            {
                // If the player is near and there are crops stored in silo (items exist in the inventory),
                if (HasStoredCrops())
                {
                    PlayerInteraction.Unregister(this);

                    // If the player is not currently withdrawing crops or upgrading,
                    // start the coroutine to withdraw crops.
                    if (!isWithdrawing && !isUpgrading) StartCoroutine(WithdrawCrop());
                }
                else
                {
                    if (!isUpgrading)
                        RegisterUpgradeInteraction();
                }
            }
            else
            {
                PlayerInteraction.Unregister(this);

                // If the player is not near and the upgrade option is currently shown,
                // hide the upgrade option.
                if (isUpgrading) HideUpgrade();
            }
        }

        public void Animate(bool instant, System.Action onFinished)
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

        bool IsPlayerNear()
        {
            if (playerTransform == null) return false;

            float sqrDistance = (playerTransform.position - transform.position).sqrMagnitude;
            return sqrDistance <= nearDistance * nearDistance;
        }

        public void CloseUpgradeWindow()
        {
            if (!isUpgrading) return;

            HideUpgrade();
            RegisterUpgradeInteraction();
            PlayerInteraction.Resume(this);
        }

        private void RegisterUpgradeInteraction()
        {
            if (player == null || UIManager.Instance == null || UIManager.Instance.SiloUpgrade == null)
                return;

            PlayerInteraction.Register(
                this,
                player,
                interactionPoint,
                () => PlayerInteraction.ResolveLabel(
                    interactionLabelOverride,
                    data != null
                        ? LocalizationManager.TrFormat(
                            "ui.silo.title_format",
                            data.SiloLevel)
                        : LocalizationManager.Tr(
                            "ui.silo.title",
                            "Силос")),
                ShowUpgrade);
        }

        void ShowUpgrade()
        {
            if (UIManager.Instance == null || UIManager.Instance.SiloUpgrade == null)
                return;

            // Define an action for upgrading the silo.
            // This will be called when the player confirms the silo upgrade.
            System.Action onSiloUpgrade = TryUpgradeSiloWithCoins;
            System.Action onRewardedSiloUpgrade = TryUpgradeSiloWithRewardedAd;

            // Define an action for upgrading a farmer.
            // This will be called when the player confirms a farmer upgrade.
            System.Action<int> onFarmerUpgrade = TryUpgradeFarmerWithCoins;
            System.Action<int> onRewardedFarmerUpgrade = TryUpgradeFarmerWithRewardedAd;

            // Show the silo upgrade UI with the current silo level, capacity, upgrade price,
            // and the actions defined for silo and farmer upgrades.
            UIManager.Instance.SiloUpgrade.Show(data.SiloLevel, capacity, upgradePrice, onSiloUpgrade,
                farmerDatabase, onFarmerUpgrade, CloseUpgradeWindow, onRewardedSiloUpgrade, onRewardedFarmerUpgrade
            );

            // Set the upgrading flag to true to indicate that the upgrade UI is currently active.
            isUpgrading = true;

            // Hide the silo information UI (SiloInfo) since the upgrade UI is now visible.
            UIManager.Instance.SiloInfo?.Hide();
        }

        private void TryUpgradeSiloWithCoins()
        {
            ApplySiloUpgrade(chargeCoins: true);
        }

        private void TryUpgradeSiloWithRewardedAd()
        {
            TryShowRewardedUpgrade(SiloUpgradeRewardTag, () => ApplySiloUpgrade(chargeCoins: false));
        }

        private void ApplySiloUpgrade(bool chargeCoins)
        {
            int price = upgradePrice;
            if (price <= 0) return;

            if (chargeCoins)
            {
                if (IslandManager.Instance.Coin < price)
                {
                    ShowNotEnoughCoinsMessage();
                    ShowUpgrade();
                    return;
                }

                IslandManager.Instance.Coin -= price;
            }

            data.SiloLevel++;
            SaveManager.Instance?.SaveNow(reason: "silo upgraded");
            QuestEvents.Report(QuestType.UpgradeSilo);

            ShowUpgrade();
        }

        private void TryUpgradeFarmerWithCoins(int index)
        {
            ApplyFarmerUpgrade(index, chargeCoins: true);
        }

        private void TryUpgradeFarmerWithRewardedAd(int index)
        {
            TryShowRewardedUpgrade(FarmerUpgradeRewardTag, () => ApplyFarmerUpgrade(index, chargeCoins: false));
        }

        private void ApplyFarmerUpgrade(int index, bool chargeCoins)
        {
            if (index < 0 || index >= farmerDatabase.Count) return;

            var farmer = farmerDatabase[index];
            if (farmer.Farm == null || !farmer.Farm.IsReady) return;

            int price = farmer.UpgradePrice;
            if (price <= 0) return;

            if (chargeCoins)
            {
                if (IslandManager.Instance.Coin < price)
                {
                    ShowNotEnoughCoinsMessage();
                    ShowUpgrade();
                    return;
                }

                IslandManager.Instance.Coin -= price;
            }

            if (farmer.Level == 0)
                StartCoroutine(SpawnFarmer(index));

            while (data.FarmerLevels.Count <= index)
                data.FarmerLevels.Add(0);

            farmer.Level++;
            data.FarmerLevels[index]++;
            SaveManager.Instance?.SaveNow(reason: "farmer upgraded");

            if (farmer.Level == 1)
                QuestEvents.Report(QuestType.HireFarmer);

            ShowUpgrade();
        }

        private bool TryShowRewardedUpgrade(string rewardTag, System.Action onRewarded)
        {
            if (rewardedUpgradeInProgress) return false;

            var gamePushService = GamePushService.Instance;
            if (gamePushService == null)
            {
                ShowRewardedAdUnavailableMessage();
                return false;
            }

            rewardedUpgradeInProgress = true;

            bool started = gamePushService.TryShowRewarded(
                rewardTag,
                _ => onRewarded?.Invoke(),
                _ => rewardedUpgradeInProgress = false);

            if (!started)
            {
                rewardedUpgradeInProgress = false;
                ShowRewardedAdUnavailableMessage();
            }

            return started;
        }

        private void ShowNotEnoughCoinsMessage()
        {
            UIManager.Instance.ShowMessage(LocalizationManager.Tr("ui.toast.not_enough_coins", "\u041c\u0430\u043b\u043e \u043c\u043e\u043d\u0435\u0442"));
        }

        private void ShowRewardedAdUnavailableMessage()
        {
            UIManager.Instance.ShowMessage(LocalizationManager.Tr("ui.toast.rewarded_ad_unavailable", "\u0420\u0435\u043a\u043b\u0430\u043c\u0430 \u043f\u043e\u043a\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u0430"));
        }

        void HideUpgrade(bool showInfo = true)
        {
            UIManager.Instance?.SiloUpgrade?.Hide();

            // Set the upgrading flag to false to indicate that the upgrade UI is no longer active.
            isUpgrading = false;

            // Show the silo information UI (SiloInfo) at the silo position,
            // This re-displays the silo information now that the upgrade UI is hidden.
            if (showInfo && player != null)
                UIManager.Instance?.SiloInfo?.Show(transform.position, inventory.Items, capacity);
        }

        IEnumerator SpawnFarmer(int index)
        {
            // Get the position of the island to determine where to spawn the farmer.
            var islandPos = GetComponentInParent<Island>().GetPosition();

            // Instantiate a new farmer prefab at the island's position with the current silo's rotation.
            var farmer = Instantiate(farmerPrefab, islandPos, transform.rotation);

            // Name the newly instantiated farmer for identification purposes.
            farmer.gameObject.name = $"Farmer_{index}_{islandPos}";

            // Initialize the newly instantiated farmer with the data from the farmer database.
            farmer.Initialize(farmerDatabase[index]);

            yield break;
        }

        private int FarmerCount => farmerRoutes.Count > 0 ? farmerRoutes.Count : farms.Count;
        private int ActiveFarmerCount =>
            enableLegacyWorkerSystem ? FarmerCount : 0;

        private Farm GetFarmerFarm(int index)
        {
            if (farmerRoutes.Count > 0)
            {
                if (index < 0 || index >= farmerRoutes.Count) return null;
                return farmerRoutes[index].Farm;
            }

            if (index < 0 || index >= farms.Count) return null;
            return farms[index];
        }

        private WaypointPath GetFarmerPath(int index)
        {
            if (index < 0 || index >= farmerRoutes.Count) return null;
            return farmerRoutes[index].Route;
        }

        private void PopulateRoutesFromLegacyFarms()
        {
            if (farms == null || farms.Count == 0) return;

            if (farmerRoutes == null)
                farmerRoutes = new List<FarmerRoute>();

            for (int i = 0; i < farms.Count; i++)
            {
                Farm legacyFarm = farms[i];

                if (i >= farmerRoutes.Count)
                {
                    farmerRoutes.Add(new FarmerRoute(legacyFarm, null));
                    continue;
                }

                farmerRoutes[i].SetFarmIfEmpty(legacyFarm);
            }
        }

        public bool DepositCrop(string itemId)
        {
            // Check if the inventory has reached its capacity for the specified item.
            if (inventory.CountItem(itemId) >= capacity) return false;

            // Add the specified item to the inventory.
            inventory.AddItem(itemId);

            // If there is a player present, update the silo information UI with the current inventory items and capacity.
            if (player != null)
                UIManager.Instance?.SiloInfo?.UpdateCropInfos(inventory.Items, capacity);

            // Return true to indicate that the crop was successfully deposited.
            return true;
        }

        IEnumerator WithdrawCrop()
        {
            // Set the flag indicating that a withdrawal process is in progress.
            isWithdrawing = true;

            // Initialize variables to track the elapsed time and pitch settings for sound effects.
            float elapsedTime = 0f;
            float initialPitch = 1f;
            float finalPitch = 3f;

            // Loop while the player is present, there are crops in silo, and the elapsed time is less than the maximum allowed withdraw time.
            while (player != null && elapsedTime < maxWithdrawTime)
            {
                // Get the first crop item in the inventory with a non-zero amount.
                var cropItem = GetFirstStoredCrop();
                if (cropItem == null) break;

                // Calculate the ratio of elapsed time to the maximum withdraw time.
                float timeRatio = Mathf.Clamp01(elapsedTime / maxWithdrawTime);
                float remainingTime = maxWithdrawTime - elapsedTime;

                // Determine the amount of crop to withdraw, ensuring it's at least 1 and does not exceed the crop item's available amount.
                int deductionAmount = Mathf.Max(1, Mathf.RoundToInt((cropItem.Amount * (1 - timeRatio)) / remainingTime));
                int actualDeduction = Mathf.Min(deductionAmount, cropItem.Amount);

                // Add the deducted amount to the player's inventory.
                if (!player.Inventory.AddItem(cropItem.ItemId, actualDeduction))
                    break;

                // Subtract the deducted amount from the silo inventory.
                inventory.SubtractItem(cropItem.ItemId, actualDeduction, false);

                // Update the silo information UI with the current inventory state.
                UIManager.Instance?.SiloInfo?.UpdateCropInfos(inventory.Items, capacity);

                // Calculate the current pitch for the sound effect based on the time ratio.
                float currentPitch = Mathf.Lerp(initialPitch, finalPitch, timeRatio);

                // Play the sound effect with the current pitch.
                AudioManager.Instance.PlaySFX(AudioID.Pop, pitch: currentPitch);

                Vector3 feedbackPosition =
                    transform.TransformPoint(Vector3.up * 2f);
                GameFeelManager gameFeel = UIManager.Instance != null
                    ? GameFeelManager.Ensure(UIManager.Instance)
                    : GameFeelManager.Instance;

                if (gameFeel == null
                    || !gameFeel.FlyItemToInventory(
                        cropItem.Data,
                        actualDeduction,
                        feedbackPosition))
                {
                    UIManager.Instance?.ShowHarvestPopup(
                        cropItem.Data,
                        actualDeduction,
                        feedbackPosition);
                }

                // Wait for a short period before continuing the loop.
                yield return new WaitForSeconds(0.05f);

                // Increment the elapsed time by the time taken for this frame.
                elapsedTime += Time.deltaTime;
            }

            // Reset the flag to indicate that the withdrawal process is complete.
            isWithdrawing = false;
        }

        private bool HasStoredCrops()
        {
            for (int i = 0; i < inventory.Items.Count; i++)
            {
                if (inventory.Items[i].Amount > 0)
                    return true;
            }

            return false;
        }

        private Item GetFirstStoredCrop()
        {
            for (int i = 0; i < inventory.Items.Count; i++)
            {
                if (inventory.Items[i].Amount > 0)
                    return inventory.Items[i];
            }

            return null;
        }

    }

    [System.Serializable]
    public class FarmerRoute
    {
        [SerializeField] private Farm farm;
        [SerializeField] private WaypointPath route;

        public Farm Farm => farm;
        public WaypointPath Route => route;

        public FarmerRoute(Farm farm, WaypointPath route)
        {
            this.farm = farm;
            this.route = route;
        }

        public void SetFarmIfEmpty(Farm fallbackFarm)
        {
            if (farm == null)
                farm = fallbackFarm;
        }
    }

    public class FarmerData
    {
        public int Level { get; set; }

        private int maxLevel;
        private int baseCapacity;
        private int basePrice;
        private float priceFactor;

        public int Capacity => baseCapacity + (Level * 10);
        public int UpgradePrice => CalculateUpgradePrice();
        public Farm Farm { get; private set; }
        public Silo Silo { get; private set; }
        public WaypointPath Route { get; private set; }
        public Vector3Int FarmIslandPosition { get; private set; }
        public Vector3Int SiloIslandPosition { get; private set; }

        public FarmerData(int level, int maxLevel, int baseCapacity, int basePrice, float priceFactor, Farm farm, Silo silo, WaypointPath route)
        {
            Level = level;
            this.maxLevel = maxLevel;
            this.baseCapacity = baseCapacity;
            this.basePrice = basePrice;
            this.priceFactor = priceFactor;
            Farm = farm;
            Silo = silo;
            Route = route;

            FarmIslandPosition = IslandManager.Instance.GetCurrentIsland(farm.transform.position).GetPosition();
            SiloIslandPosition = IslandManager.Instance.GetCurrentIsland(silo.transform.position).GetPosition();
        }

        private int CalculateUpgradePrice()
        {
            if (Level >= maxLevel) return -1;
            return (int)(basePrice * Mathf.Pow(priceFactor, Level));
        }
    }
}
