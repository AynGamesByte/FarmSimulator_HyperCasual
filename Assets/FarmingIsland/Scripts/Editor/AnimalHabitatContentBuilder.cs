using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland.Editor
{
    [InitializeOnLoad]
    public static class AnimalHabitatContentBuilder
    {
        private const string DefinitionFolder =
            "Assets/FarmingIsland/Resources/AnimalDefinitions";
        private const string HabitatFolder =
            "Assets/FarmingIsland/Resources/AnimalHabitats";
        private const string BuildSessionKey =
            "FarmingIsland.AnimalHabitatContent.Built.v2";

        private sealed class DefinitionSpec
        {
            public string Id;
            public string RussianName;
            public string EnglishName;
            public string PrefabPath;
            public string ProductPath;
            public string PortraitPath;
            public AnimalType Category;
            public int RequiredLevel;
            public int PurchasePrice;
            public float ProductionTime;
        }

        private sealed class HabitatSpec
        {
            public string AssetName;
            public string Id;
            public string SiteId;
            public string RussianName;
            public string EnglishName;
            public AnimalType Category;
            public string[] AnimalIds;
            public int Level2Coins;
            public int Level2Wood;
            public int Level2Stone;
            public int Level3Coins;
            public int Level3Wood;
            public int Level3Stone;
        }

        static AnimalHabitatContentBuilder()
        {
            EditorApplication.delayCall += EnsureContent;
        }

        [MenuItem("Tools/Farming Island/Rebuild Animal Habitat Content")]
        public static void RebuildContent()
        {
            EnsureFolders();

            var definitions =
                new Dictionary<string, AnimalDefinition>();
            DefinitionSpec[] definitionSpecs = GetDefinitionSpecs();

            for (int i = 0; i < definitionSpecs.Length; i++)
            {
                DefinitionSpec spec = definitionSpecs[i];
                definitions[spec.Id] =
                    CreateOrUpdateDefinition(spec);
            }

            HabitatSpec[] habitatSpecs = GetHabitatSpecs();
            for (int i = 0; i < habitatSpecs.Length; i++)
                CreateOrUpdateHabitat(habitatSpecs[i], definitions);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                $"Animal habitat content rebuilt: {definitionSpecs.Length} animals, {habitatSpecs.Length} habitats.");
        }

        private static void EnsureContent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (SessionState.GetBool(BuildSessionKey, false))
                return;

            SessionState.SetBool(BuildSessionKey, true);

            DefinitionSpec[] definitionSpecs = GetDefinitionSpecs();
            HabitatSpec[] habitatSpecs = GetHabitatSpecs();
            bool missing = false;

            for (int i = 0; i < definitionSpecs.Length; i++)
            {
                string path =
                    GetDefinitionPath(definitionSpecs[i].Id);
                if (AssetDatabase.LoadAssetAtPath<AnimalDefinition>(path) == null)
                {
                    missing = true;
                    break;
                }
            }

            if (!missing)
            {
                for (int i = 0; i < habitatSpecs.Length; i++)
                {
                    string path =
                        GetHabitatPath(habitatSpecs[i].AssetName);
                    if (AssetDatabase.LoadAssetAtPath<AnimalHabitatConfig>(path) == null)
                    {
                        missing = true;
                        break;
                    }
                }
            }

            if (missing)
                RebuildContent();
        }

        private static AnimalDefinition CreateOrUpdateDefinition(
            DefinitionSpec spec)
        {
            string assetPath = GetDefinitionPath(spec.Id);
            AnimalDefinition definition =
                AssetDatabase.LoadAssetAtPath<AnimalDefinition>(assetPath);

            if (definition == null)
            {
                definition =
                    ScriptableObject.CreateInstance<AnimalDefinition>();
                AssetDatabase.CreateAsset(definition, assetPath);
            }

            SerializedObject serialized =
                new SerializedObject(definition);
            serialized.FindProperty("speciesId").stringValue = spec.Id;
            serialized.FindProperty("displayName").stringValue =
                spec.RussianName;
            SetLocalizedString(
                serialized.FindProperty("localizedDisplayName"),
                $"animal.species.{spec.Id}",
                spec.RussianName,
                spec.EnglishName);
            serialized.FindProperty("portrait").objectReferenceValue =
                string.IsNullOrWhiteSpace(spec.PortraitPath)
                    ? null
                    : AssetDatabase.LoadAssetAtPath<Sprite>(spec.PortraitPath);
            serialized.FindProperty("prefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
            serialized.FindProperty("product").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<ItemData>(spec.ProductPath);
            serialized.FindProperty("category").enumValueIndex =
                (int)spec.Category;
            serialized.FindProperty("requiredHabitatLevel").intValue =
                spec.RequiredLevel;
            serialized.FindProperty("purchasePrice").intValue =
                spec.PurchasePrice;
            serialized.FindProperty("baseProductionTime").floatValue =
                spec.ProductionTime;
            serialized.FindProperty("timeReductionPerLevel").floatValue =
                0.05f;
            serialized.FindProperty("maxLevel").intValue = 10;
            serialized.FindProperty("baseUpgradePrice").intValue = 1500;
            serialized.FindProperty("upgradePriceMultiplier").floatValue =
                1.1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static void CreateOrUpdateHabitat(
            HabitatSpec spec,
            Dictionary<string, AnimalDefinition> definitions)
        {
            string assetPath = GetHabitatPath(spec.AssetName);
            AnimalHabitatConfig habitat =
                AssetDatabase.LoadAssetAtPath<AnimalHabitatConfig>(assetPath);

            if (habitat == null)
            {
                habitat =
                    ScriptableObject.CreateInstance<AnimalHabitatConfig>();
                AssetDatabase.CreateAsset(habitat, assetPath);
            }

            SerializedObject serialized = new SerializedObject(habitat);
            serialized.FindProperty("habitatId").stringValue = spec.Id;
            serialized.FindProperty("buildSiteId").stringValue =
                spec.SiteId;
            serialized.FindProperty("displayName").stringValue =
                spec.RussianName;
            SetLocalizedString(
                serialized.FindProperty("localizedDisplayName"),
                $"animal.habitat.{spec.Id}",
                spec.RussianName,
                spec.EnglishName);
            serialized.FindProperty("category").enumValueIndex =
                (int)spec.Category;
            serialized.FindProperty("maxLevel").intValue = 3;

            SerializedProperty animals =
                serialized.FindProperty("animals");
            animals.arraySize = spec.AnimalIds.Length;
            for (int i = 0; i < spec.AnimalIds.Length; i++)
            {
                animals.GetArrayElementAtIndex(i).objectReferenceValue =
                    definitions[spec.AnimalIds[i]];
            }

            ItemData wood = AssetDatabase.LoadAssetAtPath<ItemData>(
                "Assets/FarmingIsland/Resources/Items/Wood.asset");
            ItemData stone = AssetDatabase.LoadAssetAtPath<ItemData>(
                "Assets/FarmingIsland/Resources/Items/Stone.asset");

            SerializedProperty upgrades =
                serialized.FindProperty("upgradeCosts");
            upgrades.arraySize = 2;
            SetUpgradeCost(
                upgrades.GetArrayElementAtIndex(0),
                2,
                spec.Level2Coins,
                spec.Level2Wood,
                spec.Level2Stone,
                wood,
                stone);
            SetUpgradeCost(
                upgrades.GetArrayElementAtIndex(1),
                3,
                spec.Level3Coins,
                spec.Level3Wood,
                spec.Level3Stone,
                wood,
                stone);

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(habitat);
        }

        private static void SetUpgradeCost(
            SerializedProperty upgrade,
            int targetLevel,
            int coins,
            int woodAmount,
            int stoneAmount,
            ItemData wood,
            ItemData stone)
        {
            upgrade.FindPropertyRelative("targetLevel").intValue =
                targetLevel;
            SerializedProperty costs =
                upgrade.FindPropertyRelative("costs");
            costs.arraySize = 3;

            SetBuildingCost(
                costs.GetArrayElementAtIndex(0),
                BuildingCostType.Coins,
                null,
                coins);
            SetBuildingCost(
                costs.GetArrayElementAtIndex(1),
                BuildingCostType.Item,
                wood,
                woodAmount);
            SetBuildingCost(
                costs.GetArrayElementAtIndex(2),
                BuildingCostType.Item,
                stone,
                stoneAmount);
        }

        private static void SetBuildingCost(
            SerializedProperty cost,
            BuildingCostType type,
            ItemData item,
            int amount)
        {
            cost.FindPropertyRelative("type").enumValueIndex = (int)type;
            cost.FindPropertyRelative("item").objectReferenceValue = item;
            cost.FindPropertyRelative("amount").intValue = amount;
        }

        private static void SetLocalizedString(
            SerializedProperty property,
            string key,
            string russian,
            string english)
        {
            property.FindPropertyRelative("key").stringValue = key;
            property.FindPropertyRelative("russian").stringValue = russian;
            property.FindPropertyRelative("english").stringValue = english;
        }

        private static DefinitionSpec[] GetDefinitionSpecs()
        {
            const string prefabFolder =
                "Assets/FarmingIsland/Prefabs/Animals";
            const string itemFolder =
                "Assets/FarmingIsland/Resources/Items";
            const string spriteFolder =
                "Assets/FarmingIsland/Sprites";

            return new[]
            {
                new DefinitionSpec
                {
                    Id = "chicken",
                    RussianName = "Курица",
                    EnglishName = "Chicken",
                    PrefabPath = $"{prefabFolder}/Chicken.prefab",
                    ProductPath = $"{itemFolder}/Egg_Chicken.asset",
                    PortraitPath = $"{spriteFolder}/Portrait_Chicken.png",
                    Category = AnimalType.Poultry,
                    RequiredLevel = 1,
                    PurchasePrice = 800,
                    ProductionTime = 60f
                },
                new DefinitionSpec
                {
                    Id = "duck",
                    RussianName = "Утка",
                    EnglishName = "Duck",
                    PrefabPath = $"{prefabFolder}/Duck.prefab",
                    ProductPath = $"{itemFolder}/Egg_Duck.asset",
                    PortraitPath = $"{spriteFolder}/Portrait_Duck.png",
                    Category = AnimalType.Poultry,
                    RequiredLevel = 2,
                    PurchasePrice = 2200,
                    ProductionTime = 60f
                },
                new DefinitionSpec
                {
                    Id = "ostrich",
                    RussianName = "Страус",
                    EnglishName = "Ostrich",
                    PrefabPath = $"{prefabFolder}/Ostrich.prefab",
                    ProductPath = $"{itemFolder}/Egg_Ostrich.asset",
                    PortraitPath = $"{spriteFolder}/Portrait_Ostrich.png",
                    Category = AnimalType.Poultry,
                    RequiredLevel = 3,
                    PurchasePrice = 4500,
                    ProductionTime = 60f
                },
                new DefinitionSpec
                {
                    Id = "cow",
                    RussianName = "Корова",
                    EnglishName = "Cow",
                    PrefabPath = $"{prefabFolder}/Cow.prefab",
                    ProductPath = $"{itemFolder}/Milk_Cow.asset",
                    PortraitPath = $"{spriteFolder}/Portrait_Cow.png",
                    Category = AnimalType.Dairy,
                    RequiredLevel = 1,
                    PurchasePrice = 1400,
                    ProductionTime = 120f
                },
                new DefinitionSpec
                {
                    Id = "donkey",
                    RussianName = "Осёл",
                    EnglishName = "Donkey",
                    PrefabPath = $"{prefabFolder}/Donkey.prefab",
                    ProductPath = $"{itemFolder}/Milk_Donkey.asset",
                    PortraitPath = $"{spriteFolder}/Portrait_Donkey.png",
                    Category = AnimalType.Dairy,
                    RequiredLevel = 2,
                    PurchasePrice = 4000,
                    ProductionTime = 120f
                },
                new DefinitionSpec
                {
                    Id = "camel",
                    RussianName = "Верблюд",
                    EnglishName = "Camel",
                    PrefabPath = $"{prefabFolder}/Camel.prefab",
                    ProductPath = $"{itemFolder}/Milk_Camel.asset",
                    PortraitPath = $"{spriteFolder}/Portrait_Camel.png",
                    Category = AnimalType.Dairy,
                    RequiredLevel = 3,
                    PurchasePrice = 7000,
                    ProductionTime = 120f
                },
                new DefinitionSpec
                {
                    Id = "alpaca",
                    RussianName = "Альпака",
                    EnglishName = "Alpaca",
                    PrefabPath = $"{prefabFolder}/Alpaca.prefab",
                    ProductPath = $"{itemFolder}/Wool_Alpaca.asset",
                    PortraitPath = $"{spriteFolder}/Portrait_Alpaca.png",
                    Category = AnimalType.Fiber,
                    RequiredLevel = 1,
                    PurchasePrice = 1800,
                    ProductionTime = 180f
                },
                new DefinitionSpec
                {
                    Id = "fox",
                    RussianName = "Лиса",
                    EnglishName = "Fox",
                    PrefabPath = $"{prefabFolder}/Fox.prefab",
                    ProductPath = $"{itemFolder}/Wool_Fox.asset",
                    PortraitPath = $"{spriteFolder}/Portrait_Fox.png",
                    Category = AnimalType.Fiber,
                    RequiredLevel = 2,
                    PurchasePrice = 5000,
                    ProductionTime = 180f
                },
                new DefinitionSpec
                {
                    Id = "white_alpaca",
                    RussianName = "Белая альпака",
                    EnglishName = "White Alpaca",
                    PrefabPath = $"{prefabFolder}/AlpacaWhite.prefab",
                    ProductPath = $"{itemFolder}/Wool_AlpacaWhite.asset",
                    PortraitPath = $"{spriteFolder}/Portrait_WhiteAlpaca.png",
                    Category = AnimalType.Fiber,
                    RequiredLevel = 3,
                    PurchasePrice = 9000,
                    ProductionTime = 180f
                }
            };
        }

        private static HabitatSpec[] GetHabitatSpecs()
        {
            return new[]
            {
                new HabitatSpec
                {
                    AssetName = "PoultryYard",
                    Id = "poultry_yard",
                    SiteId = "chicken_coop_01",
                    RussianName = "Птичий двор",
                    EnglishName = "Poultry Yard",
                    Category = AnimalType.Poultry,
                    AnimalIds = new[] { "chicken", "duck", "ostrich" },
                    Level2Coins = 2500,
                    Level2Wood = 120,
                    Level2Stone = 60,
                    Level3Coins = 6000,
                    Level3Wood = 240,
                    Level3Stone = 120
                },
                new HabitatSpec
                {
                    AssetName = "DairyFarm",
                    Id = "dairy_farm",
                    SiteId = "cow_barn_01",
                    RussianName = "Молочная ферма",
                    EnglishName = "Dairy Farm",
                    Category = AnimalType.Dairy,
                    AnimalIds = new[] { "cow", "donkey", "camel" },
                    Level2Coins = 3500,
                    Level2Wood = 160,
                    Level2Stone = 80,
                    Level3Coins = 8000,
                    Level3Wood = 300,
                    Level3Stone = 160
                },
                new HabitatSpec
                {
                    AssetName = "FiberYard",
                    Id = "fiber_yard",
                    SiteId = "llama_pen_01",
                    RussianName = "Шерстяной двор",
                    EnglishName = "Fiber Yard",
                    Category = AnimalType.Fiber,
                    AnimalIds = new[] { "alpaca", "fox", "white_alpaca" },
                    Level2Coins = 4500,
                    Level2Wood = 180,
                    Level2Stone = 90,
                    Level3Coins = 10000,
                    Level3Wood = 350,
                    Level3Stone = 180
                }
            };
        }

        private static string GetDefinitionPath(string id)
        {
            return $"{DefinitionFolder}/{id}.asset";
        }

        private static string GetHabitatPath(string assetName)
        {
            return $"{HabitatFolder}/{assetName}.asset";
        }

        private static void EnsureFolders()
        {
            EnsureFolder(DefinitionFolder);
            EnsureFolder(HabitatFolder);
        }

        private static void EnsureFolder(string assetFolder)
        {
            string relative = assetFolder.Substring("Assets/".Length);
            string absolute = Path.Combine(Application.dataPath, relative);
            if (!Directory.Exists(absolute))
                Directory.CreateDirectory(absolute);
        }
    }
}
