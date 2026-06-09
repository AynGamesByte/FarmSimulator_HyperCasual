using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class DailyQuestDefinition
    {
        [SerializeField] private string id;
        [SerializeField] private string title = "Daily Quest";
        [SerializeField] private LocalizedString localizedTitle;
        [SerializeField] private QuestType progressType;
        [SerializeField] private string itemId;
        [SerializeField, Min(1)] private int targetAmount = 1;
        [SerializeField] private List<RewardData> rewards = new List<RewardData>();

        public string Id => id;
        public string Title => GetTitle();
        public QuestType ProgressType => progressType;
        public string ItemId => itemId;
        public int TargetAmount => targetAmount;
        public IReadOnlyList<RewardData> Rewards => rewards;
        public bool HasRewards => rewards != null && rewards.Count > 0;
        public bool IsValid => !string.IsNullOrWhiteSpace(id) && targetAmount > 0;

        public bool MatchesProgress(QuestType type)
        {
            return progressType == type && progressType != QuestType.CollectItem;
        }

        public bool MatchesCollectedItem(string collectedItemId)
        {
            if (progressType != QuestType.CollectItem) return false;
            if (string.IsNullOrEmpty(itemId)) return true;

            return itemId == collectedItemId;
        }

        private string GetTitle()
        {
            if (localizedTitle.HasValue())
                return localizedTitle.Get(title);

            return title == "Daily Quest"
                ? LocalizationManager.Tr("ui.daily_quests.default_title", title)
                : title;
        }
    }
}
