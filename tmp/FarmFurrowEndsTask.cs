using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class FarmFurrowEndsTask
{
    private static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    private const string Modules = "Assets/FarmingIsland/Prefabs/Farming/Modules/";
    private const string FarmPath = "Assets/FarmingIsland/Prefabs/Farming/Farm.prefab";
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    [Serializable] private class Report
    {
        public string error = "";
        public int combinations;
        public bool rowEndsAndSeams, colors, cropOrder, collidersAndTransforms, legacyWithoutEnd;
        public bool sceneDirtyBefore, sceneDirtyAfter;
        public string[] previews;
    }
    static FarmFurrowEndsTask() { EditorApplication.update += Tick; }
    private static void Tick()
    {
        string request = Path.Combine(Root, "tmp/farm-furrow-ends-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string command = File.ReadAllText(request).Trim();
        if (command == "validate" && EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        if (command == "validate") { Validate(); return; }
        try
        {
            using (var writer = new StreamWriter(Path.Combine(Root, "tmp/farm-furrow-ends-inspect.txt")))
            {
                writer.WriteLine("Playing: " + EditorApplication.isPlaying);
                foreach (string name in new[] { "FarmFurrowNew", "FarmFurrowEndNew", "Example" })
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Modules + name + ".prefab");
                    writer.WriteLine(name + " root: " + prefab.transform.localPosition + " rotation:" + prefab.transform.localRotation + " scale:" + prefab.transform.localScale);
                    foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
                    {
                        writer.WriteLine("  " + mf.name + " mesh=" + mf.sharedMesh.name + " bounds=" + mf.sharedMesh.bounds.ToString("F6") + " relative=" + (prefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix));
                        Matrix4x4 matrix = Matrix4x4.TRS(Vector3.zero, prefab.transform.localRotation, prefab.transform.localScale) * prefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                        Vector3[] points = mf.sharedMesh.vertices.Select(v => matrix.MultiplyPoint3x4(v)).ToArray();
                        Bounds oriented = new Bounds(points[0], Vector3.zero);
                        foreach (var point in points) oriented.Encapsulate(point);
                        writer.WriteLine("  Oriented bounds=" + oriented.ToString("F6"));
                        writer.WriteLine("  Unique points=" + string.Join("; ", points.Distinct().Select(v => v.ToString("F6"))));
                    }
                }
            }
        }
        catch (Exception exception) { File.WriteAllText(Path.Combine(Root, "tmp/farm-furrow-ends-inspect.txt"), exception.ToString()); }
    }

    private static void Validate()
    {
        var report = new Report();
        Scene scene = SceneManager.GetActiveScene(), preview = default;
        report.sceneDirtyBefore = scene.isDirty;
        bool async = ShaderUtil.allowAsyncCompilation;
        Material grass = null;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            GameObject middle = AssetDatabase.LoadAssetAtPath<GameObject>(Modules + "FarmFurrowNew.prefab");
            GameObject end = AssetDatabase.LoadAssetAtPath<GameObject>(Modules + "FarmFurrowEndNew.prefab");
            GameObject contents = PrefabUtility.LoadPrefabContents(FarmPath);
            try
            {
                var data = new SerializedObject(contents.GetComponent<FarmVisual>());
                data.FindProperty("furrowPrefab").objectReferenceValue = middle;
                data.FindProperty("furrowEndPrefab").objectReferenceValue = end;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(contents, FarmPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }

            preview = EditorSceneManager.NewPreviewScene();
            Soil source = AssetDatabase.LoadAssetAtPath<Soil>("Assets/FarmingIsland/Prefabs/Farming/Soil.prefab");
            foreach (bool alongWidth in new[] { false, true })
            for (int length = 2; length <= 6; length++) for (int width = 2; width <= 6; width++)
            {
                GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FarmPath), preview);
                Farm farm = root.GetComponent<Farm>(); FarmVisual visual = root.GetComponent<FarmVisual>();
                Set(visual, "furrowDirection", alongWidth ? FarmVisual.RowDirection.AlongWidth : FarmVisual.RowDirection.AlongLength);
                var soils = new List<Soil>(); var pieces = new List<Transform>();
                for (int x = 0; x < length; x++) for (int z = 0; z < width; z++)
                {
                    Soil soil = Object.Instantiate(source, root.transform); soil.transform.localPosition = new Vector3(x+.5f,0,z+.5f);
                    Invoke(soil, "Awake"); soil.Initialize(farm);
                    string collider = EditorJsonUtility.ToJson(soil.GetComponent<BoxCollider>());
                    Invoke(visual, "Attach", soil, x, z, length, width); soil.DisableShadowCasting();
                    Check(collider == EditorJsonUtility.ToJson(soil.GetComponent<BoxCollider>())
                        && soil.GetComponentsInChildren<Collider>().Length == 1, "Collider changed");
                    Check(soil.transform.localPosition == new Vector3(x+.5f,0,z+.5f) && soil.transform.localScale == Vector3.one
                        && soil.transform.localRotation == Quaternion.identity, "Soil transform changed");
                    Transform piece = soil.transform.GetChild(1);
                    int index = alongWidth ? z : x, count = alongWidth ? width : length;
                    Check(piece.name.StartsWith(index == 0 || index == count-1 ? "FarmFurrowEndNew" : "FarmFurrowNew"), "End selection failed");
                    Check(piece.GetComponent<MeshFilter>().sharedMesh == (index == 0 || index == count-1 ? end : middle).GetComponent<MeshFilter>().sharedMesh,
                        "Authored mesh not shared");
                    Vector3[] points = Points(piece);
                    Check(Mathf.Abs(points.Min(p => alongWidth ? p.z : p.x) - (index + (index == 0 ? .18f : 0))) < .00002f
                        && Mathf.Abs(points.Max(p => alongWidth ? p.z : p.x) - (index+1-(index == count-1 ? .18f : 0))) < .00002f,
                        "Row does not fit its cell");
                    Check(points.Max(p => p.y) > .13f && points.Max(p => p.y) < .15f, "Authored rotation lost");
                    soils.Add(soil); pieces.Add(piece);
                }
                for (int row = 0; row < (alongWidth ? length : width); row++)
                for (int index = 0; index < (alongWidth ? width : length)-1; index++)
                {
                    int a = alongWidth ? row*width+index : index*width+row;
                    int b = alongWidth ? a+1 : a+width;
                    CheckSeam(pieces[a], pieces[b], alongWidth, index+1);
                }
                report.combinations++;
                if (length == 6 && width == 5)
                {
                    Soil first = soils[0]; Renderer cap = pieces[0].GetComponent<Renderer>();
                    Invoke(first, "ApplySoilColor", farm.SoilWetColor(0)); Color wet = ColorOf(cap);
                    Invoke(first, "ApplySoilColor", farm.SoilDryColor(0)); Color dry = ColorOf(cap);
                    Check(wet != dry, "End does not react to watering");
                    Set(visual, "useCustomColors", false);
                    Invoke(first, "ApplySoilColor", farm.SoilWetColor(0));
                    Color soilWet = farm.SoilWetColor(0);
                    Check((ColorOf(cap) - new Color(soilWet.r*.78f,soilWet.g*.78f,soilWet.b*.78f,soilWet.a)).maxColorComponent < .00001f, "Legacy tint mismatch");
                    Set(visual, "useCustomColors", true);
                    first.RestoreTutorialState(Soil.State.Sprout);
                    Check(!first.transform.GetChild(0).name.StartsWith("Farm"), "Plant is not first");
                    Object.DestroyImmediate(first.transform.GetChild(0).gameObject);
                    first.RestoreTutorialState(Soil.State.Harvest);
                    Check(!first.transform.GetChild(0).name.StartsWith("Farm"), "Harvest is not first");
                    Object.DestroyImmediate(first.transform.GetChild(0).gameObject);
                    root.transform.SetPositionAndRotation(new Vector3(4,2,-3), Quaternion.Euler(0,32,0));
                    Check(Vector3.Distance(first.transform.position,root.transform.TransformPoint(new Vector3(.5f,0,.5f))) < .00001f, "Farm rotation failed");
                    root.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                    soils[1].transform.localScale = Vector3.zero;
                    Check(pieces[1].lossyScale == Vector3.zero, "Piece does not follow appearance scale");
                    soils[1].transform.localScale = Vector3.one;
                    if (!alongWidth)
                    {
                        for (int i = 0; i < 12; i += 2) soils[i].RestoreTutorialState(Soil.State.Sprout);
                        report.previews = RenderPreview(root, soils, farm, preview, out grass);
                    }
                }
                Object.DestroyImmediate(root);
            }
            report.rowEndsAndSeams = report.colors = report.cropOrder = report.collidersAndTransforms = true;
            GameObject fallback = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FarmPath), preview);
            FarmVisual fallbackVisual = fallback.GetComponent<FarmVisual>();
            Set(fallbackVisual, "furrowEndPrefab", null);
            Set(fallbackVisual, "furrowPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(Modules + "FarmFurrow.prefab"));
            Soil legacy = Object.Instantiate(source, fallback.transform); legacy.transform.localPosition = new Vector3(.5f,0,.5f);
            Invoke(legacy,"Awake"); legacy.Initialize(fallback.GetComponent<Farm>());
            Invoke(fallbackVisual,"Attach",legacy,0,0,2,2);
            Check(legacy.transform.GetChild(1).name.StartsWith("FarmFurrow(") && legacy.transform.GetChild(1).localRotation == Quaternion.identity,
                "Optional end changed legacy modules");
            report.legacyWithoutEnd = true;
            Object.DestroyImmediate(fallback);
        }
        catch (Exception exception) { report.error = exception.ToString(); }
        finally
        {
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            if (grass != null) Object.DestroyImmediate(grass);
            ShaderUtil.allowAsyncCompilation = async;
            report.sceneDirtyAfter = scene.isDirty;
            File.WriteAllText(Path.Combine(Root,"tmp/farm-furrow-ends-report.json"),JsonUtility.ToJson(report,true));
        }
    }
    private static Vector3[] Points(Transform piece) => piece.GetComponent<MeshFilter>().sharedMesh.vertices.Select(piece.TransformPoint).Distinct().ToArray();
    private static void CheckSeam(Transform a, Transform b, bool alongWidth, float boundary)
    {
        Vector3[] left = Points(a).Where(p => Mathf.Abs((alongWidth ? p.z : p.x)-boundary)<.00002f).ToArray();
        Vector3[] right = Points(b).Where(p => Mathf.Abs((alongWidth ? p.z : p.x)-boundary)<.00002f).ToArray();
        Check(left.Length > 0 && right.Length > 0 && left.All(p => right.Any(q => (p-q).sqrMagnitude < 1e-7f))
            && right.All(p => left.Any(q => (p-q).sqrMagnitude < 1e-7f)), "Furrow seam mismatch");
    }
    private static void Check(bool condition,string message) { if (!condition) throw new Exception(message); }
    private static object Invoke(object target,string name,params object[] args) => target.GetType().GetMethod(name,Private).Invoke(target,args);
    private static void Set(object target,string name,object value) => target.GetType().GetField(name,Private).SetValue(target,value);
    private static Color ColorOf(Renderer renderer) { var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block); return block.GetColor("_BaseColor"); }
    private static string[] RenderPreview(GameObject root,List<Soil> soils,Farm farm,Scene preview,out Material grass)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); SceneManager.MoveGameObjectToScene(ground,preview);
        ground.transform.position = new Vector3(3,-.045f,2.5f); ground.transform.localScale = new Vector3(12,.08f,11);
        grass = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/FarmingIsland/Materials/Soil.mat"));
        grass.SetColor("_BaseColor",new Color(.24f,.65f,.12f)); ground.GetComponent<Renderer>().sharedMaterial = grass;
        var sunRoot = new GameObject("Preview Sun",typeof(Light)); SceneManager.MoveGameObjectToScene(sunRoot,preview);
        Light sun = sunRoot.GetComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft; sunRoot.transform.rotation = Quaternion.Euler(50,-35,0);
        var cameraRoot = new GameObject("Preview Camera",typeof(Camera),typeof(UniversalAdditionalCameraData));
        SceneManager.MoveGameObjectToScene(cameraRoot,preview); Camera camera = cameraRoot.GetComponent<Camera>();
        camera.scene = preview; camera.orthographic = true; camera.orthographicSize = 4.1f;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.20f,.32f,.18f);
        camera.transform.position = new Vector3(8,7,-4); camera.transform.LookAt(new Vector3(3,0,2.5f));
        string dry = Render(camera,"tmp/farm-furrow-ends-dry.png");
        camera.transform.position = new Vector3(3,10,2.5f); camera.transform.rotation = Quaternion.Euler(90,0,0);
        string top = Render(camera,"tmp/farm-furrow-ends-top.png");
        foreach (Soil soil in soils)
        {
            int variant = (Mathf.FloorToInt(soil.transform.localPosition.x)+Mathf.FloorToInt(soil.transform.localPosition.z))%2;
            Invoke(soil,"ApplySoilColor",farm.SoilWetColor(variant));
        }
        camera.transform.position = new Vector3(8,3,-4); camera.transform.LookAt(new Vector3(3,0,2.5f));
        string wet = Render(camera,"tmp/farm-furrow-ends-wet.png");
        Object.DestroyImmediate(ground); Object.DestroyImmediate(sunRoot); Object.DestroyImmediate(cameraRoot);
        return new[] {dry,top,wet};
    }
    private static string Render(Camera camera,string path)
    {
        RenderTexture target = RenderTexture.GetTemporary(1200,900,24); Texture2D bitmap = null;
        RenderTexture previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target; camera.Render(); camera.Render(); RenderTexture.active = target;
            bitmap = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            bitmap.ReadPixels(new Rect(0,0,target.width,target.height),0,0); bitmap.Apply();
            File.WriteAllBytes(Path.Combine(Root,path),bitmap.EncodeToPNG()); return path;
        }
        finally
        {
            camera.targetTexture = null; RenderTexture.active = previous;
            if (bitmap != null) Object.DestroyImmediate(bitmap); RenderTexture.ReleaseTemporary(target);
        }
    }
}
