using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TFC.EditorTools
{
    /// <summary>
    /// Windows build pro playtest (TODO 15). Výstup do Builds/Windows (složka je v .gitignore).
    /// Playtest build je Development: ladicí log (GameConfig) je v něm ve výchozím stavu zapnutý.
    /// Z příkazové řádky: Unity.exe -batchmode -quit -projectPath . -executeMethod TFC.EditorTools.BuildTools.BuildPlaytest
    /// </summary>
    public static class BuildTools
    {
        public const string OutDir = "Builds/Windows";
        public const string ExeName = "TheForgottenCellar2.exe";

        [MenuItem("TFC/Build/Windows playtest (Development)")]
        public static void BuildPlaytest() => Build(true);

        [MenuItem("TFC/Build/Windows release")]
        public static void BuildRelease() => Build(false);

        /// <summary>Scény z Build Settings v pořadí (Uvodni_Obrazovka, Intro, Village, Dungeon).</summary>
        public static string[] Scenes()
        {
            var list = new List<string>();
            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) list.Add(s.path);
            return list.ToArray();
        }

        public static BuildReport Build(bool development)
        {
            Directory.CreateDirectory(OutDir);
            var opts = new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = Path.Combine(OutDir, ExeName),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log("[Build] " + s.result + " errors=" + s.totalErrors + " warnings=" + s.totalWarnings
                + " size=" + s.totalSize + " time=" + s.totalTime + " -> " + opts.locationPathName);
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
            return report;
        }
    }
}
