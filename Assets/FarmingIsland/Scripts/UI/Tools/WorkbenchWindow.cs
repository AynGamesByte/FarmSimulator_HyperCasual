using System.Collections.Generic;
using System.Text;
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

        private readonly List<ToolTab> tabs = new List<ToolTab>();
        private readonly List<Image> levelSegments = new List<Image>();

        private ToolWorkshopTrigger owner;
        private PlayerController player;
        private ToolType selectedTool = ToolType.Axe;
        private TMP_FontAsset font;

        private TMP_Text coinText;
        private TMP_Text selectedNameText;
        private TMP_Text selectedLevelText;
        private TMP_Text statsText;
        private TMP_Text descriptionText;
        private TMP_Text costText;
        private TMP_Text upgradeButtonText;
        private Image selectedIcon;
        private Button closeButton;
        private Button upgradeButton;
        private Image upgradeButtonImage;

        private static readonly Color OverlayColor = new Color(0.04f, 0.04f, 0.06f, 0.78f);
        private static readonly Color PanelColor = new Color(0.13f, 0.12f, 0.16f, 0.99f);
        private static readonly Color CardColor = new Color(0.20f, 0.18f, 0.23f, 1f);
        private static readonly Color TabColor = new Color(0.26f, 0.23f, 0.29f, 1f);
        private static readonly Color SelectedTabColor = new Color(0.88f, 0.55f, 0.16f, 1f);
        private static readonly Color UpgradeColor = new Color(0.24f, 0.70f, 0.31f, 1f);
        private static readonly Color DisabledColor = new Color(0.34f, 0.34f, 0.38f, 1f);
        private static readonly Color FilledLevelColor = new Color(0.95f, 0.64f, 0.18f, 1f);
        private static readonly Color EmptyLevelColor = new Color(0.30f, 0.28f, 0.33f, 1f);

        public static WorkbenchWindow CreateRuntime()
        {
            Canvas canvas = null;
            if (UIManager.Instance != null)
                canvas = UIManager.Instance.GetComponentInChildren<Canvas>(true);

            if (canvas == null)
                canvas = FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);

            if (canvas == null)
            {
                Debug.LogWarning("Workbench window needs a Canvas.");
                return null;
            }

            GameObject root = new GameObject(
                "WorkbenchWindow",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));

            root.transform.SetParent(canvas.transform, false);
            WorkbenchWindow window = root.AddComponent<WorkbenchWindow>();
            root.SetActive(false);
            return window;
        }

        private void Awake()
        {
            if (transform.Find("Panel") == null)
                BuildRuntimeUi();

            CacheUiReferences();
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
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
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
            ToolStats? nextStats = nextLevelData != null ? nextLevelData.Stats : (ToolStats?)null;

            if (coinText != null)
                coinText.text = IslandManager.Instance != null ? $"{IslandManager.Instance.Coin} \u25cf" : "0 \u25cf";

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

            if (statsText != null)
                statsText.text = BuildStatsText(selectedTool, currentStats, nextStats);

            if (descriptionText != null)
            {
                if (nextLevelData == null)
                {
                    descriptionText.text = LocalizationManager.Tr(
                        "ui.workbench.max_description",
                        "The tool is fully upgraded.");
                }
                else
                {
                    string description = nextLevelData.Description;
                    descriptionText.text = !string.IsNullOrWhiteSpace(description)
                        ? description
                        : LocalizationManager.Tr(
                            "ui.workbench.next_description",
                            "The next level improves the highlighted stats.");
                }
            }

            if (costText != null)
                costText.text = BuildCostText(nextLevelData);

            bool hasNextLevel = nextLevelData != null;
            bool canAfford = hasNextLevel
                && ToolProgression.CanAffordNextLevel(selectedTool, player != null ? player.Inventory : null);

            if (upgradeButton != null)
                upgradeButton.interactable = hasNextLevel;

            if (upgradeButtonImage != null)
                upgradeButtonImage.color = canAfford ? UpgradeColor : DisabledColor;

            if (upgradeButtonText != null)
            {
                upgradeButtonText.text = !hasNextLevel
                    ? LocalizationManager.Tr("ui.workbench.max_level", "MAX LEVEL")
                    : canAfford
                        ? LocalizationManager.Tr("ui.workbench.upgrade", "UPGRADE")
                        : LocalizationManager.Tr("ui.workbench.not_enough", "NOT ENOUGH RESOURCES");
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

                tab.Background.color = selected ? SelectedTabColor : TabColor;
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
                    levelSegments[i].color = i < level ? FilledLevelColor : EmptyLevelColor;
            }
        }

        private string BuildStatsText(ToolType toolType, ToolStats current, ToolStats? next)
        {
            ToolStats target = next ?? current;
            StringBuilder result = new StringBuilder();

            switch (toolType)
            {
                case ToolType.Axe:
                case ToolType.Pickaxe:
                    AppendStat(result, LocalizationManager.Tr("ui.workbench.stat.yield", "Yield"),
                        $"{current.SafeMinYield}\u2013{current.SafeMaxYield}",
                        $"{target.SafeMinYield}\u2013{target.SafeMaxYield}", next.HasValue);
                    AppendStat(result, LocalizationManager.Tr("ui.workbench.stat.damage", "Damage"),
                        current.SafeDamage.ToString(), target.SafeDamage.ToString(), next.HasValue);
                    AppendStat(result, LocalizationManager.Tr("ui.workbench.stat.speed", "Speed"),
                        FormatSpeed(current.SafeSpeed), FormatSpeed(target.SafeSpeed), next.HasValue);
                    break;

                case ToolType.Scythe:
                    AppendStat(result, LocalizationManager.Tr("ui.workbench.stat.harvest", "Harvest"),
                        $"{current.SafeMinYield}\u2013{current.SafeMaxYield}",
                        $"{target.SafeMinYield}\u2013{target.SafeMaxYield}", next.HasValue);
                    AppendStat(result, LocalizationManager.Tr("ui.workbench.stat.speed", "Speed"),
                        FormatSpeed(current.SafeSpeed), FormatSpeed(target.SafeSpeed), next.HasValue);
                    AppendStat(result, LocalizationManager.Tr("ui.workbench.stat.radius", "Radius"),
                        FormatRadius(current.SafeRadius), FormatRadius(target.SafeRadius), next.HasValue);
                    break;

                case ToolType.WateringCan:
                    AppendStat(result, LocalizationManager.Tr("ui.workbench.stat.watering_radius", "Watering radius"),
                        FormatRadius(current.SafeRadius), FormatRadius(target.SafeRadius), next.HasValue);
                    break;

                case ToolType.FishingRod:
                    AppendStat(result, LocalizationManager.Tr("ui.workbench.stat.bite", "Bite"),
                        FormatMultiplier(current.SafeBiteSpeed), FormatMultiplier(target.SafeBiteSpeed), next.HasValue);
                    AppendStat(result, LocalizationManager.Tr("ui.workbench.stat.reel", "Reel speed"),
                        FormatMultiplier(current.SafeReelSpeed), FormatMultiplier(target.SafeReelSpeed), next.HasValue);
                    AppendStat(result, LocalizationManager.Tr("ui.workbench.stat.line", "Line strength"),
                        FormatMultiplier(current.SafeLineStrength), FormatMultiplier(target.SafeLineStrength), next.HasValue);
                    break;
            }

            return result.ToString();
        }

        private string BuildCostText(ToolLevelData nextLevel)
        {
            if (nextLevel == null)
                return LocalizationManager.Tr("ui.workbench.completed", "All upgrades completed");

            StringBuilder result = new StringBuilder();
            result.Append(LocalizationManager.Tr("ui.workbench.cost", "Cost"));
            result.Append(": ");
            result.Append(nextLevel.CoinCost);
            result.Append(" \u25cf");

            for (int i = 0; i < nextLevel.ItemCosts.Count; i++)
            {
                ToolUpgradeItemCost cost = nextLevel.ItemCosts[i];
                if (cost == null || !cost.IsValid) continue;

                result.Append("  +  ");
                result.Append(cost.Amount);
                result.Append(' ');
                result.Append(cost.Item.DisplayName);
            }

            return result.ToString();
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

            RectTransform panel = CreatePanel("Panel", root, PanelColor, new Vector2(920f, 580f));
            panel.localScale = Vector3.one * 2f;

            CreateText("Title", panel, LocalizationManager.Tr("ui.workbench.title", "WORKBENCH"),
                36f, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 250f), new Vector2(520f, 52f));

            coinText = CreateText("Coins", panel, string.Empty, 26f, FontStyles.Bold,
                TextAlignmentOptions.Right, new Vector2(310f, 250f), new Vector2(180f, 44f));

            CreateButton("CloseButton", panel, new Vector2(410f, 250f),
                new Vector2(54f, 54f), new Color(0.68f, 0.22f, 0.20f, 1f), "\u00d7", 34f);

            BuildToolTabs(panel);

            RectTransform details = CreatePanel("Details", panel, CardColor, new Vector2(850f, 300f));
            details.anchoredPosition = new Vector2(0f, -2f);

            selectedIcon = CreateImage("SelectedIcon", details, new Vector2(-315f, 62f), new Vector2(150f, 150f));
            selectedNameText = CreateText("SelectedName", details, string.Empty, 29f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Vector2(-315f, -42f), new Vector2(250f, 44f));
            selectedLevelText = CreateText("SelectedLevel", details, string.Empty, 21f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Vector2(-315f, -78f), new Vector2(250f, 36f));

            BuildLevelSegments(details);

            statsText = CreateText("Stats", details, string.Empty, 25f, FontStyles.Normal,
                TextAlignmentOptions.TopLeft, new Vector2(165f, 55f), new Vector2(430f, 150f));
            statsText.lineSpacing = 12f;

            descriptionText = CreateText("Description", details, string.Empty, 20f, FontStyles.Italic,
                TextAlignmentOptions.TopLeft, new Vector2(165f, -77f), new Vector2(430f, 90f));

            costText = CreateText("Cost", panel, string.Empty, 23f, FontStyles.Normal,
                TextAlignmentOptions.Center, new Vector2(0f, -182f), new Vector2(820f, 40f));

            upgradeButton = CreateButton("UpgradeButton", panel, new Vector2(0f, -242f),
                new Vector2(420f, 62f), UpgradeColor, string.Empty, 23f);
            upgradeButtonImage = upgradeButton.GetComponent<Image>();
            upgradeButtonText = upgradeButton.GetComponentInChildren<TMP_Text>();
        }

        private void BuildToolTabs(RectTransform panel)
        {
            ToolType[] toolTypes =
            {
                ToolType.Axe,
                ToolType.Pickaxe,
                ToolType.Scythe,
                ToolType.WateringCan,
                ToolType.FishingRod
            };

            const float spacing = 146f;
            float startX = -spacing * (toolTypes.Length - 1) * 0.5f;

            for (int i = 0; i < toolTypes.Length; i++)
            {
                ToolType capturedType = toolTypes[i];
                Button button = CreateButton($"Tab_{capturedType}", panel,
                    new Vector2(startX + spacing * i, 185f),
                    new Vector2(132f, 72f), TabColor, string.Empty, 18f);

                Image icon = CreateImage("Icon", button.GetComponent<RectTransform>(),
                    new Vector2(0f, -8f), new Vector2(40f, 40f));

                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                RectTransform labelRect = label.rectTransform;
                labelRect.anchoredPosition = new Vector2(0f, 23f);
                labelRect.sizeDelta = new Vector2(120f, 25f);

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

        private void CacheUiReferences()
        {
            RectTransform panel = transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            font = ResolveFont();
            coinText = FindComponent<TMP_Text>(panel, "Coins");
            closeButton = FindComponent<Button>(panel, "CloseButton");
            costText = FindComponent<TMP_Text>(panel, "Cost");
            upgradeButton = FindComponent<Button>(panel, "UpgradeButton");
            upgradeButtonImage = upgradeButton != null ? upgradeButton.GetComponent<Image>() : null;
            upgradeButtonText = upgradeButton != null
                ? upgradeButton.GetComponentInChildren<TMP_Text>(true)
                : null;

            RectTransform details = panel.Find("Details") as RectTransform;
            if (details != null)
            {
                selectedIcon = FindComponent<Image>(details, "SelectedIcon");
                selectedNameText = FindComponent<TMP_Text>(details, "SelectedName");
                selectedLevelText = FindComponent<TMP_Text>(details, "SelectedLevel");
                statsText = FindComponent<TMP_Text>(details, "Stats");
                descriptionText = FindComponent<TMP_Text>(details, "Description");
            }

            tabs.Clear();
            ToolType[] toolTypes =
            {
                ToolType.Axe,
                ToolType.Pickaxe,
                ToolType.Scythe,
                ToolType.WateringCan,
                ToolType.FishingRod
            };

            for (int i = 0; i < toolTypes.Length; i++)
            {
                ToolType toolType = toolTypes[i];
                Button button = FindComponent<Button>(panel, $"Tab_{toolType}");
                if (button == null) continue;

                tabs.Add(new ToolTab
                {
                    ToolType = toolType,
                    Button = button,
                    Background = button.GetComponent<Image>(),
                    Icon = FindComponent<Image>(button.transform, "Icon"),
                    Label = button.GetComponentInChildren<TMP_Text>(true)
                });
            }

            levelSegments.Clear();
            if (details != null)
            {
                for (int i = 0; i < 10; i++)
                {
                    Image segment = FindComponent<Image>(details, $"Level_{i + 1}");
                    if (segment != null)
                        levelSegments.Add(segment);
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

        private static T FindComponent<T>(Transform parent, string childPath) where T : Component
        {
            if (parent == null) return null;

            Transform child = parent.Find(childPath);
            return child != null ? child.GetComponent<T>() : null;
        }

#if UNITY_EDITOR
        public void RebuildEditorLayout()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            tabs.Clear();
            levelSegments.Clear();
            BuildRuntimeUi();
            CacheUiReferences();
        }
#endif

        private void BuildLevelSegments(RectTransform parent)
        {
            const float spacing = 22f;
            float startX = -315f - spacing * 4.5f;

            for (int i = 0; i < 10; i++)
            {
                Image segment = CreateImage($"Level_{i + 1}", parent,
                    new Vector2(startX + spacing * i, -122f),
                    new Vector2(16f, 16f));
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

        private static void AppendStat(
            StringBuilder builder,
            string label,
            string current,
            string next,
            bool hasNext)
        {
            if (builder.Length > 0)
                builder.AppendLine();

            builder.Append(label);
            builder.Append(":  ");
            builder.Append(current);

            if (hasNext)
            {
                builder.Append("  <color=#79E879>\u2192  ");
                builder.Append(next);
                builder.Append("</color>");
            }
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
                default:
                    return toolType.ToString();
            }
        }

        private static string GetShortToolName(ToolType toolType)
        {
            return GetFallbackToolName(toolType);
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
