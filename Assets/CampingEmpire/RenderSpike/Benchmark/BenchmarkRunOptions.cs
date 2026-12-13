using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CampingEmpire.RenderSpike.Benchmark
{
    public sealed class BenchmarkRunOptions
    {
        public string Name { get; }
        public BenchmarkProtocol.Run Run { get; }
        public bool Qualification { get; }
        public bool CaptureOnly { get; }

        public readonly struct CaptureCase
        {
            public string Name { get; }
            public int Camera { get; }
            public int Lighting { get; }
            public bool Rain { get; }

            public CaptureCase(string name, int camera, int lighting, bool rain)
            {
                Name = name; Camera = camera; Lighting = lighting; Rain = rain;
            }
        }

        public static IReadOnlyList<CaptureCase> CaptureCases { get; } = Array.AsReadOnly(new[]
        {
            new CaptureCase("day", 0, 0, false),
            new CaptureCase("night", 0, 1, false),
            new CaptureCase("interior", 2, 2, false),
            new CaptureCase("pitch-dry", 1, 0, false),
            new CaptureCase("pitch-rain", 1, 0, true)
        });
        public int WarmupSeconds => Qualification ? 6 : BenchmarkProtocol.WarmupSeconds;
        public int MeasurementSeconds => Qualification ? 12 : BenchmarkProtocol.MeasurementSeconds;
        // Reserve before warmup, equally for both pipelines. Full runs previously exceeded
        // 65,536 measured frames. Extra headroom also covers faster reference hardware.
        public int FrameBufferCapacity => CaptureOnly ? 0 : Qualification ? 65536 : 262144;

        private BenchmarkRunOptions(string name, BenchmarkProtocol.Run run, bool qualification, bool captureOnly)
        {
            Name = name;
            Run = run;
            Qualification = qualification;
            CaptureOnly = captureOnly;
        }

        public static BenchmarkRunOptions Parse(string[] args)
        {
            if (args == null)
                throw new ArgumentNullException(nameof(args));
            string name = Value(args, "--ce-benchmark");
            if (!Regex.IsMatch(name, @"\A[A-Za-z0-9][A-Za-z0-9_-]{0,63}\z"))
                throw new ArgumentException("Expected a safe unique benchmark name.");
            int width = int.Parse(Value(args, "--ce-width"), NumberStyles.None, CultureInfo.InvariantCulture);
            int repeat = int.Parse(Value(args, "--ce-repeat"), NumberStyles.None, CultureInfo.InvariantCulture);
            bool qualification = Flag(args, "--ce-qualification");
            bool captureOnly = Flag(args, "--ce-capture-only");
            if (captureOnly && (qualification || repeat != 1))
                throw new ArgumentException("Capture-only requires repetition 1 and cannot be combined with qualification.");
            return new BenchmarkRunOptions(name, new BenchmarkProtocol.Run(width, 1440, repeat), qualification, captureOnly);
        }

        public bool IsMeasurementTime(double elapsed)
            => !CaptureOnly && elapsed >= WarmupSeconds && elapsed < WarmupSeconds + MeasurementSeconds;

        public int RouteSegment(double elapsed)
        {
            if (!Qualification)
                return BenchmarkProtocol.RouteSegment(elapsed);
            if (double.IsNaN(elapsed) || double.IsInfinity(elapsed) || elapsed < 0)
                throw new ArgumentOutOfRangeException(nameof(elapsed));
            return (int)(elapsed % 6d / (6d / BenchmarkProtocol.SegmentCount));
        }

        private static bool Flag(string[] args, string key)
        {
            int index = Array.IndexOf(args, key);
            if (index >= 0 && Array.LastIndexOf(args, key) != index)
                throw new ArgumentException("Repeated benchmark flag: " + key);
            return index >= 0;
        }

        private static string Value(string[] args, string key)
        {
            int index = Array.IndexOf(args, key);
            if (index < 0 || index + 1 >= args.Length || Array.LastIndexOf(args, key) != index)
                throw new ArgumentException("Missing or repeated benchmark argument: " + key);
            return args[index + 1];
        }
    }
}
