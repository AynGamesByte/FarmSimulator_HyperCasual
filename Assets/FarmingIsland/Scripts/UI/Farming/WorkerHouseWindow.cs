using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class WorkerHouseWindow : MonoBehaviour
    {
        private static readonly Color OverlayColor =
            new Color(0f, 0f, 0f, 0f);
        private static readonly Color PanelColor =
            new Color(0.13f, 0.12f, 0.16f, 0.99f);
        private static readonly Color CardColor =
            new Color(0.20f, 0.18f, 0.23f, 1f);
        private static readonly Color AccentColor =
            new Color(0.24f, 0.70f, 0.31f, 1f);
        private static readonly Color SecondaryColor =
            new Color(0.95f, 0.64f, 0.18f, 1f);
        private static readonly Color DisabledColor =
            new Color(0.34f, 0.34f, 0.38f, 1f);
        private static readonly Color EnoughColor =
            new Color(0.31f, 0.86f, 0.36f, 1f);
        private static readonly Color MissingColor =
            new Color(0.92f, 0.29f, 0.29f, 1f);
        private static readonly Color DividerColor =
            new Color(0.30f, 0.28f, 0.33f, 0.80f);
        private static readonly Color ToggleOffColor =
            new Color(0.30f, 0.28f, 0.33f, 1f);

        [SerializeField] private Sprite roundedSprite;
        [SerializeField] private Sprite storageIconSprite;
        [SerializeField] private Sprite workerPortraitSprite;
        [SerializeField] private Sprite workSpeedIconSprite;
        [SerializeField] private Sprite harvestRadiusIconSprite;
        [SerializeField] private Sprite harvestYieldIconSprite;

        private sealed class CostView
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text Amount;
        }

        private sealed class WorkerStatView
        {
            public TMP_Text Value;
        }

        private enum WindowTab
        {
            Storage,
            Worker
        }

        private readonly List<CostView> houseCostViews =
            new List<CostView>();

        private FarmWorkerHouse house;
        private PlayerController player;
        private TMP_FontAsset font;

        private Button closeButton;
        private TMP_Text titleText;
        private Button storageTabButton;
        private Image storageTabImage;
        private TMP_Text storageTabText;
        private Button workerTabButton;
        private Image workerTabImage;
        private TMP_Text workerTabText;
        private GameObject storageRoot;
        private GameObject workerRoot;

        private Image cropIcon;
        private TMP_Text cropNameText;
        private TMP_Text storageAmountText;
        private Image storageFill;
        private Button collectButton;
        private TMP_Text collectButtonText;
        private Toggle autoSellToggle;
        private TMP_Text autoSellLabel;
        private TMP_Text houseLevelText;
        private TMP_Text houseNextText;
        private RectTransform houseCosts;
        private Button houseUpgradeButton;
        private TMP_Text houseUpgradeButtonText;
        private Image houseUpgradeButtonImage;

        private TMP_Text workerLevelText;
        private TMP_Text workerNextTitleText;
        private Image workerCostIcon;
        private TMP_Text workerCostText;
        private Button workerActionButton;
        private TMP_Text workerActionButtonText;
        private Image workerActionButtonImage;
        private WorkerStatView workSpeedView;
        private WorkerStatView harvestRadiusView;
        private WorkerStatView harvestYieldView;

        [SerializeField] private Sprite upgradeArrowSprite;

        private float nextRefreshTime;
        private bool suppressAutoSellCallback;
        private bool collectGuideShown;
        private WindowTab selectedTab = WindowTab.Storage;
        private Color neutralSurfaceColor = DisabledColor;

        private void Awake()
        {
            if (transform.Find("Panel/Tabs") == null)
            {
                Debug.LogError(
                    "WorkerHouseWindow prefab layout is missing. Rebuild the UI prefabs in Edit Mode.",
                    this);
                enabled = false;
                return;
            }

            font = ResolveFont();
            CacheUiReferences();
            CachePaletteColors();
            BindUiEvents();
            SetTab(selectedTab);

            // A Resources prefab is instantiated inactive. Show() can assign
            // the house before SetActive(true) invokes Awake(), so calling
            // Hide() here would erase that context and immediately close the
            // freshly opened window.
            if (house == null)
                gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            Unsubscribe();

            if (closeButton != null)
                closeButton.onClick.RemoveListener(Close);
            if (storageTabButton != null)
                storageTabButton.onClick.RemoveListener(ShowStorageTab);
            if (workerTabButton != null)
                workerTabButton.onClick.RemoveListener(ShowWorkerTab);
            if (collectButton != null)
                collectButton.onClick.RemoveListener(Collect);
            if (autoSellToggle != null)
            {
                autoSellToggle.onValueChanged.RemoveListener(
                    HandleAutoSellChanged);
            }
            if (houseUpgradeButton != null)
                houseUpgradeButton.onClick.RemoveListener(UpgradeHouse);
            if (workerActionButton != null)
                workerActionButton.onClick.RemoveListener(HandleWorkerAction);
        }

        private void Update()
        {
            if (!gameObject.activeSelf || Time.unscaledTime < nextRefreshTime)
                return;

            nextRefreshTime = Time.unscaledTime + 0.25f;
            Refresh();
        }

        public void Show(
            FarmWorkerHouse workerHouse,
            PlayerController currentPlayer)
        {
            Unsubscribe();
            house = workerHouse;
            player = currentPlayer;
            collectGuideShown = false;
            Subscribe();

            WindowScaleAnimation.Show(gameObject, Close);
            RefreshStaticLabels();
            SetTab(house != null && house.IsWorkerHired
                ? WindowTab.Storage : WindowTab.Worker);
            QuestManager.Instance?.RefreshTutorialState();
            Refresh();
            if (QuestManager.Instance != null && QuestManager.Instance.IsHiringWorker &&
                workerActionButton != null)
                ShowTutorialTarget(workerActionButton);
        }

        public void Hide()
        {
            collectGuideShown = false;
            TutorialOverlay.HideCurrent();
            Unsubscribe();
            house = null;
            player = null;
            WindowScaleAnimation.Hide(gameObject);
        }

        public void Refresh()
        {
            if (house == null) return;

            RefreshStorage();
            RefreshHouseUpgrade();
            RefreshWorker();
            RefreshCollectionGuide();
        }

        private void RefreshCollectionGuide()
        {
            bool shouldGuide = selectedTab == WindowTab.Storage &&
                QuestManager.Instance != null &&
                QuestManager.Instance.IsCollectingHouseCropAt(house) &&
                collectButton != null && collectButton.interactable;
            if (shouldGuide && !collectGuideShown)
            {
                ShowTutorialTarget(collectButton);
                collectGuideShown = true;
            }
            else if (!shouldGuide && collectGuideShown)
            {
                TutorialOverlay.HideCurrent();
                collectGuideShown = false;
            }
        }

        private void RefreshStorage()
        {
            CropData crop = house.CropData;

            if (titleText != null)
            {
                string cropName = crop != null
                    ? crop.DisplayName
                    : LocalizationManager.Tr(
                        "ui.item.generic",
                        "Ресурс");
                titleText.text =
                    $"{house.DisplayName.ToUpperInvariant()} — {cropName.ToUpperInvariant()}";
            }

            if (cropIcon != null)
            {
                cropIcon.sprite = crop != null ? crop.Icon : null;
                cropIcon.enabled = cropIcon.sprite != null;
            }

            if (cropNameText != null)
            {
                cropNameText.text = crop != null
                    ? crop.DisplayName
                    : string.Empty;
            }

            int stored = house.StorageAmount;
            int capacity = house.StorageCapacity;

            if (storageAmountText != null)
                storageAmountText.text = $"{stored} / {capacity}";

            if (storageFill != null)
            {
                float normalized = capacity > 0
                    ? Mathf.Clamp01((float)stored / capacity)
                    : 0f;
                RectTransform fillRect =
                    storageFill.rectTransform;
                fillRect.anchorMin = Vector2.zero;
                fillRect.anchorMax =
                    new Vector2(normalized, 1f);
                fillRect.offsetMin = new Vector2(2f, 2f);
                fillRect.offsetMax = new Vector2(-2f, -2f);
                storageFill.enabled = normalized > 0f;
            }

            bool canCollect = stored > 0
                && player != null
                && player.Inventory != null
                && crop != null
                && player.Inventory.GetAddableAmount(
                    crop.ItemId,
                    stored) > 0;

            SetButtonState(
                collectButton,
                collectButton != null
                    ? collectButton.GetComponent<Image>()
                    : null,
                canCollect,
                AccentColor);

            if (collectButtonText != null)
            {
                collectButtonText.text = stored > 0
                    ? LocalizationManager.Tr(
                        "ui.worker_house.collect_all",
                        "ЗАБРАТЬ ВСЁ")
                    : LocalizationManager.Tr(
                        "ui.worker_house.storage_empty",
                        "СКЛАД ПУСТ");
            }

            if (autoSellToggle != null)
            {
                suppressAutoSellCallback = true;
                autoSellToggle.isOn = house.AutoSellEnabled;
                suppressAutoSellCallback = false;
                autoSellToggle.interactable =
                    crop != null && crop.Price > 0;
                UpdateAutoSellVisual(house.AutoSellEnabled);
            }

            if (autoSellLabel != null)
            {
                autoSellLabel.text = LocalizationManager.Tr(
                    "ui.worker_house.auto_sell",
                    "АВТОПРОДАЖА");
                autoSellLabel.color =
                    new Color(0.86f, 0.85f, 0.89f, 1f);
            }
        }

        private void RefreshHouseUpgrade()
        {
            if (houseLevelText != null)
            {
                houseLevelText.text = LocalizationManager.TrFormat(
                    "ui.worker_house.house_level_format",
                    house.HouseLevel,
                    house.MaxHouseLevel);
            }

            WorkerHouseUpgradeCost upgrade =
                house.GetNextHouseUpgrade();

            if (upgrade != null)
            {
                int nextCapacity = house.Config.GetStorageCapacity(
                    house.HouseLevel + 1);
                string capacityLabel = LocalizationManager.Tr(
                    "ui.worker_house.capacity",
                    "Вместимость:");

                if (houseNextText != null)
                {
                    houseNextText.text =
                        $"{capacityLabel} "
                        + $"<color=#62E878>{nextCapacity}</color>";
                }
            }
            else
            {
                string maxMessage = LocalizationManager.Tr(
                    "ui.worker_house.house_max",
                    "Вместимость улучшена до максимума");
                if (houseNextText != null)
                {
                    houseNextText.text = maxMessage;
                }
            }

            RefreshHouseCosts(upgrade);

            bool canAfford = upgrade != null
                && HasEnough(upgrade.Costs);
            SetButtonState(
                houseUpgradeButton,
                houseUpgradeButtonImage,
                canAfford,
                AccentColor);

            if (houseUpgradeButtonText != null)
            {
                houseUpgradeButtonText.text = upgrade != null
                    ? canAfford
                        ? LocalizationManager.Tr(
                            "ui.worker_house.upgrade_storage",
                            "УЛУЧШИТЬ СКЛАД")
                        : LocalizationManager.Tr(
                            "ui.toast.not_enough_resources",
                            "НЕ ХВАТАЕТ РЕСУРСОВ")
                    : LocalizationManager.Tr(
                        "ui.upgrade.max_level",
                        "МАКС. УРОВЕНЬ");
            }
        }

        private void RefreshWorker()
        {
            bool hired = house.IsWorkerHired;
            FarmWorkerStats currentStats = house.GetWorkerStats();
            FarmWorkerLevelUpgrade nextUpgrade =
                house.GetNextWorkerUpgrade();
            bool hasNextLevel = hired && nextUpgrade != null;
            FarmWorkerStats nextStats = hasNextLevel
                ? house.Config.GetStats(nextUpgrade.TargetLevel)
                : currentStats;

            if (workerNextTitleText != null)
            {
                workerNextTitleText.text = !hired
                    ? LocalizationManager.Tr(
                        "ui.worker_house.hire_title",
                        "НАЙМ РАБОЧЕГО")
                    : nextUpgrade != null
                        ? LocalizationManager.Tr(
                            "ui.worker_house.worker_upgrade_title",
                            "УЛУЧШЕНИЕ РАБОЧЕГО")
                        : LocalizationManager.Tr(
                            "ui.worker_house.worker_max",
                            "РАБОЧИЙ ПОЛНОСТЬЮ УЛУЧШЕН");
            }

            if (workerLevelText != null)
            {
                workerLevelText.text = hired
                    ? LocalizationManager.TrFormat(
                        "ui.worker_house.worker_level_format",
                        house.WorkerLevel,
                        house.MaxWorkerLevel)
                    : LocalizationManager.Tr(
                        "ui.worker_house.worker_not_hired",
                        "Рабочий ещё не нанят");
            }

            SetWorkerStatView(
                workSpeedView,
                FormatNumber(currentStats.WorkSpeed),
                FormatNumber(nextStats.WorkSpeed),
                hasNextLevel);
            SetWorkerStatView(
                harvestRadiusView,
                FormatNumber(currentStats.HarvestRadius),
                FormatNumber(nextStats.HarvestRadius),
                hasNextLevel);
            SetWorkerStatView(
                harvestYieldView,
                currentStats.MinHarvestYield.ToString(),
                nextStats.MinHarvestYield.ToString(),
                hasNextLevel);

            int actionCost;
            bool canAfford;
            string actionLabel;

            if (!hired)
            {
                actionCost = house.HirePrice;
                canAfford = IslandManager.Instance != null
                    && IslandManager.Instance.Coin >= actionCost;
                actionLabel = canAfford
                    ? LocalizationManager.Tr(
                        "ui.worker_house.hire",
                        "НАНЯТЬ РАБОЧЕГО")
                    : LocalizationManager.Tr(
                        "ui.toast.not_enough_resources",
                        "НЕ ХВАТАЕТ РЕСУРСОВ");
            }
            else if (nextUpgrade != null)
            {
                actionCost = nextUpgrade.CoinCost;
                canAfford = IslandManager.Instance != null
                    && IslandManager.Instance.Coin >= actionCost;
                actionLabel = canAfford
                    ? LocalizationManager.Tr(
                        "ui.worker_house.upgrade_worker",
                        "УЛУЧШИТЬ РАБОЧЕГО")
                    : LocalizationManager.Tr(
                        "ui.toast.not_enough_resources",
                        "НЕ ХВАТАЕТ РЕСУРСОВ");
            }
            else
            {
                actionCost = 0;
                canAfford = false;
                actionLabel = LocalizationManager.Tr(
                    "ui.upgrade.max_level",
                    "МАКС. УРОВЕНЬ");
            }

            if (workerCostIcon != null)
            {
                workerCostIcon.sprite = ResolveCoinIcon();
                workerCostIcon.enabled =
                    actionCost > 0 && workerCostIcon.sprite != null;
            }

            if (workerCostText != null)
            {
                workerCostText.gameObject.SetActive(actionCost > 0);
                workerCostText.text = actionCost.ToString();
                workerCostText.color =
                    canAfford ? EnoughColor : MissingColor;
            }

            SetButtonState(
                workerActionButton,
                workerActionButtonImage,
                canAfford,
                AccentColor);

            if (workerActionButtonText != null)
                workerActionButtonText.text = actionLabel;
        }

        private void RefreshHouseCosts(
            WorkerHouseUpgradeCost upgrade)
        {
            if (houseCosts != null)
                houseCosts.gameObject.SetActive(upgrade != null);

            for (int i = 0; i < houseCostViews.Count; i++)
                houseCostViews[i].Root.SetActive(false);

            if (upgrade == null) return;

            IReadOnlyList<BuildingCost> costs = upgrade.Costs;
            int viewIndex = 0;
            for (int i = 0;
                 i < costs.Count && viewIndex < houseCostViews.Count;
                 i++)
            {
                BuildingCost cost = costs[i];
                if (cost == null || !cost.IsValid) continue;

                CostView view = houseCostViews[viewIndex++];
                view.Root.SetActive(true);
                view.Icon.sprite =
                    cost.Type == BuildingCostType.Coins
                        ? ResolveCoinIcon()
                        : cost.Item != null
                            ? cost.Item.Icon
                            : null;
                view.Icon.enabled = view.Icon.sprite != null;

                int amount = UpgradeCostUtility
                    .GetBuildingUpgradeAmount(cost);
                view.Amount.text = amount.ToString();
                view.Amount.color = cost.HasEnough(
                        player != null ? player.Inventory : null,
                        amount)
                    ? EnoughColor
                    : MissingColor;
            }
        }

        private bool HasEnough(
            IReadOnlyList<BuildingCost> costs)
        {
            Inventory inventory =
                player != null ? player.Inventory : null;
            return UpgradeCostUtility.HasEnoughBuildingUpgrade(
                costs,
                inventory);
        }

        private void SetWorkerStatView(
            WorkerStatView view,
            string currentValue,
            string nextValue,
            bool showNext)
        {
            if (view?.Value == null) return;

            bool changed = showNext && currentValue != nextValue;
            view.Value.text = showNext
                ? nextValue
                : currentValue;
            view.Value.color = changed
                ? EnoughColor
                : Color.white;
        }

        private WorkerStatView FindWorkerStatView(
            Transform worker,
            string cardName)
        {
            Transform card = worker != null
                ? worker.Find(cardName)
                : null;
            if (card == null) return null;

            return new WorkerStatView
            {
                Value = FindComponent<TMP_Text>(
                            card,
                            "NextValue")
                        ?? FindComponent<TMP_Text>(
                            card,
                            "CurrentValue")
            };
        }

        private static string FormatNumber(float value)
        {
            return value.ToString("0.##");
        }

        private void BindUiEvents()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
            if (storageTabButton != null)
                storageTabButton.onClick.AddListener(ShowStorageTab);
            if (workerTabButton != null)
                workerTabButton.onClick.AddListener(ShowWorkerTab);
            if (collectButton != null)
                collectButton.onClick.AddListener(Collect);
            if (autoSellToggle != null)
            {
                autoSellToggle.onValueChanged.AddListener(
                    HandleAutoSellChanged);
            }
            if (houseUpgradeButton != null)
                houseUpgradeButton.onClick.AddListener(UpgradeHouse);
            if (workerActionButton != null)
                workerActionButton.onClick.AddListener(HandleWorkerAction);
        }

        private void Subscribe()
        {
            if (house != null)
                house.Changed += Refresh;

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged += HandleCoinChanged;

            LocalizationManager.LanguageChanged += OnLanguageChanged;
        }

        private void Unsubscribe()
        {
            if (house != null)
                house.Changed -= Refresh;

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged -= HandleCoinChanged;

            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void Close()
        {
            if (house != null)
                house.CloseWindow();
            else
                Hide();
        }

        private void Collect()
        {
            house?.CollectStoredCrop(player);
            Refresh();
        }

        private void HandleAutoSellChanged(bool enabled)
        {
            if (suppressAutoSellCallback) return;

            if (house == null)
                return;

            if (!enabled)
            {
                house.SetAutoSellEnabled(false);
                Refresh();
                return;
            }

            if (house.IsAutoSellUnlocked)
            {
                house.SetAutoSellEnabled(true);
                Refresh();
                return;
            }

            suppressAutoSellCallback = true;
            autoSellToggle?.SetIsOnWithoutNotify(false);
            suppressAutoSellCallback = false;
            UpdateAutoSellVisual(false);

            if (!AutoSellPurchaseWindow.Show(house))
            {
                UIManager.Instance?.ShowMessage(
                    LocalizationManager.Tr(
                        "ui.toast.purchase_unavailable",
                        "\u041f\u043e\u043a\u0443\u043f\u043a\u0438 \u0441\u0435\u0439\u0447\u0430\u0441 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u044b"));
            }

            Refresh();
        }

        private void UpgradeHouse()
        {
            house?.TryUpgradeHouse(
                player != null ? player.Inventory : null);
            Refresh();
        }

        private void HandleWorkerAction()
        {
            if (house == null) return;

            if (house.IsWorkerHired)
                house.TryUpgradeWorker();
            else
                house.TryHireWorker();

            Refresh();
        }

        private void HandleCoinChanged(int _)
        {
            Refresh();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            TMP_Text[] texts =
                GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
                LocalizationManager.ApplyCurrentFont(texts[i]);

            RefreshStaticLabels();
            Refresh();
        }

        private void RefreshStaticLabels()
        {
            SetStaticLabel("Panel/Tabs/StorageTab/Label", "ui.worker_house.storage", "STORAGE");
            SetStaticLabel("Panel/Tabs/WorkerTab/Label", "ui.worker_house.worker", "WORKER");
            SetStaticLabel("Panel/Storage/StorageUpgrade/StorageUpgradeTitle", "ui.worker_house.next_upgrade_title", "NEXT UPGRADE:");
            SetStaticLabel("Panel/Worker/WorkerUpgradeTitle", "ui.worker_house.worker_upgrade_title", "WORKER UPGRADE");
            SetStaticLabel("Panel/Worker/WorkSpeedCard/Label", "ui.worker_house.stat_work", "Work speed");
            SetStaticLabel("Panel/Worker/HarvestRadiusCard/Label", "ui.worker_house.stat_harvest_radius", "Harvest radius");
            SetStaticLabel("Panel/Worker/HarvestYieldCard/Label", "ui.worker_house.stat_yield", "Yield");
        }

        private void SetStaticLabel(string path, string key, string fallback)
        {
            TMP_Text label = transform.Find(path)?.GetComponent<TMP_Text>();
            if (label != null)
                label.text = LocalizationManager.Tr(key, fallback);
        }

        private void CacheUiReferences()
        {
            RectTransform panel =
                transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            font = ResolveFont();
            titleText = FindComponent<TMP_Text>(panel, "Title");
            closeButton =
                FindComponent<Button>(panel, "CloseButton")
                ?? FindComponent<Button>(panel, "CloseButton (1)");

            storageTabButton =
                FindComponent<Button>(panel, "Tabs/StorageTab");
            storageTabImage = storageTabButton != null
                ? storageTabButton.GetComponent<Image>()
                : null;
            storageTabText = storageTabButton != null
                ? storageTabButton.GetComponentInChildren<TMP_Text>(true)
                : null;
            workerTabButton =
                FindComponent<Button>(panel, "Tabs/WorkerTab");
            workerTabImage = workerTabButton != null
                ? workerTabButton.GetComponent<Image>()
                : null;
            workerTabText = workerTabButton != null
                ? workerTabButton.GetComponentInChildren<TMP_Text>(true)
                : null;

            Transform storage = panel.Find("Storage");
            storageRoot = storage != null
                ? storage.gameObject
                : null;
            if (storage != null)
            {
                cropIcon = FindComponent<Image>(
                    storage,
                    "StorageSummary/CropIcon");
                cropNameText = FindComponent<TMP_Text>(
                    storage,
                    "StorageSummary/CropName");
                storageAmountText = FindComponent<TMP_Text>(
                    storage,
                    "StorageSummary/StorageAmount");
                storageFill = FindComponent<Image>(
                    storage,
                    "StorageSummary/StorageBar/Fill");
                collectButton = FindComponent<Button>(
                    storage,
                    "StorageSummary/CollectButton");
                collectButtonText = collectButton != null
                    ? collectButton.GetComponentInChildren<TMP_Text>(true)
                    : null;
                autoSellToggle = FindComponent<Toggle>(
                    storage,
                    "StorageSummary/AutoSellToggle");
                autoSellLabel = FindComponent<TMP_Text>(
                    storage,
                    "StorageSummary/AutoSellToggle/Label");
                houseLevelText = FindComponent<TMP_Text>(
                    storage,
                    "StorageUpgrade/HouseLevel");
                houseNextText = FindComponent<TMP_Text>(
                    storage,
                    "StorageUpgrade/HouseNext");
                houseCosts = storage.Find(
                    "StorageUpgrade/HouseCosts") as RectTransform;
                houseCostViews.Clear();
                if (houseCosts != null)
                {
                    for (int i = 0; i < houseCosts.childCount; i++)
                    {
                        Transform root = houseCosts.GetChild(i);
                        Image icon = FindComponent<Image>(root, "Icon");
                        TMP_Text amount = FindComponent<TMP_Text>(
                            root,
                            "Amount");
                        if (icon == null || amount == null) continue;

                        houseCostViews.Add(new CostView
                        {
                            Root = root.gameObject,
                            Icon = icon,
                            Amount = amount
                        });
                    }
                }
                houseUpgradeButton = FindComponent<Button>(
                    storage,
                    "StorageUpgrade/HouseUpgradeButton");
                houseUpgradeButtonImage =
                    houseUpgradeButton != null
                        ? houseUpgradeButton.GetComponent<Image>()
                        : null;
                houseUpgradeButtonText =
                    houseUpgradeButton != null
                        ? houseUpgradeButton
                            .GetComponentInChildren<TMP_Text>(true)
                        : null;
            }

            Transform worker = panel.Find("Worker");
            workerRoot = worker != null
                ? worker.gameObject
                : null;
            if (worker != null)
            {
                workerLevelText = FindComponent<TMP_Text>(
                    worker,
                    "WorkerLevelBadge/WorkerLevel");
                workerNextTitleText = FindComponent<TMP_Text>(
                    worker,
                    "WorkerUpgradeTitle");
                workSpeedView = FindWorkerStatView(
                    worker,
                    "WorkSpeedCard");
                harvestRadiusView = FindWorkerStatView(
                    worker,
                    "HarvestRadiusCard");
                harvestYieldView = FindWorkerStatView(
                    worker,
                    "HarvestYieldCard");
                workerCostIcon = FindComponent<Image>(
                    worker,
                    "PriceCard/WorkerCostIcon");
                workerCostText = FindComponent<TMP_Text>(
                    worker,
                    "PriceCard/WorkerCost");
                workerActionButton = FindComponent<Button>(
                    worker,
                    "WorkerActionButton");
                workerActionButtonImage =
                    workerActionButton != null
                        ? workerActionButton.GetComponent<Image>()
                        : null;
                workerActionButtonText =
                    workerActionButton != null
                        ? workerActionButton
                            .GetComponentInChildren<TMP_Text>(true)
                        : null;
            }
        }

        private void ShowStorageTab()
        {
            SetTab(WindowTab.Storage);
            RefreshCollectionGuide();
        }

        private void ShowWorkerTab()
        {
            SetTab(WindowTab.Worker);
            if (QuestManager.Instance != null && QuestManager.Instance.IsHiringWorker &&
                workerActionButton != null)
                ShowTutorialTarget(workerActionButton);
        }

        private void ShowTutorialTarget(Button target)
        {
            TutorialOverlay.Show(new[]
            {
                target.transform as RectTransform,
                closeButton != null ? closeButton.transform as RectTransform : null
            });
        }

        private void SetTab(WindowTab tab)
        {
            selectedTab = tab;
            bool storageSelected = tab == WindowTab.Storage;

            storageRoot?.SetActive(storageSelected);
            workerRoot?.SetActive(!storageSelected);
            SetTabVisual(
                storageTabImage,
                storageTabText,
                storageSelected);
            SetTabVisual(
                workerTabImage,
                workerTabText,
                !storageSelected);
        }

        private void SetTabVisual(
            Image background,
            TMP_Text label,
            bool selected)
        {
            if (background != null)
            {
                background.color = selected
                    ? SecondaryColor
                    : neutralSurfaceColor;
            }

            if (label != null)
                label.color = Color.white;
        }

        private void BuildEditorLayout()
        {
            RectTransform root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            Image overlay = GetComponent<Image>();
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            font = ResolveFont();

            RectTransform panel = CreatePanel(
                "Panel",
                root,
                PanelColor,
                new Vector2(880f, 780f));
            panel.localScale = Vector3.one * 2f;
            AddOutline(
                panel.gameObject,
                new Color(0f, 0f, 0f, 0.9f),
                new Vector2(2f, -2f));

            TMP_Text title = CreateText(
                "Title",
                panel,
                string.Empty,
                32f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 344f),
                new Vector2(700f, 54f));
            AddTextShadow(title);

            CreateButton(
                "CloseButton",
                panel,
                new Vector2(398f, 344f),
                new Vector2(58f, 58f),
                new Color(0.68f, 0.22f, 0.20f, 1f),
                "×",
                38f);

            RectTransform tabs = CreatePanel(
                "Tabs",
                panel,
                Color.clear,
                new Vector2(800f, 66f));
            tabs.anchoredPosition = new Vector2(0f, 286f);
            tabs.GetComponent<Image>().raycastTarget = false;

            Button storageTab = CreateButton(
                "StorageTab",
                tabs,
                new Vector2(-202f, 0f),
                new Vector2(394f, 66f),
                SecondaryColor,
                LocalizationManager.Tr(
                    "ui.worker_house.storage",
                    "СКЛАД"),
                28f);
            RectTransform storageTabLabel = storageTab
                .GetComponentInChildren<TMP_Text>(true)
                .rectTransform;
            storageTabLabel.anchoredPosition = new Vector2(25f, 0f);
            storageTabLabel.sizeDelta = new Vector2(290f, 56f);
            Image storageTabIcon = CreateImage(
                "Icon",
                storageTab.transform as RectTransform,
                new Vector2(-118f, 0f),
                new Vector2(46f, 46f));
            storageTabIcon.sprite = storageIconSprite;
            storageTabIcon.enabled = storageIconSprite != null;

            Button workerTab = CreateButton(
                "WorkerTab",
                tabs,
                new Vector2(202f, 0f),
                new Vector2(394f, 66f),
                CardColor,
                LocalizationManager.Tr(
                    "ui.worker_house.worker",
                    "РАБОЧИЙ"),
                28f);
            RectTransform workerTabLabel = workerTab
                .GetComponentInChildren<TMP_Text>(true)
                .rectTransform;
            workerTabLabel.anchoredPosition = new Vector2(25f, 0f);
            workerTabLabel.sizeDelta = new Vector2(290f, 56f);
            Image workerTabIcon = CreateImage(
                "Icon",
                workerTab.transform as RectTransform,
                new Vector2(-118f, 0f),
                new Vector2(44f, 44f));
            workerTabIcon.sprite = workerPortraitSprite;
            workerTabIcon.enabled = workerPortraitSprite != null;

            BuildStoragePanel(panel);
            BuildWorkerPanel(panel);
        }

        private void BuildStoragePanel(RectTransform panel)
        {
            RectTransform storage = CreatePanel(
                "Storage",
                panel,
                Color.clear,
                new Vector2(820f, 580f));
            storage.anchoredPosition = new Vector2(0f, -42f);
            storage.GetComponent<Image>().raycastTarget = false;

            RectTransform summary = CreatePanel(
                "StorageSummary",
                storage,
                CardColor,
                new Vector2(790f, 240f));
            summary.anchoredPosition = new Vector2(0f, 155f);
            AddOutline(
                summary.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            CreateImage(
                "CropIcon",
                summary,
                new Vector2(-265f, 0f),
                new Vector2(156f, 156f));

            CreateText(
                "CropName",
                summary,
                string.Empty,
                23f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(85f, 86f),
                new Vector2(430f, 34f));
            CreateText(
                "AvailableLabel",
                summary,
                LocalizationManager.Tr(
                    "ui.worker_house.available",
                    "В НАЛИЧИИ:"),
                19f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(85f, 54f),
                new Vector2(430f, 30f));
            CreateText(
                "StorageAmount",
                summary,
                string.Empty,
                46f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(85f, 12f),
                new Vector2(430f, 62f));

            RectTransform bar = CreatePanel(
                "StorageBar",
                summary,
                new Color(0.10f, 0.09f, 0.13f, 1f),
                new Vector2(420f, 32f));
            bar.anchoredPosition = new Vector2(85f, -38f);
            Image barImage = bar.GetComponent<Image>();
            barImage.sprite = null;
            barImage.type = Image.Type.Simple;

            Image fill = CreateImage(
                "Fill",
                bar,
                Vector2.zero,
                new Vector2(416f, 28f));
            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            fill.color = SecondaryColor;
            fill.sprite = null;
            fill.preserveAspect = false;
            fill.type = Image.Type.Simple;

            CreateButton(
                "CollectButton",
                summary,
                new Vector2(0f, -88f),
                new Vector2(310f, 60f),
                AccentColor,
                string.Empty,
                23f);

            CreateAutoSellToggle(
                summary,
                new Vector2(255f, -88f),
                new Vector2(190f, 58f));

            RectTransform upgrade = CreatePanel(
                "StorageUpgrade",
                storage,
                CardColor,
                new Vector2(790f, 270f));
            upgrade.anchoredPosition = new Vector2(0f, -145f);
            AddOutline(
                upgrade.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            CreateText(
                "StorageUpgradeTitle",
                upgrade,
                LocalizationManager.Tr(
                    "ui.worker_house.next_upgrade_title",
                    "СЛЕДУЮЩЕЕ УЛУЧШЕНИЕ:"),
                22f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 103f),
                new Vector2(520f, 34f));

            RectTransform levelBadge = CreatePanel(
                "StorageLevelBadge",
                upgrade,
                new Color(0.16f, 0.15f, 0.20f, 1f),
                new Vector2(170f, 36f));
            levelBadge.anchoredPosition =
                new Vector2(-294f, 103f);
            AddOutline(
                levelBadge.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            CreateText(
                "HouseLevel",
                upgrade,
                string.Empty,
                16f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(-294f, 103f),
                new Vector2(164f, 32f));

            CreateText(
                "HouseNext",
                upgrade,
                string.Empty,
                24f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(24f, 61f),
                new Vector2(620f, 42f));

            GameObject costsObject = new GameObject(
                "HouseCosts",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup));
            costsObject.transform.SetParent(upgrade, false);
            RectTransform costs =
                costsObject.GetComponent<RectTransform>();
            costs.anchorMin = costs.anchorMax =
                costs.pivot = new Vector2(0.5f, 0.5f);
            costs.anchoredPosition = new Vector2(0f, -3f);
            costs.sizeDelta = new Vector2(700f, 96f);

            HorizontalLayoutGroup layout =
                costsObject.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            for (int i = 1; i <= 3; i++)
                CreateCostSlot(costs, i);

            CreateButton(
                "HouseUpgradeButton",
                upgrade,
                new Vector2(0f, -87f),
                new Vector2(700f, 72f),
                AccentColor,
                string.Empty,
                25f);
        }

        private Toggle CreateAutoSellToggle(
            RectTransform parent,
            Vector2 position,
            Vector2 size)
        {
            RectTransform root = CreatePanel(
                "AutoSellToggle",
                parent,
                Color.clear,
                size);
            root.anchoredPosition = position;

            Toggle toggle = root.gameObject.AddComponent<Toggle>();
            toggle.navigation =
                new Navigation { mode = Navigation.Mode.None };
            toggle.transition = Selectable.Transition.None;

            TMP_Text label = CreateText(
                "Label",
                root,
                LocalizationManager.Tr(
                    "ui.worker_house.auto_sell",
                    "АВТОПРОДАЖА"),
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(-25f, 0f),
                new Vector2(116f, 42f));
            label.raycastTarget = false;

            RectTransform track = CreatePanel(
                "Track",
                root,
                ToggleOffColor,
                new Vector2(58f, 32f));
            track.anchoredPosition = new Vector2(62f, 0f);
            track.GetComponent<Image>().raycastTarget = true;

            RectTransform knob = CreatePanel(
                "Knob",
                track,
                new Color(0.92f, 0.92f, 0.94f, 1f),
                new Vector2(26f, 26f));
            knob.anchoredPosition = new Vector2(-13f, 0f);
            knob.GetComponent<Image>().raycastTarget = false;

            toggle.targetGraphic = track.GetComponent<Image>();
            toggle.graphic = null;
            toggle.SetIsOnWithoutNotify(false);
            return toggle;
        }

        private void UpdateAutoSellVisual(bool enabled)
        {
            if (autoSellToggle == null) return;

            Transform trackTransform =
                autoSellToggle.transform.Find("Track");
            if (trackTransform == null) return;

            Image track = trackTransform.GetComponent<Image>();
            RectTransform knob =
                trackTransform.Find("Knob") as RectTransform;

            if (track != null)
            {
                track.color = enabled
                    ? AccentColor
                    : ToggleOffColor;
            }

            if (knob != null)
            {
                knob.anchoredPosition =
                    new Vector2(enabled ? 13f : -13f, 0f);
            }
        }

        private void BuildWorkerPanel(RectTransform panel)
        {
            RectTransform worker = CreatePanel(
                "Worker",
                panel,
                CardColor,
                new Vector2(820f, 580f));
            worker.anchoredPosition = new Vector2(0f, -42f);
            AddOutline(
                worker.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            CreateText(
                "WorkerUpgradeTitle",
                worker,
                LocalizationManager.Tr(
                    "ui.worker_house.worker_upgrade_title",
                    "УЛУЧШЕНИЕ РАБОЧЕГО"),
                31f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(100f, 236f),
                new Vector2(570f, 46f));

            Image portrait = CreateImage(
                "WorkerPortrait",
                worker,
                new Vector2(-292f, 32f),
                new Vector2(230f, 280f));
            portrait.sprite = workerPortraitSprite;
            portrait.enabled = workerPortraitSprite != null;

            RectTransform levelBadge = CreatePanel(
                "WorkerLevelBadge",
                worker,
                new Color(0.16f, 0.15f, 0.20f, 1f),
                new Vector2(190f, 42f));
            levelBadge.anchoredPosition = new Vector2(-292f, -135f);
            AddOutline(
                levelBadge.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            CreateText(
                "WorkerLevel",
                levelBadge,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(184f, 38f));

            CreateWorkerStatCard(
                worker,
                "WorkSpeedCard",
                LocalizationManager.Tr(
                    "ui.worker_house.stat_work",
                    "СКОРОСТЬ РАБОТЫ"),
                new Vector2(-92f, 34f));
            CreateWorkerStatCard(
                worker,
                "HarvestRadiusCard",
                LocalizationManager.Tr(
                    "ui.worker_house.stat_harvest_radius",
                    "РАДИУС СБОРА"),
                new Vector2(108f, 34f));
            CreateWorkerStatCard(
                worker,
                "HarvestYieldCard",
                LocalizationManager.Tr(
                    "ui.worker_house.stat_yield",
                    "УРОЖАЙ"),
                new Vector2(308f, 34f));

            RectTransform priceCard = CreatePanel(
                "PriceCard",
                worker,
                new Color(0.16f, 0.15f, 0.20f, 1f),
                new Vector2(570f, 78f));
            priceCard.anchoredPosition = new Vector2(100f, -105f);
            AddOutline(
                priceCard.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            CreateImage(
                "WorkerCostIcon",
                priceCard,
                new Vector2(-58f, 0f),
                new Vector2(54f, 54f));
            TMP_Text cost = CreateText(
                "WorkerCost",
                priceCard,
                string.Empty,
                40f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(43f, 0f),
                new Vector2(140f, 60f));
            cost.enableAutoSizing = true;
            cost.fontSizeMin = 28f;
            cost.fontSizeMax = 40f;
            cost.textWrappingMode = TextWrappingModes.NoWrap;

            CreateButton(
                "WorkerActionButton",
                worker,
                new Vector2(0f, -208f),
                new Vector2(700f, 82f),
                AccentColor,
                string.Empty,
                28f);
        }

        private void CreateWorkerStatCard(
            RectTransform parent,
            string objectName,
            string label,
            Vector2 position)
        {
            RectTransform card = CreatePanel(
                objectName,
                parent,
                new Color(0.16f, 0.15f, 0.20f, 1f),
                new Vector2(184f, 158f));
            card.anchoredPosition = position;
            AddOutline(
                card.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            TMP_Text labelText = CreateText(
                "Label",
                card,
                label,
                20f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 12f),
                new Vector2(170f, 42f));
            labelText.enableAutoSizing = true;
            labelText.fontSizeMin = 16f;
            labelText.fontSizeMax = 20f;

            TMP_Text next = CreateText(
                "NextValue",
                card,
                string.Empty,
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -25f),
                new Vector2(116f, 68f));
            next.color = Color.white;
        }

        private void CreateCostSlot(
            RectTransform parent,
            int index)
        {
            GameObject rootObject = new GameObject(
                $"Cost{index}",
                typeof(RectTransform),
                typeof(LayoutElement));
            rootObject.transform.SetParent(parent, false);
            rootObject.layer = parent.gameObject.layer;

            RectTransform rect =
                rootObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(200f, 64f);

            LayoutElement layout =
                rootObject.GetComponent<LayoutElement>();
            layout.preferredWidth = 200f;
            layout.preferredHeight = 64f;

            Image icon = CreateImage(
                "Icon",
                rect,
                new Vector2(-55f, 0f),
                new Vector2(52f, 52f));
            icon.gameObject.layer = rootObject.layer;
            TMP_Text amount = CreateText(
                "Amount",
                rect,
                string.Empty,
                30f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(32f, 0f),
                new Vector2(100f, 58f));
            amount.gameObject.layer = rootObject.layer;
            amount.enableAutoSizing = true;
            amount.fontSizeMin = 20f;
            amount.fontSizeMax = 30f;
            amount.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private RectTransform CreatePanel(
            string objectName,
            RectTransform parent,
            Color color,
            Vector2 size)
        {
            GameObject panelObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            panelObject.transform.SetParent(parent, false);

            RectTransform rect =
                panelObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax =
                rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            Image image = panelObject.GetComponent<Image>();
            image.color = color;
            image.sprite = roundedSprite;
            image.type = roundedSprite != null
                ? Image.Type.Sliced
                : Image.Type.Simple;
            return rect;
        }

        private Button CreateButton(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size,
            Color color,
            string label,
            float fontSize)
        {
            RectTransform rect =
                CreatePanel(objectName, parent, color, size);
            rect.anchoredPosition = position;

            Button button =
                rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation =
                new Navigation { mode = Navigation.Mode.None };

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor =
                new Color(1f, 1f, 1f, 1f);
            colors.pressedColor =
                new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            TMP_Text text = CreateText(
                "Label",
                rect,
                label,
                fontSize,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                size - new Vector2(12f, 8f));
            text.raycastTarget = false;
            return button;
        }

        private Image CreateImage(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size)
        {
            GameObject imageObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            imageObject.transform.SetParent(parent, false);

            RectTransform rect =
                imageObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax =
                rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = imageObject.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private TMP_Text CreateText(
            string objectName,
            RectTransform parent,
            string value,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            Vector2 position,
            Vector2 size)
        {
            GameObject textObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            TextMeshProUGUI text =
                textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.textWrappingMode =
                TextWrappingModes.Normal;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax =
                rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return text;
        }

        private static void AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
        }

        private static void AddTextShadow(TMP_Text text)
        {
            if (text == null) return;

            Shadow shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);
            shadow.useGraphicAlpha = true;
        }

        private TMP_FontAsset ResolveFont()
        {
            if (LocalizationManager.Instance != null)
            {
                TMP_FontAsset localizedFont =
                    LocalizationManager.Instance
                        .GetCurrentTmpFont();
                if (localizedFont != null)
                    return localizedFont;
            }

            if (UIManager.Instance != null)
            {
                TMP_Text existing =
                    UIManager.Instance
                        .GetComponentInChildren<TMP_Text>(true);
                if (existing != null && existing.font != null)
                    return existing.font;
            }

            return TMP_Settings.defaultFontAsset;
        }

        private static Sprite ResolveCoinIcon()
        {
            ItemData coin =
                Resources.Load<ItemData>("Items/Coin");
            return coin != null ? coin.Icon : null;
        }

        private void SetButtonState(
            Button button,
            Image image,
            bool interactable,
            Color enabledColor)
        {
            if (button != null)
                button.interactable = interactable;
            if (image != null)
                image.color =
                    interactable ? enabledColor : neutralSurfaceColor;
        }

        private void CachePaletteColors()
        {
            if (workerTabImage != null)
                neutralSurfaceColor = workerTabImage.color;
        }

        private static T FindComponent<T>(
            Transform parent,
            string childPath)
            where T : Component
        {
            if (parent == null) return null;

            Transform child = parent.Find(childPath);
            return child != null
                ? child.GetComponent<T>()
                : null;
        }

#if UNITY_EDITOR
        public void SetRoundedSprite(Sprite sprite)
        {
            roundedSprite = sprite;
        }

        public void SetUpgradeArrowSprite(Sprite sprite)
        {
            upgradeArrowSprite = sprite;
        }

        public void SetDecorativeSprites(
            Sprite storageIcon,
            Sprite workerPortrait,
            Sprite workSpeedIcon,
            Sprite harvestRadiusIcon,
            Sprite harvestYieldIcon)
        {
            storageIconSprite = storageIcon;
            workerPortraitSprite = workerPortrait;
            workSpeedIconSprite = workSpeedIcon;
            harvestRadiusIconSprite = harvestRadiusIcon;
            harvestYieldIconSprite = harvestYieldIcon;
        }

        public void RebuildEditorLayout()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(
                    transform.GetChild(i).gameObject);

            BuildEditorLayout();
            CacheUiReferences();
            SetTab(WindowTab.Storage);
        }
#endif
    }
}
