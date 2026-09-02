using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.Editor
{
    /// <summary>
    /// Creates the editable perk UI prefabs once. Existing prefabs are never
    /// touched automatically, so designer adjustments remain intact.
    /// </summary>
    [InitializeOnLoad]
    public static class PerkUiPrefabBuilder
    {
        private const string WindowPath =
            "Assets/FarmingIsland/Resources/UI/PerkWindow.prefab";
        private const string ButtonPath =
            "Assets/FarmingIsland/Resources/UI/PerkOpenButton.prefab";
        private const string RoundedSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Square_Rounded.png";
        private const string CrossSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Cross.png";
        private const string CheckmarkSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Checkmark.png";
        private const string LockSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Lock.png";
        private const string ArrowSpritePath =
            "Assets/TEXTURES/newArrow.png";
        private const string FontPath = "Assets/LilitaOne_BSS SDF.asset";

        private static readonly Color OverlayColor =
            new Color(0.02f, 0.025f, 0.04f, 0.67f);
        private static readonly Color PanelColor =
            new Color32(31, 29, 39, 255);
        private static readonly Color InnerPanelColor =
            new Color32(38, 35, 47, 255);
        private static readonly Color RowColor =
            new Color32(48, 45, 56, 255);
        private static readonly Color BorderColor =
            new Color32(76, 71, 86, 255);
        private static readonly Color OrangeColor =
            new Color32(244, 142, 24, 255);
        private static readonly Color GreenColor =
            new Color32(55, 187, 47, 255);
        private static readonly Color RedColor =
            new Color32(190, 57, 51, 255);
        private static readonly Color YellowColor =
            new Color32(255, 204, 30, 255);
        private static readonly Color MutedTextColor =
            new Color32(205, 202, 211, 255);

        private static Sprite roundedSprite;
        private static Sprite crossSprite;
        private static Sprite checkmarkSprite;
        private static Sprite lockSprite;
        private static Sprite arrowSprite;
        private static TMP_FontAsset font;

        static PerkUiPrefabBuilder()
        {
            EditorApplication.delayCall += EnsurePrefabs;
        }

        [MenuItem("Tools/Farming Island/Perks/Rebuild Perk Window Prefab")]
        public static void RebuildWindowPrefab()
        {
            if (!CanBuild()) return;
            LoadAssets();
            BuildWindowPrefab();
        }

        [MenuItem("Tools/Farming Island/Perks/Rebuild Perk Open Button Prefab")]
        public static void RebuildButtonPrefab()
        {
            if (!CanBuild()) return;
            LoadAssets();
            BuildButtonPrefab();
        }

        [MenuItem("Tools/Farming Island/Perks/Rebuild All Perk UI Prefabs")]
        public static void RebuildAllPrefabs()
        {
            if (!CanBuild()) return;
            LoadAssets();
            BuildWindowPrefab();
            BuildButtonPrefab();
        }

        private static bool CanBuild()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                return true;

            Debug.LogWarning("Exit Play Mode before rebuilding perk UI prefabs.");
            return false;
        }

        private static void EnsurePrefabs()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            bool needsWindow = AssetDatabase.LoadAssetAtPath<GameObject>(
                WindowPath) == null;
            if (!needsWindow)
                return;

            LoadAssets();
            BuildWindowPrefab();
        }

        private static void LoadAssets()
        {
            roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                RoundedSpritePath);
            crossSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                CrossSpritePath);
            checkmarkSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                CheckmarkSpritePath);
            lockSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                LockSpritePath);
            arrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                ArrowSpritePath);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        }

        private static void BuildWindowPrefab()
        {
            EnsureFolder(WindowPath);

            GameObject root = new GameObject(
                "PerkWindow",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            try
            {
                RectTransform rootRect = root.GetComponent<RectTransform>();
                SetStretch(rootRect);
                Image overlay = root.GetComponent<Image>();
                overlay.color = OverlayColor;
                overlay.raycastTarget = true;

                PerkWindow window = root.AddComponent<PerkWindow>();
                RectTransform panel = CreateImage(
                    "Panel",
                    rootRect,
                    Vector2.zero,
                    new Vector2(1100f, 820f),
                    PanelColor,
                    roundedSprite).rectTransform;
                panel.localScale = Vector3.one * 2f;
                AddOutline(panel.gameObject, Color.black, 3f);

                TMP_Text title = CreateText(
                    "Title",
                    panel,
                    "ПЕРКИ",
                    new Vector2(0f, 365f),
                    new Vector2(360f, 60f),
                    39f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);

                RectTransform pointsGroup = CreateRect(
                    "AvailablePoints",
                    panel,
                    new Vector2(342f, 360f),
                    new Vector2(245f, 70f));
                CreateStar(
                    "PointIcon",
                    pointsGroup,
                    new Vector2(-88f, 0f),
                    new Vector2(50f, 50f));
                TMP_Text pointsValue = CreateText(
                    "Value",
                    pointsGroup,
                    "0",
                    new Vector2(-42f, 1f),
                    new Vector2(58f, 55f),
                    34f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                TMP_Text pointsLabel = CreateText(
                    "Label",
                    pointsGroup,
                    "ДОСТУПНО\nОЧКОВ",
                    new Vector2(51f, 0f),
                    new Vector2(112f, 58f),
                    17f,
                    TextAlignmentOptions.Left,
                    FontStyles.Bold);

                Button closeButton = CreateButton(
                    "CloseButton",
                    panel,
                    new Vector2(500f, 361f),
                    new Vector2(58f, 58f),
                    RedColor);
                Image closeIcon = CreateImage(
                    "Icon",
                    closeButton.transform,
                    Vector2.zero,
                    new Vector2(36f, 36f),
                    Color.white,
                    crossSprite);
                closeIcon.preserveAspect = true;
                closeIcon.raycastTarget = false;

                RectTransform leftPanel = CreateImage(
                    "PerkList",
                    panel,
                    new Vector2(-320f, -26f),
                    new Vector2(430f, 700f),
                    InnerPanelColor,
                    roundedSprite).rectTransform;
                AddOutline(leftPanel.gameObject, BorderColor, 1.5f);

                PerkListItemUI[] listItems = new PerkListItemUI[12];
                const float rowHeight = 52f;
                const float rowGap = 5f;
                float firstRowY = 320f;
                for (int i = 0; i < listItems.Length; i++)
                {
                    listItems[i] = CreateListItem(
                        leftPanel,
                        i,
                        new Vector2(0f, firstRowY - i * (rowHeight + rowGap)),
                        new Vector2(414f, rowHeight));
                }

                RectTransform detailPanel = CreateImage(
                    "Details",
                    panel,
                    new Vector2(232f, -26f),
                    new Vector2(650f, 700f),
                    InnerPanelColor,
                    roundedSprite).rectTransform;
                AddOutline(detailPanel.gameObject, BorderColor, 1.5f);

                Image selectedIconFrame = CreateImage(
                    "SelectedIconFrame",
                    detailPanel,
                    new Vector2(-218f, 248f),
                    new Vector2(150f, 150f),
                    new Color32(31, 37, 52, 255),
                    roundedSprite);
                AddOutline(selectedIconFrame.gameObject, BorderColor, 2f);
                Image selectedIcon = CreateImage(
                    "Icon",
                    selectedIconFrame.transform,
                    Vector2.zero,
                    new Vector2(126f, 126f),
                    new Color(1f, 1f, 1f, 0.12f),
                    null);
                selectedIcon.preserveAspect = true;
                selectedIcon.raycastTarget = false;

                TMP_Text selectedName = CreateText(
                    "SelectedName",
                    detailPanel,
                    "С ВЕТЕРКОМ",
                    new Vector2(73f, 283f),
                    new Vector2(348f, 48f),
                    31f,
                    TextAlignmentOptions.Left,
                    FontStyles.Bold);
                TMP_Text selectedDescription = CreateText(
                    "SelectedDescription",
                    detailPanel,
                    "Повышает скорость передвижения.",
                    new Vector2(78f, 225f),
                    new Vector2(360f, 74f),
                    20f,
                    TextAlignmentOptions.TopLeft,
                    FontStyles.Normal);
                selectedDescription.color = MutedTextColor;

                CreateDivider(
                    "HeaderDivider",
                    detailPanel,
                    new Vector2(0f, 151f),
                    new Vector2(595f, 2f));
                TMP_Text levelSection = CreateText(
                    "LevelSectionLabel",
                    detailPanel,
                    "УРОВЕНЬ ПЕРКА",
                    new Vector2(0f, 151f),
                    new Vector2(210f, 30f),
                    17f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                levelSection.color = MutedTextColor;

                PerkLevelCardUI[] levelCards = new PerkLevelCardUI[3];
                float[] cardX = { -205f, 0f, 205f };
                for (int i = 0; i < levelCards.Length; i++)
                {
                    levelCards[i] = CreateLevelCard(
                        detailPanel,
                        i + 1,
                        new Vector2(cardX[i], 44f),
                        new Vector2(165f, 170f));
                }

                CreateArrow(
                    "ArrowIToII",
                    detailPanel,
                    new Vector2(-103f, 38f));
                CreateArrow(
                    "ArrowIIToIII",
                    detailPanel,
                    new Vector2(103f, 38f));

                TMP_Text currentLabel = CreateText(
                    "CurrentBonusLabel",
                    detailPanel,
                    "ТЕКУЩИЙ БОНУС:",
                    new Vector2(-160f, -61f),
                    new Vector2(300f, 24f),
                    16f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                TMP_Text currentValue = CreateText(
                    "CurrentBonusValue",
                    detailPanel,
                    "НЕТ",
                    new Vector2(-160f, -88f),
                    new Vector2(300f, 34f),
                    17f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                currentValue.color = new Color32(88, 227, 83, 255);

                TMP_Text nextLabel = CreateText(
                    "NextBonusLabel",
                    detailPanel,
                    "ПОСЛЕ УЛУЧШЕНИЯ:",
                    new Vector2(160f, -61f),
                    new Vector2(300f, 24f),
                    16f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                TMP_Text nextValue = CreateText(
                    "NextBonusValue",
                    detailPanel,
                    "+15% СКОРОСТИ",
                    new Vector2(160f, -88f),
                    new Vector2(300f, 34f),
                    17f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                nextValue.color = new Color32(88, 227, 83, 255);

                CreateDivider(
                    "SummaryDivider",
                    detailPanel,
                    new Vector2(0f, -113f),
                    new Vector2(595f, 2f));
                TMP_Text costLabel = CreateText(
                    "UpgradeCostLabel",
                    detailPanel,
                    "СТОИМОСТЬ УЛУЧШЕНИЯ",
                    new Vector2(0f, -126f),
                    new Vector2(320f, 31f),
                    18f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);

                RectTransform costPanel = CreateImage(
                    "UpgradeCost",
                    detailPanel,
                    new Vector2(0f, -176f),
                    new Vector2(260f, 57f),
                    new Color32(43, 40, 51, 255),
                    roundedSprite).rectTransform;
                AddOutline(costPanel.gameObject, BorderColor, 1.2f);
                CreateStar(
                    "PointIcon",
                    costPanel,
                    new Vector2(-42f, 0f),
                    new Vector2(42f, 42f));
                TMP_Text costValue = CreateText(
                    "Value",
                    costPanel,
                    "1",
                    new Vector2(25f, 1f),
                    new Vector2(75f, 48f),
                    31f,
                    TextAlignmentOptions.Left,
                    FontStyles.Bold);

                Button upgradeButton = CreateButton(
                    "UpgradeButton",
                    detailPanel,
                    new Vector2(0f, -246f),
                    new Vector2(250f, 62f),
                    GreenColor);
                AddOutline(upgradeButton.gameObject, Color.black, 1.5f);
                TMP_Text upgradeLabel = CreateText(
                    "Label",
                    upgradeButton.transform,
                    "УЛУЧШИТЬ",
                    Vector2.zero,
                    new Vector2(225f, 52f),
                    25f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                upgradeLabel.raycastTarget = false;

                RectTransform infoPanel = CreateImage(
                    "InfoPanel",
                    detailPanel,
                    new Vector2(0f, -313f),
                    new Vector2(610f, 70f),
                    new Color32(34, 32, 42, 255),
                    roundedSprite).rectTransform;
                AddOutline(infoPanel.gameObject, BorderColor, 1.2f);
                CreateText(
                    "InfoIcon",
                    infoPanel,
                    "i",
                    new Vector2(-265f, 0f),
                    new Vector2(42f, 42f),
                    28f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold).color = Color.white;
                TMP_Text infoText = CreateText(
                    "Text",
                    infoPanel,
                    "Нельзя пропустить уровни. Сначала нужно открыть предыдущий уровень перка.",
                    new Vector2(20f, 0f),
                    new Vector2(505f, 58f),
                    17f,
                    TextAlignmentOptions.Left,
                    FontStyles.Normal);
                infoText.color = MutedTextColor;

                window.Configure(
                    title,
                    pointsValue,
                    pointsLabel,
                    closeButton,
                    listItems,
                    selectedIcon,
                    selectedName,
                    selectedDescription,
                    levelSection,
                    levelCards,
                    currentLabel,
                    currentValue,
                    nextLabel,
                    nextValue,
                    costLabel,
                    costValue,
                    upgradeButton,
                    upgradeLabel,
                    infoText);

                SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
                root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, WindowPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"Perk window prefab created: {WindowPath}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static PerkListItemUI CreateListItem(
            Transform parent,
            int index,
            Vector2 position,
            Vector2 size)
        {
            Button button = CreateButton(
                $"Perk_{index + 1:00}",
                parent,
                position,
                size,
                RowColor);
            Image background = button.GetComponent<Image>();
            Outline outline = AddOutline(button.gameObject, OrangeColor, 1.8f);
            outline.enabled = index == 0;

            Image icon = CreateImage(
                "Icon",
                button.transform,
                new Vector2(-180f, 0f),
                new Vector2(40f, 40f),
                new Color(1f, 1f, 1f, 0.12f),
                null);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            TMP_Text name = CreateText(
                "Name",
                button.transform,
                $"ПЕРК {index + 1}",
                new Vector2(-48f, 11f),
                new Vector2(235f, 25f),
                18f,
                TextAlignmentOptions.Left,
                FontStyles.Normal);
            TMP_Text level = CreateText(
                "CurrentLevel",
                button.transform,
                "—",
                new Vector2(-151f, -13f),
                new Vector2(36f, 20f),
                16f,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            Image[] dots = new Image[3];
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i] = CreateImage(
                    $"LevelDot_{i + 1}",
                    button.transform,
                    new Vector2(-91f + i * 28f, -13f),
                    new Vector2(14f, 14f),
                    new Color32(92, 89, 101, 255),
                    roundedSprite);
                dots[i].raycastTarget = false;
            }

            RectTransform costGroup = CreateRect(
                "NextCost",
                button.transform,
                new Vector2(158f, 0f),
                new Vector2(77f, 42f));
            CreateStar(
                "PointIcon",
                costGroup,
                new Vector2(-21f, 0f),
                new Vector2(25f, 25f));
            TMP_Text cost = CreateText(
                "Value",
                costGroup,
                "1",
                new Vector2(19f, 1f),
                new Vector2(39f, 34f),
                22f,
                TextAlignmentOptions.Left,
                FontStyles.Bold);

            PerkListItemUI item = button.gameObject.AddComponent<PerkListItemUI>();
            item.Configure(
                button,
                background,
                outline,
                icon,
                name,
                level,
                dots,
                costGroup.gameObject,
                cost);
            return item;
        }

        private static PerkLevelCardUI CreateLevelCard(
            Transform parent,
            int level,
            Vector2 position,
            Vector2 size)
        {
            Image background = CreateImage(
                $"Level_{level}",
                parent,
                position,
                size,
                new Color32(45, 42, 53, 255),
                roundedSprite);
            Outline outline = AddOutline(
                background.gameObject,
                OrangeColor,
                1.8f);
            outline.enabled = level == 1;

            Image header = CreateImage(
                "Header",
                background.transform,
                new Vector2(0f, 69f),
                new Vector2(84f, 35f),
                level == 1
                    ? OrangeColor
                    : new Color32(82, 80, 88, 255),
                roundedSprite);
            AddOutline(header.gameObject, Color.black, 1f);
            TMP_Text roman = CreateText(
                "Roman",
                header.transform,
                Roman(level),
                Vector2.zero,
                new Vector2(78f, 32f),
                22f,
                TextAlignmentOptions.Center,
                FontStyles.Bold);
            roman.raycastTarget = false;

            TMP_Text value = CreateText(
                "Value",
                background.transform,
                "+15%\nСКОРОСТИ",
                new Vector2(0f, -9f),
                new Vector2(148f, 106f),
                20f,
                TextAlignmentOptions.Center,
                FontStyles.Bold);

            Image checkmark = CreateImage(
                "Purchased",
                background.transform,
                new Vector2(62f, 45f),
                new Vector2(28f, 28f),
                new Color32(100, 232, 73, 255),
                checkmarkSprite);
            checkmark.preserveAspect = true;
            checkmark.raycastTarget = false;
            checkmark.gameObject.SetActive(false);

            Image lockIcon = CreateImage(
                "Locked",
                background.transform,
                new Vector2(62f, 45f),
                new Vector2(26f, 26f),
                Color.white,
                lockSprite);
            lockIcon.preserveAspect = true;
            lockIcon.raycastTarget = false;
            lockIcon.gameObject.SetActive(level > 1);

            PerkLevelCardUI card = background.gameObject.AddComponent<
                PerkLevelCardUI>();
            card.Configure(
                background,
                outline,
                header,
                roman,
                value,
                checkmark,
                lockIcon);
            return card;
        }

        private static void BuildButtonPrefab()
        {
            EnsureFolder(ButtonPath);

            GameObject root = new GameObject(
                "PerkOpenButton",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            try
            {
                RectTransform rect = root.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.one;
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(-830f, -30f);
                rect.sizeDelta = new Vector2(150f, 150f);

                Image background = root.GetComponent<Image>();
                background.sprite = roundedSprite;
                background.type = Image.Type.Sliced;
                background.color = new Color32(28, 28, 38, 220);
                Button button = root.GetComponent<Button>();
                button.targetGraphic = background;
                button.navigation = new Navigation { mode = Navigation.Mode.None };

                CreateStar(
                    "Icon",
                    rect,
                    new Vector2(0f, 16f),
                    new Vector2(72f, 72f));
                TMP_Text label = CreateText(
                    "Label",
                    rect,
                    "ПЕРКИ",
                    new Vector2(0f, -46f),
                    new Vector2(130f, 30f),
                    18f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                label.raycastTarget = false;

                RectTransform badge = CreateImage(
                    "PointsBadge",
                    rect,
                    new Vector2(56f, 52f),
                    new Vector2(48f, 48f),
                    RedColor,
                    roundedSprite).rectTransform;
                TMP_Text badgeValue = CreateText(
                    "Value",
                    badge,
                    "1",
                    Vector2.zero,
                    new Vector2(44f, 40f),
                    23f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                badgeValue.raycastTarget = false;

                PerkWindowOpenButton openButton = root.AddComponent<
                    PerkWindowOpenButton>();
                openButton.Configure(
                    button,
                    label,
                    badge.gameObject,
                    badgeValue);

                SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
                PrefabUtility.SaveAsPrefabAsset(root, ButtonPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"Perk open button prefab created: {ButtonPath}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Button CreateButton(
            string objectName,
            Transform parent,
            Vector2 position,
            Vector2 size,
            Color color)
        {
            Image image = CreateImage(
                objectName,
                parent,
                position,
                size,
                color,
                roundedSprite);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static Image CreateImage(
            string objectName,
            Transform parent,
            Vector2 position,
            Vector2 size,
            Color color,
            Sprite sprite)
        {
            GameObject gameObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = gameObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = sprite == roundedSprite && sprite != null
                ? Image.Type.Sliced
                : Image.Type.Simple;
            return image;
        }

        private static TMP_Text CreateText(
            string objectName,
            Transform parent,
            string value,
            Vector2 position,
            Vector2 size,
            float fontSize,
            TextAlignmentOptions alignment,
            FontStyles style)
        {
            GameObject gameObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            return text;
        }

        private static RectTransform CreateRect(
            string objectName,
            Transform parent,
            Vector2 position,
            Vector2 size)
        {
            GameObject gameObject = new GameObject(
                objectName,
                typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static PerkPointIcon CreateStar(
            string objectName,
            Transform parent,
            Vector2 position,
            Vector2 size)
        {
            GameObject gameObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(PerkPointIcon));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            PerkPointIcon icon = gameObject.GetComponent<PerkPointIcon>();
            icon.color = YellowColor;
            icon.raycastTarget = false;
            AddOutline(gameObject, new Color32(154, 94, 0, 255), 1.2f);
            return icon;
        }

        private static void CreateArrow(
            string objectName,
            Transform parent,
            Vector2 position)
        {
            Image arrow = CreateImage(
                objectName,
                parent,
                position,
                new Vector2(27f, 27f),
                Color.white,
                arrowSprite);
            arrow.preserveAspect = true;
            arrow.raycastTarget = false;
        }

        private static void CreateDivider(
            string objectName,
            Transform parent,
            Vector2 position,
            Vector2 size)
        {
            Image divider = CreateImage(
                objectName,
                parent,
                position,
                size,
                BorderColor,
                null);
            divider.raycastTarget = false;
        }

        private static Outline AddOutline(
            GameObject target,
            Color color,
            float distance)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
            outline.useGraphicAlpha = true;
            return outline;
        }

        private static void SetStretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private static void EnsureFolder(string assetPath)
        {
            string folder = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
                Directory.CreateDirectory(folder);
        }

        private static string Roman(int level)
        {
            switch (level)
            {
                case 1: return "I";
                case 2: return "II";
                case 3: return "III";
                default: return "—";
            }
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            if (root == null || layer < 0)
                return;

            root.layer = layer;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                SetLayerRecursively(
                    root.transform.GetChild(i).gameObject,
                    layer);
            }
        }
    }
}
