using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class SaveSystem
    {
        public const string SaveExtension = ".json";
        public const string SaveFileSearchPattern = "*.json";

        private const string TempSuffix = ".tmp";
        private const string BackupSuffix = ".bak";
        private const string RepairSuffix = ".repair";

        private static readonly Encoding Utf8WithoutBom =
            new UTF8Encoding(false);

        public static bool SaveData<T>(T data, string fileName)
            where T : class
        {
            if (data == null || string.IsNullOrWhiteSpace(fileName))
                return false;

            string json = SerializeData(data, true);
            return SaveJson(fileName, json);
        }

        public static T LoadData<T>(string fileName) where T : class
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return default;

            string primaryPath = GetSaveFilePath(fileName);
            if (TryLoadCandidate(primaryPath, out T primaryData, out _))
                return primaryData;

            string[] recoveryPaths = GetRecoveryPaths(primaryPath);
            for (int i = 0; i < recoveryPaths.Length; i++)
            {
                string recoveryPath = recoveryPaths[i];
                if (!TryLoadCandidate(
                    recoveryPath,
                    out T recoveredData,
                    out string recoveredJson))
                {
                    continue;
                }

                Debug.LogWarning(
                    $"Recovered save '{Path.GetFileName(primaryPath)}' "
                    + $"from '{Path.GetFileName(recoveryPath)}'.");
                TryRestorePrimary(
                    primaryPath,
                    recoveryPath,
                    recoveredJson);
                return recoveredData;
            }

            return default;
        }

        public static string SerializeData<T>(
            T data,
            bool prettyPrint = false)
            where T : class
        {
            if (data == null)
                return string.Empty;

            try
            {
                return JsonUtility.ToJson(data, prettyPrint);
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"Failed to serialize save data: {exception.Message}");
                return string.Empty;
            }
        }

        public static T DeserializeData<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json))
                return default;

            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Failed to parse save data: {exception.Message}");
                return default;
            }
        }

        public static bool TryDeserializeData<T>(string json, out T data)
            where T : class
        {
            data = DeserializeData<T>(json);
            return data != null;
        }

        public static string GetSaveJson(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return string.Empty;

            string primaryPath = GetSaveFilePath(fileName);
            if (TryReadJsonObject(primaryPath, out string json))
                return json;

            string[] recoveryPaths = GetRecoveryPaths(primaryPath);
            for (int i = 0; i < recoveryPaths.Length; i++)
            {
                if (TryReadJsonObject(recoveryPaths[i], out json))
                    return json;
            }

            return string.Empty;
        }

        public static bool SaveJson(string fileName, string json)
        {
            if (string.IsNullOrWhiteSpace(fileName)
                || string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            string primaryPath = GetSaveFilePath(fileName);
            string tempPath = primaryPath + TempSuffix;
            string backupPath = primaryPath + BackupSuffix;
            bool primaryMovedToBackup = false;

            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                WriteAndVerify(tempPath, json);

                if (File.Exists(backupPath))
                    File.Delete(backupPath);

                if (File.Exists(primaryPath))
                {
                    File.Move(primaryPath, backupPath);
                    primaryMovedToBackup = true;
                }

                try
                {
                    File.Move(tempPath, primaryPath);
                }
                catch
                {
                    RestoreBackupAfterFailedCommit(
                        primaryPath,
                        backupPath,
                        primaryMovedToBackup);
                    throw;
                }
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"Failed to save '{Path.GetFileName(primaryPath)}': "
                    + exception.Message);

                // A verified temp file is deliberately retained when no
                // primary could be restored. LoadData can recover it later.
                if (File.Exists(primaryPath))
                    TryDeleteFile(tempPath);

                WebGLSavePersistence.RequestSync();
                return false;
            }

            WebGLSavePersistence.RequestSync();
            return true;
        }

        public static string GetLatestSaveFileName()
        {
            if (!Directory.Exists(Application.persistentDataPath))
                return null;

            try
            {
                string latestFileName = null;
                DateTime latestWriteTime = DateTime.MinValue;
                string[] files = Directory.GetFiles(
                    Application.persistentDataPath,
                    "*",
                    SearchOption.TopDirectoryOnly);

                for (int i = 0; i < files.Length; i++)
                {
                    if (!TryGetSaveName(files[i], out string saveName))
                        continue;

                    DateTime writeTime = GetLastWriteTimeUtcSafe(files[i]);
                    if (latestFileName == null
                        || writeTime > latestWriteTime)
                    {
                        latestFileName = saveName;
                        latestWriteTime = writeTime;
                    }
                }

                return latestFileName;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Failed to inspect local saves: {exception.Message}");
                return null;
            }
        }

        public static bool SaveFileExists(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return false;

            string primaryPath = GetSaveFilePath(fileName);
            return File.Exists(primaryPath)
                || File.Exists(primaryPath + TempSuffix)
                || File.Exists(primaryPath + BackupSuffix);
        }

        public static string GetSaveFilePath(string fileName)
        {
            string safeFileName = Path.GetFileNameWithoutExtension(fileName);
            return Path.Combine(
                Application.persistentDataPath,
                safeFileName + SaveExtension);
        }

        private static bool TryLoadCandidate<T>(
            string path,
            out T data,
            out string json)
            where T : class
        {
            data = default;
            json = string.Empty;

            if (!File.Exists(path))
                return false;

            try
            {
                json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                    return false;

                data = JsonUtility.FromJson<T>(json);
                return data != null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Failed to read save '{Path.GetFileName(path)}': "
                    + exception.Message);
                data = default;
                json = string.Empty;
                return false;
            }
        }

        private static bool TryReadJsonObject(
            string path,
            out string json)
        {
            json = string.Empty;
            if (!File.Exists(path))
                return false;

            try
            {
                json = File.ReadAllText(path);
                string trimmed = json.Trim();
                return trimmed.Length >= 2
                    && trimmed[0] == '{'
                    && trimmed[trimmed.Length - 1] == '}';
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Failed to read save '{Path.GetFileName(path)}': "
                    + exception.Message);
                json = string.Empty;
                return false;
            }
        }

        private static void WriteAndVerify(string path, string json)
        {
            File.WriteAllText(path, json, Utf8WithoutBom);
            string writtenJson = File.ReadAllText(path);
            if (!string.Equals(json, writtenJson, StringComparison.Ordinal))
            {
                throw new IOException(
                    "The temporary save did not pass read-back verification.");
            }
        }

        private static void RestoreBackupAfterFailedCommit(
            string primaryPath,
            string backupPath,
            bool primaryMovedToBackup)
        {
            if (!primaryMovedToBackup
                || File.Exists(primaryPath)
                || !File.Exists(backupPath))
            {
                return;
            }

            try
            {
                File.Move(backupPath, primaryPath);
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "Failed to restore the previous save after an interrupted "
                    + $"commit: {exception.Message}");
            }
        }

        private static void TryRestorePrimary(
            string primaryPath,
            string recoveryPath,
            string json)
        {
            string repairPath = primaryPath + RepairSuffix;

            try
            {
                WriteAndVerify(repairPath, json);

                if (File.Exists(primaryPath))
                    File.Delete(primaryPath);

                File.Move(repairPath, primaryPath);

                if (recoveryPath.EndsWith(
                    TempSuffix,
                    StringComparison.OrdinalIgnoreCase))
                {
                    TryDeleteFile(recoveryPath);
                }

                WebGLSavePersistence.RequestSync();
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Loaded recovery data but could not repair the primary "
                    + $"save: {exception.Message}");
                TryDeleteFile(repairPath);
            }
        }

        private static string[] GetRecoveryPaths(string primaryPath)
        {
            string[] paths =
            {
                primaryPath + TempSuffix,
                primaryPath + BackupSuffix
            };

            return paths
                .Where(File.Exists)
                .OrderByDescending(GetLastWriteTimeUtcSafe)
                .ToArray();
        }

        private static DateTime GetLastWriteTimeUtcSafe(string path)
        {
            try
            {
                return File.GetLastWriteTimeUtc(path);
            }
            catch
            {
                return DateTime.MinValue;
            }
        }

        private static bool TryGetSaveName(
            string path,
            out string saveName)
        {
            saveName = null;
            string fileName = Path.GetFileName(path);

            if (fileName.EndsWith(
                SaveExtension + TempSuffix,
                StringComparison.OrdinalIgnoreCase))
            {
                fileName = fileName.Substring(
                    0,
                    fileName.Length - TempSuffix.Length);
            }
            else if (fileName.EndsWith(
                SaveExtension + BackupSuffix,
                StringComparison.OrdinalIgnoreCase))
            {
                fileName = fileName.Substring(
                    0,
                    fileName.Length - BackupSuffix.Length);
            }
            else if (!fileName.EndsWith(
                SaveExtension,
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            saveName = Path.GetFileNameWithoutExtension(fileName);
            return !string.IsNullOrWhiteSpace(saveName);
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Failed to remove temporary save "
                    + $"'{Path.GetFileName(path)}': {exception.Message}");
            }
        }
    }
}
