using System;
using System.Linq;
using CampingEmpire.RenderSpike;
using CampingEmpire.RenderSpike.Benchmark;
using CampingEmpire.RenderSpike.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CampingEmpire.Tests
{
    public sealed class ReferenceVegetationTests
    {
        [Test]
        public void SeededTreesFitOriginalCrownEnvelopeAndVary()
        {
            for (int tree = 0; tree < VegetationLayout.TreeCount; tree++)
            {
                for (int i = 0; i < VegetationLayout.LobesPerTree; i++)
                {
                    var a = VegetationLayout.TreeLobe(tree, i);
                    var b = VegetationLayout.TreeLobe(tree, i);
                    Assert.That(a.Center.X, Is.EqualTo(b.Center.X));
                    Assert.That(a.Center.Y, Is.EqualTo(b.Center.Y));
                    Assert.That(a.Center.Z, Is.EqualTo(b.Center.Z));
                    Assert.That(a.Palette, Is.InRange(0, 2));
                    Assert.That(Math.Abs(a.Center.X) + a.Radii.X, Is.LessThanOrEqualTo(1.95f));
                    Assert.That(Math.Abs(a.Center.Z) + a.Radii.Z, Is.LessThanOrEqualTo(1.9f));
                    Assert.That(a.Center.Y - a.Radii.Y, Is.GreaterThanOrEqualTo(2.2f));
                    Assert.That(a.Center.Y + a.Radii.Y, Is.LessThanOrEqualTo(6.8f));
                }
                for (int i = 0; i < VegetationLayout.BranchesPerTree; i++)
                {
                    var branch = VegetationLayout.TreeBranch(tree, i);
                    Assert.That(branch.Start.X, Is.Zero);
                    Assert.That(branch.Start.Z, Is.Zero);
                    Assert.That(branch.End.Y, Is.GreaterThan(branch.Start.Y));
                    Assert.That(branch.Radius, Is.InRange(.07f, .11f));
                }
            }
            Assert.That(VegetationLayout.TreeLobe(0, 1).Center.X,
                Is.Not.EqualTo(VegetationLayout.TreeLobe(1, 1).Center.X));
        }

        [Test]
        public void HedgeLobesStayWithinOriginalFootprint()
        {
            for (int h = 0; h < VegetationLayout.HedgeCount; h++)
            for (int i = 0; i < VegetationLayout.LobesPerHedge; i++)
            {
                var a = VegetationLayout.HedgeLobe(h, i);
                Assert.That(Math.Abs(a.Center.X) + a.Radii.X, Is.LessThanOrEqualTo(.35f));
                Assert.That(Math.Abs(a.Center.Y) + a.Radii.Y, Is.LessThanOrEqualTo(.65f));
                Assert.That(Math.Abs(a.Center.Z) + a.Radii.Z, Is.LessThanOrEqualTo(4f));
            }
        }

        [Test]
        public void InvalidIndicesRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => VegetationLayout.TreeBranch(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => VegetationLayout.TreeLobe(0, VegetationLayout.LobesPerTree));
            Assert.Throws<ArgumentOutOfRangeException>(() => VegetationLayout.HedgeLobe(VegetationLayout.HedgeCount, 0));
        }

        [Test]
        public void CombinedReferenceGeometryIsRepeatableAndRestoresOriginals()
        {
            var scene = SceneManager.GetSceneByPath(ReferenceFixture.ScenePath);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(ReferenceFixture.ScenePath, OpenSceneMode.Additive);
            GameObject clone = null;
            try
            {
                clone = UnityEngine.Object.Instantiate(scene.GetRootGameObjects().Single(o => o.name == "Reference Site"));
                var root = clone.transform.Find("Vegetation");
                var crown = root.Find("Tree 01/Crown").GetComponent<MeshRenderer>();
                var hedge = root.Find("Hedge 01").GetComponent<MeshRenderer>();
                var original = crown.sharedMaterial;
                var color = original.GetColor("_BaseColor");
                int vertices, triangles;
                Vector3[] firstVertices;
                using (var detail = new ReferenceVegetation(clone.transform))
                {
                    Assert.That(detail.RendererCount, Is.EqualTo(20));
                    Assert.That(detail.MaterialCount, Is.EqualTo(3));
                    Assert.That(detail.VertexCount, Is.InRange(1, ReferenceVegetation.VertexBudget));
                    Assert.That(detail.TriangleCount, Is.InRange(1, ReferenceVegetation.TriangleBudget));
                    Assert.That(crown.enabled, Is.False);
                    Assert.That(hedge.enabled, Is.False);
                    Assert.That(root.Find("Tree 01/Trunk").GetComponent<MeshRenderer>().enabled, Is.True);
                    vertices = detail.VertexCount;
                    triangles = detail.TriangleCount;
                    firstVertices = root.Find("Tree 01/Reference Vegetation Detail").GetComponent<MeshFilter>().sharedMesh.vertices;
                }
                Assert.That(crown.enabled, Is.True);
                Assert.That(hedge.enabled, Is.True);
                Assert.That(crown.sharedMaterial, Is.SameAs(original));
                Assert.That(original.GetColor("_BaseColor"), Is.EqualTo(color));
                Assert.That(root.Find("Tree 01/Reference Vegetation Detail"), Is.Null);
                using (var detail = new ReferenceVegetation(clone.transform))
                {
                    Assert.That(detail.VertexCount, Is.EqualTo(vertices));
                    Assert.That(detail.TriangleCount, Is.EqualTo(triangles));
                    Assert.That(root.Find("Tree 01/Reference Vegetation Detail").GetComponent<MeshFilter>().sharedMesh.vertices,
                        Is.EqualTo(firstVertices));
                }
            }
            finally
            {
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
                if (!alreadyLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
