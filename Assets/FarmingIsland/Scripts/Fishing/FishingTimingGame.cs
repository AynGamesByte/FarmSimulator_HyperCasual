using System;

namespace CryingSnow.FarmingIsland
{
    /// <summary>Frame-rate independent fishing rules, shared by the UI and gameplay.</summary>
    public sealed class FishingTimingGame
    {
        private const double SweepDurationAfterStrike = 0.95;

        public enum StrikeResult { Ignored, Hit, Miss }

        public readonly struct CatchZone
        {
            public readonly float Start;
            public readonly float End;
            public CatchZone(float start, float end) { Start = start; End = end; }
        }

        private readonly Random random;
        private readonly CatchZone[] zones = new CatchZone[4];
        private readonly bool[] usedZones = new bool[4];
        private readonly double passiveSeconds;
        private readonly double minimumSweepSeconds;
        private double sweepSeconds;
        private readonly float hitGain;
        private readonly float missLoss;
        private double progress;
        private double sweepTime;
        private double cooldown;

        public float Progress => (float)progress;
        public float Cursor => MovingRight
            ? (float)(sweepTime / sweepSeconds)
            : 1f - (float)(sweepTime / sweepSeconds);
        public bool MovingRight => (Sweep & 1) == 0;
        public bool IsCaught => progress >= 1.0;
        public int ZoneCount { get; private set; }
        public int Sweep { get; private set; }
        public float SecondsRemaining => (float)((1.0 - progress) * passiveSeconds);
        public float HitGain => hitGain;
        public float MissLoss => missLoss;

        public FishingTimingGame(int seed, float passiveCatchSeconds = 24f,
            float sweepDuration = 3.2f, float successfulStrikeGain = 0.12f,
            float missedStrikeLoss = 0.08f)
        {
            random = new Random(seed);
            passiveSeconds = Math.Max(1f, passiveCatchSeconds);
            sweepSeconds = Math.Max(1f, sweepDuration);
            minimumSweepSeconds = Math.Max(1.0, sweepSeconds * 0.5);
            hitGain = Clamp01(successfulStrikeGain);
            missLoss = Clamp01(missedStrikeLoss);
            GenerateZones();
        }

        public CatchZone GetZone(int index) => zones[index];
        public bool IsZoneUsed(int index) => usedZones[index];

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || IsCaught) return;
            progress = Math.Min(1.0, progress + deltaTime / passiveSeconds);
            cooldown = Math.Max(0.0, cooldown - deltaTime);
            sweepTime += deltaTime;
            while (sweepTime >= sweepSeconds)
            {
                sweepTime -= sweepSeconds;
                Sweep++;
                // Keep this fish's windows fixed; re-arm them on each return trip.
                Array.Clear(usedZones, 0, usedZones.Length);
            }
        }

        public StrikeResult Strike()
        {
            if (IsCaught || cooldown > 0.0) return StrikeResult.Ignored;
            cooldown = 0.22;
            for (int i = 0; i < ZoneCount; i++)
            {
                if (Cursor < zones[i].Start || Cursor > zones[i].End) continue;
                // A green window can only reward one strike per pass.
                if (usedZones[i]) return StrikeResult.Ignored;
                usedZones[i] = true;
                progress = Math.Min(1.0, progress + hitGain);
                SpeedUpCursor();
                return StrikeResult.Hit;
            }

            progress = Math.Max(0.0, progress - missLoss);
            SpeedUpCursor();
            return StrikeResult.Miss;
        }

        private void SpeedUpCursor()
        {
            double nextSweepSeconds = Math.Max(minimumSweepSeconds,
                sweepSeconds * SweepDurationAfterStrike);
            sweepTime *= nextSweepSeconds / sweepSeconds;
            sweepSeconds = nextSweepSeconds;
        }

        private void GenerateZones()
        {
            ZoneCount = random.Next(2, 5);
            float cellWidth = 0.86f / ZoneCount;
            for (int i = 0; i < ZoneCount; i++)
            {
                // Leave room to turn around at either end of the bar.
                float width = 0.065f + (float)random.NextDouble() * 0.02f;
                float start = 0.07f + i * cellWidth
                    + (cellWidth - width) * (0.15f + (float)random.NextDouble() * 0.7f);
                zones[i] = new CatchZone(start, start + width);
                usedZones[i] = false;
            }
        }

        private static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
    }
}
