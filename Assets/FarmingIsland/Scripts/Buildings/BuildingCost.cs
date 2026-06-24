using System;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public enum BuildingCostType
    {
        Coins,
        Item
    }

    [Serializable]
    public class BuildingCost
    {
        [SerializeField] private BuildingCostType type;
        [SerializeField] private ItemData item;
        [SerializeField, Min(0)] private int amount;

        public BuildingCostType Type => type;
        public ItemData Item => item;
        public int Amount => amount;

        public bool IsValid => amount > 0 && (type == BuildingCostType.Coins || item != null);

        public string DisplayName
        {
            get
            {
                if (type == BuildingCostType.Coins)
                    return LocalizationManager.Tr("reward.title.coins", "\u041c\u043e\u043d\u0435\u0442\u044b");

                if (item != null)
                    return item.DisplayName;

                return LocalizationManager.Tr("ui.item.generic", "\u041f\u0440\u0435\u0434\u043c\u0435\u0442");
            }
        }

        public int GetOwnedAmount(Inventory inventory)
        {
            if (amount <= 0) return 0;

            if (type == BuildingCostType.Coins)
                return IslandManager.Instance != null ? IslandManager.Instance.Coin : 0;

            if (item == null || inventory == null)
                return 0;

            return inventory.CountItem(item.ItemId);
        }

        public bool HasEnough(Inventory inventory)
        {
            if (!IsValid) return true;
            return GetOwnedAmount(inventory) >= amount;
        }

        public bool Spend(Inventory inventory)
        {
            if (!IsValid) return true;
            if (!HasEnough(inventory)) return false;

            if (type == BuildingCostType.Coins)
            {
                IslandManager.Instance.Coin -= amount;
                return true;
            }

            inventory.SubtractItem(item.ItemId, amount);
            return true;
        }

        public string GetStatusText(Inventory inventory)
        {
            int ownedAmount = GetOwnedAmount(inventory);
            string color = ownedAmount >= amount ? "#3FC36D" : "#D94A4A";
            return $"{DisplayName}: <color={color}>{ownedAmount}/{amount}</color>";
        }
    }
}
