using System;
using System.Linq;
using CampingEmpire.RenderSpike;
using NUnit.Framework;
using UnityEngine;

namespace CampingEmpire.Tests
{
    public sealed class ReferenceCaptureTests
    {
        [Test]
        public void MatrixContainsUniqueMatchedCases()
        {
            var cases = ReferenceCapture.Cases().ToArray();
            Assert.That(cases.Length, Is.EqualTo(16));
            Assert.That(cases.Select(c => c.FileName).Distinct().Count(), Is.EqualTo(16));
            foreach (int width in new[] { 2560, 3440 })
            {
                var group = cases.Where(c => c.Width == width).ToArray();
                Assert.That(group.Select(c => c.Name), Is.EquivalentTo(new[] { "day", "night", "interior", "pitch-dry", "pitch-rain", "water-detail", "guest-detail", "caravan-detail" }));
                Assert.That(group.Single(c => c.Name == "guest-detail").CameraName, Is.EqualTo("Guest Detail"));
                Assert.That(group.Single(c => c.Name == "caravan-detail").CameraName, Is.EqualTo("Caravan Detail"));
                Assert.That(group.Single(c => c.Name == "water-detail").CameraName, Is.EqualTo("Water Detail"));
                Assert.That(group.All(c => c.Height == 1440), Is.True);
                Assert.That(group.Single(c => c.Night).Name, Is.EqualTo("night"));
                Assert.That(group.Single(c => c.Name == "interior").CameraName, Is.EqualTo("Interior"));
                Assert.That(group.Where(c => c.Name.StartsWith("pitch-", StringComparison.Ordinal)).All(c => c.CameraName == "Pitch Eye Level"), Is.True);
                Assert.That(group.Where(c => c.Name == "day" || c.Name == "night").All(c => c.CameraName == "Overview"), Is.True);
            }
        }

        [TestCase("capture-01", true)]
        [TestCase("A_3", true)]
        [TestCase("../other", false)]
        [TestCase("a/b", false)]
        [TestCase("a\\b", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void RunNameIsRestricted(string name, bool expected)
        {
            Assert.That(ReferenceCapture.IsValidRunName(name), Is.EqualTo(expected));
        }

        [Test]
        public void LuminanceDistributionReportsClippingAndNearestRank()
        {
            var data = new Color32[194];
            data[0] = new Color32(0, 0, 0, 255);
            data[97] = new Color32(255, 255, 255, 255);
            var result = ReferenceCapture.MeasureLuminance(data);
            Assert.That(result.Mean, Is.EqualTo(127.5));
            Assert.That(result.P50, Is.Zero);
            Assert.That(result.P95, Is.EqualTo(255));
            Assert.That(result.BrightFraction, Is.EqualTo(.5));
            Assert.Throws<ArgumentException>(() => ReferenceCapture.MeasureLuminance(Array.Empty<Color32>()));
        }

        [Test]
        public void UniformImageHasNoContrast()
        {
            var data = Enumerable.Repeat(new Color32(20, 20, 20, 255), 194).ToArray();
            var result = ReferenceCapture.MeasureContrast(data);
            Assert.That(result.Minimum, Is.EqualTo(20));
            Assert.That(result.Maximum, Is.EqualTo(20));
            Assert.That(result.SampleCount, Is.EqualTo(2));
        }

        [Test]
        public void ContrastingImageReturnsExpectedRange()
        {
            var data = new Color32[194];
            data[0] = new Color32(0, 0, 0, 255);
            data[97] = new Color32(255, 255, 255, 255);
            var result = ReferenceCapture.MeasureContrast(data);
            Assert.That(result.Minimum, Is.Zero);
            Assert.That(result.Maximum, Is.EqualTo(255));
            Assert.That(result.SampleCount, Is.EqualTo(2));
            Assert.Throws<ArgumentException>(() => ReferenceCapture.MeasureContrast(Array.Empty<Color32>()));
        }
    }
}
