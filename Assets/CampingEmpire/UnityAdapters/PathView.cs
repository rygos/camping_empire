using System;
using System.Collections.Generic;
using CampingEmpire.Core;
using UnityEngine;

namespace CampingEmpire.UnityAdapters
{
    /// <summary>Graybox ribbon for one built path. The mesh has no collider and no navigation agent.</summary>
    public sealed class PathRibbon : MonoBehaviour
    {
        private Mesh mesh;
        private Material swatch;

        public void Show(BuiltPath path)
        {
            if (path == null)
                throw new ArgumentNullException(nameof(path));

            IReadOnlyList<PathPoint> points = path.Points;
            if (mesh != null)
                DestroyObject(mesh);
            mesh = new Mesh { name = "path-ribbon" };
            mesh.hideFlags = HideFlags.HideAndDontSave;
            if (points.Count >= 2)
            {
                BuildStrip(path, points);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }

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
            swatch = new Material(shader) { name = "Path Ribbon" };
            if (swatch.HasProperty("_BaseColor"))
                swatch.SetColor("_BaseColor", ColorOf(path));
            renderer.sharedMaterial = swatch;
        }

        private void OnDestroy()
        {
            if (mesh != null)
                DestroyObject(mesh);
            if (swatch != null)
                DestroyObject(swatch);
        }

        private void BuildStrip(BuiltPath path, IReadOnlyList<PathPoint> points)
        {
            int count = points.Count;
            var centers = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                centers[i] = new Vector3(points[i].XCentimeters / 100f, 0f, points[i].ZCentimeters / 100f);
            }

            var sides = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 direction = i == 0
                    ? centers[1] - centers[0]
                    : i == count - 1
                        ? centers[i] - centers[i - 1]
                        : centers[i + 1] - centers[i - 1];
                direction.y = 0f;
                float span = Mathf.Sqrt(direction.x * direction.x + direction.z * direction.z);
                Vector3 forward = span < 0.00001f ? Vector3.forward : direction / span;
                sides[i] = new Vector3(-forward.z, 0f, forward.x);
            }

            float half = path.WidthCentimeters / 200f;
            var vertices = new Vector3[count * 2];
            for (int i = 0; i < count; i++)
            {
                vertices[i * 2] = centers[i] + sides[i] * half;
                vertices[i * 2 + 1] = centers[i] - sides[i] * half;
            }

            int segments = count - 1;
            var triangles = new int[segments * 12];
            int write = 0;
            for (int i = 0; i < segments; i++)
            {
                int left = i * 2;
                int right = left + 1;
                int nextLeft = left + 2;
                int nextRight = left + 3;
                triangles[write++] = left;
                triangles[write++] = nextLeft;
                triangles[write++] = right;
                triangles[write++] = right;
                triangles[write++] = nextLeft;
                triangles[write++] = nextRight;
                triangles[write++] = left;
                triangles[write++] = right;
                triangles[write++] = nextLeft;
                triangles[write++] = right;
                triangles[write++] = nextRight;
                triangles[write++] = nextLeft;
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
        }

        private static Color ColorOf(BuiltPath path)
        {
            if (path.Use == PathUse.Vehicle)
            {
                return path.Surface == PathSurface.Paved
                    ? new Color(0.32f, 0.34f, 0.33f, 1f)
                    : new Color(0.48f, 0.40f, 0.28f, 1f);
            }

            return path.Surface == PathSurface.Paved
                ? new Color(0.55f, 0.57f, 0.54f, 1f)
                : new Color(0.70f, 0.60f, 0.42f, 1f);
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (UnityEngine.Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }

    /// <summary>Draws built paths. A missing route is not drawn and does not move a traveler.</summary>
    public sealed class PathView : MonoBehaviour
    {
        public const string RootName = "Path Network";
        public const float LiftMeters = 0.05f;

        public static PathView Present(IReadOnlyList<BuiltPath> paths)
        {
            if (paths == null)
                throw new ArgumentNullException(nameof(paths));

            var existing = GameObject.Find(RootName);
            var view = existing != null
                ? existing.GetComponent<PathView>() ?? existing.AddComponent<PathView>()
                : new GameObject(RootName).AddComponent<PathView>();
            view.Rebuild(paths);
            return view;
        }

        private void Rebuild(IReadOnlyList<BuiltPath> paths)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyObject(transform.GetChild(i).gameObject);

            for (int i = 0; i < paths.Count; i++)
            {
                BuiltPath path = paths[i];
                var child = new GameObject("path-" + path.Id);
                child.transform.SetParent(transform, false);
                child.transform.localPosition = new Vector3(0f, LiftMeters, 0f);
                child.transform.localRotation = Quaternion.identity;
                child.transform.localScale = Vector3.one;
                child.AddComponent<PathRibbon>().Show(path);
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
