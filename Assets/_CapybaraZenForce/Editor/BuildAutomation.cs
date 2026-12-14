using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CapybaraZenForce.Editor
{
    /// <summary>
    /// Player builds from the menu or the command line:
    ///
    ///   Unity -batchmode -quit -projectPath . -executeMethod CapybaraZenForce.Editor.BuildAutomation.BuildWindows
    ///   … BuildAndroid / BuildIOS / BuildSwitch          optional: -czfOutput &lt;dir&gt;  -czfDevelopment
    ///   … BuildWebGLWithContent                          the browser test build used by the CI workflow
    ///
    /// A target is only attempted when its build support module is installed in the running Editor. Nothing here
    /// contains or needs platform credentials: signing (Android keystore, iOS provisioning) is supplied by the
    /// build machine's own settings or environment, never by this repository. Nintendo Switch builds additionally
    /// need Nintendo's licensed Unity add-on and SDK; without them this reports "not available" and stops.
    /// </summary>
    public static class BuildAutomation
    {
        [MenuItem("Tools/CAPYBARA Space Force/Build/Windows (Steam)", priority = 60)]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, "Windows", "CapybaraSpaceForce.exe");

        [MenuItem("Tools/CAPYBARA Space Force/Build/Android", priority = 61)]
        public static void BuildAndroid() => Build(BuildTarget.Android, BuildTargetGroup.Android, "Android", "CapybaraSpaceForce.apk");

        /// <summary>Produces an Xcode project. The final archive, signing and upload happen in Xcode on macOS.</summary>
        [MenuItem("Tools/CAPYBARA Space Force/Build/iOS (Xcode project)", priority = 62)]
        public static void BuildIOS() => Build(BuildTarget.iOS, BuildTargetGroup.iOS, "iOS", "Xcode");

        [MenuItem("Tools/CAPYBARA Space Force/Build/Nintendo Switch", priority = 63)]
        public static void BuildSwitch() => Build(BuildTarget.Switch, BuildTargetGroup.Switch, "Switch", "CapybaraSpaceForce.nsp");

        [MenuItem("Tools/CAPYBARA Space Force/Build/Linux (development check)", priority = 64)]
        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, BuildTargetGroup.Standalone, "Linux", "CapybaraSpaceForce.x86_64");

        /// <summary>
        /// A browser build for play-testing. Not one of the release targets: it exists so that the game can be
        /// tried from a link. The output folder holds index.html and can be served by any static host.
        /// </summary>
        [MenuItem("Tools/CAPYBARA Space Force/Build/WebGL (browser test build)", priority = 65)]
        public static void BuildWebGL() => Build(BuildTarget.WebGL, BuildTargetGroup.WebGL, "WebGL", "");

        /// <summary>
        /// Batch entry point of the CI workflow: runs Build Game Content, then builds for the browser. Content
        /// problems are logged as errors but do not stop the build, so that a first build is not lost to one
        /// failed generation step; the player build itself must succeed.
        /// </summary>
        public static void BuildWebGLWithContent()
        {
            ProjectBuilder.ExitOnProblems = false;
            try
            {
                ProjectBuilder.BuildAll();
                if (ProjectBuilder.ProblemCount > 0)
                    Debug.LogError("[CAPYBARA Space Force] Build Game Content reported " + ProjectBuilder.ProblemCount + " problem(s); building the player anyway.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Debug.LogError("[CAPYBARA Space Force] Build Game Content stopped with an exception; building the player anyway.");
            }
            finally { ProjectBuilder.ExitOnProblems = true; }
            BuildWebGL();
        }

        private static void Build(BuildTarget target, BuildTargetGroup group, string folder, string file)
        {
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
            {
                Fail(target + ": this Editor has no build support module for the target. Install it with the Unity Hub (the Nintendo Switch module is only available to licensed Nintendo developers). No build was attempted.");
                return;
            }

            List<string> scenes = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes) if (s.enabled && File.Exists(s.path)) scenes.Add(s.path);
            if (scenes.Count == 0) { Fail("No scenes are enabled in the build settings. Run Tools > CAPYBARA Space Force > Build Game Content first."); return; }

            // -customBuildPath is what the GameCI builder action passes; -czfOutput is this project's own switch.
            string output = Arg("-czfOutput") ?? Arg("-customBuildPath") ?? Path.Combine("Builds", folder);
            Directory.CreateDirectory(output);
            bool development = HasFlag("-czfDevelopment");

            if (target == BuildTarget.Android || target == BuildTarget.iOS)
            {
                // Phones play in portrait; the lane fits the screen exactly at 9:16 and letterboxes on taller displays.
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            }

            if (target == BuildTarget.WebGL)
            {
                // Gzip with the loader's own unpacking: the build then works on any static host, whether or not
                // the host can be told to send Content-Encoding headers.
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.dataCaching = true;
                PlayerSettings.defaultWebScreenWidth = 1280;
                PlayerSettings.defaultWebScreenHeight = 720;
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                target = target,
                targetGroup = group,
                // A browser build is a folder (index.html inside it); every other target is a file in the folder.
                locationPathName = file.Length > 0 ? Path.Combine(output, file) : output,
                options = development ? BuildOptions.Development | BuildOptions.AllowDebugging : BuildOptions.None
            };

            Debug.Log("[CAPYBARA Space Force] Building " + target + (development ? " (development)" : "") + " to " + options.locationPathName);
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            string line = "[CAPYBARA Space Force] " + target + " build " + summary.result + ": " + summary.totalErrors + " error(s), " + summary.totalWarnings + " warning(s), "
                          + (summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB, " + summary.totalTime.TotalSeconds.ToString("0") + " s → " + summary.outputPath;
            if (summary.result == BuildResult.Succeeded) Debug.Log(line);
            else Fail(line);
        }

        private static void Fail(string message)
        {
            Debug.LogError("[CAPYBARA Space Force] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        private static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }

        private static bool HasFlag(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;
    }
}
