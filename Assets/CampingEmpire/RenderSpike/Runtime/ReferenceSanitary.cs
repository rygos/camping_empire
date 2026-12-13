#if UNITY_EDITOR || (DEVELOPMENT_BUILD && CE_RENDER_BENCHMARK)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CampingEmpire.RenderSpike.Runtime
{
    // Static reference fixtures, no plumbing, reflections or persistent asset changes.
    public sealed class ReferenceSanitary : IDisposable
    {
        public const string Revision = "sanitary-detail-v1";
        public const string DetailName = "Reference Sanitary Detail";
        public const int StationCount = 3, VertexBudget = 12000, TriangleBudget = 16000;
        private const int Segments = 48;
        private readonly List<GameObject> objects = new List<GameObject>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<(Renderer Renderer, bool Enabled)> originals = new List<(Renderer, bool)>();
        private bool disposed;
        public int RendererCount => objects.Count;
        public int VertexCount { get; private set; }
        public int TriangleCount { get; private set; }

        public ReferenceSanitary(Transform site)
        {
            if (site == null) throw new ArgumentNullException(nameof(site));
            try
            {
                var room = Require(site, "Sanitary Interior");
                if (room.Find(DetailName + " 0") != null)
                    throw new InvalidOperationException("Sanitary detail already installed.");
                var cylinder = Require(site, "Vegetation/Tree 01/Trunk").GetComponent<MeshFilter>().sharedMesh;
                for (int i = 0; i < StationCount; i++)
                {
                    var counter = Require(room, "Sink Counter " + i);
                    var faucet = Require(room, "Faucet " + i);
                    var mirror = Require(room, "Mirror " + i);
                    var chrome = faucet.GetComponent<MeshRenderer>();
                    var tile = counter.GetComponent<MeshRenderer>();
                    var cube = counter.GetComponent<MeshFilter>().sharedMesh;
                    float x = counter.localPosition.x;
                    var basin = Basin();
                    Register(room, DetailName + " " + i, basin, tile.sharedMaterial, new Vector3(x, .995f, 2.71f));

                    var parts = new List<CombineInstance>();
                    // Upright mixer with a forward-facing spout and drain.
                    Rod(parts, cylinder, new Vector3(x, .995f, 3.01f), new Vector3(x, 1.30f, 3.01f), .045f);
                    Rod(parts, cylinder, new Vector3(x, 1.30f, 3.01f), new Vector3(x, 1.30f, 2.76f), .035f);
                    Rod(parts, cylinder, new Vector3(x, 1.30f, 2.76f), new Vector3(x, 1.24f, 2.76f), .035f);
                    Rod(parts, cylinder, new Vector3(x, 1.23f, 3.01f), new Vector3(x+.09f, 1.27f, 3.01f), .022f);
                    Part(parts, cylinder, new Vector3(x, 1.020f, 2.71f), new Vector3(.075f,.007f,.075f), Quaternion.identity);
                    // Thin perimeter strips around the existing mirror proxy.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Part(parts, cube, new Vector3(x+side*.46f, 1.8f, 3.35f), new Vector3(.025f,.84f,.035f), Quaternion.identity);
                        Part(parts, cube, new Vector3(x, 1.8f+side*.41f, 3.35f), new Vector3(.94f,.025f,.035f), Quaternion.identity);
                    }
                    var fittings = new Mesh { name = "Sanitary fittings" };
                    meshes.Add(fittings);
                    fittings.CombineMeshes(parts.ToArray(), true, true);
                    fittings.RecalculateBounds();
                    Register(room, "Reference Sanitary Fittings " + i, fittings, chrome.sharedMaterial, Vector3.zero);
                    originals.Add((chrome, chrome.enabled));
                    chrome.enabled = false;
                    if (mirror.GetComponent<MeshRenderer>() == null)
                        throw new InvalidOperationException("Missing mirror renderer.");
                }
                if (RendererCount != StationCount * 2 || VertexCount <= 0 ||
                    VertexCount > VertexBudget || TriangleCount <= 0 || TriangleCount > TriangleBudget)
                    throw new InvalidOperationException("Sanitary geometry budget exceeded.");
            }
            catch { Dispose(); throw; }
        }

        private Mesh Basin()
        {
            // Profile runs from the outer foot over the rim to the inner floor.
            var profile = new[] {
                new Vector3(.28f, .002f, .18f),
                new Vector3(.36f, .105f, .24f),
                new Vector3(.37f, .145f, .25f),
                new Vector3(.33f, .145f, .21f),
                new Vector3(.23f, .055f, .14f),
                new Vector3(.055f, .023f, .045f),
                new Vector3(0f, .023f, 0f)
            };
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int ring = 0; ring < profile.Length; ring++)
            for (int i = 0; i <= Segments; i++)
            {
                float a = (i % Segments) * (2f * Mathf.PI / Segments);
                var p = profile[ring];
                vertices.Add(new Vector3(p.x * Mathf.Cos(a), p.y, p.z * Mathf.Sin(a)));
                uv.Add(new Vector2((float)i / Segments, (float)ring / (profile.Length - 1)));
                if (ring == 0 || i == Segments) continue;
                int inner = ring * (Segments + 1) + i;
                int outer = inner - Segments - 1;
                triangles.Add(outer); triangles.Add(inner); triangles.Add(outer + 1);
                if (ring != profile.Length - 1)
                {
                    triangles.Add(outer + 1); triangles.Add(inner); triangles.Add(inner + 1);
                }
            }
            var mesh = new Mesh { name = "Elliptic sanitary basin" };
            meshes.Add(mesh);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Transform Require(Transform parent, string name)
            => parent.Find(name) ?? throw new InvalidOperationException("Missing sanitary anchor: " + name);

        private static void Part(List<CombineInstance> parts, Mesh mesh, Vector3 center, Vector3 scale, Quaternion rotation)
            => parts.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(center, rotation, scale) });

        private static void Rod(List<CombineInstance> parts, Mesh mesh, Vector3 a, Vector3 b, float diameter)
        {
            var delta = b-a;
            Part(parts, mesh, (a+b)*.5f, new Vector3(diameter, delta.magnitude*.5f, diameter),
                Quaternion.FromToRotation(Vector3.up, delta));
        }

        private void Register(Transform parent, string name, Mesh mesh, Material material, Vector3 position)
        {
            if (material == null) throw new InvalidOperationException("Missing sanitary material.");
            VertexCount = checked(VertexCount + mesh.vertexCount);
            TriangleCount = checked(TriangleCount + (int)mesh.GetIndexCount(0)/3);
            var go = new GameObject(name);
            objects.Add(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        public void Dispose()
        {
            if (disposed) return;
            foreach (var original in originals)
                if (original.Renderer != null) original.Renderer.enabled = original.Enabled;
            foreach (var go in objects)
                if (go != null) { go.SetActive(false); Destroy(go); }
            foreach (var mesh in meshes) Destroy(mesh);
            disposed = true;
        }

        private static void Destroy(UnityEngine.Object value)
        {
            if (value == null) return;
            if (UnityEngine.Application.isPlaying) UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
#endif
