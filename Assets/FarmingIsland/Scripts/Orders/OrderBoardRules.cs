using System;

namespace CryingSnow.FarmingIsland
{
    public static class OrderBoardRules
    {
        public static int CalculateReward(
            int unitPrice,
            int amount,
            float rewardMultiplier)
        {
            long marketValue = (long)Math.Max(1, unitPrice)
                * Math.Max(1, amount);
            double safeMultiplier = float.IsNaN(rewardMultiplier)
                || float.IsInfinity(rewardMultiplier)
                    ? 1d
                    : Math.Max(1d, Math.Round(rewardMultiplier, 4));
            double rawReward = Math.Ceiling(
                marketValue * safeMultiplier);
            int roundingStep = rawReward >= 1000d
                ? 50
                : rawReward >= 100d
                    ? 10
                    : 5;
            double rounded = Math.Ceiling(rawReward / roundingStep)
                * roundingStep;
            return rounded >= int.MaxValue
                ? int.MaxValue
                : Math.Max(roundingStep, (int)rounded);
        }

        public static long GetNextRefreshUtcTicks(
            long utcNowTicks,
            float refreshSeconds)
        {
            long safeNow = Math.Max(0L, Math.Min(
                DateTime.MaxValue.Ticks,
                utcNowTicks));
            double safeSeconds = float.IsNaN(refreshSeconds)
                || float.IsInfinity(refreshSeconds)
                    ? 1d
                    : Math.Max(1d, refreshSeconds);
            long durationTicks = (long)Math.Ceiling(
                safeSeconds * TimeSpan.TicksPerSecond);
            return durationTicks >= DateTime.MaxValue.Ticks - safeNow
                ? DateTime.MaxValue.Ticks
                : safeNow + durationTicks;
        }

        public static int GetSecondsUntilRefresh(
            long utcNowTicks,
            long nextRefreshUtcTicks)
        {
            if (nextRefreshUtcTicks <= utcNowTicks)
                return 0;

            long remainingTicks = nextRefreshUtcTicks - utcNowTicks;
            double seconds = Math.Ceiling(
                remainingTicks / (double)TimeSpan.TicksPerSecond);
            return seconds >= int.MaxValue ? int.MaxValue : (int)seconds;
        }
    }
}
