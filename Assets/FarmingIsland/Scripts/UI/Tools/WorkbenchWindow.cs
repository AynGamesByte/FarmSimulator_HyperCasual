using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class WorkbenchWindow : MonoBehaviour
    {
        private sealed class ToolTab
        {
            public ToolType ToolType;
            public Button Button;
            public Image Background;
            public Image Icon;
            public TMP_Text Label;
        }

        private sealed class StatRowView
        {
            public RectTransform Root;
            public TMP_Text Label;
            public TMP_Text Current;
            public TMP_Text Next;
        }

        private readonly struct StatDisplay
        {
            public readonly string Label;
            public readonly string Current;
            public readonly string Next;

            public StatDisplay(
                string label,
                string current,
                string next)
            {
                Label = label;
                Current = current;
                Next = next;
            }

            public bool Changed => Current != Next;
        }

        private readonly List<ToolTab> tabs = new List<ToolTab>();
        private readonly List<Image> levelSegments = new List<Image>();
        private readonly List<StatRowView> statRows =
            new List<StatRowView>();

        private static readonly ToolType[] DisplayedToolTypes =
        {
            ToolType.Axe,
            ToolType.Pickaxe,
            ToolType.Scythe,
            ToolType.WateringCan,
            ToolType.FishingRod,
            ToolType.Inventory
        };

        private ToolWorkshopTrigger owner;
        private PlayerController player;
        private ToolType selectedTool = ToolType.Axe;
        private TMP_FontAsset font;

        private TMP_Text titleText;
        private TMP_Text coinText;
        private TMP_Text selectedNameText;
        private TMP_Text selectedLevelText;
        private TMP_Text characteristicHeaderText;
        private TMP_Text currentHeaderText;
        private TMP_Text nextLevelHeaderText;
        private TMP_Text upgradeButtonText;
        private TMP_Text upgradeCostText;
        private Image selectedIcon;
        private Image upgradeCostIcon;
        private Button closeButton;
        private Button upgradeButton;
        private Image upgradeButtonImage;
        private Color neutralSurfaceColor = TabColor;
        private Color emptyLevelColor = EmptyLevelColor;

        [SerializeField] private Sprite roundedSprite;

        private static readonly Color OverlayColor = new Color(0.04f, 0.04f, 0.06f, 0.78f);
        private static readonly Color PanelColor = new Color(0.13f, 0.12f, 0.16f, 0.99f);
        private static readonly Color CardColor = new Color(0.20f, 0.18f, 0.23f, 1f);
        private static readonly Color TabColor = new Color(0.26f, 0.23f, 0.29f, 1f);
        private static readonly Color SelectedTabColor = new Color(0.88f, 0.55f, 0.16f, 1f);
        private static readonly Color UpgradeColor = new Color(0.24f, 0.70f, 0.31f, 1f);
        private static readonly Color DisabledColor = new Color(0.34f, 0.34f, 0.38f, 1f);
        private static readonly Color FilledLevelColor = new Color(0.95f, 0.64f, 0.18f, 1f);
        private static readonly Color EmptyLevelColor = new Color(0.30f, 0.28f, 0.33f, 1f);
        private static readonly Color DetailBorderColor = new Color(0.10f, 0.09f, 0.13f, 1f);
        private static readonly Color StatRowColor = new Color(0.16f, 0.15f, 0.20f, 1f);
        private static readonly Color ImprovedValueColor = new Color(0.31f, 0.86f, 0.36f, 1f);
        private static readonly Color MutedTextColor = new Color(0.76f, 0.74f, 0.79f, 1f);

        private void Awake()
        {
            if (transform.Find("Panel/Tab_Inventory") == null)
            {
                Debug.LogError(
                    "WorkbenchWindow prefab layout is missing. Rebuild the UI prefabs in Edit Mode.",
                    this);
                enabled = false;
                return;
            }

            CacheUiReferences();
            CachePaletteColors();
            BindUiEvents();

            ToolProgression.Changed += OnToolChanged;
            LocalizationManager.LanguageChanged += OnLanguageChanged;

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged += OnCoinChanged;
        }

        private void OnDestroy()
        {
            ToolProgression.Changed -= OnToolChanged;
            LocalizationManager.LanguageChanged -= OnLanguageChanged;

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged -= OnCoinChanged;
        }

        public void Show(ToolWorkshopTrigger owner, PlayerController player)
        {
            this.owner = owner;
            this.player = player;
            WindowScaleAnimation.Show(gameObject, HandleClose);
            Refresh();
        }

        public void Hide()
        {
            WindowScaleAnimation.Hide(gameObject);
            owner = null;
            player = null;
        }

        private void SelectTool(ToolType toolType)
        {
            selectedTool = toolType;
            Refresh();
        }

        private void HandleClose()
        {
            if (owner != null)
                owner.CloseWindow();
            else
                Hide();
        }

        private void HandleUpgrade()
        {
            Inventory inventory = player != null ? player.Inventory : null;
            ToolProgression.TryUpgrade(selectedTool, inventory);
            Refresh();
        }

        private void Refresh()
        {
            ToolDefinition definition = ToolProgression.GetDefinition(selectedTool);
            int currentLevel = ToolProgression.GetLevel(selectedTool);
            int maxLevel = ToolProgression.GetMaxLevel(selectedTool);
            ToolStats currentStats = ToolProgression.GetStats(selectedTool);
            ToolLevelData nextLevelData = ToolProgression.GetNextLevelData(selectedTool);
            ToolStats? nextStats = nextLevelData != null
                ? ToolProgression.ApplySpecialGoodsBonuses(selectedTool, nextLevelData.Stats)
                : (ToolStats?)null;

            if (titleText != null)
            {
                titleText.text = LocalizationManager.Tr(
                    "ui.workbench.title",
                    "WORKBENCH");
            }

            if (characteristicHeaderText != null)
            {
                characteristicHeaderText.text =
                    LocalizationManager.Tr(
                        "ui.workbench.characteristic_header",
                        "CHARACTERISTIC");
            }

            if (currentHeaderText != null)
            {
                currentHeaderText.text = LocalizationManager.Tr(
                    "ui.workbench.current_header",
                    "CURRENT");
            }

            if (coinText != null)
            {
                int coins = IslandManager.Instance != null
                    ? IslandManager.Instance.Coin
                    : 0;
                coinText.text = coins.ToAbbreviatedString();
            }

            string displayName = definition != null
                ? definition.DisplayName
                : GetFallbackToolName(selectedTool);

            if (selectedNameText != null)
                selectedNameText.text = displayName.ToUpperInvariant();

            if (selectedLevelText != null)
                selectedLevelText.text = LocalizationManager.TrFormat(
                    "ui.workbench.level_format",
                    currentLevel,
                    maxLevel);

            if (selectedIcon != null)
            {
                selectedIcon.sprite = definition != null ? definition.Icon : null;
                selectedIcon.enabled = selectedIcon.sprite != null;
            }

            RefreshStatRows(
                selectedTool,
                currentStats,
                nextStats,
                currentLevel);

            bool hasNextLevel = nextLevelData != null;
            int nextCoinCost = hasNextLevel
                ? UpgradeCostUtility.GetToolUpgradeCoinCost(
                    selectedTool,
                    nextLevelData)
                : 0;
            bool canAfford = hasNextLevel
                && ToolProgression.CanAffordNextLevel(selectedTool, player != null ? player.Inventory : null);

            if (upgradeButton != null)
                upgradeButton.interactable = hasNextLevel;

            if (upgradeButtonImage != null)
                upgradeButtonImage.color = canAfford
                    ? UpgradeColor
                    : neutralSurfaceColor;

            if (upgradeButtonText != null)
            {
                upgradeButtonText.text = !hasNextLevel
                    ? LocalizationManager.Tr("ui.workbench.max_level", "MAX LEVEL")
                    : canAfford
                        ? LocalizationManager.Tr("ui.workbench.upgrade", "UPGRADE")
                        : LocalizationManager.Tr("ui.workbench.not_enough", "NOT ENOUGH RESOURCES");
            }

            if (upgradeCostIcon != null)
            {
                upgradeCostIcon.sprite = ResolveCoinIcon();
                upgradeCostIcon.enabled = hasNextLevel
                    && nextCoinCost > 0
                    && upgradeCostIcon.sprite != null;
            }

            if (upgradeCostText != null)
            {
                upgradeCostText.gameObject.SetActive(
                    hasNextLevel && nextCoinCost > 0);
                upgradeCostText.text = hasNextLevel
                    ? nextCoinCost.ToAbbreviatedString()
                    : string.Empty;
            }

            RefreshTabs(currentLevel);
            RefreshLevelSegments(currentLevel, maxLevel);
        }

        private void RefreshTabs(int selectedLevel)
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                ToolTab tab = tabs[i];
                bool selected = tab.ToolType == selectedTool;
                ToolDefinition definition = ToolProgression.GetDefinition(tab.ToolType);
                int level = selected ? selectedLevel : ToolProgression.GetLevel(tab.ToolType);

                tab.Background.color = selected
                    ? SelectedTabColor
                    : neutralSurfaceColor;
                tab.Label.text = $"{GetShortToolName(tab.ToolType)}  {level}";
                tab.Icon.sprite = definition != null ? definition.Icon : null;
                tab.Icon.enabled = tab.Icon.sprite != null;
            }
        }

        private void RefreshLevelSegments(int level, int maxLevel)
        {
            for (int i = 0; i < levelSegments.Count; i++)
            {
                bool used = i < maxLevel;
                levelSegments[i].gameObject.SetActive(used);
                if (used)
                    levelSegments[i].color = i < level
                        ? FilledLevelColor
                        : emptyLevelColor;
            }
        }

        private void RefreshStatRows(
            ToolType toolType,
            ToolStats current,
            ToolStats? next,
            int currentLevel)
        {
            List<StatDisplay> values = BuildStatDisplays(
                toolType,
                current,
                next);

            if (nextLevelHeaderText != null)
            {
                nextLevelHeaderText.text = next.HasValue
                    ? LocalizationManager.TrFormat(
                        "ui.workbench.next_level_header",
                        currentLevel + 1)
                    : LocalizationManager.Tr(
                        "ui.workbench.max_header",
                        "MAX");
            }

            float firstY;
            float spacing;
            switch (values.Count)
            {
                case 1:
                    firstY = -12f;
                    spacing = 0f;
                    break;
                case 2:
                    firstY = 23f;
                    spacing = 70f;
                    break;
                default:
                    firstY = 50f;
                    spacing = 62f;
                    break;
            }

            for (int i = 0; i < statRows.Count; i++)
            {
                StatRowView row = statRows[i];
                bool visible = i < values.Count;
                row.Root.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                StatDisplay value = values[i];
                row.Root.anchoredPosition = new Vector2(
                    0f,
                    firstY - spacing * i);
                row.Label.text = value.Label;
                row.Current.text = value.Current;
                row.Next.text = next.HasValue
                    ? value.Next
                    : "\u2014";
                row.Next.color = next.HasValue && value.Changed
                    ? ImprovedValueColor
                    : MutedTextColor;
            }
        }

        private static List<StatDisplay> BuildStatDisplays(
            ToolType toolType,
            ToolStats current,
            ToolStats? next)
        {
            ToolStats target = next ?? current;
            List<StatDisplay> result = new List<StatDisplay>(3);

            switch (toolType)
            {
                case ToolType.Axe:
                case ToolType.Pickaxe:
                    result.Add(new StatDisplay(
                        LocalizationManager.Tr(
                            "ui.workbench.stat.yield",
                            "Yield"),
                        $"{current.SafeMinYield}\u2013{current.SafeMaxYield}",
                        $"{target.SafeMinYield}\u2013{target.SafeMaxYield}"));
                    result.Add(new StatDisplay(
                        LocalizationManager.Tr(
                            "ui.workbench.stat.damage",
                            "Damage"),
                        current.SafeDamage.ToString(),
                        target.SafeDamage.ToString()));
                    result.Add(new StatDisplay(
                        LocalizationManager.Tr(
                            "ui.workbench.stat.speed",
                            "Speed"),
                        FormatSpeed(current.SafeSpeed),
                        FormatSpeed(target.SafeSpeed)));
                    break;

                case ToolType.Scythe:
                    result.Add(new StatDisplay(
                        LocalizationManager.Tr(
                            "ui.workbench.stat.harvest",
                            "Harvest"),
                        $"{current.SafeMinYield}\u2013{current.SafeMaxYield}",
                        $"{target.SafeMinYield}\u2013{target.SafeMaxYield}"));
                    result.Add(new StatDisplay(
                        LocalizationManager.Tr(
                            "ui.workbench.stat.speed",
                            "Speed"),
                        FormatSpeed(current.SafeSpeed),
                        FormatSpeed(target.SafeSpeed)));
                    result.Add(new StatDisplay(
                        LocalizationManager.Tr(
                            "ui.workbench.stat.radius",
                            "Radius"),
                        FormatRadius(current.SafeRadius),
                        FormatRadius(target.SafeRadius)));
                    break;

                case ToolType.WateringCan:
                    result.Add(new StatDisplay(
                        LocalizationManager.Tr(
                            "ui.workbench.stat.watering_radius",
                            "Watering radius"),
                        FormatRadius(current.SafeRadius),
                        FormatRadius(target.SafeRadius)));
                    break;

                case ToolType.FishingRod:
                    result.Add(new StatDisplay(
                        LocalizationManager.Tr(
                            "ui.workbench.stat.bite",
                            "Bite"),
                        FormatMultiplier(current.SafeBiteSpeed),
                        FormatMultiplier(target.SafeBiteSpeed)));
                    result.Add(new StatDisplay(
                        LocalizationManager.Tr(
                            "ui.workbench.stat.reel",
                            "Reel speed"),
                        FormatMultiplier(current.SafeReelSpeed),
                        FormatMultiplier(target.SafeReelSpeed)));
                    result.Add(new StatDisplay(
                        LocalizationManager.Tr(
                            "ui.workbench.stat.line",
                            "Line strength"),
                        FormatMultiplier(current.SafeLineStrength),
                        FormatMultiplier(target.SafeLineStrength)));
                    break;

                case ToolType.Inventory:
                    result.Add(new StatDisplay(
                        LocalizationManager.Tr(
                            "ui.workbench.stat.capacity",
                            "Capacity"),
                        current.SafeInventorySlots.ToString(),
                        target.SafeInventorySlots.ToString()));
                    break;
            }

            return result;
        }

        private void BuildEditorLayout()
        {
            RectTransform root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            Image overlay = GetComponent<Image>();
            overlay.sprite = null;
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            font = ResolveFont();

            RectTransform panel = CreatePanel("Panel", root, PanelColor, new Vector2(920f, 580f));
            panel.localScale = Vector3.one * 2f;
            AddOutline(
                panel.gameObject,
                new Color(0f, 0f, 0f, 0.88f),
                new Vector2(2f, -2f));

            titleText = CreateText(
                "Title",
                panel,
                LocalizationManager.Tr("ui.workbench.title", "WORKBENCH"),
                36f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 252f),
                new Vector2(500f, 52f));
            AddTextShadow(titleText);

            RectTransform coinBadge = CreatePanel(
                "CoinBadge",
                panel,
                StatRowColor,
                new Vector2(166f, 50f));
            coinBadge.anchoredPosition = new Vector2(300f, 252f);
            Image balanceCoinIcon = CreateImage(
                "Icon",
                coinBadge,
                new Vector2(-57f, 0f),
                new Vector2(32f, 32f));
            balanceCoinIcon.sprite = ResolveCoinIcon();
            balanceCoinIcon.enabled = balanceCoinIcon.sprite != null;
            coinText = CreateText(
                "Amount",
                coinBadge,
                string.Empty,
                23f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(18f, 0f),
                new Vector2(108f, 38f));
            coinText.enableAutoSizing = true;
            coinText.fontSizeMin = 15f;
            coinText.fontSizeMax = 23f;
            coinText.textWrappingMode = TextWrappingModes.NoWrap;

            CreateButton("CloseButton", panel, new Vector2(416f, 252f),
                new Vector2(54f, 54f), new Color(0.68f, 0.22f, 0.20f, 1f), "X", 30f);

            BuildToolTabs(panel);

            RectTransform details = CreatePanel(
                "Details",
                panel,
                DetailBorderColor,
                new Vector2(850f, 292f));
            details.anchoredPosition = new Vector2(0f, -8f);

            RectTransform toolCard = CreatePanel(
                "ToolCard",
                details,
                CardColor,
                new Vector2(285f, 274f));
            toolCard.anchoredPosition = new Vector2(-272f, 0f);

            selectedIcon = CreateImage(
                "SelectedIcon",
                toolCard,
                new Vector2(0f, 48f),
                new Vector2(132f, 132f));
            selectedNameText = CreateText(
                "SelectedName",
                toolCard,
                string.Empty,
                29f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -43f),
                new Vector2(250f, 42f));
            selectedNameText.enableAutoSizing = true;
            selectedNameText.fontSizeMin = 18f;
            selectedNameText.fontSizeMax = 29f;

            RectTransform levelBadge = CreatePanel(
                "SelectedLevelBadge",
                toolCard,
                StatRowColor,
                new Vector2(190f, 34f));
            levelBadge.anchoredPosition = new Vector2(0f, -80f);
            selectedLevelText = CreateText(
                "Label",
                levelBadge,
                string.Empty,
                19f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(180f, 30f));
            selectedLevelText.enableAutoSizing = true;
            selectedLevelText.fontSizeMin = 14f;
            selectedLevelText.fontSizeMax = 19f;

            BuildLevelSegments(toolCard);

            RectTransform statsCard = CreatePanel(
                "StatsCard",
                details,
                CardColor,
                new Vector2(535f, 274f));
            statsCard.anchoredPosition = new Vector2(145.5f, 0f);

            RectTransform statsHeader = CreatePanel(
                "Header",
                statsCard,
                StatRowColor,
                new Vector2(510f, 46f));
            statsHeader.anchoredPosition = new Vector2(0f, 101f);
            characteristicHeaderText = CreateText(
                "Characteristic",
                statsHeader,
                LocalizationManager.Tr(
                    "ui.workbench.characteristic_header",
                    "CHARACTERISTIC"),
                16f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(-135f, 0f),
                new Vector2(235f, 34f));
            characteristicHeaderText.enableAutoSizing = true;
            characteristicHeaderText.fontSizeMin = 12f;
            characteristicHeaderText.fontSizeMax = 16f;
            currentHeaderText = CreateText(
                "Current",
                statsHeader,
                LocalizationManager.Tr(
                    "ui.workbench.current_header",
                    "CURRENT"),
                16f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(90f, 0f),
                new Vector2(100f, 34f));
            nextLevelHeaderText = CreateText(
                "NextLevel",
                statsHeader,
                string.Empty,
                16f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(204f, 0f),
                new Vector2(118f, 34f));
            nextLevelHeaderText.enableAutoSizing = true;
            nextLevelHeaderText.fontSizeMin = 12f;
            nextLevelHeaderText.fontSizeMax = 16f;

            for (int i = 0; i < 3; i++)
                CreateStatRow(statsCard, i + 1);

            upgradeButton = CreateButton(
                "UpgradeButton",
                panel,
                new Vector2(0f, -230f),
                new Vector2(440f, 66f),
                UpgradeColor,
                string.Empty,
                25f);
            upgradeButtonImage = upgradeButton.GetComponent<Image>();
            upgradeButtonText = upgradeButton.GetComponentInChildren<TMP_Text>();
            RectTransform upgradeLabelRect =
                upgradeButtonText.rectTransform;
            upgradeLabelRect.anchoredPosition = new Vector2(-72f, 0f);
            upgradeLabelRect.sizeDelta = new Vector2(245f, 54f);
            upgradeButtonText.enableAutoSizing = true;
            upgradeButtonText.fontSizeMin = 14f;
            upgradeButtonText.fontSizeMax = 25f;
            upgradeButtonText.textWrappingMode = TextWrappingModes.NoWrap;

            upgradeCostIcon = CreateImage(
                "CostIcon",
                upgradeButton.GetComponent<RectTransform>(),
                new Vector2(72f, 0f),
                new Vector2(35f, 35f));
            upgradeCostText = CreateText(
                "CostAmount",
                upgradeButton.GetComponent<RectTransform>(),
                string.Empty,
                26f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(142f, 0f),
                new Vector2(95f, 46f));
            upgradeCostText.enableAutoSizing = true;
            upgradeCostText.fontSizeMin = 18f;
            upgradeCostText.fontSizeMax = 26f;
            upgradeCostText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void BuildToolTabs(RectTransform panel)
        {
            const float spacing = 141f;
            float startX =
                -spacing * (DisplayedToolTypes.Length - 1) * 0.5f;

            for (int i = 0; i < DisplayedToolTypes.Length; i++)
            {
                ToolType capturedType = DisplayedToolTypes[i];
                Button button = CreateButton($"Tab_{capturedType}", panel,
                    new Vector2(startX + spacing * i, 185f),
                    new Vector2(132f, 78f), TabColor, string.Empty, 18f);

                Image icon = CreateImage("Icon", button.GetComponent<RectTransform>(),
                    new Vector2(0f, -10f), new Vector2(48f, 48f));

                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                RectTransform labelRect = label.rectTransform;
                labelRect.anchoredPosition = new Vector2(0f, 25f);
                labelRect.sizeDelta = new Vector2(122f, 26f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 11f;
                label.fontSizeMax = 18f;
                label.textWrappingMode = TextWrappingModes.NoWrap;

                tabs.Add(new ToolTab
                {
                    ToolType = capturedType,
                    Button = button,
                    Background = button.GetComponent<Image>(),
                    Icon = icon,
                    Label = label
                });
            }
        }

        private StatRowView CreateStatRow(
            RectTransform parent,
            int index)
        {
            RectTransform root = CreatePanel(
                $"StatRow{index}",
                parent,
                StatRowColor,
                new Vector2(510f, 54f));

            TMP_Text label = CreateText(
                "Label",
                root,
                string.Empty,
                20f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(-135f, 0f),
                new Vector2(220f, 40f));
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 20f;

            TMP_Text current = CreateText(
                "Current",
                root,
                string.Empty,
                21f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(90f, 0f),
                new Vector2(104f, 40f));
            current.enableAutoSizing = true;
            current.fontSizeMin = 14f;
            current.fontSizeMax = 21f;

            TMP_Text next = CreateText(
                "Next",
                root,
                string.Empty,
                21f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(204f, 0f),
                new Vector2(112f, 40f));
            next.enableAutoSizing = true;
            next.fontSizeMin = 14f;
            next.fontSizeMax = 21f;

            StatRowView view = new StatRowView
            {
                Root = root,
                Label = label,
                Current = current,
                Next = next
            };
            statRows.Add(view);
            return view;
        }

        private void EnsureInventoryTab()
        {
            RectTransform panel =
                transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            Transform inventoryTab =
                panel.Find($"Tab_{ToolType.Inventory}");
            if (inventoryTab == null)
            {
                Transform template =
                    panel.Find($"Tab_{ToolType.FishingRod}");
                if (template == null) return;

                GameObject clone = Instantiate(
                    template.gameObject,
                    panel,
                    false);
                clone.name = $"Tab_{ToolType.Inventory}";

                Button button = clone.GetComponent<Button>();
                if (button != null)
                    button.onClick.RemoveAllListeners();
            }

            RectTransform firstTab = panel.Find(
                $"Tab_{DisplayedToolTypes[0]}") as RectTransform;
            if (firstTab == null) return;

            float tabWidth = firstTab.sizeDelta.x;
            float panelWidth = panel.rect.width > 0f
                ? panel.rect.width
                : panel.sizeDelta.x;
            float availableWidth = Mathf.Max(
                tabWidth,
                panelWidth - 20f);
            float spacing = Mathf.Min(
                141f,
                (availableWidth - tabWidth)
                    / (DisplayedToolTypes.Length - 1));
            float startX =
                -spacing * (DisplayedToolTypes.Length - 1) * 0.5f;
            float y = firstTab.anchoredPosition.y;

            for (int i = 0; i < DisplayedToolTypes.Length; i++)
            {
                RectTransform tab = panel.Find(
                    $"Tab_{DisplayedToolTypes[i]}") as RectTransform;
                if (tab != null)
                {
                    tab.anchoredPosition =
                        new Vector2(startX + spacing * i, y);
                }
            }
        }

        private void CacheUiReferences()
        {
            RectTransform panel = transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            font = ResolveFont();
            titleText = FindComponent<TMP_Text>(panel, "Title");
            coinText = FindComponent<TMP_Text>(panel, "CoinBadge/Amount");
            closeButton = FindComponent<Button>(panel, "CloseButton");
            upgradeButton = FindComponent<Button>(panel, "UpgradeButton");
            upgradeButtonImage = upgradeButton != null ? upgradeButton.GetComponent<Image>() : null;
            upgradeButtonText = FindComponent<TMP_Text>(
                panel,
                "UpgradeButton/Label");
            upgradeCostIcon = FindComponent<Image>(
                panel,
                "UpgradeButton/CostIcon");
            upgradeCostText = FindComponent<TMP_Text>(
                panel,
                "UpgradeButton/CostAmount");

            RectTransform details = panel.Find("Details") as RectTransform;
            if (details != null)
            {
                selectedIcon = FindComponent<Image>(
                    details,
                    "ToolCard/SelectedIcon");
                selectedNameText = FindComponent<TMP_Text>(
                    details,
                    "ToolCard/SelectedName");
                selectedLevelText = FindComponent<TMP_Text>(
                    details,
                    "ToolCard/SelectedLevelBadge/Label");
                nextLevelHeaderText = FindComponent<TMP_Text>(
                    details,
                    "StatsCard/Header/NextLevel");
                characteristicHeaderText = FindComponent<TMP_Text>(
                    details,
                    "StatsCard/Header/Characteristic");
                currentHeaderText = FindComponent<TMP_Text>(
                    details,
                    "StatsCard/Header/Current");
            }

            tabs.Clear();
            for (int i = 0; i < DisplayedToolTypes.Length; i++)
            {
                ToolType toolType = DisplayedToolTypes[i];
                Button button = FindComponent<Button>(panel, $"Tab_{toolType}");
                if (button == null) continue;

                TMP_Text label =
                    button.GetComponentInChildren<TMP_Text>(true);
                if (toolType == ToolType.Inventory && label != null)
                {
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 12f;
                    label.fontSizeMax = label.fontSize;
                }

                tabs.Add(new ToolTab
                {
                    ToolType = toolType,
                    Button = button,
                    Background = button.GetComponent<Image>(),
                    Icon = FindComponent<Image>(button.transform, "Icon"),
                    Label = label
                });
            }

            levelSegments.Clear();
            if (details != null)
            {
                for (int i = 0; i < 10; i++)
                {
                    Image segment = FindComponent<Image>(
                        details,
                        $"ToolCard/Level_{i + 1}");
                    if (segment != null)
                        levelSegments.Add(segment);
                }
            }

            statRows.Clear();
            if (details != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    RectTransform row = details.Find(
                        $"StatsCard/StatRow{i + 1}") as RectTransform;
                    if (row == null)
                        continue;

                    statRows.Add(new StatRowView
                    {
                        Root = row,
                        Label = FindComponent<TMP_Text>(row, "Label"),
                        Current = FindComponent<TMP_Text>(row, "Current"),
                        Next = FindComponent<TMP_Text>(row, "Next")
                    });
                }
            }
        }

        private void BindUiEvents()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(HandleClose);

            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(HandleUpgrade);

            for (int i = 0; i < tabs.Count; i++)
            {
                ToolTab tab = tabs[i];
                ToolType capturedType = tab.ToolType;
                tab.Button.onClick.AddListener(() => SelectTool(capturedType));
            }
        }

        private void CachePaletteColors()
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                if (tabs[i].ToolType == ToolType.Axe
                    || tabs[i].Background == null)
                {
                    continue;
                }

                neutralSurfaceColor = tabs[i].Background.color;
                break;
            }

            if (levelSegments.Count > 0 && levelSegments[0] != null)
                emptyLevelColor = levelSegments[0].color;
        }

        private static T FindComponent<T>(Transform parent, string childPath) where T : Component
        {
            if (parent == null) return null;

            Transform child = parent.Find(childPath);
            return child != null ? child.GetComponent<T>() : null;
        }

