using System;
using System.Linq;
using CampingEmpire.RenderSpike.Benchmark;
using NUnit.Framework;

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
