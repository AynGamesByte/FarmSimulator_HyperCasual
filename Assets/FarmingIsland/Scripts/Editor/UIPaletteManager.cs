using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.EditorTools
{
    [Serializable]
    public sealed class UIPalettePattern
    {
        [HideInInspector] public string key;
        public string displayName;
        public Color targetColor = Color.white;
        [Tooltip("Existing Image colors that belong to this palette role.")]
        public List<Color> sourceColors = new List<Color>();
    }

    [Serializable]
    public sealed class UIPaletteBinding
    {
        public string prefabPath;
        public string transformPath;
        public int imageIndex;
        public string patternKey;
        public Color originalColor;
    }

    [CreateAssetMenu(
        fileName = "UIPaletteManager",
        menuName = "FarmingIsland/Editor/UI Palette Manager")]
    public sealed class UIPaletteManager : ScriptableObject
    {
        [Header("Scan Scope")]
        public List<string> prefabFolders = new List<string>
        {
            "Assets/FarmingIsland/Prefabs/UI",
            "Assets/FarmingIsland/Resources/UI"
        };

        [Tooltip("Keep the existing opacity of every Image and replace RGB only.")]
        public bool preserveAlpha = true;

        [Tooltip("Maximum per-channel difference when recognizing an existing color.")]
        [Range(0.0001f, 0.05f)]
        public float matchTolerance = 0.003f;

        [Header("Main Palette")]
        public UIPalettePattern windowSurface = new UIPalettePattern
        {
            key = WindowKey,
            displayName = "1 — Окно / основная поверхность",
            targetColor = new Color(0.13f, 0.12f, 0.16f, 1f),
            sourceColors = new List<Color>
            {
                new Color(0.13f, 0.12f, 0.16f, 1f),
                new Color(0.12156863f, 0.11372549f, 0.15294118f, 1f),
                new Color(0.09803922f, 0.11372549f, 0.15686275f, 1f)
            }
        };

        public UIPalettePattern sectionSurface = new UIPalettePattern
        {
            key = SectionKey,
            displayName = "2 — Секции / блоки окна",
            targetColor = new Color(0.2f, 0.18f, 0.23f, 1f),
            sourceColors = new List<Color>
            {
                new Color(0.2f, 0.18f, 0.23f, 1f),
                new Color(0.2f, 0.18039216f, 0.23137255f, 1f)
            }
        };

        public UIPalettePattern cellSurface = new UIPalettePattern
        {
            key = CellKey,
            displayName = "3 — Ячейки / строки / малые подложки",
            targetColor = new Color(0.16f, 0.15f, 0.2f, 1f),
            sourceColors = new List<Color>
            {
                new Color(0.16f, 0.15f, 0.2f, 1f),
                new Color(0.15686275f, 0.14509805f, 0.1882353f, 1f),
                new Color(0.16470589f, 0.14901961f, 0.19215687f, 1f),
                new Color(0.2f, 0.19f, 0.24f, 1f),
                new Color(0.26f, 0.23f, 0.29f, 1f),
                new Color(0.2901961f, 0.27058825f, 0.32156864f, 1f),
                new Color(0.3f, 0.28f, 0.33f, 1f),
                new Color(0.34f, 0.32f, 0.38f, 1f),
                new Color(0.34f, 0.34f, 0.38f, 1f)
            }
        };

        [Header("Extra Patterns (optional)")]
        [Tooltip("Add another role here if you identify an additional repeating UI color.")]
        public List<UIPalettePattern> additionalPatterns = new List<UIPalettePattern>();

        [SerializeField, HideInInspector]
        public List<UIPaletteBinding> bindings = new List<UIPaletteBinding>();

        public const string WindowKey = "window";
        public const string SectionKey = "section";
        public const string CellKey = "cell";

        public IEnumerable<UIPalettePattern> GetPatterns()
        {
            yield return windowSurface;
            yield return sectionSurface;
            yield return cellSurface;

            if (additionalPatterns == null) yield break;

            for (int i = 0; i < additionalPatterns.Count; i++)
            {
                if (additionalPatterns[i] != null)
                    yield return additionalPatterns[i];
            }
        }

        public void EnsureValidData()
        {
            windowSurface ??= new UIPalettePattern();
            sectionSurface ??= new UIPalettePattern();
            cellSurface ??= new UIPalettePattern();
            additionalPatterns ??= new List<UIPalettePattern>();
            prefabFolders ??= new List<string>();
            bindings ??= new List<UIPaletteBinding>();

            windowSurface.key = WindowKey;
            sectionSurface.key = SectionKey;
            cellSurface.key = CellKey;

            EnsureSourceColors(
                windowSurface,
                new Color32(31, 30, 40, 255));

            EnsureSourceColors(
                sectionSurface,
                new Color32(39, 38, 49, 255),
                new Color(0.115f, 0.105f, 0.15f, 1f),
                new Color32(38, 35, 47, 255));

            EnsureSourceColors(
                cellSurface,
                new Color(0.2f, 0.19f, 0.24f, 1f),
                new Color(0.26f, 0.23f, 0.29f, 1f),
                new Color(0.2901961f, 0.27058825f, 0.32156864f, 1f),
                new Color(0.3f, 0.28f, 0.33f, 1f),
                new Color(0.34f, 0.32f, 0.38f, 1f),
                new Color(0.34f, 0.34f, 0.38f, 1f),
                new Color(0.12f, 0.11f, 0.15f, 1f),
                new Color(0.1f, 0.09f, 0.13f, 1f),
                new Color32(22, 20, 28, 255),
                new Color(0.17f, 0.16f, 0.2f, 1f),
                new Color(0.22f, 0.21f, 0.24f, 1f),
                new Color(0.15f, 0.14f, 0.18f, 1f),
                new Color32(86, 81, 95, 255),
                new Color32(48, 45, 56, 255),
                new Color32(61, 57, 70, 255),
                new Color32(92, 89, 101, 255),
                new Color32(82, 80, 88, 255),
                new Color32(45, 42, 53, 255),
                new Color32(37, 35, 44, 255),
                new Color32(91, 87, 101, 255),
                new Color(0.1f, 0.1f, 0.12f, 1f),
                new Color(0.1f, 0.09f, 0.12f, 1f),
                new Color32(75, 72, 86, 255),
                new Color32(48, 45, 57, 255),
                new Color32(63, 60, 74, 255),
                new Color32(53, 51, 65, 255),
                new Color32(42, 40, 53, 255),
                new Color(0.105f, 0.095f, 0.14f, 1f),
                new Color32(42, 38, 49, 255),
                new Color32(62, 55, 73, 255),
                new Color32(46, 42, 54, 255),
                new Color32(85, 81, 96, 255),
                new Color(0.08f, 0.08f, 0.08f, 1f),
                new Color(0.05f, 0.05f, 0.05f, 1f),
                new Color32(34, 32, 42, 255),
                new Color32(43, 40, 51, 255));

            HashSet<string> usedKeys = new HashSet<string>
            {
                WindowKey,
                SectionKey,
                CellKey
            };

            for (int i = 0; i < additionalPatterns.Count; i++)
            {
                UIPalettePattern pattern = additionalPatterns[i];
                if (pattern == null) continue;

                if (string.IsNullOrWhiteSpace(pattern.key) || usedKeys.Contains(pattern.key))
                    pattern.key = "extra_" + Guid.NewGuid().ToString("N");

                usedKeys.Add(pattern.key);
                pattern.sourceColors ??= new List<Color>();
            }
        }

        private static void EnsureSourceColors(
            UIPalettePattern pattern,
            params Color[] requiredColors)
        {
            pattern.sourceColors ??= new List<Color>();
            for (int i = 0; i < requiredColors.Length; i++)
            {
                Color required = requiredColors[i];
                bool exists = pattern.sourceColors.Any(existing =>
                    Mathf.Abs(existing.r - required.r) < 0.0001f
                    && Mathf.Abs(existing.g - required.g) < 0.0001f
                    && Mathf.Abs(existing.b - required.b) < 0.0001f);
                if (!exists)
                    pattern.sourceColors.Add(required);
            }
        }

        private void OnValidate()
        {
            EnsureValidData();
        }
    }

    [CustomEditor(typeof(UIPaletteManager))]
    public sealed class UIPaletteManagerEditor : UnityEditor.Editor
    {
        private const string DefaultAssetPath =
            "Assets/FarmingIsland/Settings/UIPaletteManager.asset";

        private string lastOperation;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.HelpBox(
                "Editor-only палитра. Она меняет только цвета Image в готовых UI-префабах, " +
                "распознанные по спискам оттенков ниже; текст, иконки, кнопки действий " +
                "и layout не затрагиваются.",
                MessageType.Info);

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox(
                    "Применяйте палитру вне Play Mode, затем запустите игру заново.",
                    MessageType.Warning);
            }

            EditorGUILayout.PropertyField(
                serializedObject.FindProperty("prefabFolders"),
                new GUIContent("Папки UI-префабов"),
                true);
            EditorGUILayout.PropertyField(
                serializedObject.FindProperty("preserveAlpha"),
                new GUIContent("Сохранять исходную прозрачность"));
            EditorGUILayout.PropertyField(
                serializedObject.FindProperty("matchTolerance"),
                new GUIContent("Допуск распознавания"));

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Ключевые цвета", EditorStyles.boldLabel);
            DrawPattern(serializedObject.FindProperty("windowSurface"), "1 — Окно");
            DrawPattern(serializedObject.FindProperty("sectionSurface"), "2 — Секции");
            DrawPattern(serializedObject.FindProperty("cellSurface"), "3 — Ячейки");

            EditorGUILayout.Space(6f);
            EditorGUILayout.PropertyField(
                serializedObject.FindProperty("additionalPatterns"),
                new GUIContent("Дополнительные паттерны"),
                true);

            serializedObject.ApplyModifiedProperties();

            UIPaletteManager manager = (UIPaletteManager)target;
            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField(
                $"Сохранено привязок: {manager.bindings?.Count ?? 0}",
                EditorStyles.miniLabel);

            using (new EditorGUI.DisabledScope(
                EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Применить палитру ко всем UI-префабам", GUILayout.Height(32f)))
                    RunApply(manager);
            }

            using (new EditorGUI.DisabledScope(
                EditorApplication.isPlayingOrWillChangePlaymode))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Сканировать / обновить привязки"))
                    RunScan(manager);

                using (new EditorGUI.DisabledScope(manager.bindings == null || manager.bindings.Count == 0))
                {
                    if (GUILayout.Button("Вернуть исходные цвета"))
                        RunRestore(manager);
                }
            }

            if (!string.IsNullOrEmpty(lastOperation))
                EditorGUILayout.HelpBox(lastOperation, MessageType.None);
        }

        [MenuItem("Tools/Farming Island/UI Palette/Select Manager")]
        private static void SelectManager()
        {
            UIPaletteManager manager = AssetDatabase.LoadAssetAtPath<UIPaletteManager>(DefaultAssetPath);
            if (manager == null)
            {
                manager = CreateInstance<UIPaletteManager>();
                manager.EnsureValidData();
                AssetDatabase.CreateAsset(manager, DefaultAssetPath);
                AssetDatabase.SaveAssets();
            }

            Selection.activeObject = manager;
            EditorGUIUtility.PingObject(manager);
        }

        private static void DrawPattern(SerializedProperty pattern, string heading)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                SerializedProperty displayName = pattern.FindPropertyRelative("displayName");
                string title = string.IsNullOrWhiteSpace(displayName.stringValue)
                    ? heading
                    : displayName.stringValue;

                EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(
                    pattern.FindPropertyRelative("targetColor"),
                    new GUIContent("Новый цвет"));
                EditorGUILayout.PropertyField(
                    pattern.FindPropertyRelative("sourceColors"),
                    new GUIContent("Распознаваемые исходные цвета"),
                    true);
            }
        }

        private void RunScan(UIPaletteManager manager)
        {
            serializedObject.ApplyModifiedProperties();
            Undo.RecordObject(manager, "Scan UI palette bindings");
            UIPaletteOperationResult result = UIPalettePrefabUtility.RefreshBindings(manager);
            EditorUtility.SetDirty(manager);
            AssetDatabase.SaveAssets();
            serializedObject.Update();
            lastOperation = result.GetScanSummary();
            Debug.Log(lastOperation, manager);
        }

        private void RunApply(UIPaletteManager manager)
        {
            serializedObject.ApplyModifiedProperties();
            Undo.RecordObject(manager, "Apply UI palette");
            UIPaletteOperationResult result = UIPalettePrefabUtility.Apply(manager);
            EditorUtility.SetDirty(manager);
            AssetDatabase.SaveAssets();
            serializedObject.Update();
            lastOperation = result.GetApplySummary();
            Debug.Log(lastOperation, manager);
        }

        private void RunRestore(UIPaletteManager manager)
        {
            serializedObject.ApplyModifiedProperties();
            UIPaletteOperationResult result = UIPalettePrefabUtility.RestoreOriginalColors(manager);
            lastOperation = result.GetRestoreSummary();
            Debug.Log(lastOperation, manager);
        }
    }

    internal sealed class UIPaletteOperationResult
    {
        public int prefabCount;
        public int bindingCount;
        public int changedPrefabCount;
        public int changedImageCount;
        public readonly Dictionary<string, int> bindingsByPattern =
            new Dictionary<string, int>();

        public string GetScanSummary()
        {
            return $"Проверено префабов: {prefabCount}. Найдено привязок: {bindingCount}." +
                GetPatternSummary();
        }

        public string GetApplySummary()
        {
            return $"Палитра применена: {changedImageCount} Image в " +
                $"{changedPrefabCount} префабах. Всего привязок: {bindingCount}." +
                GetPatternSummary();
        }

        public string GetRestoreSummary()
        {
            return $"Исходные цвета восстановлены: {changedImageCount} Image в " +
                $"{changedPrefabCount} префабах.";
        }

        private string GetPatternSummary()
        {
            if (bindingsByPattern.Count == 0) return string.Empty;

            return " " + string.Join(
                "; ",
                bindingsByPattern.Select(pair => $"{pair.Key}: {pair.Value}"));
        }
    }

    internal static class UIPalettePrefabUtility
    {
        public static UIPaletteOperationResult RefreshBindings(UIPaletteManager manager)
        {
            UIPaletteOperationResult result = new UIPaletteOperationResult();
            if (manager == null) return result;

            manager.EnsureValidData();
            List<UIPalettePattern> patterns = manager.GetPatterns()
                .Where(IsUsablePattern)
                .ToList();
            Dictionary<string, UIPalettePattern> patternsByKey = patterns
                .ToDictionary(pattern => pattern.key, pattern => pattern);

            Dictionary<string, UIPaletteBinding> existingBindings = manager.bindings
                .Where(binding => binding != null
                    && !string.IsNullOrEmpty(binding.prefabPath)
                    && !string.IsNullOrEmpty(binding.patternKey))
                .GroupBy(GetBindingKey)
                .ToDictionary(group => group.Key, group => group.First());

            List<UIPaletteBinding> refreshedBindings = new List<UIPaletteBinding>();
            string[] prefabPaths = GetPrefabPaths(manager);
            result.prefabCount = prefabPaths.Length;

            for (int prefabIndex = 0; prefabIndex < prefabPaths.Length; prefabIndex++)
            {
                string prefabPath = prefabPaths[prefabIndex];
                GameObject root = null;

                try
                {
                    root = PrefabUtility.LoadPrefabContents(prefabPath);
                    Image[] images = root.GetComponentsInChildren<Image>(true);

                    for (int imageIndex = 0; imageIndex < images.Length; imageIndex++)
                    {
                        Image image = images[imageIndex];
                        string transformPath = GetTransformPath(image.transform, root.transform);
                        int componentIndex = GetImageIndex(image);
                        string bindingKey = GetBindingKey(prefabPath, transformPath, componentIndex);

                        if (existingBindings.TryGetValue(bindingKey, out UIPaletteBinding existing)
                            && patternsByKey.ContainsKey(existing.patternKey))
                        {
                            refreshedBindings.Add(existing);
                            CountBinding(result, patternsByKey[existing.patternKey]);
                            continue;
                        }

                        if (!TryMatchPattern(
                                image.color,
                                patterns,
                                manager.preserveAlpha,
                                manager.matchTolerance,
                                out UIPalettePattern pattern))
                        {
                            continue;
                        }

                        UIPaletteBinding binding = new UIPaletteBinding
                        {
                            prefabPath = prefabPath,
                            transformPath = transformPath,
                            imageIndex = componentIndex,
                            patternKey = pattern.key,
                            originalColor = image.color
                        };
                        refreshedBindings.Add(binding);
                        CountBinding(result, pattern);
                    }
                }
                finally
                {
                    if (root != null)
                        PrefabUtility.UnloadPrefabContents(root);
                }
            }

            manager.bindings = refreshedBindings;
            result.bindingCount = refreshedBindings.Count;
            return result;
        }

        public static UIPaletteOperationResult Apply(UIPaletteManager manager)
        {
            UIPaletteOperationResult result = RefreshBindings(manager);
            Dictionary<string, UIPalettePattern> patternsByKey = manager.GetPatterns()
                .Where(IsUsablePattern)
                .ToDictionary(pattern => pattern.key, pattern => pattern);

            ApplyBindings(
                manager,
                result,
                (binding, currentColor) =>
                {
                    Color target = patternsByKey[binding.patternKey].targetColor;
                    if (manager.preserveAlpha)
                        target.a = currentColor.a;
                    return target;
                });

            return result;
        }

        public static UIPaletteOperationResult RestoreOriginalColors(UIPaletteManager manager)
        {
            UIPaletteOperationResult result = new UIPaletteOperationResult
            {
                bindingCount = manager?.bindings?.Count ?? 0
            };

            if (manager == null || manager.bindings == null)
                return result;

            ApplyBindings(manager, result, (binding, _) => binding.originalColor);
            return result;
        }

        private static void ApplyBindings(
            UIPaletteManager manager,
            UIPaletteOperationResult result,
            Func<UIPaletteBinding, Color, Color> resolveColor)
        {
            if (manager.bindings == null || manager.bindings.Count == 0)
                return;

            ILookup<string, UIPaletteBinding> bindingsByPrefab = manager.bindings
                .Where(binding => binding != null && !string.IsNullOrEmpty(binding.prefabPath))
                .ToLookup(binding => binding.prefabPath);
            result.prefabCount = bindingsByPrefab.Count;

            foreach (IGrouping<string, UIPaletteBinding> prefabBindings in bindingsByPrefab)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabBindings.Key) == null)
                    continue;

                GameObject root = null;
                bool prefabChanged = false;

                try
                {
                    root = PrefabUtility.LoadPrefabContents(prefabBindings.Key);

                    foreach (UIPaletteBinding binding in prefabBindings)
                    {
                        Image image = ResolveImage(root.transform, binding);
                        if (image == null) continue;

                        Color targetColor = resolveColor(binding, image.color);
                        if (ColorsEqual(image.color, targetColor)) continue;

                        image.color = targetColor;
                        EditorUtility.SetDirty(image);
                        prefabChanged = true;
                        result.changedImageCount++;
                    }

                    if (prefabChanged)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, prefabBindings.Key);
                        result.changedPrefabCount++;
                    }
                }
                finally
                {
                    if (root != null)
                        PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
        }

        private static string[] GetPrefabPaths(UIPaletteManager manager)
        {
            string[] folders = manager.prefabFolders
                .Where(path => !string.IsNullOrWhiteSpace(path) && AssetDatabase.IsValidFolder(path))
                .Distinct()
                .ToArray();
            if (folders.Length == 0) return Array.Empty<string>();

            return AssetDatabase.FindAssets("t:Prefab", folders)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => !string.IsNullOrEmpty(path))
                .Distinct()
                .OrderBy(path => path)
                .ToArray();
        }

        private static bool TryMatchPattern(
            Color color,
            List<UIPalettePattern> patterns,
            bool ignoreAlpha,
            float tolerance,
            out UIPalettePattern matchedPattern)
        {
            matchedPattern = null;
            float bestDistance = float.MaxValue;

            for (int patternIndex = 0; patternIndex < patterns.Count; patternIndex++)
            {
                UIPalettePattern pattern = patterns[patternIndex];
                for (int colorIndex = 0; colorIndex < pattern.sourceColors.Count; colorIndex++)
                {
                    float distance = GetColorDistance(
                        color,
                        pattern.sourceColors[colorIndex],
                        ignoreAlpha);
                    if (distance > tolerance || distance >= bestDistance) continue;

                    bestDistance = distance;
                    matchedPattern = pattern;
                }
            }

            return matchedPattern != null;
        }

        private static float GetColorDistance(Color first, Color second, bool ignoreAlpha)
        {
            float distance = Mathf.Max(
                Mathf.Abs(first.r - second.r),
                Mathf.Abs(first.g - second.g),
                Mathf.Abs(first.b - second.b));

            return ignoreAlpha
                ? distance
                : Mathf.Max(distance, Mathf.Abs(first.a - second.a));
        }

        private static bool ColorsEqual(Color first, Color second)
        {
            return Mathf.Abs(first.r - second.r) < 0.0001f
                && Mathf.Abs(first.g - second.g) < 0.0001f
                && Mathf.Abs(first.b - second.b) < 0.0001f
                && Mathf.Abs(first.a - second.a) < 0.0001f;
        }

        private static bool IsUsablePattern(UIPalettePattern pattern)
        {
            return pattern != null
                && !string.IsNullOrWhiteSpace(pattern.key)
                && pattern.sourceColors != null
                && pattern.sourceColors.Count > 0;
        }

        private static void CountBinding(
            UIPaletteOperationResult result,
            UIPalettePattern pattern)
        {
            string label = string.IsNullOrWhiteSpace(pattern.displayName)
                ? pattern.key
                : pattern.displayName;
            result.bindingsByPattern.TryGetValue(label, out int count);
            result.bindingsByPattern[label] = count + 1;
        }

        private static Image ResolveImage(Transform root, UIPaletteBinding binding)
        {
            Transform target = ResolveTransform(root, binding.transformPath);
            if (target == null) return null;

            Image[] images = target.GetComponents<Image>();
            return binding.imageIndex >= 0 && binding.imageIndex < images.Length
                ? images[binding.imageIndex]
                : null;
        }

        private static Transform ResolveTransform(Transform root, string path)
        {
            if (root == null) return null;
            if (string.IsNullOrEmpty(path)) return root;

            Transform current = root;
            string[] siblingIndexes = path.Split('/');
            for (int i = 0; i < siblingIndexes.Length; i++)
            {
                if (!int.TryParse(siblingIndexes[i], out int siblingIndex)
                    || siblingIndex < 0
                    || siblingIndex >= current.childCount)
                {
                    return null;
                }

                current = current.GetChild(siblingIndex);
            }

            return current;
        }

        private static string GetTransformPath(Transform target, Transform root)
        {
            if (target == root) return string.Empty;

            Stack<int> siblingIndexes = new Stack<int>();
            Transform current = target;
            while (current != null && current != root)
            {
                siblingIndexes.Push(current.GetSiblingIndex());
                current = current.parent;
            }

            return current == root
                ? string.Join("/", siblingIndexes)
                : string.Empty;
        }

        private static int GetImageIndex(Image target)
        {
            Image[] images = target.GetComponents<Image>();
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] == target)
                    return i;
            }

            return 0;
        }

        private static string GetBindingKey(UIPaletteBinding binding)
        {
            return GetBindingKey(binding.prefabPath, binding.transformPath, binding.imageIndex);
        }

        private static string GetBindingKey(
            string prefabPath,
            string transformPath,
            int imageIndex)
        {
            return prefabPath + "|" + transformPath + "|" + imageIndex;
        }
    }
}
