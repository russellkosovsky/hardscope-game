using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>Writes down a match with two sides as it happens: who owns which flag when, who comes back where, who dies on the way to what. One line per event, for Tools/balance.py. Works without flags in play too: the map's markers tell the places.</summary>
    public class FlagWatch : MonoBehaviour
    {
        StreamWriter _out; float _from, _next; readonly Dictionary<string, Team> _owner = new(); readonly Dictionary<Actor, bool> _alive = new(); NavMeshPath _path;
        /// <summary>Times the side in front changed, draws in between not counted.</summary>
        public int LeadChanges { get; private set; }
        public int Turns { get; private set; } Team _lead; Vector3[] _places;

        /// <summary>changed: the teams start at each other's end.</summary>
        public static FlagWatch Create(string file, bool changed = false) { var w = new GameObject("FlagWatch").AddComponent<FlagWatch>(); w._path = new NavMeshPath(); w._out = new StreamWriter(file); if (changed) w.Row("changed", 1); w.Layout(); return w; }
        void OnEnable() => GameEvents.ActorKilled += OnKill;
        void OnDisable() { GameEvents.ActorKilled -= OnKill; _out?.Dispose(); _out = null; }

        void Row(params object[] v) { for (var i = 0; i < v.Length; i++) { if (i > 0) _out.Write(','); _out.Write(v[i] is float f ? f.ToString("0.00", CultureInfo.InvariantCulture) : v[i] is Vector3 p ? string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.0},{2:0.0}", p.x, p.y, p.z) : v[i]); } _out.Write('\n'); }
        float Way(Vector3 a, Vector3 b)
        {
            if (!NavMesh.SamplePosition(a, out var h, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(b, out var g, 2f, NavMesh.AllAreas) || !NavMesh.CalculatePath(h.position, g.position, NavMesh.AllAreas, _path) || _path.status != NavMeshPathStatus.PathComplete) return -1f;
            var c = _path.corners; var l = 0f; for (var i = 1; i < c.Length; i++) l += Vector3.Distance(c[i - 1], c[i]); return l;
        }
        void Layout()
        {
            var flags = MapMarker.Find(MarkerType.Flag); _places = flags.ConvertAll(f => f.transform.position).ToArray(); foreach (var f in flags) { Row("flag", f.id, f.transform.position, f.radius); foreach (var o in flags) if (o != f) Row("between", f.id, o.id, Way(f.transform.position, o.transform.position)); }
            foreach (var t in new[] { MarkerType.SpawnAlpha, MarkerType.SpawnBravo, MarkerType.SpawnAny }) foreach (var m in MapMarker.Find(t)) { _out.Write($"marker,{t},"); Row(m.transform.position, Way(m.transform.position, flags[0].transform.position), Way(m.transform.position, flags[1].transform.position), Way(m.transform.position, flags[2].transform.position)); }
        }
        static string Doing(Actor a)
        {
            if (a is not BotActor b) return "Player,-"; var at = "-"; if (b.Brain.Goal == Goal.Objective) foreach (var f in Match.Current.Objectives) if ((f.Position - b.Brain.Destination).sqrMagnitude < 12f) at = f.Label; return $"{b.Brain.Goal},{at}";
        }
        static float Nearest(Actor a, Vector3 p) { var n = 999f; foreach (var o in Actor.All) if (o != a && o.IsAlive && o is not AirTarget && a.IsHostileTo(o)) n = Mathf.Min(n, Vector3.Distance(o.transform.position, p)); return n; }

        void OnKill(KillInfo k)
        {
            var m = Match.Current; if (m == null || m.Phase != MatchPhase.Playing || k.Victim is AirTarget) return; var by = k.Killer ? k.Killer : k.Victim;
            Row("kill", Time.time - _from, k.Victim.Team, k.Victim.transform.position, Doing(k.Victim), by.Team, by.transform.position, Doing(by), k.Final.Weapon ? k.Final.Weapon.id : "-", k.Final.Distance);
        }
        void LateUpdate()
        {
            var m = Match.Current; if (m == null || _out == null) return; if (m.Phase != MatchPhase.Playing || m.ResultTitle.Length > 0) { if (m.Phase != MatchPhase.Playing) _from = Time.time; if (m.ResultTitle.Length > 0 && _from >= 0f) { Row("end", Time.time - _from, m.ScoreOf(Team.Alpha), m.ScoreOf(Team.Bravo)); foreach (var p in m.Players) Row("seat", p.Team, p is BotActor s ? s.Persona.Style.ToString() : "Player", p is BotActor g ? g.Loadout?.primary : "-", p.Stats.Kills, p.Stats.Deaths, p.DisplayName, p is BotActor { Loadout: { } l } ? $"{l.primaryGear.sight} {l.primaryGear.muzzle} {l.primaryGear.magazine}".Trim() : "-"); _from = -1f; _out.Dispose(); _out = null; } return; }
            var t = Time.time - _from; int a = m.ScoreOf(Team.Alpha), b = m.ScoreOf(Team.Bravo); var lead = a > b ? Team.Alpha : b > a ? Team.Bravo : Team.None; if (lead != Team.None && lead != _lead) { if (_lead != Team.None) LeadChanges++; _lead = lead; }
            foreach (var f in m.Objectives) { _owner.TryGetValue(f.Label, out var was); if (was == f.Owner) continue; _owner[f.Label] = f.Owner; if (f.Owner != Team.None) Turns++; Row("own", t, f.Label, f.Owner, a, b); }
            foreach (var p in m.Players)
            {
                _alive.TryGetValue(p, out var was); if (p.IsAlive == was) continue; _alive[p] = p.IsAlive; if (!p.IsAlive) continue; var at = p.transform.position;
                Row("spawn", t, p.Team, at, Nearest(p, at), Way(at, _places[0]), Way(at, _places[1]), Way(at, _places[2]));
            }
            if (t < _next) return; _next = t + 1f;
            foreach (var f in m.Objectives) { int ia = 0, ib = 0; foreach (var p in m.Players) if (p.IsAlive && ((CaptureFlag)f).Contains(p)) { if (p.Team == Team.Alpha) ia++; else ib++; } if (ia + ib > 0 || f.Capturing != Team.None) Row("on", t, f.Label, f.Owner, f.Capturing, f.Progress, ia, ib); }
            foreach (var p in m.Players) if (p.IsAlive) Row("pos", t, p.Team, p.transform.position, Doing(p), p is BotActor o ? o.Persona.Style.ToString() : "Player");
        }
    }
}
