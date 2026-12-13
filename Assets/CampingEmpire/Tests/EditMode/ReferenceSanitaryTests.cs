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
    public sealed class ReferenceSanitaryTests
    {
        private static void WithSite(Action<Transform> test)
        {
            var scene = SceneManager.GetSceneByPath(ReferenceFixture.ScenePath);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(ReferenceFixture.ScenePath, OpenSceneMode.Additive);
            GameObject clone = null;
            try
            {
                clone = UnityEngine.Object.Instantiate(scene.GetRootGameObjects().Single(o => o.name == "Reference Site"));
                test(clone.transform);
            }
            finally
            {
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
                if (!alreadyLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void BasinGeometryIsBoundedRepeatableAndRestoresSources()
        {
            WithSite(site =>
            {
                var room = site.Find("Sanitary Interior");
                var faucet = room.Find("Faucet 0").GetComponent<MeshRenderer>();
                var counter = room.Find("Sink Counter 0").GetComponent<MeshRenderer>();
                var material = faucet.sharedMaterial;
                var tile = counter.sharedMaterial;
                Vector3[] vertices;
                int triangles;
                using (var detail = new ReferenceSanitary(site))
                {
                    Assert.That(detail.RendererCount, Is.EqualTo(6));
                    Assert.That(detail.VertexCount, Is.InRange(1, ReferenceSanitary.VertexBudget));
                    Assert.That(detail.TriangleCount, Is.InRange(1, ReferenceSanitary.TriangleBudget));
                    Assert.That(faucet.enabled, Is.False);
                    Assert.That(counter.enabled, Is.True);
                    var basin = room.Find(ReferenceSanitary.DetailName + " 0");
                    var mesh = basin.GetComponent<MeshFilter>().sharedMesh;
                    Assert.That(mesh.bounds.size.x, Is.EqualTo(.74f).Within(.0001f));
                    Assert.That(mesh.bounds.size.z, Is.EqualTo(.50f).Within(.0001f));
                    Assert.That(mesh.bounds.min.y, Is.GreaterThanOrEqualTo(0f));
                    Assert.That(mesh.bounds.max.y, Is.LessThanOrEqualTo(.146f));
                    Assert.That(mesh.normals[0].x, Is.GreaterThan(0f));
                    Assert.That(mesh.normals[3*49].y, Is.GreaterThan(0f));
                    Assert.That(basin.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(tile));
                    Assert.That(room.Find("Reference Sanitary Fittings 0").GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
                    Assert.Throws<InvalidOperationException>(() => new ReferenceSanitary(site));
                    Assert.That(faucet.enabled, Is.False);
                    vertices = mesh.vertices;
                    triangles = detail.TriangleCount;
                }
                Assert.That(faucet.enabled, Is.True);
                Assert.That(faucet.sharedMaterial, Is.SameAs(material));
                Assert.That(room.Find(ReferenceSanitary.DetailName + " 0"), Is.Null);
                Assert.That(room.Find("Reference Sanitary Fittings 0"), Is.Null);
                using (var detail = new ReferenceSanitary(site))
                {
                    Assert.That(detail.TriangleCount, Is.EqualTo(triangles));
                    Assert.That(room.Find(ReferenceSanitary.DetailName + " 0").GetComponent<MeshFilter>().sharedMesh.vertices, Is.EqualTo(vertices));
                }
            });
        }

        [Test]
        public void MissingAnchorRollsBackPartialInstallation()
        {
            WithSite(site =>
            {
                var room = site.Find("Sanitary Interior");
                var faucet = room.Find("Faucet 0").GetComponent<MeshRenderer>();
                UnityEngine.Object.DestroyImmediate(room.Find("Mirror 2").gameObject);
                Assert.Throws<InvalidOperationException>(() => new ReferenceSanitary(site));
                Assert.That(faucet.enabled, Is.True);
                Assert.That(room.Find(ReferenceSanitary.DetailName + " 0"), Is.Null);
                Assert.That(room.Find("Reference Sanitary Fittings 1"), Is.Null);
            });
        }
    }
}
