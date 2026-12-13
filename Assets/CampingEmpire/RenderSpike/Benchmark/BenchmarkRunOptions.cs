using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CampingEmpire.RenderSpike.Benchmark
{
    public sealed class BenchmarkRunOptions
    {
        public string Name { get; }
        public BenchmarkProtocol.Run Run { get; }
        public bool Qualification { get; }
        public int WarmupSeconds => Qualification ? 6 : BenchmarkProtocol.WarmupSeconds;
        public int MeasurementSeconds => Qualification ? 12 : BenchmarkProtocol.MeasurementSeconds;

        private BenchmarkRunOptions(string name, BenchmarkProtocol.Run run, bool qualification)
        {
            Name = name;
            Run = run;
            Qualification = qualification;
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
            bool qualification = Array.IndexOf(args, "--ce-qualification") >= 0;
            return new BenchmarkRunOptions(name, new BenchmarkProtocol.Run(width, 1440, repeat), qualification);
        }

        public bool IsMeasurementTime(double elapsed)
            => elapsed >= WarmupSeconds && elapsed < WarmupSeconds + MeasurementSeconds;

        public int RouteSegment(double elapsed)
        {
            if (!Qualification)
                return BenchmarkProtocol.RouteSegment(elapsed);
            if (double.IsNaN(elapsed) || double.IsInfinity(elapsed) || elapsed < 0)
                throw new ArgumentOutOfRangeException(nameof(elapsed));
            return (int)(elapsed % 6d / (6d / BenchmarkProtocol.SegmentCount));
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
