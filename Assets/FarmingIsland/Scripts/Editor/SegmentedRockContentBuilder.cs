#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace CryingSnow.FarmingIsland.EditorTools
{
    public static class SegmentedRockContentBuilder
    {
        private const string OutputRoot = "Assets/FarmingIsland/Generated/SegmentedRocks";
        private const string PrefabFolder = OutputRoot + "/Prefabs";
        private const string VersionPath = OutputRoot + "/GeneratedVersion.txt";
        private const string SharedStudMaterialPath =
            "Assets/FarmingIsland/Generated/SegmentedTrees/Materials/SegmentedTree_Studs.mat";
        private const string StonePath = "Assets/FarmingIsland/Resources/Items/Stone.asset";
        private const int Version = 1;

        private const int RockLightX = 42;
        private const int RockLightY = 13;
        private const int RockX = 42;
        private const int RockY = 11;
        private const int RockDarkX = 44;
        private const int RockDarkY = 11;

        private static readonly string[] SectionNames =
        {
            "Top",
            "Top2",
            "Middle",
            "Middle2",
            "Bottom"
        };

        private sealed class RockBuild
        {
            public GameObject Root;
            public Transform Visual;
            public readonly Transform[] Sections = new Transform[5];
            public Transform Base;
            public int CubeCount;
        }

        [MenuItem("Tools/Farming Island/Build Segmented ProBuilder Rocks")]
        public static void Build()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(SharedStudMaterialPath);
            ItemData stone = AssetDatabase.LoadAssetAtPath<ItemData>(StonePath);
            if (material == null)
                throw new InvalidOperationException(
                    $"Shared stud material was not found at {SharedStudMaterialPath}. Build segmented trees first.");
            if (stone == null)
                throw new InvalidOperationException($"Stone item was not found at {StonePath}.");

            EnsureFolder("Assets/FarmingIsland/Generated");
            EnsureFolder(OutputRoot);
            EnsureFolder(PrefabFolder);

            List<RockBuild> builds = new List<RockBuild>
            {
                BuildBalancedStack(material),
                BuildTwinSpire(material),
                BuildLeaningMonolith(material),
                BuildSteppedFormation(material),
                BuildCairn(material),
                BuildSplitPeak(material)
            };

            string summary = string.Join(
                "\n",
                builds.Select(build => $"{build.Root.name}: {build.CubeCount} cubes"));

            foreach (RockBuild build in builds)
            {
                FinalizeSectionPivots(build);
                ConfigureResourceNode(build, stone);
                PrefabUtility.SaveAsPrefabAsset(
                    build.Root,
                    $"{PrefabFolder}/{build.Root.name}.prefab");
                UnityEngine.Object.DestroyImmediate(build.Root);
            }

            File.WriteAllText(
                VersionPath,
                $"Segmented ProBuilder Rocks version {Version}\nGenerated {DateTime.Now:O}\n{summary}\n");
            AssetDatabase.ImportAsset(VersionPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ValidateGeneratedContent();

            Debug.Log(
                $"Built {builds.Count} segmented rock prefabs in {PrefabFolder}. " +
                "Each rock has five removable sections and a persistent Base.");
        }

        private static RockBuild BuildBalancedStack(Material material)
        {
            RockBuild b = BeginRock("SegmentedRock_01_BalancedStack");
            AddBase(b, material, new Vector3(1.34f, 0.26f, 1.12f), new Vector3(0f, 8f, 0f));
            AddBlock(b, 4, "Foundation", new Vector3(0.02f, 0.49f, 0f), new Vector3(1.12f, 0.48f, 0.94f), new Vector3(0f, -5f, 2f), material, RockDarkX, RockDarkY);
            AddBlock(b, 3, "Lower", new Vector3(-0.05f, 0.86f, 0.02f), new Vector3(0.90f, 0.40f, 0.82f), new Vector3(2f, 9f, -3f), material, RockX, RockY);
            AddBlock(b, 2, "Middle", new Vector3(0.06f, 1.19f, -0.01f), new Vector3(0.77f, 0.36f, 0.70f), new Vector3(-2f, -7f, 4f), material, RockLightX, RockLightY);
            AddBlock(b, 1, "Upper", new Vector3(-0.03f, 1.49f, 0.02f), new Vector3(0.61f, 0.32f, 0.57f), new Vector3(3f, 14f, -5f), material, RockX, RockY);
            AddBlock(b, 0, "Cap", new Vector3(0.04f, 1.75f, 0f), new Vector3(0.45f, 0.28f, 0.43f), new Vector3(-4f, -11f, 7f), material, RockLightX, RockLightY);
            return b;
        }

        private static RockBuild BuildTwinSpire(Material material)
        {
            RockBuild b = BeginRock("SegmentedRock_02_TwinSpire");
            AddBase(b, material, new Vector3(1.48f, 0.24f, 1.08f), new Vector3(0f, -6f, 0f));
            AddBlock(b, 4, "LeftFoundation", new Vector3(-0.31f, 0.47f, 0f), new Vector3(0.76f, 0.47f, 0.82f), new Vector3(0f, 4f, -2f), material, RockDarkX, RockDarkY);
            AddBlock(b, 4, "RightFoot", new Vector3(0.48f, 0.39f, 0.05f), new Vector3(0.50f, 0.31f, 0.60f), new Vector3(0f, -8f, 3f), material, RockX, RockY);
            AddBlock(b, 3, "LeftLower", new Vector3(-0.29f, 0.82f, 0f), new Vector3(0.65f, 0.36f, 0.72f), new Vector3(1f, -3f, -4f), material, RockX, RockY);
            AddBlock(b, 3, "RightLower", new Vector3(0.38f, 0.70f, 0.03f), new Vector3(0.48f, 0.35f, 0.58f), new Vector3(-2f, 7f, 4f), material, RockLightX, RockLightY);
            AddBlock(b, 2, "LeftMiddle", new Vector3(-0.27f, 1.14f, 0f), new Vector3(0.58f, 0.34f, 0.65f), new Vector3(2f, 7f, -5f), material, RockLightX, RockLightY);
            AddBlock(b, 2, "RightMiddle", new Vector3(0.34f, 1.02f, 0.04f), new Vector3(0.42f, 0.32f, 0.52f), new Vector3(-3f, -8f, 5f), material, RockX, RockY);
            AddBlock(b, 1, "RightPeak", new Vector3(0.31f, 1.31f, 0.02f), new Vector3(0.37f, 0.34f, 0.47f), new Vector3(-2f, 11f, 6f), material, RockX, RockY);
            AddBlock(b, 0, "LeftPeak", new Vector3(-0.24f, 1.50f, 0f), new Vector3(0.49f, 0.47f, 0.56f), new Vector3(3f, -5f, -7f), material, RockLightX, RockLightY);
            return b;
        }

        private static RockBuild BuildLeaningMonolith(Material material)
        {
            RockBuild b = BeginRock("SegmentedRock_03_LeaningMonolith");
            AddBase(b, material, new Vector3(1.30f, 0.25f, 1.02f), new Vector3(0f, 5f, 0f));
            AddBlock(b, 4, "Foot", new Vector3(-0.04f, 0.49f, 0f), new Vector3(1.02f, 0.49f, 0.82f), new Vector3(0f, -5f, -3f), material, RockDarkX, RockDarkY);
            AddBlock(b, 3, "LowerLean", new Vector3(-0.10f, 0.86f, 0f), new Vector3(0.80f, 0.43f, 0.70f), new Vector3(2f, 4f, -7f), material, RockX, RockY);
            AddBlock(b, 2, "CenterLean", new Vector3(-0.17f, 1.22f, 0f), new Vector3(0.70f, 0.40f, 0.63f), new Vector3(-2f, -4f, -9f), material, RockLightX, RockLightY);
            AddBlock(b, 1, "UpperLean", new Vector3(-0.25f, 1.55f, 0f), new Vector3(0.60f, 0.37f, 0.56f), new Vector3(3f, 6f, -11f), material, RockX, RockY);
            AddBlock(b, 0, "TiltedTip", new Vector3(-0.34f, 1.84f, 0f), new Vector3(0.48f, 0.32f, 0.49f), new Vector3(-3f, -7f, -14f), material, RockLightX, RockLightY);
            return b;
        }

        private static RockBuild BuildSteppedFormation(Material material)
        {
            RockBuild b = BeginRock("SegmentedRock_04_SteppedFormation");
            AddBase(b, material, new Vector3(1.55f, 0.23f, 1.15f), new Vector3(0f, -4f, 0f));
            AddBlock(b, 4, "WideStep", new Vector3(-0.16f, 0.44f, 0f), new Vector3(1.18f, 0.40f, 0.88f), new Vector3(0f, 7f, 1f), material, RockDarkX, RockDarkY);
            AddBlock(b, 3, "LeftStep", new Vector3(-0.34f, 0.77f, 0.02f), new Vector3(0.78f, 0.37f, 0.72f), new Vector3(2f, -5f, -2f), material, RockX, RockY);
            AddBlock(b, 2, "CenterStep", new Vector3(-0.15f, 1.08f, 0f), new Vector3(0.68f, 0.34f, 0.64f), new Vector3(-2f, 8f, 3f), material, RockLightX, RockLightY);
            AddBlock(b, 2, "SideShelf", new Vector3(0.46f, 0.88f, 0.02f), new Vector3(0.48f, 0.30f, 0.56f), new Vector3(0f, -11f, 4f), material, RockDarkX, RockDarkY);
            AddBlock(b, 1, "HighStep", new Vector3(0.03f, 1.37f, 0f), new Vector3(0.57f, 0.32f, 0.56f), new Vector3(3f, -6f, 5f), material, RockX, RockY);
            AddBlock(b, 0, "TopStep", new Vector3(0.17f, 1.62f, 0f), new Vector3(0.43f, 0.27f, 0.46f), new Vector3(-3f, 13f, 7f), material, RockLightX, RockLightY);
            return b;
        }

        private static RockBuild BuildCairn(Material material)
        {
            RockBuild b = BeginRock("SegmentedRock_05_Cairn");
            AddBase(b, material, new Vector3(1.52f, 0.22f, 1.18f), new Vector3(0f, 3f, 0f));
            AddBlock(b, 4, "LowSlab", new Vector3(0f, 0.40f, 0f), new Vector3(1.27f, 0.32f, 0.93f), new Vector3(0f, -8f, 2f), material, RockDarkX, RockDarkY);
            AddBlock(b, 3, "SecondSlab", new Vector3(-0.05f, 0.66f, 0f), new Vector3(1.02f, 0.28f, 0.82f), new Vector3(1f, 9f, -3f), material, RockX, RockY);
            AddBlock(b, 2, "ThirdSlab", new Vector3(0.04f, 0.90f, 0f), new Vector3(0.86f, 0.27f, 0.71f), new Vector3(-2f, -12f, 4f), material, RockLightX, RockLightY);
            AddBlock(b, 1, "UpperSlab", new Vector3(-0.03f, 1.13f, 0f), new Vector3(0.68f, 0.25f, 0.61f), new Vector3(3f, 10f, -5f), material, RockX, RockY);
            AddBlock(b, 0, "CairnCap", new Vector3(0.04f, 1.34f, 0f), new Vector3(0.45f, 0.24f, 0.44f), new Vector3(-3f, -14f, 6f), material, RockLightX, RockLightY);
            return b;
        }

        private static RockBuild BuildSplitPeak(Material material)
        {
            RockBuild b = BeginRock("SegmentedRock_06_SplitPeak");
            AddBase(b, material, new Vector3(1.48f, 0.24f, 1.12f), new Vector3(0f, -5f, 0f));
            AddBlock(b, 4, "Foundation", new Vector3(0f, 0.47f, 0f), new Vector3(1.15f, 0.45f, 0.88f), new Vector3(0f, 4f, 1f), material, RockDarkX, RockDarkY);
            AddBlock(b, 3, "LowerCore", new Vector3(0f, 0.82f, 0f), new Vector3(0.88f, 0.38f, 0.74f), new Vector3(2f, -4f, -2f), material, RockX, RockY);
            AddBlock(b, 2, "Fork", new Vector3(0f, 1.13f, 0f), new Vector3(0.76f, 0.34f, 0.67f), new Vector3(-2f, 6f, 3f), material, RockLightX, RockLightY);
            AddBlock(b, 1, "RightPeak", new Vector3(0.24f, 1.43f, 0f), new Vector3(0.42f, 0.37f, 0.52f), new Vector3(-2f, -8f, 10f), material, RockX, RockY);
            AddBlock(b, 0, "LeftPeak", new Vector3(-0.24f, 1.50f, 0f), new Vector3(0.43f, 0.47f, 0.53f), new Vector3(3f, 9f, -11f), material, RockLightX, RockLightY);
            return b;
        }

        private static RockBuild BeginRock(string name)
        {
            RockBuild build = new RockBuild
            {
                Root = new GameObject(name)
            };
            build.Root.layer = 9;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(build.Root.transform, false);
            build.Visual = visual.transform;

            for (int i = 0; i < SectionNames.Length; i++)
            {
                GameObject section = new GameObject(SectionNames[i]);
                section.transform.SetParent(build.Visual, false);
                build.Sections[i] = section.transform;
            }

            GameObject baseObject = new GameObject("Base");
            baseObject.transform.SetParent(build.Visual, false);
            build.Base = baseObject.transform;
            return build;
        }

        private static void AddBase(
            RockBuild build,
            Material material,
            Vector3 size,
            Vector3 rotation)
        {
            AddBlockToParent(
                build,
                build.Base,
                "PersistentBase",
                new Vector3(0f, size.y * 0.5f, 0f),
                size,
                rotation,
                material,
                RockDarkX,
                RockDarkY);
        }

        private static void AddBlock(
            RockBuild build,
            int section,
            string name,
            Vector3 localPosition,
            Vector3 size,
            Vector3 rotation,
            Material material,
            int paletteX,
            int paletteY)
        {
            AddBlockToParent(
                build,
                build.Sections[section],
                name,
                localPosition,
                size,
                rotation,
                material,
                paletteX,
                paletteY);
        }

        private static void AddBlockToParent(
            RockBuild build,
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 size,
            Vector3 rotation,
            Material material,
            int paletteX,
            int paletteY)
        {
            ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            mesh.name = name;
            mesh.transform.SetParent(parent, false);
            mesh.transform.localPosition = localPosition;
            mesh.transform.localRotation = Quaternion.Euler(rotation);
            mesh.transform.localScale = Vector3.one;

            MeshRenderer renderer = mesh.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            Vector2 uv = PaletteUV(paletteX, paletteY);
            mesh.textures = Enumerable.Repeat(uv, mesh.vertexCount).ToArray();
            foreach (Face face in mesh.faces)
                face.manualUV = true;
            mesh.ToMesh();
            mesh.Refresh(RefreshMask.Normals | RefreshMask.Tangents | RefreshMask.Colors);
            MeshFilter filter = mesh.GetComponent<MeshFilter>();
            filter.sharedMesh.uv = Enumerable.Repeat(uv, filter.sharedMesh.vertexCount).ToArray();
            EditorUtility.SetDirty(mesh);
            build.CubeCount++;
        }

        private static Vector2 PaletteUV(int x, int y)
        {
            return new Vector2(x / 64f, y / 16f);
        }

        private static void ConfigureResourceNode(RockBuild build, ItemData stone)
        {
            SphereCollider trigger = build.Root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.35f;
            trigger.center = new Vector3(0f, 0.85f, 0f);

            BoxCollider body = build.Root.AddComponent<BoxCollider>();
            body.isTrigger = false;
            body.size = new Vector3(1.12f, 1.55f, 0.92f);
            body.center = new Vector3(0f, 0.78f, 0f);

            ResourceNode node = build.Root.AddComponent<ResourceNode>();
            SerializedObject serialized = new SerializedObject(node);
            serialized.FindProperty("resourceItem").objectReferenceValue = stone;
            serialized.FindProperty("requiredTool").enumValueIndex = (int)ToolType.Pickaxe;
            serialized.FindProperty("maxDurability").intValue = 5;
            serialized.FindProperty("respawnSeconds").floatValue = 3f;
            serialized.FindProperty("visualRoot").objectReferenceValue = build.Visual;
            serialized.FindProperty("minimumHitScale").floatValue = 0.35f;
            serialized.FindProperty("respawnGrowSeconds").floatValue = 0.16f;
            serialized.FindProperty("sectionHideSeconds").floatValue = 0.10f;
            serialized.FindProperty("popupOffset").vector3Value = new Vector3(0f, 1.35f, 0f);

            SerializedProperty sections = serialized.FindProperty("durabilitySections");
            sections.arraySize = build.Sections.Length;
            for (int i = 0; i < build.Sections.Length; i++)
                sections.GetArrayElementAtIndex(i).objectReferenceValue = build.Sections[i];
            serialized.FindProperty("persistentVisual").objectReferenceValue = build.Base;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void FinalizeSectionPivots(RockBuild build)
        {
            foreach (Transform section in build.Sections)
            {
                MeshRenderer[] renderers = section.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers.Length == 0) continue;

                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);

                Vector3 pivotInVisual = build.Visual.InverseTransformPoint(bounds.center);
                Vector3 offset = pivotInVisual - section.localPosition;
                foreach (Transform child in section.Cast<Transform>().ToArray())
                    child.localPosition -= offset;
                section.localPosition = pivotInVisual;
            }
        }

        private static void ValidateGeneratedContent()
        {
            string[] expectedNames =
            {
                "SegmentedRock_01_BalancedStack",
                "SegmentedRock_02_TwinSpire",
                "SegmentedRock_03_LeaningMonolith",
                "SegmentedRock_04_SteppedFormation",
                "SegmentedRock_05_Cairn",
                "SegmentedRock_06_SplitPeak"
            };

            foreach (string prefabName in expectedNames)
            {
                string path = $"{PrefabFolder}/{prefabName}.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    throw new InvalidOperationException($"Generated rock prefab is missing: {path}");
                if (prefab.GetComponent<ResourceNode>() == null)
                    throw new InvalidOperationException($"{path} has no ResourceNode.");

                Transform visual = prefab.transform.Find("Visual");
                if (visual == null)
                    throw new InvalidOperationException($"{path} has no Visual root.");
                foreach (string sectionName in SectionNames.Concat(new[] { "Base" }))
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

        [InitializeOnLoadMethod]
        private static void BuildMissingContentOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(VersionPath))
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

        public static void BuildFromCommandLine()
        {
            Build();
            EditorApplication.Exit(0);
        }
    }
}
#endif
