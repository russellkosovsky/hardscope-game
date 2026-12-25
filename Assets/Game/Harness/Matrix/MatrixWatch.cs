using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>Follows a whole run from outside: errors by stage, frame times, garbage, and whether everybody is where they should be.</summary>
    public class MatrixWatch : MonoBehaviour
    {
        public string Stage = "boot"; public readonly List<string> Errors = new(); public int ErrorCount;
        readonly Dictionary<string, int> _seen = new(); readonly Dictionary<Actor, bool> _alive = new(); readonly List<float> _ms = new(200000); readonly Stopwatch _clock = Stopwatch.StartNew(); double _last; long _heap, _garbage; int _gcs, _gcStart; float _next; int _skip;
        static readonly Collider[] Hit = new Collider[4]; public int Spawns, Outside, InWall; public readonly List<string> Places = new();

        public static MatrixWatch Create() { var w = new GameObject("MatrixWatch").AddComponent<MatrixWatch>(); DontDestroyOnLoad(w.gameObject); return w; }
        void OnEnable() { Application.logMessageReceived += OnLog; UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += OnDrawn; }
        void OnDisable() { Application.logMessageReceived -= OnLog; UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= OnDrawn; }
        int _drawn; void OnDrawn(UnityEngine.Rendering.ScriptableRenderContext c, Camera cam) { if (_skip == 0) _drawn++; }
        void OnLog(string m, string stack, LogType t)
        {
            if (t is LogType.Log or LogType.Warning) return; ErrorCount++; var from = ""; foreach (var l in stack.Split('\n')) if (l.Contains("Hardscope")) { from = l.Trim(); break; }
            var key = m.Split('\n')[0] + "  @ " + from; _seen.TryGetValue(key, out var n); _seen[key] = n + 1; if (n == 0 && Errors.Count < 60) Errors.Add($"[{Stage}] {key}");
        }

        /// <summary>A picture was taken in this frame: its cost is not the game's.</summary>
        public void Skip() => _skip = 2;
        public void ResetFrames() { _ms.Clear(); _garbage = _drawn = 0; _gcStart = GC.CollectionCount(0); _heap = GC.GetTotalMemory(false); }
        public void ResetPlaces() { Spawns = Outside = InWall = 0; Places.Clear(); _alive.Clear(); }
        /// <summary>Real milliseconds per frame, and garbage as the growth of the heap between collections.</summary>
        public string Frames()
        {
            if (_ms.Count < 20) return "too few frames"; _ms.Sort(); var sum = 0f; foreach (var m in _ms) sum += m; float At(float q) => _ms[Mathf.Min(_ms.Count - 1, (int)(_ms.Count * q))];
            return $"{_ms.Count} frames, mean {sum / _ms.Count:0.0} ms, median {At(0.5f):0.0}, 99% {At(0.99f):0.0}, worst {_ms[^1]:0} ms; garbage {_garbage / 1024f / _ms.Count:0.0} KB a frame, {GC.CollectionCount(0) - _gcStart} collections; {_drawn / (float)_ms.Count:0.0} cameras drawn a frame";
        }

        void LateUpdate()
        {
            var now = _clock.Elapsed.TotalMilliseconds; var heap = GC.GetTotalMemory(false); if (_skip > 0) _skip--; else if (Time.timeScale > 0f) { _ms.Add((float)(now - _last)); if (heap > _heap) _garbage += heap - _heap; } _last = now; _heap = heap;
            var map = MapInfo.Current; if (!map || Match.Current is not { Phase: MatchPhase.Warmup or MatchPhase.Playing }) return;
            foreach (var a in Actor.All) { if (a is AirTarget || a.IsUndead) continue; _alive.TryGetValue(a, out var was); if (a.IsAlive == was) continue; _alive[a] = a.IsAlive; if (a.IsAlive) Born(a, map); }
            if (Time.time < _next) return; _next = Time.time + 0.5f; var area = map.playArea; area.Expand(new Vector3(4, 30, 4));
            foreach (var a in Actor.All) if (a.IsAlive && a is not AirTarget && (!a.IsUndead || Mathf.Abs(a.transform.position.y) > 40f) && !area.Contains(a.transform.position)) { Outside++; if (Places.Count < 20) Places.Add($"{a.DisplayName} outside the map at {a.transform.position:0.0}"); }
        }
        void Born(Actor a, MapInfo map)
        {
            Spawns++; var p = a.transform.position; var n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * 0.55f, p + Vector3.up * 1.5f, 0.28f, Hit, Layers.MoveMask, QueryTriggerInteraction.Ignore); if (n > 0) { InWall++; if (Places.Count < 20) Places.Add($"{a.DisplayName} spawned inside {Hit[0].name} ({(Hit[0].transform.parent ? Hit[0].transform.parent.name : "-")}) at {p:0.00}, {Match.Current.Phase}"); }
            if (!NavMesh.SamplePosition(p, out _, 1.5f, NavMesh.AllAreas)) { Outside++; if (Places.Count < 20) Places.Add($"{a.DisplayName} spawned off the walkable ground at {p:0.0}"); }
        }
    }
}
