using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland.Editor
{
    public static class PlayerVisualReplacementTool
    {
        private const string PlayerPrefabPath = "Assets/FarmingIsland/Prefabs/Characters/Player.prefab";
        private const string VisualPrefabPath = "Assets/ithappy/Cute_Characters/Prefabs/Base_Model.prefab";
        private const string VisualModelPath = "Assets/ithappy/Cute_Characters/Meshes/Base_Model.fbx";
        private static readonly string[] ToolNames = { "SeedBag", "WateringCan", "FarmScythe", "FishingRod" };
        private static readonly (string SourceBone, string TargetBone)[] BoneAliases =
        {
            ("Hand.L", "LeftHand"),
            ("Hand.R", "RightHand"),
            ("Arm.L", "LeftArm"),
            ("Arm.R", "RightArm"),
            ("ForeArm.L", "LeftForeArm"),
            ("ForeArm.R", "RightForeArm")
        };
        private static readonly (string ToolName, string TargetBone)[] ToolTargetBones =
        {
            ("SeedBag", "LeftHand"),
            ("WateringCan", "RightHand"),
            ("FarmScythe", "RightHand"),
            ("FishingRod", "RightHand")
        };

        private struct BoneAttachment
        {
            public Transform Transform;
            public string ToolName;
            public string ParentBoneName;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public Vector3 LocalScale;
        }

        [MenuItem("Farming Island/Tools/Replace Player Visual With Cute Base Model")]
        public static void ReplacePlayerVisual()
        {
            var visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VisualPrefabPath);
            if (visualPrefab == null)
            {
                Debug.LogError($"Visual prefab not found: {VisualPrefabPath}");
                return;
            }

            var avatar = AssetDatabase.LoadAllAssetsAtPath(VisualModelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar == null)
            {
                Debug.LogError($"Humanoid avatar not found in model: {VisualModelPath}");
                return;
            }

            GameObject playerRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                ReplaceVisualChildren(playerRoot, visualPrefab);
                ApplyAvatar(playerRoot, avatar);

                PrefabUtility.SaveAsPrefabAsset(playerRoot, PlayerPrefabPath);
                Debug.Log($"Player visual replaced with {VisualPrefabPath}. Animator controller was preserved.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(playerRoot);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }

        private static void ReplaceVisualChildren(GameObject playerRoot, GameObject visualPrefab)
        {
            BoneAttachment[] toolAttachments = DetachBoneAttachments(playerRoot.transform);

            DestroyChildIfExists(playerRoot.transform, "Armature");
            DestroyChildIfExists(playerRoot.transform, "Stickman");
            DestroyChildIfExists(playerRoot.transform, "Visual");
            DestroyChildIfExists(playerRoot.transform, "Base_Model");

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(visualPrefab, playerRoot.transform);
            visual.name = "Base_Model";
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            visual.transform.localScale = Vector3.one;

            foreach (var childAnimator in visual.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(childAnimator, true);

            RestoreBoneAttachments(visual.transform, playerRoot.transform, toolAttachments);
        }

        private static void ApplyAvatar(GameObject playerRoot, Avatar avatar)
        {
            var animator = playerRoot.GetComponent<Animator>();
            if (animator == null)
            {
                Debug.LogError("Player prefab has no Animator component.");
                return;
            }

            animator.avatar = avatar;
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child == null) return;

            Object.DestroyImmediate(child.gameObject);
        }

        private static BoneAttachment[] DetachBoneAttachments(Transform playerRoot)
        {
            return ToolNames
                .Select(toolName => FindChildRecursive(playerRoot, toolName))
                .Where(tool => tool != null && tool.parent != null)
                .Select(tool =>
                {
                    var attachment = new BoneAttachment
                    {
                        Transform = tool,
                        ToolName = tool.name,
                        ParentBoneName = tool.parent.name,
                        LocalPosition = tool.localPosition,
                        LocalRotation = tool.localRotation,
                        LocalScale = tool.localScale
                    };

                    tool.SetParent(playerRoot, true);
                    return attachment;
                })
                .ToArray();
        }

        private static void RestoreBoneAttachments(Transform visualRoot, Transform fallbackRoot, BoneAttachment[] attachments)
        {
            foreach (var attachment in attachments)
            {
                if (attachment.Transform == null) continue;

                string targetBoneName = ResolveTargetBoneName(attachment);
                Transform parentBone = FindChildRecursive(visualRoot, targetBoneName);
                attachment.Transform.SetParent(parentBone != null ? parentBone : fallbackRoot, false);
                attachment.Transform.localPosition = attachment.LocalPosition;
                attachment.Transform.localRotation = attachment.LocalRotation;
                attachment.Transform.localScale = attachment.LocalScale;

                if (parentBone == null)
                    Debug.LogWarning($"Could not find bone '{targetBoneName}' for '{attachment.Transform.name}'. It was left under Player root.");
            }
        }

        private static Transform FindChildRecursive(Transform root, string childName)
        {
            if (root.name == childName) return root;

            foreach (Transform child in root)
            {
                Transform result = FindChildRecursive(child, childName);
                if (result != null) return result;
            }

            return null;
        }

        private static string ResolveTargetBoneName(BoneAttachment attachment)
        {
            foreach (var alias in BoneAliases)
            {
                if (alias.SourceBone == attachment.ParentBoneName)
                    return alias.TargetBone;
            }

            foreach (var toolTarget in ToolTargetBones)
            {
                if (toolTarget.ToolName == attachment.ToolName)
                    return toolTarget.TargetBone;
            }

            return attachment.ParentBoneName;
        }
    }
}
