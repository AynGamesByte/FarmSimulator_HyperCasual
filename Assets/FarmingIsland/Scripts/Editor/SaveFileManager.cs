using UnityEditor;
using UnityEngine;
using System.IO;
using System;
using System.Linq;

namespace CryingSnow.FarmingIsland
{
    public class SaveFileManager : EditorWindow
    {
        private string saveFilesDirectory;
        private FileInfo[] saveFiles;

        [MenuItem("Tools/Farming Island/Save File Manager")]
        public static void ShowWindow()
        {
            GetWindow<SaveFileManager>("Save File Manager");
        }

        private void OnEnable()
        {
            saveFilesDirectory = Application.persistentDataPath;
            RefreshSaveFiles();
        }

        private void RefreshSaveFiles()
        {
            if (Directory.Exists(saveFilesDirectory))
            {
                saveFiles = new DirectoryInfo(saveFilesDirectory)
                    .GetFiles()
                    .Where(file =>
                        string.Equals(file.Extension, SaveSystem.SaveExtension, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(file.Extension, ".dat", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(file => file.LastWriteTimeUtc)
                    .ToArray();
            }
            else
            {
                saveFiles = new FileInfo[0];
            }
        }

        private void OnGUI()
        {
            GUILayout.Label("Save File Manager", EditorStyles.boldLabel);
            GUILayout.Label($"Save files directory: {saveFilesDirectory}", EditorStyles.wordWrappedLabel);

            DrawLocalPlaytestMode();
            GUILayout.Space(8);

            if (saveFiles == null || saveFiles.Length == 0)
            {
                GUILayout.Label("No save files found.", EditorStyles.helpBox);
            }
            else
            {
                foreach (var file in saveFiles)
                {
                    GUILayout.BeginHorizontal();

                    GUILayout.Label(file.Name, GUILayout.ExpandWidth(true));

                    if (GUILayout.Button("Delete", GUILayout.Width(100)))
                    {
                        if (!CanChangeSaveMode())
                        {
                            GUILayout.EndHorizontal();
                            return;
                        }

                        if (EditorUtility.DisplayDialog(
                            "Confirm Delete",
                            $"Are you sure you want to delete the save file '{file.Name}'?",
                            "Yes",
                            "No"))
                        {
                            File.Delete(file.FullName);
                            RefreshSaveFiles();
                            Repaint();
                        }
                    }

                    GUILayout.EndHorizontal();
                }

                GUILayout.Space(10);

                if (GUILayout.Button("Delete All Local Save Files"))
                {
                    if (EditorUtility.DisplayDialog(
                            "Confirm Delete All Local Saves",
                            "Delete all local save files, including legacy .dat saves?\n\n"
                            + "If GamePush cloud saves are enabled, cloud progress can be restored on the next Play.",
                            "Yes",
                            "No"))
                    {
                        DeleteAllLocalSaveFiles();
                    }
                }
            }

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Refresh", GUILayout.Height(30)))
            {
                RefreshSaveFiles();
            }
        }

        private void DrawLocalPlaytestMode()
        {
            bool localModeEnabled = LocalPlaytestSaveMode.IgnoreCloudSaves;

            if (localModeEnabled)
            {
                EditorGUILayout.HelpBox(
                    "LOCAL PLAYTEST MODE IS ACTIVE\n"
                    + "GamePush cloud progress is ignored in the Editor. "
                    + "Local test saves cannot overwrite the cloud save.",
                    MessageType.Info);

                if (GUILayout.Button("Reset Local Playtest Save", GUILayout.Height(34)))
                {
                    if (!CanChangeSaveMode()) return;

                    if (EditorUtility.DisplayDialog(
                            "Reset Local Playtest",
                            "Delete all local test saves and start from the scene defaults?\n\n"
                            + "The GamePush cloud save will not be changed.",
                            "Reset",
                            "Cancel"))
                    {
                        DeleteAllLocalSaveFiles();
                        LocalPlaytestSaveMode.Enable();
                        RefreshSaveFiles();
                        Repaint();
                    }
                }

                if (GUILayout.Button("Return To GamePush Cloud Saves"))
                {
                    if (!CanChangeSaveMode()) return;

                    if (EditorUtility.DisplayDialog(
                            "Return To Cloud Saves",
                            "Delete local test saves and enable GamePush cloud loading again?\n\n"
                            + "The next Play session will restore the existing cloud progress.",
                            "Return To Cloud",
                            "Cancel"))
                    {
                        DeleteAllLocalSaveFiles();
                        LocalPlaytestSaveMode.Disable();
                        RefreshSaveFiles();
                        Repaint();
                    }
                }

                return;
            }

            EditorGUILayout.HelpBox(
                "GamePush cloud saves are enabled. Deleting only local JSON files does not reset progress: "
                + "the cloud save will be downloaded again on the next Play session.",
                MessageType.Warning);

            if (GUILayout.Button("Start Fresh Local Playtest", GUILayout.Height(38)))
            {
                if (!CanChangeSaveMode()) return;

                if (EditorUtility.DisplayDialog(
                        "Start Fresh Local Playtest",
                        "Delete all local saves and temporarily ignore GamePush cloud progress in the Editor?\n\n"
                        + "Your existing cloud save will remain untouched.",
                        "Start Fresh",
                        "Cancel"))
                {
                    DeleteAllLocalSaveFiles();
                    LocalPlaytestSaveMode.Enable();
                    RefreshSaveFiles();
                    Repaint();
                }
            }
        }

        private bool CanChangeSaveMode()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                return true;

            EditorUtility.DisplayDialog(
                "Stop Play Mode",
                "Stop Play Mode before deleting or switching save data.",
                "OK");
            return false;
        }

        private void DeleteAllLocalSaveFiles()
        {
            RefreshSaveFiles();

            for (int i = 0; i < saveFiles.Length; i++)
            {
                FileInfo file = saveFiles[i];
                if (file != null && file.Exists)
                    file.Delete();
            }

            RefreshSaveFiles();
            Repaint();
        }
    }
}
