#if UNITY_EDITOR || (DEVELOPMENT_BUILD && CE_RENDER_BENCHMARK)
using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CampingEmpire.RenderSpike.Runtime
{
    // Bounded, static ripple geometry for matched reference captures and players.
    // Standard lit specular response only: no physical simulation or planar reflections.
    public sealed class ReferenceWater : IDisposable
    {
        public const string Revision = "rippled-water-v1";
        public const string DetailName = "Reference Water Detail";
        public const int CellsX = 64, CellsZ = 96;
        public const int VertexBudget = 7000, TriangleBudget = 13000;
        private Mesh mesh;
        private Material material;
        private GameObject generated;
        private MeshRenderer original;
        private bool originalEnabled, disposed;

        public int VertexCount => mesh == null ? 0 : mesh.vertexCount;
        public int TriangleCount => mesh == null ? 0 : (int)(mesh.GetIndexCount(0) / 3);
        public int RendererCount => generated == null ? 0 : 1;

        public ReferenceWater(Transform site)
        {
            if (site == null) throw new ArgumentNullException(nameof(site));
            try
            {
                var anchor = site.Find("Water Feature/Water Surface");
                if (anchor == null) throw new InvalidOperationException("Missing water anchor.");
                original = anchor.GetComponent<MeshRenderer>();
                if (original == null || original.sharedMaterial == null ||
                    !original.sharedMaterial.HasProperty("_Smoothness") ||
                    !original.sharedMaterial.HasProperty("_Metallic"))
                    throw new InvalidOperationException("Missing reference water material properties.");
                if (anchor.parent.Find(DetailName) != null)
                    throw new InvalidOperationException("Reference water already installed.");
                originalEnabled = original.enabled;
                var size = anchor.localScale;
                mesh = CreateMesh(size);
                material = new Material(original.sharedMaterial) { name = "Reference Rippled Water" };
                material.SetFloat("_Smoothness", .96f);
                material.SetFloat("_Metallic", 0f);
                generated = new GameObject(DetailName);
                generated.transform.SetParent(anchor.parent, false);
                generated.transform.localPosition = anchor.localPosition;
                generated.transform.localRotation = anchor.localRotation;
                generated.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = generated.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                original.enabled = false;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public static Mesh CreateMesh(Vector3 size)
        {
            if (!float.IsFinite(size.x) || !float.IsFinite(size.y) || !float.IsFinite(size.z) ||
                size.x <= 0 || size.y <= 0 || size.z <= 0)
                throw new ArgumentOutOfRangeException(nameof(size));
            int stride = CellsX + 1;
            int topCount = stride * (CellsZ + 1);
            // Four independent side quads keep the perimeter closed and side normals separate.
            var vertices = new Vector3[topCount + 16];
            var uv = new Vector2[vertices.Length];
            var indices = new int[CellsX * CellsZ * 6 + 24];
            for (int z = 0; z <= CellsZ; z++)
            for (int x = 0; x <= CellsX; x++)
            {
                float u = (float)x / CellsX, v = (float)z / CellsZ;
                float px = (u - .5f) * size.x, pz = (v - .5f) * size.z;
                float edge = Mathf.Clamp01(8f * Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)));
                float wave = .5f + .25f * Mathf.Sin(15f * px + 8f * pz)
                    + .15f * Mathf.Sin(27f * pz - 9f * px)
                    + .10f * Mathf.Sin(35f * px + 19f * pz);
                float depth = Mathf.Min(.035f, size.y * .4f) * edge * Mathf.Clamp01(wave);
                int i = z * stride + x;
                vertices[i] = new Vector3(px, size.y * .5f - depth, pz);
                uv[i] = new Vector2(u, v);
            }
            int n = 0;
            for (int z = 0; z < CellsZ; z++)
            for (int x = 0; x < CellsX; x++)
            {
                int i = z * stride + x;
                indices[n++] = i; indices[n++] = i + stride; indices[n++] = i + 1;
                indices[n++] = i + 1; indices[n++] = i + stride; indices[n++] = i + stride + 1;
            }
            // Counterclockwise perimeter viewed from above; outward-facing sides.
            int[] corners = { 0, CellsX, topCount - 1, CellsZ * stride };
            for (int side = 0; side < 4; side++)
            {
                var a = vertices[corners[side]];
                var b = vertices[corners[(side + 1) % 4]];
                int i = topCount + side * 4;
                vertices[i] = a; vertices[i + 1] = b;
                vertices[i + 2] = new Vector3(a.x, -size.y * .5f, a.z);
                vertices[i + 3] = new Vector3(b.x, -size.y * .5f, b.z);
                uv[i] = Vector2.up; uv[i + 1] = Vector2.one;
                uv[i + 2] = Vector2.zero; uv[i + 3] = Vector2.right;
                indices[n++] = i; indices[n++] = i + 1; indices[n++] = i + 2;
                indices[n++] = i + 1; indices[n++] = i + 3; indices[n++] = i + 2;
            }
            if (vertices.Length > VertexBudget || indices.Length / 3 > TriangleBudget)
                throw new InvalidOperationException("Reference water mesh budget exceeded.");
            var result = new Mesh { name = "Reference Water Mesh" };
            try
            {
                result.vertices = vertices;
                result.uv = uv;
                result.triangles = indices;
                result.RecalculateNormals();
                result.RecalculateTangents();
                result.RecalculateBounds();
                return result;
            }
            catch
            {
                Destroy(result);
                throw;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            if (generated != null)
            {
                generated.SetActive(false);
                if (original != null) original.enabled = originalEnabled;
                Destroy(generated);
            }
            Destroy(mesh);
            Destroy(material);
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
