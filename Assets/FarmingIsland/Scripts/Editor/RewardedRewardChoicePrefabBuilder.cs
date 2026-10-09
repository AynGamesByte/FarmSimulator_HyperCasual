using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.Editor
{
    /// <summary>
    /// Creates the rewarded-ad choice window through an explicit authoring
    /// command, so opening the project never rewrites designer changes.
    /// </summary>
    public static class RewardedRewardChoicePrefabBuilder
    {
        private const string PrefabPath =
            "Assets/FarmingIsland/Resources/UI/RewardedRewardChoiceWindow.prefab";
        private const string RoundedSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Square_Rounded.png";
        private const string VideoAdSpritePath =
            "Assets/FarmingIsland/Sprites/UI/videoadsIcon.png";
        private const string CloseSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Cross.png";
        private const string RotatingPulseSpritePath =
            "Assets/TEXTURES/UI_FX/Particle/Texture/fx_rotate_line_small.png";
        private const string PreviewRewardSpritePath =
            "Assets/FarmingIsland/Sprites/Coin.png";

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
                    AssetDatabase.LoadAssetAtPath<Sprite>(CloseSpritePath),
                    AssetDatabase.LoadAssetAtPath<Sprite>(RotatingPulseSpritePath),
                    AssetDatabase.LoadAssetAtPath<Sprite>(PreviewRewardSpritePath));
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
