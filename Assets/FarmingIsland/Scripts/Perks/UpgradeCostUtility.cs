using System.Collections.Generic;

namespace CryingSnow.FarmingIsland
{
    public static class UpgradeCostUtility
    {
        public static int GetBuildingUpgradeAmount(BuildingCost cost)
        {
            if (cost == null) return 0;

            return PerkEffects.ApplyDiscount(
                cost.Amount,
                PerkEffects.GetDiscount(
                    PerkEffectType.BuildingUpgradeDiscount));
        }

        public static int GetToolUpgradeCoinCost(
            ToolType toolType,
            ToolLevelData levelData)
        {
            if (levelData == null) return 0;
            if (toolType == ToolType.Inventory)
                return levelData.CoinCost;

            return PerkEffects.ApplyDiscount(
                levelData.CoinCost,
                PerkEffects.GetDiscount(
                    PerkEffectType.ToolUpgradeDiscount));
        }

        public static int GetToolUpgradeItemCost(
            ToolType toolType,
            ToolUpgradeItemCost cost)
        {
            if (cost == null) return 0;
            if (toolType == ToolType.Inventory)
                return cost.Amount;

            return PerkEffects.ApplyDiscount(
                cost.Amount,
                PerkEffects.GetDiscount(
                    PerkEffectType.ToolUpgradeDiscount));
        }

        public static bool HasEnoughBuildingUpgrade(
            IReadOnlyList<BuildingCost> costs,
            Inventory inventory)
        {
            if (costs == null) return true;

            for (int i = 0; i < costs.Count; i++)
            {
                if (!HasEnoughBuildingUpgrade(costs[i], inventory))
                    return false;
            }

            return true;
        }

        public static bool HasEnoughBuildingUpgrade(
            BuildingCost cost,
            Inventory inventory)
        {
            return cost == null
                || !cost.IsValid
                || cost.HasEnough(
                    inventory,
                    GetBuildingUpgradeAmount(cost));
        }

        public static bool SpendBuildingUpgrade(
            IReadOnlyList<BuildingCost> costs,
            Inventory inventory)
        {
            if (!HasEnoughBuildingUpgrade(costs, inventory))
                return false;

            if (costs == null) return true;

            for (int i = 0; i < costs.Count; i++)
            {
                BuildingCost cost = costs[i];
                if (cost == null || !cost.IsValid) continue;

                cost.Spend(
                    inventory,
                    GetBuildingUpgradeAmount(cost));
            }

            return true;
        }
    }
}
