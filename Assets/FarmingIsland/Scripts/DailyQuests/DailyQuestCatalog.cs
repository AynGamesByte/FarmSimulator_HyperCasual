using System.Collections.Generic;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// Runtime daily-quest catalog. Keeping repetitive resource quests here avoids
    /// maintaining dozens of nearly identical entries in a ScriptableObject.
    /// </summary>
    public static class DailyQuestCatalog
    {
        private static readonly List<DailyQuestDefinition> definitions = BuildDefinitions();

        public static IReadOnlyList<DailyQuestDefinition> Definitions => definitions;

        private static List<DailyQuestDefinition> BuildDefinitions()
        {
            var result = new List<DailyQuestDefinition>(64)
            {
                Quest("farm_plant", "Посадить {0} растений", "Plant {0} crops",
                    QuestType.PlantCrop, DailyQuestCategory.Farming, 8, 1f, 60, 5, 0.9f, "Tomato"),
                Quest("farm_water", "Полить {0} растений", "Water {0} crops",
                    QuestType.WaterCrop, DailyQuestCategory.Farming, 8, 1f, 60, 5, 0.9f, "Tomato"),
                Quest("farm_harvest", "Собрать урожай с {0} грядок", "Harvest {0} crop plots",
                    QuestType.HarvestCrop, DailyQuestCategory.Farming, 8, 1f, 60, 5, 1f, "Tomato"),
                Quest("trade_sell", "Продать {0} предметов", "Sell {0} items",
                    QuestType.SellItem, DailyQuestCategory.Trade, 20, 4f, 250, 5, 1f),
                Quest("trade_earn", "Заработать {0} монет", "Earn {0} coins",
                    QuestType.EarnCoins, DailyQuestCategory.Trade, 1500, 1000f, 150000, 500, 1.1f),
                Quest("orders_complete", "Выполнить {0} заказов", "Complete {0} orders",
                    QuestType.CompleteOrder, DailyQuestCategory.Orders, 2, 0.25f, 6, 1, 1.15f,
                    minLevel: 3, variance: 0f),
                Quest("animals_collect", "Собрать {0} продуктов животных", "Collect {0} animal products",
                    QuestType.CollectAnimalProduct, DailyQuestCategory.Animals, 3, 0.5f, 20, 1, 1.1f,
                    iconItemId: "Egg_Chicken", discoveryItemId: "Egg_Chicken", minLevel: 2),
                Quest("fishing_catch", "Поймать {0} рыб", "Catch {0} fish",
                    QuestType.CatchFish, DailyQuestCategory.Fishing, 3, 0.4f, 15, 1, 1.15f,
                    iconItemId: "Clownfish", discoveryItemId: "Clownfish", minLevel: 2)
            };

            AddItems(result, QuestType.CollectItem, DailyQuestCategory.Farming,
                10, 2f, 100, 5, 1f,
                new ItemSpec("Tomato", "Томаты", "Tomatoes"),
                new ItemSpec("Corn", "Кукуруза", "Corn"),
                new ItemSpec("Eggplant", "Баклажаны", "Eggplants"),
                new ItemSpec("Carrot", "Морковь", "Carrots"),
                new ItemSpec("Radish", "Редис", "Radishes"),
                new ItemSpec("Daikon", "Дайкон", "Daikon"),
                new ItemSpec("Aloe", "Алоэ", "Aloe"),
                new ItemSpec("Cactus", "Кактусы", "Cacti"),
                new ItemSpec("Millet", "Просо", "Millet"));

            AddItems(result, QuestType.CollectItem, DailyQuestCategory.Gathering,
                6, 1f, 50, 2, 1.05f,
                new ItemSpec("Apple", "Яблоки", "Apples"),
                new ItemSpec("GreenApple", "Зелёные яблоки", "Green apples"),
                new ItemSpec("Pear", "Груши", "Pears"),
                new ItemSpec("Orange", "Апельсины", "Oranges"),
                new ItemSpec("Lemon", "Лимоны", "Lemons"),
                new ItemSpec("Coconut", "Кокосы", "Coconuts"),
                new ItemSpec("Dates", "Финики", "Dates"),
                new ItemSpec("Fig", "Инжир", "Figs"),
                new ItemSpec("Plum", "Сливы", "Plums"));

            AddItems(result, QuestType.CollectItem, DailyQuestCategory.Animals,
                3, 0.5f, 20, 1, 1.15f,
                new ItemSpec("Egg_Chicken", "Куриные яйца", "Chicken eggs"),
                new ItemSpec("Egg_Duck", "Утиные яйца", "Duck eggs"),
                new ItemSpec("Egg_Ostrich", "Страусиные яйца", "Ostrich eggs"),
                new ItemSpec("Milk_Cow", "Коровье молоко", "Cow milk"),
                new ItemSpec("Milk_Donkey", "Ослиное молоко", "Donkey milk"),
                new ItemSpec("Milk_Camel", "Верблюжье молоко", "Camel milk"),
                new ItemSpec("Wool_Fox", "Лисья шерсть", "Fox wool"),
                new ItemSpec("Wool_Alpaca", "Шерсть альпаки", "Alpaca wool"),
                new ItemSpec("Wool_AlpacaWhite", "Белая шерсть альпаки", "White alpaca wool"));

            AddItems(result, QuestType.CollectItem, DailyQuestCategory.Fishing,
                3, 0.4f, 15, 1, 1.15f,
                new ItemSpec("Butterflyfish", "Рыбы-бабочки", "Butterflyfish"),
                new ItemSpec("Clownfish", "Рыбы-клоуны", "Clownfish"),
                new ItemSpec("Catfish", "Сомы", "Catfish"),
                new ItemSpec("Goldfish", "Золотые рыбки", "Goldfish"),
                new ItemSpec("Grouper", "Груперы", "Groupers"),
                new ItemSpec("Sunfish", "Рыбы-солнце", "Sunfish"));

            AddItems(result, QuestType.CollectItem, DailyQuestCategory.Gathering,
                20, 5f, 200, 5, 0.95f,
                new ItemSpec("Wood", "Дерево", "Wood"),
                new ItemSpec("Stone", "Камень", "Stone"));

            AddItems(result, QuestType.ProduceItem, DailyQuestCategory.Production,
                10, 5f, 100, 10, 1.15f,
                new ItemSpec("Plank", "Доски", "Planks"),
                new ItemSpec("Brick", "Кирпичи", "Bricks"),
                new ItemSpec("Flour", "Мука", "Flour"));

            AddItems(result, QuestType.CookRecipe, DailyQuestCategory.Cooking,
                1, 0.2f, 5, 1, 1.25f,
                new ItemSpec("VegetableSalad", "Овощной салат", "Vegetable salad"),
                new ItemSpec("RootVegetableSoup", "Суп из корнеплодов", "Root vegetable soup"),
                new ItemSpec("FruitSalad", "Фруктовый салат", "Fruit salad"),
                new ItemSpec("TropicalSmoothie", "Тропический смузи", "Tropical smoothie"),
                new ItemSpec("TropicalDessert", "Тропический десерт", "Tropical dessert"),
                new ItemSpec("ApplePie", "Яблочный пирог", "Apple pie"),
                new ItemSpec("DateCookies", "Финиковое печенье", "Date cookies"),
                new ItemSpec("VegetableOmelet", "Овощной омлет", "Vegetable omelets"),
                new ItemSpec("CarrotCake", "Морковный торт", "Carrot cake"),
                new ItemSpec("Pancakes", "Блины", "Pancakes"),
                new ItemSpec("MilkPorridge", "Молочная каша", "Milk porridge"),
                new ItemSpec("DateShake", "Финиковый коктейль", "Date shakes"),
                new ItemSpec("FishWithLemon", "Рыба с лимоном", "Fish with lemon"),
                new ItemSpec("CatfishSoup", "Суп из сома", "Catfish soup"),
                new ItemSpec("BakedGrouper", "Запечённый групер", "Baked grouper"));

            return result;
        }

        private static DailyQuestDefinition Quest(
            string id,
            string russianTitle,
            string englishTitle,
            QuestType type,
            DailyQuestCategory category,
            int baseTarget,
            float perLevel,
            int maxTarget,
            int rounding,
            float rewardMultiplier,
            string iconItemId = null,
            string discoveryItemId = null,
            int minLevel = 1,
            float variance = 0.15f)
        {
            return new DailyQuestDefinition(
                id, russianTitle, englishTitle, type, category,
                baseTarget, perLevel, maxTarget, rounding, rewardMultiplier,
                iconItemId, discoveryItemId, minLevel, variance);
        }

        private static void AddItems(
            List<DailyQuestDefinition> result,
            QuestType type,
            DailyQuestCategory category,
            int baseTarget,
            float perLevel,
            int maxTarget,
            int rounding,
            float rewardMultiplier,
            params ItemSpec[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                ItemSpec item = items[i];
                string id = type.ToString().ToLowerInvariant() + "_" + item.ItemId.ToLowerInvariant();
                string russianAction = type == QuestType.ProduceItem
                    ? "произвести"
                    : type == QuestType.CookRecipe ? "приготовить" : "собрать";
                string englishAction = type == QuestType.ProduceItem
                    ? "produce"
                    : type == QuestType.CookRecipe ? "cook" : "collect";
                result.Add(Quest(
                    id,
                    item.RussianName + ": " + russianAction + " {0}",
                    item.EnglishName + ": " + englishAction + " {0}",
                    type,
                    category,
                    baseTarget,
                    perLevel,
                    maxTarget,
                    rounding,
                    rewardMultiplier,
                    item.ItemId,
                    item.ItemId));
            }
        }

        private readonly struct ItemSpec
        {
            public readonly string ItemId;
            public readonly string RussianName;
            public readonly string EnglishName;

            public ItemSpec(string itemId, string russianName, string englishName)
            {
                ItemId = itemId;
                RussianName = russianName;
                EnglishName = englishName;
            }
        }
    }
}
