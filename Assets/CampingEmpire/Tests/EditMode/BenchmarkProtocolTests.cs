using System;
using System.Linq;
using CampingEmpire.RenderSpike.Benchmark;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class BenchmarkProtocolTests
    {
        [Test]
        public void MatrixHasThreeRunsPerResolution()
        {
            var runs = BenchmarkProtocol.Runs().ToArray();
            Assert.That(runs.Length, Is.EqualTo(6));
            Assert.That(runs.GroupBy(r => r.Width).Select(g => g.Count()), Is.EqualTo(new[] { 3, 3 }));
            Assert.That(runs.Select(r => r.Width), Is.EqualTo(new[] { 2560, 3440, 3440, 2560, 2560, 3440 }));
            Assert.That(runs.All(r => r.Height == 1440), Is.True);
            Assert.That(BenchmarkProtocol.MeasurementSeconds, Is.EqualTo(120));
            Assert.That(BenchmarkProtocol.WarmupSeconds, Is.EqualTo(60));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BenchmarkProtocol.Run(1920, 1080, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BenchmarkProtocol.Run(2560, 1440, 4));
        }

        [TestCase(59.999, false)]
        [TestCase(60d, true)]
        [TestCase(179.999, true)]
        [TestCase(180d, false)]
        public void WarmupAndMeasurementWindowsAreDisjoint(double elapsed, bool expected)
        {
            Assert.That(BenchmarkProtocol.IsMeasurementTime(elapsed), Is.EqualTo(expected));
        }

        [TestCase(0d, 0)]
        [TestCase(14.999d, 0)]
        [TestCase(15d, 1)]
        [TestCase(30d, 2)]
        [TestCase(45d, 3)]
        [TestCase(60d, 0)]
        [TestCase(179d, 3)]
        public void RouteRepeatsEveryMinute(double elapsed, int segment)
        {
            Assert.That(BenchmarkProtocol.RouteSegment(elapsed), Is.EqualTo(segment));
        }

        [Test]
        public void PercentilesUseNearestRankWithoutMutatingInput()
        {
            var samples = Enumerable.Range(1, 100).Reverse().Select(i => (double)i).ToArray();
            var stats = BenchmarkProtocol.SummarizeMilliseconds(samples);
            Assert.That(stats.Count, Is.EqualTo(100));
            Assert.That(stats.P50, Is.EqualTo(50));
            Assert.That(stats.P95, Is.EqualTo(95));
            Assert.That(stats.P99, Is.EqualTo(99));
            Assert.That(stats.Maximum, Is.EqualTo(100));
            Assert.That(samples[0], Is.EqualTo(100));
        }

        [Test]
        public void IncompleteOrInvalidTimingsAreRejected()
        {
            Assert.Throws<ArgumentException>(() => BenchmarkProtocol.SummarizeMilliseconds(Array.Empty<double>()));
            foreach (double value in new[] { 0d, -1d, double.NaN, double.PositiveInfinity })
                Assert.Throws<ArgumentException>(() => BenchmarkProtocol.SummarizeMilliseconds(new[] { 12d, value }));
        }
    }
}
