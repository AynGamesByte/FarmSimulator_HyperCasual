using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland.Editor
{
    [InitializeOnLoad]
    public static class AnimalHabitatSceneConnector
    {
        private const string LevelScenePath =
            "Assets/FarmingIsland/Scenes/Level01.unity";
        private const string HabitatResourceFolder =
            "Assets/FarmingIsland/Resources/AnimalHabitats";
        private const string WindowPrefabPath =
            "Assets/FarmingIsland/Resources/UI/AnimalHabitatWindow.prefab";
        private const string ConnectSessionKey =
            "FarmingIsland.AnimalHabitatScene.Connected.v2";

        private static readonly Vector3[] SpawnOffsets =
        {
            new Vector3(-2.8f, 0f, 2.6f),
            new Vector3(0f, 0f, 4f),
            new Vector3(2.8f, 0f, 2.6f)
        };

        static AnimalHabitatSceneConnector()
        {
            EditorApplication.delayCall += EnsureCurrentSceneConnections;
        }

        [MenuItem("Tools/Farming Island/Connect Animal Habitats In Scene")]
        public static void EnsureCurrentSceneConnections()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != LevelScenePath)
                return;

            string[] configGuids =
                AssetDatabase.FindAssets(
                    "t:AnimalHabitatConfig",
                    new[] { HabitatResourceFolder });
            if (configGuids.Length == 0)
                return;

            if (SessionState.GetBool(ConnectSessionKey, false))
                return;
            SessionState.SetBool(ConnectSessionKey, true);

            BuildSite[] sites = Object.FindObjectsByType<BuildSite>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            GameObject windowObject =
                AssetDatabase.LoadAssetAtPath<GameObject>(WindowPrefabPath);
            AnimalHabitatWindow windowPrefab = windowObject != null
                ? windowObject.GetComponent<AnimalHabitatWindow>()
                : null;

            bool changed = false;

            for (int i = 0; i < configGuids.Length; i++)
            {
                string configPath =
                    AssetDatabase.GUIDToAssetPath(configGuids[i]);
                AnimalHabitatConfig config =
                    AssetDatabase.LoadAssetAtPath<AnimalHabitatConfig>(
                        configPath);
                if (config == null) continue;

                BuildSite site = FindSite(sites, config.BuildSiteId);
                if (site == null)
                {
                    Debug.LogWarning(
                        $"Animal habitat site '{config.BuildSiteId}' was not found.");
                    continue;
                }

                AnimalHabitat habitat =
                    site.GetComponentInChildren<AnimalHabitat>(true);
                if (habitat == null)
                {
                    GameObject triggerObject =
                        new GameObject("AnimalHabitatTrigger");
                    Undo.RegisterCreatedObjectUndo(
                        triggerObject,
                        "Connect animal habitat");
                    triggerObject.transform.SetParent(site.transform, false);
                    triggerObject.transform.localPosition =
                        new Vector3(0f, 1f, 3.2f);

                    BoxCollider trigger =
                        Undo.AddComponent<BoxCollider>(triggerObject);
                    trigger.isTrigger = true;
                    trigger.size = new Vector3(5f, 2f, 3.5f);

                    habitat =
                        Undo.AddComponent<AnimalHabitat>(triggerObject);
                    changed = true;
                }

                Transform residentRoot =
                    site.transform.Find("PurchasedAnimals");
                if (residentRoot == null)
                {
                    var rootObject =
                        new GameObject("PurchasedAnimals");
                    Undo.RegisterCreatedObjectUndo(
                        rootObject,
                        "Create animal resident root");
                    residentRoot = rootObject.transform;
                    residentRoot.SetParent(site.transform, false);
                    changed = true;
                }

                List<Transform> spawnPoints =
                    EnsureSpawnPoints(site.transform, ref changed);

                SerializedObject serialized =
                    new SerializedObject(habitat);
                SetReference(
                    serialized.FindProperty("config"),
                    config,
                    ref changed);
                SetReference(
                    serialized.FindProperty("requiredBuildSite"),
                    site,
                    ref changed);
                SetReference(
                    serialized.FindProperty("residentRoot"),
                    residentRoot,
                    ref changed);
                SetReference(
                    serialized.FindProperty("windowPrefab"),
                    windowPrefab,
                    ref changed);

                SerializedProperty points =
                    serialized.FindProperty("spawnPoints");
                if (points.arraySize != spawnPoints.Count)
                {
                    points.arraySize = spawnPoints.Count;
                    changed = true;
                }

                for (int pointIndex = 0;
                     pointIndex < spawnPoints.Count;
                     pointIndex++)
                {
                    SerializedProperty point =
                        points.GetArrayElementAtIndex(pointIndex);
                    if (point.objectReferenceValue != spawnPoints[pointIndex])
                    {
                        point.objectReferenceValue =
                            spawnPoints[pointIndex];
                        changed = true;
                    }
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            if (!changed)
                return;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(
                $"Animal habitats connected in {LevelScenePath}.");
        }

        private static BuildSite FindSite(
            BuildSite[] sites,
            string siteId)
        {
            for (int i = 0; i < sites.Length; i++)
            {
                BuildSite site = sites[i];
                if (site != null && site.SiteId == siteId)
                    return site;
            }

            return null;
        }

        private static List<Transform> EnsureSpawnPoints(
            Transform site,
            ref bool changed)
        {
            Transform root = site.Find("AnimalSpawnPoints");
            if (root == null)
            {
                GameObject rootObject =
                    new GameObject("AnimalSpawnPoints");
                Undo.RegisterCreatedObjectUndo(
                    rootObject,
                    "Create animal spawn points");
                root = rootObject.transform;
                root.SetParent(site, false);
                changed = true;
            }

            var result = new List<Transform>(SpawnOffsets.Length);
            for (int i = 0; i < SpawnOffsets.Length; i++)
            {
                string pointName = $"SpawnPoint_{i + 1}";
                Transform point = root.Find(pointName);
                if (point == null)
                {
                    GameObject pointObject =
                        new GameObject(pointName);
                    Undo.RegisterCreatedObjectUndo(
                        pointObject,
                        "Create animal spawn point");
                    point = pointObject.transform;
                    point.SetParent(root, false);
                    changed = true;
                }

                if (point.localPosition != SpawnOffsets[i])
                {
                    point.localPosition = SpawnOffsets[i];
                    changed = true;
                }

                result.Add(point);
            }

            return result;
        }

        private static void SetReference(
            SerializedProperty property,
            Object value,
            ref bool changed)
        {
            if (property.objectReferenceValue == value)
                return;

            property.objectReferenceValue = value;
            changed = true;
        }
    }
}
