using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class DailyLoginRewardDay
    {
        [SerializeField] private string title = "Day";
        [SerializeField] private List<RewardData> rewards = new List<RewardData>();

        public string Title => title;
        public IReadOnlyList<RewardData> Rewards => rewards;
        public bool HasRewards => rewards != null && rewards.Count > 0;
    }
}
