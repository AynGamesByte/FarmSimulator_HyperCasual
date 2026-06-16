using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class SaveSystem
    {
        public const string SaveExtension = ".json";
        public const string SaveFileSearchPattern = "*.json";

        public static void SaveData<T>(T data, string fileName) where T : class
        {
            if (data == null || string.IsNullOrWhiteSpace(fileName)) return;

            string json = SerializeData(data, true);
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(GetSaveFilePath(fileName), json);
        }

        public static T LoadData<T>(string fileName) where T : class
        {
            if (string.IsNullOrWhiteSpace(fileName)) return default;

            string filePath = GetSaveFilePath(fileName);
            if (!File.Exists(filePath)) return default;

            string json = File.ReadAllText(filePath);
            return DeserializeData<T>(json);
        }

        public static string SerializeData<T>(T data, bool prettyPrint = false) where T : class
        {
            return data == null ? string.Empty : JsonUtility.ToJson(data, prettyPrint);
        }

        public static T DeserializeData<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return default;

            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Failed to parse save data: {exception.Message}");
                return default;
            }
        }

        public static bool TryDeserializeData<T>(string json, out T data) where T : class
        {
            data = DeserializeData<T>(json);
            return data != null;
        }

        public static string GetSaveJson(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return string.Empty;

            string filePath = GetSaveFilePath(fileName);
            return File.Exists(filePath) ? File.ReadAllText(filePath) : string.Empty;
        }

        public static void SaveJson(string fileName, string json)
        {
            if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(json)) return;

            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(GetSaveFilePath(fileName), json);
        }

        public static string GetLatestSaveFileName()
        {
            if (!Directory.Exists(Application.persistentDataPath)) return null;

            string latestFilePath = Directory.GetFiles(Application.persistentDataPath, SaveFileSearchPattern)
                .OrderByDescending(File.GetLastWriteTime)
                .FirstOrDefault();

            return string.IsNullOrEmpty(latestFilePath)
                ? null
                : Path.GetFileNameWithoutExtension(latestFilePath);
        }

        public static bool SaveFileExists(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return false;

            return File.Exists(GetSaveFilePath(fileName));
        }

        public static string GetSaveFilePath(string fileName)
        {
            string safeFileName = Path.GetFileNameWithoutExtension(fileName);
            return Path.Combine(Application.persistentDataPath, safeFileName + SaveExtension);
        }
    }
}
