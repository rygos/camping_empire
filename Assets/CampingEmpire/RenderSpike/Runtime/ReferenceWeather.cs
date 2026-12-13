#if UNITY_EDITOR || (DEVELOPMENT_BUILD && CE_RENDER_BENCHMARK)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CampingEmpire.RenderSpike.Runtime
{
    // Transient benchmark-only weather. The saved reference geometry is never edited.
    public sealed class ReferenceWeather : IDisposable
    {
        public const string Revision = "seeded-rain-v2";
        public const uint Seed = 417u;
        public const float CaptureSeconds = 1.25f;
        private readonly ParticleSystem particles;
        private readonly ParticleSystemRenderer renderer;
        private readonly Material oldParticleMaterial;
        private readonly Material rainMaterial;
        private readonly Dictionary<Material, Material> wetMaterials = new Dictionary<Material, Material>();
        private readonly List<(Renderer Renderer, Material Dry, Material Wet)> surfaces =
            new List<(Renderer, Material, Material)>();
        private bool disposed;

        public ReferenceWeather(Transform site)
        {
            if (site == null) throw new ArgumentNullException(nameof(site));
            particles = site.Find("Rain Volume").GetComponent<ParticleSystem>();
            renderer = particles.GetComponent<ParticleSystemRenderer>();
            oldParticleMaterial = renderer.sharedMaterial;
            var water = site.Find("Water Feature/Water Surface").GetComponent<MeshRenderer>();
            rainMaterial = new Material(water.sharedMaterial) { name = "Reference Rain Streaks" };
            try
            {
                rainMaterial.SetColor("_BaseColor", new Color(.65f, .72f, .79f, 1));
                rainMaterial.SetFloat("_Metallic", 0);
                rainMaterial.SetFloat("_Smoothness", .65f);
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = water.GetComponent<MeshFilter>().sharedMesh;
                renderer.alignment = ParticleSystemRenderSpace.World;
                renderer.sharedMaterial = rainMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particles.transform.localPosition = new Vector3(-15, 8, -6);
                particles.transform.localRotation = Quaternion.Euler(90, 0, 0);
                particles.useAutoRandomSeed = false;
                particles.randomSeed = Seed;
                var main = particles.main;
                main.loop = true;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = 1.2f;
                main.startSpeed = 8f;
                main.startSize3D = true;
                main.startSizeX = .0035f;
                main.startSizeY = .24f;
                main.startSizeZ = .0035f;
                main.maxParticles = 2400;
                var emission = particles.emission;
                emission.enabled = true;
                emission.rateOverTime = 1800;
                var shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(24, 24, .1f);
                shape.randomDirectionAmount = 0;
                shape.alignToDirection = false;

                foreach (var surface in site.GetComponentsInChildren<MeshRenderer>())
                {
                    var dry = surface.sharedMaterial;
                    if (dry == null || (dry.name != "Road" && dry.name != "Gravel" && dry.name != "Grass"))
                        continue;
                    if (!wetMaterials.TryGetValue(dry, out var wet))
                    {
                        wet = new Material(dry) { name = dry.name + " (Wet Reference)" };
                        wet.SetColor("_BaseColor", dry.GetColor("_BaseColor") * new Color(.57f, .57f, .57f, 1f));
                        wet.SetFloat("_Smoothness", Mathf.Max(.72f, dry.GetFloat("_Smoothness")));
                        wetMaterials.Add(dry, wet);
                    }
                    surfaces.Add((surface, dry, wet));
                }
                if (surfaces.Count == 0) throw new InvalidOperationException("Reference wet surfaces missing.");
                SetRain(false, false);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public int ParticleCount => particles.particleCount;
        public int WetSurfaceCount => surfaces.Count;
        public bool IsRainVisible => renderer.enabled;

        public void SetRain(bool enabled, bool animate)
        {
            if (disposed) throw new ObjectDisposedException(nameof(ReferenceWeather));
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            renderer.enabled = enabled;
            foreach (var surface in surfaces)
                surface.Renderer.sharedMaterial = enabled ? surface.Wet : surface.Dry;
            if (!enabled) return;
            particles.useAutoRandomSeed = false;
            particles.randomSeed = Seed;
            // Captures use fixed-step pre-simulation; the player continues the same effect live.
            particles.Simulate(CaptureSeconds, true, true, true);
            if (particles.particleCount == 0)
                throw new InvalidOperationException("Rain pre-simulation produced no particles.");
            if (animate) particles.Play(true);
            else particles.Pause(true);
        }

        public void Dispose()
        {
            if (disposed) return;
            if (particles != null)
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (renderer != null)
            {
                renderer.enabled = false;
                renderer.sharedMaterial = oldParticleMaterial;
            }
            foreach (var surface in surfaces)
                if (surface.Renderer != null) surface.Renderer.sharedMaterial = surface.Dry;
            foreach (var wet in wetMaterials.Values) Destroy(wet);
            Destroy(rainMaterial);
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
