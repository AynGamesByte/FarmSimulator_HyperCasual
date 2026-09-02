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
            new Color(0.04f, 0.04f, 0.06f, 0.78f);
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

        private sealed class CostView
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text Amount;
        }

        private sealed class UpgradeRowView
        {
            public TMP_Text Source;
            public TMP_Text Current;
            public Image Arrow;
            public TMP_Text Next;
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

        private TMP_Text workerLevelText;
        private TMP_Text workerStatsText;
        private TMP_Text workerNextTitleText;
        private TMP_Text workerNextText;
        private Image workerCostIcon;
        private TMP_Text workerCostText;
        private Button workerActionButton;
        private TMP_Text workerActionButtonText;
        private Image workerActionButtonImage;

        [SerializeField] private Sprite upgradeArrowSprite;

        private UpgradeRowView houseUpgradeRow;
        private UpgradeRowView workerUpgradeRow;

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

                if (houseUpgradeRow != null)
                {
                    SetUpgradeRow(
                        houseUpgradeRow,
                        capacityLabel,
                        house.StorageCapacity.ToString(),
                        nextCapacity.ToString());
                }
                else if (houseNextText != null)
                {
                    houseNextText.text =
                        $"{capacityLabel} {house.StorageCapacity}  →  "
                        + $"<color=#62E878>{nextCapacity}</color>";
                }
            }
            else
            {
                string maxMessage = LocalizationManager.Tr(
                    "ui.worker_house.house_max",
                    "Вместимость улучшена до максимума");
                if (houseUpgradeRow != null)
                    SetUpgradeMessage(houseUpgradeRow, maxMessage);
                else if (houseNextText != null)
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

            if (workerNextTitleText != null)
            {
                workerNextTitleText.text = !hired
                    ? LocalizationManager.Tr(
                        "ui.worker_house.hire_title",
                        "НАЙМ РАБОЧЕГО")
                    : nextUpgrade != null
                        ? LocalizationManager.Tr(
                            "ui.worker_house.next_upgrade_title",
                            "СЛЕДУЮЩЕЕ УЛУЧШЕНИЕ:")
                        : LocalizationManager.Tr(
                            "ui.worker_house.worker_upgrade_title",
                            "ПРОКАЧКА РАБОЧЕГО");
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
                        "ui.toast.not_enough_resources",
                        "НЕ ХВАТАЕТ РЕСУРСОВ");

                string hireHint = LocalizationManager.Tr(
                    "ui.worker_house.hire_hint",
                    "После найма рабочий начнёт обслуживать это поле.");
                if (workerUpgradeRow != null)
                    SetUpgradeMessage(workerUpgradeRow, hireHint);
                else if (workerNextText != null)
                    workerNextText.text = hireHint;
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
                        "ui.toast.not_enough_resources",
                        "НЕ ХВАТАЕТ РЕСУРСОВ");

                ShowWorkerNextUpgrade(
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

                string maxMessage = LocalizationManager.Tr(
                    "ui.worker_house.worker_max",
                    "Рабочий полностью улучшен");
                if (workerUpgradeRow != null)
                    SetUpgradeMessage(workerUpgradeRow, maxMessage);
                else if (workerNextText != null)
                    workerNextText.text = maxMessage;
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
                int effectiveAmount = UpgradeCostUtility
                    .GetBuildingUpgradeAmount(cost);
                view.Amount.text = effectiveAmount.ToString();
                view.Amount.color =
                    cost.HasEnough(
                        player != null ? player.Inventory : null,
                        effectiveAmount)
                        ? EnoughColor
                        : MissingColor;
                viewIndex++;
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
                FormatNumber(stats.WorkSpeed));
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

        private void ShowWorkerNextUpgrade(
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
                        FormatNumber(current.WorkSpeed);
                    nextValue =
                        FormatNumber(next.WorkSpeed);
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

            if (workerUpgradeRow != null)
            {
                SetUpgradeRow(
                    workerUpgradeRow,
                    label,
                    currentValue,
                    nextValue);
            }
            else if (workerNextText != null)
            {
                workerNextText.text =
                    $"{label} {currentValue}  →  "
                    + $"<color=#62E878>{nextValue}</color>";
            }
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
            builder.Append("<pos=80%>");
            builder.Append(value);
        }

        private static string FormatNumber(float value)
        {
            return value.ToString("0.##");
        }

        private UpgradeRowView EnsureUpgradeRow(TMP_Text source)
        {
            if (source == null) return null;

            RectTransform root = source.rectTransform;
            TMP_Text current = FindComponent<TMP_Text>(
                root,
                "CurrentValue");
            if (current == null)
            {
                current = CreateUpgradeRowText(
                    "CurrentValue",
                    root,
                    source);
            }

            Image arrow = FindComponent<Image>(
                root,
                "UpgradeArrow");
            if (arrow == null)
            {
                arrow = CreateImage(
                    "UpgradeArrow",
                    root,
                    Vector2.zero,
                    new Vector2(30f, 30f));
            }
            arrow.sprite = upgradeArrowSprite;
            arrow.color = Color.white;
            arrow.preserveAspect = true;

            TMP_Text next = FindComponent<TMP_Text>(
                root,
                "NextValue");
            if (next == null)
            {
                next = CreateUpgradeRowText(
                    "NextValue",
                    root,
                    source);
            }

            source.text = string.Empty;
            source.raycastTarget = false;

            return new UpgradeRowView
            {
                Source = source,
                Current = current,
                Arrow = arrow,
                Next = next
            };
        }

        private TMP_Text CreateUpgradeRowText(
            string objectName,
            RectTransform parent,
            TMP_Text source)
        {
            TMP_Text text = CreateText(
                objectName,
                parent,
                string.Empty,
                source.fontSize,
                source.fontStyle,
                TextAlignmentOptions.MidlineLeft,
                Vector2.zero,
                parent.rect.size);
            text.font = source.font;
            if (source.fontSharedMaterial != null)
                text.fontSharedMaterial = source.fontSharedMaterial;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private void SetUpgradeRow(
            UpgradeRowView row,
            string label,
            string currentValue,
            string nextValue)
        {
            if (row == null) return;

            string currentText = $"{label} {currentValue}";
            row.Source.text = string.Empty;
            row.Current.gameObject.SetActive(true);
            row.Next.gameObject.SetActive(true);
            row.Arrow.gameObject.SetActive(true);

            row.Current.text = currentText;
            row.Current.color = Color.white;
            row.Current.alignment = TextAlignmentOptions.MidlineLeft;
            row.Next.text = nextValue;
            row.Next.color = EnoughColor;
            row.Next.alignment = TextAlignmentOptions.MidlineLeft;
            row.Arrow.sprite = upgradeArrowSprite;
            row.Arrow.enabled = upgradeArrowSprite != null;

            float rowWidth = row.Source.rectTransform.rect.width;
            float rowHeight = Mathf.Max(
                24f,
                row.Source.rectTransform.rect.height);
            float currentWidth = Mathf.Ceil(
                row.Current.GetPreferredValues(currentText).x);
            float nextWidth = Mathf.Ceil(
                row.Next.GetPreferredValues(nextValue).x);
            float arrowSize = row.Arrow.enabled
                ? Mathf.Min(32f, rowHeight)
                : 0f;
            const float gap = 3f;
            float totalWidth = currentWidth
                + nextWidth
                + arrowSize
                + gap * 2f;

            if (totalWidth > rowWidth)
            {
                currentWidth = Mathf.Max(
                    40f,
                    rowWidth - nextWidth - arrowSize - gap * 2f);
                totalWidth = currentWidth
                    + nextWidth
                    + arrowSize
                    + gap * 2f;
            }

            float cursor = -totalWidth * 0.5f;
            SetUpgradeTextRect(
                row.Current,
                cursor,
                currentWidth,
                rowHeight);
            cursor += currentWidth + gap;

            RectTransform arrowRect = row.Arrow.rectTransform;
            arrowRect.anchorMin = arrowRect.anchorMax =
                new Vector2(0.5f, 0.5f);
            arrowRect.pivot = new Vector2(0.5f, 0.5f);
            arrowRect.anchoredPosition =
                new Vector2(cursor + arrowSize * 0.5f, 0f);
            arrowRect.sizeDelta = new Vector2(arrowSize, arrowSize);
            cursor += arrowSize + gap;

            SetUpgradeTextRect(
                row.Next,
                cursor,
                nextWidth,
                rowHeight);
        }

        private static void SetUpgradeTextRect(
            TMP_Text text,
            float left,
            float width,
            float height)
        {
            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax =
                new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(left, 0f);
            rect.sizeDelta = new Vector2(width + 2f, height);
        }

        private void SetUpgradeMessage(
            UpgradeRowView row,
            string message)
        {
            if (row == null) return;

            row.Source.text = string.Empty;
            row.Arrow.gameObject.SetActive(false);
            row.Next.gameObject.SetActive(false);
            row.Current.gameObject.SetActive(true);
            row.Current.text = message;
            row.Current.color = Color.white;
            row.Current.alignment = TextAlignmentOptions.Center;

            RectTransform rect = row.Current.rectTransform;
            rect.anchorMin = rect.anchorMax =
                new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = row.Source.rectTransform.rect.size;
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
                houseUpgradeRow =
                    EnsureUpgradeRow(houseNextText);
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
                workerUpgradeRow =
                    EnsureUpgradeRow(workerNextText);
                workerNextTitleText =
                    FindComponent<TMP_Text>(
                        worker,
                        "WorkerNextTitle");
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
                new Vector2(880f, 640f));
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
                new Vector2(0f, 282f),
                new Vector2(700f, 54f));
            AddTextShadow(title);

            CreateButton(
                "CloseButton",
                panel,
                new Vector2(398f, 282f),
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
                new Vector2(392f, 520f));
            storage.anchoredPosition =
                new Vector2(-204f, -20f);
            AddOutline(
                storage.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            CreateText(
                "StorageTitle",
                storage,
                LocalizationManager.Tr(
                    "ui.worker_house.storage",
                    "СКЛАД"),
                26f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 222f),
                new Vector2(350f, 42f));

            RectTransform levelBadge = CreatePanel(
                "StorageLevelBadge",
                storage,
                new Color(0.16f, 0.15f, 0.20f, 1f),
                new Vector2(150f, 32f));
            levelBadge.anchoredPosition = new Vector2(0f, 180f);
            AddOutline(
                levelBadge.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            CreateText(
                "HouseLevel",
                storage,
                string.Empty,
                16f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 180f),
                new Vector2(144f, 30f));

            CreateImage(
                "CropIcon",
                storage,
                new Vector2(0f, 125f),
                new Vector2(80f, 80f));
            CreateText(
                "CropName",
                storage,
                string.Empty,
                20f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 68f),
                new Vector2(350f, 32f));
            CreateText(
                "StorageAmount",
                storage,
                string.Empty,
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 37f),
                new Vector2(350f, 36f));

            RectTransform bar = CreatePanel(
                "StorageBar",
                storage,
                new Color(0.10f, 0.09f, 0.13f, 1f),
                new Vector2(300f, 22f));
            bar.anchoredPosition = new Vector2(0f, 5f);
            Image barImage = bar.GetComponent<Image>();
            barImage.sprite = null;
            barImage.type = Image.Type.Simple;

            Image fill = CreateImage(
                "Fill",
                bar,
                Vector2.zero,
                new Vector2(296f, 18f));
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
                storage,
                new Vector2(-75f, -30f),
                new Vector2(180f, 48f),
                AccentColor,
                string.Empty,
                19f);

            CreateAutoSellToggle(
                storage,
                new Vector2(104f, -30f),
                new Vector2(142f, 48f));

            RectTransform divider = CreatePanel(
                "StorageDivider",
                storage,
                DividerColor,
                new Vector2(340f, 2f));
            divider.anchoredPosition = new Vector2(0f, -62f);

            CreateText(
                "StorageUpgradeTitle",
                storage,
                LocalizationManager.Tr(
                    "ui.worker_house.storage_upgrade",
                    "УЛУЧШЕНИЕ СКЛАДА"),
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -87f),
                new Vector2(350f, 28f));

            CreateText(
                "HouseNext",
                storage,
                string.Empty,
                16f,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                new Vector2(0f, -122f),
                new Vector2(350f, 30f));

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
            costs.sizeDelta = new Vector2(350f, 36f);

            HorizontalLayoutGroup layout =
                costsObject.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            CreateButton(
                "HouseUpgradeButton",
                storage,
                new Vector2(0f, -218f),
                new Vector2(350f, 68f),
                AccentColor,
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
                    new Vector2(-75f, -30f);
                collect.sizeDelta = new Vector2(180f, 48f);
            }

            if (storage.Find("AutoSellToggle") == null)
            {
                CreateAutoSellToggle(
                    storage,
                    new Vector2(104f, -30f),
                    new Vector2(142f, 48f));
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
            toggle.transition = Selectable.Transition.None;

            TMP_Text label = CreateText(
                "Label",
                root,
                LocalizationManager.Tr(
                    "ui.worker_house.auto_sell",
                    "АВТОПРОДАЖА"),
                13f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(-24f, 0f),
                new Vector2(94f, 38f));
            label.raycastTarget = false;

            RectTransform track = CreatePanel(
                "Track",
                root,
                ToggleOffColor,
                new Vector2(54f, 28f));
            track.anchoredPosition = new Vector2(44f, 0f);
            track.GetComponent<Image>().raycastTarget = true;

            RectTransform knob = CreatePanel(
                "Knob",
                track,
                new Color(0.92f, 0.92f, 0.94f, 1f),
                new Vector2(22f, 22f));
            knob.anchoredPosition = new Vector2(-12f, 0f);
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
                    new Vector2(enabled ? 12f : -12f, 0f);
            }
        }

        private void BuildWorkerPanel(RectTransform panel)
        {
            RectTransform worker = CreatePanel(
                "Worker",
                panel,
                CardColor,
                new Vector2(392f, 520f));
            worker.anchoredPosition =
                new Vector2(204f, -20f);
            AddOutline(
                worker.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            CreateText(
                "WorkerTitle",
                worker,
                LocalizationManager.Tr(
                    "ui.worker_house.worker",
                    "РАБОЧИЙ"),
                26f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 222f),
                new Vector2(350f, 42f));
            RectTransform levelBadge = CreatePanel(
                "WorkerLevelBadge",
                worker,
                new Color(0.16f, 0.15f, 0.20f, 1f),
                new Vector2(150f, 32f));
            levelBadge.anchoredPosition = new Vector2(0f, 180f);
            AddOutline(
                levelBadge.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            CreateText(
                "WorkerLevel",
                worker,
                string.Empty,
                16f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 180f),
                new Vector2(144f, 30f));
            TMP_Text stats = CreateText(
                "WorkerStats",
                worker,
                string.Empty,
                16f,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 55f),
                new Vector2(342f, 180f));
            stats.lineSpacing = 12f;

            RectTransform divider = CreatePanel(
                "WorkerDivider",
                worker,
                DividerColor,
                new Vector2(340f, 2f));
            divider.anchoredPosition = new Vector2(0f, -62f);

            CreateText(
                "WorkerNextTitle",
                worker,
                LocalizationManager.Tr(
                    "ui.worker_house.next_upgrade_title",
                    "СЛЕДУЮЩЕЕ УЛУЧШЕНИЕ:"),
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -88f),
                new Vector2(350f, 26f));
            CreateText(
                "WorkerNext",
                worker,
                string.Empty,
                16f,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                new Vector2(0f, -122f),
                new Vector2(350f, 40f));

            CreateImage(
                "WorkerCostIcon",
                worker,
                new Vector2(-30f, -166f),
                new Vector2(25f, 25f));
            CreateText(
                "WorkerCost",
                worker,
                string.Empty,
                23f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(19f, -166f),
                new Vector2(70f, 28f));

            CreateButton(
                "WorkerActionButton",
                worker,
                new Vector2(0f, -218f),
                new Vector2(350f, 68f),
                AccentColor,
                string.Empty,
                18f);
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
            // Rounded cards use a restrained one-pixel edge for separation.
            if (target == null) return;

            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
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
        public void SetRoundedSprite(Sprite sprite)
        {
            roundedSprite = sprite;
        }

        public void SetUpgradeArrowSprite(Sprite sprite)
        {
            upgradeArrowSprite = sprite;
        }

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
