using System.IO;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// Keeps Editor economy playtests isolated from the player's GamePush cloud progress.
    /// The marker is stored beside local saves and is never included in a build.
    /// </summary>
    public static class LocalPlaytestSaveMode
    {
        private const string MarkerFileName = ".local_playtest_ignore_gamepush_cloud";

        public static bool IgnoreCloudSaves
        {
            get
            {
#if UNITY_EDITOR
                return File.Exists(MarkerPath);
#else
                return false;
#endif
            }
        }

        public static string MarkerPath =>
            Path.Combine(Application.persistentDataPath, MarkerFileName);

        public static void Enable()
        {
#if UNITY_EDITOR
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(MarkerPath, "Local Editor playtest mode. GamePush cloud saves are ignored.");
#endif
        }

        public static void Disable()
        {
#if UNITY_EDITOR
            if (File.Exists(MarkerPath))
                File.Delete(MarkerPath);
#endif
        }
    }
}
