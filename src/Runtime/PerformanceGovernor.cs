using System;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Infrastructure;
using Rage;

namespace ApexPatrol.Runtime
{
    internal sealed class PerformanceGovernor
    {
        private readonly PatrolSettings options;
        private int healthySamples;
        private long lastSlowReport;
        private long lastSpawnUtcTicks;
        internal bool UnderPressure { get; private set; }
        internal PerformanceGovernor(PatrolSettings options) { this.options = options; }

        internal void Sample()
        {
            if (!options.EnablePerformanceProtection)
            { UnderPressure = false; healthySamples = 0; return; }
            float fps = Game.FrameRate;
            if (float.IsNaN(fps) || float.IsInfinity(fps) || fps <= 1f ||
                CommonServices.UnderPressure(true, fps, options.LowFpsThreshold))
            { UnderPressure = true; healthySamples = 0; return; }
            if (UnderPressure && ++healthySamples >= 3)
            { UnderPressure = false; healthySamples = 0; }
        }

        internal int SleepMilliseconds { get { return options.TickIntervalMs * (UnderPressure ? 2 : 1); } }

        internal bool CanSpawnNow(int baseCooldownSeconds = 15, int activeEntities = 0)
        {
            int maxEntities = Math.Max(4, options.MaxOwnedEntities);
            if (activeEntities >= maxEntities)
                return false;

            if (UnderPressure && activeEntities >= Math.Max(2, maxEntities / 2))
                return false;

            double effectiveSeconds = baseCooldownSeconds * (UnderPressure ? 2.0 : 1.0);
            if (lastSpawnUtcTicks == 0)
                return true;

            double elapsedSeconds = (DateTime.UtcNow.Ticks - lastSpawnUtcTicks) / (double)TimeSpan.TicksPerSecond;
            return elapsedSeconds >= effectiveSeconds;
        }

        internal void RecordSpawn()
        {
            lastSpawnUtcTicks = DateTime.UtcNow.Ticks;
        }

        internal void ObserveCycle(long started)
        {
            long now = Stopwatch.GetTimestamp();
            double elapsedMs = (now - started) * 1000.0 / Stopwatch.Frequency;
            if (elapsedMs < 40 ||
                (lastSlowReport != 0 && now - lastSlowReport < 30L * Stopwatch.Frequency)) return;
            lastSlowReport = now;
            Game.LogTrivial("[ApexPatrol] Slow duty cycle: " + elapsedMs.ToString("F1") + " ms.");
        }
    }
}
