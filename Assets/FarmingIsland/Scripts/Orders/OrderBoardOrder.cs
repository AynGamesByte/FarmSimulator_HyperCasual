using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class OrderBoardOrder
    {
        [SerializeField] private ItemData item;
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField, Min(0)] private int reward;
        [SerializeField] private string displayName;
        [SerializeField] private LocalizedString localizedDisplayName;

        public ItemData Item => item;
        public int Amount => amount;
        public int Reward => reward;

        public OrderBoardOrder()
        {
        }

        public OrderBoardOrder(ItemData item, int amount, int reward)
        {
            this.item = item;
            this.amount = Mathf.Max(1, amount);
            this.reward = Mathf.Max(1, reward);
        }

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(displayName))
                    return localizedDisplayName.Get(displayName);

                return item != null ? localizedDisplayName.Get(item.DisplayName) : string.Empty;
            }
        }

        public bool IsValid => item != null
            && !string.IsNullOrWhiteSpace(item.ItemId)
            && amount > 0
            && reward > 0;
    }
}
