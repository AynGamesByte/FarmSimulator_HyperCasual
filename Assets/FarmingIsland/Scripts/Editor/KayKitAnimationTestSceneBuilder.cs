#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CryingSnow.FarmingIsland.DebugTools;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland.EditorTools
{
    public static class KayKitAnimationTestSceneBuilder
    {
        private const string AnimationFolder =
            "Assets/KayKit_Character_Animations_1.1/Animations/fbx/Rig_Medium";
        private const string CharacterModelPath =
            "Assets/KayKit_Character_Animations_1.1/Mannequin Character/characters/Mannequin_Medium.fbx";
        private const string CharacterTexturePath =
            "Assets/KayKit_Character_Animations_1.1/Mannequin Character/Textures/mannequin_texture.png";
        private const string OutputFolder =
            "Assets/FarmingIsland/Generated/KayKitAnimationTest";
        private const string ControllerPath =
            OutputFolder + "/KayKitAnimationPreview.controller";
        private const string CharacterMaterialPath =
            OutputFolder + "/KayKitMannequin.mat";
        private const string FloorMaterialPath =
            OutputFolder + "/KayKitAnimationTestFloor.mat";
        private const string ReportPath =
            OutputFolder + "/BuildReport.txt";
        private const string ScenePath =
            "Assets/FarmingIsland/Scenes/KayKitAnimationTest.unity";

        [MenuItem("Tools/Farming Island/Build KayKit Animation Test Scene")]
        public static void Build()
        {
            EnsureFolder(OutputFolder);

            AnimationClip[] clips = LoadMediumAnimationClips();
            if (clips.Length == 0)
            {
                throw new InvalidOperationException(
                    $"No animation clips found in {AnimationFolder}.");
            }

            GameObject characterModel =
                AssetDatabase.LoadAssetAtPath<GameObject>(CharacterModelPath);
            if (characterModel == null)
            {
                throw new InvalidOperationException(
                    $"KayKit mannequin not found at {CharacterModelPath}.");
            }

            AnimatorController controller = BuildController(clips);
            Material characterMaterial = BuildCharacterMaterial();
            Material floorMaterial = BuildFloorMaterial();
            BuildScene(
                characterModel,
                controller,
                characterMaterial,
                floorMaterial);
            WriteReport(clips);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                $"KayKit animation test scene built with {clips.Length} clips: {ScenePath}");
        }

        [MenuItem("Tools/Farming Island/Open KayKit Animation Test Scene")]
        public static void Open()
        {
            SceneAsset scene =
                AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (scene == null)
            {
                EditorUtility.DisplayDialog(
                    "KayKit Animation Test",
                    "Build the KayKit animation test scene first.",
                    "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        private static AnimationClip[] LoadMediumAnimationClips()
        {
            string[] modelPaths = AssetDatabase.FindAssets(
                    "t:Model",
                    new[] { AnimationFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(
                    ".fbx",
                    StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            List<AnimationClip> clips = new List<AnimationClip>();
            for (int i = 0; i < modelPaths.Length; i++)
            {
                AnimationClip[] modelClips =
                    AssetDatabase.LoadAllAssetsAtPath(modelPaths[i])
                        .OfType<AnimationClip>()
                        .Where(clip => clip != null)
                        .Where(clip => !clip.name.StartsWith(
                            "__preview__",
                            StringComparison.OrdinalIgnoreCase))
                        .ToArray();
                clips.AddRange(modelClips);
            }

            return clips
                .GroupBy(clip => clip.name, StringComparer.Ordinal)
                .Select(group => group.First())
                .OrderBy(clip => clip.name, StringComparer.Ordinal)
                .ToArray();
        }

        private static AnimatorController BuildController(
            IReadOnlyList<AnimationClip> clips)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(
                    ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            AnimatorController controller =
                AnimatorController.CreateAnimatorControllerAtPath(
                    ControllerPath);
            AnimatorStateMachine stateMachine =
                controller.layers[0].stateMachine;
            AnimatorState defaultState = null;

            for (int index = 0; index < clips.Count; index++)
            {
                AnimationClip clip = clips[index];
                Vector3 position = new Vector3(
                    260f + index % 5 * 240f,
                    80f + index / 5 * 72f,
                    0f);
                AnimatorState state =
                    stateMachine.AddState(clip.name, position);
                state.motion = clip;
                state.writeDefaultValues = true;

                if (string.Equals(
                        clip.name,
                        "Idle_A",
                        StringComparison.OrdinalIgnoreCase))
                {
                    defaultState = state;
                }
            }

            stateMachine.defaultState =
                defaultState ?? stateMachine.states[0].state;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void BuildScene(
            GameObject characterModel,
            RuntimeAnimatorController controller,
            Material characterMaterial,
            Material floorMaterial)
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene testScene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Additive);
            SceneManager.SetActiveScene(testScene);

            try
            {
                CreateEnvironment(floorMaterial);

                GameObject previewRoot =
                    new GameObject("KayKit_AnimationPreview");
                GameObject character =
                    (GameObject)PrefabUtility.InstantiatePrefab(
                        characterModel,
                        testScene);
                character.name = "Mannequin_Medium";
                character.transform.SetParent(previewRoot.transform, false);
                character.transform.SetPositionAndRotation(
                    Vector3.zero,
                    Quaternion.Euler(0f, 180f, 0f));

                ApplyCharacterMaterial(character, characterMaterial);

                Animator animator =
                    character.GetComponentInChildren<Animator>(true);
                if (animator == null)
                    animator = character.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                KayKitAnimationPreview preview =
                    previewRoot.AddComponent<KayKitAnimationPreview>();
                preview.Configure(animator);

                FrameCamera(character);
                EditorSceneManager.MarkSceneDirty(testScene);
                EditorSceneManager.SaveScene(testScene, ScenePath);
            }
            finally
            {
                EditorSceneManager.CloseScene(testScene, true);
                if (previousActiveScene.IsValid()
                    && previousActiveScene.isLoaded)
                {
                    SceneManager.SetActiveScene(previousActiveScene);
                }
            }
        }

        private static Material BuildCharacterMaterial()
        {
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(
                    CharacterMaterialPath);
            if (material == null)
            {
                material = new Material(ResolveLitShader())
                {
                    name = "KayKit Mannequin"
                };
                AssetDatabase.CreateAsset(
                    material,
                    CharacterMaterialPath);
            }

            Texture2D texture =
                AssetDatabase.LoadAssetAtPath<Texture2D>(
                    CharacterTexturePath);
            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex"))
                material.SetTexture("_MainTex", texture);
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material BuildFloorMaterial()
        {
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(
                    FloorMaterialPath);
            if (material != null)
                return material;

            material = new Material(ResolveLitShader())
            {
                name = "KayKit Animation Test Floor",
                color = new Color(0.32f, 0.64f, 0.38f)
            };
            AssetDatabase.CreateAsset(material, FloorMaterialPath);
            return material;
        }

        private static Shader ResolveLitShader()
        {
            Shader shader = null;
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                    shader = Shader.Find("HDRP/Lit");
            }

            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException(
                    "No suitable lit shader was found for the test scene.");
            }

            return shader;
        }

        private static void ApplyCharacterMaterial(
            GameObject character,
            Material material)
        {
            Renderer[] renderers =
                character.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;
                if (materials == null || materials.Length == 0)
                {
                    renderers[i].sharedMaterial = material;
                    continue;
                }

                for (int materialIndex = 0;
                     materialIndex < materials.Length;
                     materialIndex++)
                {
                    materials[materialIndex] = material;
                }

                renderers[i].sharedMaterials = materials;
            }
        }

        private static void CreateEnvironment(Material floorMaterial)
        {
            GameObject floor =
                GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0f, -0.12f, 0f);
            floor.transform.localScale = new Vector3(12f, 0.2f, 12f);
            floor.GetComponent<MeshRenderer>().sharedMaterial =
                floorMaterial;

            GameObject lightObject =
                new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1f, 0.95f, 0.85f);
            lightObject.transform.rotation =
                Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor =
                new Color(0.72f, 0.84f, 0.98f);
            RenderSettings.ambientEquatorColor =
                new Color(0.52f, 0.62f, 0.72f);
            RenderSettings.ambientGroundColor =
                new Color(0.26f, 0.31f, 0.34f);
        }

        private static void FrameCamera(GameObject character)
        {
            Bounds bounds = new Bounds(
                character.transform.position + Vector3.up,
                Vector3.one * 2f);
            Renderer[] renderers =
                character.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
            }

            float height = Mathf.Max(1.5f, bounds.size.y);
            Vector3 focus =
                bounds.center + Vector3.up * height * 0.03f;
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.60f, 0.84f, 0.96f);
            camera.fieldOfView = 38f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 100f;
            cameraObject.transform.position =
                focus + new Vector3(
                    0.35f,
                    height * 0.08f,
                    -height * 2.25f);
            cameraObject.transform.LookAt(focus);
            cameraObject.AddComponent<AudioListener>();
        }

        private static void WriteReport(
            IReadOnlyList<AnimationClip> clips)
        {
            string report =
                "KayKit animation test scene\n" +
                $"Built: {DateTime.Now:O}\n" +
                $"Character: {CharacterModelPath}\n" +
                $"Animations: {clips.Count}\n" +
                $"Scene: {ScenePath}\n" +
                $"Controller: {ControllerPath}\n\n" +
                string.Join("\n", clips.Select(clip => clip.name));
            File.WriteAllText(ReportPath, report);
            AssetDatabase.ImportAsset(
                ReportPath,
                ImportAssetOptions.ForceSynchronousImport);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            string parent =
                Path.GetDirectoryName(folder)?.Replace('\\', '/');
            string name = Path.GetFileName(folder);
            if (string.IsNullOrEmpty(parent))
            {
                throw new InvalidOperationException(
                    $"Unable to create output folder: {folder}");
            }

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
