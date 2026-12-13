using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using CampingEmpire.RenderSpike.Runtime;
using CampingEmpire.RenderSpike.Benchmark;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CampingEmpire.RenderSpike
{
    /// <summary>Editor-only, explicitly requested offscreen captures. Not a native-player benchmark.</summary>
    public static class ReferenceCapture
    {
        public readonly struct CaptureCase
        {
            public readonly string Name;
            public readonly string CameraName;
            public readonly bool Night;
            public readonly int Width;
            public readonly int Height;

            public CaptureCase(string name, string camera, bool night, int width, int height)
            {
                Name = name;
                CameraName = camera;
                Night = night;
                Width = width;
                Height = height;
            }

            public string FileName => Name + "-" + Width.ToString(CultureInfo.InvariantCulture)
                + "x" + Height.ToString(CultureInfo.InvariantCulture) + ".png";
        }

        public static IEnumerable<CaptureCase> Cases()
        {
            foreach (int width in new[] { 2560, 3440 })
            {
                yield return new CaptureCase("day", "Overview", false, width, 1440);
                yield return new CaptureCase("night", "Overview", true, width, 1440);
                yield return new CaptureCase("interior", "Interior", false, width, 1440);
                yield return new CaptureCase("pitch-dry", "Pitch Eye Level", false, width, 1440);
                yield return new CaptureCase("pitch-rain", "Pitch Eye Level", false, width, 1440);
                yield return new CaptureCase("water-detail", "Water Detail", false, width, 1440);
                yield return new CaptureCase("guest-detail", "Guest Detail", false, width, 1440);
                yield return new CaptureCase("caravan-detail", "Caravan Detail", false, width, 1440);
            }
        }

        public static bool IsValidRunName(string value)
            => value != null && Regex.IsMatch(value, @"\A[A-Za-z0-9][A-Za-z0-9_-]{0,63}\z");

        [Serializable]
        private sealed class CaptureEvidence
        {
            public string file;
            public string scenario;
            public string camera;
            public int width;
            public int height;
            public string sha256;
            public int minLuminance;
            public int maxLuminance;
            public int sampledPixels;
            public string lighting;
            public bool rain;
            public int particleCount, wetSurfaceCount;
            public double meanLuminance;
            public int p50Luminance, p95Luminance;
            public double clippedBrightFraction;
        }

        [Serializable]
        private sealed class RunEvidence
        {
            public string pipeline;
            public string lightingRevision;
            public string weatherRevision;
            public string surfaceRevision, normalRevision;
            public int detailedSurfaces, proceduralTextures, proceduralNormalTextures;
            public string vegetationRevision;
            public int vegetationRenderers, vegetationVertices, vegetationTriangles, vegetationMaterials;
            public string sanitaryRevision;
            public int sanitaryRenderers, sanitaryVertices, sanitaryTriangles;
            public string waterRevision;
            public int waterRenderers, waterVertices, waterTriangles;
            public string occupantRevision;
            public int occupantRenderers, occupantVertices, occupantTriangles, occupantMaterials;
            public string editor;
            public string graphicsApi;
            public string gpu;
            public string layoutSha256;
            public string manifestSha256;
            public string lockSha256;
            public string graphicsSettingsSha256;
            public string qualitySettingsSha256;
            public string qualification = "editor-proxy-capture-not-native-benchmark";
            public CaptureEvidence[] captures;
        }

        [MenuItem("Camping Empire/Render Spike/Capture Reference (CLI run name required)")]
        public static void Capture()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("A real graphics device is required.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save or close all dirty scenes before capture.");
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-ceCaptureRun");
            if (index < 0 || index + 1 >= args.Length || !IsValidRunName(args[index + 1]))
                throw new ArgumentException("Supply -ceCaptureRun with a unique safe run name.");
            string project = Path.GetDirectoryName(UnityEngine.Application.dataPath);
            string output = Path.Combine(project, "TestResults", "RenderCaptures", args[index + 1]);
            if (Directory.Exists(output))
                throw new IOException("Capture run already exists. Use a new run name.");

            // The reference is opened in isolation so unrelated scene lighting/geometry cannot leak.
            // No scene is saved. Restore previous scene setup even after a failure.
            var setup = EditorSceneManager.GetSceneManagerSetup();
            foreach (var sceneSetup in setup)
                if (sceneSetup.isLoaded && string.IsNullOrEmpty(sceneSetup.path))
                    throw new InvalidOperationException("Save or close the untitled scene before capture.");
            var captures = new List<CaptureEvidence>();
            RunEvidence evidence = null;
            ReferenceLighting lighting = null;
            ReferenceWeather weather = null;
            ReferenceSurfaceDetail detail = null;
            ReferenceVegetation vegetation = null;
            ReferenceWater water = null;
            ReferenceOccupants occupants = null;
            ReferenceSanitary sanitary = null;
            GameObject waterCamera = null, guestCamera = null, caravanCamera = null;
            try
            {
                Scene scene = EditorSceneManager.OpenScene(ReferenceFixture.ScenePath, OpenSceneMode.Single);
                var pipeline = GraphicsSettings.currentRenderPipeline;
                if (pipeline == null)
                    throw new InvalidOperationException("Expected active render pipeline.");
                string pipelineName = pipeline.GetType().Name;
                if (pipelineName != "UniversalRenderPipelineAsset" && pipelineName != "HDRenderPipelineAsset")
                    throw new InvalidOperationException("Unsupported pipeline: " + pipelineName);
                var sun = scene.GetRootGameObjects().Single(o => o.name == "Reference Sun").GetComponent<Light>();
                var anchors = scene.GetRootGameObjects().Single(o => o.name == "Camera Anchors").transform;
                string snapshot = ReferenceSnapshot.Describe(scene);
                var interior = scene.GetRootGameObjects().Single(o => o.name == "Reference Site").transform
                    .Find("Sanitary Interior/Interior Light").GetComponent<Light>();
                lighting = new ReferenceLighting(pipelineName, sun, interior);
                var site = scene.GetRootGameObjects().Single(o => o.name == "Reference Site").transform;
                detail = new ReferenceSurfaceDetail(site, pipelineName);
                vegetation = new ReferenceVegetation(site);
                water = new ReferenceWater(site);
                occupants = new ReferenceOccupants(site);
                sanitary = new ReferenceSanitary(site);
                // Clone the pipeline-configured overview camera without changing saved anchors.
                waterCamera = UnityEngine.Object.Instantiate(anchors.Find("Overview").gameObject, anchors);
                waterCamera.name = "Water Detail";
                var pond = site.Find("Water Feature");
                waterCamera.transform.position = pond.TransformPoint(new Vector3(6f, 4f, -7f));
                waterCamera.transform.LookAt(pond.TransformPoint(new Vector3(0f, .12f, 0f)));
                var guest = site.Find("Guest Proxies/Guest 01");
                guestCamera = UnityEngine.Object.Instantiate(anchors.Find("Overview").gameObject, anchors);
                guestCamera.name = "Guest Detail";
                guestCamera.transform.position = guest.position + new Vector3(2f, .5f, -3f);
                guestCamera.transform.LookAt(guest.position);
                var caravan = site.Find("Caravans/Caravan 01");
                caravanCamera = UnityEngine.Object.Instantiate(anchors.Find("Overview").gameObject, anchors);
                caravanCamera.name = "Caravan Detail";
                caravanCamera.transform.position = caravan.TransformPoint(new Vector3(6f, 3f, 7f));
                caravanCamera.transform.LookAt(caravan.TransformPoint(new Vector3(0f, 1.4f, 0f)));
                weather = new ReferenceWeather(site);
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "layout.txt"), snapshot, new UTF8Encoding(false));
                foreach (var item in Cases())
                {
                    var camera = anchors.Find(item.CameraName).GetComponent<Camera>();
                    foreach (var other in anchors.GetComponentsInChildren<Camera>())
                        other.enabled = other == camera;
                    int segment = item.Night ? 1 : item.Name == "interior" ? 2 : 0;
                    lighting.Apply(segment, camera);
                    bool rain = item.Name == "pitch-rain";
                    weather.SetRain(rain, false);
                    var captured = CaptureOne(camera, item, output);
                    captured.lighting = lighting.Describe(segment);
                    captured.rain = rain;
                    captured.particleCount = weather.ParticleCount;
                    captured.wetSurfaceCount = rain ? weather.WetSurfaceCount : 0;
                    captures.Add(captured);
                }
                evidence = new RunEvidence
                {
                    pipeline = pipelineName,
                    lightingRevision = ReferenceLighting.Revision,
                    weatherRevision = ReferenceWeather.Revision,
                    surfaceRevision = SurfacePattern.Revision, detailedSurfaces = detail.SurfaceCount,
                    proceduralTextures = detail.TextureCount,
                    normalRevision = SurfacePattern.NormalRevision, proceduralNormalTextures = detail.NormalTextureCount,
                    vegetationRevision = VegetationLayout.Revision, vegetationRenderers = vegetation.RendererCount,
                    vegetationVertices = vegetation.VertexCount, vegetationTriangles = vegetation.TriangleCount,
                    vegetationMaterials = vegetation.MaterialCount,
                    waterRevision = ReferenceWater.Revision, waterRenderers = water.RendererCount,
                    waterVertices = water.VertexCount, waterTriangles = water.TriangleCount,
                    occupantRevision = ReferenceOccupants.Revision, occupantRenderers = occupants.RendererCount,
                    occupantVertices = occupants.VertexCount, occupantTriangles = occupants.TriangleCount,
                    occupantMaterials = occupants.MaterialCount,
                    sanitaryRevision = ReferenceSanitary.Revision, sanitaryRenderers = sanitary.RendererCount,
                    sanitaryVertices = sanitary.VertexCount, sanitaryTriangles = sanitary.TriangleCount,
                    editor = UnityEngine.Application.unityVersion,
                    graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                    gpu = SystemInfo.graphicsDeviceName,
                    layoutSha256 = Hash(Encoding.UTF8.GetBytes(snapshot)),
                    manifestSha256 = Hash(File.ReadAllBytes(Path.Combine(project, "Packages/manifest.json"))),
                    lockSha256 = Hash(File.ReadAllBytes(Path.Combine(project, "Packages/packages-lock.json"))),
                    graphicsSettingsSha256 = Hash(File.ReadAllBytes(Path.Combine(project, "ProjectSettings/GraphicsSettings.asset"))),
                    qualitySettingsSha256 = Hash(File.ReadAllBytes(Path.Combine(project, "ProjectSettings/QualitySettings.asset"))),
                    captures = captures.ToArray()
                };
            }
            finally
            {
                weather?.Dispose();
                if (caravanCamera != null) UnityEngine.Object.DestroyImmediate(caravanCamera);
                if (guestCamera != null) UnityEngine.Object.DestroyImmediate(guestCamera);
                if (waterCamera != null) UnityEngine.Object.DestroyImmediate(waterCamera);
                sanitary?.Dispose();
                occupants?.Dispose();
                water?.Dispose();
                vegetation?.Dispose();
                detail?.Dispose();
                lighting?.Dispose();
                // Restore saved scenes from disk, discarding only transient capture modifications.
                if (setup.Length == 0)
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                else
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
            File.WriteAllText(Path.Combine(output, "summary.json"), JsonUtility.ToJson(evidence, true) + "\n");
            Debug.Log("CE_REFERENCE_CAPTURES_READY " + evidence.pipeline + " " + captures.Count + " " + args[index + 1]);
        }

        private static CaptureEvidence CaptureOne(Camera camera, CaptureCase item, string output)
        {
            var target = new RenderTexture(item.Width, item.Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var pixels = new Texture2D(item.Width, item.Height, TextureFormat.RGB24, false, false);
            var previous = RenderTexture.active;
            float priorAspect = camera.aspect;
            try
            {
                if (!target.Create())
                    throw new InvalidOperationException("Render texture allocation failed.");
                camera.aspect = (float)item.Width / item.Height;
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("Pipeline does not support a standard render request.");
                // A few requests settle initialization. These are not timing samples.
                for (int i = 0; i < 4; i++)
                    RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, item.Width, item.Height), 0, 0, false);
                pixels.Apply(false, false);
                var data = pixels.GetPixels32();
                var contrast = MeasureContrast(data);
                var luminance = MeasureLuminance(data);
                if (contrast.SampleCount < 1000 || contrast.Maximum - contrast.Minimum < 8)
                    throw new InvalidOperationException("Capture lacks measurable image contrast: " + item.FileName);
                byte[] png = pixels.EncodeToPNG();
                if (png == null || png.Length == 0)
                    throw new InvalidOperationException("PNG encoding failed.");
                File.WriteAllBytes(Path.Combine(output, item.FileName), png);
                return new CaptureEvidence
                {
                    file = item.FileName, scenario = item.Name, camera = item.CameraName,
                    width = item.Width, height = item.Height, sha256 = Hash(png),
                    minLuminance = contrast.Minimum, maxLuminance = contrast.Maximum, sampledPixels = contrast.SampleCount,
                    meanLuminance = luminance.Mean, p50Luminance = luminance.P50,
                    p95Luminance = luminance.P95, clippedBrightFraction = luminance.BrightFraction
                };
            }
            finally
            {
                camera.aspect = priorAspect;
                RenderTexture.active = previous;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }

        public static (int Minimum, int Maximum, int SampleCount) MeasureContrast(Color32[] data)
        {
            if (data == null || data.Length == 0)
                throw new ArgumentException("Expected a nonempty image.", nameof(data));
            int minimum = 255, maximum = 0, sampled = 0;
            for (int i = 0; i < data.Length; i += 97)
            {
                Color32 c = data[i];
                int luminance = (54 * c.r + 183 * c.g + 19 * c.b) / 256;
                minimum = Math.Min(minimum, luminance);
                maximum = Math.Max(maximum, luminance);
                sampled++;
            }
            return (minimum, maximum, sampled);
        }

        public static (double Mean, int P50, int P95, double BrightFraction) MeasureLuminance(Color32[] data)
        {
            if (data == null || data.Length == 0)
                throw new ArgumentException("Expected a nonempty image.", nameof(data));
            var histogram = new int[256];
            long sum = 0;
            int samples = 0, bright = 0;
            for (int i = 0; i < data.Length; i += 97)
            {
                Color32 c = data[i];
                int value = (54 * c.r + 183 * c.g + 19 * c.b) / 256;
                histogram[value]++;
                sum += value;
                samples++;
                if (value >= 250) bright++;
            }
            int Rank(double fraction)
            {
                int target = (int)Math.Ceiling(samples * fraction), cumulative = 0;
                for (int i = 0; i < histogram.Length; i++)
                {
                    cumulative += histogram[i];
                    if (cumulative >= target) return i;
                }
                throw new InvalidOperationException("Invalid luminance histogram.");
            }
            return ((double)sum / samples, Rank(.5), Rank(.95), (double)bright / samples);
        }

        private static string Hash(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
    }
}
