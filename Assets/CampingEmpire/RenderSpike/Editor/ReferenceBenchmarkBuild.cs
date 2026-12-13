using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;

namespace CampingEmpire.RenderSpike
{
    public static class ReferenceBenchmarkBuild
    {
        public static void Build()
        {
            var target = EditorUserBuildSettings.activeBuildTarget;
            if (target != BuildTarget.StandaloneLinux64 && target != BuildTarget.StandaloneWindows64)
                throw new BuildFailedException("Expected a native desktop target.");
            string[] args = Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(args, "-buildOutput");
            if (outputIndex < 0 || outputIndex + 1 >= args.Length)
                throw new BuildFailedException("Missing -buildOutput.");
            string output = Path.GetFullPath(args[outputIndex + 1]);
            string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, ".."));
            // CLI can build into the main project or the isolated HDRP project. No external writes.
            if (!output.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new BuildFailedException("Benchmark output must be inside the project.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ReferenceFixture.ScenePath) == null)
                throw new BuildFailedException("Generate reference fixture first.");
            if (EditorBuildSettings.scenes.Any(s => s.path == ReferenceFixture.ScenePath))
                throw new BuildFailedException("Reference scene must stay outside the normal player scene list.");
            string pipeline = GraphicsSettings.currentRenderPipeline?.GetType().Name;
            if (pipeline != "UniversalRenderPipelineAsset" && pipeline != "HDRenderPipelineAsset")
                throw new BuildFailedException("Unsupported pipeline.");
            bool oldFrameTiming = PlayerSettings.enableFrameTimingStats;
            var oldApis = PlayerSettings.GetGraphicsAPIs(target);
            bool oldAuto = PlayerSettings.GetUseDefaultGraphicsAPIs(target);
            try
            {
                PlayerSettings.enableFrameTimingStats = true;
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.Vulkan });
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ReferenceFixture.ScenePath },
                    target = target,
                    locationPathName = output,
                    options = BuildOptions.Development,
                    extraScriptingDefines = new[] { "CE_RENDER_BENCHMARK" }
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Benchmark build failed: " + report.summary.result);
                UnityEngine.Debug.Log("CE_BENCHMARK_BUILD_SUCCESS " + pipeline + " " + target + " " + report.summary.totalSize);
            }
            finally
            {
                PlayerSettings.enableFrameTimingStats = oldFrameTiming;
                PlayerSettings.SetGraphicsAPIs(target, oldApis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, oldAuto);
            }
        }
    }
}
