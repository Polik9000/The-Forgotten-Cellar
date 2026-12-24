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

        /// <summary>Hra na prohlídku: hráči nic neubere životy a ukládá se do vlastního souboru. Normální build zůstane, jak byl.</summary>
        [MenuItem("TFC/Build/Windows bez poškození (na prohlídku)")]
        public static void BuildNoDamage() => Build(true, "Builds/Windows-NoDamage", "TFC_NO_DAMAGE");

        [MenuItem("TFC/Build/Windows release")]
        public static void BuildRelease() => Build(false);

        public const string ApkPath = "Builds/Android/TheForgottenCellar2.apk";
        private const string AndroidId = "com.mathe.theforgottencellar2";

        /// <summary>
        /// APK pro telefon (arm64) i emulátor (x86-64), podepsané ladicím klíčem, takže jde nainstalovat, ale ne nahrát do obchodu.
        /// Přepnutí na Android přeimportuje celý projekt, proto je lepší ho spouštět v kopii projektu:
        /// Unity.exe -batchmode -quit -buildTarget Android -projectPath kopie -executeMethod TFC.EditorTools.BuildTools.BuildAndroid
        /// </summary>
        [MenuItem("TFC/Build/Android APK")]
        public static void BuildAndroid()
        {
            UseVersionFromCommandLine();
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, AndroidId);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.renderOutsideSafeArea = false; // tlačítka nesmí skončit pod výřezem kamery ani v zaoblených rozích
            // s Vulkanem hra v emulátoru padala hned po startu (Unity 6000.3.14f1), na 2D hru OpenGL ES 3 bohatě stačí
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.buildAppBundle = false;
            var s = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes(), locationPathName = ApkPath, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.None,
            }).summary;
            Debug.Log("[Build] Android " + s.result + " errors=" + s.totalErrors + " size=" + s.totalSize + " time=" + s.totalTime + " -> " + ApkPath);
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>Scény z Build Settings v pořadí (Uvodni_Obrazovka, Intro, Village, Dungeon).</summary>
        public static string[] Scenes()
        {
            var list = new List<string>();
            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) list.Add(s.path);
            return list.ToArray();
        }

        /// <summary>
        /// Číslo verze z příkazové řádky (-tfcVersion 1.0.0, posílá ho .github/workflows/release.yml). Bez něj platí Project Settings.
        /// </summary>
        private static void UseVersionFromCommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-tfcVersion");
            if (at < 0 || at + 1 >= args.Length) return;
            var v = System.Version.Parse(args[at + 1]);
            PlayerSettings.bundleVersion = args[at + 1];
            PlayerSettings.Android.bundleVersionCode = v.Major * 10000 + v.Minor * 100 + System.Math.Max(0, v.Build);
        }

        public static BuildReport Build(bool development, string outDir = OutDir, params string[] defines)
        {
            UseVersionFromCommandLine();
            Directory.CreateDirectory(outDir);
            var opts = new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = Path.Combine(outDir, ExeName),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = development ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = defines,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log("[Build] " + s.result + " errors=" + s.totalErrors + " warnings=" + s.totalWarnings
                + " size=" + s.totalSize + " time=" + s.totalTime + " -> " + opts.locationPathName);
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
            return report;
        }
    }
}
