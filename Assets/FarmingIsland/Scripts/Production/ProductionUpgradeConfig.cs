using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [Serializable]
    public class ProductionLevelDefinition
    {
        [SerializeField, Min(1)] private int level = 1;
        [SerializeField, Min(0.1f)] private float secondsPerBatch = 60f;
        [SerializeField, Min(1)] private int queueCapacity = 1;
        [SerializeField, Min(1f)] private float outputMultiplier = 1f;
        [SerializeField] private List<BuildingCost> upgradeCosts =
            new List<BuildingCost>();

        public int Level => Mathf.Max(1, level);
        public float SecondsPerBatch => Mathf.Max(0.1f, secondsPerBatch);
        public int QueueCapacity => Mathf.Max(1, queueCapacity);
        public float OutputMultiplier => Mathf.Max(1f, outputMultiplier);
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
        fileName = "DefaultProduction",
        menuName = "FarmingIsland/Production/Production Upgrade Config")]
    public class ProductionUpgradeConfig : ScriptableObject
    {
        [SerializeField] private List<ProductionLevelDefinition> levels =
            new List<ProductionLevelDefinition>();

        public int MaxLevel
        {
            get
            {
                int maxLevel = 1;
                if (levels == null) return maxLevel;

                for (int i = 0; i < levels.Count; i++)
                {
                    ProductionLevelDefinition definition = levels[i];
                    if (definition != null)
                        maxLevel = Mathf.Max(maxLevel, definition.Level);
                }

                return maxLevel;
            }
        }

        public ProductionLevelDefinition GetLevel(int requestedLevel)
        {
            if (levels == null || levels.Count == 0)
                return null;

            int clampedLevel = Mathf.Clamp(requestedLevel, 1, MaxLevel);
            ProductionLevelDefinition closest = null;

            for (int i = 0; i < levels.Count; i++)
            {
                ProductionLevelDefinition definition = levels[i];
                if (definition == null || definition.Level > clampedLevel)
                    continue;

                if (closest == null || definition.Level > closest.Level)
                    closest = definition;
            }

            return closest;
        }

        public ProductionLevelDefinition GetNextLevel(int currentLevel)
        {
            return currentLevel >= MaxLevel
                ? null
                : GetLevel(currentLevel + 1);
        }
    }
}
