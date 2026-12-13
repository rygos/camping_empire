#if UNITY_EDITOR || (DEVELOPMENT_BUILD && CE_RENDER_BENCHMARK)
using System;
using System.Collections.Generic;
using CampingEmpire.RenderSpike.Benchmark;
using UnityEngine;
using UnityEngine.Rendering;

namespace CampingEmpire.RenderSpike.Runtime
{
    // One combined transient renderer per original anchor. Shared primitive
    // meshes supply the underlying topology in both pipelines; never edit assets.
    public sealed class ReferenceVegetation : IDisposable
    {
        public const int VertexBudget = 250000;
        public const int TriangleBudget = 500000;
        private readonly List<GameObject> generated = new List<GameObject>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Material> materials = new List<Material>();
        private readonly List<(Renderer Renderer, bool Enabled)> originals = new List<(Renderer, bool)>();
        private bool disposed;

        public int RendererCount => generated.Count;
        public int VertexCount { get; private set; }
        public int TriangleCount { get; private set; }
        public int MaterialCount => materials.Count;

        public ReferenceVegetation(Transform site)
        {
            if (site == null) throw new ArgumentNullException(nameof(site));
            try
            {
                var vegetation = Require(site, "Vegetation");
                var first = Require(vegetation, "Tree 01");
                var sphere = Require(first, "Crown").GetComponent<MeshFilter>().sharedMesh;
                var cylinder = Require(first, "Trunk").GetComponent<MeshFilter>().sharedMesh;
                var foliage = Require(first, "Crown").GetComponent<MeshRenderer>().sharedMaterial;
                var bark = Require(first, "Trunk").GetComponent<MeshRenderer>().sharedMaterial;
                if (sphere == null || cylinder == null || foliage == null || bark == null ||
                    !foliage.HasProperty("_BaseColor"))
                    throw new InvalidOperationException("Reference vegetation source is incomplete.");

                var color = foliage.GetColor("_BaseColor");
                var shades = new[] { new Color(.78f, .88f, .75f), Color.white, new Color(1.25f, 1.10f, .85f) };
                foreach (var shade in shades)
                {
                    var material = new Material(foliage) { name = "Reference Foliage " + materials.Count };
                    materials.Add(material);
                    material.SetColor("_BaseColor", color * shade);
                }

                for (int i = 0; i < VegetationLayout.TreeCount; i++)
                {
                    var tree = Require(vegetation, "Tree " + (i + 1).ToString("00"));
                    var crown = Require(tree, "Crown").GetComponent<MeshRenderer>();
                    var groups = Groups(4);
                    for (int n = 0; n < VegetationLayout.LobesPerTree; n++)
                        AddLobe(groups, sphere, VegetationLayout.TreeLobe(i, n));
                    for (int n = 0; n < VegetationLayout.BranchesPerTree; n++)
                    {
                        var branch = VegetationLayout.TreeBranch(i, n);
                        var start = V(branch.Start);
                        var end = V(branch.End);
                        var delta = end - start;
                        groups[3].Add(new CombineInstance { mesh = cylinder, transform = Matrix4x4.TRS(
                            (start + end) / 2, Quaternion.FromToRotation(Vector3.up, delta),
                            new Vector3(2 * branch.Radius, delta.magnitude / 2, 2 * branch.Radius)) });
                    }
                    Combine(tree, Vector3.zero, Quaternion.identity, groups, new[] { materials[0], materials[1], materials[2], bark });
                    Hide(crown);
                }

                for (int i = 0; i < VegetationLayout.HedgeCount; i++)
                {
                    var hedge = Require(vegetation, "Hedge " + (i + 1).ToString("00"));
                    var groups = Groups(3);
                    for (int n = 0; n < VegetationLayout.LobesPerHedge; n++)
                        AddLobe(groups, sphere, VegetationLayout.HedgeLobe(i, n));
                    Combine(vegetation, hedge.localPosition, hedge.localRotation, groups, materials.ToArray());
                    Hide(hedge.GetComponent<MeshRenderer>());
                }

                if (RendererCount != VegetationLayout.TreeCount + VegetationLayout.HedgeCount ||
                    VertexCount <= 0 || VertexCount > VertexBudget ||
                    TriangleCount <= 0 || TriangleCount > TriangleBudget)
                    throw new InvalidOperationException("Reference vegetation exceeds geometry budget.");
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private static Transform Require(Transform parent, string name)
            => parent.Find(name) ?? throw new InvalidOperationException("Missing vegetation anchor: " + name);

        private static Vector3 V(VegetationLayout.Point p) => new Vector3(p.X, p.Y, p.Z);

        private static List<CombineInstance>[] Groups(int count)
        {
            var result = new List<CombineInstance>[count];
            for (int i = 0; i < count; i++) result[i] = new List<CombineInstance>();
            return result;
        }

        private static void AddLobe(List<CombineInstance>[] groups, Mesh sphere, VegetationLayout.Lobe lobe)
            => groups[lobe.Palette].Add(new CombineInstance { mesh = sphere, transform = Matrix4x4.TRS(
                V(lobe.Center), Quaternion.identity, 2 * V(lobe.Radii)) });

        private void Combine(Transform parent, Vector3 position, Quaternion rotation,
            List<CombineInstance>[] groups, Material[] palette)
        {
            var parts = new List<CombineInstance>();
            var used = new List<Material>();
            var temporary = new List<Mesh>();
            try
            {
                for (int i = 0; i < groups.Length; i++)
                {
                    if (groups[i].Count == 0) continue;
                    var part = new Mesh { indexFormat = IndexFormat.UInt32 };
                    temporary.Add(part);
                    part.CombineMeshes(groups[i].ToArray(), true, true);
                    parts.Add(new CombineInstance { mesh = part, transform = Matrix4x4.identity });
                    used.Add(palette[i]);
                }
                var mesh = new Mesh { name = "Reference Vegetation Mesh", indexFormat = IndexFormat.UInt32 };
                meshes.Add(mesh);
                mesh.CombineMeshes(parts.ToArray(), false, false);
                mesh.RecalculateBounds();
                VertexCount = checked(VertexCount + mesh.vertexCount);
                for (int i = 0; i < mesh.subMeshCount; i++)
                    TriangleCount = checked(TriangleCount + (int)(mesh.GetIndexCount(i) / 3));

                var go = new GameObject("Reference Vegetation Detail");
                generated.Add(go);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = position;
                go.transform.localRotation = rotation;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = used.ToArray();
            }
            finally
            {
                foreach (var mesh in temporary) Destroy(mesh);
            }
        }

        private void Hide(Renderer renderer)
        {
            if (renderer == null) throw new InvalidOperationException("Missing vegetation renderer.");
            originals.Add((renderer, renderer.enabled));
            renderer.enabled = false;
        }

        public void Dispose()
        {
            if (disposed) return;
            foreach (var entry in originals)
                if (entry.Renderer != null) entry.Renderer.enabled = entry.Enabled;
            foreach (var go in generated)
                if (go != null) { go.SetActive(false); Destroy(go); }
            foreach (var mesh in meshes) Destroy(mesh);
            foreach (var material in materials) Destroy(material);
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
