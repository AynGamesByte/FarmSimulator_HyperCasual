using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class QuestStep
    {
        [SerializeField] private string id;
        [SerializeField] private QuestType type;
        [SerializeField] private string title;
        [SerializeField] private LocalizedString localizedTitle;
        [SerializeField] private string itemId;
        [SerializeField, Min(1)] private int targetAmount = 1;
        [SerializeField, Min(0)] private int rewardCoins;
        [System.NonSerialized] private string runtimeTitle;

        public string Id => string.IsNullOrEmpty(id) ? BuildDefaultId() : id;
        public QuestType Type => type;
        public string Title => string.IsNullOrEmpty(runtimeTitle) ? GetTitle() : runtimeTitle;
        public string RawTitle => title;
        public string ItemId => itemId;
        public int TargetAmount => targetAmount;
        public int RewardCoins => rewardCoins;

        public QuestStep()
        {
        }

        public QuestStep(QuestType type, string title, int targetAmount, int rewardCoins, string itemId = "", string id = "")
        {
            this.id = id;
            this.type = type;
            this.title = title;
            this.itemId = itemId;
            this.targetAmount = Mathf.Max(1, targetAmount);
            this.rewardCoins = Mathf.Max(0, rewardCoins);
        }

        public QuestStep WithReward(int rewardCoins)
        {
            QuestStep copy = new QuestStep(type, title, targetAmount, rewardCoins, itemId, id);
            copy.localizedTitle = localizedTitle;
            copy.runtimeTitle = runtimeTitle;
            return copy;
        }

        public QuestStep WithTargetAmount(int amount)
        {
            QuestStep copy = new QuestStep(type, title, amount, rewardCoins, itemId, id);
            copy.localizedTitle = localizedTitle;
            copy.runtimeTitle = runtimeTitle;
            return copy;
        }

        public QuestStep WithDisplayTitle(string displayTitle)
        {
            QuestStep copy = WithTargetAmount(targetAmount);
            copy.runtimeTitle = displayTitle;
            return copy;
        }

        public QuestStep WithResourceItem(string resourceItemId)
        {
            return new QuestStep(type, "Gather resource", targetAmount,
                rewardCoins, resourceItemId, id);
        }

        public static QuestStep CreateCollectItem(ItemData item, int targetAmount, int rewardCoins)
        {
            if (item == null || string.IsNullOrEmpty(item.ItemId)) return null;

            string itemName = item.DisplayName;
            return new QuestStep(
                QuestType.CollectItem,
                LocalizationManager.TrFormat("quest.collect_item_format", itemName),
                targetAmount,
                rewardCoins,
                item.ItemId,
                $"collect_item:{item.ItemId}"
            );
        }

        public static QuestStep CreateUnlockIslands(int targetAmount, int rewardCoins)
        {
            string title = targetAmount == 1
                ? LocalizationManager.Tr("quest.unlock_island_one", "\u041e\u0442\u043a\u0440\u044b\u0442\u044c \u043d\u043e\u0432\u044b\u0439 \u043e\u0441\u0442\u0440\u043e\u0432")
                : LocalizationManager.TrFormat("quest.unlock_islands_format", targetAmount);
            return new QuestStep(
                QuestType.UnlockIsland,
                title,
                targetAmount,
                rewardCoins,
                "",
                $"unlock_islands:{targetAmount}"
            );
        }

        public bool Matches(QuestType progressType, string progressItemId = "")
        {
            if (type != progressType) return false;

            if (!UsesItemFilter(type) || string.IsNullOrEmpty(itemId))
                return true;

            return string.Equals(itemId, progressItemId, System.StringComparison.Ordinal);
        }

        public static string FormatItemName(string rawItemId)
        {
            if (string.IsNullOrEmpty(rawItemId))
                return LocalizationManager.Tr("ui.item.generic", "Item");

            var builder = new System.Text.StringBuilder(rawItemId.Length + 4);

            for (int i = 0; i < rawItemId.Length; i++)
            {
                char current = rawItemId[i];

                if (current == '_')
                {
                    builder.Append(' ');
                    continue;
                }

                if (i > 0 && char.IsUpper(current) && char.IsLower(rawItemId[i - 1]))
                    builder.Append(' ');

                builder.Append(current);
            }

            return builder.ToString();
        }

        private string GetTitle()
        {
            if (localizedTitle.HasValue())
                return localizedTitle.Get(title);

            string builtinKey = GetBuiltinTitleKey(title);
            if (!string.IsNullOrEmpty(builtinKey))
                return LocalizationManager.Tr(builtinKey, title);

            if (type == QuestType.CollectItem && !string.IsNullOrEmpty(itemId))
                return LocalizationManager.TrFormat("quest.collect_item_format", GetItemDisplayName(itemId));

            return title;
        }

        private static string GetItemDisplayName(string itemId)
        {
            ItemData item = ItemDatabase.GetItemDataById(itemId);
            return item != null ? item.DisplayName : FormatItemName(itemId);
        }

        private static string GetBuiltinTitleKey(string rawTitle)
        {
            switch (rawTitle)
            {
                case "Plant crops":
                    return "quest.plant_crops";
                case "Water crops":
                    return "quest.water_crops";
                case "Harvest crops":
                    return "quest.harvest_crops";
                case "Sell items":
                    return "quest.sell_items";
                case "Unlock a new island":
                    return "quest.unlock_island_one";
                case "Upgrade the silo":
                    return "quest.upgrade_silo";
                case "Hire a farmer":
                    return "quest.hire_farmer";
                case "Collect animal product":
                    return "quest.collect_animal_product";
                case "Catch a fish":
                    return "quest.catch_fish";
                case "Plant tomatoes":
                    return "quest.tutorial.plant_tomatoes";
                case "Water tomatoes":
                    return "quest.tutorial.water_tomatoes";
                case "Collect tomatoes":
                    return "quest.tutorial.collect_tomatoes";
                case "Sell tomatoes":
                    return "quest.tutorial.sell_tomatoes";
                case "Gather wood":
                    return "quest.tutorial.gather_wood";
                case "Mine stone":
                    return "quest.tutorial.mine_stone";
                case "Build the sawmill":
                    return "quest.tutorial.build_sawmill";
                case "Queue wood at the sawmill":
                    return "quest.tutorial.queue_sawmill";
                case "Produce planks":
                    return "quest.tutorial.make_planks";
                case "Wait for planks to finish":
                    return "quest.tutorial.wait_planks";
                case "Collect the finished planks":
                    return "quest.tutorial.produce_planks";
                case "Collect the harvest from the farmer house":
                    return "quest.tutorial.collect_house_crop";
                case "Save coins for the farmer house":
                    return "quest.tutorial.save_house_coins";
                case "Build the farmer house":
                    return "quest.tutorial.build_house";
                case "Save coins to hire a worker":
                    return "quest.tutorial.save_worker_coins";
                case "Hire a worker":
                    return "quest.tutorial.hire_worker";
                case "Unlock the sawmill island":
                    return "quest.tutorial.unlock_sawmill_island";
                case "Gather five wood":
                    return "quest.tutorial.gather_five_wood";
                default:
                    return string.Empty;
            }
        }

        private static bool UsesItemFilter(QuestType questType)
        {
            return questType == QuestType.CollectItem ||
                   questType == QuestType.SellItem ||
                   questType == QuestType.ProduceItem ||
                   questType == QuestType.CookRecipe ||
                   questType == QuestType.BuildBuilding ||
                   questType == QuestType.QueueProduction ||
                   questType == QuestType.WaitProduction ||
                   questType == QuestType.CollectHouseCrop;
        }

        private string BuildDefaultId()
        {
            if (type == QuestType.CollectItem && !string.IsNullOrEmpty(itemId))
                return $"collect_item:{itemId}";

            return $"{type}:{title}:{targetAmount}";
        }
    }
}
