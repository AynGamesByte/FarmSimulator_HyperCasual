using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class ChestRewardOption
    {
        [SerializeField, Min(1)] private int weight = 1;
        [SerializeField] private RewardData reward = new RewardData();

        public int Weight => weight;
        public RewardData Reward => reward;
        public bool IsValid => weight > 0 && reward != null && reward.IsValid;
    }
}
