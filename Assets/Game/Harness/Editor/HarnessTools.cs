using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Tools/u.py shots</summary>
    public static class Shots
    {
        public static void Run()
        {
            var scene = ScenarioRunner.Arg("-hsScene"); var dir = ScenarioRunner.Arg("-hsOut"); var views = ScenarioRunner.Arg("-hsViews"); var size = ScenarioRunner.Arg("-hsSize", "1600x900").Split('x').Select(int.Parse).ToArray();
            EditorSceneManager.OpenScene(Resolve(scene), OpenSceneMode.Single);
            // The first frames after opening settle volumes, probes and shader variants.
            var go = new GameObject("ShotCamera"); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.cullingMask = ~(1 << 5);
            var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); data.renderPostProcessing = true; data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None;
            var list = Views(views);
            if (list.Count == 0) Debug.Log("[HS] no views given and no IntroCamera markers in the scene");
            // Judge pictures at full resolution, whatever the quality tier upscales from.
            var urp = UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset; var scale = urp ? urp.renderScale : 1f; if (urp) urp.renderScale = 1f;
            foreach (var (name, pos, rot, fov) in list)
            {
                go.transform.SetPositionAndRotation(pos, rot); cam.fieldOfView = fov;
                for (var i = 0; i < 8; i++) Capture.Render(cam, 320, 180, false);
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), Capture.Render(cam, size[0], size[1], false)); Debug.Log($"[HS] shot {dir}/{name}.png");
            }
            if (urp) urp.renderScale = scale;
        }

        /// <summary>Tools/u.py perf: milliseconds per frame to render each view (CPU submission and GPU overlapping, as in the real game), per quality level.</summary>
        public static void Perf()
        {
            EditorSceneManager.OpenScene(Resolve(ScenarioRunner.Arg("-hsScene")), OpenSceneMode.Single); var cam = new GameObject("PerfCamera").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
            var views = Views(ScenarioRunner.Arg("-hsViews")); var levels = ScenarioRunner.Arg("-hsLevels", "2").Split(',').Select(int.Parse).ToArray(); var size = ScenarioRunner.Arg("-hsSize", "1728x1117").Split('x').Select(int.Parse).ToArray(); var before = QualitySettings.GetQualityLevel(); var px = new Texture2D(1, 1);
            foreach (var level in levels)
            {
                QualitySettings.SetQualityLevel(level, true); var urp = UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset; var rt = Capture.Target(size[0], size[1]); cam.targetTexture = rt;
                void Sync() { RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); px.Apply(); RenderTexture.active = null; }
                foreach (var (name, pos, rot, fov) in views)
                {
                    cam.transform.SetPositionAndRotation(pos, rot); cam.fieldOfView = fov; for (var i = 0; i < 20; i++) cam.Render(); Sync();
                    var t = System.Diagnostics.Stopwatch.StartNew(); for (var i = 0; i < 60; i++) cam.Render(); Sync(); var ms = t.Elapsed.TotalMilliseconds / 60;
                    Debug.Log($"[HS] perf {QualitySettings.names[level]} {name}: {ms:0.00} ms ({1000 / ms:0} fps) at {size[0]}x{size[1]} x{urp.renderScale:0.00}, {UnityStats.setPassCalls} set-pass, {UnityStats.triangles / 1000}k tris");
                }
                cam.targetTexture = null; rt.Release();
            }
            QualitySettings.SetQualityLevel(before, true);
        }

        static System.Collections.Generic.List<(string, Vector3, Quaternion, float)> Views(string views) => string.IsNullOrEmpty(views)
            ? UnityEngine.Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).Where(m => m.type == MarkerType.IntroCamera).OrderBy(m => m.name).Select(m => (m.name, m.transform.position, m.transform.rotation, 60f)).ToList()
            : views.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(v =>
            {
                var p = v.Split(':'); var f = p[1].Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
                return (p[0].Trim(), new Vector3(f[0], f[1], f[2]), Quaternion.Euler(f.Length > 4 ? f[4] : 0, f.Length > 3 ? f[3] : 0, 0), f.Length > 5 ? f[5] : 60f);
            }).ToList();

        public static string Resolve(string scene)
        {
            if (scene.EndsWith(".unity") && File.Exists(scene)) return scene;
            var hit = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == Path.GetFileNameWithoutExtension(scene));
            return hit ?? throw new Exception("No scene called " + scene);
        }
    }

    /// <summary>Tools/u.py play</summary>
    public static class PlayRunner
    {
        public static void Run()
        {
            SceneList.Sync();
            var fixedFps = float.Parse(ScenarioRunner.Arg("-hsFixed", "60"), CultureInfo.InvariantCulture);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.Exit(3); };
            SessionState.SetFloat("hs.fixed", fixedFps); EditorApplication.EnterPlaymode();
        }
        // A fixed game step keeps runs repeatable and lets them go faster than real time.
        [InitializeOnEnterPlayMode] static void OnPlay() { if (ScenarioRunner.Arg("-scenario") != null) EditorApplication.delayCall += Step; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Step() { var f = SessionState.GetFloat("hs.fixed", 0); if (Application.isPlaying && f > 0 && ScenarioRunner.Arg("-scenario") != null) Time.captureDeltaTime = 1f / f; }
    }

    public static class SceneList
    {
        /// <summary>Menu first, then every other scene under Assets/Game except folders named Dev.</summary>
        [MenuItem("Hardscope/Build/Sync Scene List")]
        public static void Sync() => Sync(ScenarioRunner.Arg("-scenario") != null);
        public static void Sync(bool withDev)
        {
            var all = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Game" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => withDev || !p.Contains("/Dev/")).OrderBy(p => Path.GetFileNameWithoutExtension(p) == GameSession.MenuScene ? 0 : 1).ThenBy(p => p).ToArray();
            EditorBuildSettings.scenes = all.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        }
    }
}
