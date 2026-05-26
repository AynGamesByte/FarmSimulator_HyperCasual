using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class QuestManager : MonoBehaviour
    {
        [SerializeField] private QuestHUD questHUD;
        [SerializeField] private List<QuestStep> quests = new List<QuestStep>();

        private int currentQuestIndex;
        private int currentProgress;
        private bool initialized;

        private QuestStep CurrentQuest =>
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
        }

        private void OnDisable()
        {
            QuestEvents.OnProgress -= HandleProgress;
        }

        private void Start()
        {
            QuestProgressData progressData = IslandManager.Instance.LoadQuestProgressData();
            currentQuestIndex = progressData.CurrentQuestIndex;
            currentProgress = progressData.CurrentProgress;

            IslandManager.Instance.OnSaveGame += SaveProgress;

            initialized = true;
            RefreshHUD();
        }

        private void HandleProgress(QuestType type, int amount)
        {
            if (!initialized) return;

            QuestStep quest = CurrentQuest;
            if (quest == null || quest.Type != type) return;

            currentProgress += amount;

            if (currentProgress >= quest.TargetAmount)
                CompleteQuest();
            else
                RefreshHUD();
        }

        private void CompleteQuest()
        {
            QuestStep quest = CurrentQuest;

            if (quest.RewardCoins > 0)
            {
                IslandManager.Instance.Coin += quest.RewardCoins;
                AudioManager.Instance.PlaySFX(AudioID.Cash);
            }

            currentQuestIndex++;
            currentProgress = 0;
            RefreshHUD();
        }

        private void RefreshHUD()
        {
            QuestStep quest = CurrentQuest;

            if (quest == null)
            {
                questHUD?.Hide();
                return;
            }

            questHUD?.Show(quest, currentProgress);
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData.QuestProgress == null)
                gameData.QuestProgress = new QuestProgressData();

            gameData.QuestProgress.CurrentQuestIndex = currentQuestIndex;
            gameData.QuestProgress.CurrentProgress = currentProgress;
        }
    }
}
