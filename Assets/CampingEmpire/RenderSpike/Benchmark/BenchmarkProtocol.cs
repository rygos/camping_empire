using System;
using System.Collections.Generic;
using System.Linq;

namespace CampingEmpire.RenderSpike.Benchmark
{
    // Pure data and statistics shared by native benchmark tooling. No Unity dependencies.
    public static class BenchmarkProtocol
    {
        public const int WarmupSeconds = 60;
        public const int MeasurementSeconds = 120;
        public const int Repetitions = 3;
        public const int RouteSeconds = 60;
        public const int SegmentCount = 4;
        public const string RouteRevision = "day-night-interior-rain-v1";
        public const int Seed = 417;

        public readonly struct Run
        {
            public readonly int Width;
            public readonly int Height;
            public readonly int Repetition;

            public Run(int width, int height, int repetition)
            {
                if ((width != 2560 && width != 3440) || height != 1440)
                    throw new ArgumentOutOfRangeException(nameof(width));
                if (repetition < 1 || repetition > Repetitions)
                    throw new ArgumentOutOfRangeException(nameof(repetition));
                Width = width;
                Height = height;
                Repetition = repetition;
            }
        }

        public static IEnumerable<Run> Runs()
        {
            // Alternating resolution reduces systematic order/temperature bias.
            for (int repeat = 1; repeat <= Repetitions; repeat++)
            {
                bool reversed = repeat % 2 == 0;
                yield return new Run(reversed ? 3440 : 2560, 1440, repeat);
                yield return new Run(reversed ? 2560 : 3440, 1440, repeat);
            }
        }

        // Half-open windows: no overlap, no warmup samples in the measured interval.
        public static bool IsMeasurementTime(double elapsedSeconds)
            => elapsedSeconds >= WarmupSeconds && elapsedSeconds < WarmupSeconds + MeasurementSeconds;

        public static int RouteSegment(double elapsedSeconds)
        {
            if (double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds) || elapsedSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            return (int)(elapsedSeconds % RouteSeconds / (RouteSeconds / (double)SegmentCount));
        }

        public readonly struct Distribution
        {
            public readonly int Count;
            public readonly double P50;
            public readonly double P95;
            public readonly double P99;
            public readonly double Maximum;

            public Distribution(int count, double p50, double p95, double p99, double maximum)
            {
                Count = count;
                P50 = p50;
                P95 = p95;
                P99 = p99;
                Maximum = maximum;
            }
        }

        // Zero bytes are a valid observation. Null denotes an unavailable sample.
        public sealed class AllocationSeries
        {
            public int Observations { get; private set; }
            public int Count { get; private set; }
            public long TotalBytes { get; private set; }
            public long PeakBytes { get; private set; }
            public bool Available => Count > 0;
            public bool Complete => Observations > 0 && Count == Observations;

            public void Add(long? bytes)
            {
                if (bytes.HasValue && bytes.Value < 0)
                    throw new ArgumentOutOfRangeException(nameof(bytes));
                // Compute checked values before mutating, including on overflow.
                int observations = checked(Observations + 1);
                int count = bytes.HasValue ? checked(Count + 1) : Count;
                long total = bytes.HasValue ? checked(TotalBytes + bytes.Value) : TotalBytes;
                Observations = observations;
                Count = count;
                TotalBytes = total;
                if (bytes.HasValue) PeakBytes = Math.Max(PeakBytes, bytes.Value);
            }
        }

        // A full recorder cannot prove that there were no additional events.
        // Zero is valid only after the actual recorder passed its positive probe.
        public static long? BoundedEventCount(int count, int capacity)
            => capacity > 0 && count >= 0 && count < capacity ? (long?)count : null;

        // A non-wrapping recorder makes freshness explicit. Skip a gap rather than
        // attach a stale or ambiguous sample to a wall-frame observation.
        public static bool IsFreshAllocationSample(int previousCount, int currentCount, int capacity)
            => capacity > 0 && previousCount >= 0 && currentCount > 0 &&
                currentCount < capacity && currentCount - previousCount == 1;

        // Nearest rank over actual samples (no averaging of percentiles, no silent filtering).
        // A missing/unavailable timing is represented by an absent series, never a zero duration.
        public static Distribution SummarizeMilliseconds(IEnumerable<double> values)
        {
            if (values == null)
                throw new ArgumentNullException(nameof(values));
            double[] sorted = values.ToArray();
            if (sorted.Length == 0 || sorted.Any(v => double.IsNaN(v) || double.IsInfinity(v) || v <= 0))
                throw new ArgumentException("Expected a complete series of positive finite timings.", nameof(values));
            Array.Sort(sorted);
            double At(double percentile) => sorted[(int)Math.Ceiling(percentile * sorted.Length) - 1];
            return new Distribution(sorted.Length, At(.5), At(.95), At(.99), sorted[sorted.Length - 1]);
        }
    }
}
