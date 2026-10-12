using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class GameData
    {
        public const int CurrentSaveVersion = 8;

        public int SaveVersion = CurrentSaveVersion;
        public UserSettingsData Settings;
        // 0 = save predates control hints, 1 = first-play hint pending, 2 = shown.
        public int ControlHintsState;
        public int Coin;
        public int Diamonds;
        public CoreResourceWalletData CoreResources;
        public List<IslandUnlockData> IslandUnlocks;
        // Kept only to migrate saves created before stable island IDs.
        public List<bool> UnlockedIslands;
        public List<PurchaserData> Purchasers;
        public List<InventoryData> InventoryDatabase;
        public List<SiloData> SiloDatabase;
        public QuestProgressData QuestProgress;
        public DailyLoginProgressData DailyLoginProgress;
        public PlaytimeRewardProgressData PlaytimeRewardProgress;
        public DailyQuestProgressData DailyQuestProgress;
        public OrderBoardProgressData OrderBoardProgress;
        public List<string> DiscoveredItemIds;
        public ExperienceProgressData ExperienceProgress;
        public CustomizationProgressData CustomizationProgress;
        public ToolProgressData ToolProgress;
        public BuildingProgressData BuildingProgress;
        public PerkProgressData PerkProgress;
        public MonetizationProgressData MonetizationProgress;

        public GameData()
        {
            EnsureDefaults();
        }

        public GameData(int coin, List<bool> unlockedIslands)
        {
            Coin = coin;
            UnlockedIslands = unlockedIslands ?? new List<bool>();
            EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            if (SaveVersion < CurrentSaveVersion)
                SaveVersion = CurrentSaveVersion;

            if (Settings == null)
                Settings = new UserSettingsData();
            Settings.EnsureDefaults();

            if (UnlockedIslands == null)
                UnlockedIslands = new List<bool>();

            if (IslandUnlocks == null)
                IslandUnlocks = new List<IslandUnlockData>();

            if (CoreResources == null)
                CoreResources = new CoreResourceWalletData();
            CoreResources.EnsureDefaults();

            if (Purchasers == null)
                Purchasers = new List<PurchaserData>();

            if (InventoryDatabase == null)
                InventoryDatabase = new List<InventoryData>();

            if (SiloDatabase == null)
                SiloDatabase = new List<SiloData>();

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

            if (OrderBoardProgress == null)
                OrderBoardProgress = new OrderBoardProgressData();
            OrderBoardProgress.EnsureDefaults();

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

            if (PerkProgress == null)
                PerkProgress = new PerkProgressData();
            PerkProgress.EnsureDefaults();

            if (MonetizationProgress == null)
                MonetizationProgress = new MonetizationProgressData();
            MonetizationProgress.EnsureDefaults();
        }


    }

    [System.Serializable]
    public class UserSettingsData
    {
        public bool SfxEnabled = true;
        public bool MusicEnabled = true;
        public float SfxVolume = 0.8f;
        public float MusicVolume = 0.6f;
        // Empty means use the platform language on the first load.
        public string Language = string.Empty;
        // False means choose the preset from the GamePush device at each startup.
        public bool GraphicsChangedByPlayer;
        public GraphicsQualityPreset GraphicsQuality = GraphicsQualityPreset.High;
        public float RenderScale = 0.9f;
        public bool ShadowsEnabled = true;
        public bool VibrationEnabled = true;

        public void EnsureDefaults()
        {
            SfxVolume = float.IsNaN(SfxVolume) || float.IsInfinity(SfxVolume)
                ? 0.8f : Mathf.Clamp01(SfxVolume);
            MusicVolume = float.IsNaN(MusicVolume) || float.IsInfinity(MusicVolume)
                ? 0.6f : Mathf.Clamp01(MusicVolume);
            RenderScale = float.IsNaN(RenderScale) || float.IsInfinity(RenderScale)
                ? 0.9f : Mathf.Clamp(RenderScale, 0.5f, 1f);
            if (!System.Enum.IsDefined(typeof(GraphicsQualityPreset), GraphicsQuality))
                GraphicsQuality = GraphicsQualityPreset.High;
            if (Language == null) Language = string.Empty;
        }
    }

    [System.Serializable]
    public class IslandUnlockData
    {
        public string IslandId = string.Empty;
        public bool IsUnlocked;

        public IslandUnlockData()
        {
        }

        public IslandUnlockData(string islandId, bool isUnlocked)
        {
            IslandId = islandId ?? string.Empty;
            IsUnlocked = isUnlocked;
        }
    }

    [System.Serializable]
    public class MonetizationProgressData
    {
        // This stores the permanent entitlement granted by GamePush or by the
        // configured premium diamond fallback on platforms without payments.
        // A legacy per-house AutoSellEnabled flag must never unlock the IAP.
        public bool AutoSellUnlocked;

        public List<string> OwnedSpecialGoodsOfferIds = new List<string>();
        public int BonusBackpackSlots;
        public bool RareToolSetUnlocked;
        public bool SpeedPotionUnlocked;
        public bool PremiumToolSetUnlocked;
        public float SpecialGoodsMoveSpeedBonus;
        public float SpecialGoodsHarvestSpeedBonus;
        public List<PendingConsumablePurchaseData> PendingConsumablePurchases =
            new List<PendingConsumablePurchaseData>();

        public void EnsureDefaults()
        {
            if (OwnedSpecialGoodsOfferIds == null)
                OwnedSpecialGoodsOfferIds = new List<string>();

            if (PendingConsumablePurchases == null)
            {
                PendingConsumablePurchases =
                    new List<PendingConsumablePurchaseData>();
            }

            BonusBackpackSlots = Mathf.Max(0, BonusBackpackSlots);
            SpecialGoodsMoveSpeedBonus = SanitizeBonus(SpecialGoodsMoveSpeedBonus);
            SpecialGoodsHarvestSpeedBonus = SanitizeBonus(SpecialGoodsHarvestSpeedBonus);
        }

        private static float SanitizeBonus(float bonus)
        {
            return float.IsNaN(bonus) || float.IsInfinity(bonus)
                ? 0f
                : Mathf.Clamp01(bonus);
        }
    }

    [System.Serializable]
    public class PendingConsumablePurchaseData
    {
        public string ProductTag;
        public string OfferId;
        public bool RewardGranted;
        public long CreatedUtcTicks;
        // Fingerprint of available SDK fields; not a guaranteed transaction ID.
        public string ReceiptKey;

        public PendingConsumablePurchaseData()
        {
        }

        public PendingConsumablePurchaseData(
            string productTag,
            string offerId)
        {
            ProductTag = productTag ?? string.Empty;
            OfferId = offerId ?? string.Empty;
            CreatedUtcTicks = System.DateTime.UtcNow.Ticks;
        }
    }

    [System.Serializable]
    public class CoreResourceWalletData
    {
        public int Wood;
        public int Stone;
        public int Plank;
        public int Brick;
        public bool InventoryMigrationCompleted;

        public int GetAmount(string itemId)
        {
            switch (itemId)
            {
                case CoreResourceCatalog.Wood:
                    return Wood;
                case CoreResourceCatalog.Stone:
                    return Stone;
                case CoreResourceCatalog.Plank:
                    return Plank;
                case CoreResourceCatalog.Brick:
                    return Brick;
                default:
                    return 0;
            }
        }

        public bool SetAmount(string itemId, int amount)
        {
            int safeAmount = Mathf.Max(0, amount);

            switch (itemId)
            {
                case CoreResourceCatalog.Wood:
                    Wood = safeAmount;
                    return true;
                case CoreResourceCatalog.Stone:
                    Stone = safeAmount;
                    return true;
                case CoreResourceCatalog.Plank:
                    Plank = safeAmount;
                    return true;
                case CoreResourceCatalog.Brick:
                    Brick = safeAmount;
                    return true;
                default:
                    return false;
            }
        }

        public void EnsureDefaults()
        {
            Wood = Mathf.Max(0, Wood);
            Stone = Mathf.Max(0, Stone);
            Plank = Mathf.Max(0, Plank);
            Brick = Mathf.Max(0, Brick);
        }
    }

    [System.Serializable]
    public class OrderBoardProgressData
    {
        public List<OrderBoardOrderSaveData> ActiveOrders =
            new List<OrderBoardOrderSaveData>();
        public int PoolVersion;
        public long NextRefreshUtcTicks;

        public void EnsureDefaults()
        {
            if (ActiveOrders == null)
                ActiveOrders = new List<OrderBoardOrderSaveData>();

            PoolVersion = Mathf.Max(0, PoolVersion);

            if (NextRefreshUtcTicks < 0
                || NextRefreshUtcTicks > System.DateTime.MaxValue.Ticks)
                NextRefreshUtcTicks = 0;

            for (int i = ActiveOrders.Count - 1; i >= 0; i--)
            {
                OrderBoardOrderSaveData order = ActiveOrders[i];
                if (order == null || !order.IsValid)
                    ActiveOrders.RemoveAt(i);
            }
        }
    }

    [System.Serializable]
    public class OrderBoardOrderSaveData
    {
        public string ItemId = string.Empty;
        public int Amount;
        public int Reward;

        public bool IsValid => !string.IsNullOrWhiteSpace(ItemId)
            && Amount > 0
            && Reward > 0;

        public OrderBoardOrderSaveData()
        {
        }

        public OrderBoardOrderSaveData(string itemId, int amount, int reward)
        {
            ItemId = itemId ?? string.Empty;
            Amount = Mathf.Max(1, amount);
            Reward = Mathf.Max(1, reward);
        }
    }

    [System.Serializable]
    public class QuestProgressData
    {
        public int TutorialVersion;
        public bool TomatoesSold;
        public bool PlanksCollected;
        public bool HouseCropCollected;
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
        // True when today's full set has already been counted towards the completion reward.
        public bool CompletionRewardClaimed;
        public int CompletedSetsInCycle;
        public List<DailyQuestSaveData> ActiveQuests = new List<DailyQuestSaveData>();

        public void EnsureDefaults()
        {
            if (CurrentDate == null)
                CurrentDate = string.Empty;

            if (ActiveQuests == null)
                ActiveQuests = new List<DailyQuestSaveData>();

            CompletedSetsInCycle = Mathf.Max(0, CompletedSetsInCycle);
        }
    }

    [System.Serializable]
    public class DailyQuestSaveData
    {
        public string DefinitionId = string.Empty;
        public int TargetAmount;
        public int CurrentProgress;
        public bool RewardClaimed;
        public bool HasAssignedReward;
        public RewardType AssignedRewardType;
        public int AssignedRewardAmount;

        public DailyQuestSaveData()
        {
        }

        public DailyQuestSaveData(string definitionId, int targetAmount = 0)
        {
            DefinitionId = definitionId ?? string.Empty;
            TargetAmount = Mathf.Max(0, targetAmount);
        }

        public void AssignReward(RewardType type, int amount)
        {
            AssignedRewardType = type;
            AssignedRewardAmount = Mathf.Max(1, amount);
            HasAssignedReward = true;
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
        public List<PassiveResourceProgressData> PassiveResources =
            new List<PassiveResourceProgressData>();
        public List<TrapBuildingProgressData> TrapBuildings =
            new List<TrapBuildingProgressData>();
        public List<AnimalHabitatProgressData> AnimalHabitats = new List<AnimalHabitatProgressData>();
        public List<FarmWorkerHouseProgressData> WorkerHouses =
            new List<FarmWorkerHouseProgressData>();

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

            if (PassiveResources == null)
                PassiveResources = new List<PassiveResourceProgressData>();

            for (int i = 0; i < PassiveResources.Count; i++)
                PassiveResources[i]?.EnsureDefaults();

            if (TrapBuildings == null)
                TrapBuildings = new List<TrapBuildingProgressData>();

            for (int i = 0; i < TrapBuildings.Count; i++)
                TrapBuildings[i]?.EnsureDefaults();

            if (AnimalHabitats == null)
                AnimalHabitats = new List<AnimalHabitatProgressData>();

            for (int i = 0; i < AnimalHabitats.Count; i++)
                AnimalHabitats[i]?.EnsureDefaults();

            if (WorkerHouses == null)
                WorkerHouses = new List<FarmWorkerHouseProgressData>();

            for (int i = 0; i < WorkerHouses.Count; i++)
                WorkerHouses[i]?.EnsureDefaults();
        }
    }

    [System.Serializable]
    public class TrapBuildingProgressData
    {
        public string TrapId = string.Empty;
        public int RareChanceLevel = 1;
        public int ProductionTimeLevel = 1;
        public int SlotCapacityLevel = 1;
        public float ProductionProgressSeconds;
        public long LastUpdateUtcTicks;
        public List<string> SlotItemIds = new List<string>();

        public TrapBuildingProgressData()
        {
        }

        public TrapBuildingProgressData(
            string trapId,
            long lastUpdateUtcTicks)
        {
            TrapId = trapId ?? string.Empty;
            LastUpdateUtcTicks = System.Math.Max(
                0L,
                lastUpdateUtcTicks);
        }

        public int GetUpgradeLevel(TrapUpgradeType type)
        {
            switch (type)
            {
                case TrapUpgradeType.RareChance:
                    return Mathf.Max(1, RareChanceLevel);

                case TrapUpgradeType.ProductionTime:
                    return Mathf.Max(1, ProductionTimeLevel);

                case TrapUpgradeType.SlotCapacity:
                    return Mathf.Max(1, SlotCapacityLevel);

                default:
                    return 1;
            }
        }

        public void SetUpgradeLevel(
            TrapUpgradeType type,
            int level)
        {
            int safeLevel = Mathf.Max(1, level);
            switch (type)
            {
                case TrapUpgradeType.RareChance:
                    RareChanceLevel = safeLevel;
                    break;

                case TrapUpgradeType.ProductionTime:
                    ProductionTimeLevel = safeLevel;
                    break;

                case TrapUpgradeType.SlotCapacity:
                    SlotCapacityLevel = safeLevel;
                    break;
            }
        }

        public void CopyFrom(TrapBuildingProgressData source)
        {
            if (source == null)
                return;

            TrapId = source.TrapId;
            RareChanceLevel = source.RareChanceLevel;
            ProductionTimeLevel = source.ProductionTimeLevel;
            SlotCapacityLevel = source.SlotCapacityLevel;
            ProductionProgressSeconds =
                source.ProductionProgressSeconds;
            LastUpdateUtcTicks = source.LastUpdateUtcTicks;
            SlotItemIds = source.SlotItemIds != null
                ? new List<string>(source.SlotItemIds)
                : new List<string>();
        }

        public void EnsureDefaults()
        {
            if (TrapId == null)
                TrapId = string.Empty;

            RareChanceLevel = Mathf.Max(1, RareChanceLevel);
            ProductionTimeLevel = Mathf.Max(1, ProductionTimeLevel);
            SlotCapacityLevel = Mathf.Max(1, SlotCapacityLevel);
            ProductionProgressSeconds = Mathf.Max(
                0f,
                ProductionProgressSeconds);
            LastUpdateUtcTicks = System.Math.Max(
                0L,
                LastUpdateUtcTicks);

            if (SlotItemIds == null)
                SlotItemIds = new List<string>();

            for (int i = 0; i < SlotItemIds.Count; i++)
            {
                if (SlotItemIds[i] == null)
                    SlotItemIds[i] = string.Empty;
            }
        }
    }

    [System.Serializable]
    public class PassiveResourceProgressData
    {
        public string ProducerId = string.Empty;
        public long LastCollectionUtcTicks;

        public PassiveResourceProgressData()
        {
        }

        public PassiveResourceProgressData(
            string producerId,
            long lastCollectionUtcTicks)
        {
            ProducerId = producerId ?? string.Empty;
            LastCollectionUtcTicks = System.Math.Max(
                0L,
                lastCollectionUtcTicks);
        }

        public void EnsureDefaults()
        {
            if (ProducerId == null)
                ProducerId = string.Empty;

            LastCollectionUtcTicks = System.Math.Max(
                0L,
                LastCollectionUtcTicks);
        }
    }

    [System.Serializable]
    public class FarmWorkerHouseProgressData
    {
        public string HouseId = string.Empty;
        public int HouseLevel = 1;
        public int WorkerLevel;
        public int StoredAmount;
        public int CarriedAmount;
        public bool AutoSellEnabled;

        public FarmWorkerHouseProgressData()
        {
        }

        public FarmWorkerHouseProgressData(string houseId)
        {
            HouseId = houseId ?? string.Empty;
        }

        public void EnsureDefaults()
        {
            if (HouseId == null)
                HouseId = string.Empty;

            HouseLevel = Mathf.Max(1, HouseLevel);
            WorkerLevel = Mathf.Max(0, WorkerLevel);
            StoredAmount = Mathf.Max(0, StoredAmount);
            CarriedAmount = Mathf.Max(0, CarriedAmount);
        }
    }

    [System.Serializable]
    public class AnimalHabitatProgressData
    {
        public string HabitatId = string.Empty;
        public int Level = 1;
        public List<AnimalSpeciesProgressData> Animals =
            new List<AnimalSpeciesProgressData>();

        public AnimalHabitatProgressData()
        {
        }

        public AnimalHabitatProgressData(string habitatId)
        {
            HabitatId = habitatId ?? string.Empty;
            Level = 1;
        }

        public void EnsureDefaults()
        {
            if (HabitatId == null)
                HabitatId = string.Empty;

            Level = Mathf.Max(1, Level);

            if (Animals == null)
                Animals = new List<AnimalSpeciesProgressData>();

            for (int i = 0; i < Animals.Count; i++)
                Animals[i]?.EnsureDefaults();
        }

        public AnimalSpeciesProgressData GetOrCreateAnimal(string speciesId)
        {
            EnsureDefaults();

            for (int i = 0; i < Animals.Count; i++)
            {
                AnimalSpeciesProgressData animal = Animals[i];
                if (animal != null && animal.SpeciesId == speciesId)
                    return animal;
            }

            var created = new AnimalSpeciesProgressData(speciesId);
            Animals.Add(created);
            return created;
        }
    }

    [System.Serializable]
    public class AnimalSpeciesProgressData
    {
        public string SpeciesId = string.Empty;
        public bool Owned;
        public int Level = 1;

        public AnimalSpeciesProgressData()
        {
        }

        public AnimalSpeciesProgressData(string speciesId)
        {
            SpeciesId = speciesId ?? string.Empty;
            Level = 1;
        }

        public void EnsureDefaults()
        {
            if (SpeciesId == null)
                SpeciesId = string.Empty;

            Level = Mathf.Max(1, Level);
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
    public class KitchenCookingSlotProgressData
    {
        public string RecipeId = string.Empty;
        public long StartedUtcTicks;
        public long FinishUtcTicks;
        public int CollectionBonusState;
        public int RemainingOutputAmount;
        public bool CollectionExperienceGranted;

        public bool IsOccupied =>
            !string.IsNullOrWhiteSpace(RecipeId);

        public void Clear()
        {
            RecipeId = string.Empty;
            StartedUtcTicks = 0L;
            FinishUtcTicks = 0L;
            CollectionBonusState = 0;
            RemainingOutputAmount = 0;
            CollectionExperienceGranted = false;
        }

        public void EnsureDefaults()
        {
            if (RecipeId == null)
                RecipeId = string.Empty;

            StartedUtcTicks = System.Math.Max(0L, StartedUtcTicks);
            FinishUtcTicks = System.Math.Max(0L, FinishUtcTicks);
            CollectionBonusState = Mathf.Clamp(CollectionBonusState, 0, 2);
            RemainingOutputAmount = Mathf.Max(0, RemainingOutputAmount);

            if (!IsOccupied)
                Clear();
        }
    }

    [System.Serializable]
    public class ProductionBuildingProgressData
    {
        public string ProductionId = string.Empty;
        public int QueuedBatches;
        public int CompletedBatches;
        public int CollectedOutputAmount;
        public int RewardedCompletedBatches;
        public int PendingBonusOutputAmount;
        public int AwardedProductionExperience;
        public bool HasActiveBatch;
        public float CurrentBatchRemainingSeconds;
        public string ActiveRecipeId = string.Empty;
        public string CompletedRecipeId = string.Empty;
        public int ProductionLevel = 1;
        public int KitchenLevel = 1;
        public List<KitchenCookingSlotProgressData> KitchenSlots =
            new List<KitchenCookingSlotProgressData>();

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
            CollectedOutputAmount = Mathf.Max(0, CollectedOutputAmount);
            RewardedCompletedBatches = Mathf.Clamp(
                RewardedCompletedBatches,
                0,
                CompletedBatches);
            PendingBonusOutputAmount = Mathf.Max(
                0,
                PendingBonusOutputAmount);
            AwardedProductionExperience = Mathf.Max(
                0,
                AwardedProductionExperience);

            if (CompletedBatches == 0)
            {
                CollectedOutputAmount = 0;
                RewardedCompletedBatches = 0;
                AwardedProductionExperience = 0;
            }
            CurrentBatchRemainingSeconds = Mathf.Max(0f, CurrentBatchRemainingSeconds);
            ProductionLevel = Mathf.Max(1, ProductionLevel);
            KitchenLevel = Mathf.Max(1, KitchenLevel);

            if (KitchenSlots == null)
            {
                KitchenSlots =
                    new List<KitchenCookingSlotProgressData>();
            }

            for (int i = 0; i < KitchenSlots.Count; i++)
                KitchenSlots[i]?.EnsureDefaults();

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
