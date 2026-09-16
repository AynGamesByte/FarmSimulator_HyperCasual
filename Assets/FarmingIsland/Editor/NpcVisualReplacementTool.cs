using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland.Editor
{
    public static class NpcVisualReplacementTool
    {
        private const string PlayerPrefabPath =
            "Assets/FarmingIsland/Prefabs/Characters/Player.prefab";
        private const string FarmerPrefabPath =
            "Assets/FarmingIsland/Prefabs/Farming/Farmer.prefab";
        private const string MerchantPrefabPath =
            "Assets/FarmingIsland/Prefabs/Characters/Merchant.prefab";
        private const string SkipperPrefabPath =
            "Assets/FarmingIsland/Prefabs/Characters/Skipper.prefab";
        private const string StickmanPrefabPath =
            "Assets/FarmingIsland/Prefabs/Characters/Stickman.prefab";
        private const string DockPrefabPath =
            "Assets/FarmingIsland/Prefabs/Buildings/Dock.prefab";
        private const string StallFolderPath =
            "Assets/FarmingIsland/Prefabs/Buildings";
        private const string VisualPrefabPath =
            "Assets/ithappy/Cute_Characters/Prefabs/Base_Model.prefab";
        private const string VisualModelPath =
            "Assets/ithappy/Cute_Characters/Meshes/Base_Model.fbx";
        private static readonly string[] ToolNames =
        {
            "SeedBag",
            "WateringCan",
            "FarmScythe"
        };

        private static readonly Dictionary<string, string> ToolTargetBones =
            new Dictionary<string, string>
            {
                { "SeedBag", "LeftHand" },
                { "WateringCan", "RightHand" },
                { "FarmScythe", "RightHand" }
            };

        private static readonly string[] OldVisualRootNames =
        {
            "Armature",
            "Stickman",
            "Visual",
            "Base_Model"
        };

        private struct TransformSnapshot
        {
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public Vector3 LocalScale;
        }

        private struct DetachedTool
        {
            public string Name;
            public Transform Transform;
        }

        [MenuItem("Farming Island/Tools/Replace NPC Visuals With Cute Base Model")]
        public static void ReplaceNpcVisuals()
        {
            GameObject visualPrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(VisualPrefabPath);
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(VisualModelPath)
                .OfType<Avatar>()
                .FirstOrDefault();

            if (visualPrefab == null || avatar == null)
            {
                Debug.LogError(
                    "NPC visual replacement requires Base_Model.prefab and its humanoid Avatar.");
                return;
            }

            Dictionary<string, TransformSnapshot> playerToolTransforms =
                ReadPlayerToolTransforms();

            int changedCount = 0;
            if (ReplaceFarmerPrefab(
                    FarmerPrefabPath,
                    visualPrefab,
                    avatar,
                    playerToolTransforms))
            {
                changedCount++;
            }

            foreach (string merchantPath in GetMerchantPrefabPaths())
            {
                if (ReplaceMerchantPrefab(merchantPath, visualPrefab, avatar))
                    changedCount++;
            }

            if (ReplaceNamedCharacter(
                    SkipperPrefabPath,
                    "Skipper",
                    visualPrefab,
                    avatar))
            {
                changedCount++;
            }

            if (ReplaceNamedCharacter(
                    StickmanPrefabPath,
                    "Stickman",
                    visualPrefab,
                    avatar))
            {
                changedCount++;
            }

            if (ReplaceNamedCharacter(
                    DockPrefabPath,
                    "Skipper",
                    visualPrefab,
                    avatar))
            {
                changedCount++;
            }

            AssetDatabase.SaveAssets();

            if (changedCount > 0)
            {
                Debug.Log(
                    $"NPC cute visual replacement completed. Updated {changedCount} prefabs.");
            }
            else
            {
                Debug.Log("NPC cute visual replacement: prefabs are already up to date.");
            }
        }

        private static bool ReplaceFarmerPrefab(
            string prefabPath,
            GameObject visualPrefab,
            Avatar avatar,
            IReadOnlyDictionary<string, TransformSnapshot> playerToolTransforms)
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Farmer farmer = prefabRoot.GetComponentInChildren<Farmer>(true);
                if (farmer == null)
                    return false;

                GameObject characterRoot = farmer.gameObject;
                if (HasCurrentVisual(characterRoot, avatar))
                    return false;

                List<DetachedTool> tools = DetachTools(characterRoot.transform);
                ReplaceVisual(characterRoot, visualPrefab, avatar);
                AttachTools(
                    characterRoot.transform,
                    tools,
                    playerToolTransforms);

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static bool ReplaceMerchantPrefab(
            string prefabPath,
            GameObject visualPrefab,
            Avatar avatar)
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Merchant merchant =
                    prefabRoot.GetComponentInChildren<Merchant>(true);
                if (merchant == null)
                    return false;

                GameObject characterRoot = merchant.gameObject;
                if (HasCurrentVisual(characterRoot, avatar))
                    return false;

                UnpackNestedModelRootIfNeeded(characterRoot);
                ReplaceVisual(characterRoot, visualPrefab, avatar);

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static bool ReplaceNamedCharacter(
            string prefabPath,
            string characterName,
            GameObject visualPrefab,
            Avatar avatar)
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform character = FindChildRecursive(
                    prefabRoot.transform,
                    characterName);
                if (character == null || HasCurrentVisual(character.gameObject, avatar))
                    return false;

                GameObject characterRoot = character.gameObject;
                UnpackNestedModelRootIfNeeded(characterRoot);
                ReplaceVisual(characterRoot, visualPrefab, avatar);

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void ReplaceVisual(
            GameObject characterRoot,
            GameObject visualPrefab,
            Avatar avatar)
        {
            RemoveOldVisualRoots(characterRoot.transform);

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(
                visualPrefab,
                characterRoot.transform);
            visual.name = "Base_Model";
            visual.transform.SetLocalPositionAndRotation(
                Vector3.zero,
                Quaternion.identity);
            visual.transform.localScale = Vector3.one;

            foreach (Animator childAnimator in
                     visual.GetComponentsInChildren<Animator>(true))
            {
                UnityEngine.Object.DestroyImmediate(childAnimator, true);
            }

            Animator animator = characterRoot.GetComponent<Animator>();
            if (animator == null)
                throw new InvalidOperationException(
                    $"{characterRoot.name} has no Animator component.");

            animator.avatar = avatar;
            animator.applyRootMotion = false;
        }

        private static void RemoveOldVisualRoots(Transform characterRoot)
        {
            for (int i = characterRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = characterRoot.GetChild(i);
                if (OldVisualRootNames.Contains(child.name))
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        private static List<DetachedTool> DetachTools(Transform characterRoot)
        {
            var tools = new List<DetachedTool>();

            foreach (string toolName in ToolNames)
            {
                Transform tool = FindChildRecursive(characterRoot, toolName);
                if (tool == null)
                    continue;

                tools.Add(new DetachedTool
                {
                    Name = toolName,
                    Transform = tool
                });
                tool.SetParent(characterRoot, true);
            }

            return tools;
        }

        private static void AttachTools(
            Transform characterRoot,
            IEnumerable<DetachedTool> tools,
            IReadOnlyDictionary<string, TransformSnapshot> playerToolTransforms)
        {
            Transform visualRoot = characterRoot.Find("Base_Model");

            foreach (DetachedTool tool in tools)
            {
                if (tool.Transform == null)
                    continue;

                string boneName = ToolTargetBones[tool.Name];
                Transform targetBone = FindChildRecursive(visualRoot, boneName);
                tool.Transform.SetParent(
                    targetBone != null ? targetBone : characterRoot,
                    false);

                if (playerToolTransforms.TryGetValue(
                        tool.Name,
                        out TransformSnapshot snapshot))
                {
                    tool.Transform.localPosition = snapshot.LocalPosition;
                    tool.Transform.localRotation = snapshot.LocalRotation;
                    tool.Transform.localScale = snapshot.LocalScale;
                }

                if (targetBone == null)
                {
                    Debug.LogWarning(
                        $"Could not find {boneName} for worker tool {tool.Name}.");
                }
            }
        }

        private static Dictionary<string, TransformSnapshot>
            ReadPlayerToolTransforms()
        {
            var result = new Dictionary<string, TransformSnapshot>();
            GameObject playerRoot =
                PrefabUtility.LoadPrefabContents(PlayerPrefabPath);

            try
            {
                foreach (string toolName in ToolNames)
                {
                    Transform tool =
                        FindChildRecursive(playerRoot.transform, toolName);
                    if (tool == null)
                        continue;

                    result[toolName] = new TransformSnapshot
                    {
                        LocalPosition = tool.localPosition,
                        LocalRotation = tool.localRotation,
                        LocalScale = tool.localScale
                    };
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(playerRoot);
            }

            return result;
        }

        private static IEnumerable<string> GetMerchantPrefabPaths()
        {
            yield return MerchantPrefabPath;

            string[] stallGuids =
                AssetDatabase.FindAssets("t:Prefab Stall", new[] { StallFolderPath });
            foreach (string guid in stallGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (fileName.StartsWith("Stall", StringComparison.Ordinal))
                    yield return path;
            }
        }

        private static bool HasCurrentVisual(
            GameObject characterRoot,
            Avatar avatar)
        {
            Animator animator = characterRoot.GetComponent<Animator>();
            return characterRoot.transform.Find("Base_Model") != null
                && animator != null
                && animator.avatar == avatar;
        }

        private static void UnpackNestedModelRootIfNeeded(
            GameObject characterRoot)
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(characterRoot))
                return;

            GameObject nearestRoot =
                PrefabUtility.GetNearestPrefabInstanceRoot(characterRoot);
            if (nearestRoot != characterRoot)
                return;

            PrefabUtility.UnpackPrefabInstance(
                characterRoot,
                PrefabUnpackMode.Completely,
                InteractionMode.AutomatedAction);
        }

        private static Transform FindChildRecursive(
            Transform root,
            string childName)
        {
            if (root == null)
                return null;

            if (root.name == childName)
                return root;

            foreach (Transform child in root)
            {
                Transform result = FindChildRecursive(child, childName);
                if (result != null)
                    return result;
            }

            return null;
        }
    }
}
