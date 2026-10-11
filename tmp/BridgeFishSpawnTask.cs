using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using CryingSnow.FarmingIsland;
using DG.Tweening;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal class BridgeFishSpawnProbe : MonoBehaviour, IProp
{
    public Location Location => Location.None;
    public int Calls;
    public bool LastInstant;
    public Vector3 LastScale;
    public void Animate(bool instant, Action onFinished)
    {
        Calls++; LastInstant = instant; LastScale = transform.localScale; onFinished?.Invoke();
    }
}

[InitializeOnLoad]
internal static class BridgeFishSpawnTask
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    static StringBuilder Report;
    static BridgeFishSpawnTask() { EditorApplication.update += Tick; }
    static void Tick()
    {
        string request = Path.Combine(Root, "tmp/bridge-fish-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string mode = File.ReadAllText(request).Trim(); File.Delete(request); Report = new StringBuilder();
        try
        {
            if (mode == "inspect") Inspect(); else if (mode == "verify") Verify(); else throw new Exception("Unknown mode");
            File.WriteAllText(Path.Combine(Root, "tmp/bridge-fish-" + mode + ".txt"), "PASS\n" + Report);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(Root, "tmp/bridge-fish-" + mode + ".txt"), "FAIL\n" + Report + ex);
            Debug.LogException(ex);
        }
    }
    static object Get(object target, string name) => target.GetType().GetField(name, Flags).GetValue(target);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Flags).SetValue(target, value);
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Flags).Invoke(target, args);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); Report.AppendLine(message); }
    static void Inspect()
    {
        Report.AppendLine("Editor Play Mode: " + EditorApplication.isPlaying);
        foreach (var spot in Object.FindObjectsByType<FishingSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!spot.gameObject.scene.IsValid()) continue;
            Report.AppendLine("Spot " + spot.transform.position + ", scale=" + spot.transform.lossyScale + ", active=" + spot.gameObject.activeInHierarchy);
            foreach (var fish in spot.GetComponentsInChildren<FishController>(true))
                Report.AppendLine("Fish " + fish.name + " local=" + fish.transform.localPosition + " world=" + fish.transform.position + " scale=" + fish.transform.lossyScale);
        }
    }
    static void Spawn(FishingSpot spot, int index, float delay)
    {
        var routine = (IEnumerator)Call(spot, "SpawnFish", index, delay);
        Check(routine.MoveNext() && routine.Current is WaitForSeconds, "Spawn keeps its configured delay");
        Check(routine.MoveNext() && routine.Current is WaitWhile, "Spawn keeps fishing-session wait");
        Check(!routine.MoveNext(), "Actual fish creation completed after both waits");
    }
    static void CheckFish(FishingSpot spot, FishController fish, FishController prefab)
    {
        float radius = (float)Get(spot, "swimRadius");
        Check(fish.transform.parent == spot.transform && fish.transform.localPosition.Flatten().magnitude <= radius + .001f,
            prefab.name + ": spawn stays within authored swim radius under fishing spot");
        Check(Vector3.Distance(fish.transform.localScale, prefab.transform.localScale) < .0001f,
            prefab.name + ": normal authored fish size preserved");
        Check(Vector3.Distance((Vector3)Get(fish, "swimSpot"), spot.transform.position) < .0001f
            && Mathf.Approximately(fish.SwimDepth, spot.transform.position.y),
            prefab.name + ": swimming center/depth captured at finished bridge position");
        Check(fish.FishItem == prefab.FishItem, prefab.name + ": existing item/reward reference preserved");
        var animator = fish.GetComponent<Animator>(); animator.Rebind(); animator.Update(.1f);
        foreach (var renderer in fish.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh = new Mesh();
            try
            {
                renderer.BakeMesh(mesh);
                Check(mesh.bounds.size.magnitude > .01f && mesh.bounds.size.magnitude < 5f,
                    prefab.name + ": evaluated animated mesh remains normal size (" + mesh.bounds.size + ")");
            }
            finally { Object.DestroyImmediate(mesh); }
        }
    }
    static void Verify()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Isolated Editor checks run outside Play Mode");
        Check(IslandManager.Instance == null && GamePushService.Instance == null && UIManager.Instance == null,
            "No live gameplay/payment managers");
        foreach (var field in typeof(QuestEvents).GetFields(Flags))
            if (typeof(Delegate).IsAssignableFrom(field.FieldType))
                Check(field.GetValue(null) == null, "No live quest listener: " + field.Name);
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty; var random = UnityEngine.Random.state;
        var isolated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(isolated);
        var instanceField = typeof(IslandManager).GetField("<Instance>k__BackingField", Flags);
        var tweenGuard = typeof(DOTween).GetField("initialized", Flags); bool initialized = (bool)tweenGuard.GetValue(null);
        tweenGuard.SetValue(null, true);
        try
        {
            var managerGo = new GameObject("Isolated manager"); managerGo.SetActive(false);
            var manager = managerGo.AddComponent<IslandManager>();
            Set(manager, "data", new GameData()); Set(manager, "isSaving", true); instanceField.SetValue(null, manager);
            foreach (string name in new[] { "Bridge01", "Bridge02", "Bridge03" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FarmingIsland/Prefabs/Islands/" + name + ".prefab");
                var island = Object.Instantiate(prefab).GetComponent<Island>();
                island.transform.position = new Vector3(35, 0, -45); island.transform.rotation = Quaternion.Euler(0, 90, 0);
                island.IsUnlocked = false; island.gameObject.SetActive(false);
                var probe = island.gameObject.AddComponent<BridgeFishSpawnProbe>(); Call(island, "Awake");
                var spot = island.GetComponentInChildren<FishingSpot>(true); Call(spot, "Awake");
                var fishPrefabs = (FishController[])Get(spot, "fishPrefabs");
                island.Activate();
                Check(island.IsUnlocked && (bool)Get(island, "isActivating") && island.transform.localScale == Vector3.zero,
                    name + ": unlocked flag and activation guard set before enabling collapsed bridge");
                Call(island, "Start");
                Check(probe.Calls == 0 && spot.GetComponentsInChildren<FishController>(true).Length == 0,
                    name + ": first Start does not create props/fish during construction tween");
                var tweens = DOTween.TweensByTarget(island.transform, false);
                Check(tweens != null && tweens.Count == 2, name + ": original jump and scale animation preserved");
                foreach (var tween in tweens) tween.SetUpdate(UpdateType.Manual, true);
                DOTween.ManualUpdate(.35f, .35f);
                Check(probe.Calls == 0 && (bool)Get(island, "isActivating"), name + ": no premature initialization mid-animation");
                DOTween.ManualUpdate(.75f, .75f);
                Check(!(bool)Get(island, "isActivating") && island.transform.localScale == Vector3.one
                    && Vector3.Distance(island.transform.position, new Vector3(35, 0, -45)) < .001f,
                    name + ": activation completes at normal size and final world position");
                Check(probe.Calls == 1 && !probe.LastInstant && probe.LastScale == Vector3.one,
                    name + ": props initialized exactly once after construction, with existing reveal animation");
                island.Activate(); Check(probe.Calls == 1, name + ": repeated Activate cannot duplicate initialization");
                for (int i = 0; i < fishPrefabs.Length; i++)
                {
                    Spawn(spot, i, .1f * (i + 1));
                    var list = (List<FishController>)Get(spot, "fishList"); var fish = list[list.Count - 1];
                    Check(fish.transform.localScale == Vector3.zero, fish.name + ": delayed spawn starts hidden");
                    var appearance = DOTween.TweensByTarget(fish.transform, false);
                    Check(appearance != null && appearance.Count == 1, fish.name + ": existing appearance tween preserved");
                    appearance[0].SetUpdate(UpdateType.Manual, true); DOTween.ManualUpdate(1.1f, 1.1f);
                    CheckFish(spot, fish, fishPrefabs[i]);
                    // Newly generated respawn follows the same real code, without constructing or changing a save.
                    Spawn(spot, i, 90f); list = (List<FishController>)Get(spot, "fishList"); var respawn = list[list.Count - 1];
                    appearance = DOTween.TweensByTarget(respawn.transform, false);
                    foreach (var tween in appearance) tween.SetUpdate(UpdateType.Manual, true);
                    DOTween.ManualUpdate(1.1f, 1.1f); CheckFish(spot, respawn, fishPrefabs[i]);
                }
                Call(spot, "OnDisable"); Object.DestroyImmediate(island.gameObject);
                // Saved unlocked bridge still initializes normally at startup, without construction.
                island = Object.Instantiate(prefab).GetComponent<Island>(); island.IsUnlocked = true;
                probe = island.gameObject.AddComponent<BridgeFishSpawnProbe>(); Call(island, "Awake"); Call(island, "Start");
                Check(probe.Calls == 1 && probe.LastInstant, name + ": saved unlocked bridge keeps instant initialization");
                Object.DestroyImmediate(island.gameObject);
            }
            // Reproduce the old parent conversion, then exercise fixed spawning while an ancestor is tiny.
            var moving = new GameObject("Tiny parent regression"); moving.transform.position = new Vector3(70, 0, -30);
            moving.transform.localScale = Vector3.one * .001f;
            var localSpotGo = new GameObject("Isolated fishing spot"); localSpotGo.transform.SetParent(moving.transform, false);
            var localSpot = localSpotGo.AddComponent<FishingSpot>(); Call(localSpot, "Awake");
            var fishPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FarmingIsland/Prefabs/Fish/Goldfish.prefab").GetComponent<FishController>();
            Set(localSpot, "fishPrefabs", new[] { fishPrefab });
            Set(localSpot, "swimSpeed", 0f); // Isolate parenting from movement while testing tiny ancestor.
            var old = new GameObject("Old conversion reproduction"); old.transform.position = localSpot.transform.position + Vector3.right;
            old.transform.SetParent(localSpot.transform, true);
            Spawn(localSpot, 0, 0); var localFish = ((List<FishController>)Get(localSpot, "fishList"))[0];
            moving.transform.localScale = Vector3.one;
            Check(Vector3.Distance(old.transform.position, localSpot.transform.position) > 999,
                "Old world-preserving parent reproduces fish hundreds of units from bridge after growth");
            Check(localFish.transform.localPosition.Flatten().magnitude <= 2.001f
                && Vector3.Distance(localFish.transform.localScale, fishPrefab.transform.localScale) < .0001f,
                "Fixed direct-child spawn stays bounded and normal-sized after tiny-parent growth");
            Call(localSpot, "OnDisable"); Object.DestroyImmediate(moving);
            Check((bool)Get(manager, "isSaving"), "In-memory save guard remained active; no live save was loaded or written");
        }
        finally
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.gameObject.scene == isolated) DOTween.Kill(t, false);
            instanceField.SetValue(null, null); tweenGuard.SetValue(null, initialized); UnityEngine.Random.state = random;
            SceneManager.SetActiveScene(main); EditorSceneManager.CloseScene(isolated, true);
        }
        Check(SceneManager.GetActiveScene() == main && main.isDirty == dirty, "Original scene and dirty state restored");
    }
}
