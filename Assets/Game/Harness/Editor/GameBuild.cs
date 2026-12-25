using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Builds the Mac app.  python3 -I Tools/u.py method Hardscope.EditorTools.GameBuild.Mac   -> Build/HARDSCOPE.app
    /// -- -hsWithout ZM_WhiteHouse leaves scenes out (several with commas): a map that is not ready for others. It is then in no menu either.</summary>
    public static class GameBuild
    {
        [MenuItem("Hardscope/Build/Mac App")] public static void Mac() => Build("Build/HARDSCOPE.app", BuildOptions.None);
        [MenuItem("Hardscope/Build/Mac App (Development)")] public static void MacDev() => Build("Build/HARDSCOPE-dev.app", BuildOptions.Development);

        static void Build(string path, BuildOptions options)
        {
            TextureDiet.Apply();
            var dev = System.Environment.GetCommandLineArgs().Contains("-hsIncludeDev"); SceneList.Sync(dev); var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            foreach (var name in (ScenarioRunner.Arg("-hsWithout") ?? "").Split(',').Select(n => n.Trim()).Where(n => n.Length > 0))
            {
                // A slip of the pen must not send out what should stay here.
                if (!scenes.Any(s => Path.GetFileNameWithoutExtension(s) == name)) { Debug.LogError($"[HS] build stopped: -hsWithout {name}, but there is no such scene. There are: {string.Join(", ", scenes.Select(Path.GetFileNameWithoutExtension))}"); if (Application.isBatchMode) EditorApplication.Exit(1); return; }
                scenes = scenes.Where(s => Path.GetFileNameWithoutExtension(s) != name).ToArray();
            }
            Directory.CreateDirectory("Build"); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); 
            // Shared builds run on Intel Macs too; day-to-day builds are Apple silicon only because they are quicker.
            EditorUserBuildSettings.SetPlatformSettings("OSXUniversal", "Architecture", System.Environment.GetCommandLineArgs().Contains("-hsUniversal") ? "x64ARM64" : "ARM64");
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/UI/Icon/AppIcon.png");
            if (icon) PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(icon, PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any).Length).ToArray(), IconKind.Any);
            // The version ends in the number of commits, so the menu and a friend's log say which build it is.
            var version = PlayerSettings.bundleVersion; PlayerSettings.bundleVersion = Version(version); if (!options.HasFlag(BuildOptions.Development)) options |= BuildOptions.CompressWithLz4HC; BuildSummary r;
            using (new MaterialCare.ForBuild()) { var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = path, target = BuildTarget.StandaloneOSX, options = options }); r = report.summary; if (r.result == BuildResult.Succeeded) BuildSizes.Write(report); }
            PlayerSettings.bundleVersion = version;
            Debug.Log($"[HS] build {r.result}: {r.totalSize / 1048576} MB, {r.totalErrors} errors, {r.totalTime.TotalSeconds:0}s, scenes: {string.Join(", ", scenes.Select(Path.GetFileNameWithoutExtension))}");
            if (Application.isBatchMode && r.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static string Version(string v) { var n = Git("rev-list --count HEAD"); return n.Length > 0 ? v.Substring(0, v.LastIndexOf('.') + 1) + n : v; }
        /// <summary>What git answers, or nothing.</summary>
        public static string Git(string question)
        {
            try { using var git = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/usr/bin/git", question) { RedirectStandardOutput = true, UseShellExecute = false }); var said = git.StandardOutput.ReadToEnd().Trim(); git.WaitForExit(); return said; }
            catch (System.Exception) { return ""; }
        }
    }
}
