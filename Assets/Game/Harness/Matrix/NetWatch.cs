using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Writes down what this Mac believes about a match with other people, in the time all Macs share. Tools/netplay.py lays the notes of all of them side by side.
    /// Everything is kept in memory during play and written at the end, so that the watching costs nothing. One line per fact, fields between tabs, the first says what it is.
    /// </summary>
    [DefaultExecutionOrder(31000)]
    public sealed class NetWatch : MonoBehaviour
    {
        struct Seen { public double At; public ushort Who; public Vector3 Pos, Vel; public float Health; public byte Flags, Stance; public WeaponDef Gun; }
        sealed class Track { public bool Alive, Known; public Vector3 Last, Mark, Vel; public double BornAt, MarkAt; public float Walked, Asked, Top; public double TopAt; public int Shots; public Renderer[] Skin; public SoldierVisual Body; public double HiddenSince = -1; public bool Told; }
        /// <summary>Samples a second. The one who moves a soldier has to be known more exactly than half a second, or a turn looks like a mistake.</summary>
        const float Rate = 10f;

        readonly List<Seen> _seen = new(40000); readonly StringBuilder _notes = new(200000); readonly Dictionary<Actor, Track> _tracks = new(); readonly Dictionary<int, double> _claims = new();
        INetBus _bus; IDamageGate _gate; Gate _mine; NetTap _tap; long _heap, _garbage; int _frames, _errors, _late; double _next, _began, _lastFrame; int _a = -1, _b = -1; string _title = ""; bool _over; Replay _replay; NetCombat.Tally _fight;
        public int Kills { get; private set; } public int Claimed { get; private set; } public int Confirmed { get; private set; } public int Errors => _errors;
        public double Clock => _bus?.Clock ?? 0;

        /// <summary>Listens in on the way of a hit from this Mac to the host.</summary>
        sealed class Gate : IDamageGate
        {
            public IDamageGate Inner; public NetWatch W;
            public bool Decides(Actor victim, in DamageInfo info) { var here = Inner.Decides(victim, info); if (info.Attacker && info.Attacker.IsLocalPlayer && !here && !Streaks.Owns(info.Weapon)) W.Claims(victim, info); return here; }
        }

        public static NetWatch Begin(MultiplayerMatch m, NetTap tap)
        {
            var w = new GameObject("NetWatch").AddComponent<NetWatch>(); DontDestroyOnLoad(w.gameObject); w._bus = NetBus.Current; w._tap = tap; w._began = w.Clock; w._heap = GC.GetTotalMemory(false);
            w.Note("M", $"{m.Config.mode}\t{m.Config.scene}\t{(int)w._bus.Role}\t{w._bus.Me}"); w._lastFrame = Time.realtimeSinceStartupAsDouble; return w;
        }
        void OnEnable() { GameEvents.ActorKilled += Killed; GameEvents.ActorDamaged += Damaged; GameEvents.PhaseChanged += Phase; GameEvents.ShotFired += Shot; GameEvents.Exploded += Boom; GameEvents.MedalEarned += Medal; Throwables.Flashed += Flash; SmokeVolumes.Added += Smoke; Application.logMessageReceived += Log; }
        void OnDisable() { GameEvents.ActorKilled -= Killed; GameEvents.ActorDamaged -= Damaged; GameEvents.PhaseChanged -= Phase; GameEvents.ShotFired -= Shot; GameEvents.Exploded -= Boom; GameEvents.MedalEarned -= Medal; Throwables.Flashed -= Flash; SmokeVolumes.Added -= Smoke; Application.logMessageReceived -= Log; if (_mine != null && Actor.Gate == _mine) Actor.Gate = null; }

        static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string V(Vector3 v) => $"{N(v.x)}\t{N(v.y)}\t{N(v.z)}";
        static int Who(Actor a) => a ? a.NetId : 0;
        public void Note(string kind, string what) => _notes.Append(kind).Append('\t').Append(N(Clock)).Append('\t').Append(what).Append('\n');
        Track Of(Actor a) { if (!_tracks.TryGetValue(a, out var t)) { _tracks[a] = t = new Track(); Note("R", $"{a.NetId}\t{a.DisplayName}\t{a.Team}\t{a.GetType().Name}\t{(a.IsLocalPlayer ? 1 : 0)}"); if (a.NetId == 0) Note("X", $"no number\t0\t{a.DisplayName} ({a.GetType().Name})"); } return t; }

        void Killed(KillInfo k) { Kills++; Note("K", $"{Who(k.Victim)}\t{Who(k.Killer)}\t{Who(k.Assister)}\t{(k.Final.Weapon ? k.Final.Weapon.id : "-")}\t{k.Final.Type}\t{(int)k.Final.Flags}\t{k.Final.Zone}\t{V(k.Victim ? k.Victim.transform.position : default)}"); }
        void Phase(MatchPhase p) => Note("F", p.ToString());
        void Shot(ShotEvent s) { if (s.Shooter) Of(s.Shooter).Shots++; }
        void Boom(ExplosionEvent e) => Note("B", $"{Who(e.Source)}\t{(e.Weapon ? e.Weapon.id : "-")}\t{V(e.Position)}");
        void Flash(Vector3 at, float radius, Actor by) => Note("B", $"{Who(by)}\tflash\t{V(at)}");
        void Smoke(Vector3 at) => Note("B", $"0\tsmoke\t{V(at)}");
        void Medal(MedalEvent e) => Note("Y", $"{Who(e.Actor)}\t{e.Id}");
        void Claims(Actor victim, in DamageInfo i) { Claimed++; _claims.TryAdd(i.ShotId, Clock); Note("C", $"{i.ShotId}\t{Who(victim)}\t{N(i.Amount)}\t{i.Type}\t{(i.Weapon ? i.Weapon.id : "-")}"); }
        void Damaged(DamageEvent e)
        {
            if (!e.Info.Attacker || !e.Info.Attacker.IsLocalPlayer) return; Confirmed++; var wait = _claims.TryGetValue(e.Info.ShotId, out var since) ? Clock - since : -1;
            Note("H", $"{e.Info.ShotId}\t{Who(e.Victim)}\t{N(e.Info.Amount)}\t{(e.Killed ? 1 : 0)}\t{N(wait)}");
        }
        void Log(string m, string stack, LogType t)
        {
            if (t is LogType.Log or LogType.Warning) return; if (_errors++ > 40) return; var from = ""; foreach (var l in stack.Split('\n')) if (l.Contains("Hardscope")) { from = l.Trim(); break; }
            Note("E", m.Split('\n')[0].Replace('\t', ' ') + " @ " + from);
        }

        void LateUpdate()
        {
            if (_bus == null) return; var real = Time.realtimeSinceStartupAsDouble; var took = real - _lastFrame; _lastFrame = real; var now = Clock; _frames++; if (took > 0.06) { _late++; Note("T", N(took)); }
            var heap = GC.GetTotalMemory(false); if (heap > _heap) _garbage += heap - _heap; _heap = heap;
            if (Actor.Gate != null && Actor.Gate != _mine) { _gate = Actor.Gate; Actor.Gate = _mine = new Gate { Inner = _gate, W = this }; }
            var m = MultiplayerMatch.Current; if (!m) return; if (!_replay) _replay = m.GetComponent<Replay>(); if (_fight == null && NetGame.Current) _fight = NetGame.Current.Combat.Count; int a = m.ScoreOf(Team.Alpha), b = m.ScoreOf(Team.Bravo); if (a != _a || b != _b) { _a = a; _b = b; Note("S", $"{a}\t{b}"); }
            if (m.ResultTitle != _title) { _title = m.ResultTitle; Note("W", _title); } _over = _title != "" || m.Phase != MatchPhase.Playing;
            var sample = now >= _next; if (sample) _next = Math.Floor(now * Rate + 1) / Rate;
            foreach (var x in Actor.All) if (x) Look(x, now, (float)Math.Min(took, 1), sample);
        }

        void Look(Actor a, double now, float dt, bool sample)
        {
            var t = Of(a); var at = a.transform.position; if (!t.Known || t.Alive != a.IsAlive) { t.Known = true; t.Alive = a.IsAlive; Note("A", $"{a.NetId}\t{(a.IsAlive ? 1 : 0)}\t{V(at)}"); t.BornAt = now; t.Last = t.Mark = at; t.MarkAt = now; t.Walked = t.Asked = 0; t.HiddenSince = -1; t.Skin = null; }
            if (!a.IsAlive) { t.Last = at; return; }
            var moved = Vector3.Distance(at, t.Last); t.Last = at; var jump = moved - Mathf.Max(12f, 1.3f * a.Velocity.magnitude) * dt; // more than legs can do in this frame
            if (!_over && now - t.BornAt > 0.3 && jump > t.Top) { t.Top = jump; t.TopAt = now; }
            var shown = Shown(a, t, now); if (a is not GunshipActor && !_over) Steps(a, t, at, dt, now);
            if (!sample) return; var f = (a.IsAlive ? 1 : 0) | (shown ? 2 : 0) | (a.IsGrounded ? 4 : 0) | (a.IsSliding ? 8 : 0) | (a.Invulnerable ? 16 : 0) | (_over ? 32 : 0);
            _seen.Add(new Seen { At = now, Who = a.NetId, Pos = at, Vel = a.Velocity, Health = a.Health, Flags = (byte)f, Stance = (byte)a.Stance, Gun = a.CurrentWeapon });
        }
        /// <summary>Is there a body to be seen? The own one is not looked at.</summary>
        bool Shown(Actor a, Track t, double now)
        {
            if (a.IsLocalPlayer || a is GunshipActor || _replay && _replay.Playing) { t.HiddenSince = -1; return true; } // a replay hides the real bodies behind its own
             if (t.Skin == null || t.Skin.Length == 0) { t.Body = a.GetComponentInChildren<SoldierVisual>(true); t.Skin = t.Body ? t.Body.GetComponentsInChildren<SkinnedMeshRenderer>(true) : a.GetComponentsInChildren<Renderer>(true); }
            var seen = false; foreach (var r in t.Skin) if (r && r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff) { seen = (r.bounds.center - a.transform.position).sqrMagnitude < 9f; if (seen) break; }
            if (seen) { t.HiddenSince = -1; return true; } if (t.HiddenSince < 0) t.HiddenSince = now; else if (now - t.HiddenSince > 0.5 && !_over) { Note("X", $"invisible\t{a.NetId}\t{(t.Body ? "body off or elsewhere" : "no body")}"); t.HiddenSince = now + 5; t.Skin = null; } return false;
        }
        /// <summary>Do the legs do what the body does? Once a second: the ground really covered against the way the legs were told.</summary>
        void Steps(Actor a, Track t, Vector3 at, float dt, double now)
        {
            var v = a.Velocity; v.y = 0; t.Asked += v.magnitude * dt; var d = at - t.Mark; d.y = 0; t.Walked += d.magnitude; t.Mark = at; if (now - t.MarkAt < 1) return; var way = t.Walked;
            if (!a.IsLocalPlayer && now - t.BornAt > 1.5 && a.IsGrounded) { if (t.Asked > 2.5f && way < 0.25f) Note("X", $"runs on the spot\t{a.NetId}\tlegs {t.Asked:0.0} m, body {way:0.00} m"); else if (way > 1.5f && t.Asked < way * 0.35f && !a.IsSliding) Note("X", $"slides\t{a.NetId}\tlegs {t.Asked:0.0} m, body {way:0.00} m"); }
            t.MarkAt = now; t.Asked = t.Walked = 0;
        }

        /// <summary>Writes everything down and goes away.</summary>
        public void End(string path)
        {
            var m = MultiplayerMatch.Current; if (m) foreach (var a in m.Everyone) if (a) Note("P", $"{a.NetId}\t{a.Stats.Kills}\t{a.Stats.Deaths}\t{a.Stats.Assists}\t{a.Stats.Score}\t{a.Stats.Headshots}\t{a.Stats.BestStreak}");
            foreach (var (a, t) in _tracks) if (a) { Note("G", $"{a.NetId}\t{t.Shots}"); if (t.Top > 0) Note("J", $"{a.NetId}\t{N(t.Top)}\t{N(t.TopAt)}"); }
            var secs = Math.Max(0.1, Clock - _began); Note("N", $"{N(secs)}\t{_frames}\t{_garbage / Math.Max(1, _frames)}\t{_late}\t{_errors}"); _tap?.Report(this);
            if (_fight != null) Note("V", $"{_fight.Claims}\t{_fight.By[1]}\t{_fight.Refused}\t{_fight.Unanswered}\t{_fight.WrongKill}\t{N(_fight.WordSum / Math.Max(1, _fight.Words))}\t{N(_fight.WordWorst)}\t{string.Join(" ", _fight.By)}");
            using var f = new StreamWriter(path); f.Write(_notes.ToString()); var sb = new StringBuilder(256);
            foreach (var s in _seen) { sb.Clear().Append("O\t").Append(N(s.At)).Append('\t').Append(s.Who).Append('\t').Append(V(s.Pos)).Append('\t').Append(V(s.Vel)).Append('\t').Append(N(s.Health)).Append('\t').Append(s.Flags).Append('\t').Append(s.Stance).Append('\t').Append(s.Gun ? s.Gun.id : "-").Append('\n'); f.Write(sb.ToString()); }
            Destroy(gameObject);
        }
    }
}
