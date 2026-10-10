using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class OceanLitePreviewTask
{
    private const string SourceRoot = "Assets/AureDevGames/Water Stylized Shader Orto & Perspective Camera/";
    private const string ShaderPath = "Assets/FarmingIsland/Shaders/Stylized Ocean Water Lite.shader";
    private const string MaterialPath = "Assets/FarmingIsland/Materials/Environments/StylizedOceanWater_Lite.mat";
    private const string TextureFolder = "Assets/FarmingIsland/Textures/Water";
    private static readonly string Request = Path.GetFullPath("tmp/ocean-lite-request.txt");

    [Serializable]
    private class Report
    {
        public string unityVersion;
        public string buildTarget;
        public string error;
        public bool shaderHasError;
        public string[] shaderMessages;
        public int materialPassCount;
        public string materialGuid;
        public string shaderGuid;
        public int noiseWidth;
        public int foamWidth;
        public int clonedRenderers;
        public bool sceneDirtyBefore;
        public bool sceneDirtyAfter;
        public string[] previews;
    }

    static OceanLitePreviewTask()
    {
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        File.Delete(Request);
        var report = new Report { unityVersion = Application.unityVersion, buildTarget = EditorUserBuildSettings.activeBuildTarget.ToString() };
        Scene preview = default;
        var disposableMaterials = new List<Material>();
        RenderTexture previousActive = RenderTexture.active;
        bool previousAsyncCompilation = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null) throw new Exception("New shader was not imported.");
            report.shaderHasError = ShaderUtil.ShaderHasError(shader);
            report.shaderMessages = ShaderUtil.GetShaderMessages(shader)
                .Select(m => m.severity + ": " + m.message).ToArray();
            if (report.shaderHasError) throw new Exception("Shader compilation failed.");

            Material original = AssetDatabase.LoadAssetAtPath<Material>(SourceRoot + "PresetMaterials/M_StylizedOceanWater.mat");
            if (original == null) throw new Exception("Source preset missing.");
            if (!AssetDatabase.IsValidFolder(TextureFolder))
                AssetDatabase.CreateFolder("Assets/FarmingIsland/Textures", "Water");
            Texture2D noise = CopySmallTexture(SourceRoot + "Textures/Procedural/perlinNoise.png", TextureFolder + "/OceanNoise.png");
            Texture2D foam = CopySmallTexture(SourceRoot + "Textures/Procedural/voronoiAguaSubstance2 1.png", TextureFolder + "/OceanFoam.png");

            Material candidate = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (candidate == null)
            {
                candidate = new Material(shader) { name = "StylizedOceanWater_Lite", renderQueue = 2999 };
                AssetDatabase.CreateAsset(candidate, MaterialPath);
            }
            candidate.SetTexture("_NoiseMap", noise);
            candidate.SetTexture("_FoamMap", foam);
            Color oceanColor = original.GetColor("_ShallowColor");
            candidate.SetColor("_BaseColor", oceanColor);
            Color shallowColor = oceanColor * 1.1f;
            shallowColor.a = 1f;
            candidate.SetColor("_ShallowColor", shallowColor);
            candidate.SetColor("_SpecularColor", original.GetColor("_SpecularColor"));
            candidate.SetColor("_FresnelColor", new Color(2.670157f, 2.670157f, 2.670157f, 1f));
            candidate.SetColor("_FoamColor", original.GetColor("_SurfaceFoamColor"));
            candidate.SetColor("_SecondaryFoamColor", original.GetColor("_SecondaryFoamColor"));
            candidate.SetColor("_ShoreColor", original.GetColor("_IntersectionFoamColor"));
            candidate.SetFloat("_DepthDistance", original.GetFloat("_DepthFadeDistance"));
            candidate.SetFloat("_Opacity", 1f);
            candidate.SetFloat("_NormalStrength", original.GetFloat("_NormalStrength"));
            candidate.SetFloat("_FoamStrength", 0.33f);
            candidate.SetFloat("_SecondaryFoamStrength", 0.08f);
            EditorUtility.SetDirty(candidate);
            AssetDatabase.SaveAssetIfDirty(candidate);
            report.materialGuid = AssetDatabase.AssetPathToGUID(MaterialPath);
            report.shaderGuid = AssetDatabase.AssetPathToGUID(ShaderPath);
            report.materialPassCount = candidate.passCount;
            report.noiseWidth = noise.width;
            report.foamWidth = foam.width;

            Camera sourceCamera = Camera.main;
            GameObject sourceWater = GameObject.Find("Water");
            if (sourceCamera == null || sourceWater == null) throw new Exception("Scene camera/Water missing.");
            Scene sourceScene = sourceWater.scene;
            report.sceneDirtyBefore = sourceScene.isDirty;
            var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(r => r.gameObject.scene == sourceScene && r.enabled && r.gameObject.activeInHierarchy
                    && r.gameObject != sourceWater && Vector3.Distance(r.bounds.center, sourceCamera.transform.position) < 100f)
                .ToArray();
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(l => l.gameObject.scene == sourceScene && l.enabled && l.type == LightType.Directional).ToArray();
            preview = EditorSceneManager.NewPreviewScene();
            foreach (MeshRenderer source in renderers)
            {
                MeshFilter mesh = source.GetComponent<MeshFilter>();
                if (mesh == null || mesh.sharedMesh == null) continue;
                var copy = new GameObject(source.name, typeof(MeshFilter), typeof(MeshRenderer));
                SceneManager.MoveGameObjectToScene(copy, preview);
                copy.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                copy.transform.localScale = source.transform.lossyScale;
                copy.layer = source.gameObject.layer;
                copy.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                MeshRenderer renderer = copy.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = source.sharedMaterials;
                renderer.shadowCastingMode = source.shadowCastingMode;
                renderer.receiveShadows = source.receiveShadows;
                report.clonedRenderers++;
            }
            foreach (Light source in lights)
            {
                var go = new GameObject("Preview sun", typeof(Light));
                SceneManager.MoveGameObjectToScene(go, preview);
                go.transform.rotation = source.transform.rotation;
                Light light = go.GetComponent<Light>();
                light.type = source.type;
                light.color = source.color;
                light.intensity = source.intensity;
                light.shadows = source.shadows;
            }
            var water = new GameObject("Preview water", typeof(MeshFilter), typeof(MeshRenderer));
            SceneManager.MoveGameObjectToScene(water, preview);
            water.transform.SetPositionAndRotation(sourceWater.transform.position, sourceWater.transform.rotation);
            water.transform.localScale = sourceWater.transform.lossyScale;
            water.GetComponent<MeshFilter>().sharedMesh = sourceWater.GetComponent<MeshFilter>().sharedMesh;
            MeshRenderer waterRenderer = water.GetComponent<MeshRenderer>();
            waterRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var cameraObject = new GameObject("Preview camera", typeof(Camera), typeof(Skybox));
            SceneManager.MoveGameObjectToScene(cameraObject, preview);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.enabled = false;
            camera.scene = preview;
            camera.aspect = 16f / 9f;
            camera.allowMSAA = false;
            camera.allowHDR = false;
            camera.fieldOfView = 60f;
            cameraObject.GetComponent<Skybox>().material = RenderSettings.skybox;
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.requiresDepthTexture = true;
            if (sourceCamera.TryGetComponent<UniversalAdditionalCameraData>(out var sourceData))
            {
                cameraData.renderPostProcessing = sourceData.renderPostProcessing;
                cameraData.volumeLayerMask = sourceData.volumeLayerMask;
            }

            Material flatOriginal = new Material(original);
            disposableMaterials.Add(flatOriginal);
            foreach (string property in new[] { "_WaveStepness", "_WaveSteepness", "_WaveSpeed", "_NormalSpeed", "_SurfaceFoamSpeed", "_IntersectionFoamSpeed", "_SurfaceFoamDistorsion" })
                if (flatOriginal.HasProperty(property)) flatOriginal.SetFloat(property, 0f);
            Material moving = new Material(candidate);
            disposableMaterials.Add(moving);
            Material stationary = new Material(candidate);
            disposableMaterials.Add(stationary);
            var output = new List<string>();
            Vector3 oceanTarget = new Vector3(-60f, sourceWater.transform.position.y, -60f);
            camera.orthographic = false;
            camera.transform.position = oceanTarget + new Vector3(0f, 8f, -15f);
            camera.transform.LookAt(oceanTarget);
            waterRenderer.sharedMaterial = flatOriginal;
            output.Add(Render(camera, "tmp/ocean-lite-original.png"));
            waterRenderer.sharedMaterial = stationary;
            output.Add(Render(camera, "tmp/ocean-lite-preview.png"));
            AdvanceLayers(moving, 8f);
            waterRenderer.sharedMaterial = moving;
            output.Add(Render(camera, "tmp/ocean-lite-scrolled.png"));

            camera.transform.position = new Vector3(-10f, 9f, -22f);
            camera.transform.LookAt(new Vector3(0f, sourceWater.transform.position.y, 0f));
            waterRenderer.sharedMaterial = stationary;
            output.Add(Render(camera, "tmp/ocean-lite-shore.png"));
            camera.orthographic = true;
            camera.orthographicSize = 15f;
            camera.transform.position = new Vector3(-16f, 24f, -28f);
            camera.transform.LookAt(new Vector3(0f, sourceWater.transform.position.y, 0f));
            output.Add(Render(camera, "tmp/ocean-lite-orthographic.png"));
            report.previews = output.ToArray();
            report.sceneDirtyAfter = sourceScene.isDirty;
            report.shaderHasError = ShaderUtil.ShaderHasError(shader);
            report.shaderMessages = ShaderUtil.GetShaderMessages(shader)
                .Select(m => m.severity + ": " + m.message).ToArray();
        }
        catch (Exception ex)
        {
            report.error = ex.ToString();
        }
        finally
        {
            RenderTexture.active = previousActive;
            ShaderUtil.allowAsyncCompilation = previousAsyncCompilation;
            foreach (Material material in disposableMaterials) Object.DestroyImmediate(material);
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            File.WriteAllText(Path.GetFullPath("tmp/ocean-lite-report.json"), JsonUtility.ToJson(report, true));
        }
    }

    private static Texture2D CopySmallTexture(string source, string target)
    {
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(target) == null && !AssetDatabase.CopyAsset(source, target))
            throw new Exception("Could not copy texture: " + source);
        var importer = (TextureImporter)AssetImporter.GetAtPath(target);
        importer.maxTextureSize = 512;
        importer.sRGBTexture = false;
        importer.isReadable = false;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Bilinear;
        foreach (string platform in new[] { "WebGL", "Standalone" })
        {
            var settings = importer.GetPlatformTextureSettings(platform);
            settings.overridden = true;
            settings.maxTextureSize = 512;
            settings.format = TextureImporterFormat.Automatic;
            settings.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(settings);
        }
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(target);
    }

    private static void AdvanceLayers(Material material, float seconds)
    {
        foreach (string property in new[] { "_NoiseScrollA", "_NoiseScrollB", "_FoamScrollA", "_FoamScrollB" })
        {
            Vector4 scroll = material.GetVector(property);
            scroll.z += scroll.x * seconds;
            scroll.w += scroll.y * seconds;
            material.SetVector(property, scroll);
        }
    }

    private static string Render(Camera camera, string path)
    {
        RenderTexture target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
        Texture2D image = null;
        RenderTexture previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            // Warm up the renderer after changing a material/shader in the same editor update.
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.GetFullPath(path), image.EncodeToPNG());
            return path;
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            if (image != null) Object.DestroyImmediate(image);
            RenderTexture.ReleaseTemporary(target);
        }
    }
}
