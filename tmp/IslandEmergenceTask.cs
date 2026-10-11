using System;
using System.IO;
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

internal class IslandEmergenceProbe : MonoBehaviour, IProp
{
    public Location Location => Location.None;
    public int Calls;
    public void Animate(bool instant, Action onFinished) { Calls++; onFinished?.Invoke(); }
}

[InitializeOnLoad]
internal static class IslandEmergenceTask
{
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    static StringBuilder Report;
    static IslandEmergenceTask() { EditorApplication.update += Tick; }
    static void Tick()
    {
        var request = Path.Combine(Root, "tmp/island-emergence-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (File.ReadAllText(request).Trim() == "stop-and-verify")
        {
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        }
        File.Delete(request); Report = new StringBuilder();
        try { Verify(); File.WriteAllText(Path.Combine(Root, "tmp/island-emergence-verify.txt"), "PASS\n" + Report); }
        catch (Exception ex) { File.WriteAllText(Path.Combine(Root, "tmp/island-emergence-verify.txt"), "FAIL\n" + Report + ex); Debug.LogException(ex); }
    }
    static object Get(object target, string name) => target.GetType().GetField(name, Flags).GetValue(target);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Flags).SetValue(target, value);
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Flags).Invoke(target, args);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); Report.AppendLine(message); }
    static HashSet<Tween> Tweens()
    {
        var result = new HashSet<Tween>(); var playing = DOTween.PlayingTweens(); var paused = DOTween.PausedTweens();
        if (playing != null) foreach (var t in playing) result.Add(t);
        if (paused != null) foreach (var t in paused) result.Add(t);
        return result;
    }
    static Island MakeIsland(string name, Vector3 position)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FarmingIsland/Prefabs/Islands/" + name + ".prefab");
        var island = Object.Instantiate(prefab).GetComponent<Island>();
        island.transform.position = position; island.transform.rotation = Quaternion.Euler(0, 90, 0);
        island.IsUnlocked = false; Call(island, "Awake");
        var probe = island.gameObject.AddComponent<IslandEmergenceProbe>();
        Set(island, "props", new List<IProp> { probe }); island.gameObject.SetActive(false);
        return island;
    }
    static void Place(PlayerController player, Vector3 position, bool swimming)
    {
        var controller = player.GetComponent<CharacterController>(); controller.enabled = false;
        player.transform.position = position; player.transform.rotation = Quaternion.Euler(0, 47, 0); controller.enabled = true;
        Set(player, "isSwimming", swimming); Set(player, "isGrounded", !swimming);
        Set(player, "velocity", Vector3.zero); Set(player, "locomotionMode", Enum.Parse(Get(player, "locomotionMode").GetType(), swimming ? "Swimming" : "Grounded"));
        Physics.SyncTransforms();
    }
    static void ManualIsland(Island island)
    {
        var tweens = DOTween.TweensByTarget(island.transform, false);
        Check(tweens != null && tweens.Count == 2, "Original island jump and scaling tweens remain");
        foreach (var t in tweens) t.SetUpdate(UpdateType.Manual, true);
    }
    static void RunLanding(PlayerController player, Island island, bool expectedPop)
    {
        var controller = player.GetComponent<CharacterController>(); var body = island.transform.Find("Colliders").GetComponent<BoxCollider>();
        var initial = player.transform.position; float speed = ((Vector3)Get(player, "velocity")).y; float apex = initial.y;
        const float dt = 1f / 120f;
        for (int i = 0; i < 240; i++)
        {
            DOTween.ManualUpdate(dt, dt); Physics.SyncTransforms();
            speed += -9.81f * dt;
            var hit = controller.Move(Vector3.up * speed * dt);
            if ((hit & CollisionFlags.Below) != 0 && speed < 0) speed = -2;
            Set(player, "velocity", Vector3.up * speed);
            Call(player, "UpdateSwimmingState"); Call(player, "UpdateSwimmingVisual");
            apex = Mathf.Max(apex, player.transform.position.y);
            if (float.IsNaN(player.transform.position.y) || Mathf.Abs(player.transform.position.x - initial.x) >= .02f
                || Mathf.Abs(player.transform.position.z - initial.z) >= .02f)
                throw new Exception("Trajectory must stay finite without sideways displacement: " + player.transform.position);
            if (i == 45 && expectedPop) Check(Physics.GetIgnoreCollision(controller, body), "Island collision stays ignored through growing/jumping phase");
            if (i == 125 && expectedPop)
                Check(!Physics.GetIgnoreCollision(controller, body) && controller.bounds.min.y > body.bounds.max.y + .1f,
                    "After appearance, collisions return while player is safely above surface");
        }
        Report.AppendLine("Trajectory stays finite without sideways displacement for 240 physics steps");
        Check(apex > initial.y + 2.3f, "Player makes a visible upward burst above island's 2-unit appearance jump");
        object[] surfaceArgs = { default(RaycastHit) }; Call(player, "TryGetSurfaceBelow", surfaceArgs);
        var finalSurface = (RaycastHit)surfaceArgs[0];
        Report.AppendLine("Landing: root=" + player.transform.position + ", feet=" + controller.bounds.min.y
            + ", islandTop=" + body.bounds.max.y + ", grounded=" + controller.isGrounded + ", swimming=" + player.IsSwimming
            + ", closest=" + (finalSurface.collider != null ? finalSurface.collider.name : "none"));
        Check(controller.isGrounded && Mathf.Abs(controller.bounds.min.y - body.bounds.max.y) < .1f && !player.IsSwimming,
            "Normal CharacterController gravity lands player upright on bought island");
        Check(((List<Collider>)Get(player, "islandEmergenceColliders")).Count == 0, "Collision ownership list cleared after landing");
        Check(island.GetComponent<IslandEmergenceProbe>().Calls == 1, "Existing single post-appearance prop initialization preserved");
    }
    static void Verify()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Isolated Editor physics checks outside Play Mode");
        Check(IslandManager.Instance == null && GamePushService.Instance == null && UIManager.Instance == null, "No live save/gameplay/UI/payment managers");
        foreach (var field in typeof(QuestEvents).GetFields(Flags))
            if (typeof(Delegate).IsAssignableFrom(field.FieldType)) Check(field.GetValue(null) == null, "No live quest listeners: " + field.Name);
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty; var random = UnityEngine.Random.state;
        var isolated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(isolated);
        var oldTweens = Tweens(); var guard = typeof(DOTween).GetField("initialized", Flags); bool initialized = (bool)guard.GetValue(null); guard.SetValue(null, true);
        var instance = typeof(IslandManager).GetField("<Instance>k__BackingField", Flags);
        PlayerController player = null; var errors = new List<string>();
        Application.LogCallback capture = (message, trace, type) => { if (type == LogType.Error || type == LogType.Exception) errors.Add(message); };
        Application.logMessageReceived += capture;
        try
        {
            var managerGo = new GameObject("Isolated save guard"); managerGo.SetActive(false);
            var manager = managerGo.AddComponent<IslandManager>(); var data = new GameData(); data.EnsureDefaults();
            Set(manager, "data", data); Set(manager, "isSaving", true); instance.SetValue(null, manager);
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FarmingIsland/Prefabs/Characters/Player.prefab")).GetComponent<PlayerController>();
            Call(player, "Awake"); var controller = player.GetComponent<CharacterController>();
            var sceneWater = (Collider)Get(player, "waterCollider");
            Report.AppendLine("Scene water top: " + (sceneWater != null ? sceneWater.bounds.max.y.ToString() : "none"));
            float waterTop = sceneWater != null ? sceneWater.bounds.max.y : -1f;
            var waterGo = new GameObject("Isolated water surface"); var water = waterGo.AddComponent<BoxCollider>();
            waterGo.transform.position = new Vector3(1000, waterTop - .05f, 1000); water.size = new Vector3(100, .1f, 100); Set(player, "waterCollider", water);
            var unrelatedGo = new GameObject("Unrelated collider"); unrelatedGo.transform.position = new Vector3(1050, 0, 1050); var unrelated = unrelatedGo.AddComponent<BoxCollider>();
            foreach (var name in new[] { "Island01", "Island02", "Island03" })
            {
                var island = MakeIsland(name, new Vector3(1000, 0, 1000));
                Place(player, new Vector3(1000, waterTop + .01f, 1000), true); var facing = player.transform.rotation;
                Physics.IgnoreCollision(controller, unrelated, true);
                island.Activate(player); ManualIsland(island);
                var body = island.transform.Find("Colliders").GetComponent<BoxCollider>();
                Check(!player.IsSwimming && ((Vector3)Get(player, "velocity")).y > 7f && player.transform.rotation == facing,
                    name + ": actual activation makes swimming buyer burst upward without turning him");
                Check(Physics.GetIgnoreCollision(controller, body) && Physics.GetIgnoreCollision(controller, unrelated),
                    name + ": only island collisions added; preexisting unrelated ignore remains");
                Check(controller.enabled && player.IsControllable && controller.bounds.min.y > 0,
                    name + ": capsule clears future surface without disabling movement/controller");
                Call(island, "Start"); Check(island.GetComponent<IslandEmergenceProbe>().Calls == 0, "Early Start still skips construction props");
                RunLanding(player, island, true);
                Check(Physics.GetIgnoreCollision(controller, unrelated), "Existing unrelated collision ignore remains after restoration");
                Physics.IgnoreCollision(controller, unrelated, false); Object.DestroyImmediate(island.gameObject);
            }
            foreach (var scenario in new[] { "outside", "above", "edge", "embedded" })
            {
                var island = MakeIsland("Island01", new Vector3(1000, 0, 1000));
                bool pop = scenario == "edge" || scenario == "embedded";
                var pos = scenario == "outside" ? new Vector3(1006, waterTop + .01f, 1000)
                    : scenario == "above" ? new Vector3(1000, 3, 1000)
                    : scenario == "edge" ? new Vector3(1004.2f, waterTop + .01f, 1000) : new Vector3(1000, -2, 1000);
                Place(player, pos, scenario != "above" && scenario != "embedded"); var before = player.transform.position;
                island.Activate(player); ManualIsland(island);
                Check(((((Vector3)Get(player, "velocity")).y > 0) == pop), scenario + ": only intersecting/embedded player receives impulse");
                if (!pop) Check(player.transform.position == before, scenario + ": unaffected player position preserved");
                foreach (var tween in DOTween.TweensByTarget(island.transform, false)) tween.Kill();
                Check(((List<Collider>)Get(player, "islandEmergenceColliders")).Count == 0, scenario + ": interrupted tween restores collision ownership");
                Object.DestroyImmediate(island.gameObject);
            }
            var interrupted = MakeIsland("Island02", new Vector3(1000, 0, 1000)); Place(player, new Vector3(1000, 0, 1000), true);
            interrupted.Activate(player); ManualIsland(interrupted); var interruptedBody = interrupted.transform.Find("Colliders").GetComponent<BoxCollider>();
            Call(player, "OnDisable");
            Check(!Physics.GetIgnoreCollision(controller, interruptedBody) && ((List<Collider>)Get(player, "islandEmergenceColliders")).Count == 0,
                "Player disable restores owned collision pairs before animation completion");
            DOTween.ManualUpdate(1.1f, 1.1f); Check(((List<Collider>)Get(player, "islandEmergenceColliders")).Count == 0, "Later completion is safe after disable cleanup");
            Object.DestroyImmediate(interrupted.gameObject);
            var ordinary = MakeIsland("Island01", new Vector3(1000, 0, 1000)); Place(player, new Vector3(1000, 0, 1000), true);
            ordinary.Activate(); ManualIsland(ordinary);
            Check(player.IsSwimming && ((Vector3)Get(player, "velocity")) == Vector3.zero, "Original parameterless activation API remains compatible and has no inferred buyer");
            DOTween.ManualUpdate(1.1f, 1.1f); Object.DestroyImmediate(ordinary.gameObject);
            var buyer = new GameObject("Isolated purchase owner").AddComponent<Purchaser>();
            Set(buyer, "price", 1); data.Coin = 0;
            Call(buyer, "OnTriggerEnter", controller);
            Check(Get(buyer, "currentPlayer") == player, "Purchaser tracks exact player collider rather than global tagged object");
            Call(buyer, "OnTriggerExit", controller); Check(Get(buyer, "currentPlayer") == null, "Purchase exit clears buyer context");
            Check((bool)Get(manager, "isSaving"), "Save guard remained active; no real progress or coin purchase executed");
        }
        finally
        {
            if (player != null) Call(player, "OnDisable");
            foreach (var tween in Tweens()) if (!oldTweens.Contains(tween)) tween.Kill();
            instance.SetValue(null, null); guard.SetValue(null, initialized); UnityEngine.Random.state = random;
            SceneManager.SetActiveScene(main); EditorSceneManager.CloseScene(isolated, true); Application.logMessageReceived -= capture;
        }
        Check(errors.Count == 0, "No Unity errors/exceptions: " + string.Join("; ", errors));
        Check(SceneManager.GetActiveScene() == main && main.isDirty == dirty, "Original scene, random, tweens and singleton state restored");
    }
}
