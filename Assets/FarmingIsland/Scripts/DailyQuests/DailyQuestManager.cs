using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class DailyQuestManager : MonoBehaviour
    {
        [SerializeField] private DailyQuestConfig questConfig;

        private const string DateFormat = "yyyy-MM-dd";

        private DailyQuestProgressData progress;
        private bool initialized;

        private readonly List<DailyQuestDefinition> availableDefinitions = new List<DailyQuestDefinition>();

        public event Action OnStateChanged;
        public event Action<int> OnQuestRewardClaimed;
        public event Action OnCompletionRewardClaimed;

        public bool IsInitialized => initialized;
        public int ActiveQuestCount => progress != null && progress.ActiveQuests != null ? progress.ActiveQuests.Count : 0;
        public bool CanClaimCompletionReward => IsAllQuestRewardsClaimed() && HasCompletionRewards && !progress.CompletionRewardClaimed;
        public bool HasCompletionRewards => questConfig != null && questConfig.HasCompletionRewards;
        public bool IsCompletionRewardClaimed => progress != null && progress.CompletionRewardClaimed;
        public IReadOnlyList<RewardData> CompletionRewards => questConfig != null ? questConfig.CompletionRewards : null;

        private void OnEnable()
        {
            QuestEvents.OnProgress += HandleProgress;
            QuestEvents.OnItemCollected += HandleItemCollected;
        }

        private void Start()
        {
            if (IslandManager.Instance == null)
            {
                Debug.LogWarning("DailyQuestManager requires IslandManager in the scene.");
                return;
            }

            progress = IslandManager.Instance.LoadDailyQuestProgressData();
            EnsureProgressData();
            ResetIfNewDay();

            IslandManager.Instance.OnSaveGame += SaveProgress;
            initialized = true;
            OnStateChanged?.Invoke();
        }

        private void OnDisable()
        {
            QuestEvents.OnProgress -= HandleProgress;
            QuestEvents.OnItemCollected -= HandleItemCollected;

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnSaveGame -= SaveProgress;
        }

        public DailyQuestDefinition GetDefinition(int index)
        {
            DailyQuestSaveData questData = GetQuestData(index);
            if (questData == null || questConfig == null) return null;

            return questConfig.FindDefinition(questData.DefinitionId);
        }

        public DailyQuestSaveData GetQuestData(int index)
        {
            if (progress == null || progress.ActiveQuests == null) return null;
            if (index < 0 || index >= progress.ActiveQuests.Count) return null;

            return progress.ActiveQuests[index];
        }

        public bool IsQuestComplete(int index)
        {
            DailyQuestDefinition definition = GetDefinition(index);
            DailyQuestSaveData questData = GetQuestData(index);

            return definition != null && questData != null && questData.CurrentProgress >= definition.TargetAmount;
        }

        public bool CanClaimQuestReward(int index)
        {
            DailyQuestDefinition definition = GetDefinition(index);
            DailyQuestSaveData questData = GetQuestData(index);

            return definition != null &&
                   definition.HasRewards &&
                   questData != null &&
                   !questData.RewardClaimed &&
                   questData.CurrentProgress >= definition.TargetAmount;
        }

        public bool TryClaimQuestReward(int index)
        {
            if (!CanClaimQuestReward(index)) return false;

            DailyQuestDefinition definition = GetDefinition(index);
            DailyQuestSaveData questData = GetQuestData(index);

            RewardPresentationManager.GrantAndPresent(definition.Rewards);
            questData.RewardClaimed = true;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Cash);

            OnQuestRewardClaimed?.Invoke(index);
            OnStateChanged?.Invoke();
            return true;
        }

        public bool TryClaimCompletionReward()
        {
            if (!CanClaimCompletionReward) return false;

            RewardPresentationManager.GrantAndPresent(questConfig.CompletionRewards);
            progress.CompletionRewardClaimed = true;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Cash);

            OnCompletionRewardClaimed?.Invoke();
            OnStateChanged?.Invoke();
            return true;
        }

        private void HandleProgress(QuestType type, int amount)
        {
            if (!initialized || amount <= 0) return;

            bool changed = false;

            for (int i = 0; i < ActiveQuestCount; i++)
            {
                DailyQuestDefinition definition = GetDefinition(i);
                if (definition == null || !definition.MatchesProgress(type)) continue;

                changed |= AddProgress(i, amount);
            }

            if (changed)
                OnStateChanged?.Invoke();
        }

        private void HandleItemCollected(string itemId, int amount)
        {
            if (!initialized || amount <= 0) return;

            bool changed = false;

            for (int i = 0; i < ActiveQuestCount; i++)
            {
                DailyQuestDefinition definition = GetDefinition(i);
                if (definition == null || !definition.MatchesCollectedItem(itemId)) continue;

                changed |= AddProgress(i, amount);
            }

            if (changed)
                OnStateChanged?.Invoke();
        }

        private bool AddProgress(int index, int amount)
        {
            DailyQuestDefinition definition = GetDefinition(index);
            DailyQuestSaveData questData = GetQuestData(index);
            if (definition == null || questData == null) return false;
            if (questData.CurrentProgress >= definition.TargetAmount) return false;

            questData.CurrentProgress = Mathf.Min(definition.TargetAmount, questData.CurrentProgress + amount);
            return true;
        }

        private bool IsAllQuestRewardsClaimed()
        {
            if (!initialized || progress == null || ActiveQuestCount == 0) return false;

            for (int i = 0; i < ActiveQuestCount; i++)
            {
                DailyQuestSaveData questData = GetQuestData(i);
                if (questData == null || !questData.RewardClaimed)
                    return false;
            }

            return true;
        }

        private void ResetIfNewDay()
        {
            string today = GetTodayKey();
            if (progress.CurrentDate == today && progress.ActiveQuests.Count > 0) return;

            progress.CurrentDate = today;
            progress.CompletionRewardClaimed = false;
            progress.ActiveQuests.Clear();
            GenerateDailyQuests();
        }

        private void GenerateDailyQuests()
        {
            if (questConfig == null) return;

            questConfig.GetValidDefinitions(availableDefinitions);
            int count = Mathf.Min(questConfig.ActiveQuestCount, availableDefinitions.Count);

            for (int i = 0; i < count; i++)
            {
                int randomIndex = UnityEngine.Random.Range(0, availableDefinitions.Count);
                DailyQuestDefinition definition = availableDefinitions[randomIndex];

                progress.ActiveQuests.Add(new DailyQuestSaveData(definition.Id));
                availableDefinitions.RemoveAt(randomIndex);
            }
        }

        private void EnsureProgressData()
        {
            if (progress == null)
                progress = new DailyQuestProgressData();

            if (progress.ActiveQuests == null)
                progress.ActiveQuests = new List<DailyQuestSaveData>();

            if (string.IsNullOrEmpty(progress.CurrentDate))
                progress.CurrentDate = GetTodayKey();
        }

        private string GetTodayKey()
        {
            return DateTime.Now.ToString(DateFormat, CultureInfo.InvariantCulture);
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null) return;

            EnsureProgressData();
            gameData.DailyQuestProgress = progress;
        }
    }
}
