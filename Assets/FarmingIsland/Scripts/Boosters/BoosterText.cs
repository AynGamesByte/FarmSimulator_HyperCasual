using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class BoosterText
    {
        public static string GetName(BoosterType type)
        {
            switch (type)
            {
                case BoosterType.OrderIncome:
                    return LocalizationManager.Tr("booster.order_income", "\u0434\u043e\u0445\u043e\u0434 \u0441 \u0437\u0430\u043a\u0430\u0437\u043e\u0432");

                case BoosterType.CropGrowth:
                    return LocalizationManager.Tr("booster.crop_growth", "\u0440\u043e\u0441\u0442 \u0440\u0430\u0441\u0442\u0435\u043d\u0438\u0439");

                case BoosterType.PlayerSpeed:
                    return LocalizationManager.Tr("booster.player_speed", "\u0441\u043a\u043e\u0440\u043e\u0441\u0442\u044c \u0438\u0433\u0440\u043e\u043a\u0430");

                default:
                    return LocalizationManager.Tr("booster.default", "\u0431\u0443\u0441\u0442\u0435\u0440");
            }
        }

        public static string FormatMultiplier(float multiplier)
        {
            if (multiplier >= 2f)
                return $"x{multiplier:0.#}";

            int percent = Mathf.RoundToInt((multiplier - 1f) * 100f);
            return percent > 0 ? $"+{percent}%" : "x1";
        }

        public static string FormatDuration(float seconds)
        {
            int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            int minutes = totalSeconds / 60;
            int remainingSeconds = totalSeconds % 60;

            return $"{minutes}:{remainingSeconds:00}";
        }
    }
}
