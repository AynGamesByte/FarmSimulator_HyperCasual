using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class QuestManager : MonoBehaviour
    {
        public static QuestManager Instance { get; private set; }

        private const int Plant = 0;
        private const int Water = 1;
        private const int Harvest = 2;
        private const int Sell = 3;
        private const int FirstIsland = 4;
        private const int SecondIsland = 5;
        private const int HouseWood = 6;
        private const int HouseStone = 7;
        private const int HouseCoins = 8;
        private const int BuildHouse = 9;
        private const int WorkerCoins = 10;
        private const int HireWorker = 11;
        private const int SawmillIsland = 12;
        private const int BuildSawmill = 13;
        private const int SawmillWood = 14;
        private const int MakePlanks = 15;
        private const int WaitPlanks = 16;
        private const int CollectPlanks = 17;
        private const int CollectHouseCrop = 18;
        private const string FirstHouseId = "worker_house_island_3";
        private const string SawmillId = "sawmill_01";

        [SerializeField] private QuestHUD questHUD;
        [SerializeField] private TutorialArrowGuide arrowGuidePrefab;
        [SerializeField] private bool useDynamicProgression;
        [SerializeField, Min(1)] private int maxUnlockQuestTarget = 5;
        [SerializeField, Min(0)] private int baseDynamicReward = 50;
        [SerializeField, Min(1f)] private float dynamicRewardMultiplier = 1.25f;
        [SerializeField] private List<QuestStep> quests = new List<QuestStep>();

        private int currentQuestIndex;
        private int currentProgress;
        private int nextUnlockQuestTarget = 1;
        private int completedQuestCount;
        private bool initialized;
        private IslandManager saveEventSource;
        private QuestStep activeDynamicQuest;
        private readonly Queue<QuestStep> pendingContentQuests = new Queue<QuestStep>();
        private readonly HashSet<string> completedQuestIds = new HashSet<string>();
        private readonly HashSet<string> pendingQuestIds = new HashSet<string>();
        private Farm startingFarm;
        private FarmWorkerHouse firstHouse;
        private ProductionBuilding sawmill;
        private PlayerController player;
        private BuildingData houseBuildingData;
        private float tutorialCheckTimer;
        private float nextReferenceSearchTime;
        private bool startingFieldRestored;
        private bool tomatoesSold;
        private bool planksCollected;
        private bool houseCropCollected;
        private bool evaluatingTutorial;
        private TutorialArrowGuide arrowGuide;
        private int lastArrowQuestIndex = -1;
        private float nextArrowSearchTime;

        private bool IsTutorialStep(int step) => initialized && !useDynamicProgression
            && currentQuestIndex == step;
        public bool IsSellingTomatoes => IsTutorialStep(Sell);
        public bool IsHiringWorker => IsTutorialStep(HireWorker);
        public bool IsMakingPlanks => IsTutorialStep(MakePlanks);
        public bool IsCollectingPlanks => IsTutorialStep(CollectPlanks);
        public bool IsCollectingHouseCrop => IsTutorialStep(CollectHouseCrop);
        public bool IsCollectingHouseCropAt(FarmWorkerHouse house) =>
            IsCollectingHouseCrop && house != null && house.HouseId == FirstHouseId;
        public void RefreshTutorialState() => EvaluateTutorial();

        private QuestStep CurrentQuest =>
            useDynamicProgression ? activeDynamicQuest :
            currentQuestIndex >= 0 && currentQuestIndex < quests.Count ? quests[currentQuestIndex] : null;

        private void Reset()
        {
            quests = CreateTutorialQuests();
        }

        public static List<QuestStep> CreateTutorialQuests()
        {
            return new List<QuestStep>
            {
                new QuestStep(QuestType.PlantCrop, "Plant tomatoes", 1, 50, id: "tutorial_plant_tomatoes"),
                new QuestStep(QuestType.WaterCrop, "Water tomatoes", 1, 50, id: "tutorial_water_tomatoes"),
                new QuestStep(QuestType.HarvestCrop, "Collect tomatoes", 1, 100, "Tomato", "tutorial_collect_tomatoes"),
                new QuestStep(QuestType.SellItem, "Sell tomatoes", 1, 100, "Tomato", "tutorial_sell_tomatoes"),
                new QuestStep(QuestType.UnlockIsland, "Unlock a new island", 1, 100, id: "tutorial_unlock_island"),
                new QuestStep(QuestType.UnlockIsland, "Unlock a new island", 1, 0, id: "tutorial_unlock_second_island"),
                new QuestStep(QuestType.CollectItem, "Gather wood", 1, 0, "Wood", "tutorial_gather_wood"),
                new QuestStep(QuestType.CollectItem, "Mine stone", 1, 0, "Stone", "tutorial_mine_stone"),
                new QuestStep(QuestType.EarnCoins, "Save coins for the farmer house", 1, 0, id: "tutorial_house_coins"),
                new QuestStep(QuestType.BuildBuilding, "Build the farmer house", 1, 200, FirstHouseId, "tutorial_build_house"),
                new QuestStep(QuestType.EarnCoins, "Save coins to hire a worker", 1, 0, id: "tutorial_worker_coins"),
                new QuestStep(QuestType.HireFarmer, "Hire a worker", 1, 200, FirstHouseId, "tutorial_hire_worker"),
                new QuestStep(QuestType.UnlockIsland, "Unlock the sawmill island", 1, 100, id: "tutorial_unlock_sawmill_island"),
                new QuestStep(QuestType.BuildBuilding, "Build the sawmill", 1, 200, SawmillId, "tutorial_build_sawmill"),
                new QuestStep(QuestType.CollectItem, "Gather five wood", 5, 0, "Wood", "tutorial_sawmill_wood"),
                new QuestStep(QuestType.QueueProduction, "Produce planks", 1, 100, "sawmill_01_production", "tutorial_queue_sawmill"),
                new QuestStep(QuestType.WaitProduction, "Wait for planks to finish", 1, 0, "sawmill_01_production", "tutorial_wait_planks"),
                new QuestStep(QuestType.ProduceItem, "Collect the finished planks", 1, 250, "Plank", "tutorial_produce_planks"),
                new QuestStep(QuestType.CollectHouseCrop, "Collect the harvest from the farmer house", 1, 0, FirstHouseId, "tutorial_collect_house_crop")
            };
        }

        private void OnEnable()
        {
            QuestEvents.OnProgress += HandleProgress;
            QuestEvents.OnPlayerItemProgress += HandlePlayerItemProgress;
            QuestEvents.OnContentUnlocked += HandleContentUnlocked;
            LocalizationManager.LanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            QuestEvents.OnProgress -= HandleProgress;
            QuestEvents.OnPlayerItemProgress -= HandlePlayerItemProgress;
            QuestEvents.OnContentUnlocked -= HandleContentUnlocked;
            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
        }

        private System.Collections.IEnumerator Start()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            Instance = this;
            saveEventSource = IslandManager.Instance;
            QuestProgressData progressData = saveEventSource.LoadQuestProgressData();
            currentQuestIndex = progressData.CurrentQuestIndex;
            currentProgress = progressData.CurrentProgress;
            tomatoesSold = progressData.TomatoesSold;
            planksCollected = progressData.PlanksCollected;
            houseCropCollected = progressData.HouseCropCollected;
            if (currentQuestIndex == Sell && currentProgress > 0)
                tomatoesSold = true;
            if (!useDynamicProgression && progressData.TutorialVersion == 0)
            {
                if (currentQuestIndex >= 10)
                    currentQuestIndex = quests.Count;
                else if (currentQuestIndex >= 5)
                    currentQuestIndex = SecondIsland;
                progressData.TutorialVersion = 2;
            }
            else if (!useDynamicProgression && progressData.TutorialVersion == 1)
            {
                if (currentQuestIndex >= 17)
                    currentQuestIndex = CollectHouseCrop;
                else if (currentQuestIndex >= 16)
                    currentQuestIndex++;
                progressData.TutorialVersion = 2;
            }
            completedQuestCount = Mathf.Max(0, progressData.CompletedQuestCount);
            nextUnlockQuestTarget = Mathf.Clamp(
                progressData.NextUnlockQuestTarget <= 0 ? 1 : progressData.NextUnlockQuestTarget,
                1,
                maxUnlockQuestTarget
            );

            completedQuestIds.Clear();
            if (progressData.CompletedQuestIds != null)
            {
                foreach (string questId in progressData.CompletedQuestIds)
                    completedQuestIds.Add(questId);
            }

            if (useDynamicProgression)
                activeDynamicQuest = progressData.ActiveQuest ?? CreateUnlockQuest();

            saveEventSource.OnSaveGame += SaveProgress;

            if (!useDynamicProgression)
                CacheTutorialReferences();

            initialized = true;

            if (useDynamicProgression &&
                activeDynamicQuest != null &&
                activeDynamicQuest.Type == QuestType.UnlockIsland &&
                currentProgress == 0 &&
                pendingContentQuests.Count > 0)
            {
                SelectNextDynamicQuest();
            }

            if (useDynamicProgression)
                CompletePersistentQuestIfAlreadyDone();
            else
                EvaluateTutorial();
            RefreshNormalGameplayState();
            RefreshHUD();
        }

        private void Update()
        {
            if (!initialized || useDynamicProgression || currentQuestIndex >= quests.Count)
                return;

            tutorialCheckTimer -= Time.unscaledDeltaTime;
            if (tutorialCheckTimer > 0f) return;
            tutorialCheckTimer = 0.25f;
            EvaluateTutorial();
        }

        private void OnDestroy()
        {
            if (arrowGuide != null)
                Destroy(arrowGuide.gameObject);

            if (saveEventSource != null)
                saveEventSource.OnSaveGame -= SaveProgress;

            if (Instance == this)
            {
                TutorialOverlay.HideCurrent();
                Instance = null;
            }

            GamePushService.Instance?.SetNormalGameplayStarted(false);
        }

        private void HandleProgress(QuestType type, int amount)
        {
            if (!initialized) return;

            if (!useDynamicProgression)
            {
                EvaluateTutorial();
                return;
            }

            QuestStep quest = CurrentQuest;
            if (quest == null || !quest.Matches(type)) return;

            currentProgress += amount;

            if (currentProgress >= quest.TargetAmount)
                CompleteQuest();
            else
                RefreshHUD();
        }

        private void HandlePlayerItemProgress(QuestType type, string itemId, int amount)
        {
            if (!initialized) return;

            if (!useDynamicProgression)
            {
                if (type == QuestType.ProduceItem && itemId == "Plank")
                    planksCollected = true;
                else if (type == QuestType.CollectHouseCrop && itemId == FirstHouseId)
                    houseCropCollected = true;
                if (type == QuestType.SellItem && itemId == "Tomato")
                {
                    tomatoesSold = true;
                    if (currentQuestIndex == Sell)
                    {
                        CompleteQuest();
                        EvaluateTutorial();
                    }
                    else
                        EvaluateTutorial();
                }
                else
                    EvaluateTutorial();
                return;
            }

            QuestStep quest = CurrentQuest;
            if (quest == null || !quest.Matches(type, itemId)) return;

            currentProgress += amount;

            if (currentProgress >= quest.TargetAmount)
                CompleteQuest();
            else
                RefreshHUD();
        }

        private void HandleContentUnlocked(QuestStep questStep)
        {
            if (!useDynamicProgression) return;
            if (questStep == null || IsQuestKnown(questStep.Id)) return;

            if (useDynamicProgression &&
                initialized &&
                activeDynamicQuest != null &&
                activeDynamicQuest.Type == QuestType.UnlockIsland &&
                currentProgress == 0)
            {
                activeDynamicQuest = questStep;
                RefreshHUD();
                return;
            }

            if (pendingQuestIds.Add(questStep.Id))
                pendingContentQuests.Enqueue(questStep);
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (!initialized) return;
            RefreshHUD();
        }

        private void CompleteQuest()
        {
            QuestStep quest = CurrentQuest;
            if (quest == null) return;
            completedQuestIds.Add(quest.Id);

            int rewardCoins = GetCurrentReward(quest);
            if (rewardCoins > 0)
            {
                RewardData reward = new RewardData(RewardType.Coins, rewardCoins);
                RectTransform rewardSource = questHUD != null ? questHUD.RewardFlySource : null;

                if (rewardSource != null)
                    RewardPresentationManager.GrantAndPresentFrom(reward, rewardSource);
                else
                    RewardPresentationManager.GrantAndPresent(reward);
            }

            completedQuestCount++;
            currentProgress = 0;

            if (useDynamicProgression)
            {
                if (quest.Type == QuestType.UnlockIsland)
                    nextUnlockQuestTarget = Mathf.Min(nextUnlockQuestTarget + 1, maxUnlockQuestTarget);

                SelectNextDynamicQuest();
            }
            else
            {
                currentQuestIndex++;
                TutorialOverlay.HideCurrent();
                saveEventSource?.RequestSaveCheckpoint();
                if (currentQuestIndex >= quests.Count)
                {
                    saveEventSource?.SaveGameNow();
                    UIManager.Instance?.ShowMessage(LocalizationManager.Tr(
                        "quest.tutorial.complete", "Tutorial complete"));
                }
            }

            RefreshNormalGameplayState();
            RefreshHUD();
            if (useDynamicProgression)
                CompletePersistentQuestIfAlreadyDone();
        }

        private void RefreshNormalGameplayState()
        {
            bool tutorialComplete = useDynamicProgression
                || quests == null
                || currentQuestIndex >= quests.Count;
            GamePushService.Instance?.SetNormalGameplayStarted(
                tutorialComplete);
        }

        private void CompletePersistentQuestIfAlreadyDone()
        {
            QuestStep quest = CurrentQuest;
            if (quest == null || quest.Type != QuestType.BuildBuilding)
                return;

            if (BuildingManager.Instance == null ||
                !BuildingManager.Instance.IsSiteBuilt(quest.ItemId))
            {
                return;
            }

            currentProgress = quest.TargetAmount;
            CompleteQuest();
        }

        private void CacheTutorialReferences()
        {
            if (Time.unscaledTime < nextReferenceSearchTime)
                return;
            nextReferenceSearchTime = Time.unscaledTime + 1f;

            if (player == null)
                player = FindFirstObjectByType<PlayerController>();

            if (houseBuildingData == null)
                houseBuildingData = Resources.Load<BuildingData>("Buildings/WorkerHouse");

            if (firstHouse == null)
            {
                FarmWorkerHouse[] houses = FindObjectsByType<FarmWorkerHouse>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < houses.Length; i++)
                {
                    if (houses[i].HouseId != FirstHouseId) continue;
                    firstHouse = houses[i];
                    break;
                }
            }

            if (sawmill == null)
            {
                ProductionBuilding[] buildings = FindObjectsByType<ProductionBuilding>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < buildings.Length; i++)
                {
                    if (buildings[i].ProductionId != "sawmill_01_production") continue;
                    sawmill = buildings[i];
                    break;
                }
            }

            if (startingFarm == null)
            {
                Farm[] farms = FindObjectsByType<Farm>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
                float nearestDistance = float.MaxValue;
                for (int i = 0; i < farms.Length; i++)
                {
                    Farm farm = farms[i];
                    Island island = farm.GetComponentInParent<Island>(true);
                    if (farm.CropData == null || farm.CropData.ItemId != "Tomato"
                        || island == null || !saveEventSource.WasInitiallyUnlocked(island))
                        continue;

                    float distance = farm.transform.position.sqrMagnitude;
                    if (distance >= nearestDistance) continue;
                    nearestDistance = distance;
                    startingFarm = farm;
                }
            }
        }

        private int GetHouseCoinCost()
        {
            if (houseBuildingData == null || houseBuildingData.BuildCosts == null)
                return 0;

            for (int i = 0; i < houseBuildingData.BuildCosts.Count; i++)
            {
                BuildingCost cost = houseBuildingData.BuildCosts[i];
                if (cost == null || cost.Type != BuildingCostType.Coins) continue;
                return cost.Amount;
            }
            return 0;
        }

        private BuildingCost GetHouseResourceCost(int index)
        {
            if (houseBuildingData == null || houseBuildingData.BuildCosts == null)
                return null;
            for (int i = 0; i < houseBuildingData.BuildCosts.Count; i++)
            {
                BuildingCost cost = houseBuildingData.BuildCosts[i];
                if (cost == null || cost.Type != BuildingCostType.Item || !cost.IsValid)
                    continue;
                if (index-- == 0)
                    return cost;
            }
            return null;
        }

        private int GetTutorialTarget()
        {
            switch (currentQuestIndex)
            {
                case Plant:
                case Water:
                case Harvest:
                    return startingFarm != null ? Mathf.Max(1, startingFarm.SoilCount) : 1;
                case SecondIsland:
                    return 2;
                case HouseWood:
                    return Mathf.Max(1, GetHouseResourceCost(0)?.Amount ?? 0);
                case HouseStone:
                    return Mathf.Max(1, GetHouseResourceCost(1)?.Amount ?? 0);
                case HouseCoins:
                    return Mathf.Max(1, GetHouseCoinCost());
                case WorkerCoins:
                    return firstHouse != null ? Mathf.Max(1, firstHouse.HirePrice) : 1;
                case SawmillWood:
                    return 5;
                default:
                    return 1;
            }
        }

        private int GetMissingHouseStep()
        {
            if (houseBuildingData == null || player == null || player.Inventory == null)
                return -1;

            int missing = -1;
            foreach (BuildingCost cost in houseBuildingData.BuildCosts)
            {
                if (cost == null || cost.HasEnough(player.Inventory)) continue;
                if (cost.Type == BuildingCostType.Coins)
                    missing = missing < 0 ? HouseCoins : Mathf.Min(missing, HouseCoins);
                else if (cost == GetHouseResourceCost(0))
                    return HouseWood;
                else if (cost == GetHouseResourceCost(1))
                    missing = missing < 0 ? HouseStone : Mathf.Min(missing, HouseStone);
            }
            return missing;
        }

        private void EvaluateTutorial()
        {
            if (!initialized || useDynamicProgression || evaluatingTutorial ||
                currentQuestIndex >= quests.Count) return;

            evaluatingTutorial = true;
            try
            {
                CacheTutorialReferences();
                if (!startingFieldRestored && currentQuestIndex <= Harvest)
                {
                    if (startingFarm == null || !startingFarm.IsReady)
                        return;
                    if (startingFarm.CountPlantedSoils() == 0)
                        startingFarm.RestoreTutorialField(
                            currentQuestIndex == Plant ? QuestType.PlantCrop :
                            currentQuestIndex == Water ? QuestType.WaterCrop : QuestType.HarvestCrop,
                            currentProgress);
                    startingFieldRestored = true;
                }
                for (int transitions = 0; transitions < quests.Count; transitions++)
                {
                    int progress = 0;
                    bool complete = false;
                    int target = GetTutorialTarget();
                    int unlocked = saveEventSource.UnlockedIslandCount
                        - saveEventSource.InitiallyUnlockedIslandCount;
                    Inventory inventory = player != null ? player.Inventory : null;

                    if (currentQuestIndex >= HouseStone && currentQuestIndex <= BuildHouse &&
                        BuildingManager.Instance != null &&
                        !BuildingManager.Instance.IsSiteBuilt(FirstHouseId))
                    {
                        int missingStep = GetMissingHouseStep();
                        if (missingStep >= 0 && missingStep < currentQuestIndex)
                        {
                            currentQuestIndex = missingStep;
                            currentProgress = 0;
                            TutorialOverlay.HideCurrent();
                            continue;
                        }
                    }

                    switch (currentQuestIndex)
                    {
                        case Plant:
                            if (startingFarm == null) break;
                            progress = startingFarm.CountPlantedSoils();
                            complete = progress >= target;
                            break;
                        case Water:
                            if (startingFarm == null) break;
                            progress = startingFarm.CountWateredSoils();
                            complete = progress >= target;
                            break;
                        case Harvest:
                            if (startingFarm == null) break;
                            progress = target - startingFarm.CountPlantedSoils();
                            complete = progress >= target;
                            break;
                        case Sell:
                            progress = tomatoesSold ? 1 : 0;
                            complete = tomatoesSold || completedQuestIds.Contains(quests[Sell].Id);
                            break;
                        case FirstIsland:
                        case SecondIsland:
                            progress = Mathf.Max(0, unlocked);
                            complete = progress >= target;
                            break;
                        case HouseWood:
                        case HouseStone:
                        case HouseCoins:
                            if (BuildingManager.Instance != null &&
                                BuildingManager.Instance.IsSiteBuilt(FirstHouseId))
                            {
                                complete = true;
                                break;
                            }
                            if (houseBuildingData == null || inventory == null) break;
                            if (currentQuestIndex == HouseCoins)
                            {
                                if (GetHouseCoinCost() == 0)
                                {
                                    complete = true;
                                    break;
                                }
                                progress = saveEventSource.Coin;
                            }
                            else
                            {
                                BuildingCost resourceCost = GetHouseResourceCost(
                                    currentQuestIndex == HouseWood ? 0 : 1);
                                if (resourceCost == null)
                                {
                                    complete = true;
                                    break;
                                }
                                progress = inventory.CountItem(resourceCost.Item.ItemId);
                            }
                            complete = progress >= target;
                            break;
                        case BuildHouse:
                            complete = BuildingManager.Instance != null &&
                                BuildingManager.Instance.IsSiteBuilt(FirstHouseId);
                            break;
                        case WorkerCoins:
                            if (firstHouse == null) break;
                            if (firstHouse.HasHiredWorker())
                                complete = true;
                            else
                            {
                                progress = saveEventSource.Coin;
                                complete = firstHouse.HirePrice <= 0 || progress >= target;
                            }
                            break;
                        case HireWorker:
                            if (firstHouse == null) break;
                            complete = firstHouse.HasHiredWorker();
                            if (!complete && saveEventSource.Coin < firstHouse.HirePrice)
                            {
                                currentQuestIndex = WorkerCoins;
                                currentProgress = 0;
                                TutorialOverlay.HideCurrent();
                                continue;
                            }
                            break;
                        case SawmillIsland:
                            if (sawmill == null) break;
                            Island island = sawmill.GetComponentInParent<Island>(true);
                            complete = island != null && island.IsUnlocked;
                            break;
                        case BuildSawmill:
                            complete = BuildingManager.Instance != null &&
                                BuildingManager.Instance.IsSiteBuilt(SawmillId);
                            break;
                        case SawmillWood:
                            if (inventory == null || sawmill == null) break;
                            sawmill.EnsureProgressLoaded();
                            progress = inventory.CountItem("Wood");
                            complete = progress >= target || sawmill.LoadedBatchCount > 0 ||
                                sawmill.CompletedBatches > 0 || planksCollected;
                            break;
                        case MakePlanks:
                            if (sawmill == null || inventory == null) break;
                            sawmill.EnsureProgressLoaded();
                            progress = sawmill.LoadedBatchCount > 0 ? 1 : 0;
                            complete = progress > 0 || sawmill.CompletedBatches > 0 || planksCollected;
                            if (!complete && progress == 0 && inventory.CountItem("Wood") < 5)
                            {
                                currentQuestIndex = SawmillWood;
                                currentProgress = 0;
                                TutorialOverlay.HideCurrent();
                                continue;
                            }
                            break;
                        case WaitPlanks:
                            if (sawmill == null) break;
                            sawmill.EnsureProgressLoaded();
                            complete = sawmill.CompletedBatches > 0 || planksCollected;
                            break;
                        case CollectPlanks:
                            complete = planksCollected;
                            break;
                        case CollectHouseCrop:
                            complete = houseCropCollected;
                            break;
                    }

                    if (complete)
                    {
                        CompleteQuest();
                        if (currentQuestIndex >= quests.Count) break;
                        continue;
                    }

                    if (currentProgress != progress)
                    {
                        currentProgress = progress;
                        RefreshHUD();
                    }
                    break;
                }
            }
            finally
            {
                evaluatingTutorial = false;
                RefreshTutorialArrow();
            }
        }

        private void RefreshTutorialArrow()
        {
            if (currentQuestIndex >= quests.Count)
            {
                if (arrowGuide != null)
                    arrowGuide.ClearTarget();
                arrowGuide = null;
                return;
            }

            if (arrowGuidePrefab == null || player == null)
                return;

            if (lastArrowQuestIndex == currentQuestIndex &&
                Time.unscaledTime < nextArrowSearchTime)
                return;

            lastArrowQuestIndex = currentQuestIndex;
            nextArrowSearchTime = Time.unscaledTime + 1f;
            Transform target = FindTutorialArrowTarget();
            if (target == null)
            {
                if (arrowGuide != null)
                    arrowGuide.ClearTarget();
                return;
            }

            if (arrowGuide == null)
            {
                arrowGuide = Instantiate(arrowGuidePrefab);
                arrowGuide.name = "TutorialArrowGuide";
            }
            arrowGuide.SetPlayer(player.transform);
            arrowGuide.SetTarget(target);
        }

        private Transform FindTutorialArrowTarget()
        {
            switch (currentQuestIndex)
            {
                case Plant:
                case Water:
                case Harvest:
                    return startingFarm != null ? startingFarm.transform : null;
                case Sell:
                case HouseCoins:
                case WorkerCoins:
                    return FindNearestStall();
                case FirstIsland:
                case SecondIsland:
                    return FindNearestPurchaser(null);
                case SawmillIsland:
                    return sawmill != null
                        ? FindNearestPurchaser(sawmill.GetComponentInParent<Island>(true))
                        : null;
                case HouseWood:
                case HouseStone:
                    BuildingCost cost = GetHouseResourceCost(
                        currentQuestIndex == HouseWood ? 0 : 1);
                    return cost != null ? FindNearestResource(cost.Item.ItemId) : null;
                case SawmillWood:
                    return FindNearestResource("Wood");
                case BuildHouse:
                    return FindBuildSite(FirstHouseId);
                case BuildSawmill:
                    return FindBuildSite(SawmillId);
                case HireWorker:
                case CollectHouseCrop:
                    return firstHouse != null && firstHouse.gameObject.activeInHierarchy
                        ? firstHouse.transform : null;
                case MakePlanks:
                case CollectPlanks:
                    return sawmill != null && sawmill.gameObject.activeInHierarchy
                        ? sawmill.transform : null;
                default:
                    return null;
            }
        }

        private Transform FindNearestStall()
        {
            Stall[] stalls = FindObjectsByType<Stall>(FindObjectsSortMode.None);
            Transform closest = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < stalls.Length; i++)
            {
                float distance = (stalls[i].transform.position - player.transform.position).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                closest = stalls[i].transform;
            }
            return closest;
        }

        private Transform FindNearestPurchaser(Island targetIsland)
        {
            Purchaser[] purchasers = FindObjectsByType<Purchaser>(FindObjectsSortMode.None);
            Transform closest = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < purchasers.Length; i++)
            {
                if (targetIsland != null && purchasers[i].TargetIsland != targetIsland)
                    continue;
                float distance = (purchasers[i].transform.position - player.transform.position).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                closest = purchasers[i].transform;
            }
            return closest;
        }

        private Transform FindNearestResource(string itemId)
        {
            ResourceNode[] nodes = FindObjectsByType<ResourceNode>(FindObjectsSortMode.None);
            Transform closest = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < nodes.Length; i++)
            {
                ResourceNode node = nodes[i];
                if (node.IsDepleted || node.ResourceItem == null ||
                    node.ResourceItem.ItemId != itemId)
                    continue;
                float distance = (node.transform.position - player.transform.position).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                closest = node.transform;
            }
            return closest;
        }

        private static Transform FindBuildSite(string siteId)
        {
            BuildSite[] sites = FindObjectsByType<BuildSite>(FindObjectsSortMode.None);
            for (int i = 0; i < sites.Length; i++)
            {
                if (sites[i].SiteId == siteId)
                    return sites[i].transform;
            }
            return null;
        }

        private void SelectNextDynamicQuest()
        {
            while (pendingContentQuests.Count > 0)
            {
                QuestStep nextQuest = pendingContentQuests.Dequeue();
                pendingQuestIds.Remove(nextQuest.Id);

                if (!IsQuestKnown(nextQuest.Id))
                {
                    activeDynamicQuest = nextQuest;
                    return;
                }
            }

            activeDynamicQuest = CreateUnlockQuest();
        }

        private QuestStep CreateUnlockQuest()
        {
            return QuestStep.CreateUnlockIslands(nextUnlockQuestTarget, 0);
        }

        private bool IsQuestKnown(string questId)
        {
            if (completedQuestIds.Contains(questId)) return true;
            if (pendingQuestIds.Contains(questId)) return true;
            return activeDynamicQuest != null && activeDynamicQuest.Id == questId;
        }

        private void RefreshHUD()
        {
            QuestStep quest = CurrentQuest;

            if (quest == null)
            {
                questHUD?.Hide();
                return;
            }

            questHUD?.Show(GetDisplayQuest(quest), currentProgress, !useDynamicProgression);
        }

        private QuestStep GetDisplayQuest(QuestStep quest)
        {
            if (!useDynamicProgression)
            {
                QuestStep display = quest.WithTargetAmount(GetTutorialTarget());
                if (currentQuestIndex == HouseWood || currentQuestIndex == HouseStone)
                {
                    BuildingCost cost = GetHouseResourceCost(
                        currentQuestIndex == HouseWood ? 0 : 1);
                    string expected = currentQuestIndex == HouseWood ? "Wood" : "Stone";
                    if (cost != null)
                    {
                        if (cost.Item.ItemId != expected)
                            display = display.WithResourceItem(cost.Item.ItemId)
                                .WithDisplayTitle(LocalizationManager.TrFormat(
                                    "quest.tutorial.collect_resource_amount",
                                    GetTutorialTarget(), cost.Item.DisplayName));
                        else
                            display = display.WithDisplayTitle(LocalizationManager.TrFormat(
                                currentQuestIndex == HouseWood
                                    ? "quest.tutorial.collect_wood_amount"
                                    : "quest.tutorial.collect_stone_amount",
                                GetTutorialTarget()));
                    }
                }
                else if (currentQuestIndex == HouseCoins || currentQuestIndex == WorkerCoins)
                    display = display.WithDisplayTitle(LocalizationManager.TrFormat(
                        "quest.tutorial.save_coins_amount", GetTutorialTarget()));
                return display;
            }

            return quest.WithReward(CalculateDynamicReward());
        }

        private int GetCurrentReward(QuestStep quest)
        {
            return useDynamicProgression ? CalculateDynamicReward() : quest.RewardCoins;
        }

        private int CalculateDynamicReward()
        {
            return Mathf.RoundToInt(baseDynamicReward * Mathf.Pow(dynamicRewardMultiplier, completedQuestCount));
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData.QuestProgress == null)
                gameData.QuestProgress = new QuestProgressData();

            gameData.QuestProgress.CurrentQuestIndex = currentQuestIndex;
            if (!useDynamicProgression)
            {
                gameData.QuestProgress.TutorialVersion = 2;
                gameData.QuestProgress.TomatoesSold = tomatoesSold;
                gameData.QuestProgress.PlanksCollected = planksCollected;
                gameData.QuestProgress.HouseCropCollected = houseCropCollected;
            }
            gameData.QuestProgress.CurrentProgress = currentProgress;
            gameData.QuestProgress.NextUnlockQuestTarget = nextUnlockQuestTarget;
            gameData.QuestProgress.CompletedQuestCount = completedQuestCount;
            gameData.QuestProgress.ActiveQuest = useDynamicProgression ? activeDynamicQuest : null;
            gameData.QuestProgress.CompletedQuestIds = new List<string>(completedQuestIds);
        }
    }
}
