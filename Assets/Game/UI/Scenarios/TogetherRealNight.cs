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
    /// The same as TogetherReal for Zombies: two games, nothing but the keyboard, a real network between them. From the Zombies page to With friends, a lobby, a night, the menu in the middle of it, both down, the end page, play again, back to the lobby, and the host gone in the third night.
    ///   python3 -I Tools/netmenus.py .swarm/real --night      with --vanish the host's Mac is killed in the third night instead
    /// </summary>
    public class TogetherRealNight : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        static MenuHost H => MenuHost.I; static IOnline Net => Online.Current; ScenarioRunner _t; bool _host; string W => _host ? "h" : "g";
        static IEnumerator Real(float s) { var end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
        IEnumerator Until(Func<bool> ok, float seconds, string what) { var end = Time.realtimeSinceStartup + seconds; while (!ok() && Time.realtimeSinceStartup < end) yield return null; _t.Expect(ok(), what + (ok() ? "" : $" (on {H.Top?.GetType().Name ?? "no page"}, {Net.State}, trouble \"{Net.Trouble}\", {Match.Current?.Phase})")); }
        static bool Ended => Match.Current is { Phase: MatchPhase.Ended } && H.Showing<EndScreen>();
        static bool Lobby => H.InMenuScene && !LoadingCard.Up && H.Showing<LobbyScreen>() && Net.State == OnlineState.Lobby;
        static string Said(string name) => MenuGallery.Find(H.Top, name) is { } r ? r.GetComponent<TextMeshProUGUI>().text : "";
        static IEnumerator Hit(Keyboard k, Key key) { InputSystem.QueueStateEvent(k, new KeyboardState(key)); yield return null; yield return null; InputSystem.QueueStateEvent(k, new KeyboardState()); yield return null; yield return null; }
        static IEnumerator Named(EveryHand.Keys keys, Keyboard board, string name) { yield return keys.Choose("Your name"); foreach (var c in name) { InputSystem.QueueTextEvent(board, c); yield return null; } yield return Hit(board, Key.Enter); }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _host = ScenarioRunner.Arg("-hsWho", "host") == "host"; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; LoadingCard.Install(); GameSettings.Data.vsync = false; GameSettings.Data.fpsCap = 60; GameSettings.Data.trackpadIntroDone = true; GameSettings.Save(); Application.targetFrameRate = 60; var keys = new EveryHand.Keys { Say = t.Fail }; var board = Keyboard.current; InputHints.Forced = Device.Trackpad;
            t.Expect(Online.Nights, "the way is open (-hsNights)"); yield return Real(1); H.Page<MainMenu>().Begin(); yield return Real(0.5f); yield return Settled(); var before = Textures;
            if (_host)
            {
                yield return keys.Choose("Zombies"); yield return keys.Choose("With friends"); yield return Named(keys, board, "Kestrel"); yield return keys.Choose("Host a game"); yield return Until(() => H.Showing<LobbyScreen>(), 3, "the lobby opens"); t.Expect(Net.Config.mode == GameMode.Zombies && Net.Config.scene == "ZM_Blackridge", $"on Zombies: {Net.Config.mode}, {Net.Config.scene}"); yield return Until(() => Net.Seats.Count == 2, 60, "somebody comes in"); yield return Real(1.2f); t.Shot("h1_lobby"); yield return Real(1); yield return keys.Choose("Start");
                yield return Night(keys, 1); yield return Until(() => Ended, 30, "the end page"); yield return Real(3); t.Shot("h5_end"); Downs(); t.Expect(MenuGallery.Find(H.Top, "Table") && !MenuGallery.Find(H.Top, "Next map"), "everybody in a table, no other map"); yield return keys.Choose("Play again");
                yield return Night(keys, 2); yield return Until(() => Ended, 30, "the second end page"); yield return Real(2); yield return keys.Choose("Back to the lobby"); yield return Until(() => Lobby, 30, "back in the lobby"); yield return Until(() => Net.Seats.Count == 2, 5, "both of us"); yield return Real(4); t.Shot("h7_lobby"); t.Expect(Net.Config.mode == GameMode.Zombies, "still on Zombies"); yield return keys.Choose("Start");
                yield return Night(keys, 3); System.IO.File.WriteAllText(System.IO.Path.Combine(t.OutDir, "third.txt"), "playing"); yield return Real(4); if (ScenarioRunner.Arg("-hsVanish", "") != "") { yield return Real(60); yield break; }
                yield return keys.Pause(); yield return keys.Choose("Leave"); t.Expect(Said("Question").Contains("ends for everybody"), "told what leaving means"); yield return keys.Choose("Yes"); yield return Until(() => H.InMenuScene && !LoadingCard.Up && !Online.Active, 20, "out"); yield return Real(0.5f); t.Expect(H.Showing<MainMenu>(), "at the main menu, without a complaint: " + H.Top?.GetType().Name);
            }
            else
            {
                yield return keys.Choose("Play together"); yield return Named(keys, board, "Anna"); yield return Until(() => Net.Games.Any(g => g.Name == "Kestrel" && g.SameVersion && g.Mode == GameMode.Zombies && g.Room == Online.NightPeople), 40, "the game shows up by itself, for four"); yield return Real(0.7f); t.Shot("g0_found"); yield return keys.Choose("Kestrel"); yield return Until(() => H.Showing<LobbyScreen>(), 8, "in the lobby"); yield return Real(1); t.Shot("g1_lobby");
                yield return Night(keys, 1); yield return Until(() => Ended, 30, "the end page"); yield return Real(2); t.Shot("g5_end"); Downs(); t.Expect(Said("Plan").Contains("Kestrel"), "reads who decides: " + Said("Plan")); yield return Night(keys, 2); yield return Until(() => Ended, 30, "the second end page"); yield return Until(() => Lobby, 40, "taken back to the lobby"); yield return Real(1); t.Shot("g7_lobby"); yield return Night(keys, 3);
                yield return Until(() => H.InMenuScene && !LoadingCard.Up && H.Showing<TogetherScreen>(), 40, "the host has gone: back at the way in"); yield return Real(0.5f); t.Shot("g9_gone"); t.Expect(Said("Said").Length > 0, "and told why: " + Said("Said")); yield return keys.Back(); t.Expect(H.Showing<MainMenu>(), "and out");
            }
            yield return Settled(); var more = Textures - before; t.Expect(more < 60f, $"the nights are gone from memory: {more:0} MB of textures more than at the start"); if (more >= 60f) foreach (var l in Held.Report(12)) t.Log("gone, but held: " + l);
            keys.Dispose();
        }

        static float Textures => Texture.currentTextureMemory / 1048576f;
        /// <summary>Draws a few frames and gives back what nobody holds.</summary>
        static IEnumerator Settled() { yield return Real(0.5f); GC.Collect(); yield return Resources.UnloadUnusedAssets(); yield return Real(0.5f); }

        void Downs() => _t.Expect(Match.Current.Players.All(p => p.Stats.Deaths == 1), "each went down once: " + string.Join(", ", Match.Current.Players.Select(p => $"{p.DisplayName} {p.Stats.Deaths}")));
        /// <summary>From the press to playing. In the first night the menu is opened in the middle of it. The first two end with both on the floor.</summary>
        IEnumerator Night(EveryHand.Keys keys, int n)
        {
            var before = Match.Current; yield return Until(() => LoadingCard.Up, 60, $"night {n}: the card is up"); yield return Until(() => !LoadingCard.Up && Match.Current != null && Match.Current != before && Match.Current.Mode == GameMode.Zombies, 90, $"night {n}: and lifts"); yield return Until(() => Match.Current is { Phase: MatchPhase.Playing } m && m.Players.Count == 2 && HudState.Mates.Count == 1, 40, $"night {n}: both are in it"); if (HudState.Mates.Count == 0) yield break;
            _t.Expect(HudState.Mates[0].Name == (_host ? "Anna" : "Kestrel") && HudState.Points == 500 && HudState.Mates[0].Points == 500, $"night {n}: {HudState.Mates[0].Name} with {HudState.Mates[0].Points} points, I with {HudState.Points}"); var gap = Vector3.Distance(Local.Actor.transform.position, HudState.Mates[0].Body.transform.position); _t.Expect(gap > 0.8f && gap < 12f, $"night {n}: {gap:0.0} m between us"); if (_host) { var marks = MapMarker.Find(MarkerType.ZmPlayerSpawn); _t.Log($"{marks.Count} places to begin: " + string.Join(", ", marks.Select(m => m.transform.position.ToString("0.0")))); } if (n == 3) yield break; yield return Real(6); _t.Shot($"{W}3_play{n}");
            if (n == 1) { yield return keys.Pause(); _t.Expect(H.Showing<PauseMenu>() && Time.timeScale == 1, "Esc opens the menu, and the night goes on"); yield return Real(0.4f); _t.Shot(W + "4_menu"); yield return keys.Choose("Resume"); yield return Real(0.3f); _t.Expect(H.Top == null, "and back to it"); yield return Real(2); }
            // The guest falls first, the host sees it and falls too.
            if (_host) { yield return Until(() => HudState.Mates.Count > 0 && HudState.Mates[0].Down, 30, "Anna is down"); yield return Real(1.5f); _t.Shot($"h4_anna_down{n}"); } else yield return Real(3); var me = Local.Actor; me.ApplyDamage(new DamageInfo { Amount = 5000f, Type = DamageType.Explosion, Zone = HitZone.Chest, Point = me.BodyCenter, Direction = Vector3.down, Normal = Vector3.up });
            if (!_host) { yield return Until(() => HudState.NeedsHelp, 3, "I am down"); yield return Real(1); if (!Ended) _t.Shot($"g4_down{n}"); }
        }
    }
}
