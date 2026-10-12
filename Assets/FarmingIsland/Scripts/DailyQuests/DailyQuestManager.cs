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
        private const string SawmillSiteId = "sawmill_01";
        private const string StoneCutterSiteId = "stone_cutter_01";
        private const string ChickenCoopSiteId = "chicken_coop_01";
        private const string CowBarnSiteId = "cow_barn_01";
        private const string LlamaPenSiteId = "llama_pen_01";
        private const string WindmillSiteId = "windmill_01";
        private const string KitchenSiteId = "kitchen_01";

        private DailyQuestProgressData progress;
        private IslandManager saveEventSource;
        private bool initialized;
        private float nextDateCheckTime;

        private readonly List<DailyQuestDefinition> availableDefinitions = new List<DailyQuestDefinition>();
        private readonly HashSet<string> discoveredItemIds = new HashSet<string>();
        private readonly HashSet<DailyQuestCategory> selectedCategories = new HashSet<DailyQuestCategory>();

        public event Action OnStateChanged;
        public event Action<int> OnQuestRewardClaimed;
        public event Action OnCompletionRewardClaimed;

        public bool IsInitialized => initialized;
        public int ActiveQuestCount => progress != null && progress.ActiveQuests != null ? progress.ActiveQuests.Count : 0;
        public bool CanClaimCompletionReward => initialized && HasCompletionRewards &&
            progress != null && progress.CompletedSetsInCycle >= CompletionCycleLength;
        public bool HasCompletionRewards => questConfig != null && questConfig.HasCompletionRewards;
        public bool IsCompletionRewardClaimed => progress != null && progress.CompletionRewardClaimed;
        public int CompletionCycleLength => questConfig != null ? questConfig.CompletionCycleLength : 3;
        public int CompletionCycleProgress => progress != null
            ? Mathf.Clamp(progress.CompletedSetsInCycle, 0, CompletionCycleLength)
            : 0;
        public IReadOnlyList<RewardData> CompletionRewards => questConfig != null ? questConfig.CompletionRewards : null;

        private void OnEnable()
        {
            QuestEvents.OnPlayerProgress += HandleProgress;
            QuestEvents.OnPlayerItemProgress += HandlePlayerItemProgress;
        }

        private System.Collections.IEnumerator Start()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            if (IslandManager.Instance == null)
            {
                Debug.LogWarning("DailyQuestManager requires IslandManager in the scene.");
                yield break;
            }

            saveEventSource = IslandManager.Instance;
            progress = saveEventSource.LoadDailyQuestProgressData();
            EnsureProgressData();
            ResetIfNewDay();
            EnsureActiveDefinitionsAndTargets();
            EnsureAssignedRewards();
            RecordCompletedDailySetIfNeeded();

            saveEventSource.OnSaveGame += SaveProgress;
            initialized = true;
            OnStateChanged?.Invoke();
        }

        private void Update()
        {
            if (!initialized || Time.unscaledTime < nextDateCheckTime) return;

            nextDateCheckTime = Time.unscaledTime + 30f;
            string previousDate = progress != null ? progress.CurrentDate : string.Empty;
            ResetIfNewDay();
            if (progress != null && progress.CurrentDate != previousDate)
            {
                EnsureAssignedRewards();
                OnStateChanged?.Invoke();
            }
        }

        private void OnDisable()
        {
            QuestEvents.OnPlayerProgress -= HandleProgress;
            QuestEvents.OnPlayerItemProgress -= HandlePlayerItemProgress;
        }

        private void OnDestroy()
        {
            if (saveEventSource != null)
                saveEventSource.OnSaveGame -= SaveProgress;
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

        public int GetTargetAmount(int index)
        {
            DailyQuestSaveData questData = GetQuestData(index);
            if (questData != null && questData.TargetAmount > 0)
                return questData.TargetAmount;

            DailyQuestDefinition definition = GetDefinition(index);
            return definition != null ? definition.TargetAmount : 1;
        }

        public string GetQuestTitle(int index)
        {
            DailyQuestDefinition definition = GetDefinition(index);
            return definition != null ? definition.GetTitle(GetTargetAmount(index)) : string.Empty;
        }

        public bool IsQuestComplete(int index)
        {
            DailyQuestDefinition definition = GetDefinition(index);
            DailyQuestSaveData questData = GetQuestData(index);

            return definition != null && questData != null && questData.CurrentProgress >= GetTargetAmount(index);
        }

        public bool CanClaimQuestReward(int index)
        {
            DailyQuestDefinition definition = GetDefinition(index);
            DailyQuestSaveData questData = GetQuestData(index);

            return definition != null &&
                   questData != null &&
                   questData.HasAssignedReward &&
                   questData.AssignedRewardAmount > 0 &&
                   !questData.RewardClaimed &&
                   questData.CurrentProgress >= GetTargetAmount(index);
        }

        public RewardData GetAssignedReward(int index)
        {
            DailyQuestSaveData questData = GetQuestData(index);
            if (questData == null || !questData.HasAssignedReward || questData.AssignedRewardAmount <= 0)
                return null;

            return new RewardData(questData.AssignedRewardType, questData.AssignedRewardAmount);
        }

        public bool TryClaimQuestReward(int index)
        {
            if (!CanClaimQuestReward(index)) return false;

            DailyQuestSaveData questData = GetQuestData(index);
            RewardData reward = GetAssignedReward(index);
            if (reward == null || !reward.IsValid) return false;

            RewardPresentationManager.GrantAndPresent(reward);
            questData.RewardClaimed = true;

            OnQuestRewardClaimed?.Invoke(index);
            RecordCompletedDailySetIfNeeded();
            OnStateChanged?.Invoke();
            return true;
        }

        public bool TryClaimCompletionReward()
        {
            if (!CanClaimCompletionReward) return false;

            RewardPresentationManager.GrantAndPresent(questConfig.CompletionRewards);
            progress.CompletedSetsInCycle = 0;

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

        private void HandlePlayerItemProgress(QuestType type, string itemId, int amount)
        {
            if (!initialized || amount <= 0) return;

            bool changed = false;

            for (int i = 0; i < ActiveQuestCount; i++)
            {
                DailyQuestDefinition definition = GetDefinition(i);
                if (definition == null || !definition.MatchesPlayerItemProgress(type, itemId)) continue;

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
            int targetAmount = GetTargetAmount(index);
            if (questData.CurrentProgress >= targetAmount) return false;

            questData.CurrentProgress = Mathf.Min(targetAmount, questData.CurrentProgress + amount);
            return true;
        }

        private bool IsAllQuestRewardsClaimed()
        {
            if (progress == null || ActiveQuestCount == 0) return false;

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
            SaveManager.Instance?.MarkDirty();
        }

        private void GenerateDailyQuests()
        {
            if (questConfig == null) return;

            int playerLevel = GetPlayerLevel();
            LoadDiscoveredItemIds();
            questConfig.GetValidDefinitions(availableDefinitions, playerLevel, discoveredItemIds);
            int count = Mathf.Min(questConfig.ActiveQuestCount, availableDefinitions.Count);
            selectedCategories.Clear();

            for (int i = 0; i < count; i++)
            {
                int randomIndex = ChooseDefinitionIndexWithNewCategory();
                DailyQuestDefinition definition = availableDefinitions[randomIndex];

                progress.ActiveQuests.Add(new DailyQuestSaveData(
                    definition.Id,
                    definition.RollTargetAmount(playerLevel)));
                selectedCategories.Add(definition.Category);
                availableDefinitions.RemoveAt(randomIndex);
            }

            AssignGeneratedRewards();
        }

        private int ChooseDefinitionIndexWithNewCategory()
        {
            int unseenCategoryCount = 0;
            for (int i = 0; i < availableDefinitions.Count; i++)
            {
                if (!selectedCategories.Contains(availableDefinitions[i].Category))
                    unseenCategoryCount++;
            }

            if (unseenCategoryCount <= 0)
                return UnityEngine.Random.Range(0, availableDefinitions.Count);

            int chosen = UnityEngine.Random.Range(0, unseenCategoryCount);
            for (int i = 0; i < availableDefinitions.Count; i++)
            {
                if (selectedCategories.Contains(availableDefinitions[i].Category))
                    continue;

                if (chosen-- == 0)
                    return i;
            }

            return 0;
        }

        private void LoadDiscoveredItemIds()
        {
            discoveredItemIds.Clear();
            if (IslandManager.Instance == null) return;

            List<string> savedIds = IslandManager.Instance.LoadDiscoveredItemIds();
            if (savedIds == null) return;

            for (int i = 0; i < savedIds.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(savedIds[i]))
                    discoveredItemIds.Add(savedIds[i]);
            }
        }

        private void EnsureActiveDefinitionsAndTargets()
        {
            if (questConfig == null || progress == null || progress.ActiveQuests == null)
                return;

            bool containsMissingDefinition = false;
            for (int i = 0; i < progress.ActiveQuests.Count; i++)
            {
                DailyQuestSaveData questData = progress.ActiveQuests[i];
                DailyQuestDefinition definition = questData != null
                    ? questConfig.FindDefinition(questData.DefinitionId)
                    : null;

                if (definition == null)
                {
                    containsMissingDefinition = true;
                    break;
                }

                if (questData.TargetAmount <= 0)
                    questData.TargetAmount = definition.RollTargetAmount(GetPlayerLevel());
            }

            if (!containsMissingDefinition) return;

            progress.ActiveQuests.Clear();
            GenerateDailyQuests();
            SaveManager.Instance?.MarkDirty();
        }

        private int GetPlayerLevel()
        {
            return ExperienceManager.Instance != null
                ? Mathf.Max(1, ExperienceManager.Instance.Level)
                : 1;
        }

        private void EnsureAssignedRewards()
        {
            if (progress == null || progress.ActiveQuests == null || progress.ActiveQuests.Count == 0)
                return;

            bool needsAssignment = false;
            for (int i = 0; i < progress.ActiveQuests.Count; i++)
            {
                DailyQuestSaveData questData = progress.ActiveQuests[i];
                if (questData != null && !questData.HasAssignedReward)
                {
                    needsAssignment = true;
                    break;
                }
            }

            if (needsAssignment)
                AssignGeneratedRewards();
        }

        private void AssignGeneratedRewards()
        {
            if (questConfig == null || progress == null || progress.ActiveQuests == null || progress.ActiveQuests.Count == 0)
                return;

            int diamondIndex = UnityEngine.Random.Range(0, progress.ActiveQuests.Count);
            for (int i = 0; i < progress.ActiveQuests.Count; i++)
            {
                DailyQuestSaveData questData = progress.ActiveQuests[i];
                if (questData == null) continue;

                if (i == diamondIndex)
                {
                    int diamonds = UnityEngine.Random.Range(
                        questConfig.DiamondRewardMin,
                        questConfig.DiamondRewardMax + 1);
                    questData.AssignReward(RewardType.Diamonds, diamonds);
                    continue;
                }

                DailyQuestDefinition definition = GetDefinition(i);
                questData.AssignReward(RewardType.Coins, CalculateCoinReward(definition));
            }
        }

        private int CalculateCoinReward(DailyQuestDefinition definition)
        {
            int stageReward = questConfig.GetCoinRewardForStage(
                GetEconomicStage());
            float definitionScale = definition != null ? definition.CoinRewardMultiplier : 1f;
            float variance = UnityEngine.Random.Range(
                questConfig.CoinRewardVarianceMin,
                questConfig.CoinRewardVarianceMax);
            float rawReward = stageReward * definitionScale * variance;
            int rounded = Mathf.RoundToInt(rawReward / questConfig.CoinRewardRounding) * questConfig.CoinRewardRounding;
            return Mathf.Clamp(rounded, questConfig.BaseCoinReward, questConfig.MaximumCoinReward);
        }

        private static DailyQuestEconomicStage GetEconomicStage()
        {
            BuildingManager buildings = BuildingManager.Instance;
            if (buildings == null)
                return DailyQuestEconomicStage.Starting;

            if (buildings.IsSiteBuilt(KitchenSiteId))
                return DailyQuestEconomicStage.Kitchen;

            if (buildings.IsSiteBuilt(WindmillSiteId))
                return DailyQuestEconomicStage.Windmill;

            if (buildings.IsSiteBuilt(ChickenCoopSiteId)
                || buildings.IsSiteBuilt(CowBarnSiteId)
                || buildings.IsSiteBuilt(LlamaPenSiteId))
            {
                return DailyQuestEconomicStage.AnimalEconomy;
            }

            if (buildings.IsSiteBuilt(SawmillSiteId)
                || buildings.IsSiteBuilt(StoneCutterSiteId))
            {
                return DailyQuestEconomicStage.BasicProduction;
            }

            return DailyQuestEconomicStage.Starting;
        }

        private void RecordCompletedDailySetIfNeeded()
        {
            if (progress == null || progress.CompletionRewardClaimed || !IsAllQuestRewardsClaimed())
                return;

            progress.CompletionRewardClaimed = true;
            progress.CompletedSetsInCycle = Mathf.Min(
                CompletionCycleLength,
                progress.CompletedSetsInCycle + 1);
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
            return GamePushService.GetCurrentUtcTime().ToString(
                DateFormat, CultureInfo.InvariantCulture);
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null) return;

            EnsureProgressData();
            gameData.DailyQuestProgress = progress;
        }
    }
}
