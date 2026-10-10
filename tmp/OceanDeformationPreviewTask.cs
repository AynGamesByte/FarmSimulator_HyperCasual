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
internal static class OceanDeformationPreviewTask
{
    private const string ShaderPath = "Assets/FarmingIsland/Shaders/Stylized Ocean Water Lite.shader";
    private const string MaterialPath = "Assets/FarmingIsland/Materials/Environments/StylizedOceanWater_Lite.mat";
    private const string PresetFolder = "Assets/FarmingIsland/Materials/Environments/WaterPresets";
    private static readonly string Request = Path.GetFullPath("tmp/ocean-deformation-request.txt");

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
        public string[] presets;
        public float activeDistortion;
    }

    static OceanDeformationPreviewTask()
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

            Material candidate = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (candidate == null) throw new Exception("User material missing.");
            if (!AssetDatabase.IsValidFolder(PresetFolder))
                AssetDatabase.CreateFolder("Assets/FarmingIsland/Materials/Environments", "WaterPresets");
            Material userOriginal = GetPreset(candidate, "UserOriginal", out bool createdOriginal);
            if (createdOriginal)
            {
                userOriginal.SetFloat("_FoamDistortion", 0f);
                AssetDatabase.SaveAssetIfDirty(userOriginal);
            }
            if (createdOriginal || !HasSavedFloat(candidate, "_FoamDistortion"))
            {
                candidate.SetFloat("_FoamDistortion", 0.075f);
                EditorUtility.SetDirty(candidate);
                AssetDatabase.SaveAssetIfDirty(candidate);
            }
            Material calm = GetPreset(userOriginal, "Calm", out bool createdCalm);
            Material tropical = GetPreset(userOriginal, "Tropical", out bool createdTropical);
            Material roblox = GetPreset(userOriginal, "Roblox", out bool createdRoblox);
            if (createdCalm) Configure(calm, 0);
            if (createdTropical) Configure(tropical, 1);
            if (createdRoblox) Configure(roblox, 2);
            foreach (Material preset in new[] { calm, tropical, roblox })
                AssetDatabase.SaveAssetIfDirty(preset);
            report.presets = new[] { userOriginal, calm, tropical, roblox }
                .Select(AssetDatabase.GetAssetPath).ToArray();
            report.materialGuid = AssetDatabase.AssetPathToGUID(MaterialPath);
            report.shaderGuid = AssetDatabase.AssetPathToGUID(ShaderPath);
            report.materialPassCount = candidate.passCount;
            report.noiseWidth = candidate.GetTexture("_NoiseMap").width;
            report.foamWidth = candidate.GetTexture("_FoamMap").width;
            report.activeDistortion = candidate.GetFloat("_FoamDistortion");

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

            var output = new List<string>();
            Vector3 oceanTarget = new Vector3(-60f, sourceWater.transform.position.y, -60f);
            camera.orthographic = false;
            camera.transform.position = oceanTarget + new Vector3(0f, 8f, -15f);
            camera.transform.LookAt(oceanTarget);
            foreach (Material preset in new[] { userOriginal, candidate, calm, tropical, roblox })
            {
                var renderMaterial = new Material(preset);
                disposableMaterials.Add(renderMaterial);
                waterRenderer.sharedMaterial = renderMaterial;
                output.Add(Render(camera, "tmp/ocean-presets-" + preset.name + ".png"));
            }

            // Isolate the deformation: fixed foam UVs, no glints or changing shore masks.
            Material deforming = new Material(candidate);
            disposableMaterials.Add(deforming);
            deforming.SetFloat("_NormalStrength", 0f);
            deforming.SetColor("_SpecularColor", Color.clear);
            deforming.SetFloat("_ShoreStrength", 0f);
            deforming.SetFloat("_SecondaryFoamStrength", 0f);
            deforming.SetFloat("_FoamStrength", 0.2f);
            foreach (string property in new[] { "_FoamScrollA", "_FoamScrollB" })
            {
                Vector4 scroll = deforming.GetVector(property);
                scroll.x = scroll.y = 0f;
                deforming.SetVector(property, scroll);
            }
            Material disabled = new Material(deforming);
            disposableMaterials.Add(disabled);
            disabled.SetFloat("_FoamDistortion", 0f);
            waterRenderer.sharedMaterial = disabled;
            output.Add(Render(camera, "tmp/ocean-deformation-disabled-00.png"));
            AdvanceLayers(disabled, 12f);
            output.Add(Render(camera, "tmp/ocean-deformation-disabled-12.png"));
            for (int frame = 0; frame < 13; frame++)
            {
                Material phased = new Material(deforming);
                disposableMaterials.Add(phased);
                AdvanceLayers(phased, frame);
                waterRenderer.sharedMaterial = phased;
                output.Add(Render(camera, "tmp/ocean-deformation-frame-" + frame.ToString("00") + ".png"));
            }
            camera.transform.position = new Vector3(-10f, 9f, -22f);
            camera.transform.LookAt(new Vector3(0f, sourceWater.transform.position.y, 0f));
            var shoreMaterial = new Material(tropical);
            disposableMaterials.Add(shoreMaterial);
            waterRenderer.sharedMaterial = shoreMaterial;
            output.Add(Render(camera, "tmp/ocean-presets-shore.png"));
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
            File.WriteAllText(Path.GetFullPath("tmp/ocean-deformation-report.json"), JsonUtility.ToJson(report, true));
        }
    }

    private static bool HasSavedFloat(Material material, string name)
    {
        var properties = new SerializedObject(material).FindProperty("m_SavedProperties.m_Floats");
        for (int i = 0; i < properties.arraySize; i++)
            if (properties.GetArrayElementAtIndex(i).FindPropertyRelative("first").stringValue == name)
                return true;
        return false;
    }

    private static Material GetPreset(Material source, string suffix, out bool created)
    {
        string path = PresetFolder + "/StylizedOceanWater_" + suffix + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        created = material == null;
        if (created)
        {
            material = new Material(source) { name = "StylizedOceanWater_" + suffix };
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    private static void Configure(Material material, int style)
    {
        if (style == 0)
        {
            material.SetColor("_BaseColor", new Color(0.1f, 0.62f, 0.78f, 1f));
            material.SetColor("_ShallowColor", new Color(0.45f, 0.85f, 0.95f, 1f));
            material.SetVector("_FoamSize", new Vector4(24f, 30f, 0f, 0f));
            material.SetVector("_FoamScrollA", new Vector4(0.009f, 0.006f, -0.14f, 1f));
            material.SetVector("_FoamScrollB", new Vector4(-0.003f, 0.004f, 0.28f, 0.43f));
            material.SetVector("_NoiseScrollA", new Vector4(0.008f, 0.005f, 0f, 0f));
            material.SetVector("_NoiseScrollB", new Vector4(-0.006f, 0.01f, 0.37f, 0.61f));
            material.SetFloat("_FoamDistortion", 0.045f);
            material.SetFloat("_FoamStrength", 0.09f);
            material.SetFloat("_SecondaryFoamStrength", 0.05f);
            material.SetFloat("_NormalStrength", 0.7f);
            material.SetFloat("_SpecularPower", 72f);
            material.SetColor("_SpecularColor", new Color(1f, 1f, 1f, 0.2f));
            material.SetFloat("_FresnelStrength", 0.025f);
            material.SetFloat("_ShoreStrength", 0.75f);
        }
        else if (style == 1)
        {
            material.SetColor("_BaseColor", new Color(0.025f, 0.61f, 0.82f, 1f));
            material.SetColor("_ShallowColor", new Color(0.2f, 0.86f, 0.94f, 1f));
            material.SetVector("_FoamSize", new Vector4(19f, 24f, 0f, 0f));
            material.SetVector("_FoamScrollA", new Vector4(0.014f, 0.009f, -0.14f, 1f));
            material.SetVector("_FoamScrollB", new Vector4(-0.006f, 0.004f, 0.28f, 0.43f));
            material.SetVector("_NoiseScrollA", new Vector4(0.013f, 0.009f, 0f, 0f));
            material.SetVector("_NoiseScrollB", new Vector4(-0.01f, 0.016f, 0.37f, 0.61f));
            material.SetFloat("_FoamDistortion", 0.09f);
            material.SetFloat("_FoamStrength", 0.16f);
            material.SetFloat("_SecondaryFoamStrength", 0.09f);
            material.SetFloat("_NormalStrength", 1.1f);
            material.SetFloat("_SpecularPower", 96f);
            material.SetColor("_SpecularColor", new Color(1f, 1f, 1f, 0.28f));
            material.SetFloat("_FresnelStrength", 0.04f);
            material.SetFloat("_ShoreStrength", 0.85f);
            material.SetFloat("_ShoreWidth", 0.7f);
        }
        else
        {
            material.SetColor("_BaseColor", new Color(0f, 0.43f, 0.82f, 1f));
            material.SetColor("_ShallowColor", new Color(0.1f, 0.72f, 0.94f, 1f));
            material.SetColor("_FoamColor", new Color(1f, 1.25f, 1.32f, 1f));
            material.SetVector("_FoamSize", new Vector4(14f, 20f, 0f, 0f));
            material.SetVector("_FoamScrollA", new Vector4(0.022f, 0.013f, -0.14f, 1f));
            material.SetVector("_FoamScrollB", new Vector4(-0.009f, 0.006f, 0.28f, 0.43f));
            material.SetFloat("_FoamDistortion", 0.13f);
            material.SetFloat("_FoamStrength", 0.24f);
            material.SetFloat("_SecondaryFoamStrength", 0.04f);
            material.SetFloat("_NormalStrength", 0.55f);
            material.SetFloat("_SpecularPower", 80f);
            material.SetColor("_SpecularColor", new Color(1f, 1f, 1f, 0.16f));
            material.SetFloat("_FresnelStrength", 0.02f);
            material.SetFloat("_ShoreStrength", 1f);
            material.SetFloat("_ShoreWidth", 0.65f);
        }
        EditorUtility.SetDirty(material);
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
