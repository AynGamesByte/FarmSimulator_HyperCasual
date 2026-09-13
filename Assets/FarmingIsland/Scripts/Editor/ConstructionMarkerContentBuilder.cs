#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CryingSnow.FarmingIsland.Editor
{
    // Asset authoring utility; never runs automatically or changes existing prefab customizations.
    public static class ConstructionMarkerContentBuilder
    {
        public const string PrefabPath = "Assets/FarmingIsland/Resources/VFX/ConstructionSiteMarker.prefab";
        private const string ArtPath = "Assets/FarmingIsland/Models/ConstructionMarker";
        private const string MaterialPath = "Assets/FarmingIsland/Materials/ConstructionMarker";
        private const string FxPath = "Assets/TEXTURES/UI_FX/Particle/Texture/";

        [MenuItem("Tools/Farming Island/Create Construction Marker Prefab")]
        public static void Create()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null) { Selection.activeObject = existing; return; }
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            Directory.CreateDirectory(ArtPath);
            Directory.CreateDirectory(MaterialPath);
            AssetDatabase.Refresh();

            var steel = Lit("Tool Steel", new Color(0.63f, 0.70f, 0.74f), 0.15f);
            var steelLight = Lit("Tool Edge", new Color(0.89f, 0.93f, 0.91f), 0.1f);
            var amber = Lit("Amber Handle", new Color(1f, 0.57f, 0.10f), 0f);
            var orange = Lit("Coral Handle", new Color(1f, 0.24f, 0.055f), 0f);
            var handleLight = Lit("Handle Edge", new Color(1f, 0.77f, 0.27f), 0f);
            var haloMat = Glow("Tool Halo", "fx_glow.png", new Color(1f, 0.87f, 0.39f, 0.46f), 1.1f);
            var coreMat = Glow("Outline Core", null, new Color(1f, 0.94f, 0.38f, 1f), 1.9f, 0.35f);
            var outlineMat = Glow("Outline Glow", null, new Color(1f, 0.78f, 0.035f, 0.72f), 1.2f, 1f);
            var orbitMat = Glow("Orbit Light", null, new Color(1f, 0.93f, 0.52f, 0.75f), 1.1f, 1f);
            var pollenMat = Glow("Pollen", "fx_special_particle_white.png", new Color(1f, 0.93f, 0.61f, 0.7f), 1f);

            var root = new GameObject("ConstructionSiteMarker");
            try
            {
                var component = root.AddComponent<ConstructionSiteMarker>();
                var groundGlow = Outline(root.transform, "Ground soft outline", outlineMat, 0.32f);
                var groundCore = Outline(root.transform, "Ground bright edge", coreMat, 0.045f);
                var floating = Child(root.transform, "Floating icon (height)");
                floating.localPosition = new Vector3(0f, 2.8f, 0f);
                var tools = Child(floating, "Tools (Y rotation)");
                tools.localRotation = Quaternion.Euler(0f, -22f, 0f);

                var hammer = Child(tools, "Hammer");
                hammer.localRotation = Quaternion.Euler(0f, 0f, 42f);
                hammer.localPosition = new Vector3(0.03f, 0.03f, 0.12f);
                Part(hammer, "Handle", new Vector3(0, -0.30f, 0), new Vector3(0.29f, 1.34f, 0.27f), 0.055f, orange);
                Part(hammer, "Grip highlight", new Vector3(0, -0.34f, -0.139f), new Vector3(0.14f, 0.95f, 0.035f), 0.014f, amber);
                Part(hammer, "Handle end", new Vector3(0, -0.91f, 0), new Vector3(0.30f, 0.13f, 0.28f), 0.035f, handleLight);
                Part(hammer, "Head", new Vector3(-0.04f, 0.54f, 0), new Vector3(0.86f, 0.40f, 0.42f), 0.065f, steel);
                Part(hammer, "Striking face", new Vector3(-0.54f, 0.53f, 0), new Vector3(0.28f, 0.55f, 0.49f), 0.06f, steelLight);
                Part(hammer, "Claw left", new Vector3(0.50f, 0.64f, -0.145f), new Vector3(0.35f, 0.19f, 0.13f), 0.035f, steelLight, 24f);
                Part(hammer, "Claw right", new Vector3(0.50f, 0.64f, 0.145f), new Vector3(0.35f, 0.19f, 0.13f), 0.035f, steelLight, 24f);
                BakeParts(hammer, "Hammer");

                var screwdriver = Child(tools, "Screwdriver");
                screwdriver.localRotation = Quaternion.Euler(0f, 0f, -42f);
                screwdriver.localPosition = new Vector3(-0.04f, 0f, -0.14f);
                Part(screwdriver, "Grip", new Vector3(0, -0.54f, 0), new Vector3(0.38f, 0.94f, 0.32f), 0.08f, amber);
                Part(screwdriver, "Grip inset", new Vector3(0, -0.52f, -0.165f), new Vector3(0.17f, 0.63f, 0.03f), 0.014f, handleLight);
                Part(screwdriver, "Collar", new Vector3(0, -0.05f, 0), new Vector3(0.29f, 0.14f, 0.27f), 0.03f, orange);
                Part(screwdriver, "Shaft", new Vector3(0, 0.43f, 0), new Vector3(0.13f, 0.94f, 0.13f), 0.025f, steelLight);
                Part(screwdriver, "Flat tip", new Vector3(0, 0.94f, 0), new Vector3(0.22f, 0.25f, 0.095f), 0.025f, steel);
                BakeParts(screwdriver, "Screwdriver");

                var halo = Child(floating, "Soft glow (faces camera)");
                halo.localScale = Vector3.one * 3.4f;
                var haloMesh = Quad();
                AssetDatabase.CreateAsset(haloMesh, ArtPath + "/Halo Quad.asset");
                halo.gameObject.AddComponent<MeshFilter>().sharedMesh = haloMesh;
                var haloRenderer = halo.gameObject.AddComponent<MeshRenderer>();
                haloRenderer.sharedMaterial = haloMat;
                NoShadows(haloRenderer);

                var orbitA = Orbit(floating, "Orbit A", orbitMat, 1.33f, 12f, -0.12f, 128f);
                var orbitB = Orbit(floating, "Orbit B", orbitMat, 1.48f, -14f, -0.27f, 92f);
                orbitB.localRotation = Quaternion.Euler(-14f, 160f, 0f);
                AddPollen(floating, pollenMat);

                var data = new SerializedObject(component);
                data.FindProperty("floatingRoot").objectReferenceValue = floating;
                data.FindProperty("toolsRoot").objectReferenceValue = tools;
                data.FindProperty("halo").objectReferenceValue = halo;
                SetArray(data, "orbits", orbitA, orbitB);
                SetArray(data, "outline", groundGlow, groundCore);
                data.ApplyModifiedPropertiesWithoutUndo();
                component.FitTo(new Bounds(Vector3.zero, new Vector3(4f, 0f, 4f)));
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(root); }
            ConstructionMarkerBillboardBuilder.UpgradePrefab();
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static Material Lit(string name, Color color, float metallic)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", 0.28f);
            material.SetColor("_EmissionColor", color * 0.18f);
            material.EnableKeyword("_EMISSION");
            AssetDatabase.CreateAsset(material, MaterialPath + "/" + name + ".mat");
            return material;
        }

        private static Material Glow(string name, string texture, Color color, float intensity, float softEdge = 0f)
        {
            var material = new Material(Shader.Find("CryingSnow/Farming Island/Construction Glow")) { name = name };
            if (texture != null) material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(FxPath + texture));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Intensity", intensity);
            material.SetFloat("_SoftEdge", softEdge);
            AssetDatabase.CreateAsset(material, MaterialPath + "/" + name + ".mat");
            return material;
        }

        private static void NoShadows(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static LineRenderer Line(Transform parent, string name, Material material, float width)
        {
            var line = Child(parent, name).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = false;
            line.widthMultiplier = width;
            line.textureMode = LineTextureMode.Stretch;
            line.numCornerVertices = 3;
            line.numCapVertices = 3;
            NoShadows(line);
            return line;
        }

        private static LineRenderer Outline(Transform parent, string name, Material material, float width)
        {
            var line = Line(parent, name, material, width);
            line.loop = true;
            line.alignment = LineAlignment.TransformZ;
            line.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return line;
        }

        private static Transform Orbit(Transform parent, string name, Material material, float radius, float tilt, float height, float arc)
        {
            var root = Child(parent, name);
            root.localPosition = Vector3.up * height;
            root.localRotation = Quaternion.Euler(tilt, 0f, 0f);
            var line = Line(root, "Tapered light ribbon", material, 0.035f);
            line.positionCount = 40;
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i / (float)(line.positionCount - 1) * arc * Mathf.Deg2Rad;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }
            line.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.65f, 1), new Keyframe(1, 0.15f));
            line.colorGradient = FadeGradient(new Color(1f, 0.98f, 0.75f), 0.85f);
            return root;
        }

        private static Gradient FadeGradient(Color color, float opacity)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(opacity, 0.3f),
                    new GradientAlphaKey(opacity, 0.7f), new GradientAlphaKey(0, 1) });
            return gradient;
        }

        private static void AddPollen(Transform parent, Material material)
        {
            var pollen = Child(parent, "Sparse pollen (max 8)").gameObject.AddComponent<ParticleSystem>();
            pollen.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = pollen.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.09f);
            main.maxParticles = 8;
            main.startColor = new Color(1f, 0.94f, 0.65f, 0.7f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.cullingMode = ParticleSystemCullingMode.Pause;
            var emission = pollen.emission;
            emission.rateOverTime = 1.5f;
            var shape = pollen.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.1f;
            var velocity = pollen.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.y = 0.12f;
            var fade = pollen.colorOverLifetime;
            fade.enabled = true;
            fade.color = FadeGradient(Color.white, 0.7f);
            var renderer = pollen.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            NoShadows(renderer);
        }

        private static void Part(Transform parent, string name, Vector3 position, Vector3 size, float bevel, Material material, float angle = 0f)
        {
            var part = Child(parent, name);
            part.localPosition = position;
            part.localRotation = Quaternion.Euler(0f, 0f, angle);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = BeveledBox(size, bevel);
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void BakeParts(Transform root, string name)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var temporaryMeshes = new List<Mesh>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var material = filter.GetComponent<MeshRenderer>().sharedMaterial;
                if (!groups.ContainsKey(material)) groups[material] = new List<CombineInstance>();
                groups[material].Add(new CombineInstance { mesh = filter.sharedMesh,
                    transform = Matrix4x4.TRS(filter.transform.localPosition, filter.transform.localRotation, filter.transform.localScale) });
                temporaryMeshes.Add(filter.sharedMesh);
            }
            var combined = new List<CombineInstance>();
            var materials = new List<Material>();
            foreach (var group in groups)
            {
                var mesh = new Mesh();
                mesh.CombineMeshes(group.Value.ToArray(), true, true);
                combined.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
                temporaryMeshes.Add(mesh);
                materials.Add(group.Key);
            }
            var result = new Mesh { name = name };
            result.CombineMeshes(combined.ToArray(), false, false);
            AssetDatabase.CreateAsset(result, ArtPath + "/" + name + ".asset");
            while (root.childCount > 0) Object.DestroyImmediate(root.GetChild(0).gameObject);
            foreach (var mesh in temporaryMeshes) Object.DestroyImmediate(mesh);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = result;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials.ToArray();
            NoShadows(renderer);
        }

        private static Mesh Quad()
        {
            var mesh = new Mesh { name = "Halo Quad" };
            mesh.vertices = new[] { new Vector3(-0.5f,-0.5f,0), new Vector3(-0.5f,0.5f,0), new Vector3(0.5f,0.5f,0), new Vector3(0.5f,-0.5f,0) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BeveledBox(Vector3 size, float bevel)
        {
            float x = size.x / 2, y = size.y / 2, z = size.z / 2;
            float b = Mathf.Min(bevel, Mathf.Min(x, Mathf.Min(y, z)) * 0.85f);
            var polygon = new[] { new Vector2(-x+b,-y), new Vector2(x-b,-y), new Vector2(x,-y+b), new Vector2(x,y-b),
                new Vector2(x-b,y), new Vector2(-x+b,y), new Vector2(-x,y-b), new Vector2(-x,-y+b) };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var rings = new Vector3[4, 8];
            for (int ring = 0; ring < 4; ring++)
                for (int i = 0; i < 8; i++)
                {
                    bool face = ring == 0 || ring == 3;
                    rings[ring, i] = new Vector3(polygon[i].x * (face ? (x-b) / x : 1),
                        polygon[i].y * (face ? (y-b) / y : 1), ring == 0 ? -z : ring == 1 ? -z+b : ring == 2 ? z-b : z);
                }
            void Triangle(Vector3 a, Vector3 c, Vector3 d)
            {
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(c); vertices.Add(d);
                triangles.Add(start); triangles.Add(start+1); triangles.Add(start+2);
            }
            for (int i = 0; i < 8; i++)
            {
                int next = (i+1) % 8;
                Triangle(new Vector3(0,0,-z), rings[0,next], rings[0,i]);
                Triangle(new Vector3(0,0,z), rings[3,i], rings[3,next]);
                for (int r = 0; r < 3; r++)
                {
                    Triangle(rings[r,i], rings[r,next], rings[r+1,next]);
                    Triangle(rings[r,i], rings[r+1,next], rings[r+1,i]);
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void SetArray(SerializedObject data, string name, params Object[] objects)
        {
            var array = data.FindProperty(name);
            array.arraySize = objects.Length;
            for (int i = 0; i < objects.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = objects[i];
        }
    }
}
#endif
