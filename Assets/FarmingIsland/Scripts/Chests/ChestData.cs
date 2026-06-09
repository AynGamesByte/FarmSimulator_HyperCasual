using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [CreateAssetMenu(menuName = "Farming Island/Chest Data")]
    public class ChestData : ScriptableObject
    {
        private const string PlayerDisplayName = "\u0421\u0443\u043D\u0434\u0443\u043A";

        [SerializeField] private string displayName = PlayerDisplayName;
        [SerializeField] private LocalizedString localizedDisplayName;
        [SerializeField, Min(1)] private int rollCount = 1;
        [SerializeField] private List<ChestRewardOption> rewardOptions = new List<ChestRewardOption>();

        public string DisplayName => GetDisplayName();
        public string InternalDisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public int RollCount => rollCount;
        public bool HasRewards => rewardOptions != null && rewardOptions.Count > 0;

        private string GetDisplayName()
        {
            string fallback = string.IsNullOrWhiteSpace(displayName) ? PlayerDisplayName : displayName;
            if (localizedDisplayName.HasValue())
                return localizedDisplayName.Get(fallback);

            string key = "chest." + LocalizationManager.NormalizeKey(fallback);
            return LocalizationManager.Tr(key, fallback);
        }

        public void RollRewards(List<RewardData> results)
        {
            if (results == null) return;

            results.Clear();

            for (int i = 0; i < rollCount; i++)
            {
                if (TryRollReward(out RewardData reward))
                    results.Add(reward);
            }
        }

        public void GetVisualRewardPool(List<RewardData> results)
        {
            if (results == null) return;

            results.Clear();
            if (rewardOptions == null) return;

            for (int i = 0; i < rewardOptions.Count; i++)
            {
                ChestRewardOption option = rewardOptions[i];
                if (option != null && option.IsValid)
                    results.Add(option.Reward);
            }
        }

        private bool TryRollReward(out RewardData reward)
        {
            reward = null;

            int totalWeight = GetTotalWeight();
            if (totalWeight <= 0) return false;

            int roll = Random.Range(0, totalWeight);
            int currentWeight = 0;

            for (int i = 0; i < rewardOptions.Count; i++)
            {
                ChestRewardOption option = rewardOptions[i];
                if (option == null || !option.IsValid) continue;

                currentWeight += option.Weight;
                if (roll < currentWeight)
                {
                    reward = option.Reward;
                    return true;
                }
            }

            return false;
        }

        private int GetTotalWeight()
        {
            if (rewardOptions == null) return 0;

            int totalWeight = 0;
            for (int i = 0; i < rewardOptions.Count; i++)
            {
                ChestRewardOption option = rewardOptions[i];
                if (option != null && option.IsValid)
                    totalWeight += option.Weight;
            }

            return totalWeight;
        }
    }
}
