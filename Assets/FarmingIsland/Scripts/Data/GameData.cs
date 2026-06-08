using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class GameData
    {
        // The amount of in-game currency (coins)
        public int Coin { get; set; }

        // Rare currency used for meta rewards and future shop systems.
        public int Diamonds { get; set; }

        // List of islands that have been unlocked (true = unlocked, false = locked)
        public List<bool> UnlockedIslands { get; set; }

        // List of purchasers that available
        public List<PurchaserData> Purchasers { get; set; }

        // Database of inventory data for various inventories
        public List<InventoryData> InventoryDatabase { get; set; }

        // Database of silo data for various silos
        public List<SiloData> SiloDatabase { get; set; }

        // Levels of animals indexed by animal type
        public int[] AnimalLevels { get; set; }

        // Current tutorial quest progress
        public QuestProgressData QuestProgress { get; set; }

        // Current daily login reward progress
        public DailyLoginProgressData DailyLoginProgress { get; set; }

        // Current daily playtime reward progress
        public PlaytimeRewardProgressData PlaytimeRewardProgress { get; set; }

        // Current daily quest progress
        public DailyQuestProgressData DailyQuestProgress { get; set; }

        // Active timed boosters
        public List<ActiveBoosterData> ActiveBoosters { get; set; }

        // Player customization ownership and equipped item ids
        public CustomizationProgressData CustomizationProgress { get; set; }

        // Bought gathering tools
        public ToolProgressData ToolProgress { get; set; }

        // Bought blueprints and build site progress
        public BuildingProgressData BuildingProgress { get; set; }

        /// <summary>
        /// Initializes a new instance of the GameData class with specified values.
        /// </summary>
        /// <param name="coin">The initial amount of coins.</param>
        /// <param name="unlockedIslands">List indicating which islands are unlocked.</param>
        public GameData(int coin, List<bool> unlockedIslands)
        {
            Coin = coin;
            UnlockedIslands = unlockedIslands;
            Purchasers = new List<PurchaserData>();
            InventoryDatabase = new List<InventoryData>();
            SiloDatabase = new List<SiloData>();
            AnimalLevels = new int[System.Enum.GetValues(typeof(AnimalType)).Length];
            QuestProgress = new QuestProgressData();
            DailyLoginProgress = new DailyLoginProgressData();
            PlaytimeRewardProgress = new PlaytimeRewardProgressData();
            DailyQuestProgress = new DailyQuestProgressData();
            ActiveBoosters = new List<ActiveBoosterData>();
            CustomizationProgress = new CustomizationProgressData();
            ToolProgress = new ToolProgressData();
            BuildingProgress = new BuildingProgressData();
        }
    }

    [System.Serializable]
    public class QuestProgressData
    {
        public int CurrentQuestIndex { get; set; }
        public int CurrentProgress { get; set; }
        public int NextUnlockQuestTarget { get; set; }
        public int CompletedQuestCount { get; set; }
        public QuestStep ActiveQuest { get; set; }
        public List<string> CompletedQuestIds { get; set; }

        public QuestProgressData()
        {
            NextUnlockQuestTarget = 1;
            CompletedQuestIds = new List<string>();
        }
    }

    [System.Serializable]
    public class DailyLoginProgressData
    {
        public int CurrentDayIndex { get; set; }
        public string LastClaimDate { get; set; }

        public DailyLoginProgressData()
        {
            CurrentDayIndex = 0;
            LastClaimDate = string.Empty;
        }
    }

    [System.Serializable]
    public class PlaytimeRewardProgressData
    {
        public string CurrentDate { get; set; }
        public float ActiveSeconds { get; set; }
        public List<int> ClaimedMilestoneIndexes { get; set; }

        public PlaytimeRewardProgressData()
        {
            CurrentDate = string.Empty;
            ActiveSeconds = 0f;
            ClaimedMilestoneIndexes = new List<int>();
        }
    }

    [System.Serializable]
    public class DailyQuestProgressData
    {
        public string CurrentDate { get; set; }
        public bool CompletionRewardClaimed { get; set; }
        public List<DailyQuestSaveData> ActiveQuests { get; set; }

        public DailyQuestProgressData()
        {
            CurrentDate = string.Empty;
            CompletionRewardClaimed = false;
            ActiveQuests = new List<DailyQuestSaveData>();
        }
    }

    [System.Serializable]
    public class DailyQuestSaveData
    {
        public string DefinitionId { get; set; }
        public int CurrentProgress { get; set; }
        public bool RewardClaimed { get; set; }

        public DailyQuestSaveData()
        {
            DefinitionId = string.Empty;
            CurrentProgress = 0;
            RewardClaimed = false;
        }

        public DailyQuestSaveData(string definitionId)
        {
            DefinitionId = definitionId;
            CurrentProgress = 0;
            RewardClaimed = false;
        }
    }

    [System.Serializable]
    public class ActiveBoosterData
    {
        public BoosterType Type { get; set; }
        public float RemainingSeconds { get; set; }
        public float Multiplier { get; set; }

        public ActiveBoosterData()
        {
            RemainingSeconds = 0f;
            Multiplier = 1f;
        }

        public ActiveBoosterData(BoosterType type, float remainingSeconds, float multiplier)
        {
            Type = type;
            RemainingSeconds = remainingSeconds;
            Multiplier = multiplier;
        }
    }

    [System.Serializable]
    public class CustomizationProgressData
    {
        public List<string> OwnedItemIds { get; set; }
        public List<CustomizationEquippedItemData> EquippedItems { get; set; }

        public CustomizationProgressData()
        {
            OwnedItemIds = new List<string>();
            EquippedItems = new List<CustomizationEquippedItemData>();
        }
    }

    [System.Serializable]
    public class CustomizationEquippedItemData
    {
        public string GroupId { get; set; }
        public string ItemId { get; set; }

        public CustomizationEquippedItemData()
        {
            GroupId = string.Empty;
            ItemId = string.Empty;
        }

        public CustomizationEquippedItemData(string groupId, string itemId)
        {
            GroupId = groupId;
            ItemId = itemId;
        }
    }

    [System.Serializable]
    public class ToolProgressData
    {
        public List<string> OwnedToolIds { get; set; }

        public ToolProgressData()
        {
            OwnedToolIds = new List<string>();
        }
    }

    [System.Serializable]
    public class BuildingProgressData
    {
        public List<string> OwnedBlueprintIds { get; set; }
        public List<string> BuiltSiteIds { get; set; }
        public List<BuildingSiteProgressData> Sites { get; set; }

        public BuildingProgressData()
        {
            OwnedBlueprintIds = new List<string>();
            BuiltSiteIds = new List<string>();
            Sites = new List<BuildingSiteProgressData>();
        }
    }

    [System.Serializable]
    public class BuildingSiteProgressData
    {
        public string SiteId;
        public int RemainingWood;
        public int RemainingStone;
        public bool IsBuilt;

        public BuildingSiteProgressData()
        {
            SiteId = string.Empty;
        }

        public BuildingSiteProgressData(string siteId, int remainingWood, int remainingStone, bool isBuilt)
        {
            SiteId = siteId;
            RemainingWood = Mathf.Max(0, remainingWood);
            RemainingStone = Mathf.Max(0, remainingStone);
            IsBuilt = isBuilt;
        }
    }

    [System.Serializable]
    public class InventoryData
    {
        // Unique identifier for the inventory
        public string InventoryId { get; set; }

        // List of items in the inventory
        public List<Item> Items { get; set; }

        /// <summary>
        /// Initializes a new instance of the InventoryData class with specified values.
        /// </summary>
        /// <param name="inventoryId">The unique identifier for the inventory.</param>
        /// <param name="items">List of items contained in the inventory.</param>
        public InventoryData(string inventoryId, List<Item> items)
        {
            InventoryId = inventoryId;
            Items = items;
        }
    }

    [System.Serializable]
    public class SiloData
    {
        // Unique identifier for the silo
        public string SiloId { get; set; }

        // Current level of the silo
        public int SiloLevel { get; set; }

        // Levels of farmers associated with this silo
        public List<int> FarmerLevels { get; set; }

        /// <summary>
        /// Initializes a new instance of the SiloData class with specified values.
        /// </summary>
        /// <param name="siloId">The unique identifier for the silo.</param>
        /// <param name="siloLevel">The current level of the silo.</param>
        /// <param name="farmerLevels">List of levels for farmers associated with the silo.</param>
        public SiloData(string siloId, int siloLevel, List<int> farmerLevels)
        {
            SiloId = siloId;
            SiloLevel = siloLevel;
            FarmerLevels = farmerLevels;
        }
    }

    [System.Serializable]
    public class PurchaserData
    {
        // Location of the Purchaser.
        public int x { get; set; }
        public int y { get; set; }
        public int z { get; set; }
        public Vector3Int Position => new Vector3Int(x, y, z);

        // The current price to be deducted during the purchase.
        public int Price { get; set; }

        public PurchaserData(Vector3Int position, int price)
        {
            x = position.x;
            y = position.y;
            z = position.z;
            this.Price = price;
        }
    }
}
