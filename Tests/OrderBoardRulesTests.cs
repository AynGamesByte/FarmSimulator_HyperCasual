using System;
using CryingSnow.FarmingIsland;

internal static class OrderBoardRulesTests
{
    private static int checks;

    private static void Main()
    {
        Check(OrderBoardRules.CalculateReward(5, 20, 1.6f) == 160,
            "reward is exactly 60 percent above a normal 100-coin sale");
        Check(OrderBoardRules.CalculateReward(11, 18, 1.6f) == 320,
            "reward rounds upward without dropping below 60 percent");
        Check(OrderBoardRules.CalculateReward(int.MaxValue, int.MaxValue, 1.6f)
            == int.MaxValue, "reward saturates instead of overflowing");

        long now = new DateTime(2026, 9, 14, 12, 0, 0, DateTimeKind.Utc).Ticks;
        long next = OrderBoardRules.GetNextRefreshUtcTicks(now, 60f);
        Check(next - now == TimeSpan.TicksPerMinute,
            "next batch is scheduled for one minute");
        Check(OrderBoardRules.GetSecondsUntilRefresh(now, next) == 60,
            "fresh timer displays 60 seconds");
        Check(OrderBoardRules.GetSecondsUntilRefresh(
            now + TimeSpan.TicksPerSecond * 59 + 1, next) == 1,
            "timer rounds the remaining fraction upward");
        Check(OrderBoardRules.GetSecondsUntilRefresh(next, next) == 0,
            "expired timer is due");
        Check(OrderBoardRules.GetNextRefreshUtcTicks(
            DateTime.MaxValue.Ticks - 1, 60f) == DateTime.MaxValue.Ticks,
            "schedule handles corrupt or extreme clock values");
        Check(OrderBoardRules.CalculateReward(10, 10, float.NaN) == 100,
            "invalid multiplier falls back safely");

        Console.WriteLine("ORDER_BOARD_RULES_CHECKS_PASSED: " + checks);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("FAIL: " + message);

        checks++;
        Console.WriteLine("PASS: " + message);
    }
}
