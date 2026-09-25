using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class QuestManager : MonoBehaviour
    {
        [SerializeField] private QuestHUD questHUD;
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

        private QuestStep CurrentQuest =>
            useDynamicProgression ? activeDynamicQuest :
            currentQuestIndex >= 0 && currentQuestIndex < quests.Count ? quests[currentQuestIndex] : null;

        private void Reset()
        {
            quests = new List<QuestStep>
            {
                new QuestStep(QuestType.PlantCrop, "Plant tomatoes", 6, 50, id: "tutorial_plant_tomatoes"),
                new QuestStep(QuestType.WaterCrop, "Water tomatoes", 6, 50, id: "tutorial_water_tomatoes"),
                new QuestStep(QuestType.CollectItem, "Collect tomatoes", 6, 100, "Tomato", "tutorial_collect_tomatoes"),
                new QuestStep(QuestType.SellItem, "Sell tomatoes", 6, 100, "Tomato", "tutorial_sell_tomatoes"),
                new QuestStep(QuestType.UnlockIsland, "Unlock a new island", 1, 100, id: "tutorial_unlock_island"),
                new QuestStep(QuestType.CollectItem, "Gather wood", 50, 50, "Wood", "tutorial_gather_wood"),
                new QuestStep(QuestType.CollectItem, "Mine stone", 20, 50, "Stone", "tutorial_mine_stone"),
                new QuestStep(QuestType.BuildBuilding, "Build the sawmill", 1, 200, "sawmill_01", "tutorial_build_sawmill"),
                new QuestStep(QuestType.QueueProduction, "Queue wood at the sawmill", 1, 100, "sawmill_01_production", "tutorial_queue_sawmill"),
                new QuestStep(QuestType.ProduceItem, "Produce planks", 10, 250, "Plank", "tutorial_produce_planks")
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

        private void Start()
        {
            saveEventSource = IslandManager.Instance;
            QuestProgressData progressData = saveEventSource.LoadQuestProgressData();
            currentQuestIndex = progressData.CurrentQuestIndex;
            currentProgress = progressData.CurrentProgress;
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

            initialized = true;

            if (useDynamicProgression &&
                activeDynamicQuest != null &&
                activeDynamicQuest.Type == QuestType.UnlockIsland &&
                currentProgress == 0 &&
                pendingContentQuests.Count > 0)
            {
                SelectNextDynamicQuest();
            }

            CompletePersistentQuestIfAlreadyDone();
            RefreshNormalGameplayState();
            RefreshHUD();
        }

        private void OnDestroy()
        {
            if (saveEventSource != null)
                saveEventSource.OnSaveGame -= SaveProgress;

            GamePushService.Instance?.SetNormalGameplayStarted(false);
        }

        private void HandleProgress(QuestType type, int amount)
        {
            if (!initialized) return;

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

                AudioManager.Instance.PlaySFX(AudioID.Cash);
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
            }

            RefreshNormalGameplayState();
            RefreshHUD();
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

            questHUD?.Show(GetDisplayQuest(quest), currentProgress);
        }

        private QuestStep GetDisplayQuest(QuestStep quest)
        {
            if (!useDynamicProgression) return quest;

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
            gameData.QuestProgress.CurrentProgress = currentProgress;
            gameData.QuestProgress.NextUnlockQuestTarget = nextUnlockQuestTarget;
            gameData.QuestProgress.CompletedQuestCount = completedQuestCount;
            gameData.QuestProgress.ActiveQuest = useDynamicProgression ? activeDynamicQuest : null;
            gameData.QuestProgress.CompletedQuestIds = new List<string>(completedQuestIds);
        }
    }
}
