using System;

namespace CampingEmpire.Core
{
    // These numeric stream IDs are part of the seeded replay contract.
    public enum RandomStreamId : ulong
    {
        Weather = 1,
        GuestDemand = 2,
        GuestBehavior = 3,
        Staff = 4,
        Incidents = 5
    }

    public sealed class SimulationRandom
    {
        private const ulong Increment = 0x9E3779B97F4A7C15UL;

        public ulong State { get; private set; }

        private SimulationRandom(ulong state) => State = state;

        public static SimulationRandom ForSubsystem(ulong worldSeed, RandomStreamId subsystem)
        {
            if (!Enum.IsDefined(typeof(RandomStreamId), subsystem))
                throw new ArgumentOutOfRangeException(nameof(subsystem));

            return new SimulationRandom(Mix(worldSeed ^ unchecked((ulong)subsystem * Increment)));
        }

        public static SimulationRandom Restore(ulong state) => new SimulationRandom(state);

        public ulong NextUInt64()
        {
            State = unchecked(State + Increment);
            return Mix(State);
        }

        public int NextInt(int exclusiveMaximum)
        {
            if (exclusiveMaximum <= 0)
                throw new ArgumentOutOfRangeException(nameof(exclusiveMaximum));

            ulong bound = (ulong)exclusiveMaximum;
            // Discard the incomplete bucket so every result has the same number of inputs.
            ulong threshold = unchecked(0UL - bound) % bound;
            ulong value = NextUInt64();
            while (value < threshold)
                value = NextUInt64();

            return (int)(value % bound);
        }

        // SplitMix64 output function by Sebastiano Vigna (public domain).
        private static ulong Mix(ulong value)
        {
            unchecked
            {
                value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
                value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
                return value ^ (value >> 31);
            }
        }
    }
}
