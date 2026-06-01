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
                    return $"+{reward.Amount.ToAbbreviatedString()} монет";

                case RewardType.Diamonds:
                    return $"+{reward.Amount.ToAbbreviatedString()} алмазов";

                case RewardType.Booster:
                    return $"{BoosterText.FormatMultiplier(reward.BoosterMultiplier)} {BoosterText.GetName(reward.BoosterType)} на {BoosterText.FormatDuration(reward.BoosterDurationSeconds)}";

                case RewardType.Chest:
                    return reward.Chest != null ? reward.Chest.DisplayName : "сундук";

                case RewardType.CosmeticItem:
                    return $"\u041D\u043E\u0432\u044B\u0439 \u043F\u0440\u0435\u0434\u043C\u0435\u0442: {GetCosmeticItemName(reward.CosmeticItemId)}";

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
