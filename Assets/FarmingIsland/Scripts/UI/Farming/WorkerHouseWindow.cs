using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class WorkerHouseWindow : MonoBehaviour
    {
        private static readonly Color OverlayColor =
            new Color(0f, 0f, 0f, 0.74f);
        private static readonly Color PanelColor =
            new Color(0.105f, 0.085f, 0.14f, 1f);
        private static readonly Color CardColor =
            new Color(0.17f, 0.145f, 0.205f, 1f);
        private static readonly Color AccentColor =
            new Color(0.24f, 0.72f, 0.32f, 1f);
        private static readonly Color SecondaryColor =
            new Color(0.96f, 0.59f, 0.10f, 1f);
        private static readonly Color DisabledColor =
            new Color(0.34f, 0.33f, 0.38f, 1f);
        private static readonly Color EnoughColor =
            new Color(0.27f, 0.87f, 0.39f, 1f);
        private static readonly Color MissingColor =
            new Color(0.92f, 0.29f, 0.29f, 1f);

        private sealed class CostView
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text Amount;
        }

        private readonly List<CostView> houseCostViews =
            new List<CostView>();

        private FarmWorkerHouse house;
        private PlayerController player;
        private TMP_FontAsset font;

        private Button closeButton;
        private TMP_Text titleText;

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

        private TMP_Text workerStatusText;
        private TMP_Text workerLevelText;
        private TMP_Text workerStatsText;
        private TMP_Text workerNextText;
        private Image workerCostIcon;
        private TMP_Text workerCostText;
        private Button workerActionButton;
        private TMP_Text workerActionButtonText;
        private Image workerActionButtonImage;

        private float nextRefreshTime;
        private bool suppressAutoSellCallback;

        private void Awake()
        {
            if (transform.Find("Panel") == null)
                BuildRuntimeUi();

            font = ResolveFont();
            EnsureAutoSellToggle();
            CacheUiReferences();
            BindUiEvents();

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
            Subscribe();

            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            Unsubscribe();
            house = null;
            player = null;
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            if (house == null) return;

            RefreshStorage();
            RefreshHouseUpgrade();
            RefreshWorker();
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
                storageFill.fillAmount =
                    capacity > 0
                        ? Mathf.Clamp01((float)stored / capacity)
                        : 0f;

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
            }

            if (autoSellLabel != null)
            {
                autoSellLabel.text = LocalizationManager.Tr(
                    "ui.worker_house.auto_sell",
                    "АВТОПРОДАЖА");
                autoSellLabel.color = house.AutoSellEnabled
                    ? EnoughColor
                    : Color.white;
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

            if (houseNextText != null)
            {
                houseNextText.text = upgrade != null
                    ? LocalizationManager.TrFormat(
                        "ui.worker_house.capacity_upgrade_format",
                        house.StorageCapacity,
                        house.Config.GetStorageCapacity(
                            house.HouseLevel + 1))
                    : LocalizationManager.Tr(
                        "ui.worker_house.house_max",
                        "Вместимость улучшена до максимума");
            }

            RefreshHouseCosts(upgrade);

            bool canAfford = upgrade != null
                && HasEnough(upgrade.Costs);
            SetButtonState(
                houseUpgradeButton,
                houseUpgradeButtonImage,
                canAfford,
                SecondaryColor);

            if (houseUpgradeButtonText != null)
            {
                houseUpgradeButtonText.text = upgrade != null
                    ? canAfford
                        ? LocalizationManager.Tr(
                            "ui.worker_house.upgrade_house",
                            "УЛУЧШИТЬ ДОМИК")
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
            FarmWorkerStats currentStats =
                house.GetWorkerStats();
            FarmWorkerLevelUpgrade nextUpgrade =
                house.GetNextWorkerUpgrade();

            if (workerStatusText != null)
                workerStatusText.text = GetStatusText(house.Status);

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

            if (workerStatsText != null)
            {
                workerStatsText.text = hired
                    ? BuildStatsText(currentStats)
                    : LocalizationManager.Tr(
                        "ui.worker_house.worker_description",
                        "Наймите рабочего, и он будет сам сажать, поливать и собирать урожай.");
            }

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
                        "НАНЯТЬ")
                    : LocalizationManager.Tr(
                        "ui.toast.not_enough_coins",
                        "МАЛО МОНЕТ");

                if (workerNextText != null)
                {
                    workerNextText.text = LocalizationManager.Tr(
                        "ui.worker_house.hire_hint",
                        "После найма рабочий начнёт обслуживать это поле.");
                }
            }
            else if (nextUpgrade != null)
            {
                actionCost = nextUpgrade.CoinCost;
                canAfford = IslandManager.Instance != null
                    && IslandManager.Instance.Coin >= actionCost;
                actionLabel = canAfford
                    ? LocalizationManager.Tr(
                        "ui.button.upgrade",
                        "УЛУЧШИТЬ")
                    : LocalizationManager.Tr(
                        "ui.toast.not_enough_coins",
                        "МАЛО МОНЕТ");

                if (workerNextText != null)
                    workerNextText.text =
                        BuildNextUpgradeText(
                            nextUpgrade,
                            currentStats,
                            house.Config.GetStats(
                                nextUpgrade.TargetLevel));
            }
            else
            {
                actionCost = 0;
                canAfford = false;
                actionLabel = LocalizationManager.Tr(
                    "ui.upgrade.max_level",
                    "МАКС. УРОВЕНЬ");

                if (workerNextText != null)
                {
                    workerNextText.text = LocalizationManager.Tr(
                        "ui.worker_house.worker_max",
                        "Рабочий полностью улучшен");
                }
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
            for (int i = 0; i < houseCostViews.Count; i++)
                houseCostViews[i]?.Root?.SetActive(false);

            if (houseCosts == null || upgrade == null)
                return;

            IReadOnlyList<BuildingCost> costs = upgrade.Costs;
            int viewIndex = 0;
            for (int i = 0; i < costs.Count; i++)
            {
                BuildingCost cost = costs[i];
                if (cost == null || !cost.IsValid) continue;

                CostView view;
                if (viewIndex < houseCostViews.Count)
                {
                    view = houseCostViews[viewIndex];
                }
                else
                {
                    view = CreateCostView(houseCosts);
                    houseCostViews.Add(view);
                }

                view.Root.SetActive(true);
                view.Icon.sprite =
                    cost.Type == BuildingCostType.Coins
                        ? ResolveCoinIcon()
                        : cost.Item != null
                            ? cost.Item.Icon
                            : null;
                view.Icon.enabled = view.Icon.sprite != null;
                view.Amount.text = cost.Amount.ToString();
                view.Amount.color =
                    cost.HasEnough(
                        player != null ? player.Inventory : null)
                        ? EnoughColor
                        : MissingColor;
                viewIndex++;
            }
        }

        private bool HasEnough(
            IReadOnlyList<BuildingCost> costs)
        {
            if (costs == null) return true;

            Inventory inventory =
                player != null ? player.Inventory : null;

            for (int i = 0; i < costs.Count; i++)
            {
                BuildingCost cost = costs[i];
                if (cost != null && !cost.HasEnough(inventory))
                    return false;
            }

            return true;
        }

        private string BuildStatsText(
            FarmWorkerStats stats)
        {
            StringBuilder builder = new StringBuilder(180);
            AppendStat(
                builder,
                LocalizationManager.Tr(
                    "ui.worker_house.stat_move",
                    "Скорость движения"),
                FormatNumber(stats.MoveSpeed));
            AppendStat(
                builder,
                LocalizationManager.Tr(
                    "ui.worker_house.stat_plant",
                    "Радиус посадки"),
                FormatNumber(stats.PlantingRadius));
            AppendStat(
                builder,
                LocalizationManager.Tr(
                    "ui.worker_house.stat_water",
                    "Радиус полива"),
                FormatNumber(stats.WateringRadius));
            AppendStat(
                builder,
                LocalizationManager.Tr(
                    "ui.worker_house.stat_work",
                    "Скорость работы"),
                $"{FormatNumber(stats.WorkSpeed)}×");
            AppendStat(
                builder,
                LocalizationManager.Tr(
                    "ui.worker_house.stat_harvest_radius",
                    "Радиус сбора"),
                FormatNumber(stats.HarvestRadius));
            AppendStat(
                builder,
                LocalizationManager.Tr(
                    "ui.worker_house.stat_yield",
                    "Урожай"),
                $"{stats.MinHarvestYield}–{stats.MaxHarvestYield}");
            return builder.ToString();
        }

        private string BuildNextUpgradeText(
            FarmWorkerLevelUpgrade upgrade,
            FarmWorkerStats current,
            FarmWorkerStats next)
        {
            string label = GetStatLabel(upgrade.Stat);
            string currentValue;
            string nextValue;

            switch (upgrade.Stat)
            {
                case WorkerUpgradeStat.MoveSpeed:
                    currentValue = FormatNumber(current.MoveSpeed);
                    nextValue = FormatNumber(next.MoveSpeed);
                    break;
                case WorkerUpgradeStat.PlantingRadius:
                    currentValue =
                        FormatNumber(current.PlantingRadius);
                    nextValue =
                        FormatNumber(next.PlantingRadius);
                    break;
                case WorkerUpgradeStat.WateringRadius:
                    currentValue =
                        FormatNumber(current.WateringRadius);
                    nextValue =
                        FormatNumber(next.WateringRadius);
                    break;
                case WorkerUpgradeStat.WorkSpeed:
                    currentValue =
                        $"{FormatNumber(current.WorkSpeed)}×";
                    nextValue =
                        $"{FormatNumber(next.WorkSpeed)}×";
                    break;
                case WorkerUpgradeStat.HarvestRadius:
                    currentValue =
                        FormatNumber(current.HarvestRadius);
                    nextValue =
                        FormatNumber(next.HarvestRadius);
                    break;
                default:
                    currentValue =
                        $"{current.MinHarvestYield}–{current.MaxHarvestYield}";
                    nextValue =
                        $"{next.MinHarvestYield}–{next.MaxHarvestYield}";
                    break;
            }

            return LocalizationManager.TrFormat(
                "ui.worker_house.next_upgrade_format",
                label,
                currentValue,
                nextValue);
        }

        private static string GetStatusText(
            FarmWorkerHouse.WorkerStatus status)
        {
            switch (status)
            {
                case FarmWorkerHouse.WorkerStatus.NotHired:
                    return LocalizationManager.Tr(
                        "ui.worker_house.status_not_hired",
                        "НЕ НАНЯТ");
                case FarmWorkerHouse.WorkerStatus.GoingToFarm:
                    return LocalizationManager.Tr(
                        "ui.worker_house.status_going",
                        "ИДЁТ К ПОЛЮ");
                case FarmWorkerHouse.WorkerStatus.Working:
                    return LocalizationManager.Tr(
                        "ui.worker_house.status_working",
                        "РАБОТАЕТ");
                case FarmWorkerHouse.WorkerStatus.ReturningHome:
                    return LocalizationManager.Tr(
                        "ui.worker_house.status_returning",
                        "НЕСЁТ УРОЖАЙ");
                case FarmWorkerHouse.WorkerStatus.Depositing:
                    return LocalizationManager.Tr(
                        "ui.worker_house.status_depositing",
                        "СКЛАДЫВАЕТ УРОЖАЙ");
                case FarmWorkerHouse.WorkerStatus.StorageFull:
                    return LocalizationManager.Tr(
                        "ui.worker_house.status_full",
                        "СКЛАД ЗАПОЛНЕН");
                default:
                    return LocalizationManager.Tr(
                        "ui.worker_house.status_idle",
                        "ОТДЫХАЕТ");
            }
        }

        private static string GetStatLabel(
            WorkerUpgradeStat stat)
        {
            switch (stat)
            {
                case WorkerUpgradeStat.MoveSpeed:
                    return LocalizationManager.Tr(
                        "ui.worker_house.stat_move",
                        "Скорость движения");
                case WorkerUpgradeStat.PlantingRadius:
                    return LocalizationManager.Tr(
                        "ui.worker_house.stat_plant",
                        "Радиус посадки");
                case WorkerUpgradeStat.WateringRadius:
                    return LocalizationManager.Tr(
                        "ui.worker_house.stat_water",
                        "Радиус полива");
                case WorkerUpgradeStat.WorkSpeed:
                    return LocalizationManager.Tr(
                        "ui.worker_house.stat_work",
                        "Скорость работы");
                case WorkerUpgradeStat.HarvestRadius:
                    return LocalizationManager.Tr(
                        "ui.worker_house.stat_harvest_radius",
                        "Радиус сбора");
                default:
                    return LocalizationManager.Tr(
                        "ui.worker_house.stat_yield",
                        "Урожай");
            }
        }

        private static void AppendStat(
            StringBuilder builder,
            string label,
            string value)
        {
            if (builder.Length > 0)
                builder.AppendLine();

            builder.Append(label);
            builder.Append(":  ");
            builder.Append(value);
        }

        private static string FormatNumber(float value)
        {
            return value.ToString("0.##");
        }

        private void BindUiEvents()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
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

            house?.SetAutoSellEnabled(enabled);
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

            Refresh();
        }

        private void CacheUiReferences()
        {
            RectTransform panel =
                transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            font = ResolveFont();
            titleText = FindComponent<TMP_Text>(panel, "Title");
            closeButton =
                FindComponent<Button>(panel, "CloseButton");

            Transform storage = panel.Find("Storage");
            if (storage != null)
            {
                cropIcon =
                    FindComponent<Image>(storage, "CropIcon");
                cropNameText =
                    FindComponent<TMP_Text>(storage, "CropName");
                storageAmountText =
                    FindComponent<TMP_Text>(storage, "StorageAmount");
                storageFill =
                    FindComponent<Image>(
                        storage,
                        "StorageBar/Fill");
                collectButton =
                    FindComponent<Button>(
                        storage,
                        "CollectButton");
                collectButtonText = collectButton != null
                    ? collectButton.GetComponentInChildren<TMP_Text>(
                        true)
                    : null;
                autoSellToggle =
                    FindComponent<Toggle>(
                        storage,
                        "AutoSellToggle");
                autoSellLabel =
                    FindComponent<TMP_Text>(
                        storage,
                        "AutoSellToggle/Label");
                houseLevelText =
                    FindComponent<TMP_Text>(
                        storage,
                        "HouseLevel");
                houseNextText =
                    FindComponent<TMP_Text>(
                        storage,
                        "HouseNext");
                houseCosts =
                    storage.Find("HouseCosts") as RectTransform;
                houseUpgradeButton =
                    FindComponent<Button>(
                        storage,
                        "HouseUpgradeButton");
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
            if (worker != null)
            {
                workerStatusText =
                    FindComponent<TMP_Text>(
                        worker,
                        "WorkerStatus");
                workerLevelText =
                    FindComponent<TMP_Text>(
                        worker,
                        "WorkerLevel");
                workerStatsText =
                    FindComponent<TMP_Text>(
                        worker,
                        "WorkerStats");
                workerNextText =
                    FindComponent<TMP_Text>(
                        worker,
                        "WorkerNext");
                workerCostIcon =
                    FindComponent<Image>(
                        worker,
                        "WorkerCostIcon");
                workerCostText =
                    FindComponent<TMP_Text>(
                        worker,
                        "WorkerCost");
                workerActionButton =
                    FindComponent<Button>(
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

        private void BuildRuntimeUi()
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
                new Vector2(960f, 620f));
            panel.localScale = Vector3.one * 2f;

            CreateText(
                "Title",
                panel,
                string.Empty,
                34f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 272f),
                new Vector2(760f, 52f));

            CreateButton(
                "CloseButton",
                panel,
                new Vector2(435f, 272f),
                new Vector2(54f, 54f),
                new Color(0.68f, 0.22f, 0.20f, 1f),
                "×",
                34f);

            BuildStoragePanel(panel);
            BuildWorkerPanel(panel);
        }

        private void BuildStoragePanel(RectTransform panel)
        {
            RectTransform storage = CreatePanel(
                "Storage",
                panel,
                CardColor,
                new Vector2(410f, 500f));
            storage.anchoredPosition =
                new Vector2(-245f, -18f);

            CreateText(
                "StorageTitle",
                storage,
                LocalizationManager.Tr(
                    "ui.worker_house.storage",
                    "СКЛАД"),
                28f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 218f),
                new Vector2(360f, 42f));

            CreateImage(
                "CropIcon",
                storage,
                new Vector2(0f, 142f),
                new Vector2(100f, 100f));
            CreateText(
                "CropName",
                storage,
                string.Empty,
                21f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 80f),
                new Vector2(360f, 34f));
            CreateText(
                "StorageAmount",
                storage,
                string.Empty,
                26f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 42f),
                new Vector2(360f, 38f));

            RectTransform bar = CreatePanel(
                "StorageBar",
                storage,
                new Color(0.09f, 0.08f, 0.11f, 1f),
                new Vector2(330f, 24f));
            bar.anchoredPosition = new Vector2(0f, 8f);

            Image fill = CreateImage(
                "Fill",
                bar,
                Vector2.zero,
                new Vector2(326f, 20f));
            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            fill.color = SecondaryColor;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;

            CreateButton(
                "CollectButton",
                storage,
                new Vector2(-70f, -42f),
                new Vector2(185f, 50f),
                AccentColor,
                string.Empty,
                19f);

            CreateAutoSellToggle(
                storage,
                new Vector2(105f, -42f),
                new Vector2(130f, 50f));

            CreateText(
                "HouseLevel",
                storage,
                string.Empty,
                20f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -94f),
                new Vector2(360f, 34f));
            CreateText(
                "HouseNext",
                storage,
                string.Empty,
                16f,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                new Vector2(0f, -127f),
                new Vector2(370f, 32f));

            GameObject costsObject = new GameObject(
                "HouseCosts",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup));
            costsObject.transform.SetParent(storage, false);
            RectTransform costs =
                costsObject.GetComponent<RectTransform>();
            costs.anchorMin = costs.anchorMax =
                costs.pivot = new Vector2(0.5f, 0.5f);
            costs.anchoredPosition = new Vector2(0f, -166f);
            costs.sizeDelta = new Vector2(370f, 38f);

            HorizontalLayoutGroup layout =
                costsObject.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            CreateButton(
                "HouseUpgradeButton",
                storage,
                new Vector2(0f, -215f),
                new Vector2(330f, 54f),
                SecondaryColor,
                string.Empty,
                18f);
        }

        private void EnsureAutoSellToggle()
        {
            RectTransform panel =
                transform.Find("Panel") as RectTransform;
            RectTransform storage = panel != null
                ? panel.Find("Storage") as RectTransform
                : null;
            if (storage == null) return;

            RectTransform collect =
                storage.Find("CollectButton") as RectTransform;
            if (collect != null)
            {
                collect.anchoredPosition =
                    new Vector2(-70f, -42f);
                collect.sizeDelta = new Vector2(185f, 50f);
            }

            if (storage.Find("AutoSellToggle") == null)
            {
                CreateAutoSellToggle(
                    storage,
                    new Vector2(105f, -42f),
                    new Vector2(130f, 50f));
            }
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

            Image box = CreateImage(
                "Background",
                root,
                new Vector2(-49f, 0f),
                new Vector2(28f, 28f));
            box.color = new Color(0.10f, 0.09f, 0.12f, 1f);
            box.raycastTarget = true;

            TMP_Text checkmark = CreateText(
                "Checkmark",
                box.rectTransform,
                "✓",
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(28f, 28f));
            checkmark.color = EnoughColor;
            checkmark.raycastTarget = false;

            TMP_Text label = CreateText(
                "Label",
                root,
                LocalizationManager.Tr(
                    "ui.worker_house.auto_sell",
                    "АВТОПРОДАЖА"),
                12f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(21f, 0f),
                new Vector2(94f, 38f));
            label.raycastTarget = false;

            toggle.targetGraphic = box;
            toggle.graphic = checkmark;
            toggle.SetIsOnWithoutNotify(false);
            checkmark.canvasRenderer.SetAlpha(0f);
            return toggle;
        }

        private void BuildWorkerPanel(RectTransform panel)
        {
            RectTransform worker = CreatePanel(
                "Worker",
                panel,
                CardColor,
                new Vector2(490f, 500f));
            worker.anchoredPosition =
                new Vector2(205f, -18f);

            CreateText(
                "WorkerTitle",
                worker,
                LocalizationManager.Tr(
                    "ui.worker_house.worker",
                    "РАБОЧИЙ"),
                28f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 218f),
                new Vector2(440f, 42f));
            CreateText(
                "WorkerStatus",
                worker,
                string.Empty,
                21f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 174f),
                new Vector2(440f, 34f));
            CreateText(
                "WorkerLevel",
                worker,
                string.Empty,
                19f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 139f),
                new Vector2(440f, 32f));
            CreateText(
                "WorkerStats",
                worker,
                string.Empty,
                18f,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 35f),
                new Vector2(410f, 170f));
            CreateText(
                "WorkerNext",
                worker,
                string.Empty,
                17f,
                FontStyles.Italic,
                TextAlignmentOptions.Center,
                new Vector2(0f, -91f),
                new Vector2(430f, 70f));

            CreateImage(
                "WorkerCostIcon",
                worker,
                new Vector2(-42f, -151f),
                new Vector2(30f, 30f));
            CreateText(
                "WorkerCost",
                worker,
                string.Empty,
                21f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(24f, -151f),
                new Vector2(100f, 34f));

            CreateButton(
                "WorkerActionButton",
                worker,
                new Vector2(0f, -215f),
                new Vector2(410f, 58f),
                AccentColor,
                string.Empty,
                21f);
        }

        private CostView CreateCostView(
            RectTransform parent)
        {
            GameObject rootObject = new GameObject(
                "Cost",
                typeof(RectTransform),
                typeof(LayoutElement));
            rootObject.transform.SetParent(parent, false);

            RectTransform rect =
                rootObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(105f, 36f);

            LayoutElement layout =
                rootObject.GetComponent<LayoutElement>();
            layout.preferredWidth = 105f;
            layout.preferredHeight = 36f;

            Image icon = CreateImage(
                "Icon",
                rect,
                new Vector2(-31f, 0f),
                new Vector2(28f, 28f));
            TMP_Text amount = CreateText(
                "Amount",
                rect,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(20f, 0f),
                new Vector2(70f, 32f));

            return new CostView
            {
                Root = rootObject,
                Icon = icon,
                Amount = amount
            };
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

            panelObject.GetComponent<Image>().color = color;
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

        private static void SetButtonState(
            Button button,
            Image image,
            bool interactable,
            Color enabledColor)
        {
            if (button != null)
                button.interactable = interactable;
            if (image != null)
                image.color =
                    interactable ? enabledColor : DisabledColor;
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
        public void RebuildEditorLayout()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(
                    transform.GetChild(i).gameObject);

            houseCostViews.Clear();
            BuildRuntimeUi();
            CacheUiReferences();
        }
#endif
    }
}
