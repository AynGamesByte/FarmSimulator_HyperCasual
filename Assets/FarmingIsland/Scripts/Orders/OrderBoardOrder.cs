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

        public ItemData Item => item;
        public int Amount => amount;
        public int Reward => reward;
        public string Key => item != null ? $"{item.ItemId}:{amount}:{reward}" : string.Empty;

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(displayName)) return displayName;
                if (item == null) return string.Empty;

                return item.ItemId.Replace("_", " ");
            }
        }

        public bool IsValid => item != null && amount > 0;
    }
}
