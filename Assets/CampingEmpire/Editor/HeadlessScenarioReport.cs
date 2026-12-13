using System;
using System.IO;
using System.Text;
using CampingEmpire.Core;

namespace CampingEmpire.Editor
{
    public static class HeadlessScenarioReport
    {
        public static string WriteToProject(string projectRoot, HeadlessScenarioOptions options, HeadlessScenarioResult result,
            Action checkBudget = null)
        {
            string results = EnsureDirectory(projectRoot, "TestResults");
            string parent = EnsureDirectory(results, "HeadlessScenarios");
            string destination = Path.Combine(parent, options.ReportName);
            if (Directory.Exists(destination) || File.Exists(destination))
                throw new IOException("A headless report with this name already exists.");

            string staging = Path.Combine(parent, ".staging-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            try
            {
                using (var summary = CreateCsv(staging, "summary.csv"))
                    WriteSummary(summary, result);
                if (options.IncludeTrace)
                {
                    using var trace = CreateCsv(staging, "trace.csv");
                    WriteTrace(trace, result, checkBudget);
                }

                checkBudget?.Invoke();
                Directory.Move(staging, destination);
                return destination;
            }
            finally
            {
                if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
            }
        }

        private static string EnsureDirectory(string parent, string name)
        {
            string path = Path.Combine(parent, name);
            DirectoryInfo directory = Directory.CreateDirectory(path);
            if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("The headless report directory must not be a symbolic link or junction.");

            return path;
        }

        private static StreamWriter CreateCsv(string folder, string name) =>
            new StreamWriter(Path.Combine(folder, name), append: false, encoding: new UTF8Encoding(false)) { NewLine = "\n" };

        private static void WriteSummary(TextWriter writer, HeadlessScenarioResult result)
        {
            writer.WriteLine("fixture_version,seed,pitches,minutes,entities,commands,revision,catalog_sha256,state_sha256");
            writer.WriteLine(FormattableString.Invariant($"{HeadlessScenarioSettings.FixtureVersion},{result.Settings.Seed},{result.Settings.Pitches},{result.Snapshot.ElapsedMinutes},{result.Entities.Count},{result.Journal.Count},{result.Snapshot.Revision},{result.CatalogHash},{result.StateHash}"));
        }

        private static void WriteTrace(TextWriter writer, HeadlessScenarioResult result, Action checkBudget)
        {
            writer.WriteLine("minute,command_id,actor_id,source_id,target_id,units,revision");
            foreach (ResourceTransferred entry in result.Journal)
            {
                checkBudget?.Invoke();
                writer.WriteLine(FormattableString.Invariant($"{entry.Minute},{entry.CommandId},{entry.ActorId},{entry.Transfer.SourceId},{entry.Transfer.TargetId},{entry.Transfer.Units},{entry.Revision}"));
            }
        }
    }
}
