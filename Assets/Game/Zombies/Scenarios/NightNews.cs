using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// What a night is like from the inside: when something is there for the first time (a room, a door, a gun, a tonic, a kind of undead, a boss) and how long it stays the same, where the time goes, where it hurts, and who ends it.
    /// Lines for Tools/zombies/nights.py: NEW, ZONE, DIED, GAP, HURT (who took how much in a round), FELT (from ZmNight: seconds below half and below a quarter of the health, the least in per cent, power-ups taken and dropped, whole healths lost), BOSS (how long a visit was and how it ended).
    /// </summary>
    sealed class NightNews
    {
        readonly ScenarioRunner _t; readonly ZombiesMode _m; readonly PlayerActor _me; readonly HashSet<string> _known = new(); readonly List<(float at, string what)> _news = new(); readonly Dictionary<string, (float seconds, float hurt, int blows)> _zones = new(); readonly Queue<(float at, string who, float amount)> _blows = new();
        readonly SortedDictionary<string, (int blows, float hurt)> _by = new(); ZmBoss _boss; string _bossName; float _bossFrom, _bossHurt; int _bossRound;
        readonly (string zone, Vector3 at)[] _marks; readonly float _began; float _next; public string Zone { get; private set; } = "?";

        public NightNews(ScenarioRunner t, ZombiesMode m, PlayerActor me)
        {
            _t = t; _m = m; _me = me; _began = Time.time; _news.Add((0f, "the night begins")); _marks = Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).Where(k => !string.IsNullOrEmpty(k.zone) && !k.zone.Contains(',')).Select(k => (k.zone, k.transform.position)).ToArray();
        }
        void New(string what) { if (!_known.Add(what)) return; var now = Time.time - _began; _news.Add((now, what)); _t.Log($"NEW\t{_m.Round}\t{now:0}\t{Zone}\t{what}"); }

        /// <summary>The visit of a boss: from his first moment to his last, and what one minute took from him.</summary>
        void Boss()
        {
            var here = ZmBosses.Here; if (here == _boss) { if (_boss) _bossHurt = _boss.MaxHealth - _boss.Health; return; }
            if (_bossName != null) BossGone(_boss && _boss.Slain ? "beaten" : "left"); _boss = here; if (!here) return; _bossName = here.DisplayName; _bossFrom = Time.time; _bossRound = _m.Round; _bossHurt = 0f;
        }
        void BossGone(string how) { var s = Time.time - _bossFrom; _t.Log($"BOSS\t{_bossRound}\t{_bossName}\t{how}\t{s:0}\t{_bossHurt / Mathf.Max(1f, s):0} damage a second"); _bossName = null; }
        /// <summary>At the end of a round: who hurt how much in it.</summary>
        public void Hurts(int round) { foreach (var b in _by) _t.Log($"HURT\t{round}\t{b.Key}\t{b.Value.blows}\t{b.Value.hurt:0}"); _by.Clear(); }

        /// <summary>Power-ups taken in this round, and how many there were.</summary>
        public int Prizes(out int lay) { lay = _lay; var n = _m.PowerUps.Collected - _had; _had = _m.PowerUps.Collected; _lay = 0; return n; }
        int _had, _lay, _lie;

        public void Tick()
        {
            Boss(); var there = _m.PowerUps.Live.Count; if (there > _lie) _lay += there - _lie; _lie = there; var dt = Time.deltaTime; var z = _zones.GetValueOrDefault(Zone); _zones[Zone] = (z.seconds + dt, z.hurt, z.blows); if (Time.time < _next) return; _next = Time.time + 0.25f;
            // The part of the map whose markers are nearest, a storey counting for much.
            var at = _me.transform.position; var best = float.MaxValue; var zone = Zone; foreach (var (name, p) in _marks) { var d = p - at; d.y *= 5f; if (d.sqrMagnitude < best) { best = d.sqrMagnitude; zone = name; } } Zone = zone;
            New("place " + Zone); foreach (var g in _m.Gates) if (g.IsOpen) New("door " + g.Zones); if (_m.PowerOn) New("power"); foreach (var p in HudState.Perks) New("tonic " + p); if (HudState.Boss.Name is { Length: > 0 } boss) New("boss " + boss);
            foreach (var s in new[] { _me.Weapons.Current, _me.Weapons.Other }) if (s != null) New("gun " + s.Def.id + (s.Upgraded ? " forged" : ""));
            foreach (var u in _m.Undead.Alive) if (u.Inside && (u.transform.position - at).sqrMagnitude < 400f) { New("kind " + u.Kind); if (u.Kind == UndeadKind.Walker) New("gait " + u.Gait); }
        }

        public void Blow(DamageInfo d, float amount)
        {
            var who = d.Attacker is ZombieActor z ? z.Kind + (z.Kind == UndeadKind.Walker ? " " + z.Gait : "") : d.Attacker ? d.Attacker.name : d.Type.ToString(); var k = _zones.GetValueOrDefault(Zone); _zones[Zone] = (k.seconds, k.hurt + amount, k.blows + 1); _blows.Enqueue((Time.time, who, amount)); var by = _by.GetValueOrDefault(who); _by[who] = (by.blows + 1, by.hurt + amount); while (_blows.Peek().at < Time.time - 5f) _blows.Dequeue();
            // What the game says brought the player down, beside what was counted here.
            if (HudState.Fate != _said && (_said = HudState.Fate) != null) _t.Log($"WHY\t{_m.Round}\t{_said}\t{By}{(HudState.Reloading ? ", reloading" : "")}");
        }
        string _said; string By => string.Join("+", _blows.GroupBy(b => b.who).OrderByDescending(g => g.Sum(b => b.amount)).Select(g => $"{g.Count()}x {g.Key}"));

        public void Died(NightHands hands)
        {
            var gun = _me.Weapons.Current; var state = HudState.Reloading ? "reloading" : gun == null || gun.Mag + gun.Reserve == 0 ? "no ammunition" : hands.Running ? "running" : hands.Errand.HasValue ? "shopping" : "fighting";
            _t.Log($"DIED\t{_m.Round}\t{Time.time - _began:0}\t{Zone}\t{_me.transform.position:0.0}\t{By}\t{state}, {hands.Crowd} within 7 m, {(gun == null ? "nothing" : gun.Def.id + (gun.Upgraded ? "+" : ""))} {gun?.Mag}/{gun?.Reserve}\ttonics {string.Join(",", HudState.Perks)}\tpoints {_m.Points}");
        }

        public void Sum()
        {
            if (_bossName != null) BossGone("the night ended"); foreach (var z in _zones.OrderByDescending(k => k.Value.seconds)) _t.Log($"ZONE\t{z.Key}\t{z.Value.seconds:0} s\t{z.Value.blows} blows\t{z.Value.hurt:0} damage"); _news.Add((Time.time - _began, "the end"));
            for (var i = 1; i < _news.Count; i++) if (_news[i].at - _news[i - 1].at > 120f) _t.Log($"GAP\t{_news[i].at - _news[i - 1].at:0} s\tfrom {_news[i - 1].what} at {_news[i - 1].at:0}\tto {_news[i].what}");
        }
    }
}
