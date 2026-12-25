using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Plays the game the way a person would, menu to end screen and back, in the built app. What to play is a list:
    ///   -hsPlan "tdm@MP_Drydock;dom@MP_Outpost;quit@MP_Drydock;soak@MP_Drydock:10;zm@ZM_Blackridge:15;range@Practice_Range"
    /// Kinds: tdm ffa dom snipers gun (a full match), clock (a match that ends on time), quit (leave in every phase), soak (matches in a row), zm (buys everything on the map, then plays rounds), shop (only the buying), range,
    /// trap (can a person get out of this spot? "trap@ZM_Blackridge:-7/0.2/14.5"),
    /// strip (every single picture from death to the next life and through the end of a match, small, numbered: a flash or a wrong view for one picture shows in it),
    /// mem (what sits in memory at the menu, in play and after; takes no pictures, because those need memory too),
    /// perf (frame times in a full match or against a full house; needs -hsFixed 0 and a quiet Mac).
    /// Every change of scene goes through the loading card, as in real play: LOAD lines say how long a person waits, MENU lines what is still in memory at the menu.
    /// first and tour (the first two minutes of a newcomer, and everything there is, both really drawn: MatrixFirst.cs).
    /// -hsScore 25 shortens matches, -hsFixed 60 runs game time as fast as the Mac allows. Tools/matrix.sh runs it and collects the table.
    /// </summary>
    public partial class Matrix : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        ScenarioRunner _t; MatrixWatch _w; string _tag; int _nth; readonly List<string> _rows = new(); readonly List<string> _wrong = new(); int _score; float _playSince, _menu; Dictionary<string, int> _had; bool _blind; readonly HashSet<string> _cards = new();

        public override IEnumerator Run(ScenarioRunner t)
        {
            GameEvents.PhaseChanged += p => { if (p == MatchPhase.Playing) _playSince = Time.time; }; _t = t; Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None); _w = MatrixWatch.Create(); LoadingCard.Install(); _score = int.Parse(ScenarioRunner.Arg("-hsScore", "0")); var step = float.Parse(ScenarioRunner.Arg("-hsFixed", "0"), System.Globalization.CultureInfo.InvariantCulture); if (step > 0) Time.captureDeltaTime = 1f / step;
            
            // In real time the game runs at a player's 120 frames a second, otherwise as fast as it can. Through the settings, because the game applies them again after every save.
            GameSettings.Data.vsync = false; GameSettings.Data.fpsCap = step > 0 ? 0 : 120; GameSettings.Save(); GameSettings.Data.trackpadIntroDone = false; GameSettings.Data.zmBestRound = GameSettings.Data.zmBestScore = 0; GameSettings.Data.zmRecords.Clear(); GameSettings.Data.classes.Clear(); GameSettings.Data.selectedClass = 0;
            t.Expect(!GameSettings.Persist, "the owner's settings are not written"); _blind = ScenarioRunner.Arg("-hsPlan", "").Contains("mem@") || StandInScreen.On; yield return Real(1.5f); t.Expect(MenuHost.I && MenuHost.I.Showing<MainMenu>(), "main menu opens"); yield return Settled(); var bare = Textures; var maps = MapCatalog.Instance; yield return Settled(); _menu = Textures; _had = Held.Now(); _t.Log($"MENU at the start: {bare:0} MB of textures, {_menu:0} with the pictures of {(maps ? maps.maps.Length : 0)} maps, which belong to the menu and stay from the first look at the page Multiplayer on; {MemoryCensus.Short}"); Look("menu_title");
            foreach (var item in ScenarioRunner.Arg("-hsPlan", "tdm@MP_Drydock").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = item.Trim().Split('@'); var where = p[1].Split(':'); var n = where.Length > 1 && int.TryParse(where[1], out var given) ? given : 0; _tag = $"{_nth:00}_{p[0]}_{where[0].Replace("MP_", "").Replace("ZM_", "")}"; _wrong.Clear(); _w.Stage = _tag; _w.ResetFrames(); _w.ResetPlaces(); var errors = _w.ErrorCount; var began = Time.realtimeSinceStartup; t.Log("======== " + _tag);
                yield return Guard(p[0] switch { "quit" => where[0].StartsWith("ZM_") ? QuitZombies(where[0]) : QuitEverywhere(where[0]), "soak" => Soak(where[0], Mathf.Max(2, n)), "zm" => Night(where[0], Mathf.Max(3, n)), "shop" => Shop(where[0]), "range" => Range(where[0]), "perf" => Perf(where[0], Mathf.Max(6, n)), "mem" => Census(where[0]), "trap" => Trap(where[0], where[1]), "strip" => Strip(where[0]), "first" => First(where[0], false), "tour" => First(where[0], true), _ => Versus(Mode(p[0]), where[0], p[0] == "clock") });
                Time.timeScale = 1f; if (SceneManager.GetActiveScene().name != GameSession.MenuScene) { GameSession.ToMenu(); yield return Arrive(); yield return Real(1f); } if (_w.ErrorCount > errors) Bad($"{_w.ErrorCount - errors} errors in the log"); yield return Given();
                var row = $"{(_wrong.Count == 0 ? "PASS" : "FAIL")}|{_tag}|{(Time.realtimeSinceStartup - began) / 60f:0.0} min|{string.Join("; ", _wrong)}"; _rows.Add(row); t.Log("ROW " + row); File.WriteAllLines(Path.Combine(t.OutDir, "rows.txt"), _rows); _nth++;
            }
            foreach (var e in _w.Errors) t.Log("ERR " + e);
        }

        /// <summary>
        /// What is still in memory at the menu when nobody holds the match any more, this test included: as long as an item runs, it knows the match and with it every gun and soldier.
        /// When it is too much, or always with -hsHeld 1, the log names who holds how many megabytes of what was not there at the start.
        /// </summary>
        IEnumerator Given()
        {
            _reach = null; _w.ResetPlaces(); yield return Settled(); var more = Textures - _menu; _t.Log($"MENU after {_tag}: {Textures:0} MB of textures, {more:+0;-0;0} MB, {MemoryCensus.Short}");
            if (more > Allowed) Bad($"{more:0} MB more textures at the menu than at the start, {Allowed} allowed"); else if (ScenarioRunner.Arg("-hsHeld", "") != "1") yield break;
            foreach (var l in Held.Textures(_had)) _t.Log("held: " + l); foreach (var l in Held.Report(12)) _t.Log("gone, but held: " + l);
        }
        /// <summary>Draws a few frames, as the real game does all the time, and gives back what nobody holds.</summary>
        static IEnumerator Settled() { for (var i = 0; i < 4; i++) { Capture.Glimpse(); yield return null; } GC.Collect(); yield return Resources.UnloadUnusedAssets(); yield return null; }
        /// <summary>Megabytes a whole evening of matches may leave at the menu: small sheets that stay once they are loaded.</summary>
        const int Allowed = 30;

        // ---------------------------------------------------------------- helpers

        static GameMode Mode(string k) => k switch { "ffa" => GameMode.FreeForAll, "dom" => GameMode.Domination, "snipers" => GameMode.SnipersOnly, "gun" => GameMode.GunGame, _ => GameMode.TeamDeathmatch };
        void Bad(string what) { _wrong.Add(what); _t.Fail($"[{_tag}] {what}"); }
        bool Check(bool ok, string what) { if (!ok) Bad(what); else _t.Log("pass " + what); return ok; }
        /// <summary>Waits as long as a person would, also while the game is paused. With a fixed step that is a number of frames: on a fast Mac a real second would be a minute of the match.</summary>
        static IEnumerator Real(float s) { if (Time.captureDeltaTime > 0f) { for (var f = 0f; f < s; f += Time.captureDeltaTime) yield return null; yield break; } var end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
        /// <summary>Waits for something in game seconds; a minute of standing still in real time also ends it.</summary>
        IEnumerator Until(Func<bool> ok, float seconds, string what)
        {
            var end = Time.time + seconds; var real = Time.realtimeSinceStartup + Mathf.Max(60f, seconds * 6f); while (!ok() && Time.time < end && Time.realtimeSinceStartup < real) yield return null; Check(ok(), what);
        }
        /// <summary>An exception fails this item, not the whole run.</summary>
        IEnumerator Guard(IEnumerator run)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(run); var limit = Time.realtimeSinceStartup + 60 * float.Parse(ScenarioRunner.Arg("-hsItemMinutes", "25"));
            while (stack.Count > 0)
            {
                object cur; try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } cur = stack.Peek().Current; } catch (Exception e) { Debug.LogException(e); Bad("script stopped: " + e.Message); yield break; }
                if (cur is IEnumerator nested) stack.Push(nested); else yield return cur; if (Time.realtimeSinceStartup > limit) { Bad("took too long, given up"); yield break; }
            }
        }
        /// <summary>A picture of this moment; with all, also at the smallest and the largest screen we care about, once per run. The largest goes without anti-aliasing: with it, one picture took 3 GB.</summary>
        void Look(string name, bool all = false)
        {
            if (_blind) return; _w.Skip(); var n = (_tag ?? "00") + "_" + name; _t.Shot(n); if (!all || _nth > 0) return; _t.Shot(n + "_1280", null, 1280, 800);
            var urp = QualitySettings.renderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset; var aa = urp ? urp.msaaSampleCount : 1; if (urp) urp.msaaSampleCount = 1; _t.Shot(n + "_3456", null, 3456, 2234); if (urp) urp.msaaSampleCount = aa;
        }

        /// <summary>A picture of a place from outside, with whoever is there.</summary>
        void Beside(Vector3 at, string name)
        {
            var eye = at + Vector3.up * 1.2f; var best = eye; var most = 0f; for (var i = 0; i < 8; i++) { var d = (Quaternion.Euler(0, i * 45f, 0) * Vector3.forward * 4.5f + Vector3.up * 1.3f); var free = Physics.SphereCast(eye, 0.15f, d.normalized, out var h, d.magnitude, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.distance : d.magnitude; if (free > most) { most = free; best = eye + d.normalized * (free - 0.1f); } }
            var c = new GameObject("Beside").AddComponent<Camera>(); c.enabled = false; c.nearClipPlane = 0.05f; c.fieldOfView = 60; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true; c.transform.SetPositionAndRotation(best, Quaternion.LookRotation(eye - Vector3.up * 0.3f - best)); _w.Skip(); _t.Shot((_tag ?? "00") + "_" + name, c); Object.Destroy(c.gameObject);
        }

        IEnumerator Click(string name)
        {
            MenuEntry e = null; var end = Time.realtimeSinceStartup + 5f; while (Time.realtimeSinceStartup < end) { var top = MenuHost.I.Top; e = top?.Root ? top.Root.GetComponentsInChildren<MenuEntry>().FirstOrDefault(x => x.name == name && x.IsInteractable()) : null; if (e) break; yield return null; }
            if (!e) { Bad($"no button \"{name}\" on {MenuHost.I.Top?.GetType().Name ?? "an empty screen"}"); yield break; } e.Focus(); yield return null; ExecuteEvents.Execute(e.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler); var pressed = Time.realtimeSinceStartup; yield return null; yield return Arrive(pressed);
        }
        /// <summary>Behind the loading card, if it is up, until a person sees the new scene. One picture of the card per destination.</summary>
        IEnumerator Arrive(float pressed = 0)
        {
            if (!LoadingCard.Up) yield break; if (pressed <= 0) pressed = Time.realtimeSinceStartup; var to = GameSession.Config.scene; if (!_blind && _nth == 0 && _cards.Add(SceneManager.GetActiveScene().name + to)) Look("card" + _cards.Count);
            // In real time, whatever the step: loading is work for the Mac, and hundreds of empty frames of a sixtieth each would use up the 25 seconds a match waits for a class.
            var step = Time.captureDeltaTime; Time.captureDeltaTime = 0; while (LoadingCard.Up && Time.realtimeSinceStartup - pressed < 90f) yield return null; Time.captureDeltaTime = step; Check(!LoadingCard.Up, "the loading card goes away"); _t.Log($"LOAD {SceneManager.GetActiveScene().name}: {Time.realtimeSinceStartup - pressed:0.0} s from the press to the picture");
        }
        static float Textures => Texture.currentTextureMemory / 1048576f;
        IEnumerator ToMainMenu()
        {
            var h = MenuHost.I; if (SceneManager.GetActiveScene().name != GameSession.MenuScene) { GameSession.ToMenu(); yield return Arrive(); yield return Real(0.8f); } h.Page<MainMenu>().Begin(); yield return Real(0.2f); if (h.Showing<IntroOffer>()) { Look("intro_offer"); yield return Click("Not now"); } for (var i = 0; i < 6 && !h.Showing<MainMenu>(); i++) { h.Back(); yield return Real(0.1f); }
            Check(h.Showing<MainMenu>(), "at the main menu"); yield return Real(0.3f);
        }
        /// <summary>The Zombies page with this map picked. A second press on the picked one would start it.</summary>
        IEnumerator Nights(string map)
        {
            yield return Click("Zombies"); if (!Play.Maps(true).Any(m => m.scene == map)) { Bad(map + " is not on the menu"); yield break; }
            if (MenuHost.I.Page<ZombiesScreen>().Chosen != map) yield return Click(map); Check(MenuHost.I.Page<ZombiesScreen>().Chosen == map, "picked " + map);
        }
        static bool In(string scene) => SceneManager.GetActiveScene().name == scene;

        /// <summary>Nothing of a match may survive it, and memory must not climb.</summary>
        IEnumerator Clean(string after)
        {
            yield return Real(0.6f); int Left<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include).Length; Check(MenuHost.I.Showing<MainMenu>(), "main menu after " + after);
            var left = Left<MultiplayerMatch>() + Left<BotActor>() + Left<PlayerActor>() + Left<GunshipActor>() + Left<ZombiesMode>() + Left<ZombieActor>(); Check(left == 0 && Match.Current == null && Actor.All.Count == 0, $"nothing left of the match after {after}{(left + Actor.All.Count > 0 ? $" ({left} objects, {Actor.All.Count} actors)" : "")}"); Check(Mathf.Approximately(Time.timeScale, 1f), "time runs normally after " + after); Check(!HudState.Visible && !UiRootBusy(), "no HUD over the menu after " + after);
        }
        static bool UiRootBusy() => HudRoot.I && HudRoot.I.Canvas.enabled;
        float Memory(string when)
        {
            GC.Collect(); var managed = GC.GetTotalMemory(true) / 1048576f; var native = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576f; int N<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length;
            _t.Log($"memory {when}: footprint {MemoryCensus.Footprint:0} MB, managed {managed:0} MB, native {native:0} MB, objects {N<GameObject>()}, materials {N<Material>()}, meshes {N<Mesh>()}, textures {N<Texture>()}, clips {N<AudioClip>()}"); return managed + native;
        }

        // ---------------------------------------------------------------- multiplayer

        void OnePlayer() { var n = Object.FindObjectsByType<PlayerActor>(FindObjectsInactive.Include).Length; Check(n == 1, $"one player in the scene ({n})"); }
        AutoHands Take() { var me = Local.Actor as PlayerActor; if (!me) return null; var h = new AutoHands(); me.Source = h; h.Forget(); return h; }

        IEnumerator StartFromMenu(GameMode mode, string map, int score, float time)
        {
            yield return ToMainMenu(); yield return Click("Multiplayer"); Check(MenuHost.I.Showing<PlayScreen>(), "multiplayer page"); yield return Click(Play.ModeName(mode)); if (Play.Maps(false).Any(m => m.scene == map)) yield return Click(map); else { Bad(map + " is not on the menu"); Play.Last.scene = map; }
            var c = Play.Last; Check(c.mode == mode && c.scene == map, $"menu set {c.mode} on {c.scene}"); c.friendlyBots = mode is GameMode.FreeForAll or GameMode.GunGame ? 0 : 5; c.enemyBots = c.friendlyBots == 0 ? 11 : 6; c.difficulty = (BotDifficulty)(_nth % 4); if (score > 0 && mode != GameMode.GunGame) c.scoreLimit = score; c.timeLimit = time > 0 ? time : 600; // the menu remembers the last match, this test must not
            yield return Real(0.3f); Look("setup"); yield return Click("Start"); yield return Until(() => In(map) && Match.Current != null, 30, "match loads"); yield return Real(0.3f);
        }
        /// <summary>Class picker to the first second of play.</summary>
        IEnumerator Deploy(int slot, bool look)
        {
            var m = Match.Current; if (m == null) yield break;
            if (m.Mode != GameMode.GunGame) { yield return Until(() => MenuHost.I.Showing<ClassPicker>(), 5, "class picker opens"); yield return Real(0.4f); if (look) Look("classes", true); Check(m.Phase == MatchPhase.Loading, "match waits for a class"); yield return Click("Class " + (slot % 5 + 1)); }
            yield return Until(() => Match.Current?.Phase == MatchPhase.Warmup && Local.Actor && Local.Actor.IsAlive, 5, "alive, counting down"); yield return new WaitForSeconds(2f); if (look) Look("countdown"); var at = Local.Actor ? Local.Actor.transform.position : default; yield return Until(() => Match.Current?.Phase == MatchPhase.Playing, 8, "play begins"); Check(Local.Actor && (Local.Actor.transform.position - at).magnitude < 0.5f, "held in place until then");
            Check(HudState.Visible && HudState.Weapon, "HUD up, gun in hand: " + (HudState.Weapon ? HudState.Weapon.id : "none")); OnePlayer();
        }
        IEnumerator PauseTest()
        {
            var h = MenuHost.I; var left = Match.Current.TimeLeft; h.Open<PauseMenu>(); h.Pause(true); yield return Real(0.4f); var where = Actor.All.Where(a => a).ToDictionary(a => a, a => a.transform.position); yield return Real(0.8f); Look("pause", true); var moved = where.Count(k => k.Key && (k.Key.transform.position - k.Value).magnitude > 0.02f); Check(Time.timeScale == 0f && moved == 0, $"pause holds everyone still ({moved} moved)"); Check(left - Match.Current.TimeLeft < 0.5f, "and the clock"); yield return Click("Settings"); Check(h.Showing<SettingsScreen>(), "settings open over the match"); yield return Real(0.3f); Look("pause_settings"); h.Back(); yield return null; yield return Click("Resume"); yield return Real(0.2f); Check(Time.timeScale > 0f && h.Top == null && !UiState.MenuOpen, "resumes");
        }
        IEnumerator Leave(string during)
        {
            var h = MenuHost.I; if (h.Top == null)
            {
                var speed = Time.timeScale; h.Open<PauseMenu>(); h.Pause(true); yield return Real(0.3f); var held = Time.time; yield return Real(0.2f); Check(Time.timeScale == 0f && Time.time == held, "pause holds during " + during); h.Back(); yield return null; yield return null; yield return null; Check(Time.time > held && Time.timeScale > 0f, $"goes on after a pause during {during} (speed {speed:0.00}, now {Time.timeScale:0.00})");
            }
            if (h.Top == null) { h.Open<PauseMenu>(); h.Pause(true); } yield return Real(0.2f); if (h.Showing<EndScreen>()) yield return Click("Main menu"); else { yield return Click("Leave"); if (!In(GameSession.MenuScene)) yield return Click("Yes"); } yield return Real(0.5f); yield return Clean("leaving during " + during);
        }

        IEnumerator Versus(GameMode mode, string map, bool clock)
        {
            yield return StartFromMenu(mode, map, clock ? 100 : _score, clock ? 60 : 0); if (Match.Current == null) yield break; _w.ResetPlaces(); var bots = new GameObject("Watch").AddComponent<MatchWatch>(); yield return Deploy(_nth, true); if (Match.Current?.Phase != MatchPhase.Playing) yield break;
            var m = MultiplayerMatch.Current; var hands = Take(); var me = Local.Actor; var replay = m.GetComponent<Replay>(); var start = Time.time; var deaths = 0; var shots = 0; _w.ResetFrames();
            if (mode == GameMode.Domination) hands.Goal = () => { Vector3? best = null; var d = 1e9f; foreach (var f in m.Objectives) if (f.Owner != me.Team) { var s = (f.Position - me.transform.position).sqrMagnitude; if (s < d) { d = s; best = f.Position; } } return best; };
            var paused = false; var board = false; var streaked = 0; var died = -1f; var camSeen = false; var limit = Time.time + (m.Config.timeLimit > 0 ? m.Config.timeLimit : 900) + 60f; var next = Time.time + 6f; var owners = new HashSet<string>(); float slowest = 0; var held = 0;
            while (m && m.Phase == MatchPhase.Playing && Time.time < limit)
            {
                // First of all, before anything below waits: else two deaths with a short life between them, during the 3.4 s after a mortar strike, count as one long one.
                if (!me.IsAlive && died < 0) { died = Time.time; deaths++; camSeen = false; } else if (me.IsAlive && died >= 0) { slowest = Mathf.Max(slowest, Time.time - died); died = -1; hands.Forget(); }
                var age = Time.time - start; if (bots.Stuck > held) { held = bots.Stuck; foreach (var b in BotWorld.Instance.Bots) if (b.IsAlive && bots.Notes.Count > 0 && bots.Notes[^1].StartsWith("stuck " + b.name + " ")) { _t.Log($"STUCK {b.DisplayName} at {b.transform.position:0.00}, {b.Brain.Goal}, wants to reach {b.Motor.Goal:0.00}, {b.Motor.Remaining:0.0} m to go, blocked {b.Motor.Blocked}, climbing {b.Motor.Climbing}"); if (held <= 3) Beside(b.transform.position, "stuck" + held); } }
                foreach (var f in m.Objectives) if (f.Owner != Team.None) owners.Add(f.Label + f.Owner);
                if (Time.time > next && shots < 3 && me.IsAlive) { next = Time.time + 25f; Look("play" + shots, shots == 0); shots++; }
                if (!paused && age > 12f && me.IsAlive) { paused = true; yield return PauseTest(); }
                if (!board && age > 19f) { board = true; UiRoot.I.Board.Forced = true; yield return new WaitForSeconds(0.4f); Look("scoreboard", true); UiRoot.I.Board.Forced = false; if (!m) break; }
                if (me.IsAlive && age > 25f + streaked * 12f && streaked < m.Rules.StreaksAllowed - 1) { m.Streaks.Grant(me, streaked); var ok = m.Streaks.Use(me, streaked, me.transform.position + me.AimDirection * 25f); Check(ok, "killstreak " + streaked + " answers"); yield return new WaitForSeconds(streaked == 1 ? 3.4f : 1.5f); if (m && m.Phase == MatchPhase.Playing) Look("streak" + streaked); streaked++; }
                if (died >= 0 && !camSeen && replay.Playing && Time.time - died > 1.3f) { camSeen = true; if (deaths <= 2) Look("killcam" + deaths); }
                if (died >= 0 && Time.time - died > 12f && m.ResultTitle == "") { Bad("dead for 12 s without coming back"); break; }
                if (m.ResultTitle.Length > 0 && replay.Playing) { if (!owners.Contains("final")) { owners.Add("final"); yield return new WaitForSeconds(0.5f); Look("finalkill"); } }
                yield return null;
            }
            if (!m) { Bad("the match vanished"); yield break; }
            _t.Log($"play lasted {Time.time - start:0} s of game time; game logic only, nothing is drawn: {_w.Frames()}"); Check(m.Phase == MatchPhase.Ended, "the match ends"); if (m.Phase != MatchPhase.Ended) { _t.Log($"score {m.ScoreOf(Team.Alpha)}-{m.ScoreOf(Team.Bravo)} of {m.ScoreLimit}, time left {m.TimeLeft:0}"); yield return Leave("a match that never ended"); yield break; }
            bots.Report(_t); Check(bots.Stuck == 0, $"bots stuck {bots.Stuck}"); Check(bots.Kills > 5, $"{bots.Kills} kills"); Check(bots.FairSpawns, $"nobody comes back in an enemy's face ({bots.Faced.Bad} of {bots.Faced.All} did)"); Check(_w.Outside == 0 && _w.InWall == 0, $"everybody inside the map ({_w.Spawns} spawns, {_w.Outside} outside, {_w.InWall} in something)"); foreach (var p in _w.Places) _t.Log("  place: " + p); Check(slowest < 7f, $"slowest respawn {slowest:0.0} s");
            _t.Log($"player: {me.Stats.Kills} kills, {me.Stats.Deaths} deaths, walked {hands.Walked:0} m, stuck {hands.Stuck}"); foreach (var n in hands.Notes) _t.Log("  " + n); Check(hands.Stuck <= 1, $"player's path was clear (stuck {hands.Stuck})"); Check(hands.Walked > 40f, "the player got around"); if (mode == GameMode.Domination) Check(owners.Count(o => o.StartsWith("A") || o.StartsWith("B") || o.StartsWith("C")) >= 3, "flags taken: " + string.Join(" ", owners));
            if (clock) Check(m.TimeLeft <= 0.1f && Time.time - _playSince is > 59 and < 80, $"ended on the clock, {Time.time - _playSince:0} s after play began with a limit of 60 (the final replay is in that)"); else if (mode is GameMode.TeamDeathmatch or GameMode.SnipersOnly or GameMode.Domination) { int a = m.ScoreOf(Team.Alpha), b = m.ScoreOf(Team.Bravo); var onScore = a >= m.ScoreLimit || b >= m.ScoreLimit; var played = Time.time - _playSince; Check(onScore || m.Config.timeLimit > 0 && played >= m.Config.timeLimit, $"decided by the {(onScore ? "score" : "clock")}: {a}-{b} of {m.ScoreLimit} after {played:0} s"); Check(m.ResultTitle == (a > b ? "VICTORY" : a < b ? "DEFEAT" : "DRAW"), "right result: " + m.ResultTitle); }
            yield return Until(() => MenuHost.I.Showing<EndScreen>(), 3, "end screen"); yield return Real(2.6f); Look("end", true); Check(Mathf.Approximately(Time.timeScale, 1f), "time back to normal");
            if (_nth % 3 == 2) { yield return Click("Main menu"); yield return Clean("the end screen"); yield break; }
            // Straight into another one, and leave that.
            var again = _nth % 3 == 0 || Play.Next == null; var to = again ? map : Play.Next.scene; yield return Click(again ? "Play again" : "Next map"); yield return Until(() => In(to) && Match.Current is { Phase: MatchPhase.Loading or MatchPhase.Warmup }, 30, again ? "rematch loads" : "next map loads: " + to); Check(Match.Current is { } fresh && fresh.ScoreOf(Team.Alpha) + fresh.ScoreOf(Team.Bravo) == 0, "scores start again"); yield return Real(0.3f); yield return Deploy(_nth + 1, false); Take(); yield return new WaitForSeconds(5f); Check(Match.Current?.Mode == mode && BotWorld.Instance.Bots.Count == 11, "same rules, eleven bots"); Look("second"); yield return Leave("the second match");
        }

        // ---------------------------------------------------------------- leaving, and leaving again

        IEnumerator QuitEverywhere(string map)
        {
            var plan = new (string what, GameMode mode)[] { ("the class picker", GameMode.TeamDeathmatch), ("the countdown", GameMode.Domination), ("play", GameMode.FreeForAll), ("death", GameMode.SnipersOnly), ("the kill cam", GameMode.TeamDeathmatch), ("every killstreak", GameMode.Domination), ("the last slow motion", GameMode.TeamDeathmatch), ("a restart from the slow motion", GameMode.TeamDeathmatch), ("the final replay", GameMode.TeamDeathmatch), ("the end screen", GameMode.GunGame) };
            foreach (var (what, mode) in plan)
            {
                _w.Stage = _tag + " " + what; yield return StartFromMenu(mode, map, 0, 0); if (Match.Current == null) continue; var m = MultiplayerMatch.Current; if (what == "the class picker") { yield return Until(() => MenuHost.I.Showing<ClassPicker>(), 5, "picker"); MenuHost.I.Open<PauseMenu>(); yield return Leave(what); continue; }
                if (what == "the countdown") { yield return Until(() => MenuHost.I.Showing<ClassPicker>(), 5, "picker"); yield return Click("Class 2"); yield return new WaitForSeconds(1.5f); yield return Leave(what); continue; }
                yield return Deploy(1, false); Take(); yield return new WaitForSeconds(3f); var me = Local.Actor; var replay = m.GetComponent<Replay>();
                void Hurt(Actor a, Actor by) { a.Invulnerable = false; a.ApplyDamage(new DamageInfo { Amount = 900, Attacker = by, Weapon = by.CurrentWeapon ? by.CurrentWeapon : WeaponCatalog.Get("longbow"), Type = DamageType.Bullet, Zone = HitZone.Head, Point = a.BodyCenter, Direction = (a.BodyCenter - by.EyePosition).normalized, Distance = 20, Force = 40 }); }
                Actor Foe() => Actor.All.FirstOrDefault(a => a.IsAlive && a is BotActor && a.IsHostileTo(me));
                switch (what)
                {
                    case "death": Hurt(me, Foe()); yield return new WaitForSeconds(0.15f); break;
                    case "the kill cam": Hurt(me, Foe()); yield return Until(() => replay.Playing, 3, "kill cam runs"); yield return new WaitForSeconds(0.4f); break;
                    case "every killstreak": for (var i = 0; i < 4; i++) m.Streaks.Use(me, i, me.transform.position + Vector3.forward * 15f); yield return new WaitForSeconds(4f); break;
                    case "the last slow motion": Hurt(Foe(), me); m.Win(me); yield return new WaitForSeconds(0.2f); Check(Time.timeScale < 0.9f, "slow motion is on"); break;
                    case "a restart from the slow motion":
                        Hurt(Foe(), me); m.Win(me); yield return new WaitForSeconds(0.2f); MenuHost.I.Open<PauseMenu>(); MenuHost.I.Pause(true); yield return Real(0.2f); yield return Click("Start again"); yield return Click("Yes"); yield return Until(() => MultiplayerMatch.Current && MultiplayerMatch.Current != m, 30, "the match starts again"); yield return Real(0.3f);
                        Check(Mathf.Approximately(Time.timeScale, 1f), $"the new match runs at normal speed ({Time.timeScale:0.00})"); Time.timeScale = 1f; yield return Deploy(1, false); yield return new WaitForSeconds(1f); break;
                    case "the final replay": Hurt(Foe(), me); m.Win(me); yield return Until(() => replay.Playing, 5, "final replay runs"); yield return new WaitForSeconds(0.8f); break;
                    case "the end screen": Hurt(Foe(), me); m.Win(me); yield return Until(() => MenuHost.I.Showing<EndScreen>(), 25, "end screen"); break;
                }
                yield return Leave(what);
            }
        }

        IEnumerator Soak(string map, int matches)
        {
            var modes = new[] { GameMode.TeamDeathmatch, GameMode.Domination, GameMode.FreeForAll, GameMode.SnipersOnly, GameMode.GunGame }; var sizes = new List<float>();
            for (var i = 0; i < matches; i++)
            {
                var mode = modes[i % modes.Length]; _w.Stage = $"{_tag} match {i + 1} {mode}"; yield return StartFromMenu(mode, map, 0, 0); if (Match.Current == null) yield break; yield return Deploy(i, false); Take(); _w.ResetFrames(); yield return new WaitForSeconds(45f); var m = MultiplayerMatch.Current; if (!m) yield break; _t.Log($"match {i + 1} {mode}: {_w.Frames()}"); m.Win(Local.Actor); yield return Until(() => MenuHost.I.Showing<EndScreen>(), 25, "end screen"); yield return Click("Main menu"); yield return Real(1f); yield return Clean("match " + (i + 1)); yield return Resources.UnloadUnusedAssets(); sizes.Add(Memory($"after match {i + 1}"));
            }
            var early = sizes.Skip(1).Take(2).Average(); var late = sizes.Skip(sizes.Count - 2).Average(); Check(late - early < 12f * Mathf.Max(1, matches - 3), $"memory steady: {early:0} MB after the first matches, {late:0} MB after the last");
        }

        // ---------------------------------------------------------------- zombies

        IEnumerator Night(string map, int rounds) { yield return Shop(map); yield return Zombies(map, rounds); }

        IEnumerator Zombies(string map, int rounds)
        {
            yield return ToMainMenu(); yield return Nights(map); Check(MenuHost.I.Showing<ZombiesScreen>(), "zombies page"); yield return Real(0.3f); Look("setup"); yield return Click("Start"); yield return Until(() => In(map) && ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 30, "night begins"); var z = ZombiesMode.Current; if (!z || z.Player == null) yield break;
            var me = z.Hero; var hands = Take(); hands.Tricks = false; hands.KeepAway = 7f; OnePlayer(); var real = me.DamageFilter; var taken = 0f; me.DamageFilter = (a, d) => { taken += d.Amount; return 0f; }; Check(z.Points == 500 && z.Player.HasWeapon("p9"), "500 points and the P9"); yield return new WaitForSeconds(2f); Look("start", true); _w.ResetFrames(); var kills = 0; void Count(KillInfo k) { if (k.Victim is ZombieActor) kills++; } GameEvents.ActorKilled += Count;
            var caught = 0; for (var r = 1; r <= rounds; r++)
            {
                _w.Stage = $"{_tag} round {r}"; yield return Until(() => !z || z.Round >= r, 40, $"round {r} begins"); if (!z || z.Round < r) break; taken = 0; var hounds = z.HoundRound; var began = Time.time; var peak = 0; var seen = false; kills = 0; if (r == 2) z.Refund(50000);
                if (r == 2) { z.Player.GiveWeapon(WeaponCatalog.Get("carbine")); z.TurnPowerOn(); foreach (var g in z.Gates.ToList()) g.Open(me.transform.position); } if (r == 6) z.Player.GiveWeapon(WeaponCatalog.Get("lmg"), true); z.Player.RefillAmmo(true); if (r == 3) yield return PauseTest();
                var ammo = Time.time + 20f; while (z && z.Round == r && z.Phase == MatchPhase.Playing && Time.time - began < 300f) { peak = Mathf.Max(peak, z.Undead.Alive.Count); if (hands.Stuck > caught) { caught = hands.Stuck; if (caught <= 4) Beside(me.transform.position, "caught" + caught); } if (Time.time > ammo) { ammo = Time.time + 20f; z.Player.RefillAmmo(true); } if (!seen && z.Undead.Alive.Count >= Mathf.Min(6 + r, 16) || !seen && Time.time - began > 45f) { seen = true; if (r % 3 == 1 || z.HoundRound) Look("round" + r, r == 7); } yield return null; }
                if (!z || z.Phase != MatchPhase.Playing) { Bad($"the night ended in round {r}"); break; } _t.Log($"round {r}{(hounds ? " hounds" : "")}: {kills} killed in {Time.time - began:0} s, peak {peak}, longest stuck {z.Undead.LongestStuck:0.0} s, requeued {z.Undead.Requeued}, points {z.Points}, {taken:0} damage kept off the player"); if (Time.time - began >= 300f) { Bad($"round {r} does not end: {z.Undead.Alive.Count} alive, {z.Undead.Pending} to come"); foreach (var a in z.Undead.Alive) _t.Log($"   {a.name} {a.State} at {a.transform.position:0.0}"); z.SkipTo(r + 1); }
            }
            _t.Log(_w.Frames()); _t.Log($"player walked {hands.Walked:0} m, stuck {hands.Stuck}, held by a crowd {hands.Crowded}"); foreach (var n in hands.Notes) _t.Log("  " + n); Check(hands.Stuck <= 2, $"player's path was clear (stuck {hands.Stuck})"); GameEvents.ActorKilled -= Count; if (!z || z.Phase != MatchPhase.Playing) yield break;
            // Down, up again, dead. The undead do it, not the script.
            _w.Stage = _tag + " down"; hands.Fight = hands.Walk = false; if (ZmPerks.TryFind("secondwind", out var wind) && !z.Perks.Has(wind.Id)) z.Perks.Grant(wind); me.DamageFilter = real; yield return Until(() => HudState.DownedLeft > 0 || !me.IsAlive, 120, "the undead knock the player down"); Check(me.IsAlive, "Second Wind catches it"); yield return new WaitForSeconds(1.5f); Look("down", true); yield return Until(() => HudState.DownedLeft <= 0, 20, "back on their feet"); Check(me.IsAlive && z.Perks.Count == 0, "alive, perks gone");
            _w.Stage = _tag + " death"; yield return Until(() => z.Phase == MatchPhase.Ended, 150, "the undead finish it"); var round = z.Round; yield return Until(() => MenuHost.I.Showing<EndScreen>(), 8, "end screen"); yield return Real(2.6f); Look("over", true); var best = GameSettings.Data.Record(map); Check(best.round == round && best.score == me.Stats.Score && me.Stats.Score > 0, $"record kept: round {best.round}, score {best.score}");
            _w.Stage = _tag + " restart"; yield return Click("Play again"); yield return Until(() => ZombiesMode.Current && ZombiesMode.Current != z && ZombiesMode.Current.Phase == MatchPhase.Playing, 30, "a new night"); var y = ZombiesMode.Current; if (!y) yield break; yield return Until(() => y.Round == 1, 10, "from round 1"); Check(y.Points == 500 && y.Perks.Count == 0 && !y.PowerOn && y.Player.HasWeapon("p9") && Local.Actor.Health > 100, "with nothing carried over"); Take(); yield return new WaitForSeconds(12f); yield return Leave("round 1"); Memory("after zombies");
            yield return Click("Zombies"); yield return Real(0.3f); Look("record"); MenuHost.I.Back();
        }

        IEnumerator QuitZombies(string map)
        {
            foreach (var what in new[] { "the first seconds", "a full house", "a purchase", "being down", "the game over screen" })
            {
                _w.Stage = _tag + " " + what; yield return ToMainMenu(); yield return Nights(map); yield return Click("Start"); yield return Until(() => In(map) && ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 30, "night begins"); var z = ZombiesMode.Current; if (!z || z.Player == null) continue; var me = z.Hero; OnePlayer(); yield return new WaitForSeconds(1f);
                void Kill() => me.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee, Direction = Vector3.forward });
                switch (what)
                {
                    case "a full house": var filter = me.DamageFilter; me.DamageFilter = (_, _) => 0f; ZmBosses.Quiet = true /* beside a boss, and round 12 of the White House has one, fewer are let in */; z.SkipTo(12); yield return Until(() => z.Undead.Alive.Count >= 14, 90, "14 undead about"); ZmBosses.Quiet = false; break;
                    case "a purchase": z.Refund(50000); z.TurnPowerOn(); yield return new WaitForSeconds(0.5f); foreach (var p in Object.FindObjectsByType<ZmPerkMachine>(FindObjectsInactive.Exclude)) p.Interact(me); foreach (var f in Object.FindObjectsByType<ZmForge>(FindObjectsInactive.Exclude)) f.Interact(me); z.Crates.Active.Interact(me); yield return new WaitForSeconds(0.7f); break;
                    case "being down": if (ZmPerks.TryFind("secondwind", out var wind)) z.Perks.Grant(wind); Kill(); yield return new WaitForSeconds(1f); Check(HudState.DownedLeft > 0, "down"); break;
                    case "the game over screen": Kill(); yield return Until(() => MenuHost.I.Showing<EndScreen>(), 8, "end screen"); break;
                }
                yield return Leave(what);
            }
        }

        // ---------------------------------------------------------------- holes

        /// <summary>From one spot, out in eight directions, walking and then jumping. At least one way must lead out.</summary>
        IEnumerator Trap(string map, string spot)
        {
            var v = spot.Split('/').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); var at = new Vector3(v[0], v[1], v[2]); Actor me;
            if (map.StartsWith("ZM_")) { yield return ToMainMenu(); yield return Nights(map); yield return Click("Start"); yield return Until(() => In(map) && ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 60, "night begins"); me = Local.Actor; if (!me) yield break; me.DamageFilter = (_, _) => 0f; foreach (var g in ZombiesMode.Current.Gates.ToList()) g.Open(at); }
            else { yield return StartFromMenu(GameMode.TeamDeathmatch, map, 100, 0); yield return Deploy(1, false); me = Local.Actor; if (!me) yield break; me.DamageFilter = (_, _) => 0f; }
            var push = new Push(); ((PlayerActor)me).Source = push; var ways = new[] { "", "" }; Beside(at, "spot");
            for (var j = 0; j < 2; j++) for (var i = 0; i < 8; i++)
            {
                if (ZombiesMode.Current) ZombiesMode.Current.Undead.ClearAll(); push.Way = Vector3.zero; Local.Player.Teleport(at, i * 45); yield return new WaitForSeconds(0.3f); var from = me.transform.position; push.Way = Quaternion.Euler(0, i * 45, 0) * Vector3.forward; push.Jumping = j == 1; yield return new WaitForSeconds(2.5f);
                var gone = me.transform.position - from; gone.y = 0; if (gone.magnitude > 3f) ways[j] += $" {i * 45}"; _t.Log($"{(j == 0 ? "walking" : "jumping")} toward {i * 45} degrees: {gone.magnitude:0.0} m, now at {me.transform.position:0.0}");
            }
            Check(ways[0].Length + ways[1].Length > 0, $"a way out of {at:0.0}: walking{(ways[0].Length > 0 ? ways[0] : " none")}, jumping{(ways[1].Length > 0 ? ways[1] : " none")}"); push.Way = Vector3.zero;
        }

        // ---------------------------------------------------------------- every picture of a change

        IEnumerator Strip(string map)
        {
            yield return StartFromMenu(GameMode.TeamDeathmatch, map, 100, 0); if (Match.Current == null) yield break; var m = MultiplayerMatch.Current; var n = 0; void Now(string what) { var i = n++; _t.AtFrameEnd(() => _t.Shot($"strip_{i:0000}_{what}", null, 576, 372)); }
            for (var i = 0; i < 20; i++) { Now("picker"); yield return null; } yield return Click("Class 1"); for (var i = 0; i < 40; i++) { Now("deploy"); yield return null; } yield return Until(() => m.Phase == MatchPhase.Playing, 10, "play begins"); Take(); var me = Local.Actor; var replay = m.GetComponent<Replay>(); yield return new WaitForSeconds(4f);
            for (var life = 0; life < 3; life++)
            {
                yield return Until(() => me.IsAlive, 12, "alive"); yield return new WaitForSeconds(1.5f); for (var i = 0; i < 6; i++) { Now("alive"); yield return null; } var by = Actor.All.FirstOrDefault(a => a.IsAlive && a is BotActor && a.IsHostileTo(me)); if (!by || !me.IsAlive) continue; me.Invulnerable = false; me.ApplyDamage(new DamageInfo { Amount = 900, Attacker = by, Weapon = by.CurrentWeapon, Type = DamageType.Bullet, Zone = HitZone.Chest, Point = me.BodyCenter, Direction = (me.BodyCenter - by.EyePosition).normalized, Distance = 20, Force = 40 });
                for (var i = 0; i < 600 && !me.IsAlive; i++) { Now(replay.Playing ? "killcam" : "dead"); yield return null; } for (var i = 0; i < 12; i++) { Now("back"); yield return null; }
            }
            m.Win(me); for (var i = 0; i < 900 && !MenuHost.I.Showing<EndScreen>(); i++) { Now(replay.Playing ? "final" : "ending"); yield return null; } for (var i = 0; i < 20; i++) { Now("endscreen"); yield return null; }
        }

        // ---------------------------------------------------------------- memory

        IEnumerator Census(string map)
        {
            yield return Real(2f); MemoryCensus.Write(_t, "menu"); var zm = map.StartsWith("ZM_");
            if (zm) { yield return ToMainMenu(); yield return Nights(map); yield return Click("Start"); yield return Until(() => In(map) && ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 60, "night begins"); var h = Take(); if (h == null) yield break; h.KeepAway = 7f; Local.Actor.DamageFilter = (_, _) => 0f; }
            else { yield return StartFromMenu(GameMode.TeamDeathmatch, map, 100, 0); if (Match.Current == null) yield break; yield return Deploy(1, false); Take(); }
            yield return new WaitForSeconds(25f); MemoryCensus.Write(_t, map); yield return Leave("a match"); yield return Real(2f); yield return Resources.UnloadUnusedAssets(); GC.Collect(); yield return Real(1f); MemoryCensus.Write(_t, "menu_after_" + map);
        }

        // ---------------------------------------------------------------- frame times

        IEnumerator Perf(string map, int seconds)
        {
            if (Time.captureDeltaTime > 0f) { Bad("frame times need -hsFixed 0"); yield break; } GameSettings.Data.fpsCap = 0; GameSettings.Save(); Actor me; ZombiesMode z = null;
            if (map.StartsWith("ZM_"))
            {
                yield return ToMainMenu(); yield return Nights(map); yield return Click("Start"); yield return Until(() => In(map) && ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 30, "night begins"); z = ZombiesMode.Current; if (!z || z.Player == null) yield break; me = z.Hero; me.DamageFilter = (_, _) => 0f; foreach (var g in z.Gates.ToList()) g.Open(me.transform.position); z.TurnPowerOn(); z.SkipTo(14);
                var h = Take(); h.Fight = h.Tricks = false; h.KeepAway = 6f; yield return Until(() => z.Undead.Alive.Count >= 24, 120, "24 undead about");
            }
            else { yield return StartFromMenu(GameMode.TeamDeathmatch, map, 100, 0); if (Match.Current == null) yield break; yield return Deploy(1, false); me = Local.Actor; Take(); yield return new WaitForSeconds(5f); }
            foreach (var (w, h, tier, waiting) in new[] { (1728, 1117, 2, false), (3456, 2234, 2, false), (3456, 2234, 2, true), (3456, 2234, 1, false), (3456, 2234, 0, false), (3456, 2234, 3, false), (3456, 2234, 2, false) })
            {
                var meter = FrameMeter.Create(w, h, tier, waiting); var end = Time.realtimeSinceStartup + seconds; while (Time.realtimeSinceStartup < end) { if (z && z.Undead.Alive.Count < 20 && z.Undead.Pending == 0) z.SkipTo(14); yield return null; }
                _t.Log($"FRAME {map}, {(z ? z.Undead.Alive.Count + " undead" : Actor.All.Count(a => a.IsAlive) + " alive")}: {meter.Report()}"); Object.Destroy(meter.gameObject); yield return null; yield return null;
            }
            Look("perf"); GameSettings.Data.fpsCap = 120; GameSettings.Save(); yield return Leave("a measured match");
        }

        // ---------------------------------------------------------------- the range

        IEnumerator Range(string map)
        {
            // On a first launch the introduction offers the range itself.
            var h = MenuHost.I; h.Page<MainMenu>().Begin(); yield return Real(0.3f); if (h.Showing<IntroOffer>()) yield return Click("Start on the range"); else { yield return ToMainMenu(); yield return Click("Firing range"); } yield return Until(() => In(map) && RangeMaster.Current && RangeMaster.Current.Player != null, 30, "the range opens"); var m = RangeMaster.Current; if (!m) yield break; yield return new WaitForSeconds(1.5f); Look("start", true); Check(HudState.Visible && HudState.Weapon, "armed: " + (HudState.Weapon ? HudState.Weapon.id : "nothing")); Check(Match.Current == null, "no match running on the range"); OnePlayer(); var hands = Take(); hands.Walk = hands.Tricks = false; var fell = 0; void Fell(RangeDummy d, KillInfo k) => fell++; RangeDummy.Fell += Fell;
            m.Drill.Begin(); yield return new WaitForSeconds(6f); Look("drill"); yield return Until(() => !m.Drill.Running, 90, "the drill ends"); RangeDummy.Fell -= Fell; _t.Log($"drill: {m.Drill.Kills} kills, {fell} fell"); yield return new WaitForSeconds(0.5f); Look("drill_done"); hands.Fight = false; hands.Walk = true; yield return new WaitForSeconds(20f); _t.Log($"walked {hands.Walked:0} m, stuck {hands.Stuck}"); foreach (var n in hands.Notes) _t.Log("  " + n); Look("walk");
            GameSettings.Data.trackpadIntroDone = false; m.Player.Teleport(m.start.position, m.start.eulerAngles.y); hands.Walk = false; m.Coach.Begin(); yield return new WaitForSeconds(2f); Look("lesson", true); yield return Leave("the introduction");
        }
    }
}
