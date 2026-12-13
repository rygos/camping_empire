using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CampingEmpire.Editor
{
    public sealed class HeadlessScenarioOptions
    {
        private static readonly Regex ReportNamePattern = new Regex(@"\A[a-z0-9][a-z0-9-]{0,47}\z", RegexOptions.CultureInvariant);

        public HeadlessScenarioSettings Settings { get; }
        public string ReportName { get; }
        public bool IncludeTrace { get; }
        public int BudgetMilliseconds { get; }

        private HeadlessScenarioOptions(HeadlessScenarioSettings settings, string reportName, bool includeTrace, int budgetMilliseconds)
        {
            Settings = settings;
            ReportName = reportName;
            IncludeTrace = includeTrace;
            BudgetMilliseconds = budgetMilliseconds;
        }

        public static HeadlessScenarioOptions Parse(string[] args)
        {
            if (args == null) throw new ArgumentNullException(nameof(args));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            int pitches = 0;
            ulong? seed = null;
            int minutes = 120;
            int budget = 10_000;
            string report = null;
            bool trace = false;
            for (int i = 0; i < args.Length; i++)
            {
                string option = args[i];
                if (!option.StartsWith("-ce", StringComparison.Ordinal)) continue;
                if (!seen.Add(option)) throw new ArgumentException($"Repeated option {option}.");

                switch (option)
                {
                    case "-cePitches":
                        pitches = ReadPositiveInt(ReadValue(args, ref i), option);
                        break;
                    case "-ceSeed":
                        if (!ulong.TryParse(ReadValue(args, ref i), NumberStyles.None, CultureInfo.InvariantCulture, out ulong value))
                            throw new ArgumentException("-ceSeed requires an unsigned 64-bit integer.");
                        seed = value;
                        break;
                    case "-ceMinutes":
                        minutes = ReadPositiveInt(ReadValue(args, ref i), option);
                        break;
                    case "-ceBudgetMs":
                        budget = ReadPositiveInt(ReadValue(args, ref i), option);
                        break;
                    case "-ceReport":
                        report = ReadValue(args, ref i);
                        break;
                    case "-ceTrace":
                        trace = true;
                        break;
                    default:
                        throw new ArgumentException($"Unknown headless scenario option {option}.");
                }
            }

            if (pitches == 0 || !seed.HasValue || report == null)
                throw new ArgumentException("Specify -cePitches, -ceSeed and -ceReport.");
            if (report.Length > 48 || !ReportNamePattern.IsMatch(report))
                throw new ArgumentException("-ceReport must use lowercase letters, digits and hyphens.");

            return new HeadlessScenarioOptions(new HeadlessScenarioSettings(pitches, seed.Value, minutes), report, trace, budget);
        }

        private static string ReadValue(string[] args, ref int index)
        {
            string option = args[index];
            if (index + 1 == args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
                throw new ArgumentException($"Missing value for {option}.");

            return args[++index];
        }

        private static int ReadPositiveInt(string text, string option)
        {
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value <= 0)
                throw new ArgumentException($"{option} requires a positive integer.");

            return value;
        }
    }
}
