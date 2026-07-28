using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.Editor
{
    [InitializeOnLoad]
    public static class GameplayUiPrefabBuilder
    {
        private const string ResourceUiFolder = "Assets/FarmingIsland/Resources/UI";
        private const string WorkbenchPrefabPath = ResourceUiFolder + "/WorkbenchWindow.prefab";
        private const string KitchenPrefabPath = ResourceUiFolder + "/KitchenWindow.prefab";
        private const string BuildSessionKey = "FarmingIsland.GameplayUiPrefabs.Built.v1";

        static GameplayUiPrefabBuilder()
        {
            EditorApplication.delayCall += EnsurePrefabs;
        }

        [MenuItem("Tools/Farming Island/Rebuild Gameplay UI Prefabs")]
        public static void RebuildPrefabs()
        {
            EnsureFolder();
            BuildWorkbenchPrefab();
            BuildKitchenPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"Gameplay UI prefabs rebuilt:\n{WorkbenchPrefabPath}\n{KitchenPrefabPath}");
        }

        private static void EnsurePrefabs()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            bool workbenchMissing = AssetDatabase.LoadAssetAtPath<GameObject>(WorkbenchPrefabPath) == null;
            bool kitchenMissing = AssetDatabase.LoadAssetAtPath<GameObject>(KitchenPrefabPath) == null;
            bool builtThisSession = SessionState.GetBool(BuildSessionKey, false);

            if (!workbenchMissing && !kitchenMissing)
                return;

            if (builtThisSession)
                return;

            SessionState.SetBool(BuildSessionKey, true);
            RebuildPrefabs();
        }

        private static void BuildWorkbenchPrefab()
        {
            GameObject root = CreateWindowRoot("WorkbenchWindow");
            WorkbenchWindow window = root.AddComponent<WorkbenchWindow>();
            window.RebuildEditorLayout();

            SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, WorkbenchPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildKitchenPrefab()
        {
            GameObject root = CreateWindowRoot("KitchenWindow");
            KitchenWindow window = root.AddComponent<KitchenWindow>();
            window.RebuildEditorLayout();

            SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, KitchenPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static GameObject CreateWindowRoot(string name)
        {
            return new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
        }

        private static void EnsureFolder()
        {
            string absoluteFolder = Path.Combine(
                Application.dataPath,
                "FarmingIsland",
                "Resources",
                "UI");

            if (!Directory.Exists(absoluteFolder))
                Directory.CreateDirectory(absoluteFolder);
        }

        private static void SetLayerRecursively(GameObject gameObject, int layer)
        {
            if (gameObject == null || layer < 0) return;

            gameObject.layer = layer;
            for (int i = 0; i < gameObject.transform.childCount; i++)
                SetLayerRecursively(gameObject.transform.GetChild(i).gameObject, layer);
        }
    }
}
