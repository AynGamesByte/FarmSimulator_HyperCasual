using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class RewardData
    {
        [SerializeField] private RewardType type;
        [SerializeField] private RewardRarity rarity;
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField] private BoosterType boosterType;
        [SerializeField, Min(1f)] private float boosterDurationSeconds = 600f;
        [SerializeField, Min(1f)] private float boosterMultiplier = 2f;
        [SerializeField] private ChestData chest;
        [SerializeField] private string cosmeticItemId;
        [SerializeField, Min(0)] private int duplicateCompensationDiamonds = 10;

        public RewardType Type => type;
        public RewardRarity Rarity => rarity;
        public int Amount => amount;
        public BoosterType BoosterType => boosterType;
        public float BoosterDurationSeconds => boosterDurationSeconds;
        public float BoosterMultiplier => boosterMultiplier;
        public ChestData Chest => chest;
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
                        return amount > 0;

                    case RewardType.Booster:
                        return boosterDurationSeconds > 0f && boosterMultiplier > 1f;

                    case RewardType.Chest:
                        return chest != null;

                    case RewardType.CosmeticItem:
                        return !string.IsNullOrWhiteSpace(cosmeticItemId);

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

        public RewardData(string cosmeticItemId, int duplicateCompensationDiamonds = 10)
        {
            type = RewardType.CosmeticItem;
            this.cosmeticItemId = cosmeticItemId;
            this.duplicateCompensationDiamonds = Mathf.Max(0, duplicateCompensationDiamonds);
        }
    }
}
