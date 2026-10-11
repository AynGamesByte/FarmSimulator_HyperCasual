using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.Editor
{
    /// <summary>
    /// Creates an editable shop prefab through an explicit authoring command.
    /// </summary>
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
                    new Vector2(1000f, 720f),
                    PanelColor,
                    roundedSprite).rectTransform;
                panel.localScale = Vector3.one * (1920f * 0.8f / 720f);
                AddOutline(panel.gameObject, Color.black, 3f);

                TMP_Text title = CreateText(
                    "Title",
                    panel,
                    "ОСОБЫЕ ТОВАРЫ",
                    new Vector2(-160f, 314f),
                    new Vector2(630f, 60f),
                    43f,
                    TextAlignmentOptions.MidlineLeft,
                    FontStyles.Bold);

                TMP_Text subtitle = CreateText(
                    "Subtitle",
                    panel,
                    "Ресурсы, улучшения и особые инструменты",
                    new Vector2(0f, 269f),
                    new Vector2(950f, 38f),
                    22f,
                    TextAlignmentOptions.MidlineLeft,
                    FontStyles.Normal);
                subtitle.color = new Color(1f, 1f, 1f, 0.78f);
                subtitle.enableAutoSizing = true;
                subtitle.fontSizeMin = 20f;
                subtitle.fontSizeMax = 22f;
                subtitle.textWrappingMode = TextWrappingModes.NoWrap;

                RectTransform diamondBadge = CreateImage(
                    "DiamondBalance",
                    panel,
                    new Vector2(350f, 312f),
                    new Vector2(140f, 54f),
                    InnerColor,
                    roundedSprite).rectTransform;
                Image balanceIcon = CreateImage(
                    "Icon",
                    diamondBadge,
                    new Vector2(-40f, 0f),
                    new Vector2(44f, 44f),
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
                    30f,
                    TextAlignmentOptions.MidlineLeft,
                    FontStyles.Bold);

                Button close = CreateButton(
                    "CloseButton",
                    panel,
                    new Vector2(458f, 312f),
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
                    new Vector2(0f, -32.5f),
                    new Vector2(950f, 555f),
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
                grid.cellSize = new Vector2(290f, 250f);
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

                Image scrollbarTrack = CreateImage(
                    "Scrollbar",
                    scrollRoot,
                    new Vector2(462f, 0f),
                    new Vector2(12f, 525f),
                    new Color(0.4245f, 0.3821f, 0.5094f, 1f),
                    roundedSprite);
                Scrollbar verticalScrollbar = scrollbarTrack.gameObject
                    .AddComponent<Scrollbar>();
                verticalScrollbar.direction = Scrollbar.Direction.BottomToTop;
                RectTransform slidingArea = CreateRect(
                    "SlidingArea",
                    scrollbarTrack.rectTransform);
                SetStretchWithPadding(slidingArea, 2f);
                Image scrollbarHandle = CreateImage(
                    "Handle",
                    slidingArea,
                    Vector2.zero,
                    Vector2.zero,
                    new Color(0.9451f, 0.5608f, 0.098f, 1f),
                    roundedSprite);
                SetStretch(scrollbarHandle.rectTransform);
                verticalScrollbar.targetGraphic = scrollbarHandle;
                verticalScrollbar.handleRect = scrollbarHandle.rectTransform;
                scroll.verticalScrollbar = verticalScrollbar;

                SpecialGoodsOfferCard offerTemplate = CreateOfferTemplate(
                    content);

                TMP_Text status = CreateText(
                    "Status",
                    panel,
                    "Выберите оплату алмазами или реальными деньгами",
                    new Vector2(0f, -338f),
                    new Vector2(930f, 34f),
                    20f,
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

        public static void ConfigureConstructionOfferCard(BuildingBuildWindow window)
        {
            LoadAssets();
            Transform panel = window.transform.Find("Panel");
            if (panel == null)
                throw new System.InvalidOperationException("Construction panel is missing.");

            Transform existing = panel.Find("ConstructionOfferReveal/ConstructionOffer")
                ?? panel.Find("ConstructionOffer");
            SpecialGoodsOfferCard card;
            SpecialGoodsShopWindow purchaseSource;
            if (existing == null)
            {
                Image preview = panel.Find("PreviewCard")?.GetComponent<Image>();
                Image background = CreateImage(
                    "ConstructionOffer", panel, new Vector2(130f, 50f),
                    new Vector2(216f, 260f),
                    preview != null ? preview.color : InnerColor, roundedSprite);
                RectTransform rect = background.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);

                GameObject toast = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/FarmingIsland/Resources/UI/ResourceDiscoveryToast.prefab");
                UIFxSpinPulse pulseTemplate = toast != null
                    ? toast.GetComponentInChildren<UIFxSpinPulse>(true) : null;
                if (pulseTemplate != null)
                {
                    GameObject pulse = Object.Instantiate(pulseTemplate.gameObject, rect, false);
                    pulse.name = "Rotating pulse";
                    RectTransform pulseRect = (RectTransform)pulse.transform;
                    pulseRect.anchorMin = pulseRect.anchorMax = new Vector2(0.5f, 0.5f);
                    pulseRect.anchoredPosition = new Vector2(0f, 22f);
                    pulseRect.sizeDelta = new Vector2(178f, 178f);
                    pulse.GetComponent<Image>().raycastTarget = false;
                    SerializedObject pulseData = new SerializedObject(pulse.GetComponent<UIFxSpinPulse>());
                    pulseData.FindProperty("useUnscaledTime").boolValue = true;
                    pulseData.ApplyModifiedPropertiesWithoutUndo();
                }

                Image icon = CreateImage(
                    "ItemIcon", rect, new Vector2(0f, 22f),
                    new Vector2(144f, 144f), Color.white, null);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                TMP_Text amount = CreateText(
                    "Amount", rect, "x1", new Vector2(70f, 92f),
                    new Vector2(60f, 32f), 23f, TextAlignmentOptions.Center, FontStyles.Bold);

                Button diamondButton = CreateButton(
                    "DiamondButton", rect, new Vector2(0f, -88f),
                    new Vector2(192f, 54f), GreenColor, out TMP_Text diamondPrice);
                Image currency = CreateImage(
                    "DiamondIcon", diamondButton.transform, new Vector2(-59f, 0f),
                    new Vector2(30f, 30f), Color.white, diamondSprite);
                currency.preserveAspect = true;
                currency.raycastTarget = false;
                diamondPrice.rectTransform.anchoredPosition = new Vector2(18f, 0f);
                diamondPrice.rectTransform.sizeDelta = new Vector2(112f, 42f);
                Button moneyButton = CreateButton(
                    "RealMoneyButton", rect, new Vector2(0f, -88f),
                    new Vector2(192f, 54f), BlueColor, out TMP_Text moneyPrice);
                foreach (TMP_Text price in new[] { diamondPrice, moneyPrice })
                {
                    price.fontSize = 26f;
                    price.enableAutoSizing = true;
                    price.fontSizeMin = 16f;
                    price.fontSizeMax = 26f;
                    price.textWrappingMode = TextWrappingModes.NoWrap;
                }

                card = rect.gameObject.AddComponent<SpecialGoodsOfferCard>();
                card.Configure(background, icon, null, amount, null,
                    diamondButton, diamondPrice, moneyButton, moneyPrice);
                purchaseSource = rect.gameObject.AddComponent<SpecialGoodsShopWindow>();
                SetLayerRecursively(rect.gameObject, window.gameObject.layer);
                rect.gameObject.SetActive(false);
            }
            else
            {
                card = existing.GetComponent<SpecialGoodsOfferCard>();
                purchaseSource = existing.GetComponent<SpecialGoodsShopWindow>();
            }

            RectTransform reveal = panel.Find("ConstructionOfferReveal") as RectTransform;
            if (reveal == null)
            {
                GameObject revealRoot = new GameObject(
                    "ConstructionOfferReveal", typeof(RectTransform), typeof(RectMask2D));
                reveal = (RectTransform)revealRoot.transform;
                reveal.SetParent(panel, false);
                reveal.gameObject.layer = window.gameObject.layer;
                reveal.anchorMin = reveal.anchorMax = new Vector2(1f, 0.5f);
                reveal.pivot = new Vector2(0f, 0.5f);
                RectTransform cardRect = (RectTransform)card.transform;
                reveal.anchoredPosition = new Vector2(0f, cardRect.anchoredPosition.y);
                reveal.sizeDelta = new Vector2(
                    cardRect.anchoredPosition.x + cardRect.rect.width * (1f - cardRect.pivot.x),
                    cardRect.rect.height);
                Vector2 cardPosition = cardRect.anchoredPosition;
                cardRect.SetParent(reveal, false);
                cardRect.anchorMin = cardRect.anchorMax = new Vector2(0f, 0.5f);
                cardRect.anchoredPosition = new Vector2(cardPosition.x, 0f);
            }

            SerializedObject cardData = new SerializedObject(card);
            SerializedProperty authoredLayout = cardData.FindProperty("useAuthoredPaymentLayout");
            if (authoredLayout != null)
            {
                authoredLayout.boolValue = true;
                cardData.ApplyModifiedPropertiesWithoutUndo();
            }
            SerializedObject windowData = new SerializedObject(window);
            SetConstructionReference(windowData, "constructionOffers",
                AssetDatabase.LoadAssetAtPath<SpecialGoodsCatalog>(
                    "Assets/FarmingIsland/Resources/Data/SpecialGoodsCatalog.asset"));
            SetConstructionReference(windowData, "constructionOfferCard", card);
            SetConstructionReference(windowData, "constructionPurchaseSource", purchaseSource);
            windowData.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetConstructionReference(
            SerializedObject target, string field, Object value)
        {
            SerializedProperty property = target.FindProperty(field);
            if (property != null)
                property.objectReferenceValue = value;
        }

        private static SpecialGoodsOfferCard CreateOfferTemplate(
            RectTransform parent)
        {
            Image background = CreateImage(
                "OfferTemplate",
                parent,
                Vector2.zero,
                new Vector2(290f, 250f),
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
                new Vector2(0f, 96f),
                new Vector2(260f, 52f),
                26f,
                TextAlignmentOptions.Center,
                FontStyles.Bold);
            name.enableAutoSizing = true;
            name.fontSizeMin = 21f;
            name.fontSizeMax = 26f;

            RectTransform iconPlate = CreateImage(
                "IconPlate",
                root,
                new Vector2(0f, 16f),
                new Vector2(254f, 106f),
                new Color(0.08f, 0.075f, 0.10f, 0.42f),
                roundedSprite).rectTransform;
            Image itemIcon = CreateImage(
                "ItemIcon",
                iconPlate,
                Vector2.zero,
                new Vector2(194f, 102f),
                Color.white,
                null);
            itemIcon.preserveAspect = true;
            itemIcon.raycastTarget = false;

            TMP_Text amount = CreateText(
                "Amount",
                iconPlate,
                "x1",
                new Vector2(-89f, -34f),
                new Vector2(58f, 30f),
                23f,
                TextAlignmentOptions.Center,
                FontStyles.Bold);

            TMP_Text owned = CreateText(
                "Owned",
                root,
                "В инвентаре: 0",
                new Vector2(0f, -57f),
                new Vector2(260f, 38f),
                20f,
                TextAlignmentOptions.Center,
                FontStyles.Normal);
            owned.color = new Color(1f, 1f, 1f, 0.82f);
            owned.enableAutoSizing = true;
            owned.fontSizeMin = 17f;
            owned.fontSizeMax = 20f;

            Button diamondButton = CreateButton(
                "DiamondButton",
                root,
                new Vector2(0f, -99f),
                new Vector2(258f, 44f),
                GreenColor,
                out TMP_Text diamondPrice);
            diamondPrice.text = "25";
            diamondPrice.fontSize = 24f;
            diamondPrice.rectTransform.anchoredPosition =
                new Vector2(24f, 0f);
            diamondPrice.rectTransform.sizeDelta =
                new Vector2(160f, 38f);
            Image diamond = CreateImage(
                "DiamondIcon",
                diamondButton.transform,
                new Vector2(-78f, 0f),
                new Vector2(34f, 34f),
                Color.white,
                diamondSprite);
            diamond.preserveAspect = true;
            diamond.raycastTarget = false;

            Button realMoneyButton = CreateButton(
                "RealMoneyButton",
                root,
                new Vector2(0f, -99f),
                new Vector2(258f, 44f),
                BlueColor,
                out TMP_Text realMoneyPrice);
            realMoneyPrice.text = "39 RUB";
            realMoneyPrice.fontSize = 23f;
            realMoneyPrice.enableAutoSizing = true;
            realMoneyPrice.fontSizeMin = 16f;
            realMoneyPrice.fontSizeMax = 23f;

            Image purchasedOverlay = CreateImage(
                "PurchasedOverlay",
                root,
                Vector2.zero,
                Vector2.zero,
                new Color(0.025f, 0.025f, 0.045f, 0.48f),
                roundedSprite);
            SetStretch(purchasedOverlay.rectTransform);
            purchasedOverlay.raycastTarget = false;
            TMP_Text purchasedText = CreateText(
                "PurchasedText",
                purchasedOverlay.transform,
                "Приобретено",
                new Vector2(0f, 14f),
                new Vector2(268f, 48f),
                30f,
                TextAlignmentOptions.Center,
                FontStyles.Bold);
            purchasedText.enableAutoSizing = true;
            purchasedText.fontSizeMin = 24f;
            purchasedText.fontSizeMax = 30f;
            purchasedOverlay.gameObject.SetActive(false);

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
                realMoneyPrice,
                purchasedOverlay.gameObject,
                purchasedText);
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
            return null;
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
