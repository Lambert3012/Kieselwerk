using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KW.EditorTools
{
    public static class BuildScript
    {
        [MenuItem("Kieselwerk/Build Windows")]
        public static void BuildWindows()
        {
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Windows"));
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Game/Scenes/Kieselwerk.unity" },
                locationPathName = Path.Combine(dir, "Kieselwerk.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var r = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[KW Build] {r.summary.result} {r.summary.totalSize / (1024 * 1024)} MB in {r.summary.totalTime}");
            if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
