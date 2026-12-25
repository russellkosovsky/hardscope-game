using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// What was played since the game was started, for the test report: how every match went, and how smoothly each map ran on each picture quality. A frame costs a few counters; nothing is allocated, nothing goes to disk.
    /// </summary>
    public static class Played
    {
        /// <summary>How long frames took: a counter for every quarter of a millisecond up to 100.</summary>
        public sealed class Pace
        {
            const int Slots = 400; readonly int[] _slots = new int[Slots + 1]; public int Frames, Hitches; public float Seconds, Longest;
            public void Add(float seconds) { var ms = seconds * 1000; _slots[Mathf.Clamp((int)(ms * 4), 0, Slots)]++; Frames++; Seconds += seconds; if (ms > 50) Hitches++; if (ms > Longest) Longest = ms; }
            /// <summary>The milliseconds within which this share of the frames was ready.</summary>
            public float Within(float share) { var left = Mathf.CeilToInt(Frames * share); for (var i = 0; i < Slots; i++) if ((left -= _slots[i]) <= 0) return (i + 0.5f) / 4; return Longest; }
            public override string ToString() => FormattableString.Invariant($"typical {Within(0.5f):0.0} ms ({1000 / Within(0.5f):0} a second), slowest 1 % over {Within(0.99f):0.0} ms, {Hitches} over 50 ms, longest {Longest:0} ms, in {Seconds / 60:0.0} minutes");
        }

        const int Keep = 20; static readonly Dictionary<(string map, int quality, float scale), Pace> Paces = new(); static readonly List<string> Done = new();
        static IMatch _in; static string _map, _level; static GameMode _mode; static bool _over, _steady; static Pace _pace; static int _quality; static float _scale, _seconds, _next; static int _shots, _hits, _lastShot, _kills, _deaths, _points, _ours, _theirs, _round;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Start() { Paces.Clear(); Done.Clear(); _in = null; _map = null; _next = 0; GameEvents.ShotFired -= Shot; GameEvents.ShotFired += Shot; GameEvents.ActorDamaged -= Hit; GameEvents.ActorDamaged += Hit; }

        /// <summary>The last matches, oldest first, then the one that is running.</summary>
        public static IEnumerable<string> Matches => _map == null || _over ? Done : Done.Append(Line("still running"));
        public static IEnumerable<string> Smoothness => Paces.Select(p => FormattableString.Invariant($"{p.Key.map}, {QualitySettings.names[p.Key.quality]} at {p.Key.scale * 100:0} %: {p.Value}"));

        // Only guns that fire bullets have an accuracy. Every pellet and every body of one shot carries the same number, and the player's own gunship is not in first person.
        static void Shot(ShotEvent e) { if (e.Shooter && e.Shooter.IsLocalPlayer && e.Weapon && e.Weapon.fireMode != FireMode.Stream && e.Weapon.weaponClass != WeaponClass.Launcher && e.Weapon.id != "arc") _shots++; }
        static void Hit(DamageEvent e) { if (e.Info.Type != DamageType.Bullet || (e.Info.Flags & ShotFlags.FirstPerson) == 0 || e.Info.ShotId == _lastShot) return; _lastShot = e.Info.ShotId; _hits++; }

        /// <summary>Once per frame.</summary>
        public static void Watch()
        {
            var m = Match.Current; if (m != _in) { if (_map != null && !_over) Close("left"); _in = m; _map = null; _pace = null; _over = _steady = false; _seconds = 0; _shots = _hits = _kills = _deaths = _points = _ours = _theirs = _round = 0; }
            if (m == null || _over || GameSession.Config.spectate) return; if (m.Phase == MatchPhase.Ended) { if (_map != null) { Look(m); Close(Ui.Voice(m.ResultTitle)); } _over = true; return; }
            var runs = m.Phase == MatchPhase.Playing && Time.timeScale > 0 && (Application.isFocused || Application.isBatchMode); if (!runs || !_steady) { _steady = runs; return; } // the first frame after a break is as long as the break
            var d = GameSettings.Data; if (_map == null) { _map = Play.MapName; _mode = m.Mode; _level = GameSession.Config.difficulty.ToString(); } if (_pace == null || _quality != d.quality || _scale != d.renderScale) { var key = (_map, _quality = d.quality, _scale = d.renderScale); if (!Paces.TryGetValue(key, out _pace)) Paces[key] = _pace = new Pace(); }
            _pace.Add(Time.unscaledDeltaTime); _seconds += Time.deltaTime; if (Time.unscaledTime < _next) return; _next = Time.unscaledTime + 1; Look(m);
        }
        /// <summary>Once a second: when a match is left, it is gone before anybody can ask it.</summary>
        static void Look(IMatch m) { var us = GameSession.Config.playerTeam; _ours = m.ScoreOf(us); _theirs = m.ScoreOf(us == Team.Alpha ? Team.Bravo : Team.Alpha); _round = HudState.Round; if (Local.Actor) { var s = Local.Actor.Stats; _kills = s.Kills; _deaths = s.Deaths; _points = s.Score; } }
        static void Close(string how) { if (Done.Count == Keep) Done.RemoveAt(0); Done.Add(Line(how)); }
        static string Line(string how)
        {
            var zm = _mode == GameMode.Zombies; var sides = _mode is GameMode.TeamDeathmatch or GameMode.Domination or GameMode.SnipersOnly;
            return FormattableString.Invariant($"{Play.ModeName(_mode)} on {_map}, {(zm ? "round " + _round : _level)}: {how}{(sides ? $", {_ours} to {_theirs}" : "")}; {_kills} kills, {_deaths} deaths, score {_points}, {_hits} of {_shots} shots hit ({(_shots > 0 ? 100f * _hits / _shots : 0):0} %), {_seconds / 60:0.0} minutes");
        }
    }
}
