using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.Editor
{
    public static class TrapContentBuilder
    {
        private const string ScenePath =
            "Assets/FarmingIsland/Scenes/Level01.unity";
        private const string ConfigFolder =
            "Assets/FarmingIsland/Resources/Traps";
        private const string FishConfigPath =
            ConfigFolder + "/FishTrap.asset";
        private const string WindowPath =
            "Assets/FarmingIsland/Resources/UI/TrapWindow.prefab";
        private const string RoundedSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Square_Rounded.png";
        private const string ArrowSpritePath =
            "Assets/TEXTURES/newArrow.png";
        private const string SpeedIconPath =
            "Assets/TEXTURES/Pictoicon_Speed.Png";
        private const string ItemFolder =
            "Assets/FarmingIsland/Resources/Items/";

        [MenuItem("Tools/Farming Island/Rebuild Fish Trap Content")]
        public static void RebuildFishTrapContent()
        {
            EnsureFolders();

            TrapConfig config = GetOrCreateConfig();
            ConfigureFishTrap(config);
            TrapWindow window = BuildWindowPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ConnectFishTrapInLevel(config, window);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Fish trap content rebuilt: config, shared trap window, and Level01 connection are ready.");
        }

        private static TrapConfig GetOrCreateConfig()
        {
            TrapConfig config = AssetDatabase.LoadAssetAtPath<TrapConfig>(
                FishConfigPath);
            if (config != null)
                return config;

            config = ScriptableObject.CreateInstance<TrapConfig>();
            config.name = "FishTrap";
            AssetDatabase.CreateAsset(config, FishConfigPath);
            return config;
        }

        private static void ConfigureFishTrap(TrapConfig config)
        {
            ItemData goldfish = LoadItem("Goldfish");
            ItemData sunfish = LoadItem("Sunfish");
            ItemData catfish = LoadItem("Catfish");
            ItemData grouper = LoadItem("Grouper");
            ItemData butterflyfish = LoadItem("Butterflyfish");
            ItemData clownfish = LoadItem("Clownfish");
            ItemData plank = LoadItem("Plank");
            ItemData stone = LoadItem("Stone");
            ItemData fishingNet = LoadItem("FishingNet");

            var serialized = new SerializedObject(config);
            serialized.FindProperty("trapId").stringValue =
                "fish_trap_01";
            SetLocalizedString(
                serialized.FindProperty("displayName"),
                "building.fishtrap.name",
                "\u0420\u044b\u0431\u043d\u0430\u044f \u043b\u043e\u0432\u0443\u0448\u043a\u0430",
                "Fish trap");
            SetLocalizedString(
                serialized.FindProperty("interactionLabel"),
                "interaction.open_fish_trap",
                "\u041e\u0442\u043a\u0440\u044b\u0442\u044c \u0440\u044b\u0431\u043d\u0443\u044e \u043b\u043e\u0432\u0443\u0448\u043a\u0443",
                "Open fish trap");

            SetLoot(
                serialized.FindProperty("commonLoot"),
                new[]
                {
                    new LootSetup(goldfish, 60f),
                    new LootSetup(sunfish, 40f)
                });
            SetLoot(
                serialized.FindProperty("rareLoot"),
                new[]
                {
                    new LootSetup(catfish, 35f),
                    new LootSetup(grouper, 30f),
                    new LootSetup(butterflyfish, 20f),
                    new LootSetup(clownfish, 15f)
                });

            SerializedProperty levels =
                serialized.FindProperty("upgradeLevels");
            levels.arraySize = 12;
            int levelIndex = 0;

            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex++),
                TrapUpgradeType.RareChance,
                1,
                0.05f);
            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex++),
                TrapUpgradeType.RareChance,
                2,
                0.08f,
                Cost.Coins(1000),
                Cost.Item(plank, 50),
                Cost.Item(stone, 20));
            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex++),
                TrapUpgradeType.RareChance,
                3,
                0.12f,
                Cost.Coins(2500),
                Cost.Item(plank, 80),
                Cost.Item(stone, 40));
            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex++),
                TrapUpgradeType.RareChance,
                4,
                0.18f,
                Cost.Coins(5000),
                Cost.Item(plank, 120),
                Cost.Item(stone, 70));

            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex++),
                TrapUpgradeType.ProductionTime,
                1,
                180f);
            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex++),
                TrapUpgradeType.ProductionTime,
                2,
                150f,
                Cost.Coins(800),
                Cost.Item(plank, 40),
                Cost.Item(stone, 15));
            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex++),
                TrapUpgradeType.ProductionTime,
                3,
                120f,
                Cost.Coins(2000),
                Cost.Item(plank, 75),
                Cost.Item(stone, 35));
            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex++),
                TrapUpgradeType.ProductionTime,
                4,
                90f,
                Cost.Coins(4500),
                Cost.Item(plank, 110),
                Cost.Item(stone, 60));

            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex++),
                TrapUpgradeType.SlotCapacity,
                1,
                3f);
            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex++),
                TrapUpgradeType.SlotCapacity,
                2,
                4f,
                Cost.Coins(1500),
                Cost.Item(plank, 80),
                Cost.Item(stone, 30));
            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex++),
                TrapUpgradeType.SlotCapacity,
                3,
                5f,
                Cost.Coins(3500),
                Cost.Item(plank, 120),
                Cost.Item(stone, 60));
            SetUpgradeLevel(
                levels.GetArrayElementAtIndex(levelIndex),
                TrapUpgradeType.SlotCapacity,
                4,
                6f,
                Cost.Coins(7000),
                Cost.Item(plank, 180),
                Cost.Item(stone, 100));

            serialized.FindProperty("rareChanceIcon")
                .objectReferenceValue = clownfish.Icon;
            serialized.FindProperty("productionTimeIcon")
                .objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(
                    SpeedIconPath);
            serialized.FindProperty("slotCapacityIcon")
                .objectReferenceValue = fishingNet.Icon;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        private static TrapWindow BuildWindowPrefab()
        {
            GameObject root = new GameObject(
                "TrapWindow",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));

            try
            {
                TrapWindow window = root.AddComponent<TrapWindow>();
                window.SetStyleSprites(
                    AssetDatabase.LoadAssetAtPath<Sprite>(
                        RoundedSpritePath),
                    AssetDatabase.LoadAssetAtPath<Sprite>(
                        ArrowSpritePath));
                window.RebuildEditorLayout();
                SetLayerRecursively(
                    root,
                    LayerMask.NameToLayer("UI"));
                root.SetActive(false);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(
                    root,
                    WindowPath);
                return saved != null
                    ? saved.GetComponent<TrapWindow>()
                    : null;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ConnectFishTrapInLevel(
            TrapConfig config,
            TrapWindow window)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(
                    ScenePath,
                    OpenSceneMode.Single);
            }

            BuildSite site = FindBuildSite("fish_trap_01");
            if (site == null)
            {
                throw new InvalidOperationException(
                    "Build site 'fish_trap_01' was not found in Level01.");
            }

            Transform interaction = site.transform.Find(
                "TrapInteraction");
            if (interaction == null)
            {
                var interactionObject = new GameObject(
                    "TrapInteraction");
                interactionObject.transform.SetParent(
                    site.transform,
                    false);
                interaction = interactionObject.transform;
            }

            BoxCollider trigger = interaction.GetComponent<BoxCollider>();
            if (trigger == null)
                trigger = interaction.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1f, 0f);
            trigger.size = new Vector3(5f, 3f, 5f);

            TrapBuilding trap = interaction.GetComponent<TrapBuilding>();
            if (trap == null)
                trap = interaction.gameObject.AddComponent<TrapBuilding>();
            trap.ConfigureEditor(site, config, window);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static BuildSite FindBuildSite(string siteId)
        {
            BuildSite[] sites = UnityEngine.Object.FindObjectsByType<BuildSite>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < sites.Length; i++)
            {
                if (sites[i] != null && sites[i].SiteId == siteId)
                    return sites[i];
            }

            return null;
        }

        private static ItemData LoadItem(string itemName)
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(
                ItemFolder + itemName + ".asset");
            if (item == null)
            {
                throw new InvalidOperationException(
                    $"Required item asset is missing: {itemName}.");
            }

            return item;
        }

        private static void SetLocalizedString(
            SerializedProperty property,
            string key,
            string russian,
            string english)
        {
            property.FindPropertyRelative("key").stringValue = key;
            property.FindPropertyRelative("russian").stringValue =
                russian;
            property.FindPropertyRelative("english").stringValue =
                english;
        }

        private static void SetLoot(
            SerializedProperty property,
            LootSetup[] setup)
        {
            property.arraySize = setup.Length;
            for (int i = 0; i < setup.Length; i++)
            {
                SerializedProperty entry =
                    property.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("item").objectReferenceValue =
                    setup[i].Item;
                entry.FindPropertyRelative("weight").floatValue =
                    setup[i].Weight;
            }
        }

        private static void SetUpgradeLevel(
            SerializedProperty property,
            TrapUpgradeType type,
            int level,
            float value,
            params Cost[] costs)
        {
            property.FindPropertyRelative("type").enumValueIndex =
                (int)type;
            property.FindPropertyRelative("level").intValue = level;
            property.FindPropertyRelative("value").floatValue = value;

            SerializedProperty serializedCosts =
                property.FindPropertyRelative("upgradeCosts");
            serializedCosts.arraySize = costs != null ? costs.Length : 0;
            for (int i = 0; i < serializedCosts.arraySize; i++)
            {
                SerializedProperty serializedCost =
                    serializedCosts.GetArrayElementAtIndex(i);
                serializedCost.FindPropertyRelative("type")
                    .enumValueIndex = (int)costs[i].Type;
                serializedCost.FindPropertyRelative("item")
                    .objectReferenceValue = costs[i].ItemData;
                serializedCost.FindPropertyRelative("amount")
                    .intValue = costs[i].Amount;
            }
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(ConfigFolder))
            {
                AssetDatabase.CreateFolder(
                    "Assets/FarmingIsland/Resources",
                    "Traps");
            }

            string uiFolder = Path.GetDirectoryName(WindowPath)
                ?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(uiFolder)
                && !AssetDatabase.IsValidFolder(uiFolder))
            {
                Directory.CreateDirectory(uiFolder);
                AssetDatabase.Refresh();
            }
        }

        private static void SetLayerRecursively(
            GameObject target,
            int layer)
        {
            if (target == null || layer < 0)
                return;

            target.layer = layer;
            for (int i = 0; i < target.transform.childCount; i++)
            {
                SetLayerRecursively(
                    target.transform.GetChild(i).gameObject,
                    layer);
            }
        }

        private readonly struct LootSetup
        {
            public readonly ItemData Item;
            public readonly float Weight;

            public LootSetup(ItemData item, float weight)
            {
                Item = item;
                Weight = weight;
            }
        }

        private readonly struct Cost
        {
            public readonly BuildingCostType Type;
            public readonly ItemData ItemData;
            public readonly int Amount;

            private Cost(
                BuildingCostType type,
                ItemData itemData,
                int amount)
            {
                Type = type;
                ItemData = itemData;
                Amount = amount;
            }

            public static Cost Coins(int amount)
            {
                return new Cost(
                    BuildingCostType.Coins,
                    null,
                    amount);
            }

            public static Cost Item(ItemData item, int amount)
            {
                return new Cost(
                    BuildingCostType.Item,
                    item,
                    amount);
            }
        }
    }
}
