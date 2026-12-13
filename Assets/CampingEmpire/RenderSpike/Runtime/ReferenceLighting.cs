#if UNITY_EDITOR || (DEVELOPMENT_BUILD && CE_RENDER_BENCHMARK)
using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CampingEmpire.RenderSpike.Runtime
{
    // Provisional reference calibration, not production lighting. Both editor
    // captures and dedicated native players use exactly this code.
    public sealed class ReferenceLighting : IDisposable
    {
        public const string Revision = "fixed-exposure-v2";
        private readonly bool hd;
        private readonly Light sun;
        private readonly Light interior;
        private readonly GameObject volumeObject;
        private readonly VolumeProfile profile;
        private readonly FloatParameter exposure;

        public ReferenceLighting(string pipeline, Light sun, Light interior)
        {
            this.sun = sun != null ? sun : throw new ArgumentNullException(nameof(sun));
            this.interior = interior != null ? interior : throw new ArgumentNullException(nameof(interior));
            if (pipeline != "UniversalRenderPipelineAsset" && pipeline != "HDRenderPipelineAsset")
                throw new ArgumentException("Unsupported reference pipeline.", nameof(pipeline));
            hd = pipeline == "HDRenderPipelineAsset";
            if (!hd) return;

            // Resolve the public HDRP volume component from the active package.
            // This keeps the provisional URP project free of an HDRP dependency.
            // Fail explicitly on API drift rather than silently using auto exposure.
            var type = GraphicsSettings.currentRenderPipeline.GetType().Assembly
                .GetType("UnityEngine.Rendering.HighDefinition.Exposure", true);
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            try
            {
                var component = profile.Add(type, false);
                var mode = type.GetField("mode")?.GetValue(component) as VolumeParameter;
                exposure = type.GetField("fixedExposure")?.GetValue(component) as FloatParameter;
                var value = mode?.GetType().GetProperty("value");
                if (exposure == null || value == null || !value.PropertyType.IsEnum)
                    throw new InvalidOperationException("HDRP fixed exposure API unavailable.");
                value.SetValue(mode, Enum.Parse(value.PropertyType, "Fixed"));
                mode.overrideState = true;
                exposure.overrideState = true;
                volumeObject = new GameObject("Reference Fixed Exposure");
                var volume = volumeObject.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 10000;
                volume.weight = 1;
                volume.sharedProfile = profile;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Apply(int segment, Camera camera)
        {
            if (segment < 0 || segment > 2)
                throw new ArgumentOutOfRangeException(nameof(segment));
            if (camera == null)
                throw new ArgumentNullException(nameof(camera));
            bool night = segment == 1;
            bool indoor = segment == 2;
            camera.backgroundColor = night ? new Color(.028f, .04f, .075f) : new Color(.47f, .63f, .79f);
            sun.transform.rotation = night ? Quaternion.Euler(18, 140, 0) : Quaternion.Euler(42, -38, 0);
            sun.color = night ? new Color(.45f, .58f, 1f) : new Color(1f, .94f, .84f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = night ? new Color(.025f, .035f, .06f) : new Color(.32f, .35f, .4f);
            if (hd)
            {
                // HDRP Light.intensity is native lux (directional) / candela (point).
                // Explicit fixed EV per scene avoids auto-adaptation across captures.
                sun.intensity = night ? .3f : 20000f;
                interior.intensity = 45f;
                exposure.value = night ? 10f : indoor ? 10f : 12f;
            }
            else
            {
                sun.intensity = night ? .08f : 1.2f;
                interior.intensity = 1.5f;
            }
        }

        public string Describe(int segment)
        {
            if (segment < 0 || segment > 2)
                throw new ArgumentOutOfRangeException(nameof(segment));
            return hd
                ? (segment == 1 ? "sun=0.3lux;point=45cd;fixedEV=10" : segment == 2
                    ? "sun=20000lux;point=45cd;fixedEV=10" : "sun=20000lux;point=45cd;fixedEV=12")
                : (segment == 1 ? "sun=0.08;point=1.5;URP" : "sun=1.2;point=1.5;URP");
        }

        public void Dispose()
        {
            Destroy(volumeObject);
            if (profile != null)
            {
                foreach (var component in profile.components)
                    Destroy(component);
                Destroy(profile);
            }
        }

        private static void Destroy(UnityEngine.Object value)
        {
            if (value == null) return;
            if (UnityEngine.Application.isPlaying)
                UnityEngine.Object.Destroy(value);
            else
                UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
#endif
