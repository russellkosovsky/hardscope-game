using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>An evening with friends in the menus, three times: by pointer, by keys, by gamepad. Real input, a pretend network, a real map behind it.  python3 -I Tools/app.py play TogetherFlow .swarm/flow --seconds 300</summary>
    public class TogetherFlow : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        static Keyboard _board;
        static IEnumerator Type(string s) { foreach (var c in s) { InputSystem.QueueTextEvent(_board, c); yield return null; } yield return null; }
        static IEnumerator Hit(Key k) { InputSystem.QueueStateEvent(_board, new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(_board, new KeyboardState()); yield return null; yield return null; }
        public override IEnumerator Run(ScenarioRunner t)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; LoadingCard.Install(); var was = Online.Current;
            foreach (var hand in new EveryHand.Hand[] { new EveryHand.Pointer(), new EveryHand.Keys(), new EveryHand.Pad() })
            {
                Online.Current = null; JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SettingsData { trackpadIntroDone = true }), GameSettings.Data); GameSettings.Save(); InputHints.Forced = hand.Device; _board = Keyboard.current ?? InputSystem.AddDevice<Keyboard>("TestTyping"); MenuHost.I.CloseAll(); MenuHost.I.Page<MainMenu>().Forget(); GameSession.ToMenu(); yield return MenuGallery.Loaded(); yield return MenuGallery.Wait(0.6f);
                hand.Say = what => t.Fail($"{hand.Name}: {what}"); yield return Evening(t, hand); hand.Dispose(); if (_board.name == "TestTyping" && _board.added) InputSystem.RemoveDevice(_board); InputHints.Forced = null;
            }
            Online.Current = was;
        }
        static IEnumerator Evening(ScenarioRunner t, EveryHand.Hand hand)
        {
            var h = MenuHost.I; var net = new FakeOnline(); Online.Current = net; void Expect(bool ok, string what) => t.Expect(ok, $"{hand.Name}: {what}");
            yield return hand.Begin(); yield return MenuGallery.Wait(0.4f); if (h.Showing<IntroOffer>()) yield return hand.Choose("Not now"); yield return hand.Choose("Play together"); Expect(h.Showing<TogetherScreen>() && net.Searching, "the page is open and searches");

            // A name. W and S would move the highlight, Esc would leave.
            yield return hand.Choose("Your name"); yield return Type("Wes<b>\\"); Expect(!h.Top.Listens, "typing is not steering"); yield return Hit(Key.Enter); Expect(GameSettings.Data.playerName == "Wesb" && net.Said == "Wesb", $"named {GameSettings.Data.playerName}"); Expect(h.Showing<TogetherScreen>() && !Online.Active, "and nothing else was pressed"); yield return hand.Choose("Your name"); yield return Type("No"); yield return Hit(Key.Escape); Expect(h.Showing<TogetherScreen>() && GameSettings.Data.playerName == "Wesb", "Esc keeps the old name and the page");

            // By address, nobody there; then one from the list, slowly, and given up; then really.
            net.Answer = "Nobody answers at this address."; yield return hand.Choose("Join by address"); yield return Type("10.0.0.7"); yield return Hit(Key.Enter); yield return MenuGallery.Wait(0.3f); Expect(net.Tried == "10.0.0.7", "tried " + net.Tried); Expect(MenuGallery.Find(h.Top, "Said") is { } s && s.GetComponent<TMPro.TextMeshProUGUI>().text == net.Answer, "says why not");
            net.Offer(); yield return MenuGallery.Wait(0.3f); net.Answer = null; yield return hand.Choose("Kestrel"); Expect(net.State == OnlineState.Connecting, "joining"); yield return hand.Back(); Expect(h.Showing<TogetherScreen>() && net.State == OnlineState.Searching, "back gives up joining, not the page"); net.Answer = ""; yield return hand.Choose("Kestrel"); yield return MenuGallery.Wait(0.3f); Expect(h.Showing<LobbyScreen>() && Online.Guest, "in the lobby of a friend");
            var side = net.Me.Team; yield return hand.Choose("Seat 2"); Expect(net.Me.Team != side, "changed sides"); Expect(!MenuGallery.Find(h.Top, "Seat 1").GetComponent<MenuEntry>().IsInteractable(), "but not the host's"); yield return hand.Choose("Loadouts"); Expect(h.Showing<ClassEditor>(), "loadouts from the lobby"); yield return hand.Back(); Expect(h.Showing<LobbyScreen>(), "and back"); yield return hand.Back(); Expect(h.Showing<TogetherScreen>() && !Online.Active && net.Leaves > 0, "a guest leaves without a question");

            // A game of one's own.
            Together.Last.mode = GameMode.TeamDeathmatch; Together.Last.friendlyBots = Together.Last.enemyBots = 4; Together.Last.difficulty = BotDifficulty.Regular; Together.Last.scene = "MP_Drydock";
            yield return hand.Choose("Host a game"); yield return MenuGallery.Wait(0.3f); Expect(h.Showing<LobbyScreen>() && Online.Host, "hosting"); net.Fill(3); yield return MenuGallery.Wait(0.2f); yield return hand.Choose("Free-for-All"); Expect(net.Config is { mode: GameMode.FreeForAll, friendlyBots: 0, enemyBots: 8 }, "free for all, eight soldiers"); yield return hand.Choose("Snipers Only"); yield return hand.Adjust("Soldiers on each side", 1); Expect(net.Config is { mode: GameMode.SnipersOnly, friendlyBots: 5, enemyBots: 5 }, $"snipers, {net.Config.friendlyBots} on each side"); yield return hand.Choose("MP_Outpost"); Expect(net.Config.scene == "MP_Outpost", "map chosen"); yield return hand.Adjust("Bot skill", 1); Expect(net.Config.difficulty == BotDifficulty.Hardened, "skill chosen"); yield return hand.Choose("Seat 3"); Expect(net.People.First(p => p.Id == 3).Team == Team.Bravo, "the host moves others");
            yield return hand.Back(); Expect(h.Showing<LobbyScreen>() && MenuGallery.Find(h.Top, "Confirm"), "asked before a game with people is closed"); yield return hand.Choose("No"); Expect(Online.Host, "No keeps it"); yield return hand.Choose("Start"); Expect(net.Launches == 1 && LoadingCard.Up, "started");

            // The card waits for the slow ones and says for whom; when the host is lost behind it, the way in says why. The pretend network has no match for the real mode to talk to.
            var tip = Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsInactive.Include).First(x => x.name == "Tip"); var end = Time.realtimeSinceStartup + 60f; while (!tip.text.StartsWith("Waiting for") && Time.realtimeSinceStartup < end) yield return null; // a map takes seconds of the Mac, not frames
            Expect(LoadingCard.Up && tip.text == "Waiting for 3 others", "the card says " + tip.text); if (hand is EveryHand.Pointer) t.Shot("12_waiting"); foreach (var p in net.People.Skip(1).Take(2)) p.Loaded = true; yield return null; yield return null; Expect(tip.text.StartsWith("Waiting for ") && !tip.text.EndsWith("others"), "then " + tip.text); net.State = OnlineState.Playing; yield return MenuGallery.Wait(0.8f); Expect(!LoadingCard.Up, "and lifts when everybody is there"); yield return MenuGallery.Wait(0.3f); if (h.Showing<ClassPicker>()) yield return hand.Choose("Class 1");
            yield return t.Until(() => h.Top == null, 5, hand.Name + ": in the match"); yield return hand.Pause(); Expect(h.Showing<PauseMenu>() && Time.timeScale == 1, "Esc opens the menu, time goes on"); yield return hand.Choose("Resume"); yield return hand.Pause(); yield return hand.Choose("Back to the lobby"); yield return hand.Choose("Yes"); yield return MenuGallery.Loaded(); yield return MenuGallery.Wait(0.3f); Expect(h.Showing<LobbyScreen>() && Online.Host, "everybody back in the lobby");
            net.Gone("The connection was lost."); yield return MenuGallery.Wait(0.3f); Expect(h.Showing<TogetherScreen>(), "lost"); yield return hand.Back(); Expect(h.Showing<MainMenu>() && !net.Searching && net.Listeners == 0, "and out, with nothing left on"); Online.Current = null;
        }
    }
}
