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
            return HasEnough(inventory, amount);
        }

        public bool HasEnough(Inventory inventory, int requiredAmount)
        {
            if (!IsValid) return true;
            return GetOwnedAmount(inventory) >= Mathf.Max(0, requiredAmount);
        }

        public bool Spend(Inventory inventory)
        {
            return Spend(inventory, amount);
        }

        public bool Spend(Inventory inventory, int requiredAmount)
        {
            if (!IsValid) return true;
            int safeAmount = Mathf.Max(0, requiredAmount);
            if (!HasEnough(inventory, safeAmount)) return false;

            if (type == BuildingCostType.Coins)
            {
                IslandManager.Instance.Coin -= safeAmount;
                return true;
            }

            inventory.SubtractItem(item.ItemId, safeAmount);
            return true;
        }

        public string GetStatusText(Inventory inventory)
        {
            return GetStatusText(inventory, amount);
        }

        public string GetStatusText(Inventory inventory, int requiredAmount)
        {
            int safeAmount = Mathf.Max(0, requiredAmount);
            int ownedAmount = GetOwnedAmount(inventory);
            string color = ownedAmount >= safeAmount ? "#3FC36D" : "#D94A4A";
            return $"{DisplayName}: <color={color}>{ownedAmount}/{safeAmount}</color>";
        }
    }
}
