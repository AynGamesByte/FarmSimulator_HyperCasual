using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland.Editor
{
    [InitializeOnLoad]
    public static class GameFeelProfileBuilder
    {
        private const string ResourcesFolder =
            "Assets/FarmingIsland/Resources";
        private const string ProfileFolder =
            ResourcesFolder + "/GameFeel";
        private const string ProfilePath =
            ProfileFolder + "/DefaultGameFeelProfile.asset";

        static GameFeelProfileBuilder()
        {
            EditorApplication.delayCall += EnsureProfileDelayed;
        }

        [MenuItem("Tools/Farming Island/Select Game Feel Profile")]
        public static void SelectProfile()
        {
            GameFeelProfile profile = EnsureProfile();
            if (profile == null) return;

            Selection.activeObject = profile;
            EditorGUIUtility.PingObject(profile);
        }

        private static void EnsureProfileDelayed()
        {
            EnsureProfile();
        }

        private static GameFeelProfile EnsureProfile()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return null;

            GameFeelProfile existing =
                AssetDatabase.LoadAssetAtPath<GameFeelProfile>(ProfilePath);
            if (existing != null)
                return existing;

            if (!AssetDatabase.IsValidFolder(ProfileFolder))
                AssetDatabase.CreateFolder(ResourcesFolder, "GameFeel");

            GameFeelProfile profile =
                ScriptableObject.CreateInstance<GameFeelProfile>();
            profile.name = "DefaultGameFeelProfile";
            AssetDatabase.CreateAsset(profile, ProfilePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Game Feel profile created: {ProfilePath}");
            return profile;
        }
    }
}
