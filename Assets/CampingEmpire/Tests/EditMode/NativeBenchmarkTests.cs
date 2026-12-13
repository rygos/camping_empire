using System;
using System.Linq;
using CampingEmpire.RenderSpike.Benchmark;
using NUnit.Framework;
using Unity.Profiling;

namespace CampingEmpire.Tests
{
    public sealed class NativeBenchmarkTests
    {
        private static string[] Args(string name = "test-run", string width = "2560", string repeat = "1")
            => new[] { "--ce-benchmark", name, "--ce-width", width, "--ce-repeat", repeat };

        [Test]
        public void QualificationIsSeparateFromFullProtocol()
        {
            var full = BenchmarkRunOptions.Parse(Args());
            var shortRun = BenchmarkRunOptions.Parse(Args().Concat(new[] { "--ce-qualification" }).ToArray());
            Assert.That(full.WarmupSeconds, Is.EqualTo(60));
            Assert.That(full.MeasurementSeconds, Is.EqualTo(120));
            Assert.That(shortRun.Qualification, Is.True);
            Assert.That(shortRun.WarmupSeconds, Is.EqualTo(6));
            Assert.That(shortRun.MeasurementSeconds, Is.EqualTo(12));
            Assert.That(shortRun.IsMeasurementTime(5.99), Is.False);
            Assert.That(shortRun.IsMeasurementTime(6), Is.True);
            Assert.That(shortRun.IsMeasurementTime(18), Is.False);
            Assert.That(shortRun.RouteSegment(1.5), Is.EqualTo(1));
            Assert.That(shortRun.RouteSegment(3), Is.EqualTo(2));
            Assert.That(shortRun.RouteSegment(4.5), Is.EqualTo(3));
            Assert.That(shortRun.RouteSegment(6), Is.EqualTo(0));
        }

        [Test]
        public void FrameBufferReservationCoversFullRunsAndIsAbsentForCaptureOnly()
        {
            var full = BenchmarkRunOptions.Parse(Args());
            var shortRun = BenchmarkRunOptions.Parse(Args().Concat(new[] { "--ce-qualification" }).ToArray());
            var capture = BenchmarkRunOptions.Parse(Args().Concat(new[] { "--ce-capture-only" }).ToArray());
            Assert.That(full.FrameBufferCapacity, Is.EqualTo(262144));
            Assert.That(full.FrameBufferCapacity, Is.GreaterThan(111518));
            Assert.That(shortRun.FrameBufferCapacity, Is.EqualTo(65536));
            Assert.That(capture.FrameBufferCapacity, Is.Zero);
        }

        [Test]
        public void CaptureOnlyHasFixedCasesAndNoMeasurementWindow()
        {
            var capture = BenchmarkRunOptions.Parse(Args().Concat(new[] { "--ce-capture-only" }).ToArray());
            Assert.That(capture.CaptureOnly, Is.True);
            Assert.That(capture.Qualification, Is.False);
            Assert.That(capture.IsMeasurementTime(60), Is.False);
            Assert.That(BenchmarkRunOptions.Parse(Args()).CaptureOnly, Is.False);
            var cases = BenchmarkRunOptions.CaptureCases;
            Assert.That(cases.Select(c => c.Name), Is.EqualTo(new[] { "day", "night", "interior", "pitch-dry", "pitch-rain" }));
            Assert.That(cases.Select(c => c.Camera), Is.EqualTo(new[] { 0, 0, 2, 1, 1 }));
            Assert.That(cases.Select(c => c.Lighting), Is.EqualTo(new[] { 0, 1, 2, 0, 0 }));
            Assert.That(cases.Select(c => c.Rain), Is.EqualTo(new[] { false, false, false, false, true }));
        }

        [Test]
        public void CaptureOnlyRejectsQualificationRepetitionAndDuplicateFlags()
        {
            Assert.Throws<ArgumentException>(() => BenchmarkRunOptions.Parse(Args().Concat(new[]
                { "--ce-capture-only", "--ce-qualification" }).ToArray()));
            Assert.Throws<ArgumentException>(() => BenchmarkRunOptions.Parse(Args(repeat: "2").Concat(new[]
                { "--ce-capture-only" }).ToArray()));
            Assert.Throws<ArgumentException>(() => BenchmarkRunOptions.Parse(Args().Concat(new[]
                { "--ce-capture-only", "--ce-capture-only" }).ToArray()));
        }

        [TestCase("../escape", "2560", "1")]
        [TestCase("normal", "1920", "1")]
        [TestCase("normal", "2560", "0")]
        [TestCase("normal", "2560", "4")]
        public void InvalidRunRejected(string name, string width, string repeat)
            => Assert.Catch<ArgumentException>(() => BenchmarkRunOptions.Parse(Args(name, width, repeat)));

