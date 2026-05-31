using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class PlaytimeRewardMilestone
    {
        [SerializeField] private string title = "Playtime Reward";
        [SerializeField, Min(1)] private int requiredSeconds = 300;
        [SerializeField] private List<RewardData> rewards = new List<RewardData>();

        public string Title => title;
        public int RequiredSeconds => requiredSeconds;
        public IReadOnlyList<RewardData> Rewards => rewards;
        public bool HasRewards => rewards != null && rewards.Count > 0;
    }
}
