#if DEVELOPMENT_BUILD && CE_RENDER_BENCHMARK
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CampingEmpire.RenderSpike.Benchmark;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Profiling;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace CampingEmpire.RenderSpike.Runtime
{
    // Only compiled into dedicated development benchmark players, never the ordinary game.
    public sealed class NativeBenchmarkRunner : MonoBehaviour
    {
        private BenchmarkRunOptions options;
        private string output;
        private Camera[] cameras;
        private ReferenceLighting lighting;
        private ReferenceWeather weather;
        private ReferenceSurfaceDetail detail;
        private ReferenceVegetation vegetation;
        private ReferenceWater water;
        private ReferenceOccupants occupants;
        private ReferenceSanitary sanitary;
        private int segment = -1;
        private double start;
        private double previous;
        private double nextMemory;
        private ulong lastTiming;
        private bool running;
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private readonly List<double> frames = new List<double>();
        private readonly List<double> cpu = new List<double>();
        private readonly List<double> gpu = new List<double>();
        private readonly List<(double Elapsed, int Segment, double Wall, ulong Timestamp, double Cpu, double Gpu,
            long? GcBytes, long? HarnessEvents, double HarnessMs)> frameRows =
            new List<(double, int, double, ulong, double, double, long?, long?, double)>();
        private int frameBufferInitialCapacity;
        private const int AllocationRecorderCapacity = 524288;
        private ProfilerRecorder allocationRecorder, harnessRecorder;
        private const int HarnessRecorderCapacity = 16384;
        private int lastAllocationCount;
        private bool allocationRecorderReady, harnessCounterReady;
        private long? harnessProbeBaseline, harnessProbeAllocated;
        private readonly BenchmarkProtocol.AllocationSeries gcAllocations = new BenchmarkProtocol.AllocationSeries();
        private readonly BenchmarkProtocol.AllocationSeries harnessAllocations = new BenchmarkProtocol.AllocationSeries();
        private readonly List<double> harnessTimes = new List<double>();
        private readonly List<string> memoryRows = new List<string>(128);
        private int memorySamples, rssSamples, driverSamples, allocatedSamples, residentSamples;
        private int uniqueTimingSamples, repeatedTimingSamples;
        private int rainParticleSamples, minimumRainParticles = int.MaxValue;
        private readonly int[] routeSamples = new int[BenchmarkProtocol.SegmentCount];
        private long peakRss, peakUnityDriver, peakDrmAllocated, peakDrmResident;
        private string drmDevice = "";
        private bool ambiguousDrm;

        [Serializable]
        private sealed class TimingSummary
        {
            public bool available;
            public int count;
            public double p50Ms, p95Ms, p99Ms, maxMs;
        }

        [Serializable]
        private sealed class MemorySummary
        {
            public string scope;
            public bool available;
            public int samples;
            public long peakBytes;
        }

        [Serializable]
        private sealed class AllocationSummary
        {
            public string scope;
            public bool available, complete;
            public int observations, count;
            public long totalBytes, peakBytes;
        }

        [Serializable]
        private sealed class EventSummary
        {
            public string scope;
            public bool available, complete;
            public int observations, count;
            public long totalEvents, peakEvents;
        }

        [Serializable]
        private sealed class Summary
        {
            public string qualification;
            public string editor, pipeline, graphicsApi, driver, gpu, cpuModel, os;
            public int width, height, repetition, warmupSeconds, measurementSeconds, vsyncCount, targetFrameRate;
            public float dynamicWidthScale, dynamicHeightScale;
            public string quality, timingWindow, drmDevice, lightingRevision, weatherRevision, routeRevision, surfaceRevision;
            public string normalRevision;
            public int detailedSurfaces, proceduralTextures, proceduralNormalTextures;
            public string vegetationRevision;
            public int vegetationRenderers, vegetationVertices, vegetationTriangles, vegetationMaterials;
            public string sanitaryRevision;
            public int sanitaryRenderers, sanitaryVertices, sanitaryTriangles;
            public string waterRevision;
            public int waterRenderers, waterVertices, waterTriangles;
            public string occupantRevision;
            public int occupantRenderers, occupantVertices, occupantTriangles, occupantMaterials;
            public bool frameTimingEnabled, routeComplete, telemetryComplete;
            public int uniqueTimingSamples, repeatedTimingSamples, memorySamples;
            public int[] routeSamples;
            public int rainParticleSamples, minimumRainParticles;
            public TimingSummary wallFrame, cpuFrame, gpuFrame, harnessUpdate;
            public string allocationRevision, allocationWindow;
            public int allocationRecorderCapacity, allocationRecorderSamples, harnessRecorderCapacity;
            public int frameBufferInitialCapacity, frameBufferFinalMaxCapacity;
            public bool frameBufferGrowthDetected;
            public long harnessProbeBaselineEvents, harnessProbeAllocatedEvents;
            public bool allocationRecorderReady, harnessCounterReady;
            public AllocationSummary gcAllocatedInFrame;
            public EventSummary harnessMainThreadAllocationEvents;
            public MemorySummary residentRam, unityGraphicsDriverAllocation, drmVramAllocated, drmVramResident;
        }

        [Serializable]
        private sealed class NativeCaptureEntry
        {
            public string name, file, sha256;
            public int width, height, camera, lighting, rainParticles, wetSurfaces, bytes;
            public bool rain;
        }

        [Serializable]
        private sealed class NativeCaptureManifest
        {
            public string scope = "native-framebuffer-not-benchmark";
            public string editor, pipeline, graphicsApi, driver, gpu, quality, normalRevision, lightingRevision, weatherRevision;
            public int width, height, proceduralNormalTextures, detailedSurfaces;
            public float dynamicWidthScale, dynamicHeightScale;
            public NativeCaptureEntry[] captures;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartDedicatedPlayer()
        {
            if (SceneManager.GetActiveScene().name != "Reference")
            {
                Debug.LogError("CE_BENCHMARK_FAIL wrong initial scene");
                UnityEngine.Application.Quit(1);
                return;
            }
            var go = new GameObject("Dedicated Native Benchmark");
            go.AddComponent<NativeBenchmarkRunner>();
        }

        private IEnumerator Start()
        {
            // Validate and prepare before starting the timed window.
            try
            {
                options = BenchmarkRunOptions.Parse(Environment.GetCommandLineArgs());
                string executableRoot = Path.GetDirectoryName(UnityEngine.Application.dataPath);
                output = Path.Combine(executableRoot, "BenchmarkResults", options.Name);
                if (Directory.Exists(output))
                    throw new IOException("Benchmark run name already exists.");
                var scene = SceneManager.GetActiveScene();
                var anchors = scene.GetRootGameObjects().Single(o => o.name == "Camera Anchors").transform;
                cameras = new[] { anchors.Find("Overview").GetComponent<Camera>(),
                    anchors.Find("Pitch Eye Level").GetComponent<Camera>(), anchors.Find("Interior").GetComponent<Camera>() };
                var sun = scene.GetRootGameObjects().Single(o => o.name == "Reference Sun").GetComponent<Light>();
                var interior = scene.GetRootGameObjects().Single(o => o.name == "Reference Site").transform
                    .Find("Sanitary Interior/Interior Light").GetComponent<Light>();
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Vulkan || GraphicsSettings.currentRenderPipeline == null)
                    throw new InvalidOperationException("Vulkan graphics device and SRP required.");
                lighting = new ReferenceLighting(GraphicsSettings.currentRenderPipeline.GetType().Name, sun, interior);
                var site = scene.GetRootGameObjects().Single(o => o.name == "Reference Site").transform;
                detail = new ReferenceSurfaceDetail(site, GraphicsSettings.currentRenderPipeline.GetType().Name);
                vegetation = new ReferenceVegetation(site);
                water = new ReferenceWater(site);
                occupants = new ReferenceOccupants(site);
                sanitary = new ReferenceSanitary(site);
                weather = new ReferenceWeather(site);
                QualitySettings.vSyncCount = 0;
                UnityEngine.Application.targetFrameRate = -1;
                UnityEngine.Application.runInBackground = true;
                Screen.SetResolution(options.Run.Width, options.Run.Height, FullScreenMode.Windowed);
                ScalableBufferManager.ResizeBuffers(1f, 1f);
                Directory.CreateDirectory(output);
                ApplySegment(0);
            }
            catch (Exception ex)
            {
                Fail(ex);
                yield break;
            }

            // Resolution requests take effect at the end of a frame.
            double deadline = Time.realtimeSinceStartupAsDouble + 8;
            while ((Screen.width != options.Run.Width || Screen.height != options.Run.Height)
                && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            if (Screen.width != options.Run.Width || Screen.height != options.Run.Height)
            {
                Fail(new InvalidOperationException("Requested framebuffer resolution was not obtained."));
                yield break;
            }
            if (options.CaptureOnly)
            {
                yield return CaptureOnly();
                yield break;
            }
            try
            {
                // Reserve all measured-frame buffers outside the timed interval. Capture-only
                // never allocates these backing arrays. Preserve all samples if a faster machine
                // exceeds the reservation, but report that measurement as incomplete.
                frameBufferInitialCapacity = options.FrameBufferCapacity;
                frames.Capacity = cpu.Capacity = gpu.Capacity = harnessTimes.Capacity = frameRows.Capacity = frameBufferInitialCapacity;
                // Non-wrapping counter: an unchanged count cannot masquerade as a
                // new zero-allocation frame. Exhaustion is incomplete telemetry.
                allocationRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory,
                    "GC Allocated In Frame", AllocationRecorderCapacity,
                    ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.SumAllSamplesInFrame);
                allocationRecorderReady = allocationRecorder.Valid &&
                    allocationRecorder.UnitType == ProfilerMarkerDataUnit.Bytes;
                lastAllocationCount = allocationRecorderReady ? allocationRecorder.Count : 0;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException)
            {
                Debug.LogWarning("GC allocation recorder unavailable: " + ex.GetType().Name);
            }
            // The Mono byte-counter probe failed on every native v1 run.
            // Unity documents GC.Alloc marker counts for a bounded current-thread scope.
            // Counts are allocation events, not bytes or marker duration.
            try
            {
                harnessRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal,
                    "GC.Alloc", HarnessRecorderCapacity,
                    ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
                if (harnessRecorder.Valid)
                {
                    // Prime the native calls before comparing a baseline and a known allocation.
                    BeginHarness();
                    EndHarness();
                    BeginHarness();
                    harnessProbeBaseline = EndHarness();
                    BeginHarness();
                    var probe = new byte[4096];
                    GC.KeepAlive(probe);
                    harnessProbeAllocated = EndHarness();
                    harnessCounterReady = harnessProbeBaseline.HasValue && harnessProbeAllocated.HasValue &&
                        harnessProbeAllocated.Value > harnessProbeBaseline.Value;
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException)
            {
                Debug.LogWarning("Harness GC.Alloc recorder unavailable: " + ex.GetType().Name);
            }
            start = previous = Time.realtimeSinceStartupAsDouble;
            nextMemory = options.WarmupSeconds;
            running = true;
            Debug.Log("CE_BENCHMARK_START " + options.Name + " " + Screen.width + "x" + Screen.height);
        }

        private IEnumerator CaptureOnly()
        {
            // Dedicated mode: never start recorders, measurement clock or Update sampling.
            // Fixed seeded rain, and allow several actual rendered frames for SRP history.
            var entries = new List<NativeCaptureEntry>();
            foreach (var item in BenchmarkRunOptions.CaptureCases)
            {
                try
                {
                    var selected = cameras[item.Camera];
                    foreach (var camera in cameras) camera.enabled = camera == selected;
                    lighting.Apply(item.Lighting, selected);
                    weather.SetRain(item.Rain, false);
                }
                catch (Exception ex)
                {
                    Fail(ex);
                    yield break;
                }

                double until = Time.realtimeSinceStartupAsDouble + 1;
                int settledFrames = 0;
                var endOfFrame = new WaitForEndOfFrame();
                do
                {
                    yield return endOfFrame;
                    settledFrames++;
                } while (settledFrames < 32 || Time.realtimeSinceStartupAsDouble < until);

                try
                {
                    entries.Add(CaptureFrame(item));
                }
                catch (Exception ex)
                {
                    Fail(ex);
                    yield break;
                }
            }

            try
            {
                var manifest = new NativeCaptureManifest
                {
                    editor = UnityEngine.Application.unityVersion,
                    pipeline = GraphicsSettings.currentRenderPipeline.GetType().Name,
                    graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                    driver = SystemInfo.graphicsDeviceVersion,
                    gpu = SystemInfo.graphicsDeviceName,
                    quality = QualitySettings.names[QualitySettings.GetQualityLevel()],
                    dynamicWidthScale = ScalableBufferManager.widthScaleFactor,
                    dynamicHeightScale = ScalableBufferManager.heightScaleFactor,
                    normalRevision = SurfacePattern.NormalRevision,
                    lightingRevision = ReferenceLighting.Revision,
                    weatherRevision = ReferenceWeather.Revision,
                    width = Screen.width, height = Screen.height,
                    proceduralNormalTextures = detail.NormalTextureCount,
                    detailedSurfaces = detail.SurfaceCount,
                    captures = entries.ToArray()
                };
                File.WriteAllText(Path.Combine(output, "capture-manifest.json"),
                    JsonUtility.ToJson(manifest, true) + "\n");
                Debug.Log("CE_NATIVE_CAPTURES_READY " + options.Name + " " + entries.Count);
                UnityEngine.Application.Quit(0);
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private NativeCaptureEntry CaptureFrame(BenchmarkRunOptions.CaptureCase item)
        {
            if (Screen.width != options.Run.Width || Screen.height != options.Run.Height ||
                ScalableBufferManager.widthScaleFactor != 1f || ScalableBufferManager.heightScaleFactor != 1f)
                throw new InvalidOperationException("Capture framebuffer resolution or scale changed.");
            int particles = weather.ParticleCount;
            if (weather.IsRainVisible != item.Rain || (item.Rain ? particles <= 0 : particles != 0))
                throw new InvalidOperationException("Capture rain state is incorrect.");
            Texture2D texture = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                if (texture == null || texture.width != options.Run.Width || texture.height != options.Run.Height)
                    throw new InvalidOperationException("Native screenshot has incorrect dimensions.");
                byte[] png = texture.EncodeToPNG();
                if (png == null || png.Length == 0)
                    throw new InvalidOperationException("Native PNG encoding failed.");
                string file = item.Name + ".png";
                File.WriteAllBytes(Path.Combine(output, file), png);
                using var sha = SHA256.Create();
                return new NativeCaptureEntry
                {
                    name = item.Name, file = file,
                    sha256 = BitConverter.ToString(sha.ComputeHash(png)).Replace("-", "").ToLowerInvariant(),
                    width = texture.width, height = texture.height, bytes = png.Length,
                    camera = item.Camera, lighting = item.Lighting, rain = item.Rain,
                    rainParticles = particles, wetSurfaces = item.Rain ? weather.WetSurfaceCount : 0
                };
            }
            finally
            {
                if (texture != null) Destroy(texture);
            }
        }

        private void Update()
        {
            if (!running)
                return;
            try
            {
                long harnessStart = Stopwatch.GetTimestamp();
                if (harnessCounterReady) BeginHarness();
                long? gcBytes = ReadAllocation();
                double now = Time.realtimeSinceStartupAsDouble;
                double elapsed = now - start;
                if (Screen.width != options.Run.Width || Screen.height != options.Run.Height)
                    throw new InvalidOperationException("Framebuffer resolution changed during benchmark.");
                if (elapsed >= options.WarmupSeconds + options.MeasurementSeconds)
                {
                    running = false;
                    if (harnessCounterReady) EndHarness();
                    Finish();
                    return;
                }

                bool measure = options.IsMeasurementTime(elapsed) && options.IsMeasurementTime(previous - start);
                double wallMs = (now - previous) * 1000d;
                previous = now;
                double cpuMs = 0, gpuMs = 0;
                bool fresh = false;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) == 1)
                {
                    var value = timing[0];
                    // Native timings are asynchronous. Never duplicate a returned frame or
                    // substitute wall time for a missing CPU/GPU timestamp.
                    fresh = value.frameStartTimestamp != 0 && value.frameStartTimestamp > lastTiming;
                    if (fresh)
                    {
                        lastTiming = value.frameStartTimestamp;
                        cpuMs = value.cpuFrameTime;
                        gpuMs = value.gpuFrameTime;
                    }
                    else if (measure)
                        repeatedTimingSamples++;
                }
                int rowIndex = -1;
                if (measure && Positive(wallMs))
                {
                    frames.Add(wallMs);
                    routeSamples[segment]++;
                    if (segment == 3)
                    {
                        rainParticleSamples++;
                        minimumRainParticles = Math.Min(minimumRainParticles, weather.ParticleCount);
                    }
                    if (fresh)
                    {
                        uniqueTimingSamples++;
                        if (Positive(cpuMs)) cpu.Add(cpuMs);
                        if (Positive(gpuMs)) gpu.Add(gpuMs);
                    }
                    gcAllocations.Add(gcBytes);
                    rowIndex = frameRows.Count;
                    frameRows.Add((elapsed, segment, wallMs, fresh ? lastTiming : 0,
                        fresh && Positive(cpuMs) ? cpuMs : 0, fresh && Positive(gpuMs) ? gpuMs : 0,
                        gcBytes, null, 0));
                }
                if (options.IsMeasurementTime(elapsed) && elapsed >= nextMemory)
                {
                    SampleMemory(elapsed);
                    nextMemory = Math.Floor(elapsed) + 1;
                }
                ApplySegment(options.RouteSegment(elapsed));
                long? harnessEvents = harnessCounterReady ? EndHarness() : (long?)null;
                if (rowIndex >= 0)
                {
                    double harnessMs = (Stopwatch.GetTimestamp() - harnessStart) * 1000d / Stopwatch.Frequency;
                    harnessAllocations.Add(harnessEvents);
                    if (Positive(harnessMs)) harnessTimes.Add(harnessMs);
                    var row = frameRows[rowIndex];
                    row.HarnessEvents = harnessEvents;
                    row.HarnessMs = harnessMs;
                    frameRows[rowIndex] = row;
                }
            }
            catch (Exception ex)
            {
                running = false;
                Fail(ex);
            }
        }

        private long? ReadAllocation()
        {
            if (!allocationRecorderReady || !allocationRecorder.Valid) return null;
            int count = allocationRecorder.Count;
            bool fresh = BenchmarkProtocol.IsFreshAllocationSample(lastAllocationCount, count, allocationRecorder.Capacity);
            lastAllocationCount = count;
            if (!fresh) return null;
            long value = allocationRecorder.GetSample(count - 1).Value;
            return value >= 0 ? value : (long?)null;
        }

        private void BeginHarness()
        {
            harnessRecorder.Reset();
            harnessRecorder.Start();
        }

        private long? EndHarness()
        {
            if (!harnessRecorder.Valid) return null;
            harnessRecorder.Stop();
            return BenchmarkProtocol.BoundedEventCount(harnessRecorder.Count, harnessRecorder.Capacity);
        }

        private void ApplySegment(int next)
        {
            if (segment == next)
                return;
            segment = next;
            var selected = next == 2 ? cameras[2] : next == 3 ? cameras[1] : cameras[0];
            foreach (var camera in cameras)
                camera.enabled = camera == selected;
            lighting.Apply(next == 3 ? 0 : next, selected);
            weather.SetRain(next == 3, true);
        }

        private void SampleMemory(double elapsed)
        {
            memorySamples++;
            long? rss = null, driver = null, allocated = null, resident = null;
            try
            {
                using var process = Process.GetCurrentProcess();
                long value = process.WorkingSet64;
                if (value > 0) rss = value;
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException ||
                                       ex is NotSupportedException) { }
            long driverValue = Profiler.GetAllocatedMemoryForGraphicsDriver();
            if (driverValue > 0) driver = driverValue;
            if (UnityEngine.Application.platform == RuntimePlatform.LinuxPlayer)
            {
                var contents = new List<string>();
                try
                {
                    foreach (string fd in Directory.EnumerateFiles("/proc/self/fdinfo"))
                    {
                        try { contents.Add(File.ReadAllText(fd)); }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                }
                catch (IOException) { contents.Clear(); }
                catch (UnauthorizedAccessException) { contents.Clear(); }
                // Do not sum across devices or pretend shared client buffers are exclusive VRAM.
                var readings = DrmMemory.Read(contents).Where(r => r.AllocatedBytes.HasValue || r.ResidentBytes.HasValue).ToArray();
                if (readings.Length == 1)
                {
                    var reading = readings[0];
                    string device = reading.Driver + ":" + reading.Device;
                    if (drmDevice.Length == 0) drmDevice = device;
                    if (drmDevice != device) ambiguousDrm = true;
                    if (!ambiguousDrm)
                    {
                        allocated = reading.AllocatedBytes;
                        resident = reading.ResidentBytes;
                    }
                }
                else if (readings.Length > 1)
                    ambiguousDrm = true;
            }
            Record(rss, ref peakRss, ref rssSamples);
            Record(driver, ref peakUnityDriver, ref driverSamples);
            Record(allocated, ref peakDrmAllocated, ref allocatedSamples);
            Record(resident, ref peakDrmResident, ref residentSamples);
            memoryRows.Add(F(elapsed) + "," + L(rss) + "," + L(driver) + "," + L(allocated) + "," + L(resident));
        }

        private static void Record(long? value, ref long peak, ref int count)
        {
            if (!value.HasValue) return;
            count++;
            peak = Math.Max(peak, value.Value);
        }

        private void Finish()
        {
            int finalCapacity = Math.Max(Math.Max(frames.Capacity, cpu.Capacity),
                Math.Max(Math.Max(gpu.Capacity, harnessTimes.Capacity), frameRows.Capacity));
            var result = new Summary
            {
                qualification = options.Qualification ? "short-qualification-not-gate" : "full-duration-reference-proxy",
                editor = UnityEngine.Application.unityVersion,
                pipeline = GraphicsSettings.currentRenderPipeline.GetType().Name,
                graphicsApi = SystemInfo.graphicsDeviceType.ToString(), driver = SystemInfo.graphicsDeviceVersion,
                gpu = SystemInfo.graphicsDeviceName, cpuModel = SystemInfo.processorType, os = SystemInfo.operatingSystem,
                width = Screen.width, height = Screen.height, repetition = options.Run.Repetition,
                warmupSeconds = options.WarmupSeconds, measurementSeconds = options.MeasurementSeconds,
                vsyncCount = QualitySettings.vSyncCount, targetFrameRate = UnityEngine.Application.targetFrameRate,
                dynamicWidthScale = ScalableBufferManager.widthScaleFactor, dynamicHeightScale = ScalableBufferManager.heightScaleFactor,
                quality = QualitySettings.names[QualitySettings.GetQualityLevel()],
                lightingRevision = ReferenceLighting.Revision,
                weatherRevision = ReferenceWeather.Revision, routeRevision = BenchmarkProtocol.RouteRevision,
                surfaceRevision = SurfacePattern.Revision, detailedSurfaces = detail.SurfaceCount, proceduralTextures = detail.TextureCount,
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
                rainParticleSamples = rainParticleSamples, minimumRainParticles = rainParticleSamples > 0 ? minimumRainParticles : 0,
                timingWindow = "wall frames fully within measurement; asynchronous native timings retrieved within window, boundary latency possible",
                frameTimingEnabled = FrameTimingManager.IsFeatureEnabled(),
                uniqueTimingSamples = uniqueTimingSamples, repeatedTimingSamples = repeatedTimingSamples,
                routeSamples = routeSamples, routeComplete = routeSamples.All(n => n > 0),
                memorySamples = memorySamples, drmDevice = ambiguousDrm ? "ambiguous" : drmDevice,
                wallFrame = Describe(frames), cpuFrame = Describe(cpu), gpuFrame = Describe(gpu),
                allocationRevision = "gc-frame-counter-v3-reserved-buffers",
                frameBufferInitialCapacity = frameBufferInitialCapacity,
                frameBufferFinalMaxCapacity = finalCapacity,
                frameBufferGrowthDetected = finalCapacity > frameBufferInitialCapacity,
                allocationWindow = "GC bytes from last completed frame, current Update main-thread GC.Alloc events and duration; no subtraction or scene-only claim",
                allocationRecorderReady = allocationRecorderReady, harnessCounterReady = harnessCounterReady,
                allocationRecorderCapacity = allocationRecorderReady ? allocationRecorder.Capacity : 0,
                allocationRecorderSamples = lastAllocationCount,
                harnessRecorderCapacity = harnessRecorder.Valid ? harnessRecorder.Capacity : 0,
                harnessProbeBaselineEvents = harnessProbeBaseline ?? -1,
                harnessProbeAllocatedEvents = harnessProbeAllocated ?? -1,
                gcAllocatedInFrame = Allocation("Unity GC Allocated In Frame counter, includes benchmark harness", gcAllocations),
                harnessMainThreadAllocationEvents = Events("current Update main-thread GC.Alloc event count, includes sampling and route changes, excludes final accounting; not bytes", harnessAllocations),
                harnessUpdate = Describe(harnessTimes),
                residentRam = Memory("process working set/RSS, sampled peak", peakRss, rssSamples),
                unityGraphicsDriverAllocation = Memory("Unity graphics driver allocation estimate, not physical VRAM", peakUnityDriver, driverSamples),
                drmVramAllocated = Memory("Linux DRM client VRAM allocation, may include shared buffers", peakDrmAllocated, ambiguousDrm ? 0 : allocatedSamples),
                drmVramResident = Memory("Linux DRM client resident VRAM, may include shared buffers", peakDrmResident, ambiguousDrm ? 0 : residentSamples)
            };
            // Qualification fails if the instrumentation cannot provide the requested series.
            // A partial report remains useful and is retained; missing data are not zero-duration samples.
            result.telemetryComplete = !result.frameBufferGrowthDetected && result.frameTimingEnabled && result.routeComplete && frames.Count > 0 && rainParticleSamples == routeSamples[3] && minimumRainParticles > 0 &&
                result.dynamicWidthScale == 1f && result.dynamicHeightScale == 1f &&
                cpu.Count >= frames.Count * .9 && gpu.Count >= frames.Count * .9 &&
                rssSamples == memorySamples && memorySamples == options.MeasurementSeconds &&
                !ambiguousDrm && residentSamples == memorySamples &&
                allocationRecorderReady && gcAllocations.Complete && gcAllocations.Count == frames.Count &&
                harnessCounterReady && harnessAllocations.Complete && harnessAllocations.Count == frames.Count &&
                harnessTimes.Count == frames.Count;
            File.WriteAllLines(Path.Combine(output, "frames.csv"),
                new[] { "elapsed_s,previous_route_segment,wall_ms,native_frame_timestamp,cpu_ms,gpu_ms,gc_allocated_bytes,harness_current_update_allocation_events,harness_current_update_ms" }.Concat(frameRows.Select(row => F(row.Elapsed) + "," + row.Segment + "," + F(row.Wall) + "," +
                    (row.Timestamp > 0 ? row.Timestamp.ToString(CultureInfo.InvariantCulture) : "") + "," +
                    (Positive(row.Cpu) ? F(row.Cpu) : "") + "," + (Positive(row.Gpu) ? F(row.Gpu) : "") + "," +
                    L(row.GcBytes) + "," + L(row.HarnessEvents) + "," + (Positive(row.HarnessMs) ? F(row.HarnessMs) : ""))), new UTF8Encoding(false));
            File.WriteAllLines(Path.Combine(output, "memory.csv"),
                new[] { "elapsed_s,rss_bytes,unity_graphics_driver_bytes,drm_vram_allocated_bytes,drm_vram_resident_bytes" }.Concat(memoryRows), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(output, "summary.json"), JsonUtility.ToJson(result, true) + "\n");
            Debug.Log((result.telemetryComplete ? "CE_BENCHMARK_PASS " : "CE_BENCHMARK_INCOMPLETE ") + options.Name +
                " wall=" + frames.Count + " cpu=" + cpu.Count + " gpu=" + gpu.Count + " memory=" + memorySamples +
                " gc=" + gcAllocations.Count + " harness=" + harnessAllocations.Count);
            UnityEngine.Application.Quit(result.telemetryComplete ? 0 : 2);
        }

        private void OnDestroy()
        {
            if (allocationRecorder.Valid) allocationRecorder.Dispose();
            if (harnessRecorder.Valid) harnessRecorder.Dispose();
            weather?.Dispose();
            sanitary?.Dispose();
            occupants?.Dispose();
            water?.Dispose();
            vegetation?.Dispose();
            detail?.Dispose();
            lighting?.Dispose();
        }

        private static TimingSummary Describe(List<double> values)
        {
            if (values.Count == 0) return new TimingSummary();
            var d = BenchmarkProtocol.SummarizeMilliseconds(values);
            return new TimingSummary { available = true, count = d.Count, p50Ms = d.P50, p95Ms = d.P95, p99Ms = d.P99, maxMs = d.Maximum };
        }

        private static AllocationSummary Allocation(string scope, BenchmarkProtocol.AllocationSeries series)
            => new AllocationSummary { scope = scope, available = series.Available, complete = series.Complete,
                observations = series.Observations, count = series.Count, totalBytes = series.TotalBytes, peakBytes = series.PeakBytes };

        private static EventSummary Events(string scope, BenchmarkProtocol.AllocationSeries series)
            => new EventSummary { scope = scope, available = series.Available, complete = series.Complete,
                observations = series.Observations, count = series.Count, totalEvents = series.TotalBytes, peakEvents = series.PeakBytes };

        private static MemorySummary Memory(string scope, long peak, int samples)
            => new MemorySummary { scope = scope, available = samples > 0, samples = samples, peakBytes = samples > 0 ? peak : 0 };
        private static bool Positive(double value) => value > 0 && !double.IsInfinity(value) && !double.IsNaN(value);
        private static string F(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        private static string L(long? value) => value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "";
        private static void Fail(Exception ex)
        {
            Debug.LogError("CE_BENCHMARK_FAIL " + ex.GetType().Name + ": " + ex.Message);
            UnityEngine.Application.Quit(1);
        }
    }
}
#endif
