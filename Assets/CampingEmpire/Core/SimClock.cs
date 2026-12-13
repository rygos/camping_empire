using System;

namespace CampingEmpire.Core
{
    /// <summary>Scenario-local calendar and its exact, restorable minute counter.</summary>
    public sealed class SimClock
    {
        private readonly long maximumElapsedMinutes;

        public DateTime ScenarioEpoch { get; }
        public long ElapsedMinutes { get; private set; }
        public DateTime CalendarTime => ScenarioEpoch.AddTicks(ElapsedMinutes * TimeSpan.TicksPerMinute);

        public SimClock(DateTime scenarioEpoch, long elapsedMinutes = 0)
        {
            if (scenarioEpoch.Kind != DateTimeKind.Unspecified || scenarioEpoch.Ticks % TimeSpan.TicksPerMinute != 0)
                throw new ArgumentException("The scenario epoch must be a local calendar minute without a time zone.", nameof(scenarioEpoch));

            maximumElapsedMinutes = (DateTime.MaxValue.Ticks - scenarioEpoch.Ticks) / TimeSpan.TicksPerMinute;
            if (elapsedMinutes < 0 || elapsedMinutes > maximumElapsedMinutes)
                throw new ArgumentOutOfRangeException(nameof(elapsedMinutes));

            ScenarioEpoch = scenarioEpoch;
            ElapsedMinutes = elapsedMinutes;
        }

        public void AdvanceMinute()
        {
            if (ElapsedMinutes == maximumElapsedMinutes)
                throw new InvalidOperationException("The simulation calendar has reached its last representable minute.");

            ElapsedMinutes++;
        }
    }
}
