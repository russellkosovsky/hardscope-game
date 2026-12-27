using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Writes down what this Mac believes about a night of Zombies with friends, in the time all Macs share: round, windows, doors, power, power-ups, everybody's points and life, every one of the dead, where they are and who killed them. Tools/netcompare.py lays the notes side by side.
    /// Comes by itself in a game that was started with -hsNotes, whatever scenario plays there, and writes night0.tsv and so on into the folder of the run. A line is written when something changes, places four times a second.
    /// </summary>
    [DefaultExecutionOrder(31000)]
    public sealed class NightWatch : MonoBehaviour
    {
        const double Rate = 4; readonly StringBuilder _notes = new(400000); readonly Dictionary<string, string> _was = new(); readonly Dictionary<ushort, ZombieActor> _dead = new(); readonly List<ushort> _gone = new(); ZombiesMode _mode; INetBus _bus; int _nth, _frames, _errors; double _next, _began, _last; (long i, long o) _bytes; static string _dir; static int _full; static bool _spoil; NetTap _tap; float _spoilt; int _swallowed; FrameMeter _meter; int _people; long _alive, _pictures;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Come() { if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hsNotes") < 0) return; _dir = ScenarioRunner.Arg("-hsOut", ""); _full = int.Parse(ScenarioRunner.Arg("-hsMeter", "0")); _spoil = ScenarioRunner.Arg("-hsNetRubbish", "0") == "1"; if (_dir != "") DontDestroyOnLoad(new GameObject("NightWatch").AddComponent<NightWatch>().gameObject); }
        void OnEnable() { GameEvents.ActorKilled += Killed; GameEvents.PhaseChanged += Phase; Application.logMessageReceived += Log; }
        void OnDisable() { GameEvents.ActorKilled -= Killed; GameEvents.PhaseChanged -= Phase; Application.logMessageReceived -= Log; }
        void OnApplicationQuit() => Close();

        static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string V(Vector3 v) => $"{N(v.x)}\t{N(v.y)}\t{N(v.z)}";
        double Clock => _bus?.Clock ?? 0;
        void Note(string kind, string what) { if (_mode) _notes.Append(kind).Append('\t').Append(N(Clock)).Append('\t').Append(what).Append('\n'); }
        /// <summary>A line only when it is not what it was.</summary>
        void State(string what, string which, string value) { var key = what + which; if (_was.TryGetValue(key, out var old) && old == value) return; _was[key] = value; Note("S", $"{what}\t{which}\t{value}"); }

        void Killed(KillInfo k) { if (!k.Victim) return; Note("K", $"{k.Victim.NetId}\t{(k.Victim is ZombieActor z ? z.Kind.ToString() : k.Victim.GetType().Name)}\t{(k.Killer ? k.Killer.NetId : 0)}\t{(k.Final.Weapon ? k.Final.Weapon.id : "-")}\t{k.Final.Type}\t{k.Final.Zone}"); }
        void Phase(MatchPhase p) => Note("F", p.ToString());
        void Log(string m, string stack, LogType t)
        {
            if (t is LogType.Log or LogType.Warning || _errors++ > 40) return; var from = stack.Split('\n').FirstOrDefault(l => l.Contains("Hardscope")) ?? ""; Note("E", m.Split('\n')[0].Replace('\t', ' ') + " @ " + from.Trim());
        }

        void LateUpdate()
        {
            // -hsNetRubbish 1: this game feeds its own night with spoilt messages for half a minute. The tap has to be there before the mode asks for the bus.
            if (_spoil && NetBus.Current != null && NetBus.Current is not NetTap) NetBus.Current = _tap = new NetTap(NetBus.Current) { Learning = true };
            if (_tap != null && ReferenceEquals(NetBus.Current, _tap) && _tap.Ready && ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing) { _spoilt += Time.unscaledDeltaTime; if (_spoilt is > 15f and < 45f) for (var i = 0; i < 4; i++) _swallowed += _tap.Rubbish(_tap.Role == NetRole.Host ? (byte)UnityEngine.Random.Range(1, 5) : (byte)1, false); }
            var m = ZombiesMode.Current; if (_mode is not null && (m != _mode || !Online.Active)) Close(); /* whoever has gone home knows nothing any more */ if (!m || !Online.Active || NetBus.Current == null) return;
            if (!_mode)
            {
                _mode = m; _bus = NetBus.Current; _was.Clear(); _dead.Clear(); _notes.Clear(); _frames = _errors = 0; _began = Clock; _next = 0; _bytes = (NetStats.BytesIn, NetStats.BytesOut); _last = Time.realtimeSinceStartupAsDouble; Note("M", $"Zombies\t{m.gameObject.scene.name}\t{(int)_bus.Role}\t{_bus.Me}"); if (m.Phase != MatchPhase.Loading) Note("F", m.Phase.ToString());
            }
            var real = Time.realtimeSinceStartupAsDouble; var took = real - _last; _last = real; _frames++; if (took > 0.06) Note("T", N(took)); if (m.Phase == MatchPhase.Loading) return;

            State("round", "", m.Round.ToString()); State("hounds", "", m.HoundRound ? "1" : "0"); State("power", "", m.PowerOn ? "1" : "0"); for (var i = 0; i < m.Barriers.Count; i++) State("window", i.ToString(), m.Barriers[i].PlanksLeft.ToString()); for (var i = 0; i < m.Gates.Count; i++) State("door", i.ToString(), m.Gates[i].IsOpen ? "1" : "0");
            foreach (var u in HudState.PowerUps) State("powerup", u.Id, "1"); foreach (var k in _was.Keys.Where(k => k.StartsWith("powerup") && _was[k] == "1").ToArray()) if (!HudState.PowerUps.Exists(u => "powerup" + u.Id == k)) State("powerup", k.Substring(7), "0");
            foreach (var p in m.People) { if (!p.Actor) continue; var id = p.Actor.NetId.ToString(); State("person", id, p.Actor.DisplayName); State("points", id, p.Points.ToString()); State("life", id, p.Out ? "out" : p.Down ? "down" : p.Actor.IsAlive ? "up" : "dead"); State("tonics", id, string.Join("+", p.Perks.Owned)); }

            // What the picture costs this Mac once the house is full: -hsMeter 28 begins at so many of the dead.
            if (_meter == null && _full > 0 && m.Undead.Alive.Count >= _full) { _meter = FrameMeter.Create(1728, 1117, 2, false); _people = m.People.Count; }
            if (_meter) { _alive += m.Undead.Alive.Count; _pictures++; }

            // The dead: there from the moment they stand in the list until they have fallen or are taken out of the world.
            foreach (var z in m.Undead.Alive) if (z && z.IsAlive && z.gameObject.activeSelf && !(_dead.TryGetValue(z.NetId, out var known) && known == z)) { _dead[z.NetId] = z; Note("B", $"{z.NetId}\t{z.Kind}\t{V(z.transform.position)}\t{N(z.MaxHealth)}"); if (z.NetId == 0) Note("X", $"no number\t{z.Kind}"); }
            _gone.Clear(); foreach (var (id, z) in _dead) if (!z || !z.IsAlive || !z.gameObject.activeSelf || z.NetId != id) _gone.Add(id); foreach (var id in _gone) { _dead.Remove(id); Note("G", id.ToString()); }
            var now = Clock; if (now < _next) return; _next = Math.Floor(now * Rate + 1) / Rate;
            // How everything in the house stands, what lies on the floor, and what everybody carries: the last only their own Mac and the host know.
            if (m.Wire is NetZombies net) foreach (var l in net.Picture()) if (l.StartsWith("thing ")) { var i = l.IndexOf(' ', 6); State("thing", l.Substring(6, i - 6), l.Substring(i + 1)); }
            State("floor", "", string.Join("+", m.PowerUps.Live.Select(t => ZmPowerUps.Ids[(int)t.Kind]).OrderBy(x => x))); foreach (var p in m.People) if (p.Actor && WeaponCatalog.Instance) State("holds", p.Actor.NetId.ToString(), string.Join("+", WeaponCatalog.Instance.weapons.Where(g => g && p.Has(g.id)).Select(g => g.id + p.StepOf(g.id))));
            foreach (var (id, z) in _dead) Note("O", $"{id}\t{V(z.transform.position)}\t{N(z.Health / Mathf.Max(1f, z.MaxHealth))}"); foreach (var p in m.People) if (p.Actor) Note("O", $"{p.Actor.NetId}\t{V(p.Actor.transform.position)}\t{N(p.Actor.Health / Mathf.Max(1f, p.Actor.MaxHealth))}");
        }

        void Close()
        {
            if (_swallowed > 0) File.WriteAllText(Path.Combine(_dir, "rubbish.txt"), $"{_swallowed} spoilt messages swallowed\n");
            if (_meter) { File.WriteAllText(Path.Combine(_dir, "meter.txt"), $"{_people} people, {(float)_alive / Math.Max(1, _pictures):0.0} of the dead on average: {_meter.Report()}\n"); Destroy(_meter.gameObject); _meter = null; }
            if (_bus == null || _notes.Length == 0) return; var s = Math.Max(0.1, Clock - _began); _notes.Append($"Z\t{N(Clock)}\n"); _notes.Append($"N\t{N(Clock)}\t{N(s)}\t{_frames}\t{_errors}\t{NetStats.BytesIn - _bytes.i}\t{NetStats.BytesOut - _bytes.o}\n"); File.WriteAllText(Path.Combine(_dir, $"night{_nth++}.tsv"), _notes.ToString()); _notes.Clear(); _mode = null; _bus = null;
        }
    }
}
