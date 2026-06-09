using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class DailyLoginRewardDay
    {
        [SerializeField] private string title = "Day";
        [SerializeField] private LocalizedString localizedTitle;
        [SerializeField] private List<RewardData> rewards = new List<RewardData>();

        public string Title => GetTitle();
        public IReadOnlyList<RewardData> Rewards => rewards;
        public bool HasRewards => rewards != null && rewards.Count > 0;

        private string GetTitle()
        {
            if (localizedTitle.HasValue())
                return localizedTitle.Get(title);

            return title == "Day" ? string.Empty : title;
        }
    }
}
