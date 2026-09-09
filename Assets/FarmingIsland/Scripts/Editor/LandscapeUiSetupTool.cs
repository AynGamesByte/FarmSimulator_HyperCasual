using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.Editor
{
    public static class LandscapeUiSetupTool
    {
        private const string UiManagerPrefabPath =
            "Assets/FarmingIsland/Prefabs/UI/UIManager.prefab";
        private const string ContentRootName = "LandscapeContent";
        private static readonly Vector2 LandscapeReference =
            new Vector2(1920f, 1080f);

        [MenuItem("Tools/Farming Island/UI/Setup Landscape Canvas")]
        public static void SetupLandscapeCanvas()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before setting up the UI.");
                return;
            }

            ConfigureUiManagerPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureLoadedScenes();
            LogAspectValidation();
        }

        [MenuItem("Tools/Farming Island/UI/Validate Landscape Canvas")]
        public static void ValidateLandscapeCanvas()
        {
            var problems = new List<string>();
            Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>()
                .Where(canvas => canvas.gameObject.scene.IsValid())
                .Where(canvas => canvas.rootCanvas == canvas)
                .ToArray();

            foreach (Canvas canvas in canvases)
            {
                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                LandscapeCanvasAdapter adapter =
                    canvas.GetComponent<LandscapeCanvasAdapter>();

                if (!HasLandscapeSettings(scaler))
                    problems.Add($"{GetPath(canvas.transform)}: incorrect CanvasScaler");
                if (adapter == null || adapter.ContentRoot == null)
                    problems.Add($"{GetPath(canvas.transform)}: LandscapeContent is missing");
            }

            LogAspectValidation();
            if (problems.Count == 0)
                Debug.Log($"Landscape UI validation passed for {canvases.Length} loaded Canvas object(s).");
            else
                Debug.LogWarning("Landscape UI validation:\n" + string.Join("\n", problems));
        }

        private static void ConfigureUiManagerPrefab()
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(
                UiManagerPrefabPath);
            try
            {
                Canvas canvas = prefabRoot.GetComponentInChildren<Canvas>(true);
                if (canvas == null)
                    throw new MissingComponentException(
                        $"No Canvas found in {UiManagerPrefabPath}.");

                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler == null)
                    scaler = canvas.gameObject.AddComponent<CanvasScaler>();
                ConfigureScaler(scaler);

                RectTransform canvasRect = (RectTransform)canvas.transform;
                RectTransform contentRoot = canvasRect
                    .Find(ContentRootName) as RectTransform;
                if (contentRoot == null)
                {
                    var rootObject = new GameObject(
                        ContentRootName,
                        typeof(RectTransform));
                    rootObject.layer = canvas.gameObject.layer;
                    contentRoot = (RectTransform)rootObject.transform;
                    contentRoot.SetParent(canvasRect, false);
                }

                Transform[] previousChildren = new Transform[canvasRect.childCount];
                for (int i = 0; i < canvasRect.childCount; i++)
                    previousChildren[i] = canvasRect.GetChild(i);

                foreach (Transform child in previousChildren)
                {
                    if (child == contentRoot)
                        continue;
                    child.SetParent(contentRoot, false);
                }

                contentRoot.SetAsFirstSibling();
                SetReferenceLayout(contentRoot);

                LandscapeCanvasAdapter adapter =
                    canvas.GetComponent<LandscapeCanvasAdapter>();
                if (adapter == null)
                    adapter = canvas.gameObject
                        .AddComponent<LandscapeCanvasAdapter>();

                var serializedAdapter = new SerializedObject(adapter);
                serializedAdapter.FindProperty("contentRoot")
                    .objectReferenceValue = contentRoot;
                serializedAdapter.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, UiManagerPrefabPath);
                Debug.Log(
                    $"Configured {UiManagerPrefabPath}: moved " +
                    $"{contentRoot.childCount} UI root(s) under {ContentRootName}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void ConfigureLoadedScenes()
        {
            int configured = 0;
            for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
            {
                Scene scene = SceneManager.GetSceneAt(sceneIndex);
                if (!scene.isLoaded)
                    continue;

                Canvas[] canvases = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Canvas>(true))
                    .Where(canvas => canvas.rootCanvas == canvas)
                    .Where(canvas => canvas.GetComponent<LandscapeCanvasAdapter>() != null)
                    .ToArray();

                foreach (Canvas canvas in canvases)
                {
                    CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                    if (scaler == null)
                        continue;

                    Undo.RecordObject(scaler, "Configure landscape CanvasScaler");
                    ConfigureScaler(scaler);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(scaler);
                    EditorUtility.SetDirty(scaler);
                    configured++;
                }

                if (canvases.Length > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }

            Debug.Log($"Configured {configured} loaded landscape Canvas object(s).");
        }

        private static void ConfigureScaler(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = LandscapeReference;
            scaler.screenMatchMode =
                CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private static bool HasLandscapeSettings(CanvasScaler scaler)
        {
            return scaler != null
                && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
                && scaler.referenceResolution == LandscapeReference
                && scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight
                && Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f);
        }

        private static void SetReferenceLayout(RectTransform contentRoot)
        {
            contentRoot.anchorMin = new Vector2(0.5f, 0.5f);
            contentRoot.anchorMax = new Vector2(0.5f, 0.5f);
            contentRoot.pivot = new Vector2(0.5f, 0.5f);
            contentRoot.anchoredPosition = Vector2.zero;
            contentRoot.sizeDelta = new Vector2(3413.3333f, 1920f);
            contentRoot.localRotation = Quaternion.identity;
            contentRoot.localScale = Vector3.one * 0.5625f;
        }

        private static void LogAspectValidation()
        {
            Vector2Int[] resolutions =
            {
                new Vector2Int(1920, 1080),
                new Vector2Int(2340, 1080),
                new Vector2Int(2400, 1080)
            };

            foreach (Vector2Int resolution in resolutions)
            {
                float widthScale = resolution.x / LandscapeReference.x;
                float heightScale = resolution.y / LandscapeReference.y;
                float canvasScale = Mathf.Sqrt(widthScale * heightScale);
                Vector2 canvasSize = new Vector2(
                    resolution.x / canvasScale,
                    resolution.y / canvasScale);
                float contentScale =
                    canvasSize.y / LandscapeCanvasAdapter.LegacyReferenceHeight;
                float contentWidth =
                    LandscapeCanvasAdapter.LegacyReferenceHeight
                    * resolution.x / resolution.y;

                Debug.Log(
                    $"UI {resolution.x}x{resolution.y}: Canvas " +
                    $"{canvasSize.x:F1}x{canvasSize.y:F1}, legacy content " +
                    $"{contentWidth:F1}x1920, content scale {contentScale:F4}.");
            }
        }

        private static string GetPath(Transform transform)
        {
            string path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }
            return path;
        }
    }
}
