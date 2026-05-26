using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationDatabasePopulator : EditorWindow
    {
        private CustomizationDatabase database;
        private string prefabsPath = "Assets/ithappy/Cute_Characters/Prefabs";

        [MenuItem("Tools/Farming Island/Populate Customization Database")]
        public static void ShowWindow()
        {
            GetWindow<CustomizationDatabasePopulator>("Customization Populator");
        }

        private void OnGUI()
        {
            database = (CustomizationDatabase)EditorGUILayout.ObjectField("Database", database, typeof(CustomizationDatabase), false);
            prefabsPath = EditorGUILayout.TextField("Prefabs Path", prefabsPath);

            if (GUILayout.Button("Populate Database"))
            {
                Populate();
            }
        }

        private void Populate()
        {
            if (database == null)
            {
                Debug.LogError("Please assign a CustomizationDatabase.");
                return;
            }

            database.items.Clear();

            string[] subfolders = AssetDatabase.GetSubFolders(prefabsPath);
            foreach (var folder in subfolders)
            {
                string category = Path.GetFileName(folder);
                string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });

                foreach (var guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

                    if (prefab != null)
                    {
                        CustomizationItem item = new CustomizationItem
                        {
                            id = prefab.name,
                            name = prefab.name,
                            category = category,
                            prefab = prefab,
                            price = 100 // Default price
                        };
                        database.items.Add(item);
                    }
                }
            }

            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            Debug.Log("Database populated with " + database.items.Count + " items.");
        }
    }
}