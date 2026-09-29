// Legacy generator. Enable only after restoring the ProBuilder package.
#if UNITY_EDITOR && FARMING_ISLAND_PROBUILDER_BUILDERS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace CryingSnow.FarmingIsland.EditorTools
{
    public static class SegmentedTreeContentBuilder
    {
        private const string OutputRoot = "Assets/FarmingIsland/Generated/SegmentedTrees";
        private const string PrefabFolder = OutputRoot + "/Prefabs";
        private const string PreviewFolder = OutputRoot + "/Previews";
        private const string MaterialFolder = OutputRoot + "/Materials";
        private const string TreeMaterialPath = MaterialFolder + "/SegmentedTree_Studs.mat";
        private const string PalettePath = "Assets/FarmingIsland/Materials/Palette.mat";
        private const string StudNormalPath = "Assets/FarmingIsland/Textures/Islands/Stud.png";
        private const string StudShaderPath = "Assets/FarmingIsland/Shaders/Palette Tree Studs Lit.shader";
        private const string WoodPath = "Assets/FarmingIsland/Resources/Items/Wood.asset";
        private const string VersionPath = OutputRoot + "/GeneratedVersion.txt";
        private const int Version = 4;

        private const int GreenLightX = 53;
        private const int GreenLightY = 13;
        private const int GreenX = 53;
        private const int GreenY = 11;
        private const int GreenDarkX = 53;
        private const int GreenDarkY = 9;
        private const int WoodLightX = 23;
        private const int WoodLightY = 15;
        private const int WoodX = 23;
        private const int WoodY = 13;
        private const int WoodDarkX = 23;
        private const int WoodDarkY = 11;
        private const int CutWoodX = 31;
        private const int CutWoodY = 15;

        private static readonly string[] SectionNames =
        {
            "Top",
            "Top2",
            "Middle",
            "Middle2",
            "Bottom"
        };

        private sealed class TreeBuild
        {
            public GameObject Root;
            public Transform Visual;
            public readonly Transform[] Sections = new Transform[5];
            public Transform Stump;
            public int CubeCount;
        }

        [MenuItem("Tools/Farming Island/Build Segmented ProBuilder Trees")]
        public static void Build()
        {
            Material paletteSource = AssetDatabase.LoadAssetAtPath<Material>(PalettePath);
            Texture2D studNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(StudNormalPath);
            Shader studShader = AssetDatabase.LoadAssetAtPath<Shader>(StudShaderPath);
            ItemData wood = AssetDatabase.LoadAssetAtPath<ItemData>(WoodPath);
            if (paletteSource == null)
                throw new InvalidOperationException($"Palette material was not found at {PalettePath}");
            if (studNormal == null)
                throw new InvalidOperationException($"Stud normal map was not found at {StudNormalPath}");
            if (studShader == null)
                throw new InvalidOperationException($"Tree stud shader was not found at {StudShaderPath}");
            if (wood == null)
                throw new InvalidOperationException($"Wood item was not found at {WoodPath}");

            EnsureFolder("Assets/FarmingIsland/Generated");
            EnsureFolder(OutputRoot);
            EnsureFolder(PrefabFolder);
            EnsureFolder(PreviewFolder);
            EnsureFolder(MaterialFolder);

            Material treeMaterial = CreateOrUpdateTreeMaterial(paletteSource, studNormal, studShader);

            var builds = new List<TreeBuild>
            {
                BuildPyramidPine(treeMaterial),
                BuildClassicBlock(treeMaterial),
                BuildTieredCedar(treeMaterial),
                BuildCrossOak(treeMaterial),
                BuildColumnPoplar(treeMaterial),
                BuildWideCanopy(treeMaterial)
            };

            string generationSummary = string.Join(
                "\n",
                builds.Select(item => $"{item.Root.name}: {item.CubeCount} cubes"));

            foreach (TreeBuild build in builds)
            {
                FinalizeSectionPivots(build);
                ConfigureResourceNode(build, wood);
                string prefabPath = $"{PrefabFolder}/{build.Root.name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(build.Root, prefabPath);
                UnityEngine.Object.DestroyImmediate(build.Root);
            }

            File.WriteAllText(
                VersionPath,
                $"Segmented ProBuilder Trees version {Version}\nGenerated {DateTime.Now:O}\n" +
                generationSummary + "\n");
            AssetDatabase.ImportAsset(VersionPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            BuildPreviewScene();
            ValidateGeneratedContent();

            Debug.Log(
                $"Built {builds.Count} segmented ProBuilder tree prefabs in {PrefabFolder}. " +
                $"Every tree contains Top, Top2, Middle, Middle2, Bottom and persistent Stump parts.");
        }

        private static Material CreateOrUpdateTreeMaterial(
            Material paletteSource,
            Texture2D studNormal,
            Shader studShader)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(TreeMaterialPath);
            if (material == null)
            {
                material = new Material(studShader)
                {
                    name = "SegmentedTree_Studs"
                };
                AssetDatabase.CreateAsset(material, TreeMaterialPath);
            }
            else
            {
                material.shader = studShader;
            }

            Texture paletteTexture = paletteSource.GetTexture("_BaseMap") ?? paletteSource.mainTexture;
            material.SetTexture("_BaseMap", paletteTexture);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_StudNormalMap", studNormal);
            material.SetFloat("_StudPatternSize", 2.4f);
            material.SetFloat("_StudStrength", 1.35f);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.16f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static TreeBuild BeginTree(string name)
        {
            var build = new TreeBuild();
            build.Root = new GameObject(name);
            build.Root.layer = 9;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(build.Root.transform, false);
            build.Visual = visual.transform;

            for (int i = 0; i < SectionNames.Length; i++)
            {
                var section = new GameObject(SectionNames[i]);
                section.transform.SetParent(build.Visual, false);
                build.Sections[i] = section.transform;
            }

            var stump = new GameObject("Stump");
            stump.transform.SetParent(build.Visual, false);
            build.Stump = stump.transform;
            return build;
        }

        private static TreeBuild BuildPyramidPine(Material palette)
        {
            TreeBuild b = BeginTree("SegmentedTree_01_PyramidPine");
            AddTrunkStack(b, palette, 0.46f, new[] { 0.85f, 0.74f, 0.68f, 0.60f, 0.52f });
            AddCube(b, 4, "Crown_Lower", new Vector3(0, 1.52f, 0), new Vector3(1.78f, 0.48f, 1.78f), palette, GreenX, GreenY);
            AddCube(b, 3, "Crown_LowerMid", new Vector3(0, 2.08f, 0), new Vector3(1.48f, 0.46f, 1.48f), palette, GreenDarkX, GreenDarkY);
            AddCube(b, 2, "Crown_Middle", new Vector3(0, 2.61f, 0), new Vector3(1.16f, 0.44f, 1.16f), palette, GreenX, GreenY);
            AddCube(b, 1, "Crown_Upper", new Vector3(0, 3.10f, 0), new Vector3(0.84f, 0.42f, 0.84f), palette, GreenLightX, GreenLightY);
            AddCube(b, 0, "Crown_Top", new Vector3(0, 3.52f, 0), new Vector3(0.48f, 0.42f, 0.48f), palette, GreenLightX, GreenLightY);
            return b;
        }

        private static TreeBuild BuildClassicBlock(Material palette)
        {
            TreeBuild b = BeginTree("SegmentedTree_02_ClassicBlock");
            AddTrunkStack(b, palette, 0.44f, new[] { 0.82f, 0.70f, 0.63f, 0.55f, 0.48f });
            AddCube(b, 4, "Leaves_Lower", new Vector3(0, 1.63f, 0), new Vector3(1.34f, 0.70f, 1.34f), palette, GreenDarkX, GreenDarkY);
            AddCube(b, 3, "Leaves_LowerMid", new Vector3(0, 2.19f, 0), new Vector3(1.55f, 0.62f, 1.55f), palette, GreenX, GreenY);
            AddCube(b, 2, "Leaves_Middle", new Vector3(0, 2.69f, 0), new Vector3(1.42f, 0.56f, 1.42f), palette, GreenLightX, GreenLightY);
            AddCube(b, 1, "Leaves_Upper", new Vector3(0, 3.10f, 0), new Vector3(1.12f, 0.52f, 1.12f), palette, GreenX, GreenY);
            AddCube(b, 0, "Leaves_Top", new Vector3(0, 3.48f, 0), new Vector3(0.76f, 0.48f, 0.76f), palette, GreenLightX, GreenLightY);
            return b;
        }

        private static TreeBuild BuildTieredCedar(Material palette)
        {
            TreeBuild b = BeginTree("SegmentedTree_03_TieredCedar");
            AddTrunkStack(b, palette, 0.40f, new[] { 0.82f, 0.72f, 0.65f, 0.58f, 0.50f });
            AddCube(b, 4, "Tier_Low", new Vector3(0, 1.48f, 0), new Vector3(1.65f, 0.38f, 1.25f), palette, GreenDarkX, GreenDarkY);
            AddCube(b, 3, "Tier_Low2", new Vector3(0, 1.98f, 0), new Vector3(1.34f, 0.38f, 1.62f), palette, GreenX, GreenY);
            AddCube(b, 2, "Tier_Mid", new Vector3(0, 2.47f, 0), new Vector3(1.54f, 0.38f, 1.14f), palette, GreenLightX, GreenLightY);
            AddCube(b, 1, "Tier_High", new Vector3(0, 2.96f, 0), new Vector3(1.12f, 0.38f, 1.34f), palette, GreenX, GreenY);
            AddCube(b, 0, "Tier_Top", new Vector3(0, 3.42f, 0), new Vector3(0.66f, 0.60f, 0.66f), palette, GreenLightX, GreenLightY);
            return b;
        }

        private static TreeBuild BuildCrossOak(Material palette)
        {
            TreeBuild b = BeginTree("SegmentedTree_04_CrossOak");
            AddTrunkStack(b, palette, 0.48f, new[] { 0.84f, 0.72f, 0.64f, 0.56f, 0.48f });
            AddCube(b, 4, "LowerCore", new Vector3(0, 1.56f, 0), new Vector3(1.18f, 0.56f, 1.18f), palette, GreenDarkX, GreenDarkY);
            AddCube(b, 3, "LowerLeft", new Vector3(-0.72f, 2.10f, 0), new Vector3(0.76f, 0.66f, 0.90f), palette, GreenX, GreenY);
            AddCube(b, 3, "LowerRight", new Vector3(0.72f, 2.10f, 0), new Vector3(0.76f, 0.66f, 0.90f), palette, GreenLightX, GreenLightY);
            AddCube(b, 2, "MiddleFront", new Vector3(0, 2.53f, -0.62f), new Vector3(0.90f, 0.72f, 0.76f), palette, GreenX, GreenY);
            AddCube(b, 2, "MiddleBack", new Vector3(0, 2.53f, 0.62f), new Vector3(0.90f, 0.72f, 0.76f), palette, GreenDarkX, GreenDarkY);
            AddCube(b, 1, "UpperCross", new Vector3(0, 2.94f, 0), new Vector3(1.44f, 0.60f, 0.96f), palette, GreenLightX, GreenLightY);
            AddCube(b, 0, "TopCap", new Vector3(0, 3.47f, 0), new Vector3(0.70f, 0.60f, 0.70f), palette, GreenLightX, GreenLightY);
            return b;
        }

        private static TreeBuild BuildColumnPoplar(Material palette)
        {
            TreeBuild b = BeginTree("SegmentedTree_05_ColumnPoplar");
            AddTrunkStack(b, palette, 0.42f, new[] { 0.86f, 0.74f, 0.66f, 0.58f, 0.50f });
            AddCube(b, 4, "Column_Lower", new Vector3(0, 1.60f, 0), new Vector3(0.96f, 0.82f, 0.96f), palette, GreenDarkX, GreenDarkY);
            AddCube(b, 3, "Column_LowerMid", new Vector3(0, 2.18f, 0), new Vector3(1.06f, 0.78f, 1.06f), palette, GreenX, GreenY);
            AddCube(b, 2, "Column_Middle", new Vector3(0, 2.73f, 0), new Vector3(0.96f, 0.76f, 0.96f), palette, GreenLightX, GreenLightY);
            AddCube(b, 1, "Column_Upper", new Vector3(0, 3.25f, 0), new Vector3(0.82f, 0.72f, 0.82f), palette, GreenX, GreenY);
            AddCube(b, 0, "Column_Top", new Vector3(0, 3.76f, 0), new Vector3(0.62f, 0.62f, 0.62f), palette, GreenLightX, GreenLightY);
            return b;
        }

        private static TreeBuild BuildWideCanopy(Material palette)
        {
            TreeBuild b = BeginTree("SegmentedTree_06_WideCanopy");
            AddTrunkStack(b, palette, 0.50f, new[] { 0.86f, 0.74f, 0.66f, 0.58f, 0.50f });
            AddCube(b, 4, "CanopyCore", new Vector3(0, 1.61f, 0), new Vector3(1.35f, 0.52f, 1.25f), palette, GreenDarkX, GreenDarkY);
            AddCube(b, 3, "CanopyLeft", new Vector3(-0.77f, 2.14f, 0), new Vector3(0.95f, 0.58f, 1.30f), palette, GreenX, GreenY);
            AddCube(b, 3, "CanopyRight", new Vector3(0.77f, 2.14f, 0), new Vector3(0.95f, 0.58f, 1.30f), palette, GreenLightX, GreenLightY);
            AddCube(b, 2, "CanopyFront", new Vector3(0, 2.50f, -0.64f), new Vector3(1.46f, 0.58f, 0.75f), palette, GreenX, GreenY);
            AddCube(b, 2, "CanopyBack", new Vector3(0, 2.50f, 0.64f), new Vector3(1.46f, 0.58f, 0.75f), palette, GreenDarkX, GreenDarkY);
            AddCube(b, 1, "CanopyUpper", new Vector3(0, 2.91f, 0), new Vector3(1.55f, 0.58f, 1.35f), palette, GreenLightX, GreenLightY);
            AddCube(b, 0, "CanopyTop", new Vector3(0, 3.40f, 0), new Vector3(0.92f, 0.58f, 0.92f), palette, GreenLightX, GreenLightY);
            return b;
        }

        private static void AddTrunkStack(TreeBuild b, Material palette, float width, float[] heights)
        {
            float stumpHeight = 0.32f;
            AddCubeToParent(b, b.Stump, "StumpBlock", new Vector3(0, stumpHeight * 0.5f, 0), new Vector3(width * 1.12f, stumpHeight, width * 1.12f), palette, WoodDarkX, WoodDarkY);
            AddCubeToParent(b, b.Stump, "CutSurface", new Vector3(0, stumpHeight + 0.012f, 0), new Vector3(width * 0.95f, 0.025f, width * 0.95f), palette, CutWoodX, CutWoodY);

            float y = stumpHeight;
            for (int section = 4; section >= 0; section--)
            {
                float height = heights[4 - section];
                AddCube(
                    b,
                    section,
                    $"Trunk_{SectionNames[section]}",
                    new Vector3(0, y + height * 0.5f, 0),
                    new Vector3(width, height, width),
                    palette,
                    section % 2 == 0 ? WoodX : WoodLightX,
                    section % 2 == 0 ? WoodY : WoodLightY);
                y += height;
            }
        }

        private static void AddCube(
            TreeBuild build,
            int section,
            string name,
            Vector3 worldLocalPosition,
            Vector3 size,
            Material palette,
            int paletteX,
            int paletteY)
        {
            AddCubeToParent(build, build.Sections[section], name, worldLocalPosition, size, palette, paletteX, paletteY);
        }

        private static void AddCubeToParent(
            TreeBuild build,
            Transform parent,
            string name,
            Vector3 worldLocalPosition,
            Vector3 size,
            Material palette,
            int paletteX,
            int paletteY)
        {
            ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            mesh.name = name;
            mesh.transform.SetParent(parent, false);
            mesh.transform.localPosition = worldLocalPosition;
            mesh.transform.localRotation = Quaternion.identity;
            mesh.transform.localScale = Vector3.one;
            MeshRenderer meshRenderer = mesh.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = palette;

            Vector2 uv = PaletteUV(paletteX, paletteY);
            mesh.textures = Enumerable.Repeat(uv, mesh.vertexCount).ToArray();
            foreach (Face face in mesh.faces)
                face.manualUV = true;
            mesh.ToMesh();
            mesh.Refresh(RefreshMask.Normals | RefreshMask.Tangents | RefreshMask.Colors);
            MeshFilter meshFilter = mesh.GetComponent<MeshFilter>();
            meshFilter.sharedMesh.uv = Enumerable.Repeat(uv, meshFilter.sharedMesh.vertexCount).ToArray();
            EditorUtility.SetDirty(mesh);
            build.CubeCount++;
        }

        private static Vector2 PaletteUV(int x, int y)
        {
            return new Vector2(x / 64f, y / 16f);
        }

        private static void ConfigureResourceNode(TreeBuild build, ItemData wood)
        {
            var trigger = build.Root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.55f;
            trigger.center = new Vector3(0, 1.45f, 0);

            var body = build.Root.AddComponent<CapsuleCollider>();
            body.isTrigger = false;
            body.radius = 0.30f;
            body.height = 3.0f;
            body.center = new Vector3(0, 1.50f, 0);

            ResourceNode node = build.Root.AddComponent<ResourceNode>();
            SerializedObject serialized = new SerializedObject(node);
            serialized.FindProperty("resourceItem").objectReferenceValue = wood;
            serialized.FindProperty("requiredTool").enumValueIndex = (int)ToolType.Axe;
            serialized.FindProperty("maxDurability").intValue = 5;
            serialized.FindProperty("respawnSeconds").floatValue = 3f;
            serialized.FindProperty("visualRoot").objectReferenceValue = build.Visual;
            serialized.FindProperty("minimumHitScale").floatValue = 0.35f;
            serialized.FindProperty("respawnGrowSeconds").floatValue = 0.18f;
            serialized.FindProperty("sectionHideSeconds").floatValue = 0.12f;
            serialized.FindProperty("popupOffset").vector3Value = new Vector3(0, 2.2f, 0);

            SerializedProperty sections = serialized.FindProperty("durabilitySections");
            sections.arraySize = build.Sections.Length;
            for (int i = 0; i < build.Sections.Length; i++)
                sections.GetArrayElementAtIndex(i).objectReferenceValue = build.Sections[i];
            serialized.FindProperty("persistentVisual").objectReferenceValue = build.Stump;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void FinalizeSectionPivots(TreeBuild build)
        {
            foreach (Transform section in build.Sections)
            {
                MeshRenderer[] renderers = section.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers.Length == 0) continue;

                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);

                Vector3 pivotInVisual = build.Visual.InverseTransformPoint(bounds.center);
                Vector3 previousPivot = section.localPosition;
                Vector3 offset = pivotInVisual - previousPivot;
                foreach (Transform child in section.Cast<Transform>().ToArray())
                    child.localPosition -= offset;
                section.localPosition = pivotInVisual;
            }
        }

        private static void BuildPreviewScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder });
            Array.Sort(prefabGuids, StringComparer.Ordinal);
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                int row = i / 3;
                int column = i % 3;
                instance.transform.position = new Vector3((column - 1) * 3.1f, 0, (row - 0.5f) * 3.2f);
            }

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            string scenePath = $"{PreviewFolder}/SegmentedTrees_Preview.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void ValidateGeneratedContent()
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder });
            if (prefabGuids.Length != 6)
                throw new InvalidOperationException($"Expected 6 segmented tree prefabs, found {prefabGuids.Length}.");

            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                ResourceNode node = prefab.GetComponent<ResourceNode>();
                if (node == null)
                    throw new InvalidOperationException($"{path} has no ResourceNode.");
                if (prefab.GetComponentsInChildren<ProBuilderMesh>(true).Length < 7)
                    throw new InvalidOperationException($"{path} does not contain the expected ProBuilder cube meshes.");

                Transform visual = prefab.transform.Find("Visual");
                if (visual == null)
                    throw new InvalidOperationException($"{path} has no Visual root.");
                foreach (string sectionName in SectionNames.Concat(new[] { "Stump" }))
                {
                    if (visual.Find(sectionName) == null)
                        throw new InvalidOperationException($"{path} has no '{sectionName}' section.");
                }
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folderName = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent))
                throw new InvalidOperationException($"Cannot create Unity folder '{path}'.");
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }

        // Runs automatically for batch-mode generation and can also be invoked from the menu.
        public static void BuildFromCommandLine()
        {
            Build();
            EditorApplication.Exit(0);
        }
    }
}
#endif
