using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland
{
    public static class CustomizationIconGenerator
    {
        private const string DatabasePath =
            "Assets/FarmingIsland/Resources/Data/CustomizationDatabase.asset";
        private const string BaseModelPath =
            "Assets/ithappy/Cute_Characters/Prefabs/Base_Model.prefab";
        private const string BodyModelPath =
            "Assets/ithappy/Cute_Characters/Meshes/DNT_USE_Body/Body_10.fbx";
        private const string OutputFolder =
            "Assets/FarmingIsland/Sprites/Customization";
        private const int IconSize = 512;

        private static readonly string[] sampleItemIds =
        {
            "Glasses_10",
            "Hairstyle_Male_01",
            "Gloves_01",
            "Costume_1"
        };

        private readonly struct RenderProfile
        {
            public readonly float Yaw;
            public readonly float Pitch;
            public readonly float Fill;
            public readonly float VerticalOffset;

            public RenderProfile(
                float yaw,
                float pitch,
                float fill,
                float verticalOffset = 0f)
            {
                Yaw = yaw;
                Pitch = pitch;
                Fill = fill;
                VerticalOffset = verticalOffset;
            }
        }

        private sealed class GlovePiece
        {
            public bool IsLeft;
            public Mesh Mesh;
            public Material[] Materials;
            public Bounds Bounds;
        }

        private sealed class BakedGloveSource
        {
            public Mesh Mesh;
            public Material[] Materials;
        }

        [MenuItem("Tools/Farming Island/Customization/Regenerate All Shop Icons")]
        public static void RegenerateAllIcons()
        {
            RegenerateIcons(null);
        }

        [MenuItem("Tools/Farming Island/Customization/Regenerate Sample Shop Icons")]
        public static void RegenerateSampleIcons()
        {
            RegenerateIcons(new HashSet<string>(sampleItemIds));
        }

        [MenuItem("Tools/Farming Island/Customization/Regenerate Costume Shop Icons")]
        public static void RegenerateCostumeIcons()
        {
            CustomizationDatabase database =
                AssetDatabase.LoadAssetAtPath<CustomizationDatabase>(DatabasePath);
            if (database == null) return;

            HashSet<string> costumeIds = new HashSet<string>();
            foreach (CustomizationItem item in database.items)
            {
                if (item != null && item.category == "Costumes")
                    costumeIds.Add(item.id);
            }

            RegenerateIcons(costumeIds);
        }

        public static void RegenerateAllIconsBatch()
        {
            bool success = RegenerateIcons(null);
            if (Application.isBatchMode)
                EditorApplication.Exit(success ? 0 : 1);
        }

        public static void RegenerateSampleIconsBatch()
        {
            bool success = RegenerateIcons(new HashSet<string>(sampleItemIds));
            if (Application.isBatchMode)
                EditorApplication.Exit(success ? 0 : 1);
        }

        private static bool RegenerateIcons(HashSet<string> itemFilter)
        {
            CustomizationDatabase database =
                AssetDatabase.LoadAssetAtPath<CustomizationDatabase>(DatabasePath);
            if (database == null)
            {
                Debug.LogError($"CustomizationDatabase not found at {DatabasePath}.");
                return false;
            }

            EnsureAssetFolder(OutputFolder);
            int generatedCount = 0;
            int failedCount = 0;
            Scene iconScene = EditorSceneManager.NewPreviewScene();

            try
            {
                for (int i = 0; i < database.items.Count; i++)
                {
                    CustomizationItem item = database.items[i];
                    if (item == null
                        || item.prefab == null
                        || string.IsNullOrWhiteSpace(item.id)
                        || (itemFilter != null && !itemFilter.Contains(item.id)))
                    {
                        continue;
                    }

                    EditorUtility.DisplayProgressBar(
                        "Customization icons",
                        item.id,
                        (float)i / Mathf.Max(1, database.items.Count));

                    try
                    {
                        string iconPath = $"{OutputFolder}/{item.id}.png";
                        if (!TryRenderIcon(item, iconPath, iconScene))
                        {
                            failedCount++;
                            continue;
                        }

                        generatedCount++;
                    }
                    catch (Exception exception)
                    {
                        failedCount++;
                        Debug.LogError(
                            $"Could not generate icon for {item.id}: {exception}");
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                EditorSceneManager.ClosePreviewScene(iconScene);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            database = AssetDatabase.LoadAssetAtPath<CustomizationDatabase>(
                DatabasePath);
            if (database == null)
            {
                Debug.LogError(
                    $"CustomizationDatabase was not reloaded from {DatabasePath}.");
                return false;
            }

            bool databaseChanged = false;
            for (int i = 0; i < database.items.Count; i++)
            {
                CustomizationItem item = database.items[i];
                if (item == null
                    || item.prefab == null
                    || string.IsNullOrWhiteSpace(item.id)
                    || (itemFilter != null && !itemFilter.Contains(item.id)))
                {
                    continue;
                }

                string iconPath = $"{OutputFolder}/{item.id}.png";
                Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                if (icon == null)
                {
                    ConfigureIconImporter(iconPath);
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                }
                if (item.icon != icon)
                {
                    item.icon = icon;
                    databaseChanged = true;
                }
            }

            if (databaseChanged)
            {
                EditorUtility.SetDirty(database);
                AssetDatabase.SaveAssetIfDirty(database);
            }
            Debug.Log(
                $"Customization icons generated: {generatedCount}; failed: {failedCount}.");
            return failedCount == 0 && generatedCount > 0;
        }

        private static bool TryRenderIcon(
            CustomizationItem item,
            string iconPath,
            Scene previewScene)
        {
            RenderTexture renderTexture = null;
            Texture2D capturedTexture = null;
            Texture2D styledTexture = null;

            try
            {
                GameObject subject = CreateSubject(item, previewScene);
                if (subject == null)
                {
                    Debug.LogWarning($"Could not create icon subject for {item.id}.");
                    return false;
                }

                PrepareRenderers(subject);
                Renderer[] renderers = subject.GetComponentsInChildren<Renderer>(true);
                if (!TryGetVisibleBounds(renderers, out Bounds bounds))
                {
                    Debug.LogWarning($"No visible renderers found for {item.id}.");
                    return false;
                }

                RenderProfile profile = GetProfile(item);
                Camera camera = CreateCamera(previewScene, bounds, profile);
                CreateLights(previewScene, camera.transform);

                renderTexture = new RenderTexture(
                    IconSize,
                    IconSize,
                    24,
                    RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.sRGB)
                {
                    antiAliasing = 1,
                    name = item.id + "_IconRender"
                };
                renderTexture.Create();

                RenderTexture previousActive = RenderTexture.active;
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                GL.Clear(true, true, new Color(0f, 0f, 0f, 0f));

                capturedTexture = new Texture2D(
                    IconSize,
                    IconSize,
                    TextureFormat.RGBA32,
                    false,
                    false);
                bool hasVisiblePixels = false;
                // A preview render can occasionally leave its first frame empty.
                // Retry once and never replace an existing icon with a blank image.
                for (int attempt = 0; attempt < 2 && !hasVisiblePixels; attempt++)
                {
                    camera.Render();
                    capturedTexture.ReadPixels(
                        new Rect(0f, 0f, IconSize, IconSize), 0, 0, false);
                    capturedTexture.Apply(false, false);
                    foreach (Color32 pixel in capturedTexture.GetRawTextureData<Color32>())
                    {
                        if (pixel.a == 0) continue;
                        hasVisiblePixels = true;
                        break;
                    }
                }
                RenderTexture.active = previousActive;
                camera.targetTexture = null;
                if (!hasVisiblePixels)
                {
                    Debug.LogWarning($"Empty icon render for {item.id}; existing icon was preserved.");
                    return false;
                }

                styledTexture = AddSoftShadow(capturedTexture);
                File.WriteAllBytes(iconPath, styledTexture.EncodeToPNG());
                return true;
            }
            finally
            {
                if (renderTexture != null)
                {
                    renderTexture.Release();
                    UnityEngine.Object.DestroyImmediate(renderTexture);
                }

                if (capturedTexture != null)
                    UnityEngine.Object.DestroyImmediate(capturedTexture);
                if (styledTexture != null)
                    UnityEngine.Object.DestroyImmediate(styledTexture);

                ClearScene(previewScene);
            }
        }

        private static void ClearScene(Scene scene)
        {
            if (!scene.IsValid()) return;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                UnityEngine.Object.DestroyImmediate(roots[i]);
        }

        private static GameObject CreateSubject(
            CustomizationItem item,
            Scene previewScene)
        {
            if (item.category == "Costumes")
                return CreateCostumeSubject(item, previewScene);

            if (item.category == "Gloves")
            {
                GameObject gloves = CreateGloveSubject(item, previewScene);
                if (gloves != null)
                    return gloves;
            }

            return InstantiateAsset(item.prefab, previewScene, item.id + "_Icon");
        }

        private static GameObject CreateCostumeSubject(
            CustomizationItem item,
            Scene previewScene)
        {
            GameObject baseModel =
                AssetDatabase.LoadAssetAtPath<GameObject>(BaseModelPath);
            GameObject model = InstantiateAsset(
                baseModel,
                previewScene,
                item.id + "_Icon");
            if (model == null) return null;

            PrepareCostumeModel(model, item);
            return model;
        }

        internal static void PrepareCostumeModel(
            GameObject model,
            CustomizationItem costume)
        {
            DisableAnimators(model);
            // The source rig contains sample clothes and a colored body. Only
            // the selected costume, Body_10 and the default face belong in an icon.
            Renderer[] baseRenderers = model.GetComponentsInChildren<Renderer>(true);
            SkinnedMeshRenderer body = null;
            foreach (Renderer renderer in baseRenderers)
            {
                renderer.enabled = false;
                if (renderer.name == "Body")
                    body = renderer as SkinnedMeshRenderer;
            }

            GameObject bodyAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BodyModelPath);
            SkinnedMeshRenderer sourceBody = bodyAsset != null
                ? bodyAsset.GetComponentInChildren<SkinnedMeshRenderer>(true)
                : null;
            CustomizationDatabase database =
                AssetDatabase.LoadAssetAtPath<CustomizationDatabase>(DatabasePath);
            CustomizationItem face = database != null
                ? database.GetItemById("Male_Emotion_Neutral_02")
                : null;
            if (body == null || sourceBody == null || face == null)
                throw new InvalidOperationException("Costume icon requires Body_10 and the default face.");

            body.sharedMesh = sourceBody.sharedMesh;
            body.sharedMaterials = sourceBody.sharedMaterials;
            body.enabled = true;

            PlayerCustomizationView view = model.AddComponent<PlayerCustomizationView>();
            view.ApplyItems(new[] { face, costume });
            UnityEngine.Object.DestroyImmediate(view);
        }

        private static GameObject CreateGloveSubject(
            CustomizationItem item,
            Scene previewScene)
        {
            GameObject sourceRoot = InstantiateAsset(
                item.prefab,
                previewScene,
                item.id + "_GloveSource");
            if (sourceRoot == null) return null;

            DisableAnimators(sourceRoot);
            SkinnedMeshRenderer[] sourceRenderers =
                sourceRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (sourceRenderers.Length == 0)
                return sourceRoot;

            List<GlovePiece> pieces = new List<GlovePiece>();
            List<BakedGloveSource> bakedSources = new List<BakedGloveSource>();
            Bounds sourceBounds = default;
            bool hasSourceBounds = false;

            for (int i = 0; i < sourceRenderers.Length; i++)
            {
                SkinnedMeshRenderer source = sourceRenderers[i];
                if (source.sharedMesh == null) continue;

                Mesh baked = new Mesh
                {
                    name = source.name + "_Baked",
                    indexFormat = source.sharedMesh.indexFormat
                };
                source.BakeMesh(baked, false);

                Vector3[] vertices = baked.vertices;
                Vector3[] normals = baked.normals;
                Vector4[] tangents = baked.tangents;
                Matrix4x4 localToWorld = source.localToWorldMatrix;
                Matrix4x4 normalMatrix = localToWorld.inverse.transpose;
                for (int vertexIndex = 0;
                     vertexIndex < vertices.Length;
                     vertexIndex++)
                {
                    vertices[vertexIndex] =
                        localToWorld.MultiplyPoint3x4(vertices[vertexIndex]);
                    if (normals.Length == vertices.Length)
                    {
                        normals[vertexIndex] = normalMatrix
                            .MultiplyVector(normals[vertexIndex])
                            .normalized;
                    }

                    if (tangents.Length == vertices.Length)
                    {
                        Vector3 tangent = localToWorld.MultiplyVector(
                            new Vector3(
                                tangents[vertexIndex].x,
                                tangents[vertexIndex].y,
                                tangents[vertexIndex].z)).normalized;
                        tangents[vertexIndex] = new Vector4(
                            tangent.x,
                            tangent.y,
                            tangent.z,
                            tangents[vertexIndex].w);
                    }

                    if (!hasSourceBounds)
                    {
                        sourceBounds = new Bounds(vertices[vertexIndex], Vector3.zero);
                        hasSourceBounds = true;
                    }
                    else
                    {
                        sourceBounds.Encapsulate(vertices[vertexIndex]);
                    }
                }

                baked.vertices = vertices;
                if (normals.Length == vertices.Length)
                    baked.normals = normals;
                if (tangents.Length == vertices.Length)
                    baked.tangents = tangents;
                bakedSources.Add(new BakedGloveSource
                {
                    Mesh = baked,
                    Materials = source.sharedMaterials
                });
            }

            for (int i = 0; i < bakedSources.Count; i++)
            {
                BakedGloveSource source = bakedSources[i];
                CreateSplitGlovePieces(
                    source.Mesh,
                    source.Materials,
                    sourceBounds.center.x,
                    pieces);
                UnityEngine.Object.DestroyImmediate(source.Mesh);
            }

            if (pieces.Count < 2)
                return sourceRoot;

            GameObject presentation = new GameObject(item.id + "_Icon");
            SceneManager.MoveGameObjectToScene(presentation, previewScene);
            GameObject leftRoot = new GameObject("LeftGlove");
            GameObject rightRoot = new GameObject("RightGlove");
            leftRoot.transform.SetParent(presentation.transform, false);
            rightRoot.transform.SetParent(presentation.transform, false);

            if (!TryGetPieceBounds(pieces, true, out Bounds leftBounds)
                || !TryGetPieceBounds(pieces, false, out Bounds rightBounds))
            {
                UnityEngine.Object.DestroyImmediate(presentation);
                return sourceRoot;
            }

            for (int i = 0; i < pieces.Count; i++)
            {
                GlovePiece piece = pieces[i];
                Transform parent = piece.IsLeft
                    ? leftRoot.transform
                    : rightRoot.transform;
                Bounds sideBounds = piece.IsLeft ? leftBounds : rightBounds;

                GameObject pieceObject = new GameObject("GloveMesh");
                pieceObject.transform.SetParent(parent, false);
                pieceObject.transform.localPosition = -sideBounds.center;
                MeshFilter filter = pieceObject.AddComponent<MeshFilter>();
                filter.sharedMesh = piece.Mesh;
                MeshRenderer renderer = pieceObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = piece.Materials;
            }

            float gloveSize = Mathf.Max(
                leftBounds.size.magnitude,
                rightBounds.size.magnitude);
            float horizontalOffset = gloveSize * 0.34f;
            leftRoot.transform.localPosition = new Vector3(
                -horizontalOffset,
                gloveSize * 0.01f,
                0f);
            rightRoot.transform.localPosition = new Vector3(
                horizontalOffset,
                gloveSize * 0.01f,
                0f);
            leftRoot.transform.localRotation =
                Quaternion.AngleAxis(58f, Vector3.forward)
                * Quaternion.AngleAxis(78f, Vector3.right);
            rightRoot.transform.localRotation =
                Quaternion.AngleAxis(-58f, Vector3.forward)
                * Quaternion.AngleAxis(78f, Vector3.right);

            sourceRoot.SetActive(false);
            return presentation;
        }

        private static void CreateSplitGlovePieces(
            Mesh source,
            Material[] materials,
            float splitX,
            ICollection<GlovePiece> output)
        {
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector4[] tangents = source.tangents;
            Vector2[] uv = source.uv;
            Color[] colors = source.colors;

            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                bool isLeft = sideIndex == 0;
                List<Vector3> sideVertices = new List<Vector3>();
                List<Vector3> sideNormals = new List<Vector3>();
                List<Vector4> sideTangents = new List<Vector4>();
                List<Vector2> sideUv = new List<Vector2>();
                List<Color> sideColors = new List<Color>();
                List<List<int>> sideTriangles = new List<List<int>>();
                Bounds sideBounds = default;
                bool hasBounds = false;

                for (int subMesh = 0;
                     subMesh < source.subMeshCount;
                     subMesh++)
                {
                    List<int> targetTriangles = new List<int>();
                    sideTriangles.Add(targetTriangles);
                    int[] triangles = source.GetTriangles(subMesh);

                    for (int triangle = 0;
                         triangle + 2 < triangles.Length;
                         triangle += 3)
                    {
                        int a = triangles[triangle];
                        int b = triangles[triangle + 1];
                        int c = triangles[triangle + 2];
                        float centerX =
                            (vertices[a].x + vertices[b].x + vertices[c].x) / 3f;
                        if ((centerX < splitX) != isLeft)
                            continue;

                        AddTriangleVertex(
                            a,
                            vertices,
                            normals,
                            tangents,
                            uv,
                            colors,
                            sideVertices,
                            sideNormals,
                            sideTangents,
                            sideUv,
                            sideColors,
                            targetTriangles,
                            ref sideBounds,
                            ref hasBounds);
                        AddTriangleVertex(
                            b,
                            vertices,
                            normals,
                            tangents,
                            uv,
                            colors,
                            sideVertices,
                            sideNormals,
                            sideTangents,
                            sideUv,
                            sideColors,
                            targetTriangles,
                            ref sideBounds,
                            ref hasBounds);
                        AddTriangleVertex(
                            c,
                            vertices,
                            normals,
                            tangents,
                            uv,
                            colors,
                            sideVertices,
                            sideNormals,
                            sideTangents,
                            sideUv,
                            sideColors,
                            targetTriangles,
                            ref sideBounds,
                            ref hasBounds);
                    }
                }

                if (!hasBounds || sideVertices.Count == 0)
                    continue;

                Mesh mesh = new Mesh
                {
                    name = isLeft ? "LeftGloveMesh" : "RightGloveMesh",
                    indexFormat = sideVertices.Count > ushort.MaxValue
                        ? IndexFormat.UInt32
                        : IndexFormat.UInt16
                };
                mesh.SetVertices(sideVertices);
                if (sideNormals.Count == sideVertices.Count)
                    mesh.SetNormals(sideNormals);
                if (sideTangents.Count == sideVertices.Count)
                    mesh.SetTangents(sideTangents);
                if (sideUv.Count == sideVertices.Count)
                    mesh.SetUVs(0, sideUv);
                if (sideColors.Count == sideVertices.Count)
                    mesh.SetColors(sideColors);
                mesh.subMeshCount = sideTriangles.Count;
                for (int subMesh = 0;
                     subMesh < sideTriangles.Count;
                     subMesh++)
                {
                    mesh.SetTriangles(sideTriangles[subMesh], subMesh, false);
                }

                if (sideNormals.Count != sideVertices.Count)
                    mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                output.Add(new GlovePiece
                {
                    IsLeft = isLeft,
                    Mesh = mesh,
                    Materials = materials,
                    Bounds = sideBounds
                });
            }
        }

        private static void AddTriangleVertex(
            int sourceIndex,
            IReadOnlyList<Vector3> vertices,
            IReadOnlyList<Vector3> normals,
            IReadOnlyList<Vector4> tangents,
            IReadOnlyList<Vector2> uv,
            IReadOnlyList<Color> colors,
            ICollection<Vector3> targetVertices,
            ICollection<Vector3> targetNormals,
            ICollection<Vector4> targetTangents,
            ICollection<Vector2> targetUv,
            ICollection<Color> targetColors,
            ICollection<int> targetTriangles,
            ref Bounds bounds,
            ref bool hasBounds)
        {
            Vector3 vertex = vertices[sourceIndex];
            int targetIndex = targetVertices.Count;
            targetVertices.Add(vertex);
            targetTriangles.Add(targetIndex);

            if (normals.Count == vertices.Count)
                targetNormals.Add(normals[sourceIndex]);
            if (tangents.Count == vertices.Count)
                targetTangents.Add(tangents[sourceIndex]);
            if (uv.Count == vertices.Count)
                targetUv.Add(uv[sourceIndex]);
            if (colors.Count == vertices.Count)
                targetColors.Add(colors[sourceIndex]);

            if (!hasBounds)
            {
                bounds = new Bounds(vertex, Vector3.zero);
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(vertex);
            }
        }

        private static bool TryGetPieceBounds(
            IEnumerable<GlovePiece> pieces,
            bool isLeft,
            out Bounds bounds)
        {
            bounds = default;
            bool found = false;

            foreach (GlovePiece piece in pieces)
            {
                if (piece.IsLeft != isLeft) continue;

                if (!found)
                {
                    bounds = piece.Bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(piece.Bounds);
                }
            }

            return found;
        }

        private static GameObject InstantiateAsset(
            GameObject asset,
            Scene scene,
            string instanceName)
        {
            if (asset == null) return null;

            GameObject instance = PrefabUtility.InstantiatePrefab(asset, scene)
                as GameObject;
            if (instance == null)
            {
                instance = UnityEngine.Object.Instantiate(asset);
                SceneManager.MoveGameObjectToScene(instance, scene);
            }

            instance.name = instanceName;
            instance.transform.SetPositionAndRotation(
                Vector3.zero,
                Quaternion.identity);
            return instance;
        }

        private static void DisableAnimators(GameObject root)
        {
            Animator[] animators = root.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
                animators[i].enabled = false;
        }

        private static void PrepareRenderers(GameObject root)
        {
            DisableAnimators(root);
            SkinnedMeshRenderer[] skinnedRenderers =
                root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinnedRenderers.Length; i++)
            {
                skinnedRenderers[i].updateWhenOffscreen = true;
                skinnedRenderers[i].shadowCastingMode = ShadowCastingMode.Off;
                skinnedRenderers[i].receiveShadows = false;
            }

            MeshRenderer[] meshRenderers =
                root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < meshRenderers.Length; i++)
            {
                meshRenderers[i].shadowCastingMode = ShadowCastingMode.Off;
                meshRenderers[i].receiveShadows = false;
            }
        }

        private static RenderProfile GetProfile(CustomizationItem item)
        {
            switch (item.category)
            {
                case "Costumes":
                    return new RenderProfile(27f, 7f, 0.78f, 0.015f);
                case "Gloves":
                    return new RenderProfile(4f, 7f, 0.90f);
                case "Glasses":
                case "Face Accessories":
                    return new RenderProfile(30f, 9f, 0.78f);
                case "Faces":
                    return new RenderProfile(18f, 6f, 0.74f);
                case "Hairstyle":
                case "Hat":
                    return new RenderProfile(30f, 17f, 0.80f);
                case "Shoes":
                case "Socks":
                    return new RenderProfile(31f, 18f, 0.76f);
                case "Outwear":
                case "Pants":
                case "Shorts":
                    return new RenderProfile(29f, 12f, 0.78f);
                default:
                    return new RenderProfile(28f, 12f, 0.78f);
            }
        }

        private static Camera CreateCamera(
            Scene previewScene,
            Bounds bounds,
            RenderProfile profile)
        {
            GameObject cameraObject = new GameObject("CustomizationIconCamera");
            SceneManager.MoveGameObjectToScene(cameraObject, previewScene);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.scene = previewScene;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camera.orthographic = true;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.cullingMask = ~0;
            camera.nearClipPlane = 0.01f;

            float yaw = profile.Yaw * Mathf.Deg2Rad;
            float pitch = profile.Pitch * Mathf.Deg2Rad;
            float cosPitch = Mathf.Cos(pitch);
            Vector3 viewFrom = new Vector3(
                Mathf.Sin(yaw) * cosPitch,
                Mathf.Sin(pitch),
                Mathf.Cos(yaw) * cosPitch).normalized;
            float distance = Mathf.Max(5f, bounds.size.magnitude * 4f);
            Vector3 target = bounds.center
                + Vector3.up * (bounds.size.y * profile.VerticalOffset);
            camera.transform.position = target + viewFrom * distance;
            camera.transform.LookAt(target, Vector3.up);
            camera.farClipPlane = distance + bounds.size.magnitude * 3f + 10f;

            GetProjectedHalfExtents(
                bounds,
                target,
                camera.transform.right,
                camera.transform.up,
                out float halfWidth,
                out float halfHeight);
            camera.orthographicSize = Mathf.Max(halfHeight, halfWidth)
                / Mathf.Clamp(profile.Fill, 0.1f, 0.95f);
            return camera;
        }

        private static void GetProjectedHalfExtents(
            Bounds bounds,
            Vector3 center,
            Vector3 right,
            Vector3 up,
            out float halfWidth,
            out float halfHeight)
        {
            halfWidth = 0f;
            halfHeight = 0f;
            Vector3 extents = bounds.extents;

            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = bounds.center + Vector3.Scale(
                            extents,
                            new Vector3(x, y, z));
                        Vector3 relative = corner - center;
                        halfWidth = Mathf.Max(
                            halfWidth,
                            Mathf.Abs(Vector3.Dot(relative, right)));
                        halfHeight = Mathf.Max(
                            halfHeight,
                            Mathf.Abs(Vector3.Dot(relative, up)));
                    }
                }
            }

            halfWidth = Mathf.Max(halfWidth, 0.001f);
            halfHeight = Mathf.Max(halfHeight, 0.001f);
        }

        private static void CreateLights(Scene scene, Transform cameraTransform)
        {
            CreateDirectionalLight(
                scene,
                "KeyLight",
                Quaternion.LookRotation(
                    cameraTransform.forward
                    + cameraTransform.right * 0.55f
                    - cameraTransform.up * 0.65f),
                new Color(1f, 0.96f, 0.9f),
                1.05f);
            CreateDirectionalLight(
                scene,
                "FillLight",
                Quaternion.LookRotation(
                    cameraTransform.forward
                    - cameraTransform.right * 0.8f
                    - cameraTransform.up * 0.15f),
                new Color(0.72f, 0.84f, 1f),
                0.58f);
            CreateDirectionalLight(
                scene,
                "RimLight",
                Quaternion.LookRotation(-cameraTransform.forward),
                new Color(0.8f, 0.9f, 1f),
                0.42f);
        }

        private static void CreateDirectionalLight(
            Scene scene,
            string name,
            Quaternion rotation,
            Color color,
            float intensity)
        {
            GameObject lightObject = new GameObject(name);
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            lightObject.transform.rotation = rotation;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.cullingMask = ~0;
        }

        private static Texture2D AddSoftShadow(Texture2D source)
        {
            Color32[] subject = source.GetPixels32();
            int width = source.width;
            int height = source.height;
            float[] alpha = new float[subject.Length];
            for (int i = 0; i < subject.Length; i++)
                alpha[i] = subject[i].a / 255f;

            float[] horizontal = BoxBlurHorizontal(alpha, width, height, 6);
            float[] blurred = BoxBlurVertical(horizontal, width, height, 6);
            Color32[] output = new Color32[subject.Length];
            Color shadowColor = new Color(0.035f, 0.055f, 0.095f, 1f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    int shadowX = Mathf.Clamp(x - 5, 0, width - 1);
                    int shadowY = Mathf.Clamp(y + 7, 0, height - 1);
                    float subjectAlpha = alpha[index];
                    float shadowAlpha = blurred[shadowY * width + shadowX]
                        * 0.28f
                        * (1f - subjectAlpha);
                    float outputAlpha = subjectAlpha + shadowAlpha;

                    if (outputAlpha <= 0.001f)
                    {
                        output[index] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color subjectColor = subject[index];
                    Color color = (
                        subjectColor * subjectAlpha
                        + shadowColor * shadowAlpha) / outputAlpha;
                    color.a = outputAlpha;
                    output[index] = color;
                }
            }

            Texture2D result = new Texture2D(
                width,
                height,
                TextureFormat.RGBA32,
                false,
                false);
            result.SetPixels32(output);
            result.Apply(false, false);
            return result;
        }

        private static float[] BoxBlurHorizontal(
            float[] source,
            int width,
            int height,
            int radius)
        {
            float[] result = new float[source.Length];
            for (int y = 0; y < height; y++)
            {
                float sum = 0f;
                for (int x = -radius; x <= radius; x++)
                    sum += source[y * width + Mathf.Clamp(x, 0, width - 1)];

                for (int x = 0; x < width; x++)
                {
                    result[y * width + x] = sum / (radius * 2f + 1f);
                    int removeX = Mathf.Clamp(x - radius, 0, width - 1);
                    int addX = Mathf.Clamp(x + radius + 1, 0, width - 1);
                    sum += source[y * width + addX]
                        - source[y * width + removeX];
                }
            }

            return result;
        }

        private static float[] BoxBlurVertical(
            float[] source,
            int width,
            int height,
            int radius)
        {
            float[] result = new float[source.Length];
            for (int x = 0; x < width; x++)
            {
                float sum = 0f;
                for (int y = -radius; y <= radius; y++)
                    sum += source[Mathf.Clamp(y, 0, height - 1) * width + x];

                for (int y = 0; y < height; y++)
                {
                    result[y * width + x] = sum / (radius * 2f + 1f);
                    int removeY = Mathf.Clamp(y - radius, 0, height - 1);
                    int addY = Mathf.Clamp(y + radius + 1, 0, height - 1);
                    sum += source[addY * width + x]
                        - source[removeY * width + x];
                }
            }

            return result;
        }

        private static bool TryGetVisibleBounds(
            IEnumerable<Renderer> renderers,
            out Bounds bounds)
        {
            bounds = default;
            bool found = false;

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null
                    || !renderer.enabled
                    || !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return found && bounds.size.sqrMagnitude > 0.000001f;
        }

        private static void ConfigureIconImporter(string iconPath)
        {
            TextureImporter importer =
                AssetImporter.GetAtPath(iconPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = IconSize;
            importer.SaveAndReimport();
        }

        private static void EnsureAssetFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;

            string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
            string name = Path.GetFileName(folderPath);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name))
                return;

            EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
