using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using CryingSnow.FarmingIsland;
using DG.Tweening;
using GamePush;
using Plugins.GamePush.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class FarmHeldActionTask
{
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    static StringBuilder Report;
    static FarmHeldActionTask() { EditorApplication.update += Tick; }
    static void Tick()
    {
        string request = Path.Combine(Root, "tmp/farm-held-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        File.Delete(request); Report = new StringBuilder();
        try { Verify(); File.WriteAllText(Path.Combine(Root, "tmp/farm-held-verify.txt"), "PASS\n" + Report); }
        catch (Exception ex) { File.WriteAllText(Path.Combine(Root, "tmp/farm-held-verify.txt"), "FAIL\n" + Report + ex); Debug.LogException(ex); }
    }
    static object Get(object target, string name) => target.GetType().GetField(name, Flags).GetValue(target);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Flags).SetValue(target, value);
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Flags).Invoke(target, args);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); Report.AppendLine(message); }
    static List<Soil> Soils(Farm farm) => (List<Soil>)Get(farm, "soils");
    static void InputTick(PlayerController player) { Physics.SyncTransforms(); Call(player, "HandleFarmActionInput"); }
    static void Hold(MobileControlsUI source, bool held)
    {
        Set(source, "<ActionHeld>k__BackingField", held);
        Set(source, "<ActionDown>k__BackingField", false); Set(source, "<ActionUp>k__BackingField", false);
    }
    static Farm Field(Vector3 position)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FarmingIsland/Prefabs/Farming/Farm.prefab");
        var farm = Object.Instantiate(prefab).GetComponent<Farm>(); farm.transform.position = position;
        // Author normal soil instances in the isolated scene, initializing their renderer cache before Farm attaches them.
        Set(farm, "length", 2); Set(farm, "width", 2); Set(farm, "soilLayer", 1 << LayerMask.NameToLayer("Soil"));
        Call(farm, "CreateTrigger");
        var template = (Soil)Get(farm, "soilPrefab"); var list = Soils(farm);
        var visual = farm.GetComponent<FarmVisual>();
        var update = (Action)Delegate.CreateDelegate(typeof(Action), farm, "UpdateFarmState");
        for (int x = 0; x < 2; x++) for (int z = 0; z < 2; z++)
        {
            var soil = Object.Instantiate(template, farm.transform);
            soil.transform.localPosition = new Vector3(x + .5f, 0, z + .5f); Call(soil, "Awake"); soil.Initialize(farm);
            if (visual != null) Call(visual, "Attach", soil, x, z, 2, 2);
            soil.OnStateChanged += update; list.Add(soil); soil.gameObject.SetActive(false);
        }
        Set(farm, "nearbySoilBuffer", new Collider[list.Count]);
        var positions = list.Select(soil => soil.transform.localPosition).ToArray();
        var scales = list.Select(soil => soil.transform.localScale).ToArray();
        int finished = 0; ((IProp)farm).Animate(false, () => finished++);
        Check(farm.IsReady && finished == 1 && list.All(soil => soil.gameObject.activeSelf),
            "Newly unlocked field and trigger appear immediately; completion callback fires once");
        for (int i = 0; i < list.Count; i++)
            Check(list[i].transform.localPosition == positions[i] && list[i].transform.localScale == scales[i]
                && !DOTween.IsTweening(list[i].transform), "Soil " + i + ": no drop/scale/reveal tween or geometry shift");
        ((IProp)farm).Animate(true, () => finished++);
        Check(finished == 2 && farm.IsReady, "Saved unlocked field uses the same immediate appearance");
        return farm;
    }
    static void CompletePhase(Farm farm, Soil.State state, PlayerController player)
    {
        foreach (var soil in Soils(farm))
        {
            soil.StopAllCoroutines(); soil.SetSoilState(state, player.transform);
        }
        Physics.SyncTransforms();
    }
    static void Tool(PlayerController player, int expected, string message)
    {
        var tools = (GameObject[])Get(player, "farmTools");
        Check(tools[expected] != null && tools[expected].activeSelf
            && tools.Where((tool, i) => i != expected && tool != null).All(tool => !tool.activeSelf), message);
    }
    static HashSet<Tween> ActiveTweens()
    {
        var set = new HashSet<Tween>(); var playing = DOTween.PlayingTweens(); var paused = DOTween.PausedTweens();
        if (playing != null) foreach (var t in playing) set.Add(t);
        if (paused != null) foreach (var t in paused) set.Add(t);
        return set;
    }
    static void Verify()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Checks run in isolated Editor scene outside Play Mode");
        Check(IslandManager.Instance == null && UIManager.Instance == null && GamePushService.Instance == null,
            "No live gameplay/UI/payment managers");
        foreach (var field in typeof(QuestEvents).GetFields(Flags))
            if (typeof(Delegate).IsAssignableFrom(field.FieldType)) Check(field.GetValue(null) == null, "Quest listener absent: " + field.Name);
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty; var random = UnityEngine.Random.state;
        var wrapper = GP_SettingsWrap.instance; var savedSettings = wrapper.settings;
        var savedGp = typeof(GP_Settings).GetField("_instance", Flags).GetValue(null);
        var platform = ScriptableObject.CreateInstance<GP_PlatformSettings>(); platform.IsMobile = true;
        var instance = typeof(IslandManager).GetField("<Instance>k__BackingField", Flags);
        var mobileInstance = typeof(MobileControlsUI).GetField("<Instance>k__BackingField", Flags);
        var savedMobile = mobileInstance.GetValue(null);
        var guard = typeof(DOTween).GetField("initialized", Flags); var savedInitialized = (bool)guard.GetValue(null);
        var oldTweens = ActiveTweens();
        var tweenInstance = typeof(DOTween).GetField("instance", Flags); var savedTweenInstance = tweenInstance.GetValue(null);
        var isolated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(isolated);
        PlayerController player = null; Farm a = null, b = null;
        var errors = new List<string>();
        Application.LogCallback capture = (message, trace, type) => { if (type == LogType.Error || type == LogType.Exception) errors.Add(message); };
        Application.logMessageReceived += capture;
        try
        {
            wrapper.settings = new GP_Settings { platformSettings = platform, viewLogs = false };
            GP_Settings.instance = wrapper.settings; guard.SetValue(null, true);
            if (savedTweenInstance == null)
            {
                var runner = new GameObject("Isolated Editor coroutine host");
                var component = runner.AddComponent(typeof(DOTween).Assembly.GetType("DG.Tweening.Core.DOTweenComponent"));
                tweenInstance.SetValue(null, component);
            }
            var managers = new GameObject("Isolated save guard"); managers.SetActive(false);
            var manager = managers.AddComponent<IslandManager>(); var data = new GameData(); data.EnsureDefaults();
            Set(manager, "data", data); Set(manager, "isSaving", true); instance.SetValue(null, manager);
            var mobile = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FarmingIsland/Prefabs/UI/MobileControls.prefab")).GetComponent<MobileControlsUI>();
            mobile.gameObject.SetActive(false); mobileInstance.SetValue(null, mobile);
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FarmingIsland/Prefabs/Characters/Player.prefab")).GetComponent<PlayerController>();
            Call(player, "Awake"); player.IsControllable = true; Set(player, "isGrounded", true); Set(player, "isSwimming", false);
            player.Inventory.Items.Clear(); player.Inventory.SetMaxSlots(20);
            a = Field(new Vector3(80, 0, 80)); b = Field(new Vector3(100, 0, 80));
            var inputType = typeof(PlayerController).Assembly.GetType("CryingSnow.FarmingIsland.GameplayInput");
            Hold(mobile, true);
            Check((bool)inputType.GetProperty("ActionHeld", Flags).GetValue(null) && !mobile.ActionDown && !mobile.ActionUp,
                "Original GameplayInput receives continuous hold with no repeated Down/Up events");
            player.transform.position = new Vector3(0, 0, 0); InputTick(player);
            Check(!player.IsWorking, "Holding far away from farms does not start work");
            var collider = player.GetComponent<CharacterController>();
            player.transform.position = a.transform.position + new Vector3(1, 0, 1);
            Call(a, "OnTriggerEnter", collider); InputTick(player);
            Check(player.IsWorking && (bool)Get(player, "isFarmActionHeld"), "Already-held action starts planting after entering farm"); Tool(player, 0, "Seeds selected on empty field");
            a.PlantSeeds(player.transform);
            Check(a.CountSoilsInState(Soil.State.Seed) == a.SoilCount && !player.IsWorking,
                "Actual planting finishes all nearby cells and pauses while seedlings grow");
            InputTick(player);
            Check(!player.IsWorking && mobile.ActionHeld, "Seed growth waits without losing the held input or planting twice");
            CompletePhase(a, Soil.State.Sprout, player);
            Check(a.GetState() == Farm.State.Planted, "Completed seed growth changes actual farm state to watering");
            InputTick(player); Tool(player, 1, "Watering can selected automatically without another press");
            Check(a.CountSoilsInState(Soil.State.Ripe) == a.SoilCount, "Real watering coroutine irrigates all cells from the same continuous hold");
            InputTick(player);
            Check(!player.IsWorking && mobile.ActionHeld, "After watering, growth waits with input still held"); Tool(player, 1, "Watering can context remains during crop growth");
            CompletePhase(a, Soil.State.Harvest, player);
            Check(a.GetState() == Farm.State.Grown, "Completed crop growth selects actual harvest stage");
            InputTick(player);
            Check(player.IsWorking && (bool)Get(player, "isFarmActionHeld"), "Same hold resumes scythe action after crops finish growing"); Tool(player, 2, "Scythe selected automatically");
            // Only growth/harvest completion is simulated; original animation events and reward routines are unchanged.
            CompletePhase(a, Soil.State.None, player); InputTick(player);
            Check(a.GetState() == Farm.State.None && player.IsWorking && mobile.ActionHeld,
                "Harvest completion starts the next planting cycle without releasing input"); Tool(player, 0, "Tools return to seeds for next cycle");
            Call(a, "OnTriggerExit", collider); InputTick(player);
            Check(!player.IsWorking && mobile.ActionHeld, "Leaving farm stops its action while physical hold remains");
            player.transform.position = b.transform.position + new Vector3(1, 0, 1); Call(b, "OnTriggerEnter", collider); InputTick(player);
            Check(Get(player, "farm") == b && player.IsWorking, "Entering another field resumes action from the same hold");
            CompletePhase(a, Soil.State.Sprout, player); CompletePhase(a, Soil.State.Harvest, player);
            var animator = player.GetComponent<Animator>(); animator.speed = 7f;
            player.transform.position = a.transform.position + new Vector3(1, 0, 1); Call(a, "OnTriggerEnter", collider);
            Check(player.IsWorking && Mathf.Approximately(animator.speed, (float)Get(player, "baseAnimatorSpeed") * ToolProgression.GetStats(ToolType.Scythe).SafeSpeed),
                "Switching fields while working updates upgraded scythe animation speed"); Tool(player, 2, "Active hold switches tools on entering ripe field");
            Call(a, "OnTriggerExit", collider); CompletePhase(a, Soil.State.None, player);
            player.transform.position = b.transform.position + new Vector3(1, 0, 1); Call(b, "OnTriggerEnter", collider); InputTick(player);
            // Enter-before-exit callback ordering at adjacent triggers must preserve the new context.
            player.transform.position = a.transform.position + new Vector3(1, 0, 1); Call(a, "OnTriggerEnter", collider); Call(b, "OnTriggerExit", collider); InputTick(player);
            Check(Get(player, "farm") == a && player.IsWorking, "Old trigger exit cannot clear the new field context");
            Hold(mobile, false); Set(player, "farmActionCanStopTime", Time.time + .5f); InputTick(player);
            Check(player.IsWorking, "Short clicks preserve existing minimum action duration");
            Set(player, "farmActionCanStopTime", Time.time - 1f); InputTick(player);
            Check(!player.IsWorking && !(bool)Get(player, "isFarmActionHeld"), "Released input stops action even without a new Up event");
            Hold(mobile, true); player.IsControllable = false; InputTick(player); Check(!player.IsWorking, "Blocked controls prevent automatic action");
            player.IsControllable = true; InputTick(player); Check(player.IsWorking, "Unblocked controls resume existing hold");
            Set(player, "isGrounded", false); InputTick(player); Check(!player.IsWorking, "Airborne player stops farm action");
            Set(player, "isGrounded", true); InputTick(player); Check(player.IsWorking, "Landing resumes action without another press");
            Set(player, "isSwimming", true); InputTick(player); Check(!player.IsWorking, "Swimming prevents farm action");
            Set(player, "isSwimming", false); InputTick(player); Check(player.IsWorking, "Leaving water resumes action while held");
            player.StopFarmAction(); Set(player, "isResourceActionActive", true); InputTick(player);
            Check(!(bool)Get(player, "isFarmActionActive"), "Active resource-gather animation keeps priority over farm");
            Set(player, "isResourceActionActive", false); InputTick(player); Check(player.IsWorking, "Resource action completion resumes farming while held");
            CompletePhase(a, Soil.State.Sprout, player);
            CompletePhase(a, Soil.State.Harvest, player); player.StopFarmAction(); player.Inventory.SetMaxSlots(1); player.Inventory.Items.Add(new Item("Honey", 64)); InputTick(player);
            Check(!(bool)Get(player, "isFarmActionActive") && a.CountSoilsInState(Soil.State.Harvest) == a.SoilCount,
                "Full inventory keeps ripe crop intact and prevents automatic harvesting");
            player.Inventory.Items.Clear(); player.Inventory.SetMaxSlots(20); InputTick(player);
            Check(player.IsWorking, "Freeing inventory resumes scythe action from the same hold"); Tool(player, 2, "Scythe preserved after inventory wait");
            Check((bool)Get(manager, "isSaving"), "In-memory save guard remained active; no player disk/cloud save changed");
        }
        finally
        {
            if (player != null) { player.StopFarmAction(); Call(player, "OnDisable"); }
            if (a != null) foreach (var soil in Soils(a)) soil.StopAllCoroutines();
            if (b != null) foreach (var soil in Soils(b)) soil.StopAllCoroutines();
            foreach (var tween in ActiveTweens()) if (!oldTweens.Contains(tween)) tween.Kill();
            instance.SetValue(null, null); mobileInstance.SetValue(null, savedMobile);
            wrapper.settings = savedSettings; typeof(GP_Settings).GetField("_instance", Flags).SetValue(null, savedGp);
            guard.SetValue(null, savedInitialized); UnityEngine.Random.state = random;
            SceneManager.SetActiveScene(main); EditorSceneManager.CloseScene(isolated, true); Object.DestroyImmediate(platform);
            tweenInstance.SetValue(null, savedTweenInstance); guard.SetValue(null, savedInitialized);
            Application.logMessageReceived -= capture;
        }
        Check(errors.Count == 0, "No Unity errors/exceptions during executed checks: " + string.Join("; ", errors));
        Check(SceneManager.GetActiveScene() == main && main.isDirty == dirty, "Original scene, settings, input singleton, tweens and random state restored");
    }
}
