using System;
using System.Linq;
using CampingEmpire.RenderSpike;
using CampingEmpire.RenderSpike.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CampingEmpire.Tests
{
    public sealed class ReferenceWaterTests
    {
        [Test]
        public void MeshIsDeterministicBoundedAndHasUpwardRipples()
        {
            var size = new Vector3(4.5f, .12f, 7f);
            var first = ReferenceWater.CreateMesh(size);
            var second = ReferenceWater.CreateMesh(size);
            try
            {
                Assert.That(first.vertexCount, Is.EqualTo(6321));
                Assert.That(first.triangles.Length / 3, Is.EqualTo(12296));
                Assert.That(first.vertexCount, Is.LessThanOrEqualTo(ReferenceWater.VertexBudget));
                Assert.That(first.triangles.Length / 3, Is.LessThanOrEqualTo(ReferenceWater.TriangleBudget));
                Assert.That(first.vertices, Is.EqualTo(second.vertices));
                Assert.That(first.triangles, Is.EqualTo(second.triangles));
                Assert.That(first.bounds.size.x, Is.EqualTo(size.x).Within(.00001f));
                Assert.That(first.bounds.size.z, Is.EqualTo(size.z).Within(.00001f));
                Assert.That(first.bounds.size.y, Is.EqualTo(size.y).Within(.00001f));
                int top = (ReferenceWater.CellsX + 1) * (ReferenceWater.CellsZ + 1);
                var surface = first.vertices.Take(top).ToArray();
                Assert.That(surface.Min(v => v.y), Is.LessThan(.05f));
                Assert.That(surface.All(v => v.y >= .025f - .00001f && v.y <= .06f), Is.True);
                Assert.That(first.normals.Take(top).All(v => v.y > 0), Is.True);
                Assert.That(first.normals.Take(top).Any(v => Mathf.Abs(v.x) > .05f), Is.True);
                Assert.That(first.tangents.Length, Is.EqualTo(first.vertexCount));
                Assert.That(first.triangles.All(i => i >= 0 && i < first.vertexCount), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(first);
                UnityEngine.Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void InvalidDimensionsAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ReferenceWater.CreateMesh(Vector3.zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => ReferenceWater.CreateMesh(new Vector3(1, -1, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => ReferenceWater.CreateMesh(new Vector3(float.NaN, 1, 1)));
        }

        [Test]
        public void WaterLifecycleDoesNotMutateSourceAndRejectsDuplicate()
        {
            var scene = SceneManager.GetSceneByPath(ReferenceFixture.ScenePath);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(ReferenceFixture.ScenePath, OpenSceneMode.Additive);
            GameObject clone = null;
            try
            {
                clone = UnityEngine.Object.Instantiate(scene.GetRootGameObjects().Single(o => o.name == "Reference Site"));
                var pond = clone.transform.Find("Water Feature");
                var source = pond.Find("Water Surface").GetComponent<MeshRenderer>();
                var material = source.sharedMaterial;
                float smoothness = material.GetFloat("_Smoothness");
                using (var water = new ReferenceWater(clone.transform))
                {
                    Assert.That(water.RendererCount, Is.EqualTo(1));
                    Assert.That(source.enabled, Is.False);
                    var detail = pond.Find(ReferenceWater.DetailName);
                    Assert.That(detail.GetComponent<MeshRenderer>().sharedMaterial, Is.Not.SameAs(material));
                    Assert.That(detail.localPosition, Is.EqualTo(source.transform.localPosition));
                    Assert.Throws<InvalidOperationException>(() => new ReferenceWater(clone.transform));
                    Assert.That(source.enabled, Is.False);
                    Assert.That(material.GetFloat("_Smoothness"), Is.EqualTo(smoothness));
                }
                Assert.That(source.enabled, Is.True);
                Assert.That(source.sharedMaterial, Is.SameAs(material));
                Assert.That(pond.Find(ReferenceWater.DetailName), Is.Null);
                source.enabled = false;
                using (var water = new ReferenceWater(clone.transform)) { }
                Assert.That(source.enabled, Is.False);
            }
            finally
            {
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
                if (!alreadyLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
