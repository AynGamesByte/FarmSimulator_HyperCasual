using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland.Editor
{
    public static class GameplaySceneConnector
    {
        private const string LevelScenePath = "Assets/FarmingIsland/Scenes/Level01.unity";
        private const string KitchenSiteId = "kitchen_01";
        private const string KitchenWindowPrefabPath =
            "Assets/FarmingIsland/Resources/UI/KitchenWindow.prefab";

        [MenuItem("Tools/Farming Island/Connect Gameplay Buildings In Scene")]
        public static void EnsureCurrentSceneConnections()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || activeScene.path != LevelScenePath)
                return;

            BuildSite kitchenSite = FindBuildSite(KitchenSiteId);
            if (kitchenSite == null)
            {
                Debug.LogWarning(
                    $"Cannot connect the kitchen: build site '{KitchenSiteId}' was not found.");
                return;
            }

            KitchenBuilding kitchen = kitchenSite.GetComponentInChildren<KitchenBuilding>(true);
            bool sceneChanged = false;

            if (kitchen == null)
            {
                GameObject triggerObject = new GameObject("KitchenInteractionTrigger");
                Undo.RegisterCreatedObjectUndo(triggerObject, "Connect kitchen interaction");
                triggerObject.transform.SetParent(kitchenSite.transform, false);
                triggerObject.transform.localPosition = Vector3.up;

                BoxCollider trigger = Undo.AddComponent<BoxCollider>(triggerObject);
                trigger.isTrigger = true;
                trigger.size = new Vector3(5f, 2f, 5f);

                kitchen = Undo.AddComponent<KitchenBuilding>(triggerObject);
                sceneChanged = true;
            }

            SerializedObject serializedKitchen = new SerializedObject(kitchen);
            SerializedProperty buildSiteProperty =
                serializedKitchen.FindProperty("requiredBuildSite");
            SerializedProperty windowPrefabProperty =
                serializedKitchen.FindProperty("windowPrefab");

            if (buildSiteProperty.objectReferenceValue != kitchenSite)
            {
                buildSiteProperty.objectReferenceValue = kitchenSite;
                sceneChanged = true;
            }

            GameObject windowObject =
                AssetDatabase.LoadAssetAtPath<GameObject>(KitchenWindowPrefabPath);
            KitchenWindow windowPrefab = windowObject != null
                ? windowObject.GetComponent<KitchenWindow>()
                : null;

            if (windowPrefabProperty.objectReferenceValue != windowPrefab)
            {
                windowPrefabProperty.objectReferenceValue = windowPrefab;
                sceneChanged = true;
            }

            serializedKitchen.ApplyModifiedPropertiesWithoutUndo();

            if (!sceneChanged)
                return;

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log(
                $"Kitchen interaction connected to '{kitchenSite.name}' in {LevelScenePath}.");
        }

        private static BuildSite FindBuildSite(string siteId)
        {
            BuildSite[] sites = Object.FindObjectsByType<BuildSite>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            for (int i = 0; i < sites.Length; i++)
            {
                BuildSite site = sites[i];
                if (site != null && site.SiteId == siteId)
                    return site;
            }

            return null;
        }
    }
}
