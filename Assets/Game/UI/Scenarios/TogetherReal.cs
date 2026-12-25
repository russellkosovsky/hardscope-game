using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>
    /// Two games, two people with nothing but a keyboard, and the real network between them (127.0.0.1): finding each other, the lobby, a match, a menu in the middle of it, the end, the next map, back to the lobby, and the host gone.
    ///   python3 -I Tools/netmenus.py .swarm/real
    /// </summary>
    public class TogetherReal : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        static MenuHost H => MenuHost.I; static IOnline Net => Online.Current; ScenarioRunner _t; bool _host;
        static IEnumerator Real(float s) { var end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
        IEnumerator Until(Func<bool> ok, float seconds, string what) { var end = Time.realtimeSinceStartup + seconds; while (!ok() && Time.realtimeSinceStartup < end) yield return null; _t.Expect(ok(), what + (ok() ? "" : $" (on {H.Top?.GetType().Name ?? "no page"}, {Net.State}, trouble \"{Net.Trouble}\")")); }
        static bool Ended => Match.Current is { Phase: MatchPhase.Ended } && H.Showing<EndScreen>();
        static string Said(string name) => MenuGallery.Find(H.Top, name) is { } r ? r.GetComponent<TextMeshProUGUI>().text : "";

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _host = ScenarioRunner.Arg("-hsWho", "host") == "host"; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; LoadingCard.Install(); GameSettings.Data.vsync = false; GameSettings.Data.fpsCap = 60; GameSettings.Data.trackpadIntroDone = true; GameSettings.Data.showFps = true; GameSettings.Save(); Application.targetFrameRate = 60; var keys = new EveryHand.Keys { Say = t.Fail }; var board = Keyboard.current; InputHints.Forced = Device.Trackpad;
            yield return Real(1); H.Page<MainMenu>().Begin(); yield return Real(0.5f); yield return keys.Choose("Play together"); yield return keys.Choose("Your name"); foreach (var c in _host ? "Kestrel" : "Anna") { InputSystem.QueueTextEvent(board, c); yield return null; } yield return Hit(board, Key.Enter); t.Expect(Together.Mine == (_host ? "Kestrel" : "Anna"), "named " + Together.Mine);
            if (_host) yield return HostsIt(keys, board); else yield return Joins(keys, board); keys.Dispose();
        }
        static IEnumerator Hit(Keyboard k, Key key, float s = 0) { InputSystem.QueueStateEvent(k, new KeyboardState(key)); yield return null; yield return null; yield return Real(s); InputSystem.QueueStateEvent(k, new KeyboardState()); yield return null; yield return null; }

        IEnumerator HostsIt(EveryHand.Keys keys, Keyboard board)
        {
            Together.Last.timeLimit = 22; Together.Last.scene = "MP_Outpost"; Together.Last.friendlyBots = Together.Last.enemyBots = 2; yield return keys.Choose("Host a game"); yield return Until(() => H.Showing<LobbyScreen>(), 3, "the lobby opens"); _t.Log("address " + Net.Address); yield return Until(() => Net.Seats.Count == 2, 60, "somebody comes in"); yield return Real(1.2f); _t.Shot("h1_lobby");
            yield return keys.Adjust("Soldiers on each side", 1); _t.Expect(Net.Config.enemyBots == 3, $"{Net.Config.enemyBots} on each side"); yield return Until(() => Net.Seats.Any(s => !s.Me && s.Team == Team.Alpha), 20, "the guest changes sides"); yield return Real(1); yield return keys.Choose("Start"); yield return Inside(keys, board, 1);
            yield return Until(() => Ended, 60, "the end screen"); yield return Real(3); _t.Shot("h5_end"); yield return keys.Rest("Next map"); yield return Real(2.5f); yield return keys.Choose("Next map"); yield return Inside(keys, board, 2);
            yield return Until(() => Ended, 60, "the second end screen"); yield return Real(1.5f); yield return keys.Choose("Back to the lobby"); yield return Until(() => H.InMenuScene && !LoadingCard.Up && H.Showing<LobbyScreen>() && Net.State == OnlineState.Lobby, 20, "back in the lobby"); yield return Until(() => Net.Seats.Count == 2, 5, "both of us"); yield return Real(4); _t.Shot("h7_lobby");
            yield return keys.Choose("Start"); yield return Inside(keys, board, 3); yield return Real(2); yield return keys.Pause(); yield return keys.Choose("Leave"); _t.Expect(Said("Question").Contains("ends for everybody"), "told what leaving means"); yield return keys.Choose("Yes"); yield return Until(() => H.InMenuScene && !LoadingCard.Up && !Online.Active, 20, "out"); yield return Real(0.5f); _t.Expect(H.Showing<MainMenu>(), "at the main menu, without a complaint: " + H.Top?.GetType().Name);
        }
        IEnumerator Joins(EveryHand.Keys keys, Keyboard board)
        {
            // -hsNetShut n: a Mac that has never seen the game. macOS asks, and turns everything away until somebody presses Allow.
            if (ScenarioRunner.Arg("-hsNetShut", "") != "") { yield return Until(() => Said("Said").Contains("System Settings"), 12, "told that macOS keeps the game off the network"); yield return Real(0.3f); _t.Shot("g00_asks"); yield return Until(() => Said("Said") == "", 60, "Allow is pressed, and the line goes away"); _t.Shot("g01_allowed"); }
            yield return Until(() => Net.Games.Any(g => g.Name == "Kestrel" && g.SameVersion), 40, "the game shows up by itself"); yield return Real(0.7f); _t.Shot("g0_found"); yield return keys.Choose("Kestrel"); yield return Until(() => H.Showing<LobbyScreen>(), 8, "in the lobby"); yield return Until(() => Net.Config.enemyBots == 3, 20, "sees what the host changes"); yield return Real(0.8f); _t.Shot("g1_lobby");
            var mine = MenuGallery.Find(H.Top, "Seat " + Net.Me.Id); if (Net.Me.Team == Team.Alpha) { yield return keys.Choose("Seat " + Net.Me.Id); yield return Until(() => Net.Me.Team == Team.Bravo, 4, "to the other side"); } yield return keys.Choose("Seat " + Net.Me.Id); yield return Until(() => Net.Me.Team == Team.Alpha, 4, "to the host's side"); yield return Inside(keys, board, 1);
            yield return Until(() => Ended, 60, "the end screen"); yield return Until(() => Said("Plan").Contains("go on to"), 12, "reads what the host is about to do: " + Said("Plan")); _t.Shot("g5_end"); yield return Inside(keys, board, 2); yield return Until(() => Ended, 60, "the second end screen"); yield return Until(() => H.InMenuScene && !LoadingCard.Up && H.Showing<LobbyScreen>(), 30, "taken back to the lobby"); yield return Real(1); _t.Shot("g7_lobby"); yield return Inside(keys, board, 3);
            yield return Until(() => H.InMenuScene && !LoadingCard.Up && H.Showing<TogetherScreen>(), 40, "the host has gone: back at the way in"); yield return Real(0.5f); _t.Shot("g9_gone"); _t.Expect(Said("Said").Length > 0, "and told why: " + Said("Said")); yield return keys.Back(); _t.Expect(H.Showing<MainMenu>(), "and out");
        }

        /// <summary>From the press to playing. In the first match the menu is opened in the middle of it: the match goes on, the keys and the trigger do nothing.</summary>
        IEnumerator Inside(EveryHand.Keys keys, Keyboard board, int n)
        {
            var before = Match.Current; yield return Until(() => LoadingCard.Up, 60, $"match {n}: the card is up"); yield return Until(() => !LoadingCard.Up && Match.Current != null && Match.Current != before, 60, $"match {n}: and lifts"); if (H.Showing<ClassPicker>()) { yield return Real(0.3f); if (n == 1) _t.Shot(_host ? "h2_pick" : "g2_pick"); yield return keys.Choose("Class 2"); }
            yield return Until(() => Match.Current is { Phase: MatchPhase.Playing }, 40, $"match {n}: plays"); if (n > 1) yield break; if (Local.Actor) { _t.Expect(Local.Actor.DisplayName == Together.Mine, "the soldier is called " + Local.Actor.DisplayName); _t.Expect(Match.Current.Players.Count(Together.IsPerson) == 2, $"{Match.Current.Players.Count(Together.IsPerson)} people among {Match.Current.Players.Count}"); }
            yield return Real(1); _t.Shot(_host ? "h3_play" : "g3_play"); for (var i = 0; i < 6 && !MenuHost.PlayerAlive; i++) yield return Real(1); yield return keys.Pause(); _t.Expect(H.Showing<PauseMenu>(), "Esc opens the menu"); yield return Real(0.4f); var left = Match.Current.TimeLeft; var life = Local.Actor.Stats.Deaths; var at = Local.Actor.transform.position; var mag = HudState.Mag; var mouse = InputSystem.AddDevice<Mouse>("TestTrigger"); InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(4, 4) }.WithButton(MouseButton.Left)); InputSystem.QueueStateEvent(board, new KeyboardState(Key.W)); yield return Real(1.5f); InputSystem.QueueStateEvent(board, new KeyboardState()); InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(4, 4) }); yield return null;
            var moved = Vector3.Distance(at, Local.Actor.transform.position); if (Local.Actor.Stats.Deaths == life && MenuHost.PlayerAlive) _t.Expect(moved < 0.3f && HudState.Mag == mag, $"stands still behind it ({moved:0.00} m, {mag - HudState.Mag} shots)"); _t.Expect(Time.timeScale == 1 && left - Match.Current.TimeLeft > 1, $"and the match goes on ({left - Match.Current.TimeLeft:0.0} s)"); _t.Shot(_host ? "h4_menu" : "g4_menu"); InputSystem.RemoveDevice(mouse); if (Ended) yield break; yield return keys.Choose("Resume"); yield return Real(0.3f); _t.Expect(H.Top == null, "and back to it");
        }
    }
}