#if UNITY_EDITOR
        public void SetRoundedSprite(Sprite sprite)
        {
            roundedSprite = sprite;
        }

        public void RebuildEditorLayout()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            tabs.Clear();
            levelSegments.Clear();
            statRows.Clear();
            BuildEditorLayout();
            CacheUiReferences();
        }
#endif

        private void BuildLevelSegments(RectTransform parent)
        {
            const float spacing = 22f;
            float startX = -spacing * 4.5f;

            for (int i = 0; i < 10; i++)
            {
                Image segment = CreateImage($"Level_{i + 1}", parent,
                    new Vector2(startX + spacing * i, -115f),
                    new Vector2(16f, 14f));
                segment.color = EmptyLevelColor;
                levelSegments.Add(segment);
            }
        }

        private RectTransform CreatePanel(string objectName, RectTransform parent, Color color, Vector2 size)
        {
            GameObject panelObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObject.transform.SetParent(parent, false);

            RectTransform rect = panelObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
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
            RectTransform rect = CreatePanel(objectName, parent, color, size);
            rect.anchoredPosition = position;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation =
                new Navigation { mode = Navigation.Mode.None };

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor =
                new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            TMP_Text text = CreateText("Label", rect, label, fontSize, FontStyles.Bold,
                TextAlignmentOptions.Center, Vector2.zero, size - new Vector2(12f, 8f));
            text.raycastTarget = false;
            return button;
        }

        private Image CreateImage(string objectName, RectTransform parent, Vector2 position, Vector2 size)
        {
            GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);

            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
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
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return text;
        }

        private TMP_FontAsset ResolveFont()
        {
            if (LocalizationManager.Instance != null)
            {
                TMP_FontAsset localizedFont = LocalizationManager.Instance.GetCurrentTmpFont();
                if (localizedFont != null)
                    return localizedFont;
            }

            if (UIManager.Instance != null)
            {
                TMP_Text existingText = UIManager.Instance.GetComponentInChildren<TMP_Text>(true);
                if (existingText != null && existingText.font != null)
                    return existingText.font;
            }

            return TMP_Settings.defaultFontAsset;
        }

        private static string FormatSpeed(float value)
        {
            return $"{value:0.##} {LocalizationManager.Tr("ui.workbench.hits_per_second", "hits/s")}";
        }

        private static string FormatRadius(float value)
        {
            return $"{value:0.##} {LocalizationManager.Tr("ui.workbench.meters", "m")}";
        }

        private static string FormatMultiplier(float value)
        {
            return $"+{Mathf.RoundToInt((value - 1f) * 100f)}%";
        }

        private static string GetFallbackToolName(ToolType toolType)
        {
            switch (toolType)
            {
                case ToolType.Axe:
                    return LocalizationManager.Tr("tool.axe", "Axe");
                case ToolType.Pickaxe:
                    return LocalizationManager.Tr("tool.pickaxe", "Pickaxe");
                case ToolType.Scythe:
                    return LocalizationManager.Tr("tool.scythe", "Scythe");
                case ToolType.WateringCan:
                    return LocalizationManager.Tr("tool.watering_can", "Watering can");
                case ToolType.FishingRod:
                    return LocalizationManager.Tr("tool.fishing_rod", "Fishing rod");
                case ToolType.Inventory:
                    return LocalizationManager.Tr("tool.inventory", "Inventory");
                default:
                    return toolType.ToString();
            }
        }

        private static string GetShortToolName(ToolType toolType)
        {
            return GetFallbackToolName(toolType);
        }

        private static Sprite ResolveCoinIcon()
        {
            ItemData coin = Resources.Load<ItemData>("Items/Coin");
            return coin != null ? coin.Icon : null;
        }

        private static void AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
            if (target == null)
                return;

            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
        }

        private static void AddTextShadow(TMP_Text text)
        {
            if (text == null)
                return;

            Shadow shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);
            shadow.useGraphicAlpha = true;
        }

        private void OnToolChanged(ToolType _)
        {
            Refresh();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
                LocalizationManager.ApplyCurrentFont(texts[i]);

            Refresh();
        }

        private void OnCoinChanged(int _)
        {
            Refresh();
        }
    }
}
