using System;
using System.Linq;
using System.IO;
using CampingEmpire.Application;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace CampingEmpire.Editor
{
    public static class DevelopmentBuildRunner
    {
        public static void Build()
        {
            string[] args = Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(args, "-buildOutput");
            if (outputIndex < 0 || outputIndex + 1 >= args.Length)
                throw new BuildFailedException("Missing -buildOutput.");
            string output = Path.GetFullPath(args[outputIndex + 1]);
            var target = EditorUserBuildSettings.activeBuildTarget;
            if (target != BuildTarget.StandaloneLinux64 && target != BuildTarget.StandaloneWindows64)
                throw new BuildFailedException("Unsupported native smoke target: " + target);

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var expected = new[] { SceneCatalog.Bootstrap, SceneCatalog.MainMenu, SceneCatalog.World }
                .Select(SceneCatalog.PathFor).ToArray();
            if (!scenes.SequenceEqual(expected))
                throw new BuildFailedException("Unexpected scene list.");

            // This entrypoint intentionally emits a development player only.
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = target,
                locationPathName = output,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Development player build failed: " + report.summary.result);
            UnityEngine.Debug.Log("CE_DEVELOPMENT_BUILD_SUCCESS " + target + " " + report.summary.totalSize);
        }
    }
}
