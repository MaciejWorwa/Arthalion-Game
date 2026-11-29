using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Arthalion.EditorTools
{
    public static class ArthalionReleaseBuild
    {
        public static void Build()
        {
            var target = EditorUserBuildSettings.activeBuildTarget;
#if UNITY_STANDALONE_OSX
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.x64ARM64;
#endif
            PlayerSettings.bundleVersion = ReadArgument("-buildVersion");

            var outputPath = Path.GetFullPath(ReadArgument("-customBuildPath"));
            switch (target)
            {
                case BuildTarget.StandaloneOSX:
                    outputPath = Path.ChangeExtension(outputPath, ".app");
                    break;
                case BuildTarget.StandaloneLinux64:
                    outputPath = Path.ChangeExtension(outputPath, ".x86_64");
                    break;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Arthalion build for {target} ended with {report.summary.result}.");
        }

        private static string ReadArgument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, name);
            if (index < 0 || index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]))
                throw new BuildFailedException($"Missing value for {name}.");

            return args[index + 1];
        }
    }
}
