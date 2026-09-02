using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.Editor
{
    /// <summary>
    /// Creates the editable auto-sell purchase window once. Designer changes
    /// are preserved because the automatic path never overwrites the prefab.
    /// </summary>
    [InitializeOnLoad]
    public static class AutoSellPurchaseUiPrefabBuilder
    {
        private const string PrefabPath =
            "Assets/FarmingIsland/Resources/UI/AutoSellPurchaseWindow.prefab";
        private const string RoundedSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Square_Rounded.png";
        private const string CrossSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Cross.png";
        private const string CoinSpritePath =
            "Assets/FarmingIsland/Sprites/Coin.png";
        private const string FontPath = "Assets/LilitaOne_BSS SDF.asset";

        private static readonly Color OverlayColor =
            new Color(0.02f, 0.025f, 0.04f, 0.78f);
        private static readonly Color PanelColor =
            new Color32(31, 29, 39, 255);
        private static readonly Color InnerColor =
            new Color32(48, 45, 56, 255);
        private static readonly Color GreenColor =
            new Color32(52, 190, 80, 255);
        private static readonly Color RedColor =
            new Color32(190, 57, 51, 255);
        private static readonly Color GoldColor =
            new Color32(255, 185, 42, 255);

        private static Sprite roundedSprite;
        private static Sprite crossSprite;
        private static Sprite coinSprite;
        private static TMP_FontAsset font;

        static AutoSellPurchaseUiPrefabBuilder()
        {
            EditorApplication.delayCall += EnsurePrefab;
        }

        [MenuItem(
            "Tools/Farming Island/Monetization/Rebuild Auto Sell Purchase Prefab")]
        public static void RebuildPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning(
                    "Exit Play Mode before rebuilding the purchase prefab.");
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
            coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                CoinSpritePath);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        }

        private static void BuildPrefab()
        {
            EnsureFolder(PrefabPath);

            GameObject root = new GameObject(
                "AutoSellPurchaseWindow",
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
                    new Vector2(560f, 430f),
                    PanelColor,
                    roundedSprite).rectTransform;
                panel.localScale = Vector3.one * 2f;
                AddOutline(panel.gameObject, Color.black, 3f);

                TMP_Text title = CreateText(
                    "Title",
                    panel,
                    "\u0410\u0412\u0422\u041e\u041f\u0420\u041e\u0414\u0410\u0416\u0410",
                    new Vector2(-20f, 170f),
                    new Vector2(430f, 55f),
                    37f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);

                Button close = CreateButton(
                    "CloseButton",
                    panel,
                    new Vector2(235f, 170f),
                    new Vector2(62f, 62f),
                    RedColor,
                    out TMP_Text closeLabel);
                if (crossSprite != null)
                {
                    closeLabel.gameObject.SetActive(false);
                    Image cross = CreateImage(
                        "Icon",
                        close.transform,
                        Vector2.zero,
                        new Vector2(40f, 40f),
                        Color.white,
                        crossSprite);
                    cross.preserveAspect = true;
                    cross.raycastTarget = false;
                }
                else
                {
                    closeLabel.text = "X";
                    closeLabel.fontSize = 34f;
                }

                RectTransform iconPlate = CreateImage(
                    "ProductIconPlate",
                    panel,
                    new Vector2(0f, 74f),
                    new Vector2(112f, 112f),
                    InnerColor,
                    roundedSprite).rectTransform;
                Image coin = CreateImage(
                    "ProductIcon",
                    iconPlate,
                    Vector2.zero,
                    new Vector2(88f, 88f),
                    Color.white,
                    coinSprite);
                coin.preserveAspect = true;
                coin.raycastTarget = false;

                TMP_Text description = CreateText(
                    "Description",
                    panel,
                    "\u0410\u0432\u0442\u043e\u043c\u0430\u0442\u0438\u0447\u0435\u0441\u043a\u0438 \u043f\u0440\u043e\u0434\u0430\u0451\u0442 \u0443\u0440\u043e\u0436\u0430\u0439, \u043a\u043e\u0433\u0434\u0430 \u0441\u043a\u043b\u0430\u0434 \u0434\u043e\u043c\u0438\u043a\u0430 \u0437\u0430\u043f\u043e\u043b\u043d\u0435\u043d.",
                    new Vector2(0f, -12f),
                    new Vector2(475f, 65f),
                    20f,
                    TextAlignmentOptions.Center,
                    FontStyles.Normal);
                description.color = new Color(1f, 1f, 1f, 0.88f);

                TMP_Text permanent = CreateText(
                    "Permanent",
                    panel,
                    "\u0420\u0410\u0417\u0411\u041b\u041e\u041a\u0418\u0420\u0423\u0415\u0422\u0421\u042f \u041d\u0410\u0412\u0421\u0415\u0413\u0414\u0410 \u0414\u041b\u042f \u0412\u0421\u0415\u0425 \u0414\u041e\u041c\u0418\u041a\u041e\u0412",
                    new Vector2(0f, -61f),
                    new Vector2(490f, 32f),
                    16f,
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                permanent.color = GoldColor;

                TMP_Text status = CreateText(
                    "Status",
                    panel,
                    string.Empty,
                    new Vector2(0f, -102f),
                    new Vector2(480f, 42f),
                    17f,
                    TextAlignmentOptions.Center,
                    FontStyles.Normal);
                status.color = new Color(1f, 1f, 1f, 0.72f);

                Button purchase = CreateButton(
                    "PurchaseButton",
                    panel,
                    new Vector2(0f, -157f),
                    new Vector2(390f, 72f),
                    GreenColor,
                    out TMP_Text purchaseLabel);
                purchaseLabel.text = "\u041a\u0423\u041f\u0418\u0422\u042c";
                purchaseLabel.fontSize = 27f;

                AutoSellPurchaseWindow window =
                    root.AddComponent<AutoSellPurchaseWindow>();
                window.Configure(
                    title,
                    description,
                    permanent,
                    status,
                    purchase,
                    purchaseLabel,
                    close);

                SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
                root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log(
                    $"Auto-sell purchase prefab created: {PrefabPath}");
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
            AddOutline(image.gameObject, new Color(0f, 0f, 0f, 0.5f), 1f);

            label = CreateText(
                "Label",
                image.transform,
                string.Empty,
                Vector2.zero,
                size - new Vector2(18f, 12f),
                24f,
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
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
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

        private static void EnsureFolder(string assetPath)
        {
            string folder = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
                Directory.CreateDirectory(folder);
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
