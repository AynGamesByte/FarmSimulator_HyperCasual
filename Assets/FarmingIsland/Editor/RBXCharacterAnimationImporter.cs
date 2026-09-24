using System;
using System.Collections.Generic;
using UnityEditor;

namespace FarmingIsland.Editor
{
    internal static class RBXCharacterAnimationImporter
    {
        internal const string AssetPath =
            "Assets/FarmingIsland/Models/Characters/MIXAMO_ROBLOX_CHAR_V6_RBX.fbx";

        internal const string ImportVersion = "RBX_CHARACTER_ANIMATIONS_V1";

        private static readonly HashSet<string> LoopingClips = new HashSet<string>
        {
            "RBX_Idle",
            "RBX_Run",
            "RBX_Swim",
            "RBX_CutGrass",
            "RBX_ShakeTree",
        };

        [MenuItem(
            "Tools/Farming Island/Characters/Reapply RBX Animation Import Settings")]
        private static void ReapplyImportSettings()
        {
            ModelImporter importer = AssetImporter.GetAtPath(AssetPath)
                as ModelImporter;
            if (importer == null)
            {
                UnityEngine.Debug.LogWarning(
                    $"RBX character model was not found at '{AssetPath}'.");
                return;
            }

            Configure(importer);
            importer.SaveAndReimport();
        }

        internal static void Configure(ModelImporter importer)
        {
            importer.importAnimation = true;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.resampleCurves = false;
            importer.optimizeGameObjects = false;

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0)
                clips = importer.clipAnimations;

            for (int i = 0; i < clips.Length; i++)
            {
                ModelImporterClipAnimation clip = clips[i];
                string cleanName = CleanClipName(clip.takeName);

                clip.name = cleanName;
                clip.loopTime = LoopingClips.Contains(cleanName);
                clip.loopPose = clip.loopTime;

                // Movement is controlled by PlayerController/CharacterController.
                // Keep the authored hip motion in the pose and prevent FBX root drift.
                clip.lockRootRotation = true;
                clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = true;
                clip.keepOriginalPositionY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalPositionXZ = true;
            }

            importer.clipAnimations = clips;
            importer.userData = ImportVersion;
        }

        private static string CleanClipName(string takeName)
        {
            if (string.IsNullOrEmpty(takeName))
                return takeName;

            int start = takeName.IndexOf("RBX_", StringComparison.Ordinal);
            return start >= 0 ? takeName.Substring(start) : takeName;
        }
    }
}
