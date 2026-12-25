using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// The first use of a GPU program stops the picture for 10 to 200 ms, because macOS compiles it then, once per Mac and game. This gets them ready before: at the menu what the menu, the guns and the effects use, behind the loading card what the map brings.
    /// What there is to get ready stands in StreamingAssets/States, one list per quality tier, recorded from the finished game by `python3 -I Tools/warmup.py record` (docs/PERF.md, "The first match"). Without a list nothing happens and programs are made when first needed.
    /// On a Mac that has them already the same work takes a tenth of a second.
    /// </summary>
    public class ShaderWarmup : MonoBehaviour
    {
        /// <summary>Programs handed over at once: hardly any while somebody plays, few at the menu, which has to stay smooth, more behind the loading card.</summary>
        const int Playing = 1, Calm = 6, Busy = 12;
        /// <summary>The parts of a list: High_menu, High_shared (what several maps use), High_MP_Drydock ...</summary>
        internal const string Menu = "menu", Shared = "shared";
        static ShaderWarmup _me; static bool _on; static readonly HashSet<string> _done = new(); static readonly List<string> _parts = new(); GraphicsStateCollection _list; string _part; JobHandle _job; bool _running, _still, _hurry; int _tier = -1, _count, _last; float _t0;
        static string Folder => Path.Combine(Application.streamingAssetsPath, "States");
        static string FileOf(int tier, string part, string end = ".graphicsstate") => Path.Combine(Folder, QualitySettings.names[tier] + (part.Length > 0 ? "_" + part : "") + end);
        /// <summary>Everything in the lists is ready.</summary>
        public static bool Ready => !_me || !_me._list && _parts.TrueForAll(_done.Contains);
        /// <summary>What this scene needs is ready.</summary>
        static bool Fit(string scene) => !_me || Has(Shared) && Has(scene); static bool Has(string part) => !_parts.Contains(part) || _done.Contains(part);

        /// <summary>As early as possible: the shader texts take the longest.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Early()
        {
            if (Application.isEditor) return; var a = Environment.GetCommandLineArgs(); var i = Array.IndexOf(a, "-hsTrace"); if (i >= 0 && i + 1 < a.Length) { Record(a[i + 1]); return; }
            if (Array.IndexOf(a, "-hsNoWarmup") >= 0 || !Directory.Exists(Folder)) return;
            if (Application.isBatchMode && Array.IndexOf(a, "-hsScreen") < 0) return; // such a run draws nothing
            var d = GameSettings.Data; ShaderTexts.Begin(FileOf(Mathf.Clamp(d.autoQuality < 0 ? GraphicsApplier.Detect(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize, SystemInfo.systemMemorySize) : d.quality, 0, 3), "", ".texts")); _on = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            if (!_on) return; var g = new GameObject("ShaderWarmup"); DontDestroyOnLoad(g); _me = g.AddComponent<ShaderWarmup>(); GameSession.Preparing = Preparing;
        }

        /// <summary>The first picture of the menu needs dozens of programs. One after the other they would keep the window black for seconds on a new Mac, so make them side by side before it is drawn.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void First()
        {
            if (!_me) return; _me.Tier(QualitySettings.GetQualityLevel()); if (SceneManager.GetActiveScene().name != GameSession.MenuScene) return;
            var end = Time.realtimeSinceStartup + 6; while (!ShaderTexts.Ready(Menu) && Time.realtimeSinceStartup < end) Thread.Sleep(2); _me.Open(Menu); if (_me._list) { _me._list.WarmUp(default).Complete(); _me.Done(); }
        }

        /// <summary>For the loading card: how much of what the scene needs is done, 1 = go on.</summary>
        static float Preparing(string scene)
        {
            ShaderTexts.Wanted = _me._wanted = scene; if (Fit(scene)) { _me._hurry = false; return 1; } _me._hurry = true; var share = _me._list ? Mathf.Clamp01(_me._last / Mathf.Max(1f, _me._count)) : 0; return Has(Shared) ? 0.6f + share * 0.39f : share * 0.6f;
        }
        string _wanted = "";

        void Tier(int tier)
        {
            _tier = tier; _done.Clear(); _parts.Clear(); var start = QualitySettings.names[tier] + "_"; foreach (var f in Directory.GetFiles(Folder, start + "*.graphicsstate")) _parts.Add(Path.GetFileNameWithoutExtension(f).Substring(start.Length)); _parts.Sort((a, b) => Place(a) - Place(b)); ShaderTexts.Begin(FileOf(tier, "", ".texts"));
        }
        static int Place(string part) => part == Menu ? 0 : part == Shared ? 1 : 2;

        void Update()
        {
            var tier = QualitySettings.GetQualityLevel(); if (tier != _tier && !_running && ShaderTexts.Idle) { if (_list) Destroy(_list); _list = null; Tier(tier); }
            if (_running) { if (!_job.IsCompleted) return; _job.Complete(); _running = false; var n = _list.completedWarmupCount; _still = n == _last; _last = n; }
            var play = Match.Current != null; ShaderTexts.Rest = play;
            if (!_list)
            {
                // In the order of need: for everybody, for the chosen map, and the other maps only while nobody plays. Before its texts are translated a part would make the picture stand still.
                var next = _parts.Find(p => !_done.Contains(p) && (p is Menu or Shared || p == _wanted)) ?? (play ? null : _parts.Find(p => !_done.Contains(p))); if (next != null && ShaderTexts.Ready(next)) Open(next); return;
            }
            if (_list.isWarmedUp || _still || _last >= _count) { Done(); return; } // a shader that is not in memory can never be made ready: then a round brings nothing new
            _job = _list.WarmUpProgressively(_hurry ? Busy : play ? Playing : Calm, default); _running = true; JobHandle.ScheduleBatchedJobs();
        }
        void OnDestroy() { if (_running) _job.Complete(); }
        void Done()
        {
            Debug.Log($"Shaders ready ({_part}, {QualitySettings.names[_tier]}): {_list.completedWarmupCount} of {_count} in {Time.realtimeSinceStartup - _t0:0.00} s, {Time.realtimeSinceStartup:0.0} s after the start"); Destroy(_list); _list = null; _done.Add(_part);
            if (Environment.GetEnvironmentVariable("HS_SHADERTEXT") is { } notes) File.WriteAllText(Path.Combine(notes, _part + ".done"), ""); // for Tools/warmup.py: the texts until here belong to this part
        }

        void Open(string part)
        {
            _part = part; _still = false; _last = 0; _t0 = Time.realtimeSinceStartup; var file = FileOf(_tier, part); _list = File.Exists(file) ? new GraphicsStateCollection(file) : null; _count = _list ? _list.totalGraphicsStateCount : 0; if (_count > 0) return;
            if (_list) Destroy(_list); _list = null; _done.Add(part);
        }

        /// <summary>
        /// -hsTrace folder: notes every program this run uses, two lists for each quality tier it plays on (StandInScreen changes the tier while it runs), the menu's and the others, and saves them when the game quits. Only the engine's development library can do it: in the finished game the lists stay empty. Tools/warmup.py puts that library into a copy.
        /// </summary>
        static void Record(string dir)
        {
            Directory.CreateDirectory(dir); var lists = new Dictionary<string, GraphicsStateCollection>(); string on = null; var menu = true; string Name() => QualitySettings.names[QualitySettings.GetQualityLevel()] + (menu ? "_" + Menu : "");
            void To(string name) { if (on == name) return; if (on != null) lists[on].EndTrace(); on = name; if (on == null) return; if (!lists.TryGetValue(on, out var l)) lists[on] = l = new GraphicsStateCollection(); l.BeginTrace(); }
            To(Name()); QualitySettings.activeQualityLevelChanged += (_, _) => To(Name()); SceneManager.activeSceneChanged += (_, now) => { menu = now.name == GameSession.MenuScene; To(Name()); };
            Application.quitting += () => { To(null); foreach (var (name, l) in lists) Debug.Log($"[HS] shader states {name}: {l.variantCount} variants, {l.totalGraphicsStateCount} states, saved {l.SaveToFile(Path.Combine(dir, name + ".graphicsstate"))}"); };
        }
    }
}
