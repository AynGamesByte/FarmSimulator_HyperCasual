using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class RewardPresentationViewData
    {
        public RewardData Reward { get; }
        public Sprite Icon { get; }
        public string AmountText { get; }
        public RewardFlyTargetType TargetType { get; }

        public RewardPresentationViewData(RewardData reward, Sprite icon, string amountText, RewardFlyTargetType targetType)
        {
            Reward = reward;
            Icon = icon;
            AmountText = amountText;
            TargetType = targetType;
        }
    }
}
