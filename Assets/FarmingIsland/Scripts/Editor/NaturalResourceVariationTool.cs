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
    public static class NaturalResourceVariationTool
    {
        private const string LevelScenePath = "Assets/FarmingIsland/Scenes/Level01.unity";
        private const string MarkerPath =
            "Assets/FarmingIsland/Generated/SegmentedRocks/NaturalResourceVariationVersion.txt";
        private const string ReferenceIslandName = "Island (25)";
        private const int Version = 1;
        private const int Seed = 170825;

        private struct VariationSettings
        {
            public float Tilt;
            public float Yaw;
            public float Scale;
        }

        [MenuItem("Tools/Farming Island/Apply Natural Tree And Rock Variation")]
        public static void Apply()
        {
            Scene scene = SceneManager.GetSceneByPath(LevelScenePath);
            bool wasAlreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!wasAlreadyLoaded)
                scene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Additive);

            try
            {
                List<Transform> targets = CollectTargets(scene);
                List<Transform> referenceTargets = targets
                    .Where(target =>
                    {
                        Transform island = FindIslandAncestor(target);
                        return island != null && island.name == ReferenceIslandName;
                    })
                    .ToList();

                VariationSettings settings = MeasureReference(referenceTargets);
                int treesChanged = 0;
                int rocksChanged = 0;
                int fruitTreesChanged = 0;

                foreach (Transform target in targets)
                {
                    Transform island = FindIslandAncestor(target);
                    if (island == null || island.name == ReferenceIslandName)
                        continue;

                    System.Random random = new System.Random(StableHash(GetHierarchyPath(target)) ^ Seed);
                    float tiltX = Range(random, -settings.Tilt, settings.Tilt);
                    float tiltZ = Range(random, -settings.Tilt, settings.Tilt);
                    float yaw = Range(random, -settings.Yaw, settings.Yaw);
                    float scaleFactor = Range(random, 1f - settings.Scale, 1f + settings.Scale);

                    target.localRotation *= Quaternion.Euler(tiltX, yaw, tiltZ);
                    target.localScale *= scaleFactor;
                    EditorUtility.SetDirty(target);

                    ResourceNode node = target.GetComponent<ResourceNode>();
                    if (node != null && node.RequiredTool == ToolType.Pickaxe)
                        rocksChanged++;
                    else if (target.GetComponent<FruitTree>() != null)
                        fruitTreesChanged++;
                    else
                        treesChanged++;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                string report =
                    $"Natural resource variation version {Version}\n" +
                    $"Applied {DateTime.Now:O}\n" +
                    $"Reference island: {ReferenceIslandName}\n" +
                    $"Reference objects preserved: {referenceTargets.Count}\n" +
                    $"Tilt range: +/-{settings.Tilt:0.##} degrees\n" +
                    $"Yaw range: +/-{settings.Yaw:0.##} degrees\n" +
                    $"Scale range: +/-{settings.Scale * 100f:0.#}%\n" +
                    $"Resource trees changed: {treesChanged}\n" +
                    $"Fruit trees changed: {fruitTreesChanged}\n" +
                    $"Rocks changed: {rocksChanged}\n";
                File.WriteAllText(MarkerPath, report);
                AssetDatabase.ImportAsset(MarkerPath, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.SaveAssets();

                Debug.Log(
                    $"Applied subtle natural variation to {treesChanged} resource trees, " +
                    $"{fruitTreesChanged} fruit trees and {rocksChanged} rocks. " +
                    $"Objects on {ReferenceIslandName} were preserved.");
            }
            finally
            {
                if (!wasAlreadyLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static List<Transform> CollectTargets(Scene scene)
        {
            HashSet<Transform> targets = new HashSet<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (ResourceNode node in root.GetComponentsInChildren<ResourceNode>(true))
                {
                    if (node.RequiredTool == ToolType.Axe || node.RequiredTool == ToolType.Pickaxe)
                        targets.Add(node.transform);
                }

                foreach (FruitTree fruitTree in root.GetComponentsInChildren<FruitTree>(true))
                    targets.Add(fruitTree.transform);
            }

            return targets
                .OrderBy(GetHierarchyPath, StringComparer.Ordinal)
                .ToList();
        }

        private static VariationSettings MeasureReference(List<Transform> referenceTargets)
        {
            float measuredTilt = 0f;
            float measuredScaleDeviation = 0f;
            foreach (Transform target in referenceTargets)
            {
                Vector3 euler = target.localEulerAngles;
                measuredTilt = Mathf.Max(
                    measuredTilt,
                    Mathf.Abs(Mathf.DeltaAngle(0f, euler.x)),
                    Mathf.Abs(Mathf.DeltaAngle(0f, euler.z)));

                Vector3 scale = target.localScale;
                measuredScaleDeviation = Mathf.Max(
                    measuredScaleDeviation,
                    Mathf.Abs(scale.x - 1f),
                    Mathf.Abs(scale.y - 1f),
                    Mathf.Abs(scale.z - 1f));
            }

            return new VariationSettings
            {
                Tilt = Mathf.Clamp(measuredTilt > 0.25f ? measuredTilt : 2.5f, 1.5f, 4f),
                Yaw = 12f,
                Scale = Mathf.Clamp(
                    measuredScaleDeviation > 0.015f ? measuredScaleDeviation : 0.06f,
                    0.04f,
                    0.08f)
            };
        }

        private static float Range(System.Random random, float minimum, float maximum)
        {
            return Mathf.Lerp(minimum, maximum, (float)random.NextDouble());
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                uint hash = 2166136261;
                for (int i = 0; i < value.Length; i++)
                {
                    hash ^= value[i];
                    hash *= 16777619;
                }

                return (int)hash;
            }
        }

        private static Transform FindIslandAncestor(Transform target)
        {
            Transform current = target;
            while (current != null)
            {
                if (current.GetComponent<Island>() != null ||
                    current.name.StartsWith("Island", StringComparison.Ordinal))
                    return current;
                current = current.parent;
            }

            return null;
        }

        private static string GetHierarchyPath(Transform target)
        {
            string path = target.name;
            Transform current = target.parent;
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
