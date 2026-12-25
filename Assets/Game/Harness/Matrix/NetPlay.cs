using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// One of several games on this Mac that play together, started by Tools/netplay.py. Goes the way of a person: opens or finds a game, waits in the lobby, plays with AutoHands to the end screen, and on to the next match.
    ///   -hsNetRole host | guest, -hsNetNumber k (0 the host, 1 to N the guests), -hsNetPeople n (the host waits for so many, itself included)
    ///   -hsNetPlan "tdm@MP_Drydock;ffa@MP_Outpost": the matches, one after the other. -hsNetBots n: soldiers a side, people included. -hsNetScore, -hsNetTime: when a match is over
    ///   -hsNetLeave s: goes away s seconds after play has begun in the first match, by the menu's way. -hsNetLate 1: comes while a match runs and waits for the next one
    ///   -hsNetGrant s: the host gives every person mortar, gunship and recon in turn, one every s seconds; -hsNetNuke s: and the last guest the nuke, s seconds after play has begun
    ///   -hsNetLeaveIn class | countdown: the same while the class is picked, or during the countdown
    ///   -hsNetRubbish 1: this game feeds its own match with spoilt messages for 30 s; it must go on without an error
    ///   -hsNetArms gl6: every person has this gun too, three grenades and three flashes (the host and every second guest) or clouds of smoke, new ones every 10 s
    ///   -hsNetCrowd n: the host brings n pretend guests along (NetCrowd), for up to twelve people; -hsNetChurn s: every s seconds one of them goes away or falls silent, and comes in again
    ///   -hsNetFriends 1: the host puts everybody on its own side, against bots
    ///   -hsNetPictures n: so many pictures a match, and one of the table of players
    /// status.txt says where it is, for the tool. match0.tsv and so on is what this Mac believes (NetWatch).
    /// </summary>
    public sealed class NetPlay : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        ScenarioRunner _t; NetCrowd _crowd; int _number, _people; bool _host; IOnline Net => Online.Current; string[] _plan; string _last = "", _why = ""; // the last trouble: the menu searches again at once, and that wipes it

        static string Arg(string k, string d) => ScenarioRunner.Arg(k, d);
        static float Num(string k, float d) => float.Parse(Arg(k, d.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture);
        void Say(string s) { if (s == _last) return; _last = s; File.AppendAllText(Path.Combine(_t.OutDir, "status.txt"), $"{Time.realtimeSinceStartup:0.0} {s}\n"); _t.Log("NET " + s); }
        static IEnumerator Real(float s) { var end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
        IEnumerator Until(Func<bool> ok, float seconds, string what) { var end = Time.realtimeSinceStartup + seconds; while (!ok() && Time.realtimeSinceStartup < end) yield return null; if (!ok()) _t.Fail($"{what} ({seconds:0} s waited; state {Net?.State}, trouble \"{Net?.Trouble}\")"); }
        /// <summary>Not in a game of others any more. The menu may already be searching again.</summary>
        bool Out => Net.Role == NetRole.Solo;
        static bool InMenu => SceneManager.GetActiveScene().name == GameSession.MenuScene;

        MatchConfig Wanted(int i)
        {
            var p = _plan[i].Split('@'); var ffa = p[0] == "ffa"; var side = (int)Num("-hsNetBots", 6);
            return new MatchConfig { mode = p[0] switch { "ffa" => GameMode.FreeForAll, "snipers" => GameMode.SnipersOnly, _ => GameMode.TeamDeathmatch }, scene = p[1], friendlyBots = ffa ? 0 : side, enemyBots = ffa ? side * 2 : side, scoreLimit = (int)Num("-hsNetScore", ffa ? 15 : 40), timeLimit = Num("-hsNetTime", 240), difficulty = BotDifficulty.Regular };
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _host = Arg("-hsNetRole", "host") == "host"; _number = (int)Num("-hsNetNumber", 0); _people = (int)Num("-hsNetPeople", 2); _plan = Arg("-hsNetPlan", "tdm@MP_Drydock").Split(';', StringSplitOptions.RemoveEmptyEntries); Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None); Time.captureDeltaTime = 0;
            LoadingCard.Install(); GameSettings.Data.vsync = false; GameSettings.Data.fpsCap = (int)Num("-hsNetFps", 60); GameSettings.Save(); GameSettings.Data.trackpadIntroDone = true; Application.targetFrameRate = GameSettings.Data.fpsCap; UnityEngine.Random.InitState(1000 + _number * 77 + Environment.TickCount % 1000);
            yield return Real(1.5f); if (Net == null) { t.Fail("there is no Online.Current"); yield break; } Net.Changed += () => { if (Net.Trouble != "") _why = Net.Trouble; }; t.Expect(Net.Role == NetRole.Solo && Net.State == OnlineState.Off, "alone before anything is pressed"); Net.SetName(_host ? "Host" : "Guest " + _number); var address = Arg("-hsNetAddress", "127.0.0.1"); GameSession.Loadout = Classes.Get((_number * 2 + 1) % Classes.Defaults); GameSettings.Data.selectedClass = (_number * 2 + 1) % Classes.Defaults;
            var late = Num("-hsNetLate", 0) > 0; var first = 0;
            if (_host) { t.Expect(Net.Host(Wanted(0)), "the game opens"); Say("open"); if (Num("-hsNetCrowd", 0) is > 0 and var many) _crowd = NetCrowd.Come((int)many, address, Num("-hsNetChurn", 0)); yield return Until(() => Net.Seats.Count >= _people, 60, $"{_people} people in the lobby"); foreach (var s in Net.Seats) _t.Log($"seat {s.Id} {s.Name} {s.Team} {s.Ping} ms{(s.Host ? ", host" : "")}{(s.Me ? ", me" : "")}"); yield return Real(1f); }
            else
            {
                if (Num("-hsNetFind", 0) > 0) // Other tests on this Mac may have a game open too: only the one with our port is ours.
                { FoundGame Ours() => Net.Games.FirstOrDefault(g => g.Address == address); Net.Search(true); yield return Until(() => Ours() != null, 15, "the game shows up in the list by itself"); if (Ours() is { } g) _t.Log($"found \"{g.Name}\" at {g.Address}, {g.People} of {g.Room}, {g.Mode}, {(g.Running ? "running" : "open")}, same version {g.SameVersion}"); }
                for (var i = 0; i < 8 && Net.State != OnlineState.Lobby; i++) { Net.Join(address); var end = Time.realtimeSinceStartup + 6f; while (Net.State != OnlineState.Lobby && Net.State is not (OnlineState.Loading or OnlineState.Playing) && Time.realtimeSinceStartup < end && !(Net.State == OnlineState.Off && Net.Trouble != "")) yield return null; if (Net.State == OnlineState.Off) yield return Real(1f); }
                t.Expect(Net.State != OnlineState.Off, "in the lobby" + (Net.Trouble != "" ? ": " + Net.Trouble : "")); if (Net.State == OnlineState.Off) yield break; Say("lobby"); if (late) first = 1;
            }
            for (var i = first; i < _plan.Length; i++)
            {
                if (_host) { yield return Until(() => Net.Seats.Count >= (int)Num("-hsNetPeople" + i, 0), 60, "somebody new in the lobby"); if (_crowd) yield return Until(() => _crowd.In == (int)Num("-hsNetCrowd", 0), 30, "the whole crowd is in the lobby"); if (Num("-hsNetFriends", 0) > 0) foreach (var s in Net.Seats) Net.SetTeam(s.Id, Net.Me.Team); Net.SetConfig(Wanted(i)); yield return null; Net.Launch(); }
                var gone = false; yield return Play(i, () => gone = true); if (gone) yield break;
                if (Out) { Say("alone again"); yield break; }
                if (_host && i + 1 < _plan.Length) { yield return Real(3f); if (i % 2 == 1) { Net.ToLobby(); yield return Until(() => InMenu && Net.State == OnlineState.Lobby, 30, "everybody back in the lobby"); yield return Real(2f); } }
            }
            // The host closes last, so that nobody loses it while still writing.
            if (_crowd) { _t.Log(_crowd.Report()); _crowd.GoHome(); } Say("done"); if (_host) { yield return Until(() => Net.Seats.Count <= 1, 25, "the guests say goodbye"); Net.Leave(); yield return Until(() => InMenu, 20, "back at the menu"); } else { Net.Leave(); yield return Until(() => InMenu && Out, 20, "back at the menu"); } yield return Alone("at the end");
        }

        IEnumerator Alone(string when) { yield return Real(1.5f); _t.Expect(!Online.Active && NetBus.Current == null && Actor.Gate == null && Actor.All.Count == 0 && !MultiplayerMatch.Current, $"nothing of the others left {when}{(Online.Active ? ", still " + Online.Role : "")}{(NetBus.Current != null ? ", the bus" : "")}{(Actor.Gate != null ? ", the gate" : "")}{(Actor.All.Count > 0 ? $", {Actor.All.Count} actors" : "")}"); }

        IEnumerator Play(int i, Action left)
        {
            var before = MultiplayerMatch.Current; NetTap tap; var end = Time.realtimeSinceStartup + 150f; var map = _plan[i].Split('@')[1];
            // The tap has to be there before the match asks for the bus.
            while (Time.realtimeSinceStartup < end && !Out) { if (NetBus.Current != null && NetBus.Current is not NetTap) NetBus.Current = new NetTap(NetBus.Current); if (MultiplayerMatch.Current && MultiplayerMatch.Current != before) break; yield return null; }
            var m = MultiplayerMatch.Current; if (!m || m == before) { _t.Fail($"match {i} never loads (state {Net.State}, trouble \"{Net.Trouble}\")"); yield break; } tap = NetBus.Current as NetTap; if (tap == null) { _t.Fail("no bus in a match with others"); yield break; } tap.Restart(); tap.Learning = Num("-hsNetRubbish", 0) > 0;
            _t.Expect(m.Config.scene == map, $"the map is {m.Config.scene}, the plan says {map}"); var w = NetWatch.Begin(m, tap); Say($"match {i} loaded"); var notes = Path.Combine(_t.OutDir, $"match{i}.tsv");
            // The class, as a person picks it. If nobody asks, the match goes on without.
            yield return Until(() => !LoadingCard.Up, 90, "the loading card goes away"); if (Num("-hsNetPictures", 0) > 0) Capture.Glimpse(); /* the first picture makes the GPU programs, seconds long: not in the middle of play */ yield return Real(0.3f + _number * 0.4f); var kit = Classes.Get((_number * 2 + 1 + i) % Classes.Defaults); var early = i == 0 ? Arg("-hsNetLeaveIn", "") : "";
            if (early == "class") { yield return Real(1f); yield return Leaving(w, notes, left); yield break; }
            if (m) { if (MenuHost.I && MenuHost.I.Top != null) MenuHost.I.CloseAll(); m.RequestSpawn(kit); }
            if (early == "countdown") { yield return Until(() => !m || m.Phase == MatchPhase.Warmup, 60, "the countdown begins"); yield return Real(1.5f); yield return Leaving(w, notes, left); yield break; }
            yield return Until(() => !m || Out || m.Phase == MatchPhase.Playing, 60, "play begins"); if (!Out && (!m || m.Phase != MatchPhase.Playing)) { _t.Fail($"match {i} stays in {(m ? m.Phase.ToString() : "nothing")}"); w.End(notes); yield break; } if (!Out) Say($"match {i} playing");
            var began = Time.realtimeSinceStartup; var rubbish = 0; var arms = Arg("-hsNetArms", ""); var armed = 0f; var leave = i == 0 ? Num("-hsNetLeave", 0) : 0; var pictures = (int)Num("-hsNetPictures", 0); var shots = 0; var board = false; var next = began + 8f; AutoHands hands = null; Actor me = null; var died = -1f; var limit = began + Num("-hsNetTime", 240) + 60f; var used = 0f; var replay = m ? m.GetComponent<Replay>() : null; bool cam = false, final = false; var slow = 1f;
            while (m && m.Phase == MatchPhase.Playing && !Out && Time.realtimeSinceStartup < limit)
            {
                if (replay.Playing) { if (m.ResultTitle == "") cam = true; else { final = true; slow = Mathf.Min(slow, Time.timeScale); } }
                var now = Time.realtimeSinceStartup; if (Local.Actor is PlayerActor p && (me != p || hands == null)) { me = p; p.Source = hands = new AutoHands(); hands.Forget(); }
                if (me) { if (!me.IsAlive && died < 0) died = now; else if (me.IsAlive && died >= 0) { died = -1; hands.Forget(); } if (died >= 0 && now - died > 9f && m.ResultTitle == "") { w.Note("X", $"dead for 9 s\t{me.NetId}\twithout coming back"); died = now; } }
                if (MenuHost.I && MenuHost.I.Top != null && MenuHost.I.Top is not EndScreen) MenuHost.I.CloseAll();
                if (arms != "" && me && me.IsAlive && now > armed) { armed = now + 10f; var pl = Local.Player; var gun = WeaponCatalog.Get(arms); if (gun && !pl.HasWeapon(arms)) pl.GiveWeapon(gun); pl.RefillAmmo(true); pl.SetGrenades(LethalType.Frag, 3, _number % 2 == 0 ? TacticalType.Flash : TacticalType.Smoke, 3); }
                if (_host) Give(m, now - began); else if (Num("-hsNetGrant", 0) > 0) Flak(me);
                if (me && me.IsAlive && now > used) { used = now + 1f; for (var k = 0; k < 4; k++) if (m.Streaks.IsReady(me, k)) { w.Note("U", $"{me.NetId}\t{k}\t{(m.Streaks.Use(me, k, null) ? 1 : 0)}"); used = now + 4f; break; } }
                if (shots < pictures && now > next && me && me.IsAlive && (Someone(me) || now > next + 12f)) { next = now + 20f; w.Note("D", "picture"); _t.Shot($"match{i}_{shots++}", null, 1152, 745); }
                if (pictures > 0 && !board && now - began > 25f) { board = true; w.Note("D", "picture"); UiRoot.I.Board.Forced = true; yield return Real(0.5f); _t.Shot($"match{i}_table", null, 1728, 1117); UiRoot.I.Board.Forced = false; }
                if (leave > 0 && now - began > leave) { yield return Leaving(w, notes, left); yield break; }
                if (tap.Learning && now > began + 5f && now < began + 35f) for (var k = 0; k < 4; k++) rubbish += tap.Rubbish(_host ? (byte)UnityEngine.Random.Range(1, 6) : (byte)1, now > began + 30f);
                yield return null;
            }
            if (Out || !m) { w.Note("Z", "cut off: " + _why); w.End(notes); _t.Log($"the match went away: \"{_why}\""); _t.Expect(_why != "", "the reason is told"); yield return Until(() => InMenu, 20, "back at the menu when the host is gone"); yield return Alone("when the host is gone"); Say("cut off"); yield break; }
            _t.Expect(m.Phase == MatchPhase.Ended, $"match {i} ends ({m.Phase}, {m.ScoreOf(Team.Alpha)} to {m.ScoreOf(Team.Bravo)} of {m.ScoreLimit}, {m.TimeLeft:0} s left)"); Say($"match {i} over"); yield return Real(1.2f); if (pictures > 0) _t.Shot($"match{i}_end", null, 1152, 745);
            _t.Log($"kill cam {(cam ? "seen" : "never")}, last kill replayed {(final ? $"yes, slowed to {slow:0.00}" : "NO")}, time {Time.timeScale:0.00} at the end screen"); if (tap.Learning) _t.Log($"{rubbish} spoilt messages swallowed"); else _t.Expect(final && Time.timeScale == 1f, "the last kill is shown again, then time runs as usual");
            if (hands != null) _t.Log($"walked {hands.Walked:0} m, stuck {hands.Stuck}; {w.Kills} kills seen, {w.Claimed} hits claimed, {w.Confirmed} confirmed"); w.End(notes); Say($"match {i} written");
        }

        float _flak;
        /// <summary>With killstreaks about: a guest fires at enemy gunships until they fall. The scripted hands never look up.</summary>
        void Flak(Actor me)
        {
            var w = WeaponCatalog.Get("lmg"); if (!me || !me.IsAlive || !w || Time.time < _flak) return; _flak = Time.time + Mathf.Max(0.1f, w.ShotInterval) * 1.1f; var eye = me.EyePosition;
            foreach (var a in Actor.All) { if (a is not GunshipActor || !a.IsAlive || !me.IsHostileTo(a)) continue; var way = a.BodyCenter - eye; if (way.magnitude > w.maxRange || Physics.Raycast(eye, way.normalized, way.magnitude - 6f, Layers.SightMask, QueryTriggerInteraction.Ignore)) continue; Ballistics.Fire(new Shot { Shooter = me, Weapon = w, Origin = eye, Direction = way.normalized, VisualOrigin = eye, ShotId = Ballistics.NextShotId(), DamageMul = 1f }); GameEvents.RaiseShot(new ShotEvent { Shooter = me, Weapon = w, Origin = eye, Direction = way.normalized }); return; }
        }
        int _given; bool _nuked;
        void Give(MultiplayerMatch m, float t)
        {
            var every = Num("-hsNetGrant", 0); var nuke = Num("-hsNetNuke", 0); if (every <= 0 && nuke <= 0) return; var people = m.Everyone.Where(a => a.IsPerson && a.IsAlive).OrderByDescending(a => a.NetId).ToArray(); if (people.Length == 0) return;
            if (every > 0 && t > every * (_given + 1)) { var a = people[_given % people.Length]; var k = new[] { 1, 2, 0 }[_given / people.Length % 3]; _given++; _t.Log($"streak {k} for {a.NetId}"); m.Streaks.Grant(a, k); }
            if (nuke > 0 && !_nuked && t > nuke) { _nuked = true; _t.Log($"nuke for {people[0].NetId}"); m.Streaks.Grant(people[0], 3); }
        }

        IEnumerator Leaving(NetWatch w, string notes, Action left)
        {
            Say("leaving"); w.Note("Z", "leaves"); w.End(notes); left(); Net.Leave(); yield return Until(() => InMenu && Out, 20, "back at the menu after leaving"); yield return Alone("after leaving"); Say("left");
        }

        /// <summary>Is somebody in the picture, near and not behind a wall?</summary>
        static bool Someone(Actor me) => Actor.All.Any(a => a && a != me && a.IsAlive && (a.transform.position - me.transform.position).sqrMagnitude < 900f && Vector3.Angle(me.AimDirection, a.BodyCenter - me.EyePosition) < 28f && !Physics.Linecast(me.EyePosition, a.BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore));
    }
}
