using System;
using CryingSnow.FarmingIsland;

internal static class FishingTimingGameTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    public static int Main()
    {
        foreach (int fps in new[] { 30, 60, 144 })
        {
            var game = new FishingTimingGame(12);
            int frames = 0;
            while (!game.IsCaught && frames < fps * 25)
            {
                game.Tick(1f / fps);
                frames++;
            }
            Check(Math.Abs((double)frames / fps - 24) <= 1.1 / fps,
                "Passive fishing must finish at 24 seconds at " + fps + " fps.");
        }
        Console.WriteLine("PASS: passive catch at 24 seconds, 30/60/144 fps");

        var paused = new FishingTimingGame(11);
        paused.Tick(0f);
        paused.Tick(-1f);
        Check(paused.Progress == 0 && paused.Cursor == 0, "Paused time must not advance fishing.");

        for (int seed = 0; seed < 200; seed++)
        {
            var game = new FishingTimingGame(seed);
            int initialCount = game.ZoneCount;
            var initialZones = new FishingTimingGame.CatchZone[initialCount];
            for (int i = 0; i < initialCount; i++) initialZones[i] = game.GetZone(i);
            for (int pass = 0; pass < 25; pass++)
            {
                Check(game.ZoneCount >= 2 && game.ZoneCount <= 4, "Require two to four windows.");
                Check(game.ZoneCount == initialCount, "Window count must stay fixed for this fish.");
                float previousEnd = 0f;
                for (int i = 0; i < game.ZoneCount; i++)
                {
                    var zone = game.GetZone(i);
                    Check(zone.Start > previousEnd && zone.End < 1 && zone.End > zone.Start,
                        "Windows must be nonoverlapping and inside the track.");
                    Check(zone.Start == initialZones[i].Start && zone.End == initialZones[i].End,
                        "Window positions must not change on either travel direction.");
                    previousEnd = zone.End;
                }
                game.Tick(3.2f);
            }
        }
        Console.WriteLine("PASS: 200 catches keep their two to four windows fixed across 5,000 passes");

        var turning = new FishingTimingGame(12, sweepDuration: 4f);
        turning.Tick(3.99f);
        Check(turning.MovingRight && turning.Cursor > 0.99f, "Cursor must approach the right edge.");
        turning.Tick(0.02f);
        Check(!turning.MovingRight && turning.Cursor > 0.99f, "Turn right without wrapping to the left edge.");
        turning.Tick(1f);
        Check(Math.Abs(turning.Cursor - 0.7475f) < 0.0001f, "Cursor must travel left after turning.");
        turning.Tick(2.98f);
        Check(!turning.MovingRight && turning.Cursor < 0.01f, "Cursor must approach the left edge.");
        turning.Tick(0.02f);
        Check(turning.MovingRight && turning.Cursor < 0.01f, "Turn left without wrapping to the right edge.");
        turning.Tick(12f);
        Check(!turning.MovingRight && turning.Cursor > 0.99f, "A long frame must preserve direction and position.");

        var nextFish = new FishingTimingGame(13);
        var previousFish = new FishingTimingGame(12);
        Check(nextFish.GetZone(0).Start != previousFish.GetZone(0).Start,
            "A new random seed must produce a fresh layout for the next fish.");
        Console.WriteLine("PASS: continuous turns at both ends, long frames and fresh layouts for new fish");

        var hit = new FishingTimingGame(5, sweepDuration: 10f);
        var first = hit.GetZone(0);
        hit.Tick((first.Start + first.End) * 5f);
        float before = hit.Progress;
        float cursorBeforeStrike = hit.Cursor;
        Check(hit.Strike() == FishingTimingGame.StrikeResult.Hit, "Green window must reward a strike.");
        Check(Math.Abs(hit.Progress - before - 0.12f) < 0.00001, "Hit must add twelve percent.");
        Check(Math.Abs(hit.Cursor - cursorBeforeStrike) < 0.00001f,
            "Accelerating after a hook must not jump the cursor.");
        Check(hit.Strike() == FishingTimingGame.StrikeResult.Ignored, "Duplicate input must be ignored.");
        hit.Tick(0.23f);
        before = hit.Progress;
        Check(hit.Strike() == FishingTimingGame.StrikeResult.Ignored && hit.Progress == before,
            "A used window cannot grant another reward after the cooldown.");
        hit.Tick(9.5f - (first.Start + first.End) * 4.75f - 0.23f + 0.001f);
        Check(!hit.MovingRight && !hit.IsZoneUsed(0), "Turning must re-arm the same windows.");
        hit.Tick((1f - (first.Start + first.End) * 0.5f) * 9.5f - 0.001f);
        before = hit.Progress;
        Check(hit.Strike() == FishingTimingGame.StrikeResult.Hit
            && Math.Abs(hit.Progress - before - 0.12f) < 0.00001,
            "The same window must reward a well-timed strike on the return trip.");

        var miss = new FishingTimingGame(20);
        Check(miss.Strike() == FishingTimingGame.StrikeResult.Miss && miss.Progress == 0,
            "An early miss must clamp to zero, without ending the catch.");
        miss.Tick(3f);
        before = miss.Progress;
        Check(miss.Strike() == FishingTimingGame.StrikeResult.Miss, "Outside green must miss.");
        Check(Math.Abs(miss.Progress - before + 0.08f) < 0.00001, "Miss must remove eight percent.");
        miss.Tick(24f);
        Check(miss.IsCaught && miss.Progress == 1, "Passive catch must recover after a miss.");
        Check(miss.Strike() == FishingTimingGame.StrikeResult.Ignored, "Finished games reject input.");
        var normalSweep = new FishingTimingGame(20, sweepDuration: 4f);
        var fasterSweep = new FishingTimingGame(20, sweepDuration: 4f);
        normalSweep.Tick(0.02f);
        fasterSweep.Tick(0.02f);
        cursorBeforeStrike = fasterSweep.Cursor;
        Check(fasterSweep.Strike() == FishingTimingGame.StrikeResult.Miss,
            "An early hook outside a window must count as a miss.");
        Check(Math.Abs(fasterSweep.Cursor - cursorBeforeStrike) < 0.00001f,
            "A missed hook must not jump the cursor.");
        normalSweep.Tick(1f);
        fasterSweep.Tick(1f);
        Check(fasterSweep.Cursor > normalSweep.Cursor,
            "An accepted hook must make the cursor move faster.");
        Console.WriteLine("PASS: hit, miss, cursor acceleration, cooldown and completion");

        double total = 0;
        for (int seed = 0; seed < 100; seed++)
        {
            var game = new FishingTimingGame(seed);
            int frames = 0;
            while (!game.IsCaught && frames < 60 * 30)
            {
                for (int i = 0; i < game.ZoneCount; i++)
                {
                    var zone = game.GetZone(i);
                    if (!game.IsZoneUsed(i) && game.Cursor >= zone.Start && game.Cursor <= zone.End)
                        game.Strike();
                }
                game.Tick(1f / 60f);
                frames++;
            }
            Check(game.IsCaught && frames < 60 * 20, "Accurate hooking should be much faster than passive fishing.");
            total += frames / 60.0;
        }
        Console.WriteLine("PASS: accurate catches average " + (total / 100).ToString("F2") + " seconds over 100 fish");

        var spam = new FishingTimingGame(123);
        for (int i = 0; i < 60 * 12; i++)
        {
            spam.Strike();
            spam.Tick(1f / 60f);
        }
        Check(!spam.IsCaught, "Button mashing must not outperform well-timed strikes.");
        var upgraded = new FishingTimingGame(5, sweepDuration: 10f,
            successfulStrikeGain: 0.24f, missedStrikeLoss: 0.04f);
        var upgradedZone = upgraded.GetZone(0);
        upgraded.Tick((upgradedZone.Start + upgradedZone.End) * 5f);
        before = upgraded.Progress;
        upgraded.Strike();
        Check(Math.Abs(upgraded.Progress - before - 0.24f) < 0.00001 && upgraded.MissLoss == 0.04f,
            "Rod bonuses must improve accurate hooks and reduce miss penalties.");
        Console.WriteLine("PASS: spam resistance and rod modifiers");
        return 0;
    }
}
