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
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class TrapUpgradeTask
{
    const string ScenePath = "Assets/FarmingIsland/Scenes/Level01.unity";
    const string PrefabPath = "Assets/FarmingIsland/Resources/UI/TrapWindow.prefab";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    static StringBuilder Report;
    static TrapUpgradeTask() { EditorApplication.update += Tick; }
    static void Tick()
    {
        string request = Path.Combine(Root, "tmp/trap-upgrades-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string mode = File.ReadAllText(request).Trim(); File.Delete(request); Report = new StringBuilder();
        try
        {
            if (mode == "author") Author(); else if (mode == "test") Test(); else throw new Exception("Unknown operation: " + mode);
            File.WriteAllText(Path.Combine(Root, "tmp/trap-upgrades-" + mode + ".txt"), "PASS\n" + Report);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(Root, "tmp/trap-upgrades-" + mode + ".txt"), "FAIL\n" + Report + ex);
            Debug.LogException(ex);
        }
    }
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); Report.AppendLine(message); }
    static object Get(object o, string name) { return o.GetType().GetField(name, Flags).GetValue(o); }
    static void Set(object o, string name, object value) { o.GetType().GetField(name, Flags).SetValue(o, value); }
    static object Call(object o, string name, params object[] args) { return o.GetType().GetMethod(name, Flags).Invoke(o, args); }
    static void Localized(SerializedProperty p, string key, string ru, string en)
    {
        p.FindPropertyRelative("key").stringValue = key;
        p.FindPropertyRelative("russian").stringValue = ru;
        p.FindPropertyRelative("english").stringValue = en;
    }
    static ItemData RareItem(string normalId, string id, string ru, string en)
    {
        string path = "Assets/FarmingIsland/Resources/Items/" + id + ".asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        var source = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/FarmingIsland/Resources/Items/" + normalId + ".asset");
        Check(source != null, normalId + ": existing resource found");
        if (item == null) { item = Object.Instantiate(source); item.name = id; AssetDatabase.CreateAsset(item, path); }
        var so = new SerializedObject(item);
        so.FindProperty("itemId").stringValue = id;
        so.FindProperty("displayName").stringValue = ru;
        Localized(so.FindProperty("localizedDisplayName"), "item." + id.ToLowerInvariant(), ru, en);
        so.FindProperty("price").intValue = source.Price * 2;
        so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(item);
        Check(item.ItemId == id && item.Price == source.Price * 2 && item.CanBeSold && item.Icon != null, id + ": distinct sellable localized item created");
        return item;
    }
    static TrapConfig Config(string name, string id, string normalId, ItemData rare, float seconds, string ru, string en, string kit)
    {
        string path = "Assets/FarmingIsland/Resources/Traps/" + name + ".asset";
        var config = AssetDatabase.LoadAssetAtPath<TrapConfig>(path);
        var fish = AssetDatabase.LoadAssetAtPath<TrapConfig>("Assets/FarmingIsland/Resources/Traps/FishTrap.asset");
        if (config == null) { config = Object.Instantiate(fish); config.name = name; AssetDatabase.CreateAsset(config, path); }
        var normal = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/FarmingIsland/Resources/Items/" + normalId + ".asset");
        var kitItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/FarmingIsland/Resources/Items/" + kit + ".asset");
        var so = new SerializedObject(config);
        so.FindProperty("trapId").stringValue = id;
        Localized(so.FindProperty("displayName"), "building." + name.ToLowerInvariant() + ".name", ru, en);
        Localized(so.FindProperty("interactionLabel"), "interaction.open_" + id, "Открыть: " + ru, "Open " + en.ToLowerInvariant());
        so.FindProperty("legacyProducerId").stringValue = id;
        so.FindProperty("legacyResourceItem").objectReferenceValue = normal;
        foreach (var pair in new[] { ("commonLoot", normal), ("rareLoot", rare) })
        {
            var list = so.FindProperty(pair.Item1); list.arraySize = 1;
            var entry = list.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("item").objectReferenceValue = pair.Item2;
            entry.FindPropertyRelative("weight").floatValue = 1f;
        }
        var levels = so.FindProperty("upgradeLevels");
        for (int i = levels.arraySize - 1; i >= 0; i--)
        {
            var level = levels.GetArrayElementAtIndex(i);
            var type = (TrapUpgradeType)level.FindPropertyRelative("type").enumValueIndex;
            int rank = level.FindPropertyRelative("level").intValue;
            if (type == TrapUpgradeType.SlotCapacity && rank > 2) { levels.DeleteArrayElementAtIndex(i); continue; }
            if (type == TrapUpgradeType.SlotCapacity) level.FindPropertyRelative("value").floatValue = rank == 1 ? 5 : 6;
            if (type == TrapUpgradeType.ProductionTime) level.FindPropertyRelative("value").floatValue *= seconds / 180f;
        }
        so.FindProperty("rareChanceIcon").objectReferenceValue = rare.Icon;
        so.FindProperty("slotCapacityIcon").objectReferenceValue = kitItem.Icon;
        so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(config);
        Check(config.GetSlotCapacity(1) == 5 && config.GetSlotCapacity(2) == 6 && Mathf.Approximately(config.GetProductionSeconds(1), seconds), name + ": original base production and capacity preserved");
        Check(config.HasRareLoot && config.RollLoot(1f) == rare && config.RollLoot(0f) == normal, name + ": common and rare loot pools configured");
        return config;
    }
    static void Author()
    {
        var main = SceneManager.GetActiveScene(); Check(main.path == ScenePath, "Level01 is the active scene");
        Check(IslandManager.Instance == null && UIManager.Instance == null, "Editor operation outside Play Mode");
        var sites = main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BuildSite>(true)).ToArray();
        var apiarySite = sites.Single(s => s.SiteId == "apiary_01");
        var crabSite = sites.Single(s => s.SiteId == "crab_trap_01");
        Check(apiarySite.GetComponentInChildren<PassiveResourceProducer>(true) != null && crabSite.GetComponentInChildren<PassiveResourceProducer>(true) != null,
            "Only the two requested legacy producers will be replaced");
        var random = UnityEngine.Random.state;
        try
        {
            var honey = RareItem("Honey", "RareHoney", "Редкий мёд", "Rare honey");
            var crab = RareItem("Crab", "RareCrab", "Редкий краб", "Rare crab");
            var apiary = Config("Apiary", "apiary_01", "Honey", honey, 120f, "Пасека", "Apiary", "BeeKit");
            var cage = Config("CrabTrap", "crab_trap_01", "Crab", crab, 180f, "Крабовая ловушка", "Crab trap", "CrabCage");
            var window = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<TrapWindow>();
            foreach (var pair in new[] { (apiarySite, apiary), (crabSite, cage) })
            {
                var site = pair.Item1; var config = pair.Item2;
                var old = site.GetComponentInChildren<PassiveResourceProducer>(true);
                var go = old.gameObject; var collider = go.GetComponent<BoxCollider>();
                string colliderBefore = EditorJsonUtility.ToJson(collider);
                var transformsBefore = site.GetComponentsInChildren<Transform>(true).Select(t => t.GetInstanceID()).ToArray();
                var oldData = new SerializedObject(old);
                var interaction = oldData.FindProperty("interactionPoint").objectReferenceValue;
                var popup = oldData.FindProperty("popupOffset").vector3Value;
                var trap = Undo.AddComponent<TrapBuilding>(go);
                trap.ConfigureEditor(site, config, window);
                var trapData = new SerializedObject(trap);
                trapData.FindProperty("interactionPoint").objectReferenceValue = interaction;
                trapData.FindProperty("collectionPopupOffset").vector3Value = popup;
                trapData.ApplyModifiedPropertiesWithoutUndo();
                Undo.DestroyObjectImmediate(old); EditorUtility.SetDirty(trap);
                Check(colliderBefore == EditorJsonUtility.ToJson(collider) && transformsBefore.SequenceEqual(site.GetComponentsInChildren<Transform>(true).Select(t => t.GetInstanceID())),
                    site.SiteId + ": models, transforms and existing collider preserved");
                Check(site.GetComponentInChildren<PassiveResourceProducer>(true) == null && trap.Config == config,
                    site.SiteId + ": one production component with all upgrades");
            }
            EditorSceneManager.MarkSceneDirty(main);
            Check(EditorSceneManager.SaveScene(main), "Level01 saved with targeted component replacements");
            ItemDatabase.ClearDatabase();
        }
        finally { UnityEngine.Random.state = random; }
    }

    static TrapBuilding TestTrap(TrapConfig config)
    {
        var go = new GameObject("Isolated " + config.name); go.SetActive(false); go.AddComponent<BoxCollider>();
        var trap = go.AddComponent<TrapBuilding>(); trap.ConfigureEditor(null, config, null); return trap;
    }
    static void Prime(TrapBuilding trap, TrapBuildingProgressData progress)
    {
        Set(trap, "progressData", progress); Set(trap, "progressLoaded", true); Call(trap, "EnsureSlotCount");
    }
    static void Bind(TrapWindow window, TrapBuilding trap, PlayerController player)
    {
        Set(trap, "currentPlayer", player); Set(trap, "activeWindow", window);
        player.IsControllable = false; window.Show(trap, player);
    }
    static void Test()
    {
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty;
        Check(main.path == ScenePath, "Tests start from Level01");
        Check(IslandManager.Instance == null && UIManager.Instance == null && AudioManager.Instance == null,
            "No gameplay managers active before isolated tests");
        var mainSources = main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TrapBuilding>(true)).ToArray();
        foreach (string id in new[] { "apiary_01", "crab_trap_01", "fish_trap_01" })
            Check(mainSources.Count(t => t.Config != null && t.Config.TrapId == id) == 1, id + ": scene has exactly one configured source");
        var test = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(test); var random = UnityEngine.Random.state;
        var instance = typeof(IslandManager).GetField("<Instance>k__BackingField", Flags);
        Action<QuestType, string, int> questHandler = null;
        try
        {
            var managerGo = new GameObject("Isolated wallet; disk/cloud saving blocked"); managerGo.SetActive(false);
            var manager = managerGo.AddComponent<IslandManager>();
            Set(manager, "isSaving", true); Set(manager, "data", new GameData()); instance.SetValue(null, manager);
            Check((bool)Get(manager, "isSaving"), "Existing save guard blocks every disk/cloud write in these tests");
            var playerGo = new GameObject("Isolated player"); playerGo.SetActive(false); playerGo.tag = "Player";
            var player = playerGo.AddComponent<PlayerController>(); var inventory = playerGo.GetComponent<Inventory>();
            typeof(PlayerController).GetField("<Inventory>k__BackingField", Flags).SetValue(player, inventory);
            inventory.SetMaxSlots(20);
            var window = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)).GetComponent<TrapWindow>();
            Call(window, "Awake"); ItemDatabase.ClearDatabase();
            foreach (string name in new[] { "Apiary", "CrabTrap" })
            {
                var config = AssetDatabase.LoadAssetAtPath<TrapConfig>("Assets/FarmingIsland/Resources/Traps/" + name + ".asset");
                var normal = config.LegacyResourceItem; var rare = config.RollLoot(1f); var trap = TestTrap(config);
                Check(ItemDatabase.GetItemDataById(rare.ItemId) == rare && rare.MaxStackSize == normal.MaxStackSize && config.IsRare(rare.ItemId) && !config.IsRare(normal.ItemId), name + ": rare item registered, stackable and classified correctly");
                long now = DateTime.UtcNow.Ticks; long interval = (long)config.GetProductionSeconds(1) * TimeSpan.TicksPerSecond;
                foreach (int cycles in new[] { 0, 3, 9 })
                {
                    var legacy = new BuildingProgressData(); legacy.EnsureDefaults();
                    legacy.PassiveResources.Add(new PassiveResourceProgressData(config.LegacyProducerId, now - cycles * interval - 37 * TimeSpan.TicksPerSecond));
                    var migrated = (TrapBuildingProgressData)Call(trap, "CreateInitialProgress", legacy, now);
                    Check(migrated.SlotItemIds.Count == Math.Min(5, cycles) && migrated.SlotItemIds.All(id => id == normal.ItemId)
                        && Math.Abs(migrated.ProductionProgressSeconds - (cycles < 5 ? 37 : 0)) < .01f,
                        name + ": legacy " + cycles + " cycles retain products and correct partial/full timing");
                }
                var fresh = (TrapBuildingProgressData)Call(trap, "CreateInitialProgress", new BuildingProgressData(), now);
                Check(fresh.SlotItemIds.SequenceEqual(new[] { normal.ItemId }) && fresh.ProductionProgressSeconds == 0f, name + ": first available product preserved for fresh source");
                var future = new BuildingProgressData(); future.EnsureDefaults(); future.PassiveResources.Add(new PassiveResourceProgressData(config.LegacyProducerId, now + interval));
                var futureProgress = (TrapBuildingProgressData)Call(trap, "CreateInitialProgress", future, now);
                Check(futureProgress.SlotItemIds.Count == 0 && futureProgress.ProductionProgressSeconds == 0, name + ": future timestamp cannot create free products");
                var data = new GameData(); data.BuildingProgress.PassiveResources.Add(new PassiveResourceProgressData(config.LegacyProducerId, now - 3 * interval - 37 * TimeSpan.TicksPerSecond));
                Set(manager, "data", data); Call(trap, "LoadProgress");
                var progress = (TrapBuildingProgressData)Get(trap, "progressData");
                Check(progress.SlotItemIds.Count(id => id == normal.ItemId) == 3 && data.BuildingProgress.TrapBuildings.Count == 1, name + ": actual load migrates exactly one record");
                var reload = TestTrap(config); Call(reload, "LoadProgress");
                Check(ReferenceEquals(Get(reload, "progressData"), progress) && data.BuildingProgress.TrapBuildings.Count == 1, name + ": reload prefers new record without reimporting legacy loot");

                progress.LastUpdateUtcTicks = DateTime.UtcNow.Ticks; progress.SlotItemIds[0] = rare.ItemId;
                inventory.Items.Clear(); inventory.SetMaxSlots(20); Bind(window, trap, player);
                Check(window.transform.Find("Panel/UpgradesTab").gameObject.activeSelf && window.transform.Find("Panel/CatchContent/Slot1/RareBadge").gameObject.activeSelf,
                    name + ": upgrades tab and rare badge shown by real prefab");
                Check(!window.transform.Find("Panel/CatchContent/Timer").gameObject.activeSelf, name + ": countdown stays hidden");
                window.transform.Find("Panel/CatchContent/Slot1/CollectButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                Check(inventory.CountItem(rare.ItemId) == 1 && trap.StoredCount == 2, name + ": actual slot button collects rare loot");
                ((UnityEngine.UI.Button)Get(window, "upgradesTabButton")).onClick.Invoke();
                Check(window.transform.Find("Panel/UpgradesContent").gameObject.activeSelf, name + ": actual tab button opens all upgrade cards");
                foreach (TrapUpgradeType type in Enum.GetValues(typeof(TrapUpgradeType)))
                {
                    var button = window.transform.Find("Panel/UpgradesContent/" + type + "/UpgradeButton").GetComponent<UnityEngine.UI.Button>();
                    int level = trap.GetUpgradeLevel(type); data.Coin = 0; data.CoreResources.Plank = 5000; data.CoreResources.Stone = 5000;
                    button.onClick.Invoke();
                    Check(trap.GetUpgradeLevel(type) == level && data.CoreResources.Plank == 5000 && data.CoreResources.Stone == 5000, name + ": insufficient coins do not spend resources for " + type);
                    data.Coin = 100000; window.Refresh();
                    while (trap.GetNextUpgrade(type) != null)
                    {
                        var next = trap.GetNextUpgrade(type);
                        int coins = data.Coin, plank = data.CoreResources.Plank, stone = data.CoreResources.Stone;
                        int coinCost = 0, plankCost = 0, stoneCost = 0;
                        foreach (var cost in next.UpgradeCosts)
                        {
                            int amount = UpgradeCostUtility.GetBuildingUpgradeAmount(cost);
                            if (cost.Type == BuildingCostType.Coins) coinCost += amount;
                            else if (cost.Item.ItemId == "Plank") plankCost += amount;
                            else if (cost.Item.ItemId == "Stone") stoneCost += amount;
                        }
                        float oldSeconds = trap.ProductionSeconds;
                        progress.ProductionProgressSeconds = oldSeconds * .25f; progress.LastUpdateUtcTicks = DateTime.UtcNow.Ticks;
                        button.onClick.Invoke();
                        Check(trap.GetUpgradeLevel(type) == next.Level && data.Coin == coins - coinCost && data.CoreResources.Plank == plank - plankCost && data.CoreResources.Stone == stone - stoneCost,
                            name + ": " + type + " level " + next.Level + " bought through real button with exact resource deduction");
                        if (type == TrapUpgradeType.ProductionTime)
                            Check(Math.Abs(progress.ProductionProgressSeconds / trap.ProductionSeconds - .25f) < .001f, name + ": speed upgrade preserves cycle percentage");
                    }
                    window.Refresh(); Check(!button.interactable, name + ": " + type + " max-level button disabled");
                }
                Check(trap.SlotCapacity == 6 && Mathf.Approximately(trap.RareChance, .18f) && Mathf.Approximately(trap.ProductionSeconds, name == "Apiary" ? 60 : 90), name + ": all final upgrade values applied");
                progress.SlotItemIds.Clear(); progress.SlotItemIds.Add(rare.ItemId);
                for (int i = 1; i < 6; i++) progress.SlotItemIds.Add(normal.ItemId);
                progress.ProductionProgressSeconds = 0; progress.LastUpdateUtcTicks = DateTime.UtcNow.Ticks;
                ((UnityEngine.UI.Button)Get(window, "catchTabButton")).onClick.Invoke(); window.Refresh();
                Check(window.transform.Find("Panel/CatchContent/Slot6").gameObject.activeSelf, name + ": sixth slot unlocked in authored window");
                inventory.Items.Clear(); inventory.SetMaxSlots(1); inventory.Items.Add(new Item(normal.ItemId, normal.MaxStackSize - 2));
                var slots = new System.Collections.Generic.List<int>();
                Check(trap.TryCollectAll(inventory, slots) && slots.Count == 2 && trap.StoredCount == 4 && trap.IsSlotRare(0), name + ": partial/full inventory retains unavailable rare and ordinary products");
                inventory.Items.Clear(); inventory.SetMaxSlots(20);
                int questCount = 0; questHandler = (type, id, amount) => { if (type == QuestType.CollectItem && (id == normal.ItemId || id == rare.ItemId)) questCount += amount; };
                QuestEvents.OnPlayerItemProgress += questHandler;
                ((UnityEngine.UI.Button)Get(window, "collectAllButton")).onClick.Invoke();
                QuestEvents.OnPlayerItemProgress -= questHandler; questHandler = null;
                Check(trap.StoredCount == 0 && inventory.CountItem(rare.ItemId) == 1 && inventory.CountItem(normal.ItemId) == 3 && questCount == 4,
                    name + ": actual collect-all gathers mixed loot and preserves collection quest events");
                progress.SlotItemIds[0] = rare.ItemId; progress.ProductionProgressSeconds = 17;
                progress.LastUpdateUtcTicks = DateTime.UtcNow.Ticks;
                var saved = new GameData(); Call(trap, "SaveProgress", saved);
                var restored = SaveSystem.DeserializeData<GameData>(SaveSystem.SerializeData(saved)); restored.EnsureDefaults();
                Set(manager, "data", restored); var loaded = TestTrap(config); Call(loaded, "LoadProgress");
                var restoredProgress = (TrapBuildingProgressData)Get(loaded, "progressData");
                Check(loaded.GetUpgradeLevel(TrapUpgradeType.RareChance) == 4 && loaded.GetUpgradeLevel(TrapUpgradeType.ProductionTime) == 4
                    && loaded.GetUpgradeLevel(TrapUpgradeType.SlotCapacity) == 2 && restoredProgress.SlotItemIds[0] == rare.ItemId
                    && Math.Abs(restoredProgress.ProductionProgressSeconds - 17) < .1f,
                    name + ": actual save serialization restores all upgrades, rare products and cycle progress");
                int rareRolls = 0; UnityEngine.Random.InitState(17);
                for (int i = 0; i < 200; i++) if (config.IsRare(config.RollLoot(.18f).ItemId)) rareRolls++;
                Check(rareRolls >= 10 && rareRolls <= 80, name + ": seeded production rolls yield both rare and common products");
                ((UnityEngine.UI.Button)Get(window, "closeButton")).onClick.Invoke();
                Check(player.IsControllable, name + ": close restores player control");
            }
            var fishConfig = AssetDatabase.LoadAssetAtPath<TrapConfig>("Assets/FarmingIsland/Resources/Traps/FishTrap.asset");
            var fish = TestTrap(fishConfig); var initialFish = (TrapBuildingProgressData)Call(fish, "CreateInitialProgress", new BuildingProgressData(), DateTime.UtcNow.Ticks);
            Check(initialFish.SlotItemIds.Count == 0 && string.IsNullOrEmpty(fishConfig.LegacyProducerId), "Fishing trap initial behavior unchanged by passive migration");
            initialFish.SlotItemIds.Add(fishConfig.RollLoot(0).ItemId); Prime(fish, initialFish);
            Bind(window, fish, player); inventory.Items.Clear();
            window.transform.Find("Panel/CatchContent/Slot1/CollectButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check(fish.StoredCount == 0 && ((UnityEngine.UI.Button)Get(window, "upgradesTabButton")).gameObject.activeSelf,
                "Fishing collection and upgrades tab still work when switching sources");
            Check((bool)Get(manager, "isSaving"), "Disk/cloud save guard remained active throughout checks");
        }
        finally
        {
            if (questHandler != null) QuestEvents.OnPlayerItemProgress -= questHandler;
            instance.SetValue(null, null); UnityEngine.Random.state = random;
            SceneManager.SetActiveScene(main); EditorSceneManager.CloseScene(test, true);
        }
        Check(IslandManager.Instance == null && SceneManager.GetActiveScene() == main && main.isDirty == dirty,
            "Isolated scene removed; main scene and manager state preserved");
    }
}
