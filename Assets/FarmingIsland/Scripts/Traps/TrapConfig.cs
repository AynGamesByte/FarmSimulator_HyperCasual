using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public enum TrapUpgradeType
    {
        RareChance,
        ProductionTime,
        SlotCapacity
    }

    [Serializable]
    public sealed class TrapLootEntry
    {
        [SerializeField] private ItemData item;
        [SerializeField, Min(0.01f)] private float weight = 1f;

        public ItemData Item => item;
        public float Weight => Mathf.Max(0f, weight);
        public bool IsValid => item != null && Weight > 0f;
    }

    [Serializable]
    public sealed class TrapUpgradeLevel
    {
        [SerializeField] private TrapUpgradeType type;
        [SerializeField, Min(1)] private int level = 1;
        [SerializeField, Min(0f)] private float value;
        [SerializeField] private List<BuildingCost> upgradeCosts =
            new List<BuildingCost>();

        public TrapUpgradeType Type => type;
        public int Level => Mathf.Max(1, level);
        public float Value => Mathf.Max(0f, value);
        public IReadOnlyList<BuildingCost> UpgradeCosts => upgradeCosts;

        public bool HasEnough(Inventory inventory)
        {
            return UpgradeCostUtility.HasEnoughBuildingUpgrade(
                upgradeCosts,
                inventory);
        }

        public bool Spend(Inventory inventory)
        {
            return UpgradeCostUtility.SpendBuildingUpgrade(
                upgradeCosts,
                inventory);
        }
    }

    [CreateAssetMenu(
        fileName = "TrapConfig",
        menuName = "FarmingIsland/Traps/Trap Config")]
    public sealed class TrapConfig : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string trapId;
        [SerializeField] private LocalizedString displayName;
        [SerializeField] private LocalizedString interactionLabel;

        [Header("Loot")]
        [SerializeField] private List<TrapLootEntry> commonLoot =
            new List<TrapLootEntry>();
        [SerializeField] private List<TrapLootEntry> rareLoot =
            new List<TrapLootEntry>();

        [Header("Legacy passive production")]
        [SerializeField] private string legacyProducerId;
        [SerializeField] private ItemData legacyResourceItem;

        [Header("Upgrade levels")]
        [SerializeField] private List<TrapUpgradeLevel> upgradeLevels =
            new List<TrapUpgradeLevel>();

        [Header("Upgrade icons")]
        [SerializeField] private Sprite rareChanceIcon;
        [SerializeField] private Sprite productionTimeIcon;
        [SerializeField] private Sprite slotCapacityIcon;

        public string TrapId => string.IsNullOrWhiteSpace(trapId)
            ? name
            : trapId.Trim();
        public string DisplayName => displayName.Get(name);
        public string InteractionLabel => interactionLabel.Get(DisplayName);
        public bool HasRareLoot => HasValidLoot(rareLoot);
        public string LegacyProducerId => legacyProducerId;
        public ItemData LegacyResourceItem => legacyResourceItem;

        public TrapUpgradeLevel GetLevel(
            TrapUpgradeType type,
            int requestedLevel)
        {
            if (upgradeLevels == null || upgradeLevels.Count == 0)
                return null;

            int clampedLevel = Mathf.Clamp(
                requestedLevel,
                1,
                GetMaxLevel(type));
            TrapUpgradeLevel closest = null;

            for (int i = 0; i < upgradeLevels.Count; i++)
            {
                TrapUpgradeLevel candidate = upgradeLevels[i];
                if (candidate == null
                    || candidate.Type != type
                    || candidate.Level > clampedLevel)
                {
                    continue;
                }

                if (closest == null || candidate.Level > closest.Level)
                    closest = candidate;
            }

            return closest;
        }

        public TrapUpgradeLevel GetNextLevel(
            TrapUpgradeType type,
            int currentLevel)
        {
            return currentLevel >= GetMaxLevel(type)
                ? null
                : GetLevel(type, currentLevel + 1);
        }

        public int GetMaxLevel(TrapUpgradeType type)
        {
            int maxLevel = 1;
            if (upgradeLevels == null)
                return maxLevel;

            for (int i = 0; i < upgradeLevels.Count; i++)
            {
                TrapUpgradeLevel candidate = upgradeLevels[i];
                if (candidate != null && candidate.Type == type)
                    maxLevel = Mathf.Max(maxLevel, candidate.Level);
            }

            return maxLevel;
        }

        public float GetRareChance(int level)
        {
            TrapUpgradeLevel definition = GetLevel(
                TrapUpgradeType.RareChance,
                level);
            return definition != null
                ? Mathf.Clamp01(definition.Value)
                : 0f;
        }

        public float GetProductionSeconds(int level)
        {
            TrapUpgradeLevel definition = GetLevel(
                TrapUpgradeType.ProductionTime,
                level);
            return definition != null
                ? Mathf.Max(1f, definition.Value)
                : 180f;
        }

        public int GetSlotCapacity(int level)
        {
            TrapUpgradeLevel definition = GetLevel(
                TrapUpgradeType.SlotCapacity,
                level);
            return definition != null
                ? Mathf.Max(1, Mathf.RoundToInt(definition.Value))
                : 1;
        }

        public Sprite GetUpgradeIcon(TrapUpgradeType type)
        {
            switch (type)
            {
                case TrapUpgradeType.RareChance:
                    return rareChanceIcon;

                case TrapUpgradeType.ProductionTime:
                    return productionTimeIcon;

                case TrapUpgradeType.SlotCapacity:
                    return slotCapacityIcon;

                default:
                    return null;
            }
        }

        public ItemData RollLoot(float rareChance)
        {
            bool rollRare = HasRareLoot
                && UnityEngine.Random.value < Mathf.Clamp01(rareChance);
            ItemData selected = RollWeighted(
                rollRare ? rareLoot : commonLoot);

            if (selected != null)
                return selected;

            return RollWeighted(rollRare ? commonLoot : rareLoot);
        }

        public bool IsRare(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || rareLoot == null)
                return false;

            for (int i = 0; i < rareLoot.Count; i++)
            {
                TrapLootEntry entry = rareLoot[i];
                if (entry != null
                    && entry.Item != null
                    && entry.Item.ItemId == itemId)
                {
                    return true;
                }
            }

            return false;
        }

        private static ItemData RollWeighted(
            IReadOnlyList<TrapLootEntry> entries)
        {
            if (entries == null)
                return null;

            float totalWeight = 0f;
            for (int i = 0; i < entries.Count; i++)
            {
                TrapLootEntry entry = entries[i];
                if (entry != null && entry.IsValid)
                    totalWeight += entry.Weight;
            }

            if (totalWeight <= 0f)
                return null;

            float roll = UnityEngine.Random.value * totalWeight;
            ItemData fallback = null;
            for (int i = 0; i < entries.Count; i++)
            {
                TrapLootEntry entry = entries[i];
                if (entry == null || !entry.IsValid)
                    continue;

                fallback = entry.Item;
                roll -= entry.Weight;
                if (roll <= 0f)
                    return entry.Item;
            }

            return fallback;
        }

        private static bool HasValidLoot(
            IReadOnlyList<TrapLootEntry> entries)
        {
            if (entries == null)
                return false;

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].IsValid)
                    return true;
            }

            return false;
        }
    }
}
