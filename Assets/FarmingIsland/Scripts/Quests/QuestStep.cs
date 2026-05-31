using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class QuestStep
    {
        [SerializeField] private string id;
        [SerializeField] private QuestType type;
        [SerializeField] private string title;
        [SerializeField] private string itemId;
        [SerializeField, Min(1)] private int targetAmount = 1;
        [SerializeField, Min(0)] private int rewardCoins;

        public string Id => string.IsNullOrEmpty(id) ? BuildDefaultId() : id;
        public QuestType Type => type;
        public string Title => title;
        public string ItemId => itemId;
        public int TargetAmount => targetAmount;
        public int RewardCoins => rewardCoins;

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
            return new QuestStep(type, title, targetAmount, rewardCoins, itemId, id);
        }

        public static QuestStep CreateCollectItem(ItemData item, int targetAmount, int rewardCoins)
        {
            if (item == null || string.IsNullOrEmpty(item.ItemId)) return null;

            string itemName = FormatItemName(item.ItemId);
            return new QuestStep(
                QuestType.CollectItem,
                $"Collect {itemName}",
                targetAmount,
                rewardCoins,
                item.ItemId,
                $"collect_item:{item.ItemId}"
            );
        }

        public static QuestStep CreateUnlockIslands(int targetAmount, int rewardCoins)
        {
            string title = targetAmount == 1 ? "Unlock a new island" : $"Unlock {targetAmount} new islands";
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

            return type != QuestType.CollectItem ||
                   string.Equals(itemId, progressItemId, System.StringComparison.Ordinal);
        }

        public static string FormatItemName(string rawItemId)
        {
            if (string.IsNullOrEmpty(rawItemId)) return "item";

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

        private string BuildDefaultId()
        {
            if (type == QuestType.CollectItem && !string.IsNullOrEmpty(itemId))
                return $"collect_item:{itemId}";

            return $"{type}:{title}:{targetAmount}";
        }
    }
}
