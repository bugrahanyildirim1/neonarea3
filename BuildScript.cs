using UnityEditor;
using UnityEngine;

namespace NeonArena.EditorTools
{
    /// <summary>Menü: NeonArena → WebGL Build (itch.io) / Windows Build. Çıktı: proje kökünde Build/ klasörü.</summary>
    public static class BuildScript
    {
        [MenuItem("NeonArena/WebGL Build (itch.io)")]
        public static void BuildWebGL()
        {
            ProjectBootstrap.EnsureScene(); ProjectBootstrap.EnsureBuildSettings();
            // itch.io sıkıştırılmış WebGL dosyalarında sorun çıkarabilir: sıkıştırmayı kapat.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.runInBackground = true;
            Run(BuildTarget.WebGL, "Build/WebGL");
        }

        [MenuItem("NeonArena/Windows Build")]
        public static void BuildWindows()
        {
            ProjectBootstrap.EnsureScene(); ProjectBootstrap.EnsureBuildSettings();
            Run(BuildTarget.StandaloneWindows64, "Build/Windows/NeonArena.exe");
        }

        static void Run(BuildTarget target, string path)
        {
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ProjectBootstrap.ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("Build sonucu: " + report.summary.result + " → " + path);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorUtility.RevealInFinder(path);
        }
    }
}
