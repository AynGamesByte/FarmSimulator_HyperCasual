from pathlib import Path

source = Path('tmp/OceanLitePreviewTask.cs').read_text(encoding='utf-8-sig')
source = source.replace('OceanLitePreviewTask', 'OceanDeformationPreviewTask')
source = source.replace('ocean-lite-request.txt', 'ocean-deformation-request.txt')
source = source.replace('ocean-lite-report.json', 'ocean-deformation-report.json')
source = source.replace('    private const string SourceRoot = "Assets/AureDevGames/Water Stylized Shader Orto & Perspective Camera/";\n', '')
source = source.replace('    private const string TextureFolder = "Assets/FarmingIsland/Textures/Water";', '    private const string PresetFolder = "Assets/FarmingIsland/Materials/Environments/WaterPresets";')
source = source.replace('        public string[] previews;', '        public string[] previews;\n        public string[] presets;\n        public float activeDistortion;')
start = source.index('            Material original = AssetDatabase.LoadAssetAtPath<Material>')
end = source.index('            Camera sourceCamera = Camera.main;', start)
source = source[:start] + '''            Material candidate = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (candidate == null) throw new Exception("User material missing.");
            if (!AssetDatabase.IsValidFolder(PresetFolder))
                AssetDatabase.CreateFolder("Assets/FarmingIsland/Materials/Environments", "WaterPresets");
            Material userOriginal = GetPreset(candidate, "UserOriginal", out bool createdOriginal);
            if (createdOriginal)
            {
                userOriginal.SetFloat("_FoamDistortion", 0f);
                AssetDatabase.SaveAssetIfDirty(userOriginal);
            }
            if (!HasSavedFloat(candidate, "_FoamDistortion"))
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

''' + source[end:]
start = source.index('            Material flatOriginal = new Material(original);')
end = source.index('            report.sceneDirtyAfter = sourceScene.isDirty;', start)
source = source[:start] + '''            var output = new List<string>();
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
''' + source[end:]
start = source.index('    private static Texture2D CopySmallTexture(')
end = source.index('    private static void AdvanceLayers(', start)
source = source[:start] + '''    private static bool HasSavedFloat(Material material, string name)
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

''' + source[end:]
assert 'CopySmallTexture' not in source
assert 'new Material(original)' not in source
assert '_FoamDistortion' in source
Path('Assets/FarmingIsland/Editor/OceanDeformationPreviewTask.cs').write_text(source, encoding='utf-8')
