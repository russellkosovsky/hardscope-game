using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    [DefaultExecutionOrder(32000)]
    public class ScenarioRunner : MonoBehaviour
    {
        public string OutDir; public float Seconds = 60;
        public int Failures { get; private set; }
        readonly StringBuilder _report = new(); readonly List<float> _frames = new(); readonly List<Action> _late = new(); string _name; int _errors; float _start; bool _done;

        public static string Arg(string key, string fallback = null)
        {
            var a = Environment.GetCommandLineArgs(); var i = Array.IndexOf(a, key);
            return i >= 0 && i + 1 < a.Length && a[i + 1].Length > 0 ? a[i + 1] : fallback;
        }

        /// <summary>-hsTier 0 to 3 runs the scenario on that quality tier, whatever the settings say.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Tier() { if (Arg("-scenario") != null && int.TryParse(Arg("-hsTier"), out var t)) GameSettings.Data.quality = GameSettings.Data.autoQuality = Mathf.Clamp(t, 0, 3); }

        /// <summary>-hsFixed 60: every picture is a sixtieth of a second of game time, however fast the Mac draws it. In the editor PlayRunner does this.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Step() { if (!Application.isEditor && Arg("-scenario") != null && float.TryParse(Arg("-hsFixed"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) && f > 0) Time.captureDeltaTime = 1f / f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var name = Arg("-scenario"); if (name == null || FindAnyObjectByType<ScenarioRunner>()) return;
            var go = new GameObject("ScenarioRunner"); DontDestroyOnLoad(go); go.AddComponent<ScenarioRunner>()._name = name;
        }

        IEnumerator Start()
        {
            Application.runInBackground = true; FilmClip.Hook(); Application.logMessageReceived += OnLog; _start = Time.realtimeSinceStartup;
            OutDir = Arg("-hsOut", Application.persistentDataPath); Directory.CreateDirectory(OutDir);
            Seconds = float.Parse(Arg("-hsSeconds", "60"), System.Globalization.CultureInfo.InvariantCulture);
            var type = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } }).FirstOrDefault(x => typeof(Scenario).IsAssignableFrom(x) && !x.IsAbstract && x.Name == _name);
            if (type == null) { Fail("no scenario called " + _name); Finish(); yield break; }
            var s = (Scenario)Activator.CreateInstance(type);
            if (s.Config != null) GameSession.Config = s.Config;
            var scene = Arg("-hsScene") ?? s.Config?.scene ?? s.Scene;
            if (scene != null) { GameSession.Config.scene = scene; var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene); if (op == null) { Fail("cannot load scene " + scene); Finish(); yield break; } yield return op; }
            yield return null;
            // Drive the scenario by hand so an exception inside it fails the run instead of hanging it.
            var stack = new Stack<IEnumerator>(); stack.Push(s.Run(this));
            while (stack.Count > 0)
            {
                object cur;
                try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } cur = stack.Peek().Current; }
                catch (Exception e) { Debug.LogException(e); Fail("scenario threw " + e.Message); break; }
                if (cur is IEnumerator nested) stack.Push(nested); else yield return cur;
                if (Time.realtimeSinceStartup - _start > Seconds * 4 + 240) { Fail("ran far past its time"); break; }
            }
            Finish();
        }

        void Update() { if (!_done && Time.frameCount > 5) _frames.Add(Time.unscaledDeltaTime); }
        /// <summary>Does something at the very end of this frame, when everything has moved: a picture taken here is what the player sees. A coroutine runs earlier, before cameras, effects and lights have caught up.</summary>
        public void AtFrameEnd(Action what) => _late.Add(what);
        void LateUpdate() { if (_late.Count == 0) return; foreach (var a in _late) a(); _late.Clear(); }
        /// <summary>What Unity only mutters, in every picture in which something turns towards nowhere or stands at no number: thousands of lines a minute, and no report told of it. The report says how often, and who was the first.</summary>
        int _odd; string _oddBy; static bool Odd(string m) => m.StartsWith("Look rotation viewing") || m.Contains("non-finite value");
        void OnLog(string m, string stack, LogType t)
        {
            if (t is LogType.Log or LogType.Warning && Odd(m)) { if (_odd++ == 0) _oddBy = $"{Time.time:0.0} s: {m.Split('\n')[0]}  @ {string.Join(" < ", new System.Diagnostics.StackTrace(1).ToString().Split('\n').Select(l => l.Trim()).Where(l => l.Contains("Hardscope.") && !l.Contains(nameof(ScenarioRunner))).Take(4))}"; return; }
            if (t != LogType.Error && t != LogType.Exception && t != LogType.Assert || stack.Contains("UnityEditor.Search")) return;
            if (_errors++ < 15) _report.AppendLine($"[HS] ERROR {m.Split('\n')[0]}  @ {stack.Split('\n').FirstOrDefault(l => l.Contains("Hardscope"))}");
        }

        public void Log(string m) { _report.AppendLine("[HS] " + m); Debug.Log("[HS] " + m); }
        public void Fail(string m) { Failures++; Log("FAIL " + m); }
        public void Expect(bool ok, string what) { if (ok) Log("pass " + what); else Fail(what); }
        /// <summary>Waits for a condition; fails if it does not happen in time (game seconds).</summary>
        public IEnumerator Until(Func<bool> condition, float timeout, string what)
        {
            var end = Time.time + timeout; while (!condition() && Time.time < end) yield return null;
            Expect(condition(), what);
        }
        public void ResetFrameStats() => _frames.Clear();

        /// <summary>Picture of what the player sees: the given or current camera plus overlay canvases. Works headless. -hsShotScale 2 takes the pictures of the usual size at twice that size, as on a Retina screen.</summary>
        public void Shot(string name, Camera cam = null, int w = 1728, int h = 1117)
        {
            cam = cam ? cam : Local.View ? Local.View : Camera.main; if (!cam) { Fail("no camera for shot " + name); return; }
            var k = w == 1728 ? int.Parse(Arg("-hsShotScale", "1")) : 1; var path = Path.Combine(OutDir, name + ".png"); File.WriteAllBytes(path, Capture.Render(cam, w * k, h * k, true)); Log("shot " + path);
        }

        void Finish()
        {
            if (_done) return; _done = true; FilmClip.CutAll();
            if (_frames.Count > 10)
            {
                _frames.Sort(); var avg = _frames.Average();
                Log($"frames {_frames.Count}, wall avg {1f / avg:0} fps, median {_frames[_frames.Count / 2] * 1000:0.0} ms, 99% {_frames[(int)(_frames.Count * 0.99f)] * 1000:0.0} ms (batch mode: a rough guide only)");
            }
            if (_odd > 0) _report.AppendLine($"[HS] NOTE {_odd} times, first at {_oddBy}");
            if (_errors > 0) { Failures++; _report.AppendLine($"[HS] FAIL {_errors} errors in the log"); }
            _report.AppendLine(Failures == 0 ? "[HS] RESULT PASS" : $"[HS] RESULT {Failures} FAILURES");
            File.WriteAllText(Path.Combine(OutDir, "report.txt"), _report.ToString()); Debug.Log(_report.ToString()); Debug.Log(Failures == 0 ? "[HS] RESULT PASS" : $"[HS] RESULT {Failures} FAILURES");
            Application.logMessageReceived -= OnLog;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(Failures == 0 ? 0 : 1);
#else
            Application.Quit(Failures == 0 ? 0 : 1);
#endif
        }
    }
}
