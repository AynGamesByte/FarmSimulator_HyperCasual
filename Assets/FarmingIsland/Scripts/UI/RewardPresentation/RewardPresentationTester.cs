using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class RewardPresentationTester : MonoBehaviour
    {
        [Header("Simple Rewards")]
        [SerializeField] private RewardData coinsReward = new RewardData(RewardType.Coins, 100);
        [SerializeField] private RewardData diamondsReward = new RewardData(RewardType.Diamonds, 10);

        [Header("Configured Rewards")]
        [SerializeField] private RewardData boosterReward = new RewardData();
        [SerializeField] private RewardData cosmeticReward = new RewardData();
        [SerializeField] private ChestData chestReward;

        public void TestCoins()
        {
            PresentReward(coinsReward, RewardType.Coins, nameof(TestCoins));
        }

        public void TestDiamonds()
        {
            PresentReward(diamondsReward, RewardType.Diamonds, nameof(TestDiamonds));
        }

        public void TestBooster()
        {
            PresentReward(boosterReward, RewardType.Booster, nameof(TestBooster));
        }

        public void TestCosmetic()
        {
            PresentReward(cosmeticReward, RewardType.CosmeticItem, nameof(TestCosmetic));
        }

        public void TestChest()
        {
            if (chestReward == null)
            {
                Debug.LogWarning("RewardPresentationTester: Chest Reward is not assigned.");
                return;
            }

            if (ChestManager.Instance != null)
            {
                ChestManager.Instance.OpenChest(chestReward);
                return;
            }

            if (!RewardPresentationManager.PresentChestAndGrant(chestReward))
                Debug.LogWarning("RewardPresentationTester: Chest reward could not be presented.");
        }

        private void PresentReward(RewardData reward, RewardType expectedType, string methodName)
        {
            if (reward == null || !reward.IsValid)
            {
                Debug.LogWarning($"RewardPresentationTester: invalid reward for {methodName}.");
                return;
            }

            if (reward.Type != expectedType)
            {
                Debug.LogWarning($"RewardPresentationTester: {methodName} expects {expectedType}, but reward type is {reward.Type}.");
                return;
            }

            RewardPresentationManager.GrantAndPresent(reward);
        }
    }
}
