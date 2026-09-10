using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.Editor
{
    /// <summary>
    /// Creates an editable shop prefab once. Automatic initialization never
    /// overwrites designer changes; the explicit rebuild menu does.
    /// </summary>
    [InitializeOnLoad]
    public static class SpecialGoodsShopPrefabBuilder
    {
        private const string PrefabPath =
            "Assets/FarmingIsland/Resources/UI/SpecialGoodsShopWindow.prefab";
        private const string RoundedSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Square_Rounded.png";
        private const string CrossSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Cross.png";
        private const string DiamondSpritePath =
            "Assets/TEXTURES/VFX_Diamond.png";
        private const string FontPath =
            "Assets/LilitaOne_BSS SDF.asset";

        private static readonly Color OverlayColor =
            new Color(0.02f, 0.025f, 0.04f, 0.78f);
        private static readonly Color PanelColor =
            new Color32(31, 29, 39, 255);
        private static readonly Color InnerColor =
            new Color32(48, 45, 56, 255);
        private static readonly Color RedColor =
            new Color32(190, 57, 51, 255);
        private static readonly Color BlueColor =
            new Color32(43, 173, 235, 255);
        private static readonly Color GreenColor =
            new Color32(63, 201, 60, 255);

        private static Sprite roundedSprite;
        private static Sprite crossSprite;
        private static Sprite diamondSprite;
        private static TMP_FontAsset font;

        static SpecialGoodsShopPrefabBuilder()
        {
            EditorApplication.delayCall += EnsurePrefab;
        }

        [MenuItem(
            "Tools/Farming Island/Monetization/Rebuild Special Goods Shop Prefab")]
        public static void RebuildPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning(
                    "Exit Play Mode before rebuilding the special goods shop prefab.");
                return;
            }

            LoadAssets();
            BuildPrefab();
        }

        private static void EnsurePrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode
                || AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)
                != null)
            {
                return;
            }

            LoadAssets();
            BuildPrefab();
        }

        private static void LoadAssets()
        {
            roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                RoundedSpritePath);
            crossSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                CrossSpritePath);
            diamondSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                DiamondSpritePath);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        }

        private static void BuildPrefab()
        {
            EnsureFolder(PrefabPath);

            GameObject root = new GameObject(
                "SpecialGoodsShopWindow",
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

                RectTransform panel = CreateImage(
                    "Panel",
                    rootRect,
                    Vector2.zero,
                    new Vector2(880f, 600f),
                    PanelColor,
                    roundedSprite).rectTransform;
                panel.localScale = Vector3.one * 2f;
                AddOutline(panel.gameObject, Color.black, 3f);

                TMP_Text title = CreateText(
                    "Title",
                    panel,
                    "ОСОБЫЕ ТОВАРЫ",
                    new Vector2(-205f, 254f),
                    new Vector2(440f, 60f),
                    39f,
                    TextAlignmentOptions.MidlineLeft,
                    FontStyles.Bold);

                TMP_Text subtitle = CreateText(
                    "Subtitle",
                    panel,
                    "Покупки сразу попад\u0430\u044e\u0442 \u0432 \u0438\u043d\u0432\u0435\u043d\u0442\u0430\u0440\u044c",
                    new Vector2(-108f, 211f),
                    new Vector2(620f, 34f),
                    19f,
                    TextAlignmentOptions.MidlineLeft,
                    FontStyles.Normal);
                subtitle.color = new Color(1f, 1f, 1f, 0.78f);

                RectTransform diamondBadge = CreateImage(
                    "DiamondBalance",
                    panel,
                    new Vector2(286f, 252f),
                    new Vector2(132f, 54f),
                    InnerColor,
                    roundedSprite).rectTransform;
                Image balanceIcon = CreateImage(
                    "Icon",
                    diamondBadge,
                    new Vector2(-38f, 0f),
                    new Vector2(40f, 40f),
                    Color.white,
                    diamondSprite);
                balanceIcon.preserveAspect = true;
                balanceIcon.raycastTarget = false;
                TMP_Text diamondBalance = CreateText(
                    "Amount",
                    diamondBadge,
                    "0",
                    new Vector2(24f, 0f),
                    new Vector2(72f, 42f),
                    28f,
                    TextAlignmentOptions.MidlineLeft,
                    FontStyles.Bold);

                Button close = CreateButton(
                    "CloseButton",
                    panel,
                    new Vector2(398f, 252f),
                    new Vector2(64f, 64f),
                    RedColor,
                    out TMP_Text closeLabel);
                if (crossSprite != null)
                {
                    closeLabel.gameObject.SetActive(false);
                    Image cross = CreateImage(
                        "Icon",
                        close.transform,
                        Vector2.zero,
                        new Vector2(42f, 42f),
                        Color.white,
                        crossSprite);
                    cross.preserveAspect = true;
                    cross.raycastTarget = false;
                }
                else
                {
                    closeLabel.text = "X";
                    closeLabel.fontSize = 35f;
                }

                RectTransform scrollRoot = CreateImage(
                    "OffersScroll",
                    panel,
                    new Vector2(0f, -7f),
                    new Vector2(830f, 405f),
                    new Color(0f, 0f, 0f, 0.13f),
                    roundedSprite).rectTransform;

                ScrollRect scroll = scrollRoot.gameObject
                    .AddComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.inertia = true;
                scroll.scrollSensitivity = 45f;

                RectTransform viewport = CreateRect(
                    "Viewport",
                    scrollRoot);
                SetStretchWithPadding(viewport, 8f);
                viewport.gameObject.AddComponent<RectMask2D>();

                RectTransform content = CreateRect(
                    "Content",
                    viewport);
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = Vector2.zero;

                GridLayoutGroup grid = content.gameObject
                    .AddComponent<GridLayoutGroup>();
                grid.padding = new RectOffset(14, 14, 10, 10);
                grid.cellSize = new Vector2(250f, 365f);
                grid.spacing = new Vector2(18f, 18f);
                grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
                grid.startAxis = GridLayoutGroup.Axis.Horizontal;
                grid.childAlignment = TextAnchor.UpperCenter;
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 3;

                ContentSizeFitter fitter = content.gameObject
                    .AddComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                scroll.viewport = viewport;
                scroll.content = content;

                SpecialGoodsOfferCard offerTemplate = CreateOfferTemplate(
                    content);

                TMP_Text status = CreateText(
                    "Status",
                    panel,
                    "Выберите оплату алмазами или реальными деньгами",
                    new Vector2(0f, -270f),
                    new Vector2(800f, 34f),
                    18f,
                    TextAlignmentOptions.Center,
                    FontStyles.Normal);
                status.color = new Color(1f, 1f, 1f, 0.72f);

                SpecialGoodsShopWindow window =
                    root.AddComponent<SpecialGoodsShopWindow>();
                window.Configure(
                    title,
                    subtitle,
                    diamondBalance,
                    close,
                    content,
                    offerTemplate,
                    status);

                SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
                root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"Special goods shop prefab created: {PrefabPath}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static SpecialGoodsOfferCard CreateOfferTemplate(
            RectTransform parent)
        {
            Image background = CreateImage(
                "OfferTemplate",
                parent,
                Vector2.zero,
                new Vector2(250f, 365f),
                new Color32(57, 104, 190, 255),
                roundedSprite);
            AddOutline(
                background.gameObject,
                new Color(0f, 0f, 0f, 0.65f),
                2f);

            RectTransform root = background.rectTransform;
            TMP_Text name = CreateText(
                "Name",
                root,
                "Название",
                new Vector2(0f, 151f),
                new Vector2(220f, 45f),
                25f,
                TextAlignmentOptions.Center,
                FontStyles.Bold);
            name.enableAutoSizing = true;
            name.fontSizeMin = 17f;
            name.fontSizeMax = 25f;

            RectTransform iconPlate = CreateImage(
                "IconPlate",
                root,
                new Vector2(0f, 64f),
                new Vector2(168f, 145f),
                new Color(0.08f, 0.075f, 0.10f, 0.42f),
                roundedSprite).rectTransform;
            Image itemIcon = CreateImage(
                "ItemIcon",
                iconPlate,
                Vector2.zero,
                new Vector2(132f, 122f),
                Color.white,
                null);
            itemIcon.preserveAspect = true;
            itemIcon.raycastTarget = false;

            TMP_Text amount = CreateText(
                "Amount",
                iconPlate,
                "x1",
                new Vector2(-61f, -52f),
                new Vector2(62f, 40f),
                27f,
                TextAlignmentOptions.Center,
                FontStyles.Bold);

            TMP_Text owned = CreateText(
                "Owned",
                root,
                "В инвентаре: 0",
                new Vector2(0f, -30f),
                new Vector2(220f, 28f),
                17f,
                TextAlignmentOptions.Center,
                FontStyles.Normal);
            owned.color = new Color(1f, 1f, 1f, 0.82f);

            Button diamondButton = CreateButton(
                "DiamondButton",
                root,
                new Vector2(0f, -86f),
                new Vector2(218f, 54f),
                GreenColor,
                out TMP_Text diamondPrice);
            diamondPrice.text = "25";
            diamondPrice.fontSize = 24f;
            diamondPrice.rectTransform.anchoredPosition =
                new Vector2(24f, 0f);
            diamondPrice.rectTransform.sizeDelta =
                new Vector2(130f, 44f);
            Image diamond = CreateImage(
                "DiamondIcon",
                diamondButton.transform,
                new Vector2(-61f, 0f),
                new Vector2(36f, 36f),
                Color.white,
                diamondSprite);
            diamond.preserveAspect = true;
            diamond.raycastTarget = false;

            Button realMoneyButton = CreateButton(
                "RealMoneyButton",
                root,
                new Vector2(0f, -147f),
                new Vector2(218f, 54f),
                BlueColor,
                out TMP_Text realMoneyPrice);
            realMoneyPrice.text = "39 RUB";
            realMoneyPrice.fontSize = 23f;

            SpecialGoodsOfferCard card =
                background.gameObject.AddComponent<SpecialGoodsOfferCard>();
            card.Configure(
                background,
                itemIcon,
                name,
                amount,
                owned,
                diamondButton,
                diamondPrice,
                realMoneyButton,
                realMoneyPrice);
            return card;
        }

        private static Button CreateButton(
            string objectName,
            Transform parent,
            Vector2 position,
            Vector2 size,
            Color color,
            out TMP_Text label)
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
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.None
            };
            AddOutline(
                image.gameObject,
                new Color(0f, 0f, 0f, 0.55f),
                1f);

            label = CreateText(
                "Label",
                image.transform,
                string.Empty,
                Vector2.zero,
                size - new Vector2(14f, 10f),
                23f,
                TextAlignmentOptions.Center,
                FontStyles.Bold);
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
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = gameObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = sprite != null && sprite == roundedSprite
                ? Image.Type.Sliced
                : Image.Type.Simple;
            return image;
        }

        private static RectTransform CreateRect(
            string objectName,
            Transform parent)
        {
            GameObject gameObject = new GameObject(
                objectName,
                typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
            return rect;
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
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            TextMeshProUGUI text = gameObject
                .GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            text.outlineWidth = 0.1f;
            text.outlineColor = new Color(0f, 0f, 0f, 0.65f);
            return text;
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

        private static void SetStretchWithPadding(
            RectTransform rect,
            float padding)
        {
            SetStretch(rect);
            rect.offsetMin = Vector2.one * padding;
            rect.offsetMax = -Vector2.one * padding;
        }

        private static void EnsureFolder(string assetPath)
        {
            string folder = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(folder)
                && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
        }

        private static void SetLayerRecursively(
            GameObject root,
            int layer)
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
