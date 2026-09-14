using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland.Editor
{
    [InitializeOnLoad]
    public static class KitchenContentBuilder
    {
        private sealed class IngredientSpec
        {
            public readonly string ItemId;
            public readonly int Amount;

            public IngredientSpec(string itemId, int amount)
            {
                ItemId = itemId;
                Amount = amount;
            }
        }

        private sealed class RecipeSpec
        {
            public readonly string ItemId;
            public readonly string RecipeId;
            public readonly string RussianName;
            public readonly string EnglishName;
            public readonly string IconName;
            public readonly int Price;
            public readonly float Seconds;
            public readonly int SortOrder;
            public readonly IngredientSpec[] Inputs;

            public RecipeSpec(
                string itemId,
                string recipeId,
                string russianName,
                string englishName,
                string iconName,
                int price,
                float seconds,
                int sortOrder,
                params IngredientSpec[] inputs)
            {
                ItemId = itemId;
                RecipeId = recipeId;
                RussianName = russianName;
                EnglishName = englishName;
                IconName = iconName;
                Price = price;
                Seconds = seconds;
                SortOrder = sortOrder;
                Inputs = inputs;
            }
        }

        private const string IconFolder = "Assets/FarmingIsland/Sprites/Kitchen";
        private const string ItemFolder = "Assets/FarmingIsland/Resources/Items/Kitchen";
        private const string RecipeFolder =
            "Assets/FarmingIsland/Resources/ProductionRecipes/Kitchen";
        private const string ConfigFolder =
            "Assets/FarmingIsland/Resources/Kitchen";
        private const string ConfigPath =
            ConfigFolder + "/DefaultKitchen.asset";
        private const string BuildSessionKey =
            "FarmingIsland.KitchenContent.Built.v4";

        private static readonly int[] KitchenSlots =
            { 1, 1, 2, 2, 2, 3, 3, 3, 4, 4 };
        private static readonly float[] KitchenSpeeds =
            { 1f, 1.25f, 1.25f, 1.5f, 2f, 2f, 2.5f, 3f, 3f, 4f };
        private static readonly int[] UpgradeCoins =
            { 0, 2500, 4000, 6000, 9000, 13000, 18000, 25000, 35000, 50000 };
        private static readonly int[] UpgradePlanks =
            { 0, 20, 30, 45, 60, 80, 110, 150, 200, 280 };
        private static readonly int[] UpgradeBricks =
            { 0, 10, 15, 25, 35, 50, 70, 100, 140, 200 };

        private static readonly Dictionary<string, string> IngredientGuids =
            new Dictionary<string, string>
            {
                { "Tomato", "2f1c44ab0555d3a4bb2d0f7100e40d56" },
                { "Corn", "27b589b35aea9ad43b41d4398d6cae22" },
                { "Carrot", "270aa91f2c5aa5f46be71e84c44bb0d2" },
                { "Radish", "04a3999d4503d384d9cce6e082d2d0fe" },
                { "Daikon", "5ef7248e09ad160479043edcbc35261d" },
                { "Apple", "ff755a22e57bccc448363336d1afdfed" },
                { "Orange", "a213ed6e8a2aa0548a47fcf2d6a3dc2e" },
                { "Pear", "36035301911081f44a0dfd92016a62d2" },
                { "Aloe", "63acfda2c90bc0d42842a6570735bd83" },
                { "Coconut", "4d94f5fbae6052446853ddee366c41b4" },
                { "Dates", "7659c0d7cbb3f254b9a817b8d1ba21cf" },
                { "Fig", "77484dfd40c123846ad67428d99f23e5" },
                { "Flour", "66fb9d32382847b7acaeae7e3840eaef" },
                { "Egg_Chicken", "660a766079cdcea498becdc581be5713" },
                { "Milk_Cow", "3b1d715201a88924396bca48d4941371" },
                { "Millet", "8643b47223e25b44d9b337217c60cf13" },
                { "Milk_Camel", "5bc27d84d5a716d48b01e7968c73ba7a" },
                { "Lemon", "2902e09aff660c34182ad293812fa36b" },
                { "Sunfish", "33f4d76827dda23489c190c568336f51" },
                { "Catfish", "a011c0b6b02c1e84a8347d108e8b0f2b" },
                { "Grouper", "d283bc40b06c56f4b9043c583229303a" },
                { "Cactus", "3f4ea9fab51366044b416f4531397c28" },
                { "Eggplant", "19739e13a4026494a97ff781db10cdff" },
                { "GreenApple", "90c35feb297a30149b1362ae8c504cab" },
                { "Plum", "014ed7370acf4da489f4e4dd4fd2e736" },
                { "Egg_Duck", "4e17eae3478ab2d45aec137638a5ca08" },
                { "Egg_Ostrich", "7235d94f481f14a44a3655218ec612f7" },
                { "Goldfish", "81a4c42671717d44e862d6a04eb447e5" },
                { "Butterflyfish", "875f90ad754de6b479c2b1171f6908ef" },
                { "Clownfish", "661956a1e4eaf6d469e13323da8be656" },
                { "Crab", "c8c96f26dee8407d874b2a9a6337012e" },
                { "Honey", "79e63108350a4b50854fe2089a0bb773" }
            };

        private static readonly RecipeSpec[] Recipes =
        {
            new RecipeSpec(
                "VegetableSalad", "kitchen_vegetable_salad",
                "Овощной салат", "Vegetable Salad", "VegetableSalad",
                65, 120f, 10,
                Input("Tomato", 2), Input("Corn", 2), Input("Carrot", 1)),
            new RecipeSpec(
                "RootVegetableSoup", "kitchen_root_vegetable_soup",
                "Суп из корнеплодов", "Root Vegetable Soup", "RootVegetableSoup",
                130, 180f, 20,
                Input("Carrot", 2), Input("Radish", 2), Input("Daikon", 1)),
            new RecipeSpec(
                "FruitSalad", "kitchen_fruit_salad",
                "Фруктовый салат", "Fruit Salad", "FruitSalad",
                150, 120f, 30,
                Input("Apple", 1), Input("Orange", 1), Input("Pear", 1)),
            new RecipeSpec(
                "TropicalSmoothie", "kitchen_tropical_smoothie",
                "Тропический смузи", "Tropical Smoothie", "TropicalSmoothie",
                180, 150f, 40,
                Input("Aloe", 2), Input("Coconut", 1), Input("Orange", 1)),
            new RecipeSpec(
                "TropicalDessert", "kitchen_tropical_dessert",
                "Тропический десерт", "Tropical Dessert", "TropicalDessert",
                290, 180f, 50,
                Input("Coconut", 1), Input("Dates", 1), Input("Fig", 1)),
            new RecipeSpec(
                "ApplePie", "kitchen_apple_pie",
                "Яблочный пирог", "Apple Pie", "ApplePie",
                200, 240f, 60,
                Input("Flour", 2), Input("Apple", 2)),
            new RecipeSpec(
                "DateCookies", "kitchen_date_cookies",
                "Печенье с финиками", "Date Cookies", "DateCookies",
                330, 210f, 70,
                Input("Flour", 2), Input("Dates", 2)),
            new RecipeSpec(
                "VegetableOmelet", "kitchen_vegetable_omelet",
                "Овощной омлет", "Vegetable Omelet", "VegetableOmelet",
                350, 180f, 80,
                Input("Egg_Chicken", 1), Input("Tomato", 2), Input("Corn", 2)),
            new RecipeSpec(
                "CarrotCake", "kitchen_carrot_cake",
                "Морковный пирог", "Carrot Cake", "CarrotCake",
                480, 240f, 90,
                Input("Flour", 2), Input("Carrot", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "Pancakes", "kitchen_pancakes",
                "Блины", "Pancakes", "Pancakes",
                1150, 210f, 100,
                Input("Flour", 2), Input("Egg_Chicken", 1), Input("Milk_Cow", 1)),
            new RecipeSpec(
                "MilkPorridge", "kitchen_milk_porridge",
                "Молочная каша", "Milk Porridge", "MilkPorridge",
                900, 180f, 110,
                Input("Millet", 3), Input("Milk_Cow", 1), Input("Fig", 1)),
            new RecipeSpec(
                "DateShake", "kitchen_date_shake",
                "Финиковый коктейль", "Date Shake", "DateShake",
                1400, 150f, 120,
                Input("Milk_Camel", 1), Input("Dates", 2), Input("Coconut", 1)),
            new RecipeSpec(
                "FishWithLemon", "kitchen_fish_with_lemon",
                "Рыба с лимоном", "Fish With Lemon", "FishWithLemon",
                1400, 240f, 130,
                Input("Sunfish", 1), Input("Lemon", 1), Input("Tomato", 2)),
            new RecipeSpec(
                "CatfishSoup", "kitchen_catfish_soup",
                "Суп из сома", "Catfish Soup", "CatfishSoup",
                1850, 270f, 140,
                Input("Catfish", 1), Input("Carrot", 2), Input("Tomato", 2)),
            new RecipeSpec(
                "BakedGrouper", "kitchen_baked_grouper",
                "Запечённый групер", "Baked Grouper", "BakedGrouper",
                2550, 300f, 150,
                Input("Grouper", 1), Input("Lemon", 2), Input("Corn", 2)),
            new RecipeSpec(
                "TomatoSoup", "kitchen_tomato_soup",
                "Томатный суп", "Tomato Soup", "TomatoSoup",
                70, 150f, 160,
                Input("Tomato", 3), Input("Carrot", 1)),
            new RecipeSpec(
                "CornChowder", "kitchen_corn_chowder",
                "Кукурузный суп", "Corn Chowder", "CornChowder",
                700, 180f, 170,
                Input("Corn", 3), Input("Milk_Cow", 1)),
            new RecipeSpec(
                "StuffedEggplant", "kitchen_stuffed_eggplant",
                "Фаршированный баклажан", "Stuffed Eggplant", "StuffedEggplant",
                85, 180f, 180,
                Input("Eggplant", 2), Input("Tomato", 2), Input("Corn", 1)),
            new RecipeSpec(
                "RadishSalad", "kitchen_radish_salad",
                "Салат с редисом", "Radish Salad", "RadishSalad",
                130, 120f, 190,
                Input("Radish", 2), Input("Daikon", 1), Input("Carrot", 1)),
            new RecipeSpec(
                "CactusSalad", "kitchen_cactus_salad",
                "Салат из кактуса", "Cactus Salad", "CactusSalad",
                100, 120f, 200,
                Input("Cactus", 2), Input("Aloe", 1), Input("Tomato", 2)),
            new RecipeSpec(
                "GrilledCorn", "kitchen_grilled_corn",
                "Кукуруза на гриле", "Grilled Corn", "GrilledCorn",
                220, 150f, 210,
                Input("Corn", 4), Input("Lemon", 1)),
            new RecipeSpec(
                "VegetableStew", "kitchen_vegetable_stew",
                "Овощное рагу", "Vegetable Stew", "VegetableStew",
                130, 210f, 220,
                Input("Tomato", 2), Input("Corn", 2), Input("Eggplant", 2)),
            new RecipeSpec(
                "DaikonFritters", "kitchen_daikon_fritters",
                "Оладьи из дайкона", "Daikon Fritters", "DaikonFritters",
                420, 210f, 230,
                Input("Daikon", 2), Input("Flour", 1), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "CarrotSoup", "kitchen_carrot_soup",
                "Морковный крем-суп", "Carrot Soup", "CarrotSoup",
                800, 180f, 240,
                Input("Carrot", 3), Input("Milk_Cow", 1)),
            new RecipeSpec(
                "TomatoOmelet", "kitchen_tomato_omelet",
                "Омлет с томатами", "Tomato Omelet", "TomatoOmelet",
                340, 180f, 250,
                Input("Egg_Chicken", 1), Input("Tomato", 3)),
            new RecipeSpec(
                "CornPancakes", "kitchen_corn_pancakes",
                "Кукурузные оладьи", "Corn Pancakes", "CornPancakes",
                450, 210f, 260,
                Input("Flour", 2), Input("Corn", 3), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "MilletFlatbread", "kitchen_millet_flatbread",
                "Пшённая лепёшка", "Millet Flatbread", "MilletFlatbread",
                210, 180f, 270,
                Input("Millet", 3), Input("Flour", 2)),
            new RecipeSpec(
                "ApplePancakes", "kitchen_apple_pancakes",
                "Яблочные блинчики", "Apple Pancakes", "ApplePancakes",
                1250, 240f, 280,
                Input("Flour", 2), Input("Egg_Chicken", 1), Input("Apple", 1)),
            new RecipeSpec(
                "PearPie", "kitchen_pear_pie",
                "Грушевый пирог", "Pear Pie", "PearPie",
                560, 240f, 290,
                Input("Flour", 2), Input("Pear", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "OrangeCake", "kitchen_orange_cake",
                "Апельсиновый кекс", "Orange Cake", "OrangeCake",
                540, 240f, 300,
                Input("Flour", 2), Input("Orange", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "LemonCake", "kitchen_lemon_cake",
                "Лимонный кекс", "Lemon Cake", "LemonCake",
                700, 270f, 310,
                Input("Flour", 2), Input("Lemon", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "FigTart", "kitchen_fig_tart",
                "Тарт с инжиром", "Fig Tart", "FigTart",
                650, 240f, 320,
                Input("Flour", 2), Input("Fig", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "PlumPie", "kitchen_plum_pie",
                "Сливовый пирог", "Plum Pie", "PlumPie",
                700, 240f, 330,
                Input("Flour", 2), Input("Plum", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "CoconutCookies", "kitchen_coconut_cookies",
                "Кокосовое печенье", "Coconut Cookies", "CoconutCookies",
                600, 210f, 340,
                Input("Flour", 2), Input("Coconut", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "AppleCompote", "kitchen_apple_compote",
                "Яблочный компот", "Apple Compote", "AppleCompote",
                270, 150f, 350,
                Input("Apple", 3), Input("Lemon", 1)),
            new RecipeSpec(
                "PearSmoothie", "kitchen_pear_smoothie",
                "Грушевый смузи", "Pear Smoothie", "PearSmoothie",
                850, 150f, 360,
                Input("Pear", 2), Input("Milk_Cow", 1)),
            new RecipeSpec(
                "OrangeSmoothie", "kitchen_orange_smoothie",
                "Апельсиновый смузи", "Orange Smoothie", "OrangeSmoothie",
                260, 150f, 370,
                Input("Orange", 3), Input("Coconut", 1)),
            new RecipeSpec(
                "FigSmoothie", "kitchen_fig_smoothie",
                "Смузи с инжиром", "Fig Smoothie", "FigSmoothie",
                950, 150f, 380,
                Input("Fig", 2), Input("Milk_Cow", 1)),
            new RecipeSpec(
                "GreenAppleJuice", "kitchen_green_apple_juice",
                "Сок из зелёных яблок", "Green Apple Juice", "GreenAppleJuice",
                500, 150f, 390,
                Input("GreenApple", 3), Input("Lemon", 1)),
            new RecipeSpec(
                "PlumJam", "kitchen_plum_jam",
                "Сливовый джем", "Plum Jam", "PlumJam",
                520, 180f, 400,
                Input("Plum", 3), Input("Dates", 1)),
            new RecipeSpec(
                "CitrusMix", "kitchen_citrus_mix",
                "Цитрусовый коктейль", "Citrus Mix", "CitrusMix",
                360, 150f, 410,
                Input("Orange", 2), Input("Lemon", 1), Input("Coconut", 1)),
            new RecipeSpec(
                "FruitTart", "kitchen_fruit_tart",
                "Фруктовый тарт", "Fruit Tart", "FruitTart",
                380, 240f, 420,
                Input("Flour", 2), Input("Apple", 1), Input("Fig", 1)),
            new RecipeSpec(
                "CoconutPorridge", "kitchen_coconut_porridge",
                "Кокосовая каша", "Coconut Porridge", "CoconutPorridge",
                850, 180f, 430,
                Input("Millet", 3), Input("Coconut", 1), Input("Milk_Cow", 1)),
            new RecipeSpec(
                "CamelMilkPorridge", "kitchen_camel_milk_porridge",
                "Каша на верблюжьем молоке", "Camel Milk Porridge", "CamelMilkPorridge",
                1250, 210f, 440,
                Input("Millet", 3), Input("Milk_Camel", 1), Input("Dates", 1)),
            new RecipeSpec(
                "DuckOmelet", "kitchen_duck_omelet",
                "Омлет из утиного яйца", "Duck Omelet", "DuckOmelet",
                650, 210f, 450,
                Input("Egg_Duck", 1), Input("Tomato", 2), Input("Corn", 2)),
            new RecipeSpec(
                "OstrichOmelet", "kitchen_ostrich_omelet",
                "Омлет из страусиного яйца", "Ostrich Omelet", "OstrichOmelet",
                550, 240f, 460,
                Input("Egg_Ostrich", 1), Input("Tomato", 3), Input("Corn", 3)),
            new RecipeSpec(
                "GrilledGoldfish", "kitchen_grilled_goldfish",
                "Золотая рыбка на гриле", "Grilled Goldfish", "GrilledGoldfish",
                900, 240f, 470,
                Input("Goldfish", 1), Input("Lemon", 1), Input("Tomato", 1)),
            new RecipeSpec(
                "SunfishSoup", "kitchen_sunfish_soup",
                "Суп из солнечника", "Sunfish Soup", "SunfishSoup",
                1200, 240f, 480,
                Input("Sunfish", 1), Input("Tomato", 2), Input("Carrot", 2)),
            new RecipeSpec(
                "FishStew", "kitchen_fish_stew",
                "Рыбное рагу", "Fish Stew", "FishStew",
                1900, 270f, 490,
                Input("Goldfish", 1), Input("Sunfish", 1), Input("Tomato", 2)),
            new RecipeSpec(
                "CatfishSteak", "kitchen_catfish_steak",
                "Стейк из сома", "Catfish Steak", "CatfishSteak",
                1850, 270f, 500,
                Input("Catfish", 1), Input("Lemon", 1), Input("Corn", 2)),
            new RecipeSpec(
                "GrouperSoup", "kitchen_grouper_soup",
                "Суп из групера", "Grouper Soup", "GrouperSoup",
                2200, 270f, 510,
                Input("Grouper", 1), Input("Carrot", 2), Input("Tomato", 2)),
            new RecipeSpec(
                "TropicalFishPlate", "kitchen_tropical_fish_plate",
                "Тропическая рыба", "Tropical Fish Plate", "TropicalFishPlate",
                2600, 300f, 520,
                Input("Butterflyfish", 1), Input("Lemon", 1), Input("Coconut", 1)),
            new RecipeSpec(
                "ClownfishSkewers", "kitchen_clownfish_skewers",
                "Шашлычки из рыбы-клоуна", "Clownfish Skewers", "ClownfishSkewers",
                2950, 300f, 530,
                Input("Clownfish", 1), Input("Lemon", 1), Input("Tomato", 2)),
            new RecipeSpec(
                "FishPie", "kitchen_fish_pie",
                "Рыбный пирог", "Fish Pie", "FishPie",
                1600, 270f, 540,
                Input("Sunfish", 1), Input("Flour", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "CatfishPie", "kitchen_catfish_pie",
                "Пирог с сомом", "Catfish Pie", "CatfishPie",
                2100, 300f, 550,
                Input("Catfish", 1), Input("Flour", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "GrouperPie", "kitchen_grouper_pie",
                "Пирог с групером", "Grouper Pie", "GrouperPie",
                2500, 300f, 560,
                Input("Grouper", 1), Input("Flour", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "CoconutFishCurry", "kitchen_coconut_fish_curry",
                "Рыба в кокосовом соусе", "Coconut Fish Curry", "CoconutFishCurry",
                1250, 270f, 570,
                Input("Sunfish", 1), Input("Coconut", 1), Input("Tomato", 2)),
            new RecipeSpec(
                "LemonFishSoup", "kitchen_lemon_fish_soup",
                "Лимонный рыбный суп", "Lemon Fish Soup", "LemonFishSoup",
                1100, 240f, 580,
                Input("Goldfish", 1), Input("Lemon", 2), Input("Carrot", 2)),
            new RecipeSpec(
                "FishermanStew", "kitchen_fisherman_stew",
                "Рагу рыбака", "Fisherman Stew", "FishermanStew",
                2850, 300f, 590,
                Input("Catfish", 1), Input("Sunfish", 1), Input("Tomato", 2)),
            new RecipeSpec(
                "RoyalFishPlatter", "kitchen_royal_fish_platter",
                "Королевское рыбное ассорти", "Royal Fish Platter", "RoyalFishPlatter",
                4800, 300f, 600,
                Input("Grouper", 1), Input("Butterflyfish", 1), Input("Lemon", 2)),
            new RecipeSpec(
                "CrabBisque", "kitchen_crab_bisque",
                "Крабовый крем-суп", "Crab Bisque", "CrabBisque",
                2200, 270f, 610,
                Input("Crab", 1), Input("Milk_Cow", 1), Input("Tomato", 2)),
            new RecipeSpec(
                "CrabCakes", "kitchen_crab_cakes",
                "Крабовые котлетки", "Crab Cakes", "CrabCakes",
                1900, 270f, 620,
                Input("Crab", 1), Input("Flour", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "CrabSalad", "kitchen_crab_salad",
                "Крабовый салат", "Crab Salad", "CrabSalad",
                1650, 240f, 630,
                Input("Crab", 1), Input("Tomato", 2), Input("Corn", 2)),
            new RecipeSpec(
                "CoconutCrabCurry", "kitchen_coconut_crab_curry",
                "Краб в кокосовом карри", "Coconut Crab Curry", "CoconutCrabCurry",
                1800, 300f, 640,
                Input("Crab", 1), Input("Coconut", 1), Input("Tomato", 2)),
            new RecipeSpec(
                "RoyalCrabPlatter", "kitchen_royal_crab_platter",
                "Королевское крабовое ассорти", "Royal Crab Platter", "RoyalCrabPlatter",
                3500, 360f, 650,
                Input("Crab", 2), Input("Lemon", 2), Input("Corn", 2)),
            new RecipeSpec(
                "HoneyPancakes", "kitchen_honey_pancakes",
                "Медовые блины", "Honey Pancakes", "HoneyPancakes",
                1450, 240f, 660,
                Input("Honey", 1), Input("Flour", 2), Input("Egg_Chicken", 1), Input("Milk_Cow", 1)),
            new RecipeSpec(
                "HoneyCake", "kitchen_honey_cake",
                "Медовик", "Honey Cake", "HoneyCake",
                1350, 300f, 670,
                Input("Honey", 2), Input("Flour", 2), Input("Egg_Chicken", 1)),
            new RecipeSpec(
                "HoneyGlazedCarrots", "kitchen_honey_glazed_carrots",
                "Морковь в медовой глазури", "Honey-Glazed Carrots", "HoneyGlazedCarrots",
                750, 210f, 680,
                Input("Honey", 1), Input("Carrot", 3), Input("Lemon", 1)),
            new RecipeSpec(
                "HoneyFruitTart", "kitchen_honey_fruit_tart",
                "Фруктовый тарт с мёдом", "Honey Fruit Tart", "HoneyFruitTart",
                850, 270f, 690,
                Input("Honey", 1), Input("Flour", 2), Input("Apple", 1), Input("Fig", 1)),
            new RecipeSpec(
                "HoneyMilkshake", "kitchen_honey_milkshake",
                "Медовый молочный коктейль", "Honey Milkshake", "HoneyMilkshake",
                1250, 180f, 700,
                Input("Honey", 1), Input("Milk_Cow", 1), Input("Coconut", 1))
        };

        static KitchenContentBuilder()
        {
            EditorApplication.delayCall += EnsureContent;
        }

        [MenuItem("Tools/Farming Island/Rebuild Kitchen Content")]
        public static void RebuildContent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureFolder(ItemFolder);
            EnsureFolder(RecipeFolder);
            EnsureFolder(ConfigFolder);

            var outputItems = new Dictionary<string, ItemData>();
            for (int i = 0; i < Recipes.Length; i++)
            {
                RecipeSpec spec = Recipes[i];
                Sprite icon = ImportIcon(spec);
                outputItems.Add(spec.ItemId, CreateOrUpdateItem(spec, icon));
            }

            for (int i = 0; i < Recipes.Length; i++)
            {
                RecipeSpec spec = Recipes[i];
                CreateOrUpdateRecipe(spec, outputItems[spec.ItemId], i + 1);
            }

            CreateOrUpdateKitchenConfig();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ItemDatabase.ClearDatabase();

            Debug.Log(
                $"Kitchen content rebuilt: {Recipes.Length} dishes and " +
                $"{Recipes.Length} recipes.");
        }

        private static void EnsureContent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (!IsContentMissing())
                return;

            if (SessionState.GetBool(BuildSessionKey, false))
                return;

            SessionState.SetBool(BuildSessionKey, true);

            try
            {
                RebuildContent();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static bool IsContentMissing()
        {
            if (AssetDatabase.LoadAssetAtPath<KitchenUpgradeConfig>(
                    ConfigPath) == null)
            {
                return true;
            }

            for (int i = 0; i < Recipes.Length; i++)
            {
                RecipeSpec spec = Recipes[i];
                if (AssetDatabase.LoadAssetAtPath<ItemData>(GetItemPath(spec)) == null
                    || AssetDatabase.LoadAssetAtPath<ProductionRecipeData>(
                        GetRecipePath(spec, i + 1)) == null)
                {
                    return true;
                }
            }

            return false;
        }

        private static void CreateOrUpdateKitchenConfig()
        {
            KitchenUpgradeConfig config =
                AssetDatabase.LoadAssetAtPath<KitchenUpgradeConfig>(
                    ConfigPath);
            if (config == null)
            {
                config =
                    ScriptableObject.CreateInstance<
                        KitchenUpgradeConfig>();
                config.name = "DefaultKitchen";
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            ItemData planks =
                AssetDatabase.LoadAssetAtPath<ItemData>(
                    "Assets/FarmingIsland/Resources/Items/Plank.asset");
            ItemData bricks =
                AssetDatabase.LoadAssetAtPath<ItemData>(
                    "Assets/FarmingIsland/Resources/Items/Brick.asset");

            SerializedObject serialized =
                new SerializedObject(config);
            SerializedProperty levels =
                serialized.FindProperty("levels");
            levels.arraySize = KitchenSlots.Length;

            for (int i = 0; i < KitchenSlots.Length; i++)
            {
                SerializedProperty level =
                    levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("level").intValue =
                    i + 1;
                level.FindPropertyRelative("slotCount").intValue =
                    KitchenSlots[i];
                level.FindPropertyRelative(
                        "speedMultiplier")
                    .floatValue = KitchenSpeeds[i];

                SerializedProperty costs =
                    level.FindPropertyRelative("upgradeCosts");
                if (i == 0)
                {
                    costs.arraySize = 0;
                    continue;
                }

                costs.arraySize = 3;
                SetBuildingCost(
                    costs.GetArrayElementAtIndex(0),
                    BuildingCostType.Coins,
                    null,
                    UpgradeCoins[i]);
                SetBuildingCost(
                    costs.GetArrayElementAtIndex(1),
                    BuildingCostType.Item,
                    planks,
                    UpgradePlanks[i]);
                SetBuildingCost(
                    costs.GetArrayElementAtIndex(2),
                    BuildingCostType.Item,
                    bricks,
                    UpgradeBricks[i]);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        private static void SetBuildingCost(
            SerializedProperty property,
            BuildingCostType type,
            ItemData item,
            int amount)
        {
            property.FindPropertyRelative("type").enumValueIndex =
                (int)type;
            property.FindPropertyRelative("item")
                .objectReferenceValue = item;
            property.FindPropertyRelative("amount").intValue =
                amount;
        }

        private static Sprite ImportIcon(RecipeSpec spec)
        {
            string path = $"{IconFolder}/{spec.IconName}.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException($"Kitchen icon not found: {path}");

            bool requiresReimport = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || !importer.alphaIsTransparency
                || importer.mipmapEnabled
                || importer.maxTextureSize != 256;

            if (requiresReimport)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 256;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (icon == null)
                throw new InvalidOperationException($"Kitchen icon is not a sprite: {path}");

            return icon;
        }

        private static ItemData CreateOrUpdateItem(RecipeSpec spec, Sprite icon)
        {
            string path = GetItemPath(spec);
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                item.name = spec.ItemId;
                AssetDatabase.CreateAsset(item, path);
            }

            SerializedObject serializedItem = new SerializedObject(item);
            serializedItem.FindProperty("itemId").stringValue = spec.ItemId;
            serializedItem.FindProperty("displayName").stringValue = spec.RussianName;
            SetLocalizedString(
                serializedItem.FindProperty("localizedDisplayName"),
                $"item.{ToLocalizationKey(spec.ItemId)}",
                spec.RussianName,
                spec.EnglishName);
            serializedItem.FindProperty("price").intValue = spec.Price;
            serializedItem.FindProperty("icon").objectReferenceValue = icon;
            serializedItem.FindProperty("maxStackSize").intValue = 64;
            serializedItem.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
            return item;
        }

        private static void CreateOrUpdateRecipe(
            RecipeSpec spec,
            ItemData outputItem,
            int recipeNumber)
        {
            string path = GetRecipePath(spec, recipeNumber);
            ProductionRecipeData recipe =
                AssetDatabase.LoadAssetAtPath<ProductionRecipeData>(path);

            if (recipe == null)
            {
                recipe = ScriptableObject.CreateInstance<ProductionRecipeData>();
                recipe.name = spec.IconName;
                AssetDatabase.CreateAsset(recipe, path);
            }

            SerializedObject serializedRecipe = new SerializedObject(recipe);
            serializedRecipe.FindProperty("recipeId").stringValue = spec.RecipeId;
            serializedRecipe.FindProperty("displayName").stringValue = spec.RussianName;
            SetLocalizedString(
                serializedRecipe.FindProperty("localizedDisplayName"),
                $"production.{spec.RecipeId}.name",
                spec.RussianName,
                spec.EnglishName);
            serializedRecipe.FindProperty("sortOrder").intValue = spec.SortOrder;
            serializedRecipe.FindProperty("secondsPerBatch").floatValue = spec.Seconds;

            SerializedProperty inputs = serializedRecipe.FindProperty("inputs");
            inputs.arraySize = spec.Inputs.Length;
            for (int i = 0; i < spec.Inputs.Length; i++)
            {
                IngredientSpec inputSpec = spec.Inputs[i];
                ItemData ingredient = LoadIngredient(inputSpec.ItemId);
                SetStack(inputs.GetArrayElementAtIndex(i), ingredient, inputSpec.Amount);
            }

            SerializedProperty outputs = serializedRecipe.FindProperty("outputs");
            outputs.arraySize = 1;
            SetStack(outputs.GetArrayElementAtIndex(0), outputItem, 1);

            serializedRecipe.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(recipe);
        }

        private static ItemData LoadIngredient(string itemId)
        {
            if (!IngredientGuids.TryGetValue(itemId, out string guid))
                throw new InvalidOperationException(
                    $"Ingredient GUID is not configured: {itemId}");

            string path = AssetDatabase.GUIDToAssetPath(guid);
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null)
                throw new InvalidOperationException(
                    $"Ingredient ItemData not found: {itemId} ({guid})");

            return item;
        }

        private static void SetStack(
            SerializedProperty stack,
            ItemData item,
            int amount)
        {
            stack.FindPropertyRelative("item").objectReferenceValue = item;
            stack.FindPropertyRelative("amount").intValue = amount;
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

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);

                current = next;
            }
        }

        private static string GetItemPath(RecipeSpec spec)
        {
            return $"{ItemFolder}/{spec.ItemId}.asset";
        }

        private static string GetRecipePath(RecipeSpec spec, int recipeNumber)
        {
            return $"{RecipeFolder}/{recipeNumber:00}_{spec.IconName}.asset";
        }

        private static IngredientSpec Input(string itemId, int amount)
        {
            return new IngredientSpec(itemId, amount);
        }

        private static string ToLocalizationKey(string value)
        {
            var result = new System.Text.StringBuilder(value.Length + 4);
            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                if (i > 0 && char.IsUpper(character))
                    result.Append('_');

                result.Append(char.ToLowerInvariant(character));
            }

            return result.ToString();
        }
    }
}
