using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class GameData
    {
        public int SaveVersion = 1;
        public long LastSavedUtcTicks;
        public int Coin;
        public int Diamonds;
        public List<bool> UnlockedIslands;
        public List<PurchaserData> Purchasers;
        public List<InventoryData> InventoryDatabase;
        public List<SiloData> SiloDatabase;
        public int[] AnimalLevels;
        public QuestProgressData QuestProgress;
        public DailyLoginProgressData DailyLoginProgress;
        public PlaytimeRewardProgressData PlaytimeRewardProgress;
        public DailyQuestProgressData DailyQuestProgress;
        public List<ActiveBoosterData> ActiveBoosters;
        public List<string> DiscoveredItemIds;
        public ExperienceProgressData ExperienceProgress;
        public CustomizationProgressData CustomizationProgress;
        public ToolProgressData ToolProgress;
        public BuildingProgressData BuildingProgress;

        public GameData()
        {
            EnsureDefaults(System.Enum.GetValues(typeof(AnimalType)).Length);
        }

        public GameData(int coin, List<bool> unlockedIslands)
        {
            Coin = coin;
            UnlockedIslands = unlockedIslands ?? new List<bool>();
            EnsureDefaults(System.Enum.GetValues(typeof(AnimalType)).Length);
        }

        public void EnsureDefaults(int animalTypeCount)
        {
            if (SaveVersion <= 0)
                SaveVersion = 1;

            if (UnlockedIslands == null)
                UnlockedIslands = new List<bool>();

            if (Purchasers == null)
                Purchasers = new List<PurchaserData>();

            if (InventoryDatabase == null)
                InventoryDatabase = new List<InventoryData>();

            if (SiloDatabase == null)
                SiloDatabase = new List<SiloData>();

            if (AnimalLevels == null)
            {
                AnimalLevels = new int[animalTypeCount];
            }
            else if (AnimalLevels.Length != animalTypeCount)
            {
                int[] resizedLevels = new int[animalTypeCount];
                int copyLength = Mathf.Min(AnimalLevels.Length, resizedLevels.Length);
                for (int i = 0; i < copyLength; i++)
                    resizedLevels[i] = AnimalLevels[i];

                AnimalLevels = resizedLevels;
            }

            if (QuestProgress == null)
                QuestProgress = new QuestProgressData();
            QuestProgress.EnsureDefaults();

            if (DailyLoginProgress == null)
                DailyLoginProgress = new DailyLoginProgressData();
            DailyLoginProgress.EnsureDefaults();

            if (PlaytimeRewardProgress == null)
                PlaytimeRewardProgress = new PlaytimeRewardProgressData();
            PlaytimeRewardProgress.EnsureDefaults();

            if (DailyQuestProgress == null)
                DailyQuestProgress = new DailyQuestProgressData();
            DailyQuestProgress.EnsureDefaults();

            if (ActiveBoosters == null)
                ActiveBoosters = new List<ActiveBoosterData>();

            if (DiscoveredItemIds == null)
                DiscoveredItemIds = new List<string>();

            if (ExperienceProgress == null)
                ExperienceProgress = new ExperienceProgressData();
            ExperienceProgress.EnsureDefaults();

            if (CustomizationProgress == null)
                CustomizationProgress = new CustomizationProgressData();
            CustomizationProgress.EnsureDefaults();

            if (ToolProgress == null)
                ToolProgress = new ToolProgressData();
            ToolProgress.EnsureDefaults();

            if (BuildingProgress == null)
                BuildingProgress = new BuildingProgressData();
            BuildingProgress.EnsureDefaults();
        }
    }

    [System.Serializable]
    public class QuestProgressData
    {
        public int CurrentQuestIndex;
        public int CurrentProgress;
        public int NextUnlockQuestTarget = 1;
        public int CompletedQuestCount;
        public QuestStep ActiveQuest;
        public List<string> CompletedQuestIds = new List<string>();

        public void EnsureDefaults()
        {
            if (NextUnlockQuestTarget <= 0)
                NextUnlockQuestTarget = 1;

            if (CompletedQuestIds == null)
                CompletedQuestIds = new List<string>();
        }
    }

    [System.Serializable]
    public class DailyLoginProgressData
    {
        public int CurrentDayIndex;
        public string LastClaimDate = string.Empty;

        public void EnsureDefaults()
        {
            if (LastClaimDate == null)
                LastClaimDate = string.Empty;
        }
    }

    [System.Serializable]
    public class PlaytimeRewardProgressData
    {
        public string CurrentDate = string.Empty;
        public float ActiveSeconds;
        public List<int> ClaimedMilestoneIndexes = new List<int>();

        public void EnsureDefaults()
        {
            if (CurrentDate == null)
                CurrentDate = string.Empty;

            if (ClaimedMilestoneIndexes == null)
                ClaimedMilestoneIndexes = new List<int>();
        }
    }

    [System.Serializable]
    public class DailyQuestProgressData
    {
        public string CurrentDate = string.Empty;
        public bool CompletionRewardClaimed;
        public List<DailyQuestSaveData> ActiveQuests = new List<DailyQuestSaveData>();

        public void EnsureDefaults()
        {
            if (CurrentDate == null)
                CurrentDate = string.Empty;

            if (ActiveQuests == null)
                ActiveQuests = new List<DailyQuestSaveData>();
        }
    }

    [System.Serializable]
    public class DailyQuestSaveData
    {
        public string DefinitionId = string.Empty;
        public int CurrentProgress;
        public bool RewardClaimed;

        public DailyQuestSaveData()
        {
        }

        public DailyQuestSaveData(string definitionId)
        {
            DefinitionId = definitionId ?? string.Empty;
        }
    }

    [System.Serializable]
    public class ActiveBoosterData
    {
        public BoosterType Type;
        public float RemainingSeconds;
        public float Multiplier = 1f;

        public ActiveBoosterData()
        {
        }

        public ActiveBoosterData(BoosterType type, float remainingSeconds, float multiplier)
        {
            Type = type;
            RemainingSeconds = remainingSeconds;
            Multiplier = multiplier;
        }
    }

    [System.Serializable]
    public class ExperienceProgressData
    {
        public int Level = 1;
        public int CurrentExperience;
        public int TotalExperience;

        public void EnsureDefaults()
        {
            if (Level <= 0)
                Level = 1;

            CurrentExperience = Mathf.Max(0, CurrentExperience);
            TotalExperience = Mathf.Max(0, TotalExperience);
        }
    }

    [System.Serializable]
    public class CustomizationProgressData
    {
        public List<string> OwnedItemIds = new List<string>();
        public List<CustomizationEquippedItemData> EquippedItems = new List<CustomizationEquippedItemData>();

        public void EnsureDefaults()
        {
            if (OwnedItemIds == null)
                OwnedItemIds = new List<string>();

            if (EquippedItems == null)
                EquippedItems = new List<CustomizationEquippedItemData>();
        }
    }

    [System.Serializable]
    public class CustomizationEquippedItemData
    {
        public string GroupId = string.Empty;
        public string ItemId = string.Empty;

        public CustomizationEquippedItemData()
        {
        }

        public CustomizationEquippedItemData(string groupId, string itemId)
        {
            GroupId = groupId ?? string.Empty;
            ItemId = itemId ?? string.Empty;
        }
    }

    [System.Serializable]
    public class ToolProgressData
    {
        public List<ToolLevelProgressData> ToolLevels = new List<ToolLevelProgressData>();

        public void EnsureDefaults()
        {
            if (ToolLevels == null)
                ToolLevels = new List<ToolLevelProgressData>();

            ToolType[] toolTypes = (ToolType[])System.Enum.GetValues(typeof(ToolType));
            for (int i = 0; i < toolTypes.Length; i++)
            {
                ToolLevelProgressData savedTool = Find(toolTypes[i]);
                if (savedTool == null)
                    ToolLevels.Add(new ToolLevelProgressData(toolTypes[i], 1));
                else
                    savedTool.Level = Mathf.Max(1, savedTool.Level);
            }
        }

        public int GetLevel(ToolType toolType)
        {
            EnsureDefaults();
            ToolLevelProgressData savedTool = Find(toolType);
            return savedTool != null ? Mathf.Max(1, savedTool.Level) : 1;
        }

        public void SetLevel(ToolType toolType, int level)
        {
            EnsureDefaults();
            ToolLevelProgressData savedTool = Find(toolType);
            if (savedTool == null)
            {
                ToolLevels.Add(new ToolLevelProgressData(toolType, level));
                return;
            }

            savedTool.Level = Mathf.Max(1, level);
        }

        private ToolLevelProgressData Find(ToolType toolType)
        {
            if (ToolLevels == null) return null;

            for (int i = 0; i < ToolLevels.Count; i++)
            {
                ToolLevelProgressData savedTool = ToolLevels[i];
                if (savedTool != null && savedTool.ToolType == toolType)
                    return savedTool;
            }

            return null;
        }
    }

    [System.Serializable]
    public class ToolLevelProgressData
    {
        public ToolType ToolType;
        public int Level = 1;

        public ToolLevelProgressData()
        {
        }

        public ToolLevelProgressData(ToolType toolType, int level)
        {
            ToolType = toolType;
            Level = Mathf.Max(1, level);
        }
    }

    [System.Serializable]
    public class BuildingProgressData
    {
        public List<string> OwnedBlueprintIds = new List<string>();
        public List<string> BuiltSiteIds = new List<string>();
        public List<BuildingSiteProgressData> Sites = new List<BuildingSiteProgressData>();
        public List<ProductionBuildingProgressData> ProductionBuildings = new List<ProductionBuildingProgressData>();

        public void EnsureDefaults()
        {
            if (OwnedBlueprintIds == null)
                OwnedBlueprintIds = new List<string>();

            if (BuiltSiteIds == null)
                BuiltSiteIds = new List<string>();

            if (Sites == null)
                Sites = new List<BuildingSiteProgressData>();

            if (ProductionBuildings == null)
                ProductionBuildings = new List<ProductionBuildingProgressData>();

            for (int i = 0; i < ProductionBuildings.Count; i++)
                ProductionBuildings[i]?.EnsureDefaults();
        }
    }

    [System.Serializable]
    public class BuildingSiteProgressData
    {
        public string SiteId = string.Empty;
        public int RemainingWood;
        public int RemainingStone;
        public bool IsBuilt;

        public BuildingSiteProgressData()
        {
        }

        public BuildingSiteProgressData(string siteId, int remainingWood, int remainingStone, bool isBuilt)
        {
            SiteId = siteId ?? string.Empty;
            RemainingWood = Mathf.Max(0, remainingWood);
            RemainingStone = Mathf.Max(0, remainingStone);
            IsBuilt = isBuilt;
        }
    }

    [System.Serializable]
    public class ProductionBuildingProgressData
    {
        public string ProductionId = string.Empty;
        public int QueuedBatches;
        public int CompletedBatches;
        public bool HasActiveBatch;
        public float CurrentBatchRemainingSeconds;
        public string ActiveRecipeId = string.Empty;
        public string CompletedRecipeId = string.Empty;

        public ProductionBuildingProgressData()
        {
        }

        public ProductionBuildingProgressData(string productionId)
        {
            ProductionId = productionId ?? string.Empty;
        }

        public void EnsureDefaults()
        {
            if (ProductionId == null)
                ProductionId = string.Empty;

            if (ActiveRecipeId == null)
                ActiveRecipeId = string.Empty;

            if (CompletedRecipeId == null)
                CompletedRecipeId = string.Empty;

            QueuedBatches = Mathf.Max(0, QueuedBatches);
            CompletedBatches = Mathf.Max(0, CompletedBatches);
            CurrentBatchRemainingSeconds = Mathf.Max(0f, CurrentBatchRemainingSeconds);

            if (!HasActiveBatch)
                CurrentBatchRemainingSeconds = 0f;
        }
    }

    [System.Serializable]
    public class InventoryData
    {
        public string InventoryId = string.Empty;
        public List<Item> Items = new List<Item>();

        public InventoryData()
        {
        }

        public InventoryData(string inventoryId, List<Item> items)
        {
            InventoryId = inventoryId ?? string.Empty;
            Items = items ?? new List<Item>();
        }
    }

    [System.Serializable]
    public class SiloData
    {
        public string SiloId = string.Empty;
        public int SiloLevel = 1;
        public List<int> FarmerLevels = new List<int>();

        public SiloData()
        {
        }

        public SiloData(string siloId, int siloLevel, List<int> farmerLevels)
        {
            SiloId = siloId ?? string.Empty;
            SiloLevel = Mathf.Max(1, siloLevel);
            FarmerLevels = farmerLevels ?? new List<int>();
        }
    }

    [System.Serializable]
    public class PurchaserData
    {
        public int x;
        public int y;
        public int z;
        public int Price;

        public Vector3Int Position => new Vector3Int(x, y, z);

        public PurchaserData()
        {
        }

        public PurchaserData(Vector3Int position, int price)
        {
            x = position.x;
            y = position.y;
            z = position.z;
            Price = price;
        }
    }
}
