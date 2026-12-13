using System;
using System.Linq;
using CampingEmpire.RenderSpike;
using CampingEmpire.RenderSpike.Benchmark;
using CampingEmpire.RenderSpike.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CampingEmpire.Tests
{
    public sealed class ReferenceSurfaceDetailTests
    {
        [TestCase(SurfacePattern.Kind.Grass)]
        [TestCase(SurfacePattern.Kind.Gravel)]
        [TestCase(SurfacePattern.Kind.Road)]
        public void PatternIsRepeatableTileableAndNonuniform(SurfacePattern.Kind kind)
        {
            var values = Enumerable.Range(0, SurfacePattern.Size * SurfacePattern.Size)
                .Select(i => SurfacePattern.Sample(kind, i % SurfacePattern.Size, i / SurfacePattern.Size)).ToArray();
            Assert.That(values.Distinct().Count(), Is.GreaterThan(15));
            for (int i = 0; i < values.Length; i += 97)
            {
                int x = i % SurfacePattern.Size, y = i / SurfacePattern.Size;
                Assert.That(SurfacePattern.Sample(kind, x, y), Is.EqualTo(values[i]));
                Assert.That(SurfacePattern.Sample(kind, x + SurfacePattern.Size, y - SurfacePattern.Size), Is.EqualTo(values[i]));
            }
        }

        [TestCase(SurfacePattern.Kind.Grass)]
        [TestCase(SurfacePattern.Kind.Gravel)]
        [TestCase(SurfacePattern.Kind.Road)]
        public void EncodedNormalsAreTileableUnitLengthAndVary(SurfacePattern.Kind kind)
        {
            var samples = Enumerable.Range(0, SurfacePattern.Size * SurfacePattern.Size)
                .Select(i => SurfacePattern.NormalSample(kind, i % SurfacePattern.Size, i / SurfacePattern.Size)).ToArray();
            Assert.That(samples.Distinct().Count(), Is.GreaterThan(30));
            for (int i = 0; i < samples.Length; i += 97)
            {
                int x = i % SurfacePattern.Size, y = i / SurfacePattern.Size;
                var n = samples[i];
                Assert.That(SurfacePattern.NormalSample(kind, x + SurfacePattern.Size, y - SurfacePattern.Size), Is.EqualTo(n));
                var decoded = new Vector3(n.R / 127.5f - 1f, n.G / 127.5f - 1f, n.B / 127.5f - 1f);
                Assert.That(decoded.z, Is.GreaterThan(0f));
                Assert.That(decoded.magnitude, Is.EqualTo(1f).Within(.012f));
            }
        }

        [Test]
        public void AuthoredNormalMapsAreImportedForBuildVariants()
        {
            foreach (var kind in new[] { SurfacePattern.Kind.Grass, SurfacePattern.Kind.Gravel, SurfacePattern.Kind.Road })
            {
                string path = ReferenceFixture.Generated + "/" + kind + "-normal-v1.png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer, Is.Not.Null);
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.NormalMap));
                Assert.That(importer.sRGBTexture, Is.False);
                Assert.That(importer.mipmapEnabled, Is.True);
                Assert.That(importer.convertToNormalmap, Is.False);
                Assert.That(importer.flipGreenChannel, Is.False);
                var material = AssetDatabase.LoadAssetAtPath<Material>(ReferenceFixture.Generated + "/" + kind + ".mat");
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.That(material.GetTexture("_BumpMap"), Is.SameAs(normal));
                Assert.That(material.IsKeywordEnabled("_NORMALMAP"), Is.True);
            }
        }

        [Test]
        public void GroundPalettesDifferAndUnknownKindFails()
        {
            var kinds = new[] { SurfacePattern.Kind.Grass, SurfacePattern.Kind.Gravel, SurfacePattern.Kind.Road };
            var series = kinds.Select(k => string.Join(",", Enumerable.Range(0, 100).Select(i => SurfacePattern.Sample(k, i, 37)))).ToArray();
            Assert.That(series.Distinct().Count(), Is.EqualTo(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => SurfacePattern.Sample((SurfacePattern.Kind)99, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => SurfacePattern.NormalSample((SurfacePattern.Kind)99, 0, 0));
        }

        [Test]
        public void DetailIsSharedWithWetMaterialsAndOriginalsAreRestored()
        {
            var scene = SceneManager.GetSceneByPath(ReferenceFixture.ScenePath);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!alreadyLoaded)
                scene = EditorSceneManager.OpenScene(ReferenceFixture.ScenePath, OpenSceneMode.Additive);
            GameObject clone = null;
            try
            {
                clone = UnityEngine.Object.Instantiate(scene.GetRootGameObjects().Single(o => o.name == "Reference Site"));
                var road = clone.transform.Find("Access Road").GetComponent<MeshRenderer>();
                var original = road.sharedMaterial;
                var originalMap = original.GetTexture("_BaseMap");
                var originalNormal = original.GetTexture("_BumpMap");
                var originalNormalScale = original.GetTextureScale("_BumpMap");
                using (var detail = new ReferenceSurfaceDetail(clone.transform, "UniversalRenderPipelineAsset"))
                {
                    Assert.That(detail.TextureCount, Is.EqualTo(3));
                    Assert.That(detail.NormalTextureCount, Is.EqualTo(3));
                    Assert.That(detail.SurfaceCount, Is.EqualTo(11));
                    var dry = road.sharedMaterial;
                    Assert.That(dry, Is.Not.SameAs(original));
                    var map = (Texture2D)dry.GetTexture("_BaseMap");
                    Assert.That(map.width, Is.EqualTo(SurfacePattern.Size));
                    Assert.That(map.height, Is.EqualTo(SurfacePattern.Size));
                    Assert.That(map.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
                    Assert.That(map.mipmapCount, Is.GreaterThan(1));
                    Assert.That(dry.GetTexture("_BumpMap"), Is.SameAs(originalNormal));
                    Assert.That(dry.GetTextureScale("_BumpMap"), Is.EqualTo(dry.GetTextureScale("_BaseMap")));
                    Assert.That(dry.IsKeywordEnabled("_NORMALMAP"), Is.True);
                    using (var weather = new ReferenceWeather(clone.transform))
                    {
                        weather.SetRain(true, false);
                        Assert.That(road.sharedMaterial.GetTexture("_BaseMap"), Is.SameAs(map));
                        Assert.That(road.sharedMaterial.GetTexture("_BumpMap"), Is.SameAs(originalNormal));
                        Assert.That(road.sharedMaterial.IsKeywordEnabled("_NORMALMAP"), Is.True);
                        weather.SetRain(false, false);
                        Assert.That(road.sharedMaterial, Is.SameAs(dry));
                    }
                }
                Assert.That(road.sharedMaterial, Is.SameAs(original));
                Assert.That(original.GetTexture("_BaseMap"), Is.SameAs(originalMap));
                Assert.That(original.GetTexture("_BumpMap"), Is.SameAs(originalNormal));
                Assert.That(original.GetTextureScale("_BumpMap"), Is.EqualTo(originalNormalScale));
            }
            finally
            {
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
                if (!alreadyLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
