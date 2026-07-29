using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [Serializable]
    public class KitchenLevelDefinition
    {
        [SerializeField, Min(1)] private int level = 1;
        [SerializeField, Range(1, 4)] private int slotCount = 1;
        [SerializeField, Min(1f)] private float speedMultiplier = 1f;
        [SerializeField] private List<BuildingCost> upgradeCosts =
            new List<BuildingCost>();

        public int Level => Mathf.Max(1, level);
        public int SlotCount => Mathf.Clamp(slotCount, 1, 4);
        public float SpeedMultiplier => Mathf.Max(1f, speedMultiplier);
        public IReadOnlyList<BuildingCost> UpgradeCosts => upgradeCosts;

        public bool HasEnough(Inventory inventory)
        {
            if (upgradeCosts == null) return true;

            for (int i = 0; i < upgradeCosts.Count; i++)
            {
                BuildingCost cost = upgradeCosts[i];
                if (cost != null && !cost.HasEnough(inventory))
                    return false;
            }

            return true;
        }

        public void Spend(Inventory inventory)
        {
            if (upgradeCosts == null) return;

            for (int i = 0; i < upgradeCosts.Count; i++)
                upgradeCosts[i]?.Spend(inventory);
        }
    }

    [CreateAssetMenu(
        fileName = "DefaultKitchen",
        menuName = "FarmingIsland/Production/Kitchen Upgrade Config")]
    public class KitchenUpgradeConfig : ScriptableObject
    {
        [SerializeField] private List<KitchenLevelDefinition> levels =
            new List<KitchenLevelDefinition>();

        public int MaxLevel
        {
            get
            {
                int maxLevel = 1;
                if (levels == null) return maxLevel;

                for (int i = 0; i < levels.Count; i++)
                {
                    KitchenLevelDefinition definition = levels[i];
                    if (definition != null)
                        maxLevel = Mathf.Max(maxLevel, definition.Level);
                }

                return maxLevel;
            }
        }

        public int MaxSlotCount
        {
            get
            {
                int maxSlots = 1;
                if (levels == null) return maxSlots;

                for (int i = 0; i < levels.Count; i++)
                {
                    KitchenLevelDefinition definition = levels[i];
                    if (definition != null)
                        maxSlots = Mathf.Max(maxSlots, definition.SlotCount);
                }

                return maxSlots;
            }
        }

        public KitchenLevelDefinition GetLevel(int requestedLevel)
        {
            if (levels == null || levels.Count == 0)
                return null;

            KitchenLevelDefinition closest = null;
            int clampedLevel = Mathf.Clamp(requestedLevel, 1, MaxLevel);

            for (int i = 0; i < levels.Count; i++)
            {
                KitchenLevelDefinition definition = levels[i];
                if (definition == null || definition.Level > clampedLevel)
                    continue;

                if (closest == null
                    || definition.Level > closest.Level)
                {
                    closest = definition;
                }
            }

            return closest;
        }

        public KitchenLevelDefinition GetNextLevel(int currentLevel)
        {
            return currentLevel >= MaxLevel
                ? null
                : GetLevel(currentLevel + 1);
        }

        public int GetSlotUnlockLevel(int slotIndex)
        {
            if (slotIndex <= 0) return 1;
            if (levels == null) return MaxLevel;

            int requiredSlots = slotIndex + 1;
            int unlockLevel = MaxLevel;

            for (int i = 0; i < levels.Count; i++)
            {
                KitchenLevelDefinition definition = levels[i];
                if (definition == null
                    || definition.SlotCount < requiredSlots)
                {
                    continue;
                }

                unlockLevel = Mathf.Min(
                    unlockLevel,
                    definition.Level);
            }

            return unlockLevel;
        }
    }
}
