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
    public sealed class ReferenceOccupantTests
    {
        [Test]
        public void GeometryIsBoundedRepeatableAndRestoresSources()
        {
            var scene = SceneManager.GetSceneByPath(ReferenceFixture.ScenePath);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(ReferenceFixture.ScenePath, OpenSceneMode.Additive);
            GameObject clone = null;
            try
            {
                clone = UnityEngine.Object.Instantiate(scene.GetRootGameObjects().Single(o => o.name == "Reference Site"));
                var guests = clone.transform.Find("Guest Proxies");
                var original = guests.Find("Guest 01").GetComponent<MeshRenderer>();
                var material = original.sharedMaterial;
                var color = material.GetColor("_BaseColor");
                var caravan = clone.transform.Find("Caravans/Caravan 01");
                var body = caravan.Find("Body").GetComponent<MeshRenderer>();
                var bodyMaterial = body.sharedMaterial;
                Vector3[] vertices;
                int triangles;
                using (var detail = new ReferenceOccupants(clone.transform))
                {
                    Assert.That(detail.RendererCount, Is.EqualTo(12));
                    Assert.That(detail.MaterialCount, Is.EqualTo(10));
                    Assert.That(detail.VertexCount, Is.InRange(1, ReferenceOccupants.VertexBudget));
                    Assert.That(detail.TriangleCount, Is.InRange(1, ReferenceOccupants.TriangleBudget));
                    Assert.That(original.enabled, Is.False);
                    Assert.That(body.enabled, Is.True);
                    Assert.That(body.sharedMaterial, Is.SameAs(bodyMaterial));
                    var guest = guests.Find(ReferenceOccupants.DetailName);
                    var mesh = guest.GetComponent<MeshFilter>().sharedMesh;
                    vertices = mesh.vertices;
                    triangles = detail.TriangleCount;
                    Assert.That(mesh.bounds.min.y, Is.GreaterThanOrEqualTo(-.01f));
                    Assert.That(mesh.bounds.max.y, Is.LessThanOrEqualTo(1.81f));
                    Assert.That(mesh.bounds.size.y, Is.GreaterThan(1.6f));
                    Assert.That(guest.GetComponent<MeshRenderer>().sharedMaterials.Length, Is.EqualTo(5));
                    Assert.That(caravan.Find(ReferenceOccupants.DetailName), Is.Not.Null);
                    Assert.Throws<InvalidOperationException>(() => new ReferenceOccupants(clone.transform));
                    Assert.That(original.enabled, Is.False);
                    Assert.That(material.GetColor("_BaseColor"), Is.EqualTo(color));
                }
                Assert.That(original.enabled, Is.True);
                Assert.That(original.sharedMaterial, Is.SameAs(material));
                Assert.That(guests.Find(ReferenceOccupants.DetailName), Is.Null);
                Assert.That(caravan.Find(ReferenceOccupants.DetailName), Is.Null);
                using (var detail = new ReferenceOccupants(clone.transform))
                {
                    Assert.That(detail.TriangleCount, Is.EqualTo(triangles));
                    Assert.That(guests.Find(ReferenceOccupants.DetailName).GetComponent<MeshFilter>().sharedMesh.vertices, Is.EqualTo(vertices));
                }
            }
            finally
            {
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
                if (!alreadyLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void MissingAnchorRollsBackPartialGuestInstallation()
        {
            var scene = SceneManager.GetSceneByPath(ReferenceFixture.ScenePath);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(ReferenceFixture.ScenePath, OpenSceneMode.Additive);
            GameObject clone = null;
            try
            {
                clone = UnityEngine.Object.Instantiate(scene.GetRootGameObjects().Single(o => o.name == "Reference Site"));
                var guests = clone.transform.Find("Guest Proxies");
                var original = guests.Find("Guest 01").GetComponent<MeshRenderer>();
                UnityEngine.Object.DestroyImmediate(guests.Find("Guest 10").gameObject);
                Assert.Throws<InvalidOperationException>(() => new ReferenceOccupants(clone.transform));
                Assert.That(original.enabled, Is.True);
                Assert.That(guests.Find(ReferenceOccupants.DetailName), Is.Null);
            }
            finally
            {
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
                if (!alreadyLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
