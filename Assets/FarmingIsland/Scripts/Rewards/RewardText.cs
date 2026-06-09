namespace CryingSnow.FarmingIsland
{
    public static class RewardText
    {
        public static string Format(RewardData reward)
        {
            if (reward == null || !reward.IsValid) return "";

            switch (reward.Type)
            {
                case RewardType.Coins:
                    return LocalizationManager.TrFormat("reward.coins_format", reward.Amount.ToAbbreviatedString());

                case RewardType.Diamonds:
                    return LocalizationManager.TrFormat("reward.diamonds_format", reward.Amount.ToAbbreviatedString());

                case RewardType.Booster:
                    return LocalizationManager.TrFormat(
                        "reward.booster_format",
                        BoosterText.FormatMultiplier(reward.BoosterMultiplier),
                        BoosterText.GetName(reward.BoosterType),
                        BoosterText.FormatDuration(reward.BoosterDurationSeconds)
                    );

                case RewardType.Chest:
                    return reward.Chest != null
                        ? reward.Chest.DisplayName
                        : LocalizationManager.Tr("reward.chest", "\u0421\u0443\u043d\u0434\u0443\u043a");

                case RewardType.CosmeticItem:
                    return LocalizationManager.TrFormat("reward.new_item_format", GetCosmeticItemName(reward.CosmeticItemId));

                default:
                    return "";
            }
        }

        private static string GetCosmeticItemName(string itemId)
        {
            CustomizationItem item = CustomizationManager.Instance != null
                ? CustomizationManager.Instance.GetItem(itemId)
                : null;

            return item != null ? item.DisplayName : itemId;
        }
    }
}
