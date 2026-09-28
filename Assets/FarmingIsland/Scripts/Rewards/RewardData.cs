using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class RewardData
    {
        [SerializeField] private RewardType type;
        [SerializeField] private RewardRarity rarity;
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField] private ItemData item;
        [SerializeField] private string cosmeticItemId;
        [SerializeField, Min(0)] private int duplicateCompensationDiamonds = 10;

        public RewardType Type => type;
        public RewardRarity Rarity => rarity;
        public int Amount => amount;
        public ItemData Item => item;
        public string CosmeticItemId => cosmeticItemId;
        public int DuplicateCompensationDiamonds => duplicateCompensationDiamonds;

        public bool IsValid
        {
            get
            {
                switch (type)
                {
                    case RewardType.Coins:
                    case RewardType.Diamonds:
                    case RewardType.Experience:
                        return amount > 0;

                    case RewardType.Item:
                        return item != null
                            && !string.IsNullOrWhiteSpace(item.ItemId)
                            && amount > 0;

                    case RewardType.CosmeticItem:
                        return true;

                    default:
                        return false;
                }
            }
        }

        public RewardData()
        {
        }

        public RewardData(RewardType type, int amount)
        {
            this.type = type;
            this.amount = Mathf.Max(1, amount);
        }

        public RewardData(ItemData item, int amount)
        {
            type = RewardType.Item;
            this.item = item;
            this.amount = Mathf.Max(1, amount);
        }

        public RewardData(string cosmeticItemId, int duplicateCompensationDiamonds = 10)
        {
            type = RewardType.CosmeticItem;
            this.cosmeticItemId = cosmeticItemId;
            this.duplicateCompensationDiamonds = Mathf.Max(0, duplicateCompensationDiamonds);
        }

        internal RewardData WithMultipliedAmount(int multiplier)
        {
            var copy = (RewardData)MemberwiseClone();
            long multipliedAmount = (long)amount * Mathf.Max(1, multiplier);
            copy.amount = multipliedAmount >= int.MaxValue
                ? int.MaxValue
                : (int)multipliedAmount;
            return copy;
        }
    }
}
