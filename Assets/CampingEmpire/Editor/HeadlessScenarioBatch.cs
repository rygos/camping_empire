using System;
using System.Diagnostics;
using System.IO;
using CampingEmpire.Infrastructure;
using UnityEngine;
using UnityEngine.Rendering;

namespace CampingEmpire.Editor
{
    public static class HeadlessScenarioBatch
    {
        public static void Run()
        {
            if (!UnityEngine.Application.isBatchMode || SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                throw new InvalidOperationException("Launch the headless scenario with -batchmode -nographics.");

            HeadlessScenarioOptions options = HeadlessScenarioOptions.Parse(Environment.GetCommandLineArgs());
            var timer = Stopwatch.StartNew();
            string assets = UnityEngine.Application.dataPath;
            string projectRoot = Path.GetDirectoryName(assets);
            string catalogPath = Path.Combine(assets, "CampingEmpire", "Content", "ReferenceCatalog.json");
            var catalog = ContentCatalogJson.Decode(File.ReadAllBytes(catalogPath));
            HeadlessScenarioResult result = HeadlessScenario.Run(catalog, options.Settings, CheckBudget);
            HeadlessScenarioReport.WriteToProject(projectRoot, options, result, CheckBudget);
            timer.Stop();

            UnityEngine.Debug.Log(FormattableString.Invariant(
                $"CE_HEADLESS_SCENARIO_PASS editor={UnityEngine.Application.unityVersion} graphics={SystemInfo.graphicsDeviceType} report={options.ReportName} seed={options.Settings.Seed} fixture={HeadlessScenarioSettings.FixtureVersion} pitches={options.Settings.Pitches} minutes={options.Settings.Minutes} commands={result.Journal.Count} elapsed_ms={timer.Elapsed.TotalMilliseconds:F3} state_sha256={result.StateHash}"));

            void CheckBudget()
            {
                if (timer.ElapsedMilliseconds >= options.BudgetMilliseconds)
                    throw new TimeoutException($"Headless scenario exceeded its {options.BudgetMilliseconds} ms budget.");
            }
        }
    }
}