        [Test]
        public void DuplicateOrMissingOptionsRejected()
        {
            Assert.Throws<ArgumentException>(() => BenchmarkRunOptions.Parse(Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => BenchmarkRunOptions.Parse(Args().Concat(new[] { "--ce-width", "3440" }).ToArray()));
        }

        [Test]
        public void AllocationZeroIsAvailableAndMissingIsNotZero()
        {
            var series = new BenchmarkProtocol.AllocationSeries();
            Assert.That(series.Available, Is.False);
            Assert.That(series.Complete, Is.False);
            series.Add(0);
            Assert.That(series.Available, Is.True);
            Assert.That(series.Complete, Is.True);
            series.Add(null);
            series.Add(128);
            series.Add(64);
            Assert.That(series.Observations, Is.EqualTo(4));
            Assert.That(series.Count, Is.EqualTo(3));
            Assert.That(series.TotalBytes, Is.EqualTo(192));
            Assert.That(series.PeakBytes, Is.EqualTo(128));
            Assert.That(series.Complete, Is.False);
        }

        [Test]
        public void AllocationInvalidAndOverflowLeaveSeriesUnchanged()
        {
            var series = new BenchmarkProtocol.AllocationSeries();
            Assert.Throws<ArgumentOutOfRangeException>(() => series.Add(-1));
            Assert.That(series.Observations, Is.Zero);
            series.Add(long.MaxValue);
            Assert.Throws<OverflowException>(() => series.Add(1));
            Assert.That(series.Observations, Is.EqualTo(1));
            Assert.That(series.Count, Is.EqualTo(1));
            Assert.That(series.TotalBytes, Is.EqualTo(long.MaxValue));
            Assert.That(series.PeakBytes, Is.EqualTo(long.MaxValue));
        }

        [TestCase(0, 1, 10, true)]
        [TestCase(5, 6, 10, true)]
        [TestCase(5, 5, 10, false)]
        [TestCase(5, 7, 10, false)]
        [TestCase(9, 10, 10, false)]
        [TestCase(10, 10, 10, false)]
        [TestCase(5, 1, 10, false)]
        [TestCase(-1, 0, 10, false)]
        [TestCase(0, 1, 0, false)]
        public void AllocationRecorderFreshnessFailsClosed(int previous, int current, int capacity, bool expected)
            => Assert.That(BenchmarkProtocol.IsFreshAllocationSample(previous, current, capacity), Is.EqualTo(expected));

        [TestCase(0, 10, 0)]
        [TestCase(3, 10, 3)]
        [TestCase(9, 10, 9)]
        public void BoundedAllocationEventCountAcceptsZeroAndExactCounts(int count, int capacity, int expected)
            => Assert.That(BenchmarkProtocol.BoundedEventCount(count, capacity), Is.EqualTo(expected));

        [TestCase(-1, 10)]
        [TestCase(10, 10)]
        [TestCase(11, 10)]
        [TestCase(0, 0)]
        public void BoundedAllocationEventCountRejectsInvalidOrSaturatedSamples(int count, int capacity)
            => Assert.That(BenchmarkProtocol.BoundedEventCount(count, capacity), Is.Null);

        [Test]
        public void UnityCurrentThreadAllocationRecorderDetectsKnownAllocation()
        {
            using var recorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal,
                "GC.Alloc", 1024, ProfilerRecorderOptions.StartImmediately |
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            Assert.That(recorder.Valid, Is.True);
            recorder.Reset();
            recorder.Start();
            recorder.Stop();
            recorder.Reset();
            recorder.Start();
            recorder.Stop();
            int baseline = recorder.Count;
            recorder.Reset();
            recorder.Start();
            var probe = new byte[4096];
            GC.KeepAlive(probe);
            recorder.Stop();
            int allocated = recorder.Count;
            Assert.That(allocated, Is.GreaterThan(baseline));
            Assert.That(allocated, Is.LessThan(recorder.Capacity));
        }

        private static string Client(string id, string device, string fields)
            => "drm-driver: amdgpu\ndrm-pdev: " + device + "\ndrm-client-id: " + id + "\n" + fields;

        [Test]
        public void DuplicateDescriptorsAreNotDoubleCounted()
        {
            var a = Client("1", "0000:01:00.0", "drm-memory-vram: 100 KiB\ndrm-resident-vram: 90 KiB");
            var b = Client("2", "0000:01:00.0", "drm-total-vram: 2 MiB\ndrm-resident-vram: 1 MiB");
            var result = DrmMemory.Read(new[] { a, a, b }).Single();
            Assert.That(result.Clients, Is.EqualTo(2));
            Assert.That(result.AllocatedBytes, Is.EqualTo(100 * 1024 + 2 * 1048576));
            Assert.That(result.ResidentBytes, Is.EqualTo(90 * 1024 + 1048576));
        }

        [Test]
        public void DistinctDevicesRemainSeparate()
        {
            var a = Client("1", "0000:01:00.0", "drm-total-vram: 1 KiB");
            var b = Client("1", "0000:02:00.0", "drm-total-vram: 2 KiB");
            Assert.That(DrmMemory.Read(new[] { a, b }).Select(r => r.AllocatedBytes), Is.EqualTo(new long?[] { 1024, 2048 }));
        }

        [Test]
        public void MissingMetricIsNotZeroOrPartialSum()
        {
            var a = Client("1", "gpu", "drm-total-vram: 100 KiB\ndrm-resident-vram: 50 KiB");
            var b = Client("2", "gpu", "drm-total-vram: 0 KiB");
            var result = DrmMemory.Read(new[] { a, b }).Single();
            Assert.That(result.AllocatedBytes, Is.EqualTo(102400));
            Assert.That(result.ResidentBytes, Is.Null);
        }

        [TestCase("drm-total-vram: -1 KiB")]
        [TestCase("drm-total-vram: 9223372036854775807 KiB")]
        [TestCase("drm-total-vram: 10 GB")]
        public void InvalidUnitsOrOverflowRejected(string fields)
            => Assert.That(DrmMemory.Read(new[] { Client("1", "gpu", fields) }).Single().AllocatedBytes, Is.Null);

        [Test]
        public void NewFieldTakesPrecedenceAndNonDrmIgnored()
        {
            var reading = DrmMemory.Read(new[] { "pos: 0\nflags: 02", Client("1", "gpu", "drm-total-vram: 20 KiB\ndrm-memory-vram: 10 KiB") }).Single();
            Assert.That(reading.AllocatedBytes, Is.EqualTo(20480));
            Assert.That(reading.ResidentBytes, Is.Null);
        }
    }
}
