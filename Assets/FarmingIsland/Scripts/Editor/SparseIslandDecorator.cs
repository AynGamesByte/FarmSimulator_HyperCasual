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
    public static class SparseIslandDecorator
    {
        private const string LevelScenePath = "Assets/FarmingIsland/Scenes/Level01.unity";
        private const string MarkerPath = "Assets/FarmingIsland/Generated/SparseIslandDecorationVersion.txt";
        private const string GeneratedPrefix = "Island_Decoration";
        private const string TreeFolder = "Assets/FarmingIsland/Generated/SegmentedTrees/Prefabs";
        private const string RockFolder = "Assets/FarmingIsland/Generated/SegmentedRocks/Prefabs";
        private const string BushPath = "Assets/FarmingIsland/Prefabs/MyBuildings/bush.prefab";
        private const int RandomSeed = 190827;

        private static readonly string[] TargetIslandNames =
        {
            "Island (47)", "Island (48)", "Island (7)", "Island (8)", "Island (74)",
            "Island (9)", "Island (82)", "Island (19)", "Island (20)", "Island (33)",
            "Island (96)", "Island (98)", "Island (97)", "Island (21)", "Island (23)",
            "Island (22)", "Island (91)", "Island (78)", "Island (83)", "Island (84)",
            "Island (87)", "Island (88)", "Island (112)", "Island (99)", "Island (100)",
            "Island (103)", "Island (110)", "Island (104)", "Island (111)", "Island (109)",
            "Island (101)", "Island (102)", "Island (106)", "Island (108)", "Island (105)",
            "Island (107)"
        };

        private static readonly string[] FlowerPaths =
        {
            "Assets/FarmingIsland/Prefabs/MyBuildings/flower_red.prefab",
            "Assets/FarmingIsland/Prefabs/MyBuildings/flower_blue.prefab",
            "Assets/FarmingIsland/Prefabs/MyBuildings/flower_pink.prefab",
            "Assets/FarmingIsland/Prefabs/MyBuildings/flower_yellow.prefab"
        };

        private sealed class PlacementContext
        {
            public Transform Island;
            public Bounds Bounds;
            public float GroundHeight;
            public readonly List<Vector3> Occupied = new List<Vector3>();
        }

        [MenuItem("Tools/Farming Island/Decorate Sparse Islands")]
        public static void Apply()
        {
            GameObject[] treePrefabs = LoadPrefabs(TreeFolder, "SegmentedTree_0");
            GameObject[] rockPrefabs = LoadPrefabs(RockFolder, "SegmentedRock_");
            GameObject[] flowerPrefabs = FlowerPaths
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .Where(prefab => prefab != null)
                .ToArray();
            GameObject bushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BushPath);
            if (treePrefabs.Length == 0 || rockPrefabs.Length == 0 ||
                flowerPrefabs.Length != FlowerPaths.Length || bushPrefab == null)
                throw new InvalidOperationException("One or more decoration prefabs could not be loaded.");

            Scene scene = SceneManager.GetSceneByPath(LevelScenePath);
            bool wasAlreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!wasAlreadyLoaded)
                scene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Additive);

            try
            {
                int removed = RemovePreviousDecoration(scene);
                System.Random random = new System.Random(RandomSeed);
                List<Transform> islands = FindTargetIslands(scene);

                int decoratedIslands = 0;
                int treesAdded = 0;
                int rocksAdded = 0;
                int bushesAdded = 0;
                int flowersAdded = 0;
                int skippedIslands = 0;

                foreach (Transform island in islands)
                {
                    bool originalActive = island.gameObject.activeSelf;
                    if (!originalActive)
                        island.gameObject.SetActive(true);

                    Physics.SyncTransforms();
                    if (!TryCreateContext(island, out PlacementContext context))
                    {
                        skippedIslands++;
                        island.gameObject.SetActive(originalActive);
                        continue;
                    }

                    int before = treesAdded + rocksAdded + bushesAdded + flowersAdded;
                    int style = random.Next(5);
                    switch (style)
                    {
                        case 0: // Небольшая зелёная зона.
                            treesAdded += PlaceInstances(context, treePrefabs, 1, 1.05f, 0.84f, 1.04f, random, "Tree");
                            bushesAdded += PlaceInstances(context, new[] { bushPrefab }, 1, 0.56f, 0.82f, 1.12f, random, "Bush");
                            flowersAdded += PlaceFlowerGroup(context, flowerPrefabs, random.Next(1, 4), random);
                            break;
                        case 1: // Каменная группа.
                            rocksAdded += PlaceInstances(context, rockPrefabs, 2, 0.78f, 0.62f, 0.90f, random, "Rock");
                            bushesAdded += PlaceInstances(context, new[] { bushPrefab }, 1, 0.56f, 0.78f, 1.04f, random, "Bush");
                            flowersAdded += PlaceFlowerGroup(context, flowerPrefabs, 1, random);
                            break;
                        case 2: // Цветочная поляна.
                            bushesAdded += PlaceInstances(context, new[] { bushPrefab }, random.Next(1, 3), 0.55f, 0.76f, 1.08f, random, "Bush");
                            flowersAdded += PlaceFlowerGroup(context, flowerPrefabs, random.Next(3, 6), random);
                            break;
                        case 3: // Смешанная композиция.
                            treesAdded += PlaceInstances(context, treePrefabs, 1, 1.05f, 0.82f, 1.02f, random, "Tree");
                            rocksAdded += PlaceInstances(context, rockPrefabs, 1, 0.76f, 0.64f, 0.88f, random, "Rock");
                            bushesAdded += PlaceInstances(context, new[] { bushPrefab }, 1, 0.54f, 0.82f, 1.10f, random, "Bush");
                            flowersAdded += PlaceFlowerGroup(context, flowerPrefabs, 2, random);
                            break;
                        default: // Нарочито редкий декор.
                            if (random.NextDouble() < 0.5)
                                treesAdded += PlaceInstances(context, treePrefabs, 1, 1.05f, 0.78f, 0.98f, random, "Tree");
                            else
                                rocksAdded += PlaceInstances(context, rockPrefabs, 1, 0.76f, 0.62f, 0.86f, random, "Rock");
                            flowersAdded += PlaceFlowerGroup(context, flowerPrefabs, random.Next(1, 3), random);
                            break;
                    }

                    int after = treesAdded + rocksAdded + bushesAdded + flowersAdded;
                    if (after > before)
                        decoratedIslands++;
                    else
                        skippedIslands++;

                    island.gameObject.SetActive(originalActive);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
                string report =
                    $"Sparse island decoration\n" +
                    $"Applied {DateTime.Now:O}\n" +
                    $"Target islands found: {islands.Count}/{TargetIslandNames.Length}\n" +
                    $"Decorated islands: {decoratedIslands}\n" +
                    $"Skipped islands: {skippedIslands}\n" +
                    $"Previous generated objects removed: {removed}\n" +
                    $"Trees added: {treesAdded}\n" +
                    $"Rocks added: {rocksAdded}\n" +
                    $"Bushes added: {bushesAdded}\n" +
                    $"Flowers added: {flowersAdded}\n";
                File.WriteAllText(MarkerPath, report);
                AssetDatabase.ImportAsset(MarkerPath, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.SaveAssets();

                Debug.Log(
                    $"Sparse islands decorated: {decoratedIslands} islands, {treesAdded} trees, " +
                    $"{rocksAdded} rocks, {bushesAdded} bushes and {flowersAdded} flowers.");
            }
            finally
            {
                if (!wasAlreadyLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject[] LoadPrefabs(string folder, string namePrefix)
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => Path.GetFileNameWithoutExtension(path)
                    .StartsWith(namePrefix, StringComparison.Ordinal))
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .Where(prefab => prefab != null)
                .ToArray();
        }

        private static List<Transform> FindTargetIslands(Scene scene)
        {
            HashSet<string> wanted = new HashSet<string>(TargetIslandNames, StringComparer.Ordinal);
            List<Transform> results = new List<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Island island in root.GetComponentsInChildren<Island>(true))
                {
                    if (wanted.Contains(island.name))
                        results.Add(island.transform);
                }
            }

            return results
                .OrderBy(transform => Array.IndexOf(TargetIslandNames, transform.name))
                .ToList();
        }

        private static bool TryCreateContext(Transform island, out PlacementContext context)
        {
            Collider ground = island
                .GetComponentsInChildren<Collider>(true)
                .Where(collider => !collider.isTrigger)
                .Where(collider => FindIslandAncestor(collider.transform) == island)
                .Where(collider => collider.GetComponentInParent<ResourceNode>() == null)
                .OrderByDescending(collider => collider.bounds.size.x * collider.bounds.size.z)
                .FirstOrDefault();

            if (ground == null || ground.bounds.size.x < 1.2f || ground.bounds.size.z < 1.2f)
            {
                context = null;
                return false;
            }

            context = new PlacementContext
            {
                Island = island,
                Bounds = ground.bounds,
                GroundHeight = ground.bounds.max.y
            };

            foreach (Transform child in island.GetComponentsInChildren<Transform>(true))
            {
                if (FindIslandAncestor(child) != island)
                    continue;

                if (child.GetComponent<ResourceNode>() != null ||
                    child.GetComponent<FruitTree>() != null ||
                    child.name.StartsWith("Bush", StringComparison.OrdinalIgnoreCase) ||
                    child.name.StartsWith("Flower", StringComparison.OrdinalIgnoreCase))
                    context.Occupied.Add(child.position);
            }

            return true;
        }

        private static int PlaceInstances(
            PlacementContext context,
            GameObject[] prefabs,
            int count,
            float radius,
            float minimumScale,
            float maximumScale,
            System.Random random,
            string kind)
        {
            int placed = 0;
            for (int index = 0; index < count; index++)
            {
                if (!TryFindPosition(context, radius, random, out Vector3 position))
                    continue;

                GameObject prefab = prefabs[random.Next(prefabs.Length)];
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, context.Island);
                Quaternion intrinsicRotation = instance.transform.localRotation;
                Vector3 intrinsicScale = instance.transform.localScale;
                instance.name = $"{GeneratedPrefix}_{kind}_{context.Island.name}_{index + 1}";
                instance.transform.position = position;
                instance.transform.rotation =
                    Quaternion.Euler(
                        Range(random, -3f, 3f),
                        Range(random, 0f, 360f),
                        Range(random, -3f, 3f)) *
                    (context.Island.rotation * intrinsicRotation);
                instance.transform.localScale = intrinsicScale * Range(random, minimumScale, maximumScale);
                context.Occupied.Add(position);
                Physics.SyncTransforms();
                placed++;
            }

            return placed;
        }

        private static int PlaceFlowerGroup(
            PlacementContext context,
            GameObject[] flowerPrefabs,
            int count,
            System.Random random)
        {
            if (count <= 0 || !TryFindPosition(context, 0.45f, random, out Vector3 center))
                return 0;

            int placed = 0;
            float startAngle = Range(random, 0f, Mathf.PI * 2f);
            for (int index = 0; index < count; index++)
            {
                Vector3 candidate = center;
                if (index > 0)
                {
                    float angle = startAngle + index * (Mathf.PI * 2f / count) + Range(random, -0.25f, 0.25f);
                    float distance = Range(random, 0.20f, 0.46f);
                    candidate += new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                }

                if (!TryProjectToGround(context, candidate, out Vector3 position))
                    continue;

                GameObject prefab = flowerPrefabs[(placed + random.Next(flowerPrefabs.Length)) % flowerPrefabs.Length];
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, context.Island);
                Quaternion intrinsicRotation = instance.transform.localRotation;
                Vector3 intrinsicScale = instance.transform.localScale;
                instance.name = $"{GeneratedPrefix}_Flower_{context.Island.name}_{index + 1}";
                instance.transform.position = position;
                instance.transform.rotation =
                    Quaternion.Euler(
                        Range(random, -3f, 3f),
                        Range(random, 0f, 360f),
                        Range(random, -3f, 3f)) *
                    (context.Island.rotation * intrinsicRotation);
                instance.transform.localScale = intrinsicScale * Range(random, 0.74f, 1.16f);
                placed++;
            }

            if (placed > 0)
                context.Occupied.Add(center);
            return placed;
        }

        private static bool TryFindPosition(
            PlacementContext context,
            float radius,
            System.Random random,
            out Vector3 position)
        {
            float marginX = Mathf.Min(0.8f, context.Bounds.extents.x * 0.22f);
            float marginZ = Mathf.Min(0.8f, context.Bounds.extents.z * 0.22f);
            for (int attempt = 0; attempt < 32; attempt++)
            {
                Vector3 candidate = new Vector3(
                    Range(random, context.Bounds.min.x + marginX, context.Bounds.max.x - marginX),
                    context.GroundHeight,
                    Range(random, context.Bounds.min.z + marginZ, context.Bounds.max.z - marginZ));

                if (!TryProjectToGround(context, candidate, out Vector3 surface))
                    continue;
                if (context.Occupied.Any(other => HorizontalDistance(other, surface) < radius + 0.72f))
                    continue;
                if (!IsPlacementFree(context.Island, surface, radius))
                    continue;

                position = surface;
                return true;
            }

            position = default;
            return false;
        }

        private static bool TryProjectToGround(
            PlacementContext context,
            Vector3 candidate,
            out Vector3 position)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                candidate + Vector3.up * 12f,
                Vector3.down,
                24f,
                ~0,
                QueryTriggerInteraction.Ignore);

            foreach (RaycastHit hit in hits
                         .Where(hit => IsDescendantOrSelf(hit.collider.transform, context.Island))
                         .Where(hit => hit.normal.y > 0.72f)
                         .Where(hit => hit.collider.GetComponentInParent<ResourceNode>() == null)
                         .OrderBy(hit => Mathf.Abs(hit.point.y - context.GroundHeight)))
            {
                if (Mathf.Abs(hit.point.y - context.GroundHeight) > 0.8f)
                    continue;

                position = hit.point;
                return true;
            }

            position = default;
            return false;
        }

        private static bool IsPlacementFree(Transform island, Vector3 position, float radius)
        {
            Collider[] overlaps = Physics.OverlapSphere(
                position + Vector3.up * Mathf.Max(0.32f, radius * 0.65f),
                radius,
                ~0,
                QueryTriggerInteraction.Ignore);
            foreach (Collider overlap in overlaps)
            {
                if (!IsDescendantOrSelf(overlap.transform, island))
                    continue;
                if (overlap.bounds.max.y > position.y + 0.18f)
                    return false;
            }

            return true;
        }

        private static int RemovePreviousDecoration(Scene scene)
        {
            List<GameObject> objects = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                objects.AddRange(root
                    .GetComponentsInChildren<Transform>(true)
                    .Where(transform => transform.name.StartsWith(GeneratedPrefix, StringComparison.Ordinal))
                    .Select(transform => transform.gameObject));
            }

            foreach (GameObject gameObject in objects)
                UnityEngine.Object.DestroyImmediate(gameObject);
            return objects.Count;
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

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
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
