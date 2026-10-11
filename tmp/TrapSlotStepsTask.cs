using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using CryingSnow.FarmingIsland;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class TrapSlotStepsTask
{
    const string PrefabPath = "Assets/FarmingIsland/Resources/UI/TrapWindow.prefab";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    static StringBuilder Report;
    static TrapSlotStepsTask() { EditorApplication.update += Tick; }
    static void Tick()
    {
        string path = Path.Combine(Root, "tmp/trap-slot-steps-request.txt");
        if (!File.Exists(path) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string mode = File.ReadAllText(path).Trim(); File.Delete(path); Report = new StringBuilder();
        try
        {
            if (mode == "author") Author(); else if (mode == "verify") Verify(); else throw new Exception("Unknown mode");
            File.WriteAllText(Path.Combine(Root, "tmp/trap-slot-steps-" + mode + ".txt"), "PASS\n" + Report);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(Root, "tmp/trap-slot-steps-" + mode + ".txt"), "FAIL\n" + Report + ex);
            Debug.LogException(ex);
        }
    }
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); Report.AppendLine(message); }
    static object Get(object o, string name) { return o.GetType().GetField(name, Flags).GetValue(o); }
    static void Set(object o, string name, object value) { o.GetType().GetField(name, Flags).SetValue(o, value); }
    static object Call(object o, string name, params object[] args) { return o.GetType().GetMethod(name, Flags).Invoke(o, args); }
    static TrapConfig Config(string name) { return AssetDatabase.LoadAssetAtPath<TrapConfig>("Assets/FarmingIsland/Resources/Traps/" + name + ".asset"); }
    static void Author()
    {
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty;
        var lastCosts = Config("FishTrap").GetLevel(TrapUpgradeType.SlotCapacity, 3).UpgradeCosts
            .Select(c => (c.Type, c.Item, c.Amount)).ToArray();
        foreach (string name in new[] { "FishTrap", "Apiary", "CrabTrap" })
        {
            var config = Config(name); var so = new SerializedObject(config); var levels = so.FindProperty("upgradeLevels");
            bool hasThird = false;
            for (int i = levels.arraySize - 1; i >= 0; i--)
            {
                var level = levels.GetArrayElementAtIndex(i);
                if (level.FindPropertyRelative("type").enumValueIndex != (int)TrapUpgradeType.SlotCapacity) continue;
                int rank = level.FindPropertyRelative("level").intValue;
                if (rank > 3) { levels.DeleteArrayElementAtIndex(i); continue; }
                level.FindPropertyRelative("value").floatValue = 2 * rank;
                if (rank == 3) hasThird = true;
            }
            if (!hasThird)
            {
                int index = levels.arraySize; levels.InsertArrayElementAtIndex(index);
                var level = levels.GetArrayElementAtIndex(index);
                level.FindPropertyRelative("type").enumValueIndex = (int)TrapUpgradeType.SlotCapacity;
                level.FindPropertyRelative("level").intValue = 3;
                level.FindPropertyRelative("value").floatValue = 6;
                var costs = level.FindPropertyRelative("upgradeCosts"); costs.arraySize = lastCosts.Length;
                for (int i = 0; i < lastCosts.Length; i++)
                {
                    var cost = costs.GetArrayElementAtIndex(i);
                    cost.FindPropertyRelative("type").enumValueIndex = (int)lastCosts[i].Type;
                    cost.FindPropertyRelative("item").objectReferenceValue = lastCosts[i].Item;
                    cost.FindPropertyRelative("amount").intValue = lastCosts[i].Amount;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(config);
            Check(config.GetMaxLevel(TrapUpgradeType.SlotCapacity) == 3 && Enumerable.Range(1, 3).All(i => config.GetSlotCapacity(i) == 2 * i),
                name + ": three storage levels2/4/6 authored; other upgrades unchanged");
        }
        Check(main.isDirty == dirty && SceneManager.GetActiveScene() == main, "Active scene and dirty state preserved during asset editing");
    }
    static TrapBuilding Trap(TrapConfig config)
    {
        var go = new GameObject("Isolated " + config.name); go.SetActive(false); go.AddComponent<BoxCollider>();
        var trap = go.AddComponent<TrapBuilding>(); trap.ConfigureEditor(null, config, null); return trap;
    }
    static TrapBuilding Load(IslandManager manager, TrapConfig config, TrapBuildingProgressData progress)
    {
        var data = new GameData(); data.BuildingProgress.TrapBuildings.Add(progress); Set(manager, "data", data);
        var trap = Trap(config); Call(trap, "LoadProgress"); return trap;
    }
    static TrapBuildingProgressData Progress(TrapConfig config, int level, int allocated, ItemData item, bool full = true)
    {
        var progress = new TrapBuildingProgressData(config.TrapId, DateTime.UtcNow.Ticks);
        progress.SlotCapacityLevel = level;
        for (int i = 0; i < allocated; i++) progress.SlotItemIds.Add(full ? item.ItemId : string.Empty);
        return progress;
    }
    static void Bind(TrapWindow window, TrapBuilding trap, PlayerController player)
    {
        Set(trap, "activeWindow", window); Set(trap, "currentPlayer", player);
        window.Show(trap, player); window.transform.Find("Panel").localScale = Vector3.one;
    }
    static void Verify()
    {
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty;
        Check(IslandManager.Instance == null && UIManager.Instance == null && GamePushService.Instance == null,
            "No live gameplay managers during isolated verification");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene); var random = UnityEngine.Random.state;
        var instance = typeof(IslandManager).GetField("<Instance>k__BackingField", Flags);
        TrapWindow window = null;
        try
        {
            var managerGo = new GameObject("Isolated wallet; saving blocked"); managerGo.SetActive(false);
            var manager = managerGo.AddComponent<IslandManager>(); Set(manager, "isSaving", true); Set(manager, "data", new GameData()); instance.SetValue(null, manager);
            var playerGo = new GameObject("Isolated player"); playerGo.SetActive(false); playerGo.tag = "Player";
            var player = playerGo.AddComponent<PlayerController>(); var inventory = playerGo.GetComponent<Inventory>();
            typeof(PlayerController).GetField("<Inventory>k__BackingField", Flags).SetValue(player, inventory); inventory.SetMaxSlots(20);
            window = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)).GetComponent<TrapWindow>(); Call(window, "Awake");
            foreach (string name in new[] { "FishTrap", "Apiary", "CrabTrap" })
            {
                var config = Config(name); var normal = config.RollLoot(0); var rare = config.RollLoot(1);
                Set(manager, "data", new GameData()); var trap = Trap(config); Call(trap, "LoadProgress");
                Check(trap.SlotCapacity == 2 && trap.CollectionSlotCount == 2, name + ": fresh source starts with two slots");
                var data = (GameData)Get(manager, "data"); data.Coin = 100000; data.CoreResources.Plank = 10000; data.CoreResources.Stone = 10000;
                Bind(window, trap, player); window.transform.Find("Panel/UpgradesTab").GetComponent<Button>().onClick.Invoke(); window.Refresh();
                var card = window.transform.Find("Panel/UpgradesContent/SlotCapacity"); var button = card.Find("UpgradeButton").GetComponent<Button>();
                for (int rank = 2; rank <= 3; rank++)
                {
                    string plain = System.Text.RegularExpressions.Regex.Replace(card.Find("Values").GetComponent<TMP_Text>().text, "<[^>]+>", "");
                    Check(plain == (2 * rank).ToString(), name + ": UI advertises next capacity " + (2 * rank));
                    int coin = data.Coin, plank = data.CoreResources.Plank, stone = data.CoreResources.Stone;
                    button.onClick.Invoke();
                    Check(trap.GetUpgradeLevel(TrapUpgradeType.SlotCapacity) == rank && trap.SlotCapacity == 2 * rank
                        && data.Coin == coin - (rank == 2 ? 1500 : 3500)
                        && data.CoreResources.Plank == plank - (rank == 2 ? 80 : 120)
                        && data.CoreResources.Stone == stone - (rank == 2 ? 30 : 60), name + ": real upgrade button buys +" + 2 + " with expected costs at level " + rank);
                    window.transform.Find("Panel/CatchTab").GetComponent<Button>().onClick.Invoke(); window.Refresh();
                    Check(Enumerable.Range(1, 6).All(i => window.transform.Find("Panel/CatchContent/Slot" + i).gameObject.activeSelf == (i <= rank * 2)),
                        name + ": catch view unlocks exactly " + (rank * 2) + " slots");
                    window.transform.Find("Panel/UpgradesTab").GetComponent<Button>().onClick.Invoke(); window.Refresh();
                }
                Check(!button.interactable && trap.GetNextUpgrade(TrapUpgradeType.SlotCapacity) == null, name + ": maximum six slots reached after two upgrades");
                var saved = new GameData(); Call(trap, "SaveProgress", saved); var roundTrip = SaveSystem.DeserializeData<GameData>(SaveSystem.SerializeData(saved));
                Set(manager, "data", roundTrip); var reloaded = Trap(config); Call(reloaded, "LoadProgress");
                Check(reloaded.GetUpgradeLevel(TrapUpgradeType.SlotCapacity) == 3 && reloaded.SlotCapacity == 6, name + ": new max saved and reloaded");

                for (int rank = 1; rank <= 3; rank++)
                {
                    var produced = Progress(config, rank, 2 * rank, normal, false);
                    produced.LastUpdateUtcTicks -= (long)(config.GetProductionSeconds(1) * 20) * TimeSpan.TicksPerSecond;
                    var production = Load(manager, config, produced); Call(production, "UpdateProduction");
                    Check(production.StoredCount == 2 * rank && produced.ProductionProgressSeconds == 0 && production.CollectionSlotCount == 2 * rank,
                        name + ": offline production stops exactly at " + 2 * rank + " slots");
                }

                int oldCapacity = name == "FishTrap" ? 3 : 5;
                var old = Progress(config, 1, oldCapacity, normal);
                old.SlotItemIds[oldCapacity - 1] = rare.ItemId;
                var legacy = Load(manager, config, old);
                Check(legacy.SlotCapacity == 2 && legacy.StoredCount == oldCapacity && legacy.CollectionSlotCount == oldCapacity,
                    name + ": old unupgraded saved products remain available beyond new capacity");
                Bind(window, legacy, player); inventory.Items.Clear(); window.Refresh();
                window.transform.Find("Panel/CatchContent/Slot" + oldCapacity + "/CollectButton").GetComponent<Button>().onClick.Invoke();
                Check(inventory.CountItem(rare.ItemId) == 1 && legacy.StoredCount == oldCapacity - 1, name + ": actual button collects rare saved overflow slot");
                ((Button)Get(window, "collectAllButton")).onClick.Invoke();
                Check(legacy.StoredCount == 0 && legacy.CollectionSlotCount == 2 && inventory.CountItem(normal.ItemId) == oldCapacity - 1,
                    name + ": collecting old stock restores two visible slots without losing loot");
                old.LastUpdateUtcTicks -= (long)(legacy.ProductionSeconds * 20) * TimeSpan.TicksPerSecond;
                Call(legacy, "UpdateProduction"); Check(legacy.StoredCount == 2, name + ": subsequent production respects two-slot limit");

                var sparse = Progress(config, 1, oldCapacity, normal, false); sparse.SlotItemIds[oldCapacity - 1] = rare.ItemId;
                var sparseTrap = Load(manager, config, sparse);
                Check(sparseTrap.StoredCount == 1 && sparseTrap.CollectionSlotCount == oldCapacity
                    && sparseTrap.TryCollectSlot(oldCapacity - 1, inventory, out ItemData collected) && collected == rare && sparseTrap.CollectionSlotCount == 2,
                    name + ": sparse overflow after empty slots remains collectable");
                var fullMax = Progress(config, name == "FishTrap" ? 4 : 2, 6, normal);
                fullMax.RareChanceLevel = 2; fullMax.ProductionTimeLevel = 3;
                var paid = Load(manager, config, fullMax);
                Check(paid.GetUpgradeLevel(TrapUpgradeType.SlotCapacity) == 3 && paid.SlotCapacity == 6 && paid.StoredCount == 6
                    && fullMax.RareChanceLevel == 2 && fullMax.ProductionTimeLevel == 3, name + ": old paid maximum and unrelated upgrade levels preserved");
                var middle = Load(manager, config, Progress(config, 2, 4, normal, false));
                Check(middle.GetUpgradeLevel(TrapUpgradeType.SlotCapacity) == 2 && middle.SlotCapacity == 4, name + ": new level2 stays level2 on reload");
                if (config.LegacyResourceItem != null)
                {
                    var oldData = new GameData(); long interval = (long)config.GetProductionSeconds(1) * TimeSpan.TicksPerSecond;
                    oldData.BuildingProgress.PassiveResources.Add(new PassiveResourceProgressData(config.LegacyProducerId, DateTime.UtcNow.Ticks - 9 * interval));
                    Set(manager, "data", oldData); var timestampTrap = Trap(config); Call(timestampTrap, "LoadProgress");
                    Check(timestampTrap.SlotCapacity == 2 && timestampTrap.StoredCount == 5 && timestampTrap.CollectionSlotCount == 5,
                        name + ": legacy passive timestamp preserves full five-item stock");
                    var overflowSave = new GameData(); Call(timestampTrap, "SaveProgress", overflowSave);
                    Set(manager, "data", SaveSystem.DeserializeData<GameData>(SaveSystem.SerializeData(overflowSave)));
                    var overflowReload = Trap(config); Call(overflowReload, "LoadProgress");
                    Check(overflowReload.StoredCount == 5 && overflowReload.SlotCapacity == 2, name + ": excess legacy stock survives save/reload without free capacity levels");
                }
                WindowScaleAnimation.Hide(window.gameObject, true);
            }
            Check((bool)Get(manager, "isSaving"), "Save guard remained active; no disk/cloud player writes");
        }
        finally
        {
            if (window != null) WindowScaleAnimation.Hide(window.gameObject, true);
            instance.SetValue(null, null); UnityEngine.Random.state = random;
            SceneManager.SetActiveScene(main); EditorSceneManager.CloseScene(scene, true);
        }
        Check(SceneManager.GetActiveScene() == main && main.isDirty == dirty, "Isolated scene removed; main scene and dirty state preserved");
    }
}
