using System;
using CampingEmpire.RenderSpike.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace CampingEmpire.Tests
{
    public sealed class ReferenceLightingTests
    {
        [Test]
        public void UrpDayNightInteriorCalibrationIsRepeatable()
        {
            var sunObject = new GameObject("Test Sun");
            var pointObject = new GameObject("Test Point");
            var cameraObject = new GameObject("Test Camera");
            AmbientMode mode = RenderSettings.ambientMode;
            Color ambient = RenderSettings.ambientLight;
            try
            {
                var sun = sunObject.AddComponent<Light>();
                var point = pointObject.AddComponent<Light>();
                var camera = cameraObject.AddComponent<Camera>();
                using var calibration = new ReferenceLighting("UniversalRenderPipelineAsset", sun, point);
                calibration.Apply(0, camera);
                Assert.That(sun.intensity, Is.EqualTo(1.2f));
                Assert.That(point.intensity, Is.EqualTo(1.5f));
                var day = camera.backgroundColor;
                calibration.Apply(1, camera);
                Assert.That(sun.intensity, Is.EqualTo(.08f));
                Assert.That(camera.backgroundColor, Is.Not.EqualTo(day));
                calibration.Apply(2, camera);
                Assert.That(sun.intensity, Is.EqualTo(1.2f));
                Assert.That(camera.backgroundColor, Is.EqualTo(day));
                Assert.Throws<ArgumentOutOfRangeException>(() => calibration.Apply(3, camera));
                Assert.Throws<ArgumentOutOfRangeException>(() => calibration.Describe(-1));
                Assert.Throws<ArgumentNullException>(() => calibration.Apply(0, null));
                Assert.Throws<ArgumentException>(() => new ReferenceLighting("unsupported", sun, point));
            }
            finally
            {
                RenderSettings.ambientMode = mode;
                RenderSettings.ambientLight = ambient;
                UnityEngine.Object.DestroyImmediate(sunObject);
                UnityEngine.Object.DestroyImmediate(pointObject);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }
    }
}
