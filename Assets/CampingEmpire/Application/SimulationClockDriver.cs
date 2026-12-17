using System;
using CampingEmpire.Core;

namespace CampingEmpire.Application
{
    public enum SimulationSpeed
    {
        Paused = 0,
        Normal = 1,
        Double = 2,
        Fivefold = 5,
        Tenfold = 10
    }

    /// <summary>Accumulates elapsed real time at the application boundary and lets the host drain minutes within its work budget.</summary>
    public sealed class SimulationClockDriver
    {
        private readonly SimClock clock;
        private readonly long realTimeTicksPerMinute;
        private long accumulatedTicks;
        private SimulationSpeed speed = SimulationSpeed.Normal;

        public long PendingMinutes => accumulatedTicks / realTimeTicksPerMinute;

        public SimulationSpeed Speed
        {
            get => speed;
            set => speed = value switch
            {
                SimulationSpeed.Paused or SimulationSpeed.Normal or SimulationSpeed.Double
                    or SimulationSpeed.Fivefold or SimulationSpeed.Tenfold => value,
                _ => throw new ArgumentOutOfRangeException(nameof(value))
            };
        }

        public SimulationClockDriver(SimClock clock, long realTimeTicksPerMinute = TimeSpan.TicksPerSecond)
        {
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            if (realTimeTicksPerMinute <= 0)
                throw new ArgumentOutOfRangeException(nameof(realTimeTicksPerMinute));

            this.realTimeTicksPerMinute = realTimeTicksPerMinute;
        }

        public void AddFrameSeconds(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));

            // Unity's Mono rounds FromSeconds to milliseconds, losing short frames entirely.
            long ticks = (long)Math.Round(Math.Min(seconds, 1d) * TimeSpan.TicksPerSecond);
            AddElapsed(TimeSpan.FromTicks(ticks));
        }

        public void AddElapsed(TimeSpan elapsed)
        {
            if (elapsed < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(elapsed));

            accumulatedTicks = checked(accumulatedTicks + elapsed.Ticks * (int)speed);
        }

        public bool TryAdvanceMinute()
        {
            if (speed == SimulationSpeed.Paused || accumulatedTicks < realTimeTicksPerMinute)
                return false;

            clock.AdvanceMinute();
            accumulatedTicks -= realTimeTicksPerMinute;
            return true;
        }
    }
}
