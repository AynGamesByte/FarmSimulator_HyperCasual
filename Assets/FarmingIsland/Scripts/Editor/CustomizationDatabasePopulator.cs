using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationDatabasePopulator : EditorWindow
    {
        private const string DefaultDatabasePath = "Assets/FarmingIsland/Resources/Data/CustomizationDatabase.asset";
        private const string DefaultMeshesPath = "Assets/ithappy/Cute_Characters/Meshes";

        private CustomizationDatabase database;
        private string meshesPath = DefaultMeshesPath;

        [MenuItem("Tools/Farming Island/Customization/Populate Database From Meshes")]
        public static void PopulateDefaultDatabase()
        {
            CustomizationDatabase database = AssetDatabase.LoadAssetAtPath<CustomizationDatabase>(DefaultDatabasePath);
            if (database == null)
            {
                Debug.LogError($"CustomizationDatabase not found at {DefaultDatabasePath}");
                return;
            }

            PopulateDatabase(database, DefaultMeshesPath);
        }

        [MenuItem("Tools/Farming Island/Customization/Reset Customization In Latest Save")]
        public static void ResetCustomizationInLatestSave()
        {
            string latestSaveFileName = SaveSystem.GetLatestSaveFileName();
            if (string.IsNullOrEmpty(latestSaveFileName))
            {
                Debug.LogWarning("No save files found.");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                "Reset Customization",
                $"Reset customization only in latest save '{latestSaveFileName}'?",
                "Reset",
                "Cancel"))
            {
                return;
            }

            ResetCustomization(latestSaveFileName);
        }

        [MenuItem("Tools/Farming Island/Customization/Reset Customization In All Saves")]
        public static void ResetCustomizationInAllSaves()
        {
            if (!Directory.Exists(Application.persistentDataPath))
            {
                Debug.LogWarning("Persistent data folder does not exist yet.");
                return;
            }

            string[] saveFiles = Directory.GetFiles(Application.persistentDataPath, SaveSystem.SaveFileSearchPattern);
            if (saveFiles.Length == 0)
            {
                Debug.LogWarning("No save files found.");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                "Reset Customization",
                $"Reset customization only in {saveFiles.Length} save file(s)?",
                "Reset All",
                "Cancel"))
            {
                return;
            }

            for (int i = 0; i < saveFiles.Length; i++)
                ResetCustomization(Path.GetFileNameWithoutExtension(saveFiles[i]));
        }

        [MenuItem("Tools/Farming Island/Populate Customization Database")]
        public static void ShowWindow()
        {
            GetWindow<CustomizationDatabasePopulator>("Customization Populator");
        }

        private void OnEnable()
        {
            if (database == null)
                database = AssetDatabase.LoadAssetAtPath<CustomizationDatabase>(DefaultDatabasePath);
        }

        private void OnGUI()
        {
            database = (CustomizationDatabase)EditorGUILayout.ObjectField("Database", database, typeof(CustomizationDatabase), false);
            meshesPath = EditorGUILayout.TextField("Meshes Path", meshesPath);

            if (GUILayout.Button("Populate Database From Meshes"))
                PopulateDatabase(database, meshesPath);
        }

        private static void PopulateDatabase(CustomizationDatabase database, string meshesPath)
        {
            if (database == null)
            {
                Debug.LogError("Please assign a CustomizationDatabase.");
                return;
            }

            if (!AssetDatabase.IsValidFolder(meshesPath))
            {
                Debug.LogError($"Meshes folder not found: {meshesPath}");
                return;
            }

            Dictionary<string, CustomizationItem> previousItems = CachePreviousItems(database);
            database.items.Clear();

            string[] subfolders = AssetDatabase.GetSubFolders(meshesPath);
            foreach (string folder in subfolders)
            {
                string category = Path.GetFileName(folder);
                if (!CustomizationDatabase.IsValidCategory(category))
                    continue;

                string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
                if (guids.Length == 0)
                    guids = AssetDatabase.FindAssets("t:GameObject", new[] { folder });

                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (model == null) continue;

                    CustomizationItem previousItem = previousItems.TryGetValue(model.name, out CustomizationItem item)
                        ? item
                        : null;

                    database.items.Add(new CustomizationItem
                    {
                        id = model.name,
                        name = model.name,
                        category = category,
                        prefab = model,
                        price = previousItem != null ? previousItem.price : 100,
                        icon = previousItem != null ? previousItem.icon : null,
                        unlockedByDefault = previousItem != null && previousItem.unlockedByDefault,
                        purchaseType = previousItem != null
                            ? previousItem.purchaseType
                            : CustomizationPurchaseType.Coins,
                        gamePushProductTag = previousItem != null
                            ? previousItem.gamePushProductTag
                            : string.Empty,
                        realMoneyPriceFallback = previousItem != null
                            ? previousItem.realMoneyPriceFallback
                            : "IAP",
                        paymentFallbackDiamondPrice = previousItem != null
                            ? previousItem.paymentFallbackDiamondPrice
                            : 450
                    });
                }
            }

            CostumeContentBuilder.AddOrUpdateCostumes(database, previousItems);

            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            Debug.Log($"Customization database populated from meshes with {database.items.Count} items.");
        }

        private static Dictionary<string, CustomizationItem> CachePreviousItems(CustomizationDatabase database)
        {
            Dictionary<string, CustomizationItem> previousItems = new Dictionary<string, CustomizationItem>();

            for (int i = 0; i < database.items.Count; i++)
            {
                CustomizationItem item = database.items[i];
                if (item == null || string.IsNullOrEmpty(item.id)) continue;

                previousItems[item.id] = item;
            }

            return previousItems;
        }

        private static void ResetCustomization(string saveFileName)
        {
            GameData data = SaveSystem.LoadData<GameData>(saveFileName);
            if (data == null)
            {
                Debug.LogWarning($"Save file '{saveFileName}' could not be loaded.");
                return;
            }

            data.CustomizationProgress = new CustomizationProgressData();
            SaveSystem.SaveData(data, saveFileName);
            Debug.Log($"Customization reset in save '{saveFileName}'.");
        }
    }
}
