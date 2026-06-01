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
                    return "доход с заказов";

                case BoosterType.CropGrowth:
                    return "рост растений";

                case BoosterType.PlayerSpeed:
                    return "скорость игрока";

                default:
                    return "бустер";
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
