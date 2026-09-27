using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class RewardPresentationTester : MonoBehaviour
    {
        [Header("Simple Rewards")]
        [SerializeField] private RewardData coinsReward = new RewardData(RewardType.Coins, 100);
        [SerializeField] private RewardData diamondsReward = new RewardData(RewardType.Diamonds, 100);

        [Header("Configured Rewards")]
        [SerializeField] private RewardData itemReward = new RewardData();
        [SerializeField] private RewardData experienceReward = new RewardData(RewardType.Experience, 25);
        [SerializeField] private RewardData cosmeticReward = new RewardData();

        private void Awake()
        {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            gameObject.SetActive(false);
#endif
        }

        public void TestCoins()
        {
            PresentReward(coinsReward, RewardType.Coins, nameof(TestCoins));
        }

        public void TestDiamonds()
        {
            PresentReward(diamondsReward, RewardType.Diamonds, nameof(TestDiamonds));
            IslandManager islandManager = IslandManager.Instance;
            if (islandManager == null) return;

            islandManager.Coin += 1000;
            islandManager.AddCoreResource(CoreResourceCatalog.Wood, 500);
            islandManager.AddCoreResource(CoreResourceCatalog.Stone, 500);
            islandManager.AddCoreResource(CoreResourceCatalog.Plank, 500);
            islandManager.AddCoreResource(CoreResourceCatalog.Brick, 500);
            islandManager.SaveGameNow();
        }

        public void TestItem()
        {
            PresentReward(itemReward, RewardType.Item, nameof(TestItem));
        }

        public void TestExperience()
        {
            PresentReward(experienceReward, RewardType.Experience, nameof(TestExperience));
        }

        public void TestCosmetic()
        {
            PresentReward(cosmeticReward, RewardType.CosmeticItem, nameof(TestCosmetic));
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
