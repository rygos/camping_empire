using System.Linq;
using CampingEmpire.RenderSpike;
using CampingEmpire.RenderSpike.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CampingEmpire.Tests
{
    public sealed class ReferenceWeatherTests
    {
        [Test]
        public void SeededRainReplaysAndDryMaterialsAreRestored()
        {
            var scene = SceneManager.GetSceneByPath(ReferenceFixture.ScenePath);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!alreadyLoaded)
                scene = EditorSceneManager.OpenScene(ReferenceFixture.ScenePath, OpenSceneMode.Additive);
            GameObject clone = null;
            try
            {
                var original = scene.GetRootGameObjects().Single(o => o.name == "Reference Site");
                clone = UnityEngine.Object.Instantiate(original);
                var site = clone.transform;
                var road = site.Find("Access Road").GetComponent<MeshRenderer>();
                var dry = road.sharedMaterial;
                Color baseColor = dry.GetColor("_BaseColor");
                float smoothness = dry.GetFloat("_Smoothness");
                var particles = site.Find("Rain Volume").GetComponent<ParticleSystem>();
                using (var weather = new ReferenceWeather(site))
                {
                    Assert.That(weather.IsRainVisible, Is.False);
                    Assert.That(weather.ParticleCount, Is.Zero);
                    Assert.That(weather.WetSurfaceCount, Is.EqualTo(11));
                    weather.SetRain(true, false);
                    Assert.That(weather.IsRainVisible, Is.True);
                    Assert.That(weather.ParticleCount, Is.GreaterThan(0));
                    Assert.That(road.sharedMaterial, Is.Not.SameAs(dry));
                    Assert.That(road.sharedMaterial.GetFloat("_Smoothness"), Is.GreaterThan(smoothness));
                    Assert.That(road.sharedMaterial.GetColor("_BaseColor").r, Is.LessThan(baseColor.r));
                    var first = new ParticleSystem.Particle[weather.ParticleCount];
                    particles.GetParticles(first);
                    weather.SetRain(false, false);
                    Assert.That(weather.ParticleCount, Is.Zero);
                    Assert.That(road.sharedMaterial, Is.SameAs(dry));
                    weather.SetRain(true, false);
                    var second = new ParticleSystem.Particle[weather.ParticleCount];
                    particles.GetParticles(second);
                    Assert.That(second.Length, Is.EqualTo(first.Length));
                    Assert.That(second.Select(x => x.position), Is.EqualTo(first.Select(x => x.position)));
                }
                Assert.That(road.sharedMaterial, Is.SameAs(dry));
                Assert.That(dry.GetColor("_BaseColor"), Is.EqualTo(baseColor));
                Assert.That(dry.GetFloat("_Smoothness"), Is.EqualTo(smoothness));
                Assert.That(particles.particleCount, Is.Zero);
                Assert.That(particles.GetComponent<ParticleSystemRenderer>().enabled, Is.False);
            }
            finally
            {
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
                if (!alreadyLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
