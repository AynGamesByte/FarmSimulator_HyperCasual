using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public enum WorkerUpgradeStat
    {
        MoveSpeed,
        PlantingRadius,
        WateringRadius,
        WorkSpeed,
        HarvestRadius,
        HarvestYield
    }

    [Serializable]
    public struct FarmWorkerStats
    {
        public float MoveSpeed;
        public float PlantingRadius;
        public float WateringRadius;
        public float WorkSpeed;
        public float HarvestRadius;
        public int MinHarvestYield;
        public int MaxHarvestYield;

        public FarmWorkerStats(
            float moveSpeed,
            float plantingRadius,
            float wateringRadius,
            float workSpeed,
            float harvestRadius,
            int minHarvestYield,
            int maxHarvestYield)
        {
            MoveSpeed = Mathf.Max(0.1f, moveSpeed);
            PlantingRadius = Mathf.Max(0.1f, plantingRadius);
            WateringRadius = Mathf.Max(0.1f, wateringRadius);
            WorkSpeed = Mathf.Max(0.1f, workSpeed);
            HarvestRadius = Mathf.Max(0.1f, harvestRadius);
            MinHarvestYield = Mathf.Max(1, minHarvestYield);
            MaxHarvestYield = Mathf.Max(MinHarvestYield, maxHarvestYield);
        }
    }

    [Serializable]
    public class WorkerHouseUpgradeCost
    {
        [SerializeField, Min(2)] private int targetLevel = 2;
        [SerializeField] private List<BuildingCost> costs =
            new List<BuildingCost>();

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
                costs[i]?.Spend(inventory);
        }
    }

    [Serializable]
    public class FarmWorkerLevelUpgrade
    {
        [SerializeField, Min(2)] private int targetLevel = 2;
        [SerializeField] private WorkerUpgradeStat stat;
        [SerializeField] private float amount = 0.1f;
        [SerializeField, Min(0)] private int coinCost = 1000;

        public int TargetLevel => Mathf.Max(2, targetLevel);
        public WorkerUpgradeStat Stat => stat;
        public float Amount => amount;
        public int CoinCost => Mathf.Max(0, coinCost);
    }

    [CreateAssetMenu(
        fileName = "WorkerHouseConfig",
        menuName = "FarmingIsland/Farming/Worker House Config")]
    public class WorkerHouseConfig : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string displayName = "Домик фермера";
        [SerializeField] private LocalizedString localizedDisplayName;

        [Header("Prefabs")]
        [SerializeField] private Farmer farmerPrefab;

        [Header("House")]
        [SerializeField] private List<int> storageCapacities =
            new List<int> { 500, 800, 1200, 1800, 2500 };
        [SerializeField] private List<WorkerHouseUpgradeCost> houseUpgrades =
            new List<WorkerHouseUpgradeCost>();

        [Header("Worker")]
        [SerializeField, Min(0)] private int hirePrice = 2000;
        [SerializeField, Min(1)] private int carryCapacity = 30;
        [SerializeField, Min(0.1f)] private float baseMoveSpeed = 3f;
        [SerializeField, Min(0.1f)] private float basePlantingRadius = 1.2f;
        [SerializeField, Min(0.1f)] private float baseWateringRadius = 1f;
        [SerializeField, Min(0.1f)] private float baseWorkSpeed = 1f;
        [SerializeField, Min(0.1f)] private float baseHarvestRadius = 0.9f;
        [SerializeField, Min(1)] private int baseMinHarvestYield = 2;
        [SerializeField, Min(1)] private int baseMaxHarvestYield = 4;
        [SerializeField] private List<FarmWorkerLevelUpgrade> workerUpgrades =
            new List<FarmWorkerLevelUpgrade>();

        public string DisplayName =>
            localizedDisplayName.Get(
                string.IsNullOrWhiteSpace(displayName)
                    ? name
                    : displayName);

        public Farmer FarmerPrefab => farmerPrefab;
        public int MaxHouseLevel =>
            storageCapacities != null
                ? Mathf.Max(1, storageCapacities.Count)
                : 1;
        public int MaxWorkerLevel
        {
            get
            {
                int maxLevel = 1;
                if (workerUpgrades == null) return maxLevel;

                for (int i = 0; i < workerUpgrades.Count; i++)
                {
                    FarmWorkerLevelUpgrade upgrade = workerUpgrades[i];
                    if (upgrade != null)
                        maxLevel = Mathf.Max(maxLevel, upgrade.TargetLevel);
                }

                return maxLevel;
            }
        }

        public int HirePrice => Mathf.Max(0, hirePrice);
        public int CarryCapacity => Mathf.Max(1, carryCapacity);

        public int GetStorageCapacity(int houseLevel)
        {
            if (storageCapacities == null || storageCapacities.Count == 0)
                return 500;

            int index = Mathf.Clamp(
                houseLevel - 1,
                0,
                storageCapacities.Count - 1);
            return Mathf.Max(1, storageCapacities[index]);
        }

        public WorkerHouseUpgradeCost GetHouseUpgrade(int targetLevel)
        {
            if (houseUpgrades == null) return null;

            for (int i = 0; i < houseUpgrades.Count; i++)
            {
                WorkerHouseUpgradeCost upgrade = houseUpgrades[i];
                if (upgrade != null
                    && upgrade.TargetLevel == targetLevel)
                {
                    return upgrade;
                }
            }

            return null;
        }

        public FarmWorkerLevelUpgrade GetWorkerUpgrade(int targetLevel)
        {
            if (workerUpgrades == null) return null;

            for (int i = 0; i < workerUpgrades.Count; i++)
            {
                FarmWorkerLevelUpgrade upgrade = workerUpgrades[i];
                if (upgrade != null
                    && upgrade.TargetLevel == targetLevel)
                {
                    return upgrade;
                }
            }

            return null;
        }

        public FarmWorkerStats GetStats(int workerLevel)
        {
            FarmWorkerStats stats = new FarmWorkerStats(
                baseMoveSpeed,
                basePlantingRadius,
                baseWateringRadius,
                baseWorkSpeed,
                baseHarvestRadius,
                baseMinHarvestYield,
                baseMaxHarvestYield);

            if (workerLevel <= 1 || workerUpgrades == null)
                return stats;

            for (int i = 0; i < workerUpgrades.Count; i++)
            {
                FarmWorkerLevelUpgrade upgrade = workerUpgrades[i];
                if (upgrade == null
                    || upgrade.TargetLevel > workerLevel)
                {
                    continue;
                }

                ApplyUpgrade(ref stats, upgrade);
            }

            return stats;
        }

        private static void ApplyUpgrade(
            ref FarmWorkerStats stats,
            FarmWorkerLevelUpgrade upgrade)
        {
            switch (upgrade.Stat)
            {
                case WorkerUpgradeStat.MoveSpeed:
                    stats.MoveSpeed =
                        Mathf.Max(0.1f, stats.MoveSpeed + upgrade.Amount);
                    break;

                case WorkerUpgradeStat.PlantingRadius:
                    stats.PlantingRadius =
                        Mathf.Max(0.1f, stats.PlantingRadius + upgrade.Amount);
                    break;

                case WorkerUpgradeStat.WateringRadius:
                    stats.WateringRadius =
                        Mathf.Max(0.1f, stats.WateringRadius + upgrade.Amount);
                    break;

                case WorkerUpgradeStat.WorkSpeed:
                    stats.WorkSpeed =
                        Mathf.Max(0.1f, stats.WorkSpeed + upgrade.Amount);
                    break;

                case WorkerUpgradeStat.HarvestRadius:
                    stats.HarvestRadius =
                        Mathf.Max(0.1f, stats.HarvestRadius + upgrade.Amount);
                    break;

                case WorkerUpgradeStat.HarvestYield:
                    int yieldIncrease =
                        Mathf.Max(1, Mathf.RoundToInt(upgrade.Amount));
                    stats.MinHarvestYield += yieldIncrease;
                    stats.MaxHarvestYield += yieldIncrease;
                    break;
            }
        }
    }
}
