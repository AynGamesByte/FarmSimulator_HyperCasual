#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using CryingSnow.FarmingIsland.DebugTools;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland.EditorTools
{
    public static class CuteCharacterAnimationTestSceneBuilder
    {
        private const string AnimationFolder =
            "Assets/ithappy/Cute_Characters/Animations/Animations";
        private const string CharacterPrefabPath =
            "Assets/ithappy/Cute_Characters/Prefabs/Base_Model.prefab";
        private const string OutputFolder =
            "Assets/FarmingIsland/Generated/CuteCharacterAnimationTest";
        private const string ControllerPath =
            OutputFolder + "/CuteCharacterAnimationPreview.controller";
        private const string FloorMaterialPath =
            OutputFolder + "/AnimationTestFloor.mat";
        private const string ScenePath =
            "Assets/FarmingIsland/Scenes/CuteCharacterAnimationTest.unity";
        private const string ReportPath = OutputFolder + "/BuildReport.txt";

        [MenuItem("Tools/Farming Island/Build Cute Character Animation Test Scene")]
        public static void Build()
        {
            EnsureFolder(OutputFolder);
            AnimationClip[] clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { AnimationFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
                .Select(AssetDatabase.LoadAssetAtPath<AnimationClip>)
                .Where(clip => clip != null)
                .OrderBy(clip => clip.name, StringComparer.Ordinal)
                .ToArray();
            if (clips.Length == 0)
                throw new InvalidOperationException($"No animation clips found in {AnimationFolder}.");

            AnimatorController controller = BuildController(clips);
            Material floorMaterial = BuildFloorMaterial();
            GameObject characterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefabPath);
            if (characterPrefab == null)
                throw new InvalidOperationException($"Character prefab not found at {CharacterPrefabPath}.");

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(testScene);
            try
            {
                CreateEnvironment(floorMaterial);
                GameObject character = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab, testScene);
                character.name = "CuteCharacter_AnimationPreview";
                character.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));

                Animator animator = character.GetComponentInChildren<Animator>(true);
                if (animator == null)
                    animator = character.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                CuteCharacterAnimationPreview preview =
                    character.AddComponent<CuteCharacterAnimationPreview>();
                preview.Configure(animator);

                FrameCamera(character);
                EditorSceneManager.MarkSceneDirty(testScene);
                EditorSceneManager.SaveScene(testScene, ScenePath);
            }
            finally
            {
                EditorSceneManager.CloseScene(testScene, true);
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    SceneManager.SetActiveScene(previousActiveScene);
            }

            string report =
                $"Cute Character animation test scene\n" +
                $"Built {DateTime.Now:O}\n" +
                $"Character: {CharacterPrefabPath}\n" +
                $"Animations: {clips.Length}\n" +
                $"Scene: {ScenePath}\n" +
                $"Controller: {ControllerPath}\n";
            File.WriteAllText(ReportPath, report);
            AssetDatabase.ImportAsset(ReportPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
            Debug.Log($"Cute Character animation test scene built with {clips.Length} clips: {ScenePath}");
        }

        private static AnimatorController BuildController(AnimationClip[] clips)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
                AssetDatabase.DeleteAsset(ControllerPath);

            AnimatorController controller =
                AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState defaultState = null;
            for (int index = 0; index < clips.Length; index++)
            {
                Vector3 position = new Vector3(
                    260f + index % 4 * 260f,
                    80f + index / 4 * 80f,
                    0f);
                AnimatorState state = stateMachine.AddState(clips[index].name, position);
                state.motion = clips[index];
                state.writeDefaultValues = true;
                if (clips[index].name.IndexOf("Idle_Relaxed", StringComparison.OrdinalIgnoreCase) >= 0)
                    defaultState = state;
            }

            stateMachine.defaultState = defaultState ?? stateMachine.states[0].state;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static Material BuildFloorMaterial()
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(FloorMaterialPath);
            if (existing != null)
                return existing;

            Shader shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("No suitable floor shader found.");

            Material material = new Material(shader)
            {
                name = "Animation Test Floor",
                color = new Color(0.36f, 0.68f, 0.42f)
            };
            AssetDatabase.CreateAsset(material, FloorMaterialPath);
            return material;
        }

        private static void CreateEnvironment(Material floorMaterial)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0f, -0.12f, 0f);
            floor.transform.localScale = new Vector3(12f, 0.2f, 12f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;

            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1f, 0.95f, 0.85f);
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.84f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.62f, 0.72f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.31f, 0.34f);
        }

        private static void FrameCamera(GameObject character)
        {
            Bounds bounds = new Bounds(character.transform.position + Vector3.up, Vector3.one * 2f);
            Renderer[] renderers = character.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers.Skip(1))
                    bounds.Encapsulate(renderer.bounds);
            }

            float height = Mathf.Max(1.5f, bounds.size.y);
            Vector3 focus = bounds.center + Vector3.up * height * 0.03f;
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.60f, 0.84f, 0.96f);
            camera.fieldOfView = 38f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 100f;
            cameraObject.transform.position = focus + new Vector3(0.35f, height * 0.08f, -height * 2.25f);
            cameraObject.transform.LookAt(focus);
            cameraObject.AddComponent<AudioListener>();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            string name = Path.GetFileName(folder);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        [InitializeOnLoadMethod]
        private static void BuildOnceOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    (File.Exists(ReportPath) && File.Exists(ScenePath) && File.Exists(ControllerPath)))
                    return;

                try
                {
                    Build();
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
