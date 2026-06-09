using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class PlaytimeRewardMilestone
    {
        [SerializeField] private string title = "Playtime Reward";
        [SerializeField] private LocalizedString localizedTitle;
        [SerializeField, Min(1)] private int requiredSeconds = 300;
        [SerializeField] private List<RewardData> rewards = new List<RewardData>();

        public string Title => GetTitle();
        public int RequiredSeconds => requiredSeconds;
        public IReadOnlyList<RewardData> Rewards => rewards;
        public bool HasRewards => rewards != null && rewards.Count > 0;

        private string GetTitle()
        {
            if (localizedTitle.HasValue())
                return localizedTitle.Get(title);

            return title == "Playtime Reward"
                ? LocalizationManager.Tr("ui.playtime_rewards.default_milestone", title)
                : title;
        }
    }
}
