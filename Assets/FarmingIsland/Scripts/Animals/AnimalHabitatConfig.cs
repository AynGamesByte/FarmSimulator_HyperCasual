using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [Serializable]
    public class AnimalHabitatUpgradeCost
    {
        [SerializeField, Min(2)] private int targetLevel = 2;
        [SerializeField] private List<BuildingCost> costs = new List<BuildingCost>();

        public int TargetLevel => Mathf.Max(2, targetLevel);
        public IReadOnlyList<BuildingCost> Costs => costs;

        public bool HasEnough(Inventory inventory)
        {
            if (costs == null) return true;

            for (int i = 0; i < costs.Count; i++)
            {
                BuildingCost cost = costs[i];
                if (cost != null && !cost.HasEnough(inventory))
                    return false;
            }

            return true;
        }

        public void Spend(Inventory inventory)
        {
            if (costs == null) return;

            for (int i = 0; i < costs.Count; i++)
            {
                BuildingCost cost = costs[i];
                if (cost != null)
                    cost.Spend(inventory);
            }
        }

        public string GetStatusText(Inventory inventory)
        {
            if (costs == null || costs.Count == 0)
                return LocalizationManager.Tr("ui.build.free", "Бесплатно");

            var builder = new System.Text.StringBuilder(96);

            for (int i = 0; i < costs.Count; i++)
            {
                BuildingCost cost = costs[i];
                if (cost == null || !cost.IsValid) continue;

                if (builder.Length > 0)
                    builder.Append("   ");

                builder.Append(cost.GetStatusText(inventory));
            }

            return builder.ToString();
        }
    }

    [CreateAssetMenu(
        fileName = "AnimalHabitat_",
        menuName = "FarmingIsland/Animals/Habitat Config")]
    public class AnimalHabitatConfig : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string habitatId;
        [SerializeField] private string buildSiteId;
        [SerializeField] private string displayName;
        [SerializeField] private LocalizedString localizedDisplayName;
        [SerializeField] private AnimalType category;

        [Header("Progression")]
        [SerializeField, Min(1)] private int maxLevel = 3;
        [SerializeField] private List<AnimalDefinition> animals =
            new List<AnimalDefinition>();
        [SerializeField] private List<AnimalHabitatUpgradeCost> upgradeCosts =
            new List<AnimalHabitatUpgradeCost>();

        public string HabitatId =>
            string.IsNullOrWhiteSpace(habitatId) ? name : habitatId;

        public string BuildSiteId => buildSiteId;

        public string DisplayName
        {
            get
            {
                string fallback = string.IsNullOrWhiteSpace(displayName)
                    ? HabitatId
                    : displayName;
                return localizedDisplayName.Get(fallback);
            }
        }

        public AnimalType Category => category;
        public int MaxLevel => Mathf.Max(1, maxLevel);
        public IReadOnlyList<AnimalDefinition> Animals => animals;

        public AnimalHabitatUpgradeCost GetUpgradeCost(int targetLevel)
        {
            if (upgradeCosts == null) return null;

            for (int i = 0; i < upgradeCosts.Count; i++)
            {
                AnimalHabitatUpgradeCost cost = upgradeCosts[i];
                if (cost != null && cost.TargetLevel == targetLevel)
                    return cost;
            }

            return null;
        }

        public bool Contains(AnimalDefinition definition)
        {
            return definition != null
                && animals != null
                && animals.Contains(definition);
        }
    }
}
