#if UNITY_EDITOR
using System.IO;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class SaveSystem
    {
        public const string SaveExtension = ".json";
        public const string EditorFileName = "FarmingIslandEditor";
        public const string SaveFileSearchPattern = EditorFileName + SaveExtension;
        public static string EditorPath => Path.Combine(Application.persistentDataPath, SaveFileSearchPattern);

        public static string ReadEditorJson(out bool newProfile)
        {
            newProfile = !File.Exists(EditorPath);
            return newProfile ? null : File.ReadAllText(EditorPath);
        }

        public static void WriteEditorJson(string json)
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(EditorPath, json);
        }

        public static string GetLatestSaveFileName() => File.Exists(EditorPath) ? EditorFileName : null;
        public static T LoadData<T>(string unusedFileName) where T : class
        {
            string json = ReadEditorJson(out bool missing);
            return missing ? null : JsonUtility.FromJson<T>(json);
        }
        public static bool SaveData<T>(T data, string unusedFileName) where T : class
        {
            WriteEditorJson(JsonUtility.ToJson(data));
            return true;
        }
    }
}
#endif
