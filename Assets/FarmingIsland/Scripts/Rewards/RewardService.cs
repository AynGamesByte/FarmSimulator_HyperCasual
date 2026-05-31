using System.Collections.Generic;

namespace CryingSnow.FarmingIsland
{
    public static class RewardService
    {
        public static void Grant(RewardData reward)
        {
            if (reward == null || !reward.IsValid || IslandManager.Instance == null) return;

            switch (reward.Type)
            {
                case RewardType.Coins:
                    IslandManager.Instance.Coin += reward.Amount;
                    break;

                case RewardType.Diamonds:
                    IslandManager.Instance.AddDiamonds(reward.Amount);
                    break;
            }
        }

        public static void Grant(IReadOnlyList<RewardData> rewards)
        {
            if (rewards == null) return;

            for (int i = 0; i < rewards.Count; i++)
                Grant(rewards[i]);
        }
    }
}
