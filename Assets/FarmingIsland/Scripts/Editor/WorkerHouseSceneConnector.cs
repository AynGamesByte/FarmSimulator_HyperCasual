using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland.Editor
{
    [InitializeOnLoad]
    public static class WorkerHouseSceneConnector
    {
        private const string LevelScenePath =
            "Assets/FarmingIsland/Scenes/Level01.unity";
        private const string ConfigPath =
            "Assets/FarmingIsland/Resources/WorkerHouses/DefaultWorkerHouse.asset";
        private const string HousePrefabPath =
            "Assets/FarmingIsland/Prefabs/Buildings/WorkerHouse.prefab";
        private const string WindowPrefabPath =
            "Assets/FarmingIsland/Resources/UI/WorkerHouseWindow.prefab";
        private const string ConnectSessionKey =
            "FarmingIsland.WorkerHouse.Scene.v1";

        static WorkerHouseSceneConnector()
        {
            EditorApplication.delayCall +=
                EnsureCurrentSceneConnections;
        }

        [MenuItem("Tools/Farming Island/Connect Worker Houses In Scene")]
        public static void EnsureCurrentSceneConnections()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != LevelScenePath)
                return;

            WorkerHouseConfig config =
                AssetDatabase.LoadAssetAtPath<WorkerHouseConfig>(
                    ConfigPath);
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    HousePrefabPath);
            if (config == null || prefab == null)
                return;

            if (SessionState.GetBool(ConnectSessionKey, false))
                return;
            SessionState.SetBool(ConnectSessionKey, true);

            GameObject windowObject =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    WindowPrefabPath);
            WorkerHouseWindow windowPrefab =
                windowObject != null
                    ? windowObject.GetComponent<WorkerHouseWindow>()
                    : null;

            Farm[] foundFarms = Object.FindObjectsByType<Farm>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            var farms = new List<Farm>(foundFarms);
            farms.Sort(
                (left, right) =>
                    string.CompareOrdinal(
                        GetHierarchyPath(left.transform),
                        GetHierarchyPath(right.transform)));

            FarmWorkerHouse[] foundHouses =
                Object.FindObjectsByType<FarmWorkerHouse>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);

            bool changed = false;

            for (int i = 0; i < farms.Count; i++)
            {
                Farm farm = farms[i];
                if (farm == null) continue;

                string houseId = $"worker_house_{i + 1:00}";
                FarmWorkerHouse house =
                    FindHouse(foundHouses, farm, houseId);

                if (house == null)
                {
                    Transform parent = farm.transform.parent;
                    GameObject instance =
                        PrefabUtility.InstantiatePrefab(
                            prefab,
                            parent) as GameObject;
                    if (instance == null) continue;

                    Undo.RegisterCreatedObjectUndo(
                        instance,
                        "Create worker house");
                    instance.name =
                        $"WorkerHouse_{i + 1:00}_{farm.CropData.ItemId}";
                    instance.transform.position =
                        farm.transform.TransformPoint(
                            new Vector3(
                                farm.GridLength * 0.5f,
                                0f,
                                farm.GridWidth + 1.5f));
                    instance.transform.rotation =
                        farm.transform.rotation;
                    instance.transform.localScale = Vector3.one;

                    house =
                        instance.GetComponentInChildren<FarmWorkerHouse>(
                            true);
                    changed = true;
                }

                if (house == null) continue;

                BuildSite site =
                    house.GetComponentInParent<BuildSite>();
                if (site == null) continue;

                SerializedObject siteSerialized =
                    new SerializedObject(site);
                SerializedProperty siteId =
                    siteSerialized.FindProperty("siteId");
                if (siteId.stringValue != houseId)
                {
                    siteId.stringValue = houseId;
                    changed = true;
                }
                siteSerialized.ApplyModifiedPropertiesWithoutUndo();

                Transform root = site.transform;
                Transform spawnPoint =
                    root.Find("WorkerSpawnPoint");
                Transform homePoint =
                    root.Find("WorkerHomePoint");

                SerializedObject houseSerialized =
                    new SerializedObject(house);
                SetReference(
                    houseSerialized.FindProperty("config"),
                    config,
                    ref changed);
                SetReference(
                    houseSerialized.FindProperty(
                        "requiredBuildSite"),
                    site,
                    ref changed);
                SetReference(
                    houseSerialized.FindProperty("farm"),
                    farm,
                    ref changed);
                SetReference(
                    houseSerialized.FindProperty(
                        "workerSpawnPoint"),
                    spawnPoint,
                    ref changed);
                SetReference(
                    houseSerialized.FindProperty(
                        "workerHomePoint"),
                    homePoint,
                    ref changed);
                SetReference(
                    houseSerialized.FindProperty("windowPrefab"),
                    windowPrefab,
                    ref changed);
                houseSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            Silo[] silos = Object.FindObjectsByType<Silo>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < silos.Length; i++)
            {
                Silo silo = silos[i];
                if (silo == null || !silo.gameObject.activeSelf)
                    continue;

                Undo.RecordObject(
                    silo.gameObject,
                    "Retire legacy silo");
                silo.gameObject.SetActive(false);
                changed = true;
            }

            if (!changed) return;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(
                $"Connected {farms.Count} worker houses and retired {silos.Length} legacy silos in {LevelScenePath}.");
        }

        private static FarmWorkerHouse FindHouse(
            FarmWorkerHouse[] houses,
            Farm farm,
            string houseId)
        {
            for (int i = 0; i < houses.Length; i++)
            {
                FarmWorkerHouse house = houses[i];
                if (house == null) continue;

                if (house.Farm == farm)
                    return house;

                BuildSite site =
                    house.GetComponentInParent<BuildSite>();
                if (site != null && site.SiteId == houseId)
                    return house;
            }

            return null;
        }

        private static string GetHierarchyPath(
            Transform transform)
        {
            if (transform == null) return string.Empty;

            string path = transform.name;
            Transform parent = transform.parent;
            while (parent != null)
            {
                path = $"{parent.name}/{path}";
                parent = parent.parent;
            }

            return path;
        }

        private static void SetReference(
            SerializedProperty property,
            Object value,
            ref bool changed)
        {
            if (property == null
                || property.objectReferenceValue == value)
            {
                return;
            }

            property.objectReferenceValue = value;
            changed = true;
        }
    }
}
