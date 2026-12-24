#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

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
            PlayerSettings.companyName = "AntigravityGames";
            PlayerSettings.productName = "Cyber Survivor 3D";
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;

            if (report.summary.platform == BuildTarget.WebGL)
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.decompressionFallback = false;
                PlayerSettings.WebGL.dataCaching = true;
            }
        }
    }
}
#endif
