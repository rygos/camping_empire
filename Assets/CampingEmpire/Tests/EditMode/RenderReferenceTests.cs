using System;
using System.Linq;
using CampingEmpire.RenderSpike;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CampingEmpire.Tests
{
    public sealed class RenderReferenceTests
    {
        [Test]
        public void ReferenceLayoutIsStableAndNonOverlapping()
        {
            var centers = Enumerable.Range(0, ReferenceFixture.PitchCount)
                .Select(ReferenceFixture.PitchCenter).ToArray();
            Assert.That(centers.Length, Is.EqualTo(8));
            Assert.That(centers[0], Is.EqualTo(new Vector3(-15, .06f, -8)));
            Assert.That(centers[7], Is.EqualTo(new Vector3(15, .06f, 8)));
            for (int i = 0; i < centers.Length; i++)
            for (int j = i + 1; j < centers.Length; j++)
                Assert.That(Mathf.Abs(centers[i].x - centers[j].x) >= 8f ||
                    Mathf.Abs(centers[i].z - centers[j].z) >= 10f, Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => ReferenceFixture.PitchCenter(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ReferenceFixture.PitchCenter(8));
        }

        [Test]
        public void ReferenceSceneIsIsolatedFromNormalPlayer()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(ReferenceFixture.ScenePath), Is.Not.Null);
            Assert.That(EditorBuildSettings.scenes.Any(s => s.path == ReferenceFixture.ScenePath), Is.False);
        }

        [Test]
        public void GeneratedSceneContainsTheSharedReferenceObjects()
        {
            var scene = SceneManager.GetSceneByPath(ReferenceFixture.ScenePath);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!alreadyLoaded)
                scene = EditorSceneManager.OpenScene(ReferenceFixture.ScenePath, OpenSceneMode.Additive);
            try
            {
                var site = scene.GetRootGameObjects().Single(o => o.name == "Reference Site").transform;
                Assert.That(site.Find("Pitches").childCount, Is.EqualTo(8));
                Assert.That(site.Find("Caravans").childCount, Is.EqualTo(2));
                Assert.That(site.Find("Guest Proxies").childCount, Is.EqualTo(10));
                Assert.That(site.Find("Vegetation").childCount, Is.EqualTo(20));
                Assert.That(site.Find("Water Feature/Water Surface"), Is.Not.Null);
                Assert.That(site.Find("Sanitary Interior/Interior Light").GetComponent<Light>(), Is.Not.Null);
                var rain = site.Find("Rain Volume").GetComponent<ParticleSystem>();
                Assert.That(rain.useAutoRandomSeed, Is.False);
                Assert.That(rain.randomSeed, Is.EqualTo(417u));
                Assert.That(rain.main.playOnAwake, Is.False);
                var anchors = scene.GetRootGameObjects().Single(o => o.name == "Camera Anchors").transform;
                var cameras = anchors.GetComponentsInChildren<Camera>(true);
                Assert.That(cameras.Select(c => c.name), Is.EquivalentTo(new[] { "Overview", "Pitch Eye Level", "Interior" }));
                Assert.That(cameras.Count(c => c.enabled), Is.EqualTo(1));
                Assert.That(anchors.Find("Interior").position, Is.EqualTo(new Vector3(23, 1.65f, 9.1f)));
                Assert.That(site.GetComponentsInChildren<MeshRenderer>().All(r => r.sharedMaterial != null), Is.True);
                string snapshot = ReferenceSnapshot.Describe(scene);
                Assert.That(snapshot.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).Length, Is.EqualTo(222));
                Assert.That(ReferenceSnapshot.Describe(scene), Is.EqualTo(snapshot));
            }
            finally
            {
                if (!alreadyLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
