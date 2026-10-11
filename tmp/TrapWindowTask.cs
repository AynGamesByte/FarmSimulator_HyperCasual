using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class TrapWindowTask
{
    const string PrefabPath = "Assets/FarmingIsland/Resources/UI/TrapWindow.prefab";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static string Root = Directory.GetParent(Application.dataPath).FullName;
    static StringBuilder Report = new StringBuilder();
    static TrapWindowTask() { EditorApplication.update += Tick; }
    static void Tick()
    {
        string request = Path.Combine(Root, "tmp/trap-window-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try { Run(); File.WriteAllText(Path.Combine(Root, "tmp/trap-window-result.txt"), "PASS\n" + Report); }
        catch (Exception ex) { File.WriteAllText(Path.Combine(Root, "tmp/trap-window-result.txt"), "FAIL\n" + Report + ex); Debug.LogException(ex); }
    }
    static void Check(bool condition, string name) { if (!condition) throw new Exception(name); Report.AppendLine(name); }
    static object Get(object o, string name) { return o.GetType().GetField(name, Flags).GetValue(o); }
    static void Set(object o, string name, object value) { o.GetType().GetField(name, Flags).SetValue(o, value); }
    static object Call(object o, string name, params object[] args) { return o.GetType().GetMethod(name, Flags).Invoke(o, args); }
    static long Interval(PassiveResourceProducer p) { return (long)p.GetType().GetProperty("CollectionIntervalTicks", Flags).GetValue(p); }
    static void Prime(PassiveResourceProducer p, int cycles, int extraSeconds = 0)
    {
        var progress = new PassiveResourceProgressData("isolated-test", DateTime.UtcNow.Ticks - Interval(p) * cycles - TimeSpan.TicksPerSecond * extraSeconds);
        Set(p, "progress", progress); Set(p, "initialized", true);
    }
    static void Bind(TrapWindow window, PassiveResourceProducer producer, PlayerController player)
    {
        Set(producer, "currentPlayer", player); Set(producer, "activeWindow", window);
        player.IsControllable = false; window.Show(producer, player);
    }
    static void Run()
    {
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty;
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var timer = root.transform.Find("Panel/CatchContent/Timer");
            Check(timer != null, "Prefab timer found without rebuilding user layout");
            timer.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        Check(IslandManager.Instance == null && UIManager.Instance == null && AudioManager.Instance == null,
            "Editor tests do not access live gameplay managers or saves");
        var sources = main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PassiveResourceProducer>(true)).ToArray();
        Check(sources.Length >= 2, "Existing producer objects found in Level01");
        var test = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(test);
        var random = UnityEngine.Random.state;
        try
        {
            var playerGo = new GameObject("Isolated player"); playerGo.SetActive(false); playerGo.tag = "Player";
            var player = playerGo.AddComponent<PlayerController>();
            var inventory = playerGo.GetComponent<Inventory>();
            typeof(PlayerController).GetField("<Inventory>k__BackingField", Flags).SetValue(player, inventory);
            inventory.SetMaxSlots(20);
            var window = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)).GetComponent<TrapWindow>();
            Call(window, "Awake");
            Check(!window.transform.Find("Panel/CatchContent/Timer").gameObject.activeSelf, "Countdown hidden in instantiated window");
            foreach (string id in new[] { "apiary_01", "crab_trap_01" })
            {
                var source = sources.Single(p => new SerializedObject(p).FindProperty("producerId").stringValue == id);
                var siteGo = new GameObject("Isolated site"); siteGo.SetActive(false);
                var site = siteGo.AddComponent<BuildSite>();
                var siteData = new SerializedObject(site);
                siteData.FindProperty("buildingData").objectReferenceValue = source.GetComponentInParent<BuildSite>().BuildingData;
                siteData.ApplyModifiedPropertiesWithoutUndo();
                var producerGo = new GameObject("Isolated producer"); producerGo.SetActive(false); producerGo.transform.SetParent(siteGo.transform);
                var producer = producerGo.AddComponent<PassiveResourceProducer>();
                EditorUtility.CopySerialized(source, producer); Call(producer, "Awake");
                Prime(producer, 8); inventory.Items.Clear(); inventory.SetMaxSlots(20);
                Bind(window, producer, player);
                Check(producer.StoredCount == producer.SlotCapacity, id + ": storage cap preserved");
                Check(((TMP_Text)Get(window, "titleText")).text == producer.DisplayName.ToUpperInvariant(), id + ": localized building title");
                Check(!((Button)Get(window, "upgradesTabButton")).gameObject.activeSelf, id + ": existing passive source does not offer new upgrades");
                var first = window.transform.Find("Panel/CatchContent/Slot1");
                Check(first.Find("Icon").GetComponent<Image>().sprite == producer.ResourceItem.Icon, id + ": correct resource icon");
                first.Find("CollectButton").GetComponent<Button>().onClick.Invoke();
                Check(inventory.CountItem(producer.ResourceItem.ItemId) == 1 && producer.StoredCount == producer.SlotCapacity - 1, id + ": one-slot button collects one cycle");
                ((Button)Get(window, "collectAllButton")).onClick.Invoke();
                Check(inventory.CountItem(producer.ResourceItem.ItemId) == producer.SlotCapacity && producer.StoredCount == 0, id + ": collect-all removes remaining cycles");
                Check(!((Button)Get(window, "collectAllButton")).interactable, id + ": empty collection button disabled");
                Prime(producer, 3, 37); inventory.Items.Clear();
                long before = ((PassiveResourceProgressData)Get(producer, "progress")).LastCollectionUtcTicks;
                Check(producer.TryCollectCollections(1) == 1 && ((PassiveResourceProgressData)Get(producer, "progress")).LastCollectionUtcTicks == before + Interval(producer), id + ": partial cycle time preserved");
                Prime(producer, 8); inventory.Items.Clear(); inventory.SetMaxSlots(1);
                string other = producer.ResourceItem.ItemId == "Honey" ? "Crab" : "Honey";
                inventory.Items.Add(new Item(other, 1));
                before = ((PassiveResourceProgressData)Get(producer, "progress")).LastCollectionUtcTicks;
                Check(producer.TryCollectCollections(5) == 0 && ((PassiveResourceProgressData)Get(producer, "progress")).LastCollectionUtcTicks == before, id + ": full inventory preserves all stored items and timestamp");
                inventory.Items.Clear();
                int stack = (int)typeof(Inventory).GetMethod("GetMaxStackSize", Flags).Invoke(inventory, new object[] { producer.ResourceItem.ItemId });
                inventory.Items.Add(new Item(producer.ResourceItem.ItemId, stack - 2));
                Check(producer.TryCollectCollections(5) == 2 && producer.StoredCount == producer.SlotCapacity - 2, id + ": partial inventory space collects only fitting cycles");
                ((Button)Get(window, "closeButton")).onClick.Invoke();
                Check(player.IsControllable && Get(producer, "activeWindow") == null, id + ": close restores player control");
                Prime(producer, 0); inventory.Items.Clear(); inventory.SetMaxSlots(20);
                Bind(window, producer, player);
                Check(!((Button)Get(window, "collectAllButton")).interactable, id + ": empty source opens window");
                Call(producer, "OnDisable");
                Check(player.IsControllable, id + ": producer disable restores player control");
            }
            var trapGo = new GameObject("Isolated fish trap"); trapGo.SetActive(false); trapGo.AddComponent<BoxCollider>();
            var trap = trapGo.AddComponent<TrapBuilding>();
            var config = AssetDatabase.LoadAssetAtPath<TrapConfig>("Assets/FarmingIsland/Resources/Traps/FishTrap.asset");
            Set(trap, "config", config); Set(trap, "progressLoaded", true);
            var fishProgress = new TrapBuildingProgressData("isolated-fish", DateTime.UtcNow.Ticks);
            fishProgress.EnsureDefaults();
            var fish = config.RollLoot(0f); fishProgress.SlotItemIds.Add(fish.ItemId);
            Set(trap, "progressData", fishProgress); inventory.Items.Clear(); inventory.SetMaxSlots(20);
            window.Show(trap, player);
            Check(((Button)Get(window, "upgradesTabButton")).gameObject.activeSelf && Get(window, "producer") == null, "Switch from passive producer to fish restores upgrades and clears target");
            window.transform.Find("Panel/CatchContent/Slot1/CollectButton").GetComponent<Button>().onClick.Invoke();
            Check(inventory.CountItem(fish.ItemId) == 1 && trap.StoredCount == 0, "Existing fish slot button still collects correct fish");
            Check(!window.transform.Find("Panel/CatchContent/Timer").gameObject.activeSelf, "Fish countdown remains hidden");
        }
        finally
        {
            UnityEngine.Random.state = random;
            SceneManager.SetActiveScene(main);
            EditorSceneManager.CloseScene(test, true);
        }
        Check(main.isDirty == dirty, "Active scene dirty state preserved");
        Report.AppendLine("No Play Mode or WebGL build executed for this UI task.");
    }
}
