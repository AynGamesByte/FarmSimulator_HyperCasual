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

                case RewardType.Item:
                    return LocalizationManager.TrFormat(
                        "reward.item_format",
                        reward.Amount.ToAbbreviatedString(),
                        reward.Item != null ? reward.Item.DisplayName : "");

                case RewardType.Experience:
                    return LocalizationManager.TrFormat(
                        "reward.experience_format",
                        reward.Amount.ToAbbreviatedString());

                case RewardType.CosmeticItem:
                    if (string.IsNullOrWhiteSpace(reward.CosmeticItemId))
                    {
                        return LocalizationManager.Tr(
                            "reward.random_cosmetic",
                            "\u0421\u043b\u0443\u0447\u0430\u0439\u043d\u0430\u044f \u043a\u043e\u0441\u043c\u0435\u0442\u0438\u043a\u0430");
                    }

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
