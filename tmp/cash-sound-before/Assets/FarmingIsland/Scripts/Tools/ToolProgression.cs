using System;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class ToolProgression
    {
        private const string DatabaseResourcePath = "Data/ToolUpgradeDatabase";

        private static ToolUpgradeDatabase database;

        public static event Action<ToolType> Changed;

        public static ToolUpgradeDatabase Database
        {
            get
            {
                if (database == null)
                    database = Resources.Load<ToolUpgradeDatabase>(DatabaseResourcePath);

                return database;
            }
        }

        public static ToolDefinition GetDefinition(ToolType toolType)
        {
            return Database != null ? Database.GetDefinition(toolType) : null;
        }

        public static int GetLevel(ToolType toolType)
        {
            ToolProgressData progress = GetProgressData();
            int level = progress != null ? progress.GetLevel(toolType) : 1;
            ToolDefinition definition = GetDefinition(toolType);
            return definition != null ? Mathf.Clamp(level, 1, definition.MaxLevel) : Mathf.Max(1, level);
        }

        public static int GetMaxLevel(ToolType toolType)
        {
            ToolDefinition definition = GetDefinition(toolType);
            return definition != null ? definition.MaxLevel : 1;
        }

        public static ToolStats GetStats(ToolType toolType)
        {
            ToolDefinition definition = GetDefinition(toolType);
            ToolStats stats = definition != null
                ? definition.GetStats(GetLevel(toolType))
                : ToolStats.CreateDefault(toolType);
            return ApplySpecialGoodsBonuses(toolType, stats);
        }

        public static ToolStats ApplySpecialGoodsBonuses(ToolType toolType, ToolStats stats)
        {
            if (toolType == ToolType.Inventory)
            {
                long slots = (long)stats.SafeInventorySlots
                    + SpecialGoodsProgression.ExtraBackpackSlots;
                stats.InventorySlots = (int)Math.Min(int.MaxValue, slots);
            }
            else if (toolType == ToolType.Axe
                     || toolType == ToolType.Pickaxe
                     || toolType == ToolType.Scythe)
            {
                stats.Speed = stats.SafeSpeed
                    * SpecialGoodsProgression.HarvestSpeedMultiplier;
            }

            return stats;
        }

        public static ToolLevelData GetNextLevelData(ToolType toolType)
        {
            ToolDefinition definition = GetDefinition(toolType);
            if (definition == null) return null;

            int currentLevel = GetLevel(toolType);
            return currentLevel < definition.MaxLevel
                ? definition.GetLevelData(currentLevel + 1)
                : null;
        }

        public static bool CanAffordNextLevel(ToolType toolType, Inventory inventory)
        {
            ToolLevelData nextLevel = GetNextLevelData(toolType);
            if (nextLevel == null || IslandManager.Instance == null)
                return false;

            int coinCost = UpgradeCostUtility.GetToolUpgradeCoinCost(
                toolType,
                nextLevel);
            if (IslandManager.Instance.Coin < coinCost)
                return false;

            for (int i = 0; i < nextLevel.ItemCosts.Count; i++)
            {
                ToolUpgradeItemCost cost = nextLevel.ItemCosts[i];
                if (cost == null || !cost.IsValid) continue;
                int itemCost = UpgradeCostUtility.GetToolUpgradeItemCost(
                    toolType,
                    cost);
                if (inventory == null
                    || inventory.CountItem(cost.Item.ItemId) < itemCost)
                    return false;
            }

            return true;
        }

        public static bool TryUpgrade(ToolType toolType, Inventory inventory)
        {
            ToolLevelData nextLevel = GetNextLevelData(toolType);
            ToolProgressData progress = GetProgressData();
            if (nextLevel == null || progress == null || IslandManager.Instance == null)
                return false;

            int coinCost = UpgradeCostUtility.GetToolUpgradeCoinCost(
                toolType,
                nextLevel);
            if (IslandManager.Instance.Coin < coinCost)
            {
                if (UIManager.Instance != null)
                    UIManager.Instance.ShowNotEnoughCoinsMessage();

                PlayDecline();
                return false;
            }

            for (int i = 0; i < nextLevel.ItemCosts.Count; i++)
            {
                ToolUpgradeItemCost cost = nextLevel.ItemCosts[i];
                if (cost == null || !cost.IsValid) continue;

                int itemCost = UpgradeCostUtility.GetToolUpgradeItemCost(
                    toolType,
                    cost);
                if (inventory == null
                    || inventory.CountItem(cost.Item.ItemId) < itemCost)
                {
                    if (UIManager.Instance != null)
                        UIManager.Instance.ShowNotEnoughResourcesMessage();

                    PlayDecline();
                    return false;
                }
            }

            IslandManager.Instance.Coin -= coinCost;

            for (int i = 0; i < nextLevel.ItemCosts.Count; i++)
            {
                ToolUpgradeItemCost cost = nextLevel.ItemCosts[i];
                if (cost != null && cost.IsValid)
                {
                    inventory.SubtractItem(
                        cost.Item.ItemId,
                        UpgradeCostUtility.GetToolUpgradeItemCost(
                            toolType,
                            cost));
                }
            }

            progress.SetLevel(toolType, GetLevel(toolType) + 1);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Cash);

            Changed?.Invoke(toolType);
            IslandManager.Instance.RequestSaveCheckpoint();
            return true;
        }

        private static ToolProgressData GetProgressData()
        {
            return IslandManager.Instance != null
                ? IslandManager.Instance.LoadToolProgressData()
                : null;
        }

        private static void PlayDecline()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.UI_Decline);
        }
    }
}
