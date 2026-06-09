using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class RewardPresentationViewData
    {
        public RewardData Reward { get; }
        public Sprite Icon { get; }
        public string TitleText { get; }
        public string AmountText { get; }
        public RewardRarity Rarity { get; }
        public RewardFlyTargetType TargetType { get; }

        public RewardPresentationViewData(RewardData reward, Sprite icon, string titleText, string amountText, RewardRarity rarity, RewardFlyTargetType targetType)
        {
            Reward = reward;
            Icon = icon;
            TitleText = titleText;
            AmountText = amountText;
            Rarity = rarity;
            TargetType = targetType;
        }
    }
}
