using System.Collections.Generic;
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

        private sealed class UpgradeRowView
        {
            public TMP_Text Source;
            public TMP_Text Current;
            public Image Arrow;
            public TMP_Text Next;
        }

        private sealed class WorkerStatView
        {
            public TMP_Text Current;
            public Image Arrow;
            public TMP_Text Next;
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

        private UpgradeRowView houseUpgradeRow;

        private float nextRefreshTime;
        private bool suppressAutoSellCallback;
        private WindowTab selectedTab = WindowTab.Storage;

        private void Awake()
        {
            EnsureCurrentLayout();

            font = ResolveFont();
            CacheUiReferences();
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
            Subscribe();

            WindowScaleAnimation.Show(gameObject);
            SetTab(WindowTab.Storage);
            Refresh();
        }

        public void Hide()
        {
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
                $"{currentStats.MinHarvestYield}–{currentStats.MaxHarvestYield}",
                $"{nextStats.MinHarvestYield}–{nextStats.MaxHarvestYield}",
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

        private void SetWorkerStatView(
            WorkerStatView view,
            string currentValue,
            string nextValue,
            bool showNext)
        {
            if (view == null) return;

            view.Current.text = currentValue;
            view.Current.alignment = showNext
                ? TextAlignmentOptions.MidlineRight
                : TextAlignmentOptions.Center;

            bool changed = showNext && currentValue != nextValue;
            view.Arrow.gameObject.SetActive(showNext);
            view.Arrow.sprite = upgradeArrowSprite;
            view.Arrow.enabled = upgradeArrowSprite != null;
            view.Next.gameObject.SetActive(showNext);
            view.Next.text = nextValue;
            view.Next.color = changed
                ? EnoughColor
                : new Color(0.78f, 0.77f, 0.82f, 1f);

            RectTransform currentRect = view.Current.rectTransform;
            currentRect.anchoredPosition =
                new Vector2(showNext ? -35f : 0f, -42f);
            currentRect.sizeDelta =
                new Vector2(showNext ? 58f : 156f, 42f);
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
                Current = FindComponent<TMP_Text>(
                    card,
                    "CurrentValue"),
                Arrow = FindComponent<Image>(
                    card,
                    "UpgradeArrow"),
                Next = FindComponent<TMP_Text>(
                    card,
                    "NextValue")
            };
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
                houseUpgradeRow =
                    EnsureUpgradeRow(houseNextText);
                houseCosts = storage.Find(
                    "StorageUpgrade/HouseCosts") as RectTransform;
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

        private void EnsureCurrentLayout()
        {
            Transform panel = transform.Find("Panel");
            if (panel != null && panel.Find("Tabs") != null)
                return;

            if (panel != null)
            {
                panel.gameObject.SetActive(false);
                panel.name = "LegacyPanel";
                if (Application.isPlaying)
                    Destroy(panel.gameObject);
                else
                    DestroyImmediate(panel.gameObject);
            }

            BuildRuntimeUi();
        }

        private void ShowStorageTab()
        {
            SetTab(WindowTab.Storage);
        }

        private void ShowWorkerTab()
        {
            SetTab(WindowTab.Worker);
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

        private static void SetTabVisual(
            Image background,
            TMP_Text label,
            bool selected)
        {
            if (background != null)
            {
                background.color = selected
                    ? SecondaryColor
                    : new Color(0.20f, 0.19f, 0.24f, 1f);
            }

            if (label != null)
                label.color = Color.white;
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
            Image storageUpgradeIcon = CreateImage(
                "StorageIcon",
                upgrade,
                new Vector2(-314f, 60f),
                new Vector2(48f, 48f));
            storageUpgradeIcon.sprite = storageIconSprite;
            storageUpgradeIcon.enabled = storageIconSprite != null;

            GameObject costsObject = new GameObject(
                "HouseCosts",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup));
            costsObject.transform.SetParent(upgrade, false);
            RectTransform costs =
                costsObject.GetComponent<RectTransform>();
            costs.anchorMin = costs.anchorMax =
                costs.pivot = new Vector2(0.5f, 0.5f);
            costs.anchoredPosition = new Vector2(0f, 8f);
            costs.sizeDelta = new Vector2(700f, 64f);

            HorizontalLayoutGroup layout =
                costsObject.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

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

            CreateText(
                "WorkerDescription",
                worker,
                LocalizationManager.Tr(
                    "ui.worker_house.worker_upgrade_description",
                    "Работает быстрее, собирает больше и охватывает большую площадь."),
                18f,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                new Vector2(100f, 196f),
                new Vector2(570f, 38f));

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
                workSpeedIconSprite,
                new Vector2(-92f, 34f));
            CreateWorkerStatCard(
                worker,
                "HarvestRadiusCard",
                LocalizationManager.Tr(
                    "ui.worker_house.stat_harvest_radius",
                    "РАДИУС СБОРА"),
                harvestRadiusIconSprite,
                new Vector2(108f, 34f));
            CreateWorkerStatCard(
                worker,
                "HarvestYieldCard",
                LocalizationManager.Tr(
                    "ui.worker_house.stat_yield",
                    "УРОЖАЙ"),
                harvestYieldIconSprite,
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
            Sprite iconSprite,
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

            Image icon = CreateImage(
                "Icon",
                card,
                new Vector2(0f, 49f),
                new Vector2(42f, 42f));
            icon.sprite = iconSprite;
            icon.enabled = iconSprite != null;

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

            CreateText(
                "CurrentValue",
                card,
                string.Empty,
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineRight,
                new Vector2(-35f, -42f),
                new Vector2(58f, 42f));
            Image arrow = CreateImage(
                "UpgradeArrow",
                card,
                new Vector2(0f, -42f),
                new Vector2(26f, 26f));
            arrow.sprite = upgradeArrowSprite;
            arrow.enabled = upgradeArrowSprite != null;

            TMP_Text next = CreateText(
                "NextValue",
                card,
                string.Empty,
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(39f, -42f),
                new Vector2(58f, 42f));
            next.color = EnoughColor;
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
            TMP_Text amount = CreateText(
                "Amount",
                rect,
                string.Empty,
                30f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(32f, 0f),
                new Vector2(100f, 58f));
            amount.enableAutoSizing = true;
            amount.fontSizeMin = 20f;
            amount.fontSizeMax = 30f;
            amount.textWrappingMode = TextWrappingModes.NoWrap;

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

            houseCostViews.Clear();
            BuildRuntimeUi();
            CacheUiReferences();
            SetTab(WindowTab.Storage);
        }
#endif
    }
}
