using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.Editor
{
    /// <summary>
    /// Creates the rewarded-ad choice window once. After that the prefab is
    /// intentionally left untouched, so UI adjustments made by a designer are
    /// retained. Use the explicit menu action only to regenerate the base UI.
    /// </summary>
    [InitializeOnLoad]
    public static class RewardedRewardChoicePrefabBuilder
    {
        private const string PrefabPath =
            "Assets/FarmingIsland/Resources/UI/RewardedRewardChoiceWindow.prefab";
        private const string RoundedSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Square_Rounded.png";
        private const string VideoAdSpritePath =
            "Assets/TEXTURES/Icon_ImageIcon_Ad_00_l.png";
        private const string CloseSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Cross.png";

        static RewardedRewardChoicePrefabBuilder()
        {
            EditorApplication.delayCall += EnsurePrefab;
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        }

        [MenuItem("Tools/Farming Island/Rebuild Rewarded Reward Choice Prefab")]
        public static void RebuildPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning(
                    "Exit Play Mode before rebuilding the reward choice prefab.");
                return;
            }

            BuildPrefab();
        }

        private static void HandlePlayModeChanged(
            PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EnsurePrefab();
        }

        private static void EnsurePrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath);
            if (prefab == null)
                BuildPrefab();
        }

        private static void BuildPrefab()
        {
            EnsureFolder();

            GameObject root = new GameObject(
                "RewardedRewardChoiceWindow",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            try
            {
                RewardedRewardChoiceWindow window = root.AddComponent<
                    RewardedRewardChoiceWindow>();
                window.SetStyleSprites(
                    AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath),
                    AssetDatabase.LoadAssetAtPath<Sprite>(VideoAdSpritePath),
                    AssetDatabase.LoadAssetAtPath<Sprite>(CloseSpritePath));
                window.RebuildEditorLayout();

                SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
                root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log($"Rewarded reward choice prefab created: {PrefabPath}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void EnsureFolder()
        {
            string folder = Path.GetDirectoryName(PrefabPath);
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            if (root == null || layer < 0)
                return;

            root.layer = layer;
            for (int i = 0; i < root.transform.childCount; i++)
                SetLayerRecursively(root.transform.GetChild(i).gameObject, layer);
        }
    }
}
