using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>-hsDeathLog file: writes down every death of whatever scenario runs (who, where, how fast, hit by what), one line each, in the form that the scenario Falls plays again. -hsFallWatch 1: judges every body of the running match once it lies.</summary>
    [DefaultExecutionOrder(900)]
    public class DeathLog : MonoBehaviour
    {
        const float Before = 0.35f; readonly Dictionary<Actor, List<(float t, Vector3 p)>> _way = new(); readonly Dictionary<Ragdoll, float> _down = new(); StreamWriter _to; string _map; readonly FallJudge _judge = new(); int _seen, _bad; readonly Dictionary<string, int> _faults = new(); float _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (ScenarioRunner.Arg("-hsDeathLog") == null && ScenarioRunner.Arg("-hsFallWatch") == null) return; var g = new GameObject("DeathLog"); DontDestroyOnLoad(g); g.AddComponent<DeathLog>(); }

        void OnEnable() { if (ScenarioRunner.Arg("-hsDeathLog") is { } f) _to = new StreamWriter(f, true) { AutoFlush = true }; GameEvents.ActorKilled += Killed; }
        void OnDisable() { GameEvents.ActorKilled -= Killed; _to?.Dispose(); _to = null; }

        void Update()
        {
            var map = SceneManager.GetActiveScene().name; if (map != _map) { Tell(); _map = map; _way.Clear(); _down.Clear(); }
            foreach (var a in Actor.All) { if (!a.IsAlive) { _way.Remove(a); continue; } if (!_way.TryGetValue(a, out var l)) _way[a] = l = new(); l.Add((Time.time, a.transform.position)); while (l.Count > 2 && l[1].t < Time.time - Before) l.RemoveAt(0); }
            if (ScenarioRunner.Arg("-hsFallWatch") == null || Time.time < _next) return; _next = Time.time + 0.25f;
            foreach (var r in FindObjectsByType<Ragdoll>(FindObjectsInactive.Exclude)) { if (!r.Active) { _down.Remove(r); continue; } if (!_down.TryGetValue(r, out var t)) _down[r] = t = Time.time; if (t < 0 || Time.time - t < 3.6f) continue; _down[r] = -1f; if (r.GetComponentInChildren<SkinnedMeshRenderer>() is not { enabled: true }) continue; Judge(r); }
        }

        void Judge(Ragdoll r)
        {
            _judge.Look(r); _seen++; if (_judge.Faults.Length == 0) return; _bad++; foreach (var f in _judge.Faults.Split(' ')) { _faults.TryGetValue(f, out var n); _faults[f] = n + 1; }
            Debug.Log($"[HS] fall in play: {_judge.Faults} | {_judge} | {r.name} at {r.bodies[0].transform.position}");
        }
        void Tell() { if (_seen > 0) { var all = ""; foreach (var (k, n) in _faults) all += $" {k} {n}"; Debug.Log($"[HS] falls in play on {_map}: {_seen}, not right {_bad}:{all}"); } _seen = _bad = 0; _faults.Clear(); }
        void OnDestroy() => Tell();

        void Killed(KillInfo k)
        {
            var a = k.Victim; if (_to == null || !a || !_way.TryGetValue(a, out var l)) return; var p = a.transform.position; var from = l[0]; var speed = Time.time - from.t > 0.05f ? (p - from.p) / (Time.time - from.t) : Vector3.zero; if (speed.magnitude > 12f) speed = Vector3.zero; var start = p - speed * Before; var d = k.Final; string N(float f) => f.ToString("0.##", CultureInfo.InvariantCulture);
            var kind = a.IsUndead ? a.GetComponentInChildren<UndeadVisual>() is { } u ? u.Kind.ToString() : "Walker" : "Soldier"; var flags = (a.IsGrounded ? "g" : "") + (a.IsSliding ? "s" : "") + "-";
            _to.WriteLine($"{_map} {kind} {N(p.x)} {N(p.y)} {N(p.z)} {N(start.x)} {N(start.y)} {N(start.z)} {N(a.transform.eulerAngles.y)} {(int)a.Stance}{flags} {d.Type} {d.Zone} {(d.Weapon ? d.Weapon.id : "none")} {N(d.Distance)} {N(d.Direction.x)} {N(d.Direction.y)} {N(d.Direction.z)}");
        }
    }
}
