using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class RewardService
    {
        public static bool CanGrant(
            IReadOnlyList<RewardData> rewards,
            int rewardMultiplier = 1,
            bool showInventoryFullMessage = false)
        {
            if (rewards == null ||
                rewards.Count == 0 ||
                IslandManager.Instance == null)
            {
                return false;
            }

            int multiplier = Mathf.Max(1, rewardMultiplier);
            var itemAmounts = new Dictionary<string, int>();

            for (int i = 0; i < rewards.Count; i++)
            {
                RewardData reward = rewards[i];
                if (reward == null || !reward.IsValid) return false;

                if (reward.Type == RewardType.Experience &&
                    ExperienceManager.Instance == null)
                {
                    return false;
                }

                if (reward.Type == RewardType.CosmeticItem &&
                    CustomizationManager.Instance == null)
                {
                    return false;
                }

                if (reward.Type != RewardType.Item)
                    continue;

                string itemId = reward.Item != null
                    ? reward.Item.ItemId
                    : string.Empty;
                if (string.IsNullOrEmpty(itemId)) return false;

                long totalAmount = (long)reward.Amount * multiplier;
                if (itemAmounts.TryGetValue(itemId, out int currentAmount))
                    totalAmount += currentAmount;

                itemAmounts[itemId] = totalAmount >= int.MaxValue
                    ? int.MaxValue
                    : (int)totalAmount;
            }

            if (itemAmounts.Count == 0) return true;

            PlayerController player =
                Object.FindFirstObjectByType<PlayerController>();
            Inventory inventory = player != null ? player.Inventory : null;
            bool canGrant = inventory != null &&
                            inventory.CanAddItems(itemAmounts);

            if (!canGrant &&
                showInventoryFullMessage &&
                UIManager.Instance != null)
            {
                UIManager.Instance.ShowInventoryFullMessage();
            }

            return canGrant;
        }

        public static void Grant(RewardData reward)
        {
            GrantAndResolve(reward);
        }

        public static RewardData GrantAndResolve(RewardData reward)
        {
            if (reward == null || !reward.IsValid || IslandManager.Instance == null) return null;

            RewardData resolvedReward;
            switch (reward.Type)
            {
                case RewardType.Coins:
                    IslandManager.Instance.Coin += reward.Amount;
                    resolvedReward = reward;
                    break;

                case RewardType.Diamonds:
                    IslandManager.Instance.AddDiamonds(reward.Amount);
                    resolvedReward = reward;
                    break;

                case RewardType.Item:
                    resolvedReward = GrantItem(reward);
                    break;

                case RewardType.Experience:
                    if (ExperienceManager.Instance == null) return null;
                    ExperienceManager.Instance.AddExperience(reward.Amount);
                    resolvedReward = reward;
                    break;

                case RewardType.CosmeticItem:
                    resolvedReward = GrantCosmeticItem(reward);
                    break;

                default:
                    return null;
            }

            if (resolvedReward != null)
                IslandManager.Instance.RequestSaveCheckpoint();

            return resolvedReward;
        }

        public static void Grant(IReadOnlyList<RewardData> rewards)
        {
            if (rewards == null) return;

            for (int i = 0; i < rewards.Count; i++)
                Grant(rewards[i]);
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

        private static RewardData GrantItem(RewardData reward)
        {
            if (reward.Item == null) return null;

            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (player == null || player.Inventory == null) return null;

            return player.Inventory.TryAddRewardItem(
                reward.Item.ItemId,
                reward.Amount)
                ? reward
                : null;
        }

        private static RewardData GrantCosmeticItem(RewardData reward)
        {
            CustomizationManager customizationManager = CustomizationManager.Instance;
            if (customizationManager == null) return null;

            if (string.IsNullOrWhiteSpace(reward.CosmeticItemId))
            {
                if (customizationManager.TryGrantRandomItem(
                        out CustomizationItem grantedItem))
                {
                    return new RewardData(
                        grantedItem.id,
                        reward.DuplicateCompensationDiamonds);
                }

                return GrantCosmeticCompensation(reward);
            }

            CustomizationItem item = customizationManager.GetItem(reward.CosmeticItemId);
            if (item == null) return null;

            if (customizationManager.IsOwned(item))
                return GrantCosmeticCompensation(reward);

            return customizationManager.GrantItem(item.id) ? reward : null;
        }

        private static RewardData GrantCosmeticCompensation(
            RewardData reward)
        {
            int compensation = Mathf.Max(
                0,
                reward.DuplicateCompensationDiamonds);
            if (compensation <= 0) return null;

            IslandManager.Instance.AddDiamonds(compensation);
            return new RewardData(RewardType.Diamonds, compensation);
        }
    }
}
