using System;
using System.IO;
using System.Linq;
using CampingEmpire.Core;
using CampingEmpire.Editor;
using CampingEmpire.Infrastructure;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class HeadlessScenarioTests
    {
        [TestCase(8, "5a9c9a415f03df12a84f497361481642ae9bcf0177f61005d73fe746b6b878a0", 500221)]
        [TestCase(150, "ba16e9a104e2911ba0a607e14b8adb96e50dd29a21e77674e2f63f2a045da61e", 505179)]
        [TestCase(1000, "e489b1cb20af1ae9de3688022bc3f6f90929aaa0a7cedec0b4e54b21636af231", 530809)]
        public void SeededFixturesMatchIndependentHashes(int pitches, string expectedHash, long expectedStock)
        {
            ContentCatalog catalog = LoadCatalog();
            var settings = new HeadlessScenarioSettings(pitches, 417, 16);

            HeadlessScenarioResult first = HeadlessScenario.Run(catalog, settings);
            HeadlessScenarioResult replay = HeadlessScenario.Run(catalog, settings);

            Assert.That(first.StateHash, Is.EqualTo(expectedHash));
            Assert.That(replay.StateHash, Is.EqualTo(expectedHash));
            Assert.That(first.Entities.Count(entity => entity.DefinitionId == "base:pitch"), Is.EqualTo(pitches));
            Assert.That(first.Snapshot.Resources.Sum(stock => stock.Units), Is.EqualTo(expectedStock));
            Assert.That(first.Snapshot.ElapsedMinutes, Is.EqualTo(16));
            Assert.That(first.Snapshot.Revision, Is.EqualTo(16));
            Assert.That(first.Journal.Select(entry => entry.Minute), Is.EqualTo(Enumerable.Range(1, 16).Select(minute => (long)minute)));
        }

        [Test]
        public void SeedChangesTheActualTransferSequence()
        {
            ContentCatalog catalog = LoadCatalog();
            HeadlessScenarioResult first = HeadlessScenario.Run(catalog, new HeadlessScenarioSettings(8, 417, 16));
            HeadlessScenarioResult another = HeadlessScenario.Run(catalog, new HeadlessScenarioSettings(8, 418, 16));

            Assert.That(another.Journal.Select(entry => (entry.Transfer.TargetId, entry.Transfer.Units)),
                Is.Not.EqualTo(first.Journal.Select(entry => (entry.Transfer.TargetId, entry.Transfer.Units))));
            Assert.That(another.StateHash, Is.Not.EqualTo(first.StateHash));
        }

        [Test]
        public void BudgetInterruptionDuringTheScenarioReturnsNoResult()
        {
            int checkpoints = 0;
            var settings = new HeadlessScenarioSettings(8, 417, 16);

            Assert.Throws<TimeoutException>(() => HeadlessScenario.Run(LoadCatalog(), settings, () =>
            {
                if (++checkpoints == 10) throw new TimeoutException();
            }));
        }

        [Test]
        public void CliParsesFixtureAndReportOptionsAlongsideUnityFlags()
        {
            HeadlessScenarioOptions options = HeadlessScenarioOptions.Parse(new[]
            {
                "-batchmode", "-nographics", "-cePitches", "150", "-ceSeed", "18446744073709551615",
                "-ceMinutes", "43200", "-ceBudgetMs", "2000", "-ceReport", "sample-150", "-ceTrace"
            });

            Assert.That(options.Settings.Pitches, Is.EqualTo(150));
            Assert.That(options.Settings.Seed, Is.EqualTo(ulong.MaxValue));
            Assert.That(options.Settings.Minutes, Is.EqualTo(43200));
            Assert.That(options.BudgetMilliseconds, Is.EqualTo(2000));
            Assert.That(options.ReportName, Is.EqualTo("sample-150"));
            Assert.That(options.IncludeTrace, Is.True);
        }

        [TestCase("-cePitches 9 -ceSeed 417 -ceReport test")]
        [TestCase("-cePitches 8 -ceSeed -1 -ceReport test")]
        [TestCase("-cePitches 8 -ceSeed 417 -ceReport ../test")]
        [TestCase("-cePitches 8 -ceSeed 417 -ceReport test -ceTrace -ceTrace")]
        [TestCase("-cePitches 8 -ceSeed 417 -ceReport test -ceMinutes 43201")]
        [TestCase("-cePitches 8 -ceSeed 417 -ceReport test -ceBudgetMs 0")]
        [TestCase("-cePitches 8 -ceSeed 417 -ceReport test -ceUnknown")]
        [TestCase("-cePitches 8 -ceSeed 417 -ceReport")]
        public void InvalidCliArgumentsAreRejected(string arguments) =>
            Assert.Catch<ArgumentException>(() => HeadlessScenarioOptions.Parse(arguments.Split(' ')));

        [Test]
        public void ReportIsDeterministicAndAnExistingBundleCannotBeOverwritten()
        {
            string project = Path.GetFullPath(Path.Combine("Temp", "P0104-" + Guid.NewGuid().ToString("N")));
            HeadlessScenarioOptions firstOptions = ParseReportOptions("first", true);
            HeadlessScenarioOptions replayOptions = ParseReportOptions("replay", true);
            ContentCatalog catalog = LoadCatalog();
            try
            {
                var first = HeadlessScenario.Run(catalog, firstOptions.Settings);
                string firstPath = HeadlessScenarioReport.WriteToProject(project, firstOptions, first);
                string replayPath = HeadlessScenarioReport.WriteToProject(project, replayOptions, HeadlessScenario.Run(catalog, replayOptions.Settings));
                string summary = Path.Combine(firstPath, "summary.csv");
                string trace = Path.Combine(firstPath, "trace.csv");
                byte[] original = File.ReadAllBytes(summary);
                byte[] originalTrace = File.ReadAllBytes(trace);

                Assert.That(File.ReadAllBytes(Path.Combine(replayPath, "summary.csv")), Is.EqualTo(original));
                Assert.That(File.ReadAllBytes(Path.Combine(replayPath, "trace.csv")), Is.EqualTo(originalTrace));
                string[] summaryFields = File.ReadAllLines(summary)[1].Split(',');
                Assert.That(summaryFields, Is.EqualTo(new[] { "1", "417", "8", "16", "9", "16", "16", catalog.Hash, first.StateHash }));
                Assert.That(File.ReadAllLines(trace).Length, Is.EqualTo(17));

                var different = HeadlessScenario.Run(catalog, new HeadlessScenarioSettings(8, 418, 16));
                Assert.Throws<IOException>(() => HeadlessScenarioReport.WriteToProject(project, firstOptions, different));
                Assert.That(File.ReadAllBytes(summary), Is.EqualTo(original));
                Assert.That(File.ReadAllBytes(trace), Is.EqualTo(originalTrace));
            }
            finally
            {
                if (Directory.Exists(project)) Directory.Delete(project, recursive: true);
            }
        }

        [Test]
        public void TraceIsOptionalAndInterruptionDoesNotPublishAPartialReport()
        {
            string project = Path.GetFullPath(Path.Combine("Temp", "P0104-" + Guid.NewGuid().ToString("N")));
            HeadlessScenarioOptions summaryOptions = ParseReportOptions("summary", false);
            HeadlessScenarioOptions abortedOptions = ParseReportOptions("aborted", true);
            HeadlessScenarioResult result = HeadlessScenario.Run(LoadCatalog(), summaryOptions.Settings);
            try
            {
                string path = HeadlessScenarioReport.WriteToProject(project, summaryOptions, result);
                Assert.That(Directory.GetFiles(path).Select(Path.GetFileName), Is.EqualTo(new[] { "summary.csv" }));

                Assert.Throws<TimeoutException>(() => HeadlessScenarioReport.WriteToProject(project, abortedOptions, result,
                    () => throw new TimeoutException()));
                Assert.That(Directory.GetDirectories(Path.GetDirectoryName(path)).Select(Path.GetFileName), Is.EqualTo(new[] { "summary" }));
            }
            finally
            {
                if (Directory.Exists(project)) Directory.Delete(project, recursive: true);
            }
        }

        private static HeadlessScenarioOptions ParseReportOptions(string reportName, bool trace)
        {
            string[] args = { "-cePitches", "8", "-ceSeed", "417", "-ceMinutes", "16", "-ceReport", reportName };
            return HeadlessScenarioOptions.Parse(trace ? args.Append("-ceTrace").ToArray() : args);
        }

        private static ContentCatalog LoadCatalog() => ContentCatalogJson.Decode(File.ReadAllBytes(
            "Assets/CampingEmpire/Content/ReferenceCatalog.json"));
    }
}
