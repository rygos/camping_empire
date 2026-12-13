#if UNITY_EDITOR || (DEVELOPMENT_BUILD && CE_RENDER_BENCHMARK)
using System;
using System.Collections.Generic;
using CampingEmpire.RenderSpike.Benchmark;
using UnityEngine;

namespace CampingEmpire.RenderSpike.Runtime
{
    // In-memory authored texture proxies, shared by capture and native benchmark.
    // No imported third-party assets or mutation of project material assets.
    public sealed class ReferenceSurfaceDetail : IDisposable
    {
        private readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();
        private readonly List<Texture2D> textures = new List<Texture2D>();
        private readonly HashSet<Texture2D> normalTextures = new HashSet<Texture2D>();
        private readonly List<(Renderer Renderer, Material Original)> surfaces =
            new List<(Renderer, Material)>();
        private bool disposed;

        public ReferenceSurfaceDetail(Transform site, string pipeline)
        {
            if (site == null) throw new ArgumentNullException(nameof(site));
            string property = pipeline == "UniversalRenderPipelineAsset" ? "_BaseMap"
                : pipeline == "HDRenderPipelineAsset" ? "_BaseColorMap"
                : throw new ArgumentException("Unsupported reference pipeline.", nameof(pipeline));
            bool hd = pipeline == "HDRenderPipelineAsset";
            string normalProperty = hd ? "_NormalMap" : "_BumpMap";
            try
            {
                foreach (var renderer in site.GetComponentsInChildren<MeshRenderer>())
                {
                    var original = renderer.sharedMaterial;
                    if (original == null || !TryKind(original.name, out var kind, out var scale))
                        continue;
                    if (!original.HasProperty(property))
                        throw new InvalidOperationException("Reference base map shader property missing: " + property);
                    if (!original.HasProperty(normalProperty) ||
                        !(original.GetTexture(normalProperty) is Texture2D normal) ||
                        normal.width != SurfacePattern.Size || normal.height != SurfacePattern.Size ||
                        normal.mipmapCount <= 1 || !original.IsKeywordEnabled("_NORMALMAP") ||
                        (hd && !original.IsKeywordEnabled("_NORMALMAP_TANGENT_SPACE")))
                        throw new InvalidOperationException("Reference normal map or shader variant missing: " + original.name);
                    normalTextures.Add(normal);
                    if (!materials.TryGetValue(original, out var detail))
                    {
                        detail = new Material(original) { name = original.name };
                        materials.Add(original, detail);
                        var texture = new Texture2D(SurfacePattern.Size, SurfacePattern.Size, TextureFormat.RGBA32, true, false)
                        {
                            name = "Reference " + kind + " Grain",
                            wrapMode = TextureWrapMode.Repeat,
                            filterMode = FilterMode.Trilinear,
                            anisoLevel = 4
                        };
                        textures.Add(texture);
                        var data = new Color32[SurfacePattern.Size * SurfacePattern.Size];
                        for (int y = 0; y < SurfacePattern.Size; y++)
                        for (int x = 0; x < SurfacePattern.Size; x++)
                        {
                            byte v = SurfacePattern.Sample(kind, x, y);
                            data[y * SurfacePattern.Size + x] = new Color32(v, v, v, 255);
                        }
                        texture.SetPixels32(data);
                        texture.Apply(true, true);
                        detail.SetTexture(property, texture);
                        detail.SetTextureScale(property, scale);
                        detail.SetTextureScale(normalProperty, scale);
                    }
                    surfaces.Add((renderer, original));
                    renderer.sharedMaterial = detail;
                }
                if (materials.Count != 3 || normalTextures.Count != 3 || surfaces.Count == 0)
                    throw new InvalidOperationException("Reference ground palette incomplete.");
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public int SurfaceCount => surfaces.Count;
        public int TextureCount => textures.Count;
        public int NormalTextureCount => normalTextures.Count;

        private static bool TryKind(string material, out SurfacePattern.Kind kind, out Vector2 scale)
        {
            switch (material)
            {
                case "Grass": kind = SurfacePattern.Kind.Grass; scale = new Vector2(30, 26); return true;
                case "Gravel": kind = SurfacePattern.Kind.Gravel; scale = new Vector2(4, 5); return true;
                case "Road": kind = SurfacePattern.Kind.Road; scale = new Vector2(26, 2.5f); return true;
                default: kind = default; scale = default; return false;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            foreach (var entry in surfaces)
                if (entry.Renderer != null) entry.Renderer.sharedMaterial = entry.Original;
            foreach (var material in materials.Values) Destroy(material);
            foreach (var texture in textures) Destroy(texture);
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
