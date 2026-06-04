using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class RewardService
    {
        public static void Grant(RewardData reward)
        {
            GrantAndResolve(reward);
        }

        public static RewardData GrantAndResolve(RewardData reward)
        {
            if (reward == null || !reward.IsValid || IslandManager.Instance == null) return null;

            switch (reward.Type)
            {
                case RewardType.Coins:
                    IslandManager.Instance.Coin += reward.Amount;
                    return reward;

                case RewardType.Diamonds:
                    IslandManager.Instance.AddDiamonds(reward.Amount);
                    return reward;

                case RewardType.Booster:
                    BoosterManager.Instance?.ActivateBooster(
                        reward.BoosterType,
                        reward.BoosterDurationSeconds,
                        reward.BoosterMultiplier
                    );
                    return reward;

                case RewardType.Chest:
                    ChestManager.Instance?.OpenChest(reward.Chest);
                    return reward;

                case RewardType.CosmeticItem:
                    return GrantCosmeticItem(reward);

                default:
                    return null;
            }
        }

        public static RewardData GrantNonChestAndResolve(RewardData reward)
        {
            if (reward == null || reward.Type == RewardType.Chest) return null;

            return GrantAndResolve(reward);
        }

        public static void Grant(IReadOnlyList<RewardData> rewards)
        {
            if (rewards == null) return;

            for (int i = 0; i < rewards.Count; i++)
                Grant(rewards[i]);
        }

        public static void GrantNonChestAndResolve(IReadOnlyList<RewardData> rewards, List<RewardData> resolvedRewards)
        {
            if (resolvedRewards == null) return;

            resolvedRewards.Clear();
            if (rewards == null) return;

            for (int i = 0; i < rewards.Count; i++)
            {
                RewardData resolvedReward = GrantNonChestAndResolve(rewards[i]);
                if (resolvedReward != null)
                    resolvedRewards.Add(resolvedReward);
            }
        }

        public static void GrantAndResolve(IReadOnlyList<RewardData> rewards, List<RewardData> resolvedRewards)
        {
            if (resolvedRewards == null) return;

            resolvedRewards.Clear();
            if (rewards == null) return;

            for (int i = 0; i < rewards.Count; i++)
            {
                RewardData resolvedReward = GrantAndResolve(rewards[i]);
                if (resolvedReward != null)
                    resolvedRewards.Add(resolvedReward);
            }
        }

        private static RewardData GrantCosmeticItem(RewardData reward)
        {
            CustomizationManager customizationManager = CustomizationManager.Instance;
            if (customizationManager == null) return null;

            CustomizationItem item = customizationManager.GetItem(reward.CosmeticItemId);
            if (item == null) return null;

            if (customizationManager.IsOwned(item))
            {
                int compensation = Mathf.Max(0, reward.DuplicateCompensationDiamonds);
                if (compensation <= 0) return null;

                IslandManager.Instance.AddDiamonds(compensation);
                return new RewardData(RewardType.Diamonds, compensation);
            }

            return customizationManager.GrantItem(item.id) ? reward : null;
        }
    }
}
