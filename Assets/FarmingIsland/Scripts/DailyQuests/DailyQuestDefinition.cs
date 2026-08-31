using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public enum DailyQuestCategory
    {
        Farming,
        Gathering,
        Animals,
        Fishing,
        Production,
        Cooking,
        Trade,
        Orders
    }

    [System.Serializable]
    public class DailyQuestDefinition
    {
        [SerializeField] private string id;
        [SerializeField] private string title = "Daily Quest";
        [SerializeField] private string englishTitle = "Daily Quest";
        [SerializeField] private LocalizedString localizedTitle;
        [SerializeField] private QuestType progressType;
        [SerializeField] private DailyQuestCategory category;
        [SerializeField] private string itemId;
        [SerializeField] private string requiredDiscoveryItemId;
        [SerializeField, Min(1)] private int minimumPlayerLevel = 1;
        [SerializeField, Min(1)] private int targetAmount = 1;
        [SerializeField, Min(0f)] private float targetPerLevel;
        [SerializeField, Min(1)] private int maximumTargetAmount = 1;
        [SerializeField, Min(1)] private int targetRounding = 1;
        [SerializeField, Range(0f, 0.4f)] private float targetVariance = 0.15f;
        [SerializeField, Min(0.1f)] private float coinRewardMultiplier = 1f;
        [SerializeField] private List<RewardData> rewards = new List<RewardData>();

        public string Id => id;
        public string Title => GetTitle(targetAmount);
        public QuestType ProgressType => progressType;
        public DailyQuestCategory Category => category;
        public string ItemId => itemId;
        public int TargetAmount => targetAmount;
        public float CoinRewardMultiplier => Mathf.Max(0.1f, coinRewardMultiplier);
        public IReadOnlyList<RewardData> Rewards => rewards;
        public bool HasRewards => rewards != null && rewards.Count > 0;
        public bool IsValid => !string.IsNullOrWhiteSpace(id) && targetAmount > 0;

        public DailyQuestDefinition()
        {
        }

        public DailyQuestDefinition(
            string definitionId,
            string russianTitle,
            string englishTitleTemplate,
            QuestType type,
            DailyQuestCategory questCategory,
            int baseTarget,
            float perLevel,
            int maxTarget,
            int rounding,
            float rewardMultiplier = 1f,
            string targetItemId = null,
            string discoveryItemId = null,
            int minLevel = 1,
            float variance = 0.15f)
        {
            id = definitionId;
            title = russianTitle;
            englishTitle = englishTitleTemplate;
            progressType = type;
            category = questCategory;
            itemId = targetItemId;
            requiredDiscoveryItemId = discoveryItemId;
            minimumPlayerLevel = Mathf.Max(1, minLevel);
            targetAmount = Mathf.Max(1, baseTarget);
            targetPerLevel = Mathf.Max(0f, perLevel);
            maximumTargetAmount = Mathf.Max(targetAmount, maxTarget);
            targetRounding = Mathf.Max(1, rounding);
            targetVariance = Mathf.Clamp(variance, 0f, 0.4f);
            coinRewardMultiplier = Mathf.Max(0.1f, rewardMultiplier);
        }

        public bool MatchesProgress(QuestType type)
        {
            return progressType == type &&
                   progressType != QuestType.CollectItem &&
                   progressType != QuestType.ProduceItem &&
                   progressType != QuestType.CookRecipe;
        }

        public bool MatchesPlayerItemProgress(QuestType type, string progressedItemId)
        {
            if (progressType != QuestType.CollectItem &&
                progressType != QuestType.ProduceItem &&
                progressType != QuestType.CookRecipe)
            {
                return false;
            }

            if (progressType != type || string.IsNullOrEmpty(progressedItemId))
                return false;

            return string.IsNullOrEmpty(itemId) || itemId == progressedItemId;
        }

        public bool IsAvailable(int playerLevel, HashSet<string> discoveredItemIds)
        {
            if (!IsValid || playerLevel < Mathf.Max(1, minimumPlayerLevel))
                return false;

            if (string.IsNullOrEmpty(requiredDiscoveryItemId))
                return true;

            return discoveredItemIds != null && discoveredItemIds.Contains(requiredDiscoveryItemId);
        }

        public int RollTargetAmount(int playerLevel)
        {
            float scaled = targetAmount + targetPerLevel * Mathf.Max(0, playerLevel - 1);
            if (targetVariance > 0f)
                scaled *= Random.Range(1f - targetVariance, 1f + targetVariance);

            int rounding = Mathf.Max(1, targetRounding);
            int rounded = Mathf.RoundToInt(scaled / rounding) * rounding;
            return Mathf.Clamp(Mathf.Max(rounding, rounded), 1, Mathf.Max(targetAmount, maximumTargetAmount));
        }

        public string GetTitle(int actualTargetAmount)
        {
            string template;
            if (localizedTitle.HasValue())
            {
                template = localizedTitle.Get(title);
            }
            else if (LocalizationManager.CurrentLanguage == GameLanguage.Russian)
            {
                template = title;
            }
            else
            {
                template = string.IsNullOrWhiteSpace(englishTitle) ? title : englishTitle;
            }

            if (template == "Daily Quest")
                template = LocalizationManager.Tr("ui.daily_quests.default_title", template);

            return template.Contains("{0}")
                ? string.Format(template, Mathf.Max(1, actualTargetAmount))
                : template;
        }
    }
}
