#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CryingSnow.FarmingIsland.Editor
{
    public static class DiscoveryFeedbackContentBuilder
    {
        public const string PrefabPath = "Assets/FarmingIsland/Resources/UI/ResourceDiscoveryToast.prefab";
        private const string TextMaterialPath = "Assets/FarmingIsland/Materials/ResourceDiscoveryText.mat";

        [MenuItem("Tools/Farming Island/Create Resource Discovery Feedback")]
        public static void Create()
        {
            AuditIcons();
            AddConstructionTransition();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;

            var localization = Object.FindFirstObjectByType<LocalizationManager>(FindObjectsInactive.Include);
            var font = localization != null
                ? new SerializedObject(localization).FindProperty("russianTmpFont").objectReferenceValue as TMP_FontAsset
                : TMP_Settings.defaultFontAsset;
            if (font == null) font = TMP_Settings.defaultFontAsset;
            var textMaterial = new Material(font.material) { name = "ResourceDiscoveryText" };
            textMaterial.SetColor("_OutlineColor", new Color(0.045f, 0.055f, 0.075f, 1f));
            textMaterial.SetFloat("_OutlineWidth", 0.17f);
            textMaterial.SetFloat("_FaceDilate", 0f);
            AssetDatabase.CreateAsset(textMaterial, TextMaterialPath);

            var root = new GameObject("ResourceDiscoveryToast", typeof(RectTransform));
            try
            {
                var rect = (RectTransform)root.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(660f, 440f);
                rect.anchoredPosition = new Vector2(0f, -150f);
                var canvas = root.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 200;
                var toast = root.AddComponent<ResourceDiscoveryToast>();
                var appearance = root.AddComponent<ScaleVisibility>();
                var body = Rect(root.transform, "Content (animated)", Vector2.zero, Vector2.zero);
                body.anchorMin = Vector2.zero;
                body.anchorMax = Vector2.one;
                body.offsetMin = body.offsetMax = Vector2.zero;
                var group = body.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;

                var fx = Rect(body, "Rotating pulse", new Vector2(340f, 340f), new Vector2(0f, -205f));
                var glow = fx.gameObject.AddComponent<Image>();
                glow.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/TEXTURES/UI_FX/Particle/Texture/fx_rotate_line_small.png");
                glow.color = new Color(1f, 0.82f, 0.3f, 0.55f);
                glow.preserveAspect = true;
                glow.raycastTarget = false;
                var spin = fx.gameObject.AddComponent<UIFxSpinPulse>();
                var spinData = new SerializedObject(spin);
                spinData.FindProperty("rotateRoot").objectReferenceValue = fx;
                spinData.FindProperty("scaleRoot").objectReferenceValue = fx;
                spinData.FindProperty("rotationSpeed").floatValue = 28f;
                spinData.FindProperty("pulseAmplitude").floatValue = 0.08f;
                spinData.FindProperty("useUnscaledTime").boolValue = false;
                spinData.ApplyModifiedPropertiesWithoutUndo();

                var icon = Rect(body, "Resource icon", new Vector2(230f, 230f), new Vector2(0f, -205f)).gameObject.AddComponent<Image>();
                icon.sprite = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/FarmingIsland/Resources/Items/Stone.asset").Icon;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var title = Label(body, "Title", "\u0418\u0437\u0443\u0447\u0435\u043d\u043e", new Vector2(0f, -48f), 84f, new Color(1f, 0.76f, 0.22f), font, textMaterial);
                var itemName = Label(body, "Resource name", "\u041a\u0430\u043c\u0435\u043d\u044c", new Vector2(0f, -360f), 76f, Color.white, font, textMaterial);
                var transition = new SerializedObject(appearance);
                transition.FindProperty("target").objectReferenceValue = body;
                transition.FindProperty("canvasGroup").objectReferenceValue = group;
                transition.FindProperty("useUnscaledTime").boolValue = false;
                transition.ApplyModifiedPropertiesWithoutUndo();
                var data = new SerializedObject(toast);
                data.FindProperty("appearance").objectReferenceValue = appearance;
                data.FindProperty("itemIcon").objectReferenceValue = icon;
                data.FindProperty("title").objectReferenceValue = title;
                data.FindProperty("itemName").objectReferenceValue = itemName;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssetIfDirty(textMaterial);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 position)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private static TMP_Text Label(Transform parent, string name, string value, Vector2 position, float size, Color color, TMP_FontAsset font, Material material)
        {
            var text = Rect(parent, name, new Vector2(630f, 120f), position).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSharedMaterial = material;
            text.text = value;
            text.fontStyle = FontStyles.Normal;
            text.color = color;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = 48f;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private static void AddConstructionTransition()
        {
            string path = ConstructionMarkerContentBuilder.PrefabPath;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var marker = new SerializedObject(root.GetComponent<ConstructionSiteMarker>());
                var visuals = marker.FindProperty("visualRoot").objectReferenceValue as GameObject;
                var transition = root.GetComponent<ScaleVisibility>();
                if (transition == null) transition = root.AddComponent<ScaleVisibility>();
                var data = new SerializedObject(transition);
                data.FindProperty("target").objectReferenceValue = visuals.transform;
                data.ApplyModifiedPropertiesWithoutUndo();
                marker.FindProperty("appearance").objectReferenceValue = transition;
                marker.ApplyModifiedPropertiesWithoutUndo();
                foreach (var particles in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = particles.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static void AuditIcons()
        {
            var report = new StringBuilder();
            var items = AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/FarmingIsland/Resources/Items" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            int missing = 0;
            foreach (var item in items)
            {
                string path = item.Icon != null ? AssetDatabase.GetAssetPath(item.Icon) : "MISSING";
                if (item.Icon == null) missing++;
                report.AppendLine(item.ItemId + "\t" + path);
            }
            report.Insert(0, $"Items: {items.Length}; valid icons: {items.Length-missing}; missing: {missing}\n");
            File.WriteAllText("Temp/resource-discovery-icons.txt", report.ToString());
            if (missing > 0) Debug.LogWarning($"Resource icon audit: {missing} missing icons. See Temp/resource-discovery-icons.txt.");
        }
    }
}
#endif
