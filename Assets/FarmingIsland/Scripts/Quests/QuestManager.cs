using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class QuestManager : MonoBehaviour
    {
        [SerializeField] private QuestHUD questHUD;
        [SerializeField] private bool useDynamicProgression = true;
        [SerializeField, Min(1)] private int maxUnlockQuestTarget = 5;
        [SerializeField, Min(0)] private int baseDynamicReward = 50;
        [SerializeField, Min(1f)] private float dynamicRewardMultiplier = 1.25f;
        [SerializeField] private List<QuestStep> quests = new List<QuestStep>();

        private int currentQuestIndex;
        private int currentProgress;
        private int nextUnlockQuestTarget = 1;
        private int completedQuestCount;
        private bool initialized;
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
                new QuestStep(QuestType.PlantCrop, "Plant crops", 5, 50),
                new QuestStep(QuestType.WaterCrop, "Water crops", 5, 50),
                new QuestStep(QuestType.HarvestCrop, "Harvest crops", 5, 75),
                new QuestStep(QuestType.SellItem, "Sell items", 5, 100),
                new QuestStep(QuestType.UnlockIsland, "Unlock a new island", 1, 150),
                new QuestStep(QuestType.UpgradeSilo, "Upgrade the silo", 1, 100),
                new QuestStep(QuestType.HireFarmer, "Hire a farmer", 1, 150),
                new QuestStep(QuestType.CollectAnimalProduct, "Collect animal product", 1, 100),
                new QuestStep(QuestType.CatchFish, "Catch a fish", 1, 150)
            };
        }

        private void OnEnable()
        {
            QuestEvents.OnProgress += HandleProgress;
            QuestEvents.OnItemCollected += HandleItemCollected;
            QuestEvents.OnContentUnlocked += HandleContentUnlocked;
            LocalizationManager.LanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            QuestEvents.OnProgress -= HandleProgress;
            QuestEvents.OnItemCollected -= HandleItemCollected;
            QuestEvents.OnContentUnlocked -= HandleContentUnlocked;
            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
        }

        private void Start()
        {
            QuestProgressData progressData = IslandManager.Instance.LoadQuestProgressData();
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

            IslandManager.Instance.OnSaveGame += SaveProgress;

            initialized = true;

            if (useDynamicProgression &&
                activeDynamicQuest != null &&
                activeDynamicQuest.Type == QuestType.UnlockIsland &&
                currentProgress == 0 &&
                pendingContentQuests.Count > 0)
            {
                SelectNextDynamicQuest();
            }

            RefreshHUD();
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

        private void HandleItemCollected(string itemId, int amount)
        {
            if (!initialized) return;

            QuestStep quest = CurrentQuest;
            if (quest == null || !quest.Matches(QuestType.CollectItem, itemId)) return;

            currentProgress += amount;

            if (currentProgress >= quest.TargetAmount)
                CompleteQuest();
            else
                RefreshHUD();
        }

        private void HandleContentUnlocked(QuestStep questStep)
        {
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

            RefreshHUD();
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
