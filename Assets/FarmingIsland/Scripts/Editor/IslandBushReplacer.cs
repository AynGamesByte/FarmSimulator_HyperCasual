#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland.EditorTools
{
    public static class IslandBushReplacer
    {
        private const string LevelScenePath = "Assets/FarmingIsland/Scenes/Level01.unity";
        private const string BushPrefabPath = "Assets/FarmingIsland/Prefabs/MyBuildings/bush.prefab";
        private const string MarkerPath = "Assets/FarmingIsland/Generated/BushSceneDecorationVersion.txt";
        private const string GeneratedFlowerName = "Flower_Decoration";
        private const int RandomSeed = 250819;

        private static readonly HashSet<string> LegacyBushPaths = new HashSet<string>(
            new[]
            {
                "Assets/FarmingIsland/Prefabs/Decorations/Bush01.prefab",
                "Assets/FarmingIsland/Prefabs/Decorations/Bush02.prefab"
            },
            StringComparer.OrdinalIgnoreCase);

        [MenuItem("Tools/Farming Island/Replace Level Bushes")]
        public static void Apply()
        {
            GameObject bushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BushPrefabPath);
            if (bushPrefab == null)
                throw new InvalidOperationException($"Bush prefab not found at {BushPrefabPath}.");

            Scene scene = SceneManager.GetSceneByPath(LevelScenePath);
            bool wasAlreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!wasAlreadyLoaded)
                scene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Additive);

            try
            {
                int flowersRemoved = RemoveAccidentallyGeneratedFlowers(scene);
                List<GameObject> oldBushes = FindLegacyBushes(scene);
                System.Random random = new System.Random(RandomSeed);
                int bushesReplaced = 0;

                foreach (GameObject oldBush in oldBushes)
                {
                    if (oldBush == null) continue;

                    Transform parent = oldBush.transform.parent;
                    Transform island = FindIslandAncestor(oldBush.transform);
                    if (parent == null || island == null)
                        continue;

                    Vector3 worldPosition = oldBush.transform.position;
                    int siblingIndex = oldBush.transform.GetSiblingIndex();
                    bool active = oldBush.activeSelf;
                    UnityEngine.Object.DestroyImmediate(oldBush);

                    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(bushPrefab, parent);
                    Quaternion intrinsicLocalRotation = instance.transform.localRotation;
                    Vector3 intrinsicLocalScale = instance.transform.localScale;
                    instance.name = "Bush";
                    instance.transform.position = worldPosition;
                    instance.transform.rotation =
                        Quaternion.Euler(
                            Range(random, -3.5f, 3.5f),
                            Range(random, 0f, 360f),
                            Range(random, -3.5f, 3.5f)) *
                        (parent.rotation * intrinsicLocalRotation);
                    instance.transform.localScale =
                        intrinsicLocalScale * Range(random, 0.86f, 1.14f);
                    instance.transform.SetSiblingIndex(Mathf.Min(siblingIndex, parent.childCount - 1));
                    instance.SetActive(active);
                    bushesReplaced++;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
                string report =
                    $"Bush scene decoration\n" +
                    $"Applied {DateTime.Now:O}\n" +
                    $"Legacy bushes replaced: {bushesReplaced}\n" +
                    $"Accidentally generated flowers removed: {flowersRemoved}\n";
                File.WriteAllText(MarkerPath, report);
                AssetDatabase.ImportAsset(MarkerPath, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.SaveAssets();

                Debug.Log(
                    $"Level01 bushes updated: {bushesReplaced} legacy bushes replaced; " +
                    $"{flowersRemoved} generated flowers removed.");
            }
            finally
            {
                if (!wasAlreadyLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static List<GameObject> FindLegacyBushes(Scene scene)
        {
            List<GameObject> results = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject gameObject = transform.gameObject;
                    GameObject nearestRoot = PrefabUtility.GetNearestPrefabInstanceRoot(gameObject);
                    string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(gameObject);
                    bool isLegacyPrefabRoot =
                        nearestRoot == gameObject && LegacyBushPaths.Contains(prefabPath);
                    bool isUnpackedLegacyBush =
                        nearestRoot == null &&
                        (gameObject.name.StartsWith("Bush01", StringComparison.OrdinalIgnoreCase) ||
                         gameObject.name.StartsWith("Bush02", StringComparison.OrdinalIgnoreCase));

                    if (isLegacyPrefabRoot || isUnpackedLegacyBush)
                        results.Add(gameObject);
                }
            }

            return results
                .Distinct()
                .OrderBy(gameObject => GetHierarchyPath(gameObject.transform), StringComparer.Ordinal)
                .ToList();
        }

        private static int RemoveAccidentallyGeneratedFlowers(Scene scene)
        {
            List<GameObject> flowers = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                flowers.AddRange(root
                    .GetComponentsInChildren<Transform>(true)
                    .Where(transform =>
                        transform.name.StartsWith(GeneratedFlowerName, StringComparison.Ordinal))
                    .Select(transform => transform.gameObject));
            }

            foreach (GameObject flower in flowers)
                UnityEngine.Object.DestroyImmediate(flower);
            return flowers.Count;
        }

        private static Transform FindIslandAncestor(Transform transform)
        {
            Transform current = transform;
            while (current != null)
            {
                if (current.GetComponent<Island>() != null)
                    return current;
                current = current.parent;
            }

            return null;
        }

        private static float Range(System.Random random, float minimum, float maximum)
        {
            return Mathf.Lerp(minimum, maximum, (float)random.NextDouble());
        }

        private static string GetHierarchyPath(Transform transform)
        {
            string path = transform.name;
            Transform current = transform.parent;
            while (current != null)
            {
                path = current.name + "/" + path;
                current = current.parent;
            }

            return path;
        }

        [InitializeOnLoadMethod]
        private static void ApplyOnceOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(MarkerPath))
                    return;

                try
                {
                    Apply();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            };
        }
    }
}
#endif
