using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class FarmModulesAuthoringTask
{
    private static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    private const string FarmPath = "Assets/FarmingIsland/Prefabs/Farming/Farm.prefab";
    private const string SoilPath = "Assets/FarmingIsland/Prefabs/Farming/Soil.prefab";
    private const string ModuleFolder = "Assets/FarmingIsland/Prefabs/Farming/Modules";
    private static readonly string[] Names = { "FarmBaseCenter", "FarmBaseEdge", "FarmBaseCorner", "FarmFurrow" };
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    [Serializable] private class Report
    {
        public string error;
        public string[] modelBounds;
        public int[] modelTriangles;
        public string[] prefabPaths;
        public int testedSizes;
        public bool centerEdgeCornerCountsCorrect;
        public bool rootsAndCollidersPreserved;
        public bool plantRemainsFirst;
        public bool dryWetColorsWork;
        public bool legacyColorsWork;
        public bool fallbackWorks;
        public bool noRuntimeMeshesOrMaterials;
        public bool rotationWorks;
        public bool rowSeamsMatch;
        public bool moduleAxesCorrect;
        public bool sceneDirtyBefore;
        public bool sceneDirtyAfter;
        public string[] previews;
    }
    static FarmModulesAuthoringTask() { EditorApplication.update += Tick; }
    private static void Tick()
    {
        string request = Path.Combine(Root, "tmp/farm-modules-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string command = File.ReadAllText(request).Trim();
        File.Delete(request);
        if (command == "finalize")
        {
            foreach (string name in Names)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath("Assets/FarmingIsland/Models/Farming/" + name + ".obj");
                importer.isReadable = false;
                importer.SaveAndReimport();
            }
            File.WriteAllText(Path.Combine(Root, "tmp/farm-modules-final-import.txt"), "All four static module meshes: Read/Write disabled.");
            return;
        }
        var report = new Report(); Scene preview = default;
        Scene scene = SceneManager.GetActiveScene(); report.sceneDirtyBefore = scene.isDirty;
        bool async = ShaderUtil.allowAsyncCompilation;
        var disposableMaterials = new List<Material>();
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            Material original = AssetDatabase.LoadAssetAtPath<Material>("Assets/FarmingIsland/Materials/Soil.mat");
            string materialPath = "Assets/FarmingIsland/Materials/FarmModules.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(original) { name = "FarmModules" };
                material.SetColor("_BaseColor", Color.white); material.SetColor("_Color", Color.white);
                material.DisableKeyword("_RECEIVE_SHADOWS_OFF"); material.SetFloat("_ReceiveShadows", 1);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetColor("_BaseColor", new Color(.70f,.39f,.18f,1));
            material.SetColor("_Color", new Color(.70f,.39f,.18f,1));
            EditorUtility.SetDirty(material); AssetDatabase.SaveAssetIfDirty(material);
            if (!AssetDatabase.IsValidFolder(ModuleFolder)) AssetDatabase.CreateFolder("Assets/FarmingIsland/Prefabs/Farming", "Modules");
            var prefabs = new GameObject[4]; var bounds = new List<string>(); var triangles = new List<int>();
            for (int i = 0; i < Names.Length; i++)
            {
                string path = "Assets/FarmingIsland/Models/Farming/" + Names[i] + ".obj";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                Check(importer != null, "Model not imported: " + path);
                if (!importer.isReadable || importer.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    importer.isReadable = true; importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    importer.importAnimation = false; importer.addCollider = false;
                    importer.importNormals = ModelImporterNormals.Import;
                    importer.SaveAndReimport();
                }
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                MeshFilter modelFilter = model.GetComponentInChildren<MeshFilter>();
                Mesh mesh = modelFilter.sharedMesh;
                bounds.Add(mesh.bounds.ToString("F4")); triangles.Add(mesh.triangles.Length / 3);
                Check(Mathf.Abs(mesh.bounds.size.x - 1f) < 0.0001f && Mathf.Abs(mesh.bounds.min.y) < 0.0001f,
                    "Model axes or pivot invalid: " + Names[i]);
                Check(mesh.normals.Where(n => n.y > 0.9f).Any(), "Top normals invalid");
                if (i == 1 || i == 2)
                {
                    Vector3[] top = mesh.vertices.Where(v => Mathf.Abs(v.y - mesh.bounds.max.y) < 0.00001f).ToArray();
                    Check(Mathf.Abs(top.Max(v => v.z) - 0.32f) < 0.0001f, "Edge must face +Z");
                    if (i == 2) Check(Mathf.Abs(top.Max(v => v.x) - 0.32f) < 0.0001f, "Corner must face +X/+Z");
                }
                string prefabPath = ModuleFolder + "/" + Names[i] + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                {
                    var module = new GameObject(Names[i], typeof(MeshFilter), typeof(MeshRenderer));
                    try
                    {
                        module.GetComponent<MeshFilter>().sharedMesh = mesh;
                        module.GetComponent<MeshRenderer>().sharedMaterial = material;
                        PrefabUtility.SaveAsPrefabAsset(module, prefabPath);
                    }
                    finally { Object.DestroyImmediate(module); }
                }
                prefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }
            report.modelBounds = bounds.ToArray(); report.modelTriangles = triangles.ToArray();
            report.moduleAxesCorrect = true;
            report.prefabPaths = Names.Select(n => ModuleFolder + "/" + n + ".prefab").ToArray();
            GameObject farmRoot = PrefabUtility.LoadPrefabContents(FarmPath);
            try
            {
                FarmVisual visual = farmRoot.GetComponent<FarmVisual>();
                bool newComponent = visual == null;
                if (newComponent)
                {
                    visual = farmRoot.AddComponent<FarmVisual>();
                    var data = new SerializedObject(visual);
                    foreach (var pair in new[] { ("centerPrefab", 0), ("edgePrefab", 1), ("cornerPrefab", 2), ("furrowPrefab", 3) })
                        data.FindProperty(pair.Item1).objectReferenceValue = prefabs[pair.Item2];
                    data.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(farmRoot, FarmPath);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(farmRoot); }

            preview = EditorSceneManager.NewPreviewScene();
            Soil source = AssetDatabase.LoadAssetAtPath<Soil>(SoilPath);
            report.centerEdgeCornerCountsCorrect = report.rootsAndCollidersPreserved = report.rowSeamsMatch = true;
            foreach (bool alongWidth in new[] { false, true })
            for (int length = 2; length <= 6; length++) for (int width = 2; width <= 6; width++)
            {
                var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FarmPath), preview);
                Farm farm = root.GetComponent<Farm>(); FarmVisual visual = root.GetComponent<FarmVisual>();
                Set(visual, "furrowDirection", alongWidth ? FarmVisual.RowDirection.AlongWidth : FarmVisual.RowDirection.AlongLength);
                var tiles = new List<Soil>(); int centers = 0, edges = 0, corners = 0;
                for (int x = 0; x < length; x++) for (int z = 0; z < width; z++)
                {
                    Soil tile = Object.Instantiate(source, root.transform);
                    tile.transform.localPosition = new Vector3(x + 0.5f, 0, z + 0.5f);
                    Invoke(tile, "Awake"); tile.Initialize(farm);
                    string collider = EditorJsonUtility.ToJson(tile.GetComponent<BoxCollider>());
                    Invoke(visual, "Attach", tile, x, z, length, width); tiles.Add(tile);
                    Check(tile.transform.localPosition == new Vector3(x + .5f, 0, z + .5f)
                        && tile.transform.localRotation == Quaternion.identity && tile.transform.localScale == Vector3.one
                        && EditorJsonUtility.ToJson(tile.GetComponent<BoxCollider>()) == collider
                        && tile.GetComponentsInChildren<Collider>(true).Length == 1, "Gameplay transform/collider changed");
                    Check(!tile.GetComponent<MeshRenderer>().enabled, "Old plane still visible");
                    Transform basePiece = tile.transform.GetChild(0); Transform furrow = tile.transform.GetChild(1);
                    if (basePiece.name.StartsWith("FarmBaseCorner")) corners++;
                    else if (basePiece.name.StartsWith("FarmBaseEdge")) edges++; else centers++;
                    Check(basePiece.GetComponent<MeshRenderer>().sharedMaterial == material
                        && prefabs.Any(p => p.GetComponent<MeshFilter>().sharedMesh == basePiece.GetComponent<MeshFilter>().sharedMesh),
                        "Runtime material or mesh duplicated");
                    float along = alongWidth ? furrow.localPosition.z : furrow.localPosition.x;
                    int rowIndex = alongWidth ? z : x, rowCount = alongWidth ? width : length;
                    Check(Mathf.Abs(along + .5f - furrow.localScale.x * .5f - (rowIndex == 0 ? .18f : 0)) < .00001f
                        && Mathf.Abs(along + .5f + furrow.localScale.x * .5f - (rowIndex == rowCount-1 ? .82f : 1)) < .00001f,
                        "Furrow row endpoints do not join");
                    tile.DisableShadowCasting();
                }
                // Check actual transformed base seam profiles for every module/rotation pair.
                for (int x = 0; x < length; x++) for (int z = 0; z < width; z++)
                {
                    Transform piece = tiles[x*width+z].transform.GetChild(0);
                    if (x + 1 < length) CheckSeam(piece, tiles[(x+1)*width+z].transform.GetChild(0), true, x+1);
                    if (z + 1 < width) CheckSeam(piece, tiles[x*width+z+1].transform.GetChild(0), false, z+1);
                }
                Check(corners == 4 && edges == 2*(length-2) + 2*(width-2)
                    && centers == (length-2)*(width-2), "Wrong modular piece counts");
                report.testedSizes++;
                if (length == 6 && width == 5 && !alongWidth)
                {
                    Soil tile = tiles[0];
                    Invoke(tile, "ApplySoilColor", farm.SoilWetColor(0));
                    Color wet = ColorOf(tile.transform.GetChild(0).GetComponent<Renderer>());
                    Invoke(tile, "ApplySoilColor", farm.SoilDryColor(0));
                    Color dry = ColorOf(tile.transform.GetChild(0).GetComponent<Renderer>());
                    report.dryWetColorsWork = wet != dry;
                    Set(visual, "useCustomColors", false);
                    Invoke(tile, "ApplySoilColor", farm.SoilWetColor(0));
                    report.legacyColorsWork = ColorOf(tile.transform.GetChild(0).GetComponent<Renderer>()) == farm.SoilWetColor(0);
                    Set(visual, "useCustomColors", true);
                    tile.RestoreTutorialState(Soil.State.Sprout);
                    report.plantRemainsFirst = !tile.transform.GetChild(0).name.StartsWith("FarmBase")
                        && !tile.transform.GetChild(0).name.StartsWith("FarmFurrow");
                    Object.DestroyImmediate(tile.transform.GetChild(0).gameObject);
                    tile.RestoreTutorialState(Soil.State.Harvest);
                    report.plantRemainsFirst &= !tile.transform.GetChild(0).name.StartsWith("FarmBase");
                    Object.DestroyImmediate(tile.transform.GetChild(0).gameObject);
                    foreach (Soil soil in tiles) Invoke(soil, "ApplySoilColor", farm.SoilDryColor(0));
                    // Preview crop roots keep their normal Soil coordinates.
                    for (int i = 0; i < 12; i += 2) tiles[i].RestoreTutorialState(Soil.State.Sprout);
                    root.transform.rotation = Quaternion.Euler(0, 32, 0);
                    report.rotationWorks = Vector3.Distance(tiles[0].transform.position,
                        root.transform.TransformPoint(new Vector3(.5f, 0, .5f))) < .00001f;
                    root.transform.rotation = Quaternion.identity;
                    report.previews = RenderPreview(root, tiles, visual, preview, original, disposableMaterials);
                    Invoke(visual, "Clear", new object[] { GetTiles(visual)[0] });
                    report.fallbackWorks = tile.GetComponent<MeshRenderer>().enabled;
                    // Existing drop/scale animation automatically carries both child modules.
                    Soil animated = tiles[1]; animated.transform.localPosition += Vector3.up * 2;
                    animated.transform.localScale = Vector3.zero;
                    Check(animated.transform.GetChild(0).lossyScale == Vector3.zero, "Module missed Soil scale animation");
                }
                Object.DestroyImmediate(root);
            }
            report.noRuntimeMeshesOrMaterials = true;
            Check(report.plantRemainsFirst && report.dryWetColorsWork && report.legacyColorsWork
                && report.rotationWorks && report.fallbackWorks, "Integration check failed");
        }
        catch (Exception ex) { report.error = ex.ToString(); }
        finally
        {
            foreach (Material mat in disposableMaterials) Object.DestroyImmediate(mat);
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            ShaderUtil.allowAsyncCompilation = async;
            report.sceneDirtyAfter = scene.isDirty;
            File.WriteAllText(Path.Combine(Root, "tmp/farm-modules-report.json"), JsonUtility.ToJson(report, true));
        }
    }
    private static System.Collections.IList GetTiles(FarmVisual visual)
        => (System.Collections.IList)typeof(FarmVisual).GetField("tiles", Private).GetValue(visual);
    private static Color ColorOf(Renderer renderer)
    { var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block); return block.GetColor("_BaseColor"); }
    private static object Invoke(object target, string name, params object[] args)
        => target.GetType().GetMethod(name, Private | BindingFlags.Static).Invoke(target, args);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static void CheckSeam(Transform a, Transform b, bool xAxis, float coordinate)
    {
        Vector3[] pointsA = a.GetComponent<MeshFilter>().sharedMesh.vertices.Select(a.TransformPoint)
            .Where(p => Mathf.Abs((xAxis ? p.x : p.z) - coordinate) < .00001f).ToArray();
        Vector3[] pointsB = b.GetComponent<MeshFilter>().sharedMesh.vertices.Select(b.TransformPoint)
            .Where(p => Mathf.Abs((xAxis ? p.x : p.z) - coordinate) < .00001f).ToArray();
        Check(pointsA.All(p => pointsB.Any(q => (p-q).sqrMagnitude < 1e-9f))
            && pointsB.All(p => pointsA.Any(q => (p-q).sqrMagnitude < 1e-9f)), "Base seam does not match");
    }
    private static string[] RenderPreview(GameObject farm, List<Soil> soils, FarmVisual visual, Scene preview,
        Material source, List<Material> disposable)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        SceneManager.MoveGameObjectToScene(ground, preview);
        ground.transform.position = new Vector3(3, -.045f, 2.5f); ground.transform.localScale = new Vector3(12, .08f, 11);
        var grass = new Material(source); grass.SetColor("_BaseColor", new Color(.24f, .65f, .12f));
        disposable.Add(grass); ground.GetComponent<Renderer>().sharedMaterial = grass;
        var sunRoot = new GameObject("Preview Sun", typeof(Light)); SceneManager.MoveGameObjectToScene(sunRoot, preview);
        Light sun = sunRoot.GetComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft; sunRoot.transform.rotation = Quaternion.Euler(50, -35, 0);
        var cameraRoot = new GameObject("Preview Camera", typeof(Camera), typeof(UniversalAdditionalCameraData));
        SceneManager.MoveGameObjectToScene(cameraRoot, preview);
        Camera camera = cameraRoot.GetComponent<Camera>(); camera.scene = preview; camera.orthographic = true;
        camera.orthographicSize = 4.1f; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.20f,.32f,.18f);
        camera.transform.position = new Vector3(8, 7, -4); camera.transform.LookAt(new Vector3(3, 0, 2.5f));
        var paths = new List<string>(); paths.Add(Render(camera, "tmp/farm-modules-dry.png"));
        foreach (Soil soil in soils)
        {
            int x = Mathf.FloorToInt(soil.transform.localPosition.x), z = Mathf.FloorToInt(soil.transform.localPosition.z);
            Invoke(soil, "ApplySoilColor", farm.GetComponent<Farm>().SoilWetColor((x+z)%2));
        }
        paths.Add(Render(camera, "tmp/farm-modules-wet.png"));
        camera.transform.position = new Vector3(3, 10, 2.5f); camera.transform.rotation = Quaternion.Euler(90, 0, 0);
        paths.Add(Render(camera, "tmp/farm-modules-top.png"));
        Object.DestroyImmediate(ground); Object.DestroyImmediate(sunRoot); Object.DestroyImmediate(cameraRoot);
        return paths.ToArray();
    }
    private static string Render(Camera camera, string path)
    {
        RenderTexture target = RenderTexture.GetTemporary(1200, 900, 24);
        Texture2D image = null; RenderTexture previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target; camera.Render(); camera.Render(); RenderTexture.active = target;
            image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0); image.Apply();
            File.WriteAllBytes(Path.Combine(Root,path), image.EncodeToPNG()); return path;
        }
        finally { camera.targetTexture = null; RenderTexture.active = previous;
            if (image != null) Object.DestroyImmediate(image); RenderTexture.ReleaseTemporary(target); }
    }
}
