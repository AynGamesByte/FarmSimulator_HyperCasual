using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class QuestStep
    {
        [SerializeField] private QuestType type;
        [SerializeField] private string title;
        [SerializeField, Min(1)] private int targetAmount = 1;
        [SerializeField, Min(0)] private int rewardCoins;

        public QuestType Type => type;
        public string Title => title;
        public int TargetAmount => targetAmount;
        public int RewardCoins => rewardCoins;

        public QuestStep(QuestType type, string title, int targetAmount, int rewardCoins)
        {
            this.type = type;
            this.title = title;
            this.targetAmount = Mathf.Max(1, targetAmount);
            this.rewardCoins = Mathf.Max(0, rewardCoins);
        }
    }
}
