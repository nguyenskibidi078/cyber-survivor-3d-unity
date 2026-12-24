#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CyberSurvivor.EditorTools
{
    /// <summary>
    /// Configures WebGL PlayerSettings automatically before cloud or local builds
    /// so GitHub Pages serves the build cleanly with zero compression header issues.
    /// </summary>
    public sealed class WebGLPreBuildProcessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            ApplySharedSettings();
        }

        internal static void ApplySharedSettings()
        {
            PlayerSettings.companyName = "AntigravityGames";
            PlayerSettings.productName = "Cyber Survivor 3D";
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
        }
    }

    /// <summary>
    /// Headless CLI entrypoint invoked by GitHub Actions (buildalon/unity-action) to export WebGL.
    /// </summary>
    public static class CloudBuilder
    {
        public static void BuildWebGL()
        {
            WebGLPreBuildProcessor.ApplySharedSettings();

            const string outputDir = "build/WebGL/WebGL";
            Directory.CreateDirectory(outputDir);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[CloudBuilder] WebGL build succeeded: {summary.totalSize} bytes at {outputDir}");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[CloudBuilder] WebGL build failed with result: {summary.result}, errors: {summary.totalErrors}");
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
