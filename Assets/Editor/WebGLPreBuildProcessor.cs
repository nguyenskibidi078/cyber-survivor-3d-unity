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
    /// Headless CLI entrypoint invoked by GitHub Actions (buildalon/unity-action) to bake
    /// unstrippable Resources assets, export WebGL, and inject responsive full-screen CSS.
    /// </summary>
    public static class CloudBuilder
    {
        public static void BuildWebGL()
        {
            WebGLPreBuildProcessor.ApplySharedSettings();
            PrepareBundledAssets();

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
                InjectResponsiveCss(Path.Combine(outputDir, "index.html"));
                Debug.Log($"[CloudBuilder] WebGL build succeeded: {summary.totalSize} bytes at {outputDir}");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[CloudBuilder] WebGL build failed with result: {summary.result}, errors: {summary.totalErrors}");
                EditorApplication.Exit(1);
            }
        }

        private static void PrepareBundledAssets()
        {
            AssetDatabase.Refresh();

            const string fontPath = "Assets/Resources/Fonts/CyberFont.ttf";
            AssetImporter fontAssetImporter = AssetImporter.GetAtPath(fontPath);
            if (fontAssetImporter is TrueTypeFontImporter ttfImporter && !ttfImporter.includeFontData)
            {
                ttfImporter.includeFontData = true;
                ttfImporter.SaveAndReimport();
            }

            const string materialsDir = "Assets/Resources/Materials";
            if (!Directory.Exists(materialsDir))
            {
                Directory.CreateDirectory(materialsDir);
            }

            Shader cyberShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/CyberLit.shader");
            if (cyberShader != null)
            {
                const string baseMatPath = "Assets/Resources/Materials/CyberBase.mat";
                Material existing = AssetDatabase.LoadAssetAtPath<Material>(baseMatPath);
                if (existing == null)
                {
                    Material baseMat = new Material(cyberShader);
                    AssetDatabase.CreateAsset(baseMat, baseMatPath);
                    AssetDatabase.SaveAssets();
                }

                AddAlwaysIncludedShader(cyberShader);
            }
            else
            {
                Debug.LogWarning("[CloudBuilder] Could not find Assets/Resources/Shaders/CyberLit.shader");
            }
        }

        private static void AddAlwaysIncludedShader(Shader shader)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0)
            {
                return;
            }

            SerializedObject graphicsSettings = new SerializedObject(assets[0]);
            SerializedProperty list = graphicsSettings.FindProperty("m_AlwaysIncludedShaders");
            if (list == null)
            {
                return;
            }

            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue == shader)
                {
                    return;
                }
            }

            int idx = list.arraySize;
            list.InsertArrayElementAtIndex(idx);
            list.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
            graphicsSettings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static void InjectResponsiveCss(string indexPath)
        {
            if (!File.Exists(indexPath))
            {
                Debug.LogWarning($"[CloudBuilder] index.html not found at {indexPath}");
                return;
            }

            string html = File.ReadAllText(indexPath);
            if (html.Contains("cyber-survivor-responsive"))
            {
                return;
            }

            const string responsiveStyle = @"<style id=""cyber-survivor-responsive"">
  html, body { margin: 0 !important; padding: 0 !important; width: 100% !important; height: 100% !important; overflow: hidden !important; background: #090C16 !important; touch-action: none; }
  #unity-container { position: fixed !important; inset: 0 !important; left: 0 !important; top: 0 !important; transform: none !important; width: 100vw !important; height: 100vh !important; }
  #unity-canvas { width: 100% !important; height: 100% !important; display: block !important; background: #090C16 !important; }
  #unity-footer { display: none !important; }
</style>
</head>";

            if (html.Contains("</head>"))
            {
                html = html.Replace("</head>", responsiveStyle);
                File.WriteAllText(indexPath, html);
                Debug.Log("[CloudBuilder] Injected responsive full-viewport CSS into index.html");
            }
        }
    }
}
#endif
