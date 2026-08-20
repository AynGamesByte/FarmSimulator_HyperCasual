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
    public static class IslandFlowerDecorator
    {
        private const string LevelScenePath = "Assets/FarmingIsland/Scenes/Level01.unity";
        private const string MarkerPath = "Assets/FarmingIsland/Generated/FlowerSceneDecorationVersion.txt";
        private const string BushPrefabPath = "Assets/FarmingIsland/Prefabs/MyBuildings/bush.prefab";
        private const string GeneratedNamePrefix = "Flower_Decoration";
        private const int RandomSeed = 190826;

        private static readonly string[] FlowerPrefabPaths =
        {
            "Assets/FarmingIsland/Prefabs/MyBuildings/flower_red.prefab",
            "Assets/FarmingIsland/Prefabs/MyBuildings/flower_blue.prefab",
            "Assets/FarmingIsland/Prefabs/MyBuildings/flower_pink.prefab",
            "Assets/FarmingIsland/Prefabs/MyBuildings/flower_yellow.prefab"
        };

        [MenuItem("Tools/Farming Island/Scatter Flowers Across Level")]
        public static void Apply()
        {
            GameObject[] flowerPrefabs = FlowerPrefabPaths
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .ToArray();
            if (flowerPrefabs.Any(prefab => prefab == null))
                throw new InvalidOperationException("One or more flower prefabs could not be loaded.");

            Scene scene = SceneManager.GetSceneByPath(LevelScenePath);
            bool wasAlreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!wasAlreadyLoaded)
                scene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Additive);

            try
            {
                System.Random random = new System.Random(RandomSeed);
                Shuffle(flowerPrefabs, random);
                int removed = RemovePreviouslyGeneratedFlowers(scene);
                Physics.SyncTransforms();

                int islandsDecorated = 0;
                int flowersAdded = 0;
                int[] colorCounts = new int[flowerPrefabs.Length];
                foreach (Transform island in CollectIslands(scene))
                {
                    List<Vector3> anchors = CollectNaturalAnchors(island);
                    if (anchors.Count == 0)
                        continue;

                    int groupSize = RollGroupSize(random);
                    if (groupSize == 0)
                        continue;

                    Vector3 anchor = anchors[random.Next(anchors.Count)];
                    if (!TryFindGroupCenter(island, anchor, random, out Vector3 center))
                        continue;

                    int placedInGroup = 0;
                    float startAngle = Range(random, 0f, Mathf.PI * 2f);
                    for (int member = 0; member < groupSize; member++)
                    {
                        Vector3 candidate = center;
                        if (member > 0)
                        {
                            float angle = startAngle +
                                          member * (Mathf.PI * 2f / groupSize) +
                                          Range(random, -0.3f, 0.3f);
                            float distance = Range(random, 0.22f, 0.48f);
                            candidate += new Vector3(
                                Mathf.Cos(angle) * distance,
                                0f,
                                Mathf.Sin(angle) * distance);
                        }

                        if (!TryProjectToIslandSurface(island, candidate, center.y, out Vector3 position))
                            continue;

                        int colorIndex = flowersAdded % flowerPrefabs.Length;
                        InstantiateFlower(
                            flowerPrefabs[colorIndex],
                            island,
                            position,
                            random,
                            flowersAdded);
                        colorCounts[colorIndex]++;
                        flowersAdded++;
                        placedInGroup++;
                    }

                    if (placedInGroup > 0)
                        islandsDecorated++;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
                string report =
                    $"Flower scene decoration\n" +
                    $"Applied {DateTime.Now:O}\n" +
                    $"Previously generated flowers removed: {removed}\n" +
                    $"Islands decorated: {islandsDecorated}\n" +
                    $"Flowers added: {flowersAdded}\n";
                for (int i = 0; i < flowerPrefabs.Length; i++)
                    report += $"{flowerPrefabs[i].name}: {colorCounts[i]}\n";

                File.WriteAllText(MarkerPath, report);
                AssetDatabase.ImportAsset(MarkerPath, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.SaveAssets();

                Debug.Log(
                    $"Level01 flowers updated: {flowersAdded} flowers scattered across " +
                    $"{islandsDecorated} islands.");
            }
            finally
            {
                if (!wasAlreadyLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static int RollGroupSize(System.Random random)
        {
            double roll = random.NextDouble();
            if (roll < 0.48) return 0;
            if (roll < 0.70) return 1;
            if (roll < 0.88) return 2;
            return random.Next(3, 5);
        }

        private static List<Transform> CollectIslands(Scene scene)
        {
            HashSet<Transform> islands = new HashSet<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Island island in root.GetComponentsInChildren<Island>(true))
                    islands.Add(island.transform);
            }

            return islands
                .OrderBy(GetHierarchyPath, StringComparer.Ordinal)
                .ToList();
        }

        private static List<Vector3> CollectNaturalAnchors(Transform island)
        {
            List<Vector3> anchors = new List<Vector3>();
            foreach (Transform child in island.GetComponentsInChildren<Transform>(true))
            {
                if (FindIslandAncestor(child) != island)
                    continue;

                GameObject nearestRoot = PrefabUtility.GetNearestPrefabInstanceRoot(child.gameObject);
                string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject);
                if (nearestRoot == child.gameObject &&
                    string.Equals(prefabPath, BushPrefabPath, StringComparison.OrdinalIgnoreCase))
                {
                    anchors.Add(child.position);
                    continue;
                }

                ResourceNode node = child.GetComponent<ResourceNode>();
                if (node != null &&
                    (node.RequiredTool == ToolType.Axe || node.RequiredTool == ToolType.Pickaxe))
                {
                    anchors.Add(child.position);
                    continue;
                }

                if (child.GetComponent<FruitTree>() != null)
                    anchors.Add(child.position);
            }

            return anchors;
        }

        private static bool TryFindGroupCenter(
            Transform island,
            Vector3 anchor,
            System.Random random,
            out Vector3 center)
        {
            for (int attempt = 0; attempt < 18; attempt++)
            {
                float angle = Range(random, 0f, Mathf.PI * 2f);
                float distance = Range(random, 1.15f, 2.45f);
                Vector3 candidate = anchor + new Vector3(
                    Mathf.Cos(angle) * distance,
                    0f,
                    Mathf.Sin(angle) * distance);

                if (!TryProjectToIslandSurface(island, candidate, anchor.y, out Vector3 surface))
                    continue;
                if (!IsPlacementFree(island, surface, 0.42f))
                    continue;

                center = surface;
                return true;
            }

            center = default;
            return false;
        }

        private static bool TryProjectToIslandSurface(
            Transform island,
            Vector3 candidate,
            float expectedHeight,
            out Vector3 surfacePosition)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                candidate + Vector3.up * 12f,
                Vector3.down,
                24f,
                ~0,
                QueryTriggerInteraction.Ignore);

            foreach (RaycastHit hit in hits
                         .Where(hit => IsDescendantOrSelf(hit.collider.transform, island))
                         .Where(hit => hit.normal.y > 0.72f)
                         .Where(hit => hit.collider.GetComponentInParent<ResourceNode>() == null)
                         .OrderBy(hit => Mathf.Abs(hit.point.y - expectedHeight)))
            {
                if (Mathf.Abs(hit.point.y - expectedHeight) > 0.75f)
                    continue;

                surfacePosition = hit.point;
                return true;
            }

            surfacePosition = default;
            return false;
        }

        private static bool IsPlacementFree(Transform island, Vector3 position, float radius)
        {
            Collider[] overlaps = Physics.OverlapSphere(
                position + Vector3.up * 0.25f,
                radius,
                ~0,
                QueryTriggerInteraction.Ignore);

            foreach (Collider overlap in overlaps)
            {
                if (!IsDescendantOrSelf(overlap.transform, island))
                    continue;
                if (overlap.GetComponentInParent<ResourceNode>() != null)
                    return false;
                if (overlap.bounds.max.y > position.y + 0.16f)
                    return false;
            }

            return true;
        }

        private static void InstantiateFlower(
            GameObject flowerPrefab,
            Transform island,
            Vector3 position,
            System.Random random,
            int index)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(flowerPrefab, island);
            Quaternion intrinsicLocalRotation = instance.transform.localRotation;
            Vector3 intrinsicLocalScale = instance.transform.localScale;
            instance.name = $"{GeneratedNamePrefix}_{flowerPrefab.name}_{index + 1:000}";
            instance.transform.position = position;
            instance.transform.rotation =
                Quaternion.Euler(
                    Range(random, -3f, 3f),
                    Range(random, 0f, 360f),
                    Range(random, -3f, 3f)) *
                (island.rotation * intrinsicLocalRotation);
            instance.transform.localScale = intrinsicLocalScale * Range(random, 0.76f, 1.16f);
        }

        private static int RemovePreviouslyGeneratedFlowers(Scene scene)
        {
            List<GameObject> flowers = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                flowers.AddRange(root
                    .GetComponentsInChildren<Transform>(true)
                    .Where(transform =>
                        transform.name.StartsWith(GeneratedNamePrefix, StringComparison.Ordinal))
                    .Select(transform => transform.gameObject));
            }

            foreach (GameObject flower in flowers)
                UnityEngine.Object.DestroyImmediate(flower);
            return flowers.Count;
        }

        private static void Shuffle(GameObject[] values, System.Random random)
        {
            for (int index = values.Length - 1; index > 0; index--)
            {
                int swapIndex = random.Next(index + 1);
                GameObject temporary = values[index];
                values[index] = values[swapIndex];
                values[swapIndex] = temporary;
            }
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

        private static bool IsDescendantOrSelf(Transform transform, Transform parent)
        {
            return transform == parent || transform.IsChildOf(parent);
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
