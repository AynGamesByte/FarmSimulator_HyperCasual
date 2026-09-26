using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public partial class ProductionWindow
    {
        private static readonly Color EnoughCostColor =
            new Color(0.31f, 0.86f, 0.36f, 1f);
        private static readonly Color MissingCostColor =
            new Color(0.92f, 0.29f, 0.29f, 1f);

        private enum ProductionWindowTab
        {
            Production,
            Upgrade
        }

        private sealed class UpgradeCostView
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text Amount;
        }

        [Header("Upgrade UI")]
        [SerializeField] private Button productionTabButton;
        [SerializeField] private Button upgradeTabButton;
        [SerializeField] private TMP_Text productionTabText;
        [SerializeField] private TMP_Text upgradeTabText;
        [SerializeField] private RectTransform upgradeContent;
        [SerializeField] private TMP_Text upgradeLevelText;
        [SerializeField] private TMP_Text speedLabelText;
        [SerializeField] private TMP_Text speedCurrentText;
        [SerializeField] private Image speedArrowImage;
        [SerializeField] private TMP_Text speedNextText;
        [SerializeField] private TMP_Text queueCapacityLabelText;
        [SerializeField] private TMP_Text queueCapacityCurrentText;
        [SerializeField] private Image queueCapacityArrowImage;
        [SerializeField] private TMP_Text queueCapacityNextText;
        [SerializeField] private TMP_Text qualityLabelText;
        [SerializeField] private TMP_Text qualityCurrentText;
        [SerializeField] private Image qualityArrowImage;
        [SerializeField] private TMP_Text qualityNextText;
        [SerializeField] private TMP_Text upgradeCostHeaderText;
        [SerializeField] private RectTransform upgradeCostsContainer;
        [SerializeField] private Button productionUpgradeButton;
        [SerializeField] private TMP_Text productionUpgradeButtonText;

        private Image productionTabImage;
        private Image upgradeTabImage;
        private Image productionUpgradeButtonImage;
        private GameObject[] productionContentObjects;
        private readonly List<UpgradeCostView> upgradeCostViews =
            new List<UpgradeCostView>();
        private ProductionWindowTab selectedTab;

        private void EnsureUpgradeUi()
        {
            RectTransform panel = transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            if (panel.Find("Tab_Production") != null
                && panel.Find(
                    "UpgradeContent/SummaryCard/SpeedRow/CurrentValue")
                    != null
                && panel.Find(
                    "UpgradeContent/SummaryCard/SpeedRow/Arrow")
                    != null
                && panel.Find(
                    "UpgradeContent/SummaryCard/Costs/Cost1")
                    != null)
            {
                CacheProductionContentObjects(panel);
                return;
            }

            if (Application.isPlaying)
            {
                Debug.LogError(
                    "ProductionWindow upgrade layout is missing. Rebuild the UI prefabs in Edit Mode.",
                    this);
                return;
            }

#if UNITY_EDITOR
            if (panel.Find("Tab_Production") != null)
            {
                upgradeCostViews.Clear();
                ClearChildren(false);
                BuildEditorLayout();
                CacheUiReferences();
                panel = transform.Find("Panel") as RectTransform;
                if (panel == null) return;
            }

            panel.sizeDelta = new Vector2(panel.sizeDelta.x, 780f);
            MoveVertically(panel, "Title", 30f);
            MoveVertically(panel, "Subtitle", 30f);
            MoveVertically(panel, "CloseButton", 30f);

            string[] movableProductionObjects =
            {
                "InputCard",
                "OutputCard",
                "RecipeArrow",
                "RecipeArrowFallback",
                "ProductionCard",
                "QueueCard",
                "CompletedCard",
                "AddBatchButton",
                "CollectButton",
                "RewardedCollectButton"
            };

            for (int i = 0; i < movableProductionObjects.Length; i++)
            {
                MoveVertically(
                    panel,
                    movableProductionObjects[i],
                    -24f);
            }

            Transform queueAmount = panel.Find("QueueCard/InputAmount");
            if (queueAmount is RectTransform queueAmountRect)
            {
                queueAmountRect.anchoredPosition =
                    new Vector2(43f, queueAmountRect.anchoredPosition.y);
                queueAmountRect.sizeDelta =
                    new Vector2(104f, queueAmountRect.sizeDelta.y);
            }

            productionTabButton = CreateButton(
                "Tab_Production",
                panel,
                new Vector2(-132f, 252f),
                new Vector2(250f, 38f),
                AccentColor,
                string.Empty,
                15f);
            productionTabText = CreateText(
                "Label",
                productionTabButton.transform as RectTransform,
                string.Empty,
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(235f, 32f));

            upgradeTabButton = CreateButton(
                "Tab_Upgrade",
                panel,
                new Vector2(132f, 252f),
                new Vector2(250f, 38f),
                SecondaryColor,
                string.Empty,
                15f);
            upgradeTabText = CreateText(
                "Label",
                upgradeTabButton.transform as RectTransform,
                string.Empty,
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(235f, 32f));

            upgradeContent = CreateContentRoot(
                "UpgradeContent",
                panel);
            BuildUpgradeContent(upgradeContent);
            CacheProductionContentObjects(panel);
#endif
        }

        private void BuildUpgradeContent(RectTransform parent)
        {
            RectTransform summaryCard = CreatePanel(
                "SummaryCard",
                parent,
                CardColor,
                new Vector2(570f, 440f));
            summaryCard.anchoredPosition = new Vector2(0f, -8f);
            AddOutline(
                summaryCard.gameObject,
                SecondaryColor,
                Vector2.one);

            upgradeLevelText = CreateText(
                "Level",
                summaryCard,
                string.Empty,
                24f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 187f),
                new Vector2(500f, 38f));

            CreateUpgradeStatRow(
                summaryCard,
                "SpeedRow",
                116f,
                out speedLabelText,
                out speedCurrentText,
                out speedArrowImage,
                out speedNextText);
            CreateUpgradeStatRow(
                summaryCard,
                "QueueRow",
                47f,
                out queueCapacityLabelText,
                out queueCapacityCurrentText,
                out queueCapacityArrowImage,
                out queueCapacityNextText);
            CreateUpgradeStatRow(
                summaryCard,
                "QualityRow",
                -22f,
                out qualityLabelText,
                out qualityCurrentText,
                out qualityArrowImage,
                out qualityNextText);

            upgradeCostHeaderText = CreateText(
                "CostHeader",
                summaryCard,
                string.Empty,
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -84f),
                new Vector2(500f, 28f));
            upgradeCostHeaderText.color = MutedTextColor;

            upgradeCostsContainer = CreateCostsContainer(
                summaryCard,
                new Vector2(0f, -138f),
                new Vector2(520f, 58f));
            for (int i = 0; i < 4; i++)
            {
                UpgradeCostView costView = CreateUpgradeCostView(
                    upgradeCostsContainer,
                    $"Cost{i + 1}");
                costView.Root.SetActive(false);
                upgradeCostViews.Add(costView);
            }

            productionUpgradeButton = CreateButton(
                "UpgradeButton",
                parent,
                new Vector2(0f, -282f),
                new Vector2(330f, 72f),
                CollectColor,
                string.Empty,
                18f);
            productionUpgradeButtonImage =
                productionUpgradeButton.GetComponent<Image>();
            productionUpgradeButtonText = CreateText(
                "Label",
                productionUpgradeButton.transform as RectTransform,
                string.Empty,
                19f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(310f, 58f));
        }

        private void CreateUpgradeStatRow(
            RectTransform parent,
            string objectName,
            float y,
            out TMP_Text label,
            out TMP_Text current,
            out Image arrow,
            out TMP_Text next)
        {
            RectTransform row = CreatePanel(
                objectName,
                parent,
                SecondaryColor,
                new Vector2(520f, 58f));
            row.anchoredPosition = new Vector2(0f, y);

            label = CreateText(
                "Label",
                row,
                string.Empty,
                16f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(-128f, 0f),
                new Vector2(230f, 42f));
            current = CreateText(
                "CurrentValue",
                row,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Right,
                new Vector2(30f, 0f),
                new Vector2(85f, 42f));

            arrow = CreateImage(
                "Arrow",
                row,
                new Vector2(105f, 0f),
                new Vector2(38f, 28f));
            arrow.sprite = arrowSprite;
            arrow.enabled = arrowSprite != null;

            next = CreateText(
                "NextValue",
                row,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(170f, 0f),
                new Vector2(85f, 42f));
            next.color = EnoughCostColor;
        }

        private RectTransform CreateCostsContainer(
            RectTransform parent,
            Vector2 position,
            Vector2 size)
        {
            GameObject costsObject = new GameObject(
                "Costs",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup));
            costsObject.transform.SetParent(parent, false);

            RectTransform rect =
                costsObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            HorizontalLayoutGroup layout =
                costsObject.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return rect;
        }

        private UpgradeCostView CreateUpgradeCostView(
            RectTransform parent,
            string objectName)
        {
            GameObject rootObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(LayoutElement));
            rootObject.transform.SetParent(parent, false);

            RectTransform rect =
                rootObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(116f, 58f);

            LayoutElement layout =
                rootObject.GetComponent<LayoutElement>();
            layout.preferredWidth = 116f;
            layout.preferredHeight = 58f;

            Image icon = CreateImage(
                "Icon",
                rect,
                new Vector2(-28f, 0f),
                new Vector2(52f, 52f));
            TMP_Text amount = CreateText(
                "Amount",
                rect,
                string.Empty,
                30f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(31f, 0f),
                new Vector2(54f, 58f));
            amount.enableAutoSizing = true;
            amount.fontSizeMin = 20f;
            amount.fontSizeMax = 30f;
            amount.textWrappingMode = TextWrappingModes.NoWrap;

            return new UpgradeCostView
            {
                Root = rootObject,
                Icon = icon,
                Amount = amount
            };
        }

        private RectTransform CreateContentRoot(
            string objectName,
            RectTransform parent)
        {
            GameObject contentObject = new GameObject(
                objectName,
                typeof(RectTransform));
            contentObject.transform.SetParent(parent, false);

            RectTransform rect =
                contentObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private void CacheUpgradeUiReferences()
        {
            RectTransform panel = transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            productionTabButton = FindComponent<Button>(
                panel,
                "Tab_Production");
            upgradeTabButton = FindComponent<Button>(
                panel,
                "Tab_Upgrade");
            productionTabText = FindComponent<TMP_Text>(
                panel,
                "Tab_Production/Label");
            upgradeTabText = FindComponent<TMP_Text>(
                panel,
                "Tab_Upgrade/Label");
            productionTabImage = FindComponent<Image>(
                panel,
                "Tab_Production");
            upgradeTabImage = FindComponent<Image>(
                panel,
                "Tab_Upgrade");

            upgradeContent = panel.Find("UpgradeContent")
                as RectTransform;
            upgradeLevelText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/SummaryCard/Level");
            speedLabelText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/SummaryCard/SpeedRow/Label");
            speedCurrentText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/SummaryCard/SpeedRow/CurrentValue");
            speedArrowImage = FindComponent<Image>(
                panel,
                "UpgradeContent/SummaryCard/SpeedRow/Arrow");
            speedNextText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/SummaryCard/SpeedRow/NextValue");
            queueCapacityLabelText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/SummaryCard/QueueRow/Label");
            queueCapacityCurrentText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/SummaryCard/QueueRow/CurrentValue");
            queueCapacityArrowImage = FindComponent<Image>(
                panel,
                "UpgradeContent/SummaryCard/QueueRow/Arrow");
            queueCapacityNextText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/SummaryCard/QueueRow/NextValue");
            qualityLabelText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/SummaryCard/QualityRow/Label");
            qualityCurrentText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/SummaryCard/QualityRow/CurrentValue");
            qualityArrowImage = FindComponent<Image>(
                panel,
                "UpgradeContent/SummaryCard/QualityRow/Arrow");
            qualityNextText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/SummaryCard/QualityRow/NextValue");
            upgradeCostHeaderText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/SummaryCard/CostHeader");
            upgradeCostsContainer = panel.Find(
                "UpgradeContent/SummaryCard/Costs")
                as RectTransform;
            productionUpgradeButton = FindComponent<Button>(
                panel,
                "UpgradeContent/UpgradeButton");
            productionUpgradeButtonImage = FindComponent<Image>(
                panel,
                "UpgradeContent/UpgradeButton");
            productionUpgradeButtonText = FindComponent<TMP_Text>(
                panel,
                "UpgradeContent/UpgradeButton/Label");

            CacheUpgradeCostViews();
            CacheProductionContentObjects(panel);
        }

        private void CacheUpgradeCostViews()
        {
            upgradeCostViews.Clear();
            if (upgradeCostsContainer == null)
                return;

            for (int i = 0; i < 4; i++)
            {
                Transform root = upgradeCostsContainer.Find(
                    $"Cost{i + 1}");
                if (root == null) continue;

                upgradeCostViews.Add(new UpgradeCostView
                {
                    Root = root.gameObject,
                    Icon = FindComponent<Image>(root, "Icon"),
                    Amount = FindComponent<TMP_Text>(root, "Amount")
                });
            }
        }

        private void CacheProductionContentObjects(RectTransform panel)
        {
            string[] paths =
            {
                "InputCard",
                "OutputCard",
                "RecipeArrow",
                "RecipeArrowFallback",
                "ProductionCard",
                "QueueCard",
                "CompletedCard",
                "AddBatchButton",
                "CollectButton",
                "RewardedCollectButton"
            };

            productionContentObjects = new GameObject[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                Transform child = panel.Find(paths[i]);
                productionContentObjects[i] = child != null
                    ? child.gameObject
                    : null;
            }
        }

        private void BindUpgradeUiEvents()
        {
            if (productionTabButton != null)
            {
                productionTabButton.onClick.RemoveListener(
                    ShowProductionTab);
                productionTabButton.onClick.AddListener(
                    ShowProductionTab);
            }

            if (upgradeTabButton != null)
            {
                upgradeTabButton.onClick.RemoveListener(
                    ShowUpgradeTab);
                upgradeTabButton.onClick.AddListener(
                    ShowUpgradeTab);
            }

            if (productionUpgradeButton != null)
            {
                productionUpgradeButton.onClick.RemoveListener(
                    UpgradeProduction);
                productionUpgradeButton.onClick.AddListener(
                    UpgradeProduction);
            }
        }

        private void UnbindUpgradeUiEvents()
        {
            if (productionTabButton != null)
                productionTabButton.onClick.RemoveListener(
                    ShowProductionTab);
            if (upgradeTabButton != null)
                upgradeTabButton.onClick.RemoveListener(
                    ShowUpgradeTab);
            if (productionUpgradeButton != null)
                productionUpgradeButton.onClick.RemoveListener(
                    UpgradeProduction);
        }

        private void ShowProductionTab()
        {
            SetTab(ProductionWindowTab.Production);
            Refresh();
        }

        private void ShowUpgradeTab()
        {
            SetTab(ProductionWindowTab.Upgrade);
            Refresh();
        }

        private void SetTab(ProductionWindowTab tab)
        {
            selectedTab = tab;
            bool showProduction = tab == ProductionWindowTab.Production;

            if (productionContentObjects != null)
            {
                for (int i = 0; i < productionContentObjects.Length; i++)
                {
                    if (productionContentObjects[i] != null)
                        productionContentObjects[i].SetActive(
                            showProduction);
                }
            }

            if (upgradeContent != null)
                upgradeContent.gameObject.SetActive(!showProduction);

            if (productionTabImage != null)
            {
                productionTabImage.color = showProduction
                    ? AccentColor
                    : neutralSurfaceColor;
            }

            if (upgradeTabImage != null)
            {
                upgradeTabImage.color = showProduction
                    ? neutralSurfaceColor
                    : AccentColor;
            }
        }

        private void RefreshUpgradeLocalizedText()
        {
            if (productionTabText != null)
            {
                productionTabText.text = LocalizationManager.Tr(
                    "ui.production.tab.production",
                    "PRODUCTION");
            }

            if (upgradeTabText != null)
            {
                upgradeTabText.text = LocalizationManager.Tr(
                    "ui.production.tab.upgrade",
                    "UPGRADES");
            }

            if (speedLabelText != null)
            {
                speedLabelText.text = LocalizationManager.Tr(
                    "ui.production.upgrade.speed",
                    "PRODUCTION TIME");
            }

            if (queueCapacityLabelText != null)
            {
                queueCapacityLabelText.text = LocalizationManager.Tr(
                    "ui.production.upgrade.queue",
                    "QUEUE CAPACITY");
            }

            if (qualityLabelText != null)
            {
                qualityLabelText.text = LocalizationManager.Tr(
                    "ui.production.upgrade.output",
                    "OUTPUT");
            }

            if (upgradeCostHeaderText != null)
            {
                upgradeCostHeaderText.text = LocalizationManager.Tr(
                    "ui.production.upgrade.cost",
                    "UPGRADE COST");
            }
        }

        private void RefreshUpgradeUi(Inventory inventory)
        {
            if (productionBuilding == null)
                return;

            ProductionLevelDefinition next =
                productionBuilding.NextLevelDefinition;
            bool hasNextLevel = next != null;

            if (upgradeLevelText != null)
            {
                upgradeLevelText.text = LocalizationManager.TrFormat(
                    "ui.production.upgrade.level_format",
                    productionBuilding.Level,
                    productionBuilding.MaxLevel);
            }

            int currentSeconds = Mathf.CeilToInt(
                productionBuilding.CurrentBatchDuration);
            int nextSeconds = hasNextLevel
                ? Mathf.CeilToInt(next.SecondsPerBatch)
                : currentSeconds;
            SetUpgradeRow(
                speedCurrentText,
                speedArrowImage,
                speedNextText,
                LocalizationManager.TrFormat(
                    "ui.production.upgrade.seconds_max_format",
                    currentSeconds),
                LocalizationManager.TrFormat(
                    "ui.production.upgrade.seconds_max_format",
                    nextSeconds),
                hasNextLevel);

            int currentQueue = productionBuilding.QueueCapacity;
            int nextQueue = hasNextLevel
                ? next.QueueCapacity
                : currentQueue;
            SetUpgradeRow(
                queueCapacityCurrentText,
                queueCapacityArrowImage,
                queueCapacityNextText,
                currentQueue.ToString(),
                nextQueue.ToString(),
                hasNextLevel);

            ProductionRecipeData recipe = productionBuilding.Recipe;
            ProductionItemStack output = recipe != null
                ? recipe.FirstOutput
                : null;
            int currentOutput = productionBuilding.GetOutputAmount(
                output,
                1);
            int nextOutput = hasNextLevel && recipe != null
                ? recipe.GetOutputAmount(
                    output,
                    1,
                    next.OutputMultiplier)
                : currentOutput;
            SetUpgradeRow(
                qualityCurrentText,
                qualityArrowImage,
                qualityNextText,
                currentOutput.ToString(),
                nextOutput.ToString(),
                hasNextLevel);

            bool canAfford = hasNextLevel
                && next.HasEnough(inventory);
            RefreshUpgradeCosts(next, inventory);
            if (upgradeCostHeaderText != null && !hasNextLevel)
            {
                upgradeCostHeaderText.text = LocalizationManager.Tr(
                    "ui.production.upgrade.completed",
                    "Building is fully upgraded");
            }

            if (productionUpgradeButtonText != null)
            {
                productionUpgradeButtonText.text = hasNextLevel
                    ? LocalizationManager.Tr(
                        "ui.production.upgrade.button",
                        "UPGRADE")
                    : LocalizationManager.Tr(
                        "ui.upgrade.max_level",
                        "MAX LEVEL");
            }

            if (productionUpgradeButton != null)
                productionUpgradeButton.interactable = hasNextLevel;
            if (productionUpgradeButtonImage != null)
            {
                productionUpgradeButtonImage.color = canAfford
                    ? CollectColor
                    : neutralSurfaceColor;
            }

            if (selectedTab == ProductionWindowTab.Upgrade)
                SetTab(selectedTab);
        }

        private void SetUpgradeRow(
            TMP_Text currentText,
            Image arrowImage,
            TMP_Text nextText,
            string currentValue,
            string nextValue,
            bool hasNextLevel)
        {
            if (currentText != null)
                currentText.text = currentValue;

            if (arrowImage != null)
            {
                arrowImage.sprite = arrowSprite;
                arrowImage.gameObject.SetActive(
                    hasNextLevel && arrowSprite != null);
            }

            if (nextText != null)
            {
                nextText.gameObject.SetActive(hasNextLevel);
                nextText.text = nextValue;
                nextText.color = EnoughCostColor;
            }
        }

        private void RefreshUpgradeCosts(
            ProductionLevelDefinition next,
            Inventory inventory)
        {
            for (int i = 0; i < upgradeCostViews.Count; i++)
                upgradeCostViews[i]?.Root?.SetActive(false);

            if (upgradeCostsContainer != null)
                upgradeCostsContainer.gameObject.SetActive(next != null);
            if (next == null)
                return;

            IReadOnlyList<BuildingCost> costs = next.UpgradeCosts;
            int viewIndex = 0;
            if (costs != null)
            {
                for (int i = 0; i < costs.Count; i++)
                {
                    BuildingCost cost = costs[i];
                    if (cost == null || !cost.IsValid)
                        continue;

                    UpgradeCostView view;
                    if (viewIndex < upgradeCostViews.Count)
                    {
                        view = upgradeCostViews[viewIndex];
                    }
                    else
                    {
                        view = CreateUpgradeCostView(
                            upgradeCostsContainer,
                            $"Cost{viewIndex + 1}");
                        upgradeCostViews.Add(view);
                    }

                    view.Root.SetActive(true);
                    view.Icon.sprite = ResolveUpgradeCostIcon(cost);
                    view.Icon.enabled = view.Icon.sprite != null;
                    int effectiveAmount = UpgradeCostUtility
                        .GetBuildingUpgradeAmount(cost);
                    view.Amount.text = effectiveAmount.ToString();
                    view.Amount.color = cost.HasEnough(
                        inventory,
                        effectiveAmount)
                        ? EnoughCostColor
                        : MissingCostColor;
                    viewIndex++;
                }
            }
        }

        private static Sprite ResolveUpgradeCostIcon(BuildingCost cost)
        {
            if (cost == null)
                return null;

            if (cost.Type == BuildingCostType.Item)
                return cost.Item != null ? cost.Item.Icon : null;

            ItemData coin = Resources.Load<ItemData>("Items/Coin");
            return coin != null ? coin.Icon : null;
        }

        private void UpgradeProduction()
        {
            if (productionBuilding == null || player == null)
                return;

            productionBuilding.TryUpgrade(player.Inventory);
            Refresh();
        }

        private static void MoveVertically(
            Transform parent,
            string childPath,
            float deltaY)
        {
            Transform child = parent.Find(childPath);
            if (!(child is RectTransform rect))
                return;

            rect.anchoredPosition = new Vector2(
                rect.anchoredPosition.x,
                rect.anchoredPosition.y + deltaY);
        }
    }
}
