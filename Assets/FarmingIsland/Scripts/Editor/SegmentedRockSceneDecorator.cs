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
    public static class SegmentedRockSceneDecorator
    {
        private const string LevelScenePath = "Assets/FarmingIsland/Scenes/Level01.unity";
        private const string PrefabFolder = "Assets/FarmingIsland/Generated/SegmentedRocks/Prefabs";
        private const string MarkerPath = "Assets/FarmingIsland/Generated/SegmentedRocks/SceneDecorationVersion.txt";
        private const int Version = 1;
        private const int ExtraIslandGroups = 6;
        private const int RandomSeed = 20260819;

        private static readonly string[] LegacyRockPaths =
        {
            "Assets/FarmingIsland/Prefabs/Decorations/Rock01.prefab",
            "Assets/FarmingIsland/Prefabs/Decorations/Rock02.prefab"
        };

        [MenuItem("Tools/Farming Island/Replace Level Rocks With Segmented Rocks")]
        public static void Apply()
        {
            GameObject[] rockPrefabs = LoadRockPrefabs();
            Scene scene = SceneManager.GetSceneByPath(LevelScenePath);
            bool wasAlreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!wasAlreadyLoaded)
                scene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Additive);

            try
            {
                System.Random random = new System.Random(RandomSeed);
                List<GameObject> legacyRocks = FindLegacyRocks(scene);
                int replacedCount = 0;
                int clusteredCount = 0;

                foreach (GameObject legacyRock in legacyRocks)
                {
                    if (legacyRock == null) continue;

                    Transform parent = legacyRock.transform.parent;
                    Transform island = FindIslandAncestor(parent);
                    if (parent == null || island == null)
                    {
                        Debug.LogWarning(
                            $"Skipped '{legacyRock.name}' because it is not nested under an Island.",
                            legacyRock);
                        continue;
                    }

                    Vector3 worldPosition = legacyRock.transform.position;
                    Quaternion worldRotation = legacyRock.transform.rotation;
                    Vector3 localScale = legacyRock.transform.localScale;
                    int siblingIndex = legacyRock.transform.GetSiblingIndex();
                    UnityEngine.Object.DestroyImmediate(legacyRock);

                    GameObject replacement = InstantiateRock(
                        rockPrefabs,
                        parent,
                        worldPosition,
                        worldRotation,
                        localScale,
                        random,
                        1f);
                    replacement.transform.SetSiblingIndex(Mathf.Min(siblingIndex, parent.childCount - 1));
                    replacedCount++;

                    int groupSize = RollReplacementGroupSize(random);
                    for (int member = 1; member < groupSize; member++)
                    {
                        float angle = (float)(random.NextDouble() * Math.PI * 2.0);
                        float distance = Mathf.Lerp(0.82f, 1.16f, (float)random.NextDouble());
                        Vector3 candidate = worldPosition + new Vector3(
                            Mathf.Cos(angle) * distance,
                            0f,
                            Mathf.Sin(angle) * distance);

                        if (!TryProjectToIslandSurface(island, candidate, out Vector3 surfacePosition))
                            continue;

                        InstantiateRock(
                            rockPrefabs,
                            parent,
                            surfacePosition,
                            Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f),
                            localScale,
                            random,
                            Mathf.Lerp(0.68f, 0.88f, (float)random.NextDouble()));
                        clusteredCount++;
                    }
                }

                Physics.SyncTransforms();
                int extraGroupsAdded = AddExtraIslandGroups(scene, rockPrefabs, random);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                string report =
                    $"Segmented rock scene decoration version {Version}\n" +
                    $"Applied {DateTime.Now:O}\n" +
                    $"Replaced legacy rocks: {replacedCount}\n" +
                    $"Extra rocks beside replacements: {clusteredCount}\n" +
                    $"Extra island groups: {extraGroupsAdded}\n";
                File.WriteAllText(MarkerPath, report);
                AssetDatabase.ImportAsset(MarkerPath, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.SaveAssets();

                Debug.Log(
                    $"Level01 rocks updated: {replacedCount} legacy rocks replaced, " +
                    $"{clusteredCount} cluster rocks and {extraGroupsAdded} extra island groups added.");
            }
            finally
            {
                if (!wasAlreadyLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject[] LoadRockPrefabs()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab SegmentedRock_", new[] { PrefabFolder });
            GameObject[] prefabs = guids
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => AssetDatabase.LoadAssetAtPath<GameObject>(path))
                .Where(prefab => prefab != null)
                .ToArray();

            if (prefabs.Length < 6)
                throw new InvalidOperationException(
                    $"Expected at least 6 segmented rock prefabs in {PrefabFolder}, found {prefabs.Length}.");
            return prefabs;
        }

        private static List<GameObject> FindLegacyRocks(Scene scene)
        {
            HashSet<string> legacyPaths = new HashSet<string>(LegacyRockPaths, StringComparer.OrdinalIgnoreCase);
            List<GameObject> results = new List<GameObject>();

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject gameObject = transform.gameObject;
                    GameObject nearestRoot = PrefabUtility.GetNearestPrefabInstanceRoot(gameObject);
                    string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(gameObject);
                    bool isLegacyPrefabRoot = nearestRoot == gameObject && legacyPaths.Contains(prefabPath);
                    bool isUnpackedLegacyRock =
                        nearestRoot == null && (gameObject.name == "Rock01" || gameObject.name == "Rock02");

                    if (isLegacyPrefabRoot || isUnpackedLegacyRock)
                        results.Add(gameObject);
                }
            }

            return results;
        }

        private static int AddExtraIslandGroups(
            Scene scene,
            GameObject[] rockPrefabs,
            System.Random random)
        {
            List<Transform> candidates = new List<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Island islandComponent in root.GetComponentsInChildren<Island>(true))
                {
                    Transform island = islandComponent.transform;
                    ResourceNode[] nodes = island.GetComponentsInChildren<ResourceNode>(true);
                    bool hasTree = nodes.Any(node => node.RequiredTool == ToolType.Axe);
                    bool hasRock = nodes.Any(node => node.RequiredTool == ToolType.Pickaxe);
                    if (hasTree && !hasRock && island.gameObject.activeInHierarchy)
                        candidates.Add(island);
                }
            }

            candidates = candidates
                .OrderBy(GetHierarchyPath, StringComparer.Ordinal)
                .ToList();

            int addedGroups = 0;
            int startOffset = candidates.Count > 0 ? random.Next(candidates.Count) : 0;
            for (int candidateIndex = 0;
                 candidateIndex < candidates.Count && addedGroups < ExtraIslandGroups;
                 candidateIndex++)
            {
                Transform island = candidates[(candidateIndex + startOffset) % candidates.Count];
                ResourceNode tree = island
                    .GetComponentsInChildren<ResourceNode>(true)
                    .FirstOrDefault(node => node.RequiredTool == ToolType.Axe);
                if (tree == null) continue;

                if (!TryFindFreeGroupCenter(island, tree.transform.position, random, out Vector3 center))
                    continue;

                int groupSize = random.NextDouble() < 0.65 ? 2 : 3;
                for (int member = 0; member < groupSize; member++)
                {
                    float angle = (float)(random.NextDouble() * Math.PI * 2.0);
                    float distance = member == 0
                        ? 0f
                        : Mathf.Lerp(0.70f, 1.02f, (float)random.NextDouble());
                    Vector3 candidate = center + new Vector3(
                        Mathf.Cos(angle) * distance,
                        0f,
                        Mathf.Sin(angle) * distance);

                    if (!TryProjectToIslandSurface(island, candidate, out Vector3 surfacePosition))
                        continue;

                    InstantiateRock(
                        rockPrefabs,
                        island,
                        surfacePosition,
                        Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f),
                        Vector3.one,
                        random,
                        member == 0
                            ? Mathf.Lerp(0.86f, 1.02f, (float)random.NextDouble())
                            : Mathf.Lerp(0.62f, 0.82f, (float)random.NextDouble()));
                }

                Physics.SyncTransforms();
                addedGroups++;
            }

            return addedGroups;
        }

        private static bool TryFindFreeGroupCenter(
            Transform island,
            Vector3 treePosition,
            System.Random random,
            out Vector3 center)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angle = (float)(random.NextDouble() * Math.PI * 2.0);
                float distance = Mathf.Lerp(2.0f, 3.2f, (float)random.NextDouble());
                Vector3 candidate = treePosition + new Vector3(
                    Mathf.Cos(angle) * distance,
                    0f,
                    Mathf.Sin(angle) * distance);

                if (!TryProjectToIslandSurface(island, candidate, out Vector3 surfacePosition))
                    continue;
                if (!IsPlacementFree(island, surfacePosition, 0.62f))
                    continue;

                center = surfacePosition;
                return true;
            }

            center = default;
            return false;
        }

        private static bool TryProjectToIslandSurface(
            Transform island,
            Vector3 candidate,
            out Vector3 surfacePosition)
        {
            Vector3 origin = candidate + Vector3.up * 12f;
            RaycastHit[] hits = Physics.RaycastAll(
                origin,
                Vector3.down,
                24f,
                ~0,
                QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                if (!IsDescendantOrSelf(hit.collider.transform, island))
                    continue;
                if (hit.collider.GetComponentInParent<ResourceNode>() != null)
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
                position + Vector3.up * 0.58f,
                radius,
                ~0,
                QueryTriggerInteraction.Ignore);
            foreach (Collider overlap in overlaps)
            {
                if (!IsDescendantOrSelf(overlap.transform, island))
                    continue;

                if (overlap.bounds.max.y > position.y + 0.22f)
                    return false;
            }

            return true;
        }

        private static GameObject InstantiateRock(
            GameObject[] rockPrefabs,
            Transform parent,
            Vector3 worldPosition,
            Quaternion worldRotation,
            Vector3 inheritedLocalScale,
            System.Random random,
            float scaleMultiplier)
        {
            GameObject prefab = rockPrefabs[random.Next(rockPrefabs.Length)];
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.position = worldPosition;
            instance.transform.rotation = worldRotation * Quaternion.Euler(
                Mathf.Lerp(-2f, 2f, (float)random.NextDouble()),
                (float)random.NextDouble() * 360f,
                Mathf.Lerp(-2f, 2f, (float)random.NextDouble()));
            instance.transform.localScale = inheritedLocalScale * scaleMultiplier;
            return instance;
        }

        private static int RollReplacementGroupSize(System.Random random)
        {
            double roll = random.NextDouble();
            if (roll < 0.42) return 1;
            if (roll < 0.84) return 2;
            return 3;
        }

        private static Transform FindIslandAncestor(Transform transform)
        {
            Transform current = transform;
            while (current != null)
            {
                if (current.GetComponent<Island>() != null ||
                    current.name.StartsWith("Island", StringComparison.Ordinal))
                    return current;
                current = current.parent;
            }

            return null;
        }

        private static bool IsDescendantOrSelf(Transform transform, Transform parent)
        {
            return transform == parent || transform.IsChildOf(parent);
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
