using System;
using System.Collections.Generic;
using CampingEmpire.Core;
using UnityEngine;

namespace CampingEmpire.UnityAdapters
{
    /// <summary>Graybox body for one walking guest. The place and the activity come from the day.</summary>
    public sealed class GuestMarker : MonoBehaviour
    {
        public string HouseholdId;
        public GuestActivity Activity;
        public string TargetId;
        private Mesh mesh;
        private Material swatch;

        public void Show(GuestWalker walker)
        {
            if (walker == null)
                throw new ArgumentNullException(nameof(walker));

            HouseholdId = walker.HouseholdId;
            Activity = walker.Activity;
            TargetId = walker.TargetId;

            if (mesh != null)
                DestroyObject(mesh);
            mesh = new Mesh { name = "guest-volume" };
            mesh.hideFlags = HideFlags.HideAndDontSave;
            BuildBox(mesh, 0.6f, 1.8f, 0.6f);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var filter = GetComponent<MeshFilter>();
            if (filter == null)
                filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = gameObject.AddComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                return;
            if (swatch != null)
                DestroyObject(swatch);
            swatch = new Material(shader) { name = "Guest Volume" };
            if (swatch.HasProperty("_BaseColor"))
                swatch.SetColor("_BaseColor", new Color(0.75f, 0.62f, 0.42f, 1f));
            renderer.sharedMaterial = swatch;
        }

        private void OnDestroy()
        {
            if (mesh != null)
                DestroyObject(mesh);
            if (swatch != null)
                DestroyObject(swatch);
        }

        private static void BuildBox(Mesh mesh, float width, float height, float depth)
        {
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(width, 0f, 0f),
                new Vector3(width, 0f, depth),
                new Vector3(0f, 0f, depth),
                new Vector3(0f, height, 0f),
                new Vector3(width, height, 0f),
                new Vector3(width, height, depth),
                new Vector3(0f, height, depth)
            };
            mesh.triangles = new[]
            {
                0, 2, 1, 0, 3, 2,
                4, 5, 6, 4, 6, 7,
                0, 1, 5, 0, 5, 4,
                1, 2, 6, 1, 6, 5,
                2, 3, 7, 2, 7, 6,
                3, 0, 4, 3, 4, 7,
                0, 1, 2, 0, 2, 3,
                4, 6, 5, 4, 7, 6,
                0, 5, 1, 0, 4, 5,
                1, 6, 2, 1, 5, 6,
                2, 7, 3, 2, 6, 7,
                3, 4, 0, 3, 7, 4
            };
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (UnityEngine.Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }

    public sealed class GuestView : MonoBehaviour
    {
        public const string RootName = "Guest Yard";

        public static GuestView Present(GuestDay day)
        {
            if (day == null)
                throw new ArgumentNullException(nameof(day));

            var existing = GameObject.Find(RootName);
            var view = existing != null
                ? existing.GetComponent<GuestView>() ?? existing.AddComponent<GuestView>()
                : new GameObject(RootName).AddComponent<GuestView>();
            view.Rebuild(day);
            return view;
        }

        private void Rebuild(GuestDay day)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyObject(transform.GetChild(i).gameObject);

            IReadOnlyList<GuestWalker> walkers = day.Visible();
            for (int i = 0; i < walkers.Count; i++)
            {
                GuestWalker walker = walkers[i];
                var child = new GameObject("guest-" + walker.HouseholdId);
                child.transform.SetParent(transform, false);
                child.transform.localPosition = new Vector3(
                    walker.XCentimeters / 100f, 0f, walker.ZCentimeters / 100f);
                child.transform.localRotation = Quaternion.identity;
                child.transform.localScale = Vector3.one;
                child.AddComponent<GuestMarker>().Show(walker);
            }
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (UnityEngine.Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }
}
