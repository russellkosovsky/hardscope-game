using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Roster, phases, score, spawns, medals, killstreaks and the result, from the host to everybody. The host's MultiplayerMatch decides and says it here; a guest's MultiplayerMatch does what it hears from here.
    /// </summary>
    public sealed class NetMatch : INetPart
    {
        const ushort FirstBot = 32, FirstShip = 200; const float Late = 60f, ScoreEvery = 0.1f;

        NetGame _g; MultiplayerMatch _m; INetBus _bus; bool _host; ushort _nextBot = FirstBot, _nextShip = FirstShip;
        readonly HashSet<byte> _here = new(), _chosen = new(); readonly Queue<(byte to, bool medal, int points, string what)> _earned = new(); bool _everybody;

        public void Begin(NetGame g)
        {
            _g = g; _m = g.Match; _bus = g.Bus; _host = g.Host; _endsAt = _bus.Clock + (_host ? Late : MultiplayerMatch.ClassSelectSeconds);
            if (_host) { _bus.On(NetMsg.WantSpawn, OnWantSpawn); _bus.On(NetMsg.UseStreak, OnUseStreak); return; }
            _bus.On(NetMsg.Roster, OnRoster); _bus.On(NetMsg.Phase, OnPhase); _bus.On(NetMsg.Score, OnScore); _bus.On(NetMsg.SpawnAt, OnSpawnAt); _bus.On(NetMsg.Points, OnPoints); _bus.On(NetMsg.Medal, OnMedal); _bus.On(NetMsg.Announce, OnAnnounce); _bus.On(NetMsg.Result, OnResult);
            _bus.On(NetMsg.StreakReady, OnStreakReady); _bus.On(NetMsg.Streak, OnStreak); _bus.On(NetMsg.StreakShell, OnShell); _bus.On(NetMsg.GunshipPose, OnShipPose);
        }
        public void End() { for (var k = NetMsg.Roster; k <= NetMsg.Nuke; k++) _bus.On(k, null); }

        // ---------------------------------------------------------------- everybody
        /// <summary>As at the launch: the lobby may change while a match runs.</summary>
        LobbySeat Mine { get { foreach (var s in _bus.People) if (s.Id == _bus.Me) return s; return Online.Current?.Me; } }
        public string MyName => Mine?.Name is { Length: > 0 } n ? n : "Player";
        Team Side(Team t) => !_m.Rules.Teams ? Team.None : t == Team.Bravo ? Team.Bravo : Team.Alpha;
        public Team MyTeam => Side(Mine?.Team ?? Team.Alpha);
        /// <summary>The player on this Mac has got its body.</summary>
        public void Own(Actor a) { a.DisplayName = MyName; a.Team = MyTeam; _g.Add(a, _bus.Me); }
        /// <summary>Host: the people first, then bots until each side is as strong as the config says; without sides until there are as many as it says altogether.</summary>
        public void Enlist()
        {
            int alpha = 0, bravo = 0; foreach (var s in _bus.People) { if (Side(s.Team) == Team.Bravo) bravo++; else alpha++; if (s.Id != _bus.Me) Person(s.Id, s.Name, Side(s.Team), s.Id - 1); }
            var c = _m.Config; var solo = !_m.Rules.Teams; var size = Mathf.Clamp(solo ? c.friendlyBots + c.enemyBots : c.friendlyBots, 0, 12); var ours = c.playerTeam == Team.Bravo; int a = solo ? size - alpha - bravo : (ours ? Mathf.Clamp(c.enemyBots, 0, 6) : size) - alpha, b = solo ? 0 : (ours ? size : Mathf.Clamp(c.enemyBots, 0, 6)) - bravo; var names = BotPersona.Roster(Mathf.Max(0, a) + Mathf.Max(0, b) + 12); var twins = new List<Loadout>(); _names = names;
            for (var i = 0; i < a; i++) { var bot = _m.Recruit(TakeName(), solo ? Team.None : Team.Alpha, i, _bus.People.Count + i, null); twins.Add(_m.ClassOf(bot)); _g.Add(bot, _nextBot++); }
            for (var i = 0; i < b; i++) { var bot = _m.Recruit(TakeName(), Team.Bravo, i, _bus.People.Count + Mathf.Max(0, a) + i, i < twins.Count ? twins[i] : null); _g.Add(bot, _nextBot++); }
        }
        List<string> _names; string TakeName() { if (_names.Count == 0) return "Reserve"; var n = _names[^1]; _names.RemoveAt(_names.Count - 1); return n; }
        NetActor Person(ushort id, string name, Team team, int skin) => Stand(id, name, team, true, skin, -1);
        NetActor Stand(ushort id, string name, Team team, bool person, int skin, int place) { var a = NetActor.Create(name, team, person, skin, _m.transform); _g.Add(a, id); if (place >= 0 && place <= _m.Everyone.Count) _m.Everyone.Insert(place, a); else _m.Everyone.Add(a); return a; }
        /// <summary>Host: is this one's Mac in the match? Whoever still loads the map does not stand about as a target.</summary>
        public bool Here(NetActor a) => _here.Contains((byte)a.NetId);
        /// <summary>Host: everybody has the map and has picked a class. The host's own choice is for the match to know.</summary>
        public bool Everybody { get { if (!_bus.Ready) return false; foreach (var s in _bus.People) if (s.Id != _bus.Me && s.Loaded && !_chosen.Contains(s.Id)) return false; return true; } }

        void SendRoster(byte to = 0)
        {
            var w = _bus.Begin(NetMsg.Roster); w.Byte(_m.Everyone.Count + (_m.Me ? 0 : 1)); if (!_m.Me) Write(_bus.Me, MyName, MyTeam, 0, true); foreach (var a in _m.Everyone) Write(a.NetId, a.DisplayName, a.Team, a is BotActor b ? b.Persona.Skin : a is NetActor n ? n.Skin : 0, a is not BotActor); Out(w, to);
            void Write(ushort id, string name, Team t, int skin, bool person) => w.UShort(id).Text(name).Byte((int)t).Byte(skin).Bool(person);
        }
        void Out(NetWriter w, byte to, Lane lane = Lane.Sure) { if (to == 0) _bus.Send(w, lane); else _bus.SendTo(to, w, lane); }
        readonly List<(ushort id, string name, Team team, int skin, bool person)> _said = new();
        /// <summary>Guest: who is in it. The first one builds everybody; a later one says who has been replaced by whom.</summary>
        void OnRoster(byte from, NetReader r)
        {
            _said.Clear(); int n = r.Byte(); for (var i = 0; i < n && !r.Bad; i++) { var id = r.UShort(); var name = r.Text(); int t = r.Byte(); int skin = r.Byte(); var person = r.Bool(); if (id != 0 && t <= 2) _said.Add((id, name, (Team)t, skin, person)); }
            if (r.Bad || _said.Count == 0 || _m.Over) return; var hole = -1;
            for (var i = _m.Everyone.Count - 1; i >= 0; i--) if (_m.Everyone[i] is NetActor a && !_said.Exists(s => s.id == a.NetId)) { hole = i; Dismiss(a); }
            foreach (var s in _said) { if (s.id == _bus.Me || _g.Find(s.id)) continue; Stand(s.id, s.name, s.team, s.person, s.skin, hole); hole = -1; }
        }
        void Dismiss(NetActor a) { _m.Everyone.Remove(a); _g.Remove(a.NetId); a.Despawn(); a.gameObject.SetActive(false); }

        /// <summary>Host: a bot takes the place of somebody who has left, score and all.</summary>
        void Replace(NetActor a)
        {
            var place = _m.Everyone.IndexOf(a); if (place < 0) return; var seat = (byte)a.NetId; _here.Remove(seat); _chosen.Remove(seat); _m.Streaks.Forget(a); Dismiss(a);
            var b = _m.Recruit(TakeName(), a.Team, place, a.Skin, null); _m.Everyone.Remove(b); _m.Everyone.Insert(Mathf.Min(place, _m.Everyone.Count), b); b.Stats = a.Stats; a.Stats = new ActorStats(); _g.Add(b, _nextBot++); SendRoster();
            var w = _bus.Begin(NetMsg.Announce); var said = a.DisplayName + " has left"; w.Text(said).Text(b.DisplayName + " takes the place").Byte((int)AnnounceKind.Info); _bus.Send(w, Lane.Sure); GameEvents.Announce(said, b.DisplayName + " takes the place"); _m.StandIn(a, b);
        }
        void OnAnnounce(byte from, NetReader r) { var title = r.Text(); var line = r.Text(); var kind = r.Byte(); if (!r.Bad && kind <= (int)AnnounceKind.Streak) GameEvents.Announce(title, line, (AnnounceKind)kind); }

        // ---------------------------------------------------------------- the clock and the phases
        double _endsAt; float _held = -1f; bool _greeted;
        /// <summary>Seconds left in this phase, by the host's clock. While a nuke comes the clock stands.</summary>
        public float Left => _held >= 0f ? _held : (float)(_endsAt - _bus.Clock);
        /// <summary>Host: the next phase, and how long it takes. Every Mac ends it in the same moment.</summary>
        public void Starts(float seconds) { if (!_host) return; _held = -1f; _endsAt = _bus.Clock + seconds; SendPhase(); }
        /// <summary>The countdown has run out here: the match runs from the moment it was meant to, not from the frame that noticed.</summary>
        public void Runs(float seconds) => _endsAt += seconds;
        public void Hold() { if (!_host || _held >= 0f) return; _held = Mathf.Max(0f, Left); SendPhase(); }
        public void SendPhase(byte to = 0) { var w = _bus.Begin(NetMsg.Phase); w.Byte((int)_m.Phase).Double(_endsAt).Float(_held); Out(w, to); }
        void OnPhase(byte from, NetReader r)
        {
            int p = r.Byte(); var ends = r.Double(); var held = r.Float(); if (r.Bad || p > (int)MatchPhase.Playing) return;
            _endsAt = ends; _held = held; _m.Follow((MatchPhase)p); if (!_greeted) { _greeted = true; Want(_m.Chosen); }
        }

        // ---------------------------------------------------------------- frame
        float _nextScore; byte[] _lastScore = new byte[512]; int _lastLength;
        public void Tick(float dt)
        {
            // Once it is decided nobody is replaced: whoever goes home from the end screen keeps the row in the table.
            for (var i = _m.Everyone.Count - 1; i >= 0 && _host && Online.Host && !_m.Over; i--) if (_m.Everyone[i] is NetActor { Person: true } a && !Seated((byte)a.NetId)) Replace(a);
            if (!_host || !Online.Host) return;
            foreach (var s in _bus.People) if (s.Id != _bus.Me && s.Loaded && !_here.Contains(s.Id) && _g.Find(s.Id) is NetActor) Greet(s.Id);
            if (!_everybody && _bus.Ready && _m.Phase == MatchPhase.Loading) { _everybody = true; Starts(MultiplayerMatch.ClassSelectSeconds); }
            while (_earned.Count > 0) { var (to, medal, points, what) = _earned.Dequeue(); var w = _bus.Begin(medal ? NetMsg.Medal : NetMsg.Points); if (!medal) w.Int(points); w.Text(what); _bus.SendTo(to, w, Lane.Sure); }
            if ((_nextScore -= dt) <= 0f) { _nextScore = ScoreEvery; SendScore(); } SendShips(dt);
        }
        bool Seated(byte id) { foreach (var s in _bus.People) if (s.Id == id) return true; return false; }
        /// <summary>Host: this Mac is in. It hears how everything stands, now and if it comes in the middle of it.</summary>
        void Greet(byte seat)
        {
            _here.Add(seat); SendRoster(seat); SendPhase(seat); _bus.SendTo(seat, WriteScore(), Lane.Sure);
            foreach (var a in _m.Everyone) if (a.IsAlive && _m.ClassOf(a) is { } kit) SendSpawn(a, a.transform.position, a.transform.eulerAngles.y, kit, 0f, seat);
            _g.RaiseJoined(seat);
        }

        // ---------------------------------------------------------------- score, points and medals
        NetWriter WriteScore()
        {
            var w = _bus.Begin(NetMsg.Score); w.UShort(_m.Rules.ScoreOf(Team.Alpha)).UShort(_m.Rules.ScoreOf(Team.Bravo)).Byte(_m.Everyone.Count);
            foreach (var a in _m.Everyone) { var s = a.Stats; w.UShort(a.NetId).UShort(s.Kills).UShort(s.Deaths).UShort(s.Assists).UShort(s.Headshots).Int(s.Score).Byte(Mathf.Min(255, s.Streak)).Byte(Mathf.Min(255, s.BestStreak)).Byte(Mathf.Min(255, _m.Medals.StreakOf(a))); } return w;
        }
        /// <summary>Host: when anything in it has changed.</summary>
        public void SendScore()
        {
            var w = WriteScore(); if (w.Length == _lastLength && new ReadOnlySpan<byte>(w.Buffer, 0, w.Length).SequenceEqual(new ReadOnlySpan<byte>(_lastScore, 0, _lastLength))) return;
            if (_lastScore.Length < w.Length) _lastScore = new byte[w.Buffer.Length]; Array.Copy(w.Buffer, _lastScore, w.Length); _lastLength = w.Length; _bus.Send(w, Lane.Sure);
        }
        void OnScore(byte from, NetReader r)
        {
            int a = r.UShort(), b = r.UShort(), n = r.Byte(); if (r.Bad) return; _m.Rules.Mirror(a, b);
            for (var i = 0; i < n; i++)
            {
                var who = _g.Find(r.UShort()); int kills = r.UShort(), deaths = r.UShort(), assists = r.UShort(), heads = r.UShort(), score = r.Int(), streak = r.Byte(), best = r.Byte(), row = r.Byte(); if (r.Bad) return; if (!who) continue;
                var s = who.Stats; s.Kills = kills; s.Deaths = deaths; s.Assists = assists; s.Headshots = heads; s.Score = score; s.Streak = streak; s.BestStreak = best; if (who.IsLocalPlayer) HudState.StreakKills = row;
            }
        }
        static bool Away(Actor a, out byte seat) { seat = a is NetActor { Person: true } ? (byte)a.NetId : (byte)0; return seat != 0; }
        /// <summary>Host: told in the next frame, after the death that earned it.</summary>
        public void Points(Actor a, int points, string reason) { if (_host && Away(a, out var to)) _earned.Enqueue((to, false, points, reason)); }
        public void Medal(Actor a, string id) { if (_host && Away(a, out var to)) _earned.Enqueue((to, true, 0, id)); }
        void OnPoints(byte from, NetReader r) { var points = r.Int(); var why = r.Text(); if (!r.Bad && _m.Me) _m.Earn(_m.Me, points, why); }
        void OnMedal(byte from, NetReader r) { var id = r.Text(); if (!r.Bad && _m.Me) _m.Medals.Show(_m.Me, id); }

        // ---------------------------------------------------------------- lives
        /// <summary>Guest: this is the class I want. now: I have chosen, or I am dead and ready.</summary>
        public void Want(bool now) { if (_host || !_greeted) return; var w = _bus.Begin(NetMsg.WantSpawn); w.Bool(now); Write(w, GameSession.Loadout); _bus.Send(w, Lane.Sure); }
        void OnWantSpawn(byte from, NetReader r)
        {
            var now = r.Bool(); var kit = ReadLoadout(r); if (r.Bad || _g.Find(from) is not NetActor a) return; if (now) _chosen.Add(from); _m.Wants(a, kit, now);
        }
        /// <summary>Host: somebody comes to life there, on every Mac.</summary>
        public void Spawned(Actor a, Vector3 at, float yaw, Loadout kit, float protection) { if (_host) SendSpawn(a, at, yaw, kit, protection, 0); }
        void SendSpawn(Actor a, Vector3 at, float yaw, Loadout kit, float protection, byte to) { var w = _bus.Begin(NetMsg.SpawnAt); w.UShort(a.NetId).Vector(at).Float(yaw).Float(protection); Write(w, kit); Out(w, to); }
        /// <summary>No place of any map: a spoilt message. Who believed it would stand a light year away, and the camera with him.</summary>
        static bool Far(Vector3 at) => !(at.sqrMagnitude < 1e6f);
        void OnSpawnAt(byte from, NetReader r)
        {
            var id = r.UShort(); var at = r.Vector(); var yaw = r.Float(); var protection = r.Float(); var kit = ReadLoadout(r); if (r.Bad || Far(at) || Mathf.Abs(yaw) > 1000f || protection < 0f || protection > 60f) return;
            if (id == _bus.Me) _m.ComeAlive(at, yaw, kit); else if (_g.Find(id) is NetActor a) a.Spawn(at, yaw, kit, protection);
        }

        public static void Write(NetWriter w, Loadout l)
        {
            w.Text(l.primary).Text(l.secondary).Byte((int)l.lethal).Byte((int)l.tactical); Gun(l.primaryGear); Gun(l.secondaryGear); var n = Mathf.Min(8, l.perks?.Count ?? 0); w.Byte(n); for (var i = 0; i < n; i++) w.Text(l.perks[i]);
            void Gun(GunSetup g) { g ??= new GunSetup(); w.Text(g.sight).Text(g.muzzle).Text(g.magazine).Text(g.camo); }
        }
        public static Loadout ReadLoadout(NetReader r)
        {
            var l = new Loadout { primary = r.Text(), secondary = r.Text() }; int a = r.Byte(), b = r.Byte(); l.lethal = a <= (int)LethalType.Sticky ? (LethalType)a : LethalType.None; l.tactical = b <= (int)TacticalType.Smoke ? (TacticalType)b : TacticalType.None;
            l.primaryGear = Gun(); l.secondaryGear = Gun(); var n = Mathf.Min(8, r.Byte()); for (var i = 0; i < n && !r.Bad; i++) l.perks.Add(r.Text());
            // A gun this Mac does not know would leave somebody with empty hands.
            if (!Arsenal.Known(l.primary)) l.primary = "carbine"; if (l.secondary != "" && !Arsenal.Known(l.secondary)) l.secondary = ""; return l;
            GunSetup Gun() => new() { sight = r.Text(), muzzle = r.Text(), magazine = r.Text(), camo = r.Text() };
        }

        // ---------------------------------------------------------------- the end
        /// <summary>Host: who has won. The last points go first, so that every end screen shows the same.</summary>
        public void Decide(Team team, Actor actor) { if (!_host) return; SendScore(); var w = _bus.Begin(NetMsg.Result); w.Byte((int)team).UShort(actor ? actor.NetId : 0); _bus.Send(w, Lane.Sure); }
        void OnResult(byte from, NetReader r) { int team = r.Byte(); var who = _g.Find(r.UShort()); if (!r.Bad && team <= 2) _m.Decide((Team)team, who); }

        // ---------------------------------------------------------------- killstreaks
        /// <summary>Host: this person may call that streak in. quiet: they have it back, because it could not be used.</summary>
        public void StreakReady(Actor a, int i, bool quiet = false) { if (!_host || !Away(a, out var to)) return; var w = _bus.Begin(NetMsg.StreakReady); w.Byte(i).Bool(quiet); _bus.SendTo(to, w, Lane.Sure); }
        void OnStreakReady(byte from, NetReader r) { int i = r.Byte(); var quiet = r.Bool(); if (!r.Bad && _m.Me) _m.Streaks.Ready(_m.Me, i, quiet); }
        /// <summary>Guest: my streak, please. A mortar needs to know where.</summary>
        public void UseStreak(int i, Vector3 target) { var w = _bus.Begin(NetMsg.UseStreak); w.Byte(i).Vector(target); _bus.Send(w, Lane.Sure); }
        void OnUseStreak(byte from, NetReader r) { int i = r.Byte(); var at = r.Vector(); if (r.Bad || Far(at) || _m.Phase != MatchPhase.Playing || _m.Over || _g.Find(from) is not NetActor a || !_m.Streaks.IsReady(a, i)) return; if (!_m.Streaks.Use(a, i, at)) StreakReady(a, i, true); }
        /// <summary>Host: it has been called in, everybody sees and hears it.</summary>
        public void StreakCalled(Actor a, int i, Vector3 target) { if (!_host) return; var w = _bus.Begin(NetMsg.Streak); w.UShort(a.NetId).Byte(i).Vector(target); _bus.Send(w, Lane.Sure); }
        void OnStreak(byte from, NetReader r) { var a = _g.Find(r.UShort()); int i = r.Byte(); var at = r.Vector(); if (!r.Bad && !Far(at) && a && !_m.Over) _m.Streaks.Called(a, i, at); }
        public void Shell(Actor owner, Vector3 at) { if (!_host) return; var w = _bus.Begin(NetMsg.StreakShell); w.UShort(owner ? owner.NetId : 0).Vector(at); _bus.Send(w, Lane.Sure); }
        void OnShell(byte from, NetReader r) { var a = _g.Find(r.UShort()); var at = r.Vector(); if (!r.Bad && !Far(at)) _m.Streaks.Fall(a, at); }

        readonly List<GunshipActor> _ships = new(); float _nextShip30;
        public void Ship(GunshipActor s) { if (_host) _g.Add(s, _nextShip++); _ships.Add(s); }
        void SendShips(float dt)
        {
            if (_ships.Count == 0 || (_nextShip30 -= dt) > 0f) return; _nextShip30 = 1f / 30f;
            for (var i = _ships.Count - 1; i >= 0; i--)
            {
                var s = _ships[i]; if (!s) { _ships.RemoveAt(i); continue; } if (!s.IsAlive || !s.Master) continue; var w = _bus.Begin(NetMsg.GunshipPose); var q = s.transform.rotation;
                w.UShort(s.NetId).UShort(s.Master.NetId).Double(_bus.Clock).Vector(s.transform.position).Direction(q * Vector3.forward).Direction(q * Vector3.up).Vector(s.Velocity).Direction(s.AimDirection).Bool(s.Firing); _bus.Send(w, Lane.Loose);
            }
        }
        /// <summary>Guest: the first pose of a gunship makes it.</summary>
        void OnShipPose(byte from, NetReader r)
        {
            var id = r.UShort(); var owner = _g.Find(r.UShort()); var clock = r.Double(); var at = r.Vector(); var ahead = r.Direction(); var up = r.Direction(); var v = r.Vector(); var aim = r.Direction(); var fires = r.Bool(); if (r.Bad || Far(at) || Far(v) || id < FirstShip) return;
            var s = _g.Find(id) as GunshipActor; if (!s) { if (!owner || id < _nextShip || _m.Over) return; _nextShip = (ushort)(id + 1); s = _m.Streaks.ShowShip(owner); s.Mirrored(at, Quaternion.LookRotation(ahead, up)); _g.Add(s, id); }
            s.Heard(clock, at, Quaternion.LookRotation(ahead, up), v, aim, fires);
        }
    }
}
