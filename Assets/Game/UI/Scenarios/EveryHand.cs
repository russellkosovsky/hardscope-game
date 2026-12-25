using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>
    /// One evening in the menus, three times over: with the pointer (and only Esc on the keyboard), with the keys alone, with a gamepad alone. Real input events, real modules, a real match.
    ///   python3 -I Tools/u.py play EveryHand .swarm/hands --seconds 300
    /// </summary>
    public class EveryHand : Scenario
    {
        public override string Scene => GameSession.MenuScene;

        public override IEnumerator Run(ScenarioRunner t)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; LoadingCard.Install();
            foreach (var hand in new Hand[] { new Pointer(), new Keys(), new Pad() })
            {
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SettingsData()), GameSettings.Data); GameSettings.Save(); InputHints.Forced = hand.Device; MenuHost.I.CloseAll(); MenuHost.I.Page<MainMenu>().Forget(); GameSession.ToMenu(); yield return MenuGallery.Loaded(); yield return MenuGallery.Wait(1);
                hand.Say = what => t.Fail($"{hand.Name}: {what}"); yield return Evening(t, hand); hand.Dispose(); InputHints.Forced = null;
            }
        }

        static IEnumerator Evening(ScenarioRunner t, Hand hand)
        {
            var h = MenuHost.I; var d = GameSettings.Data; void Expect(bool ok, string what) => t.Expect(ok, $"{hand.Name}: {what}"); T Page<T>() where T : MenuScreen, new() { Expect(h.Showing<T>(), "on " + typeof(T).Name); return h.Page<T>(); }

            // First launch.
            Page<MainMenu>(); t.Shot("title_" + hand.Name); yield return hand.Begin(); yield return MenuGallery.Wait(0.4f); Page<IntroOffer>(); t.Shot("offer_" + hand.Name); yield return hand.Choose("Not now"); Page<MainMenu>(); Expect(d.trackpadIntroDone, "the offer is not made twice");

            // A match set up from scratch.
            yield return hand.Choose("Multiplayer"); Page<PlayScreen>(); yield return hand.Choose("Snipers Only"); Expect(Play.Last.mode == GameMode.SnipersOnly, "mode chosen"); yield return hand.Choose("MP_Outpost"); Expect(Play.Last.scene == "MP_Outpost", "map chosen");
            var foes = Play.Last.enemyBots; yield return hand.Adjust("Bots against you", -1); Expect(Play.Last.enemyBots == foes - 1, $"one bot fewer ({foes} to {Play.Last.enemyBots})"); yield return hand.Adjust("Bots on your side", -1); t.Shot("setup_" + hand.Name);
            yield return hand.Choose("Start"); yield return MenuGallery.Loaded(); yield return t.Until(() => h.Showing<ClassPicker>(), 5, hand.Name + ": the class picker opens"); yield return MenuGallery.Wait(0.3f); t.Shot("picker_" + hand.Name);
            yield return hand.Back(); Page<PauseMenu>(); Expect(Time.timeScale == 0, "the picker can be paused"); yield return hand.Choose("Resume"); Page<ClassPicker>(); yield return hand.Choose("Class 2"); yield return t.Until(() => Match.Current is { Phase: MatchPhase.Playing }, 15, hand.Name + ": the match plays"); Expect(d.selectedClass == 1 && h.Top == null, "with the class that was chosen"); yield return new WaitForSeconds(0.5f); var board = false; yield return hand.Scores(() => board = UiRoot.I.Board.Open); Expect(board, "the scoreboard shows while its key is held"); yield return new WaitForSeconds(0.3f); Expect(!UiRoot.I.Board.Open, "and goes when it is let go");

            // Paused in the middle of it.
            yield return hand.Pause(); Page<PauseMenu>(); t.Shot("pause_" + hand.Name); yield return hand.Choose("Change class"); Page<ClassPicker>(); yield return hand.Back(); Page<PauseMenu>(); yield return hand.Choose("Settings"); Page<SettingsScreen>(); yield return hand.Tab("Game");
            var size = d.hudScale; yield return hand.Adjust("HUD size", 1); Expect(d.hudScale > size, $"a setting changed ({size:0.00} to {d.hudScale:0.00})"); yield return hand.Choose("Test report"); yield return ReportFlow.Written(); ReportFlow.Check(t, hand.Name); t.Shot("settings_" + hand.Name); yield return hand.Back(); Page<PauseMenu>(); Expect(Time.timeScale == 0, "still paused"); yield return hand.Choose("Save report to Desktop"); yield return ReportFlow.Written(); ReportFlow.Check(t, hand.Name + ", from the pause"); t.Shot("pause_saved_" + hand.Name);
            yield return hand.Choose("Leave"); t.Shot("leave_" + hand.Name); Expect(MenuGallery.Find(h.Top, "Confirm"), "asks before the match is lost"); if (hand.Reads) { yield return hand.Back(); Expect(!MenuGallery.Find(h.Top, "Confirm"), "back takes the question away"); Page<PauseMenu>(); yield return hand.Choose("Leave"); }
            yield return hand.Choose("No"); Page<PauseMenu>(); Expect(!MenuGallery.Find(h.Top, "Confirm"), "No keeps the match"); yield return hand.Choose("Leave"); yield return hand.Choose("Yes"); yield return MenuGallery.Loaded(); Page<MainMenu>();

            // A class of one's own.
            yield return hand.Choose("Loadouts"); Page<ClassEditor>(); yield return hand.Tab(Classes.Get(2).name); Expect(d.selectedClass == 2, "another class picked"); yield return hand.Choose("Secondary1"); yield return hand.Choose("R-357"); Expect(Classes.Get(2).secondary == "r357", "its second gun changed (" + Classes.Get(2).secondary + ")"); t.Shot("class_" + hand.Name); yield return hand.Back();

            // A key bound anew: on W, which would also move the highlight, on the left mouse button, which would also press the row, on the D-pad.
            yield return hand.Choose("Settings"); Page<SettingsScreen>(); yield return hand.Tab("Keys"); var pad = hand is Pad; var was = Bindings.Current.KeyName("reload", pad); yield return hand.Rebind("Reload"); yield return MenuGallery.Wait(0.3f); var now = Bindings.Current.KeyName("reload", pad); Expect(now == hand.NewKey, $"Reload moved from {was} to {now}"); Page<SettingsScreen>(); Expect(h.Page<SettingsScreen>().Listens, "no longer waiting for a key"); Expect(hand.Highlight == "Reload", $"the highlight stayed on its row ({hand.Highlight})"); t.Shot("keys_" + hand.Name);
            yield return hand.Choose("Defaults"); yield return MenuGallery.Wait(0.2f); Expect(Bindings.Current.KeyName("reload", pad) == was, "and back to the defaults"); yield return hand.Back(); Page<MainMenu>();

            // To the end of the credits.
            yield return hand.Choose("Credits"); Page<CreditsScreen>(); var list = h.Top.Root.GetComponentInChildren<ScrollList>(); yield return hand.Scroll(2.5f); Expect(list.Offset > 800, $"the credits scroll ({list.Offset:0} units in 2.5 s)"); t.Shot("credits_" + hand.Name); yield return hand.Back(); yield return hand.Choose("Zombies"); Page<ZombiesScreen>(); yield return hand.Back(); Page<MainMenu>();

            // A table or a list that still knew a soldier of the finished match would keep all of its bodies in memory.
            var held = Held.Report(400).Where(l => l.Contains("destroyed") && Regex.IsMatch(l, "Actor|Match|Visual|Body") && Regex.IsMatch(l, @"<- (UiRoot|MenuHost|HudRoot|ScorePops|EndScreen|LoadingCard|MenuStage|Play|Classes)\.")).ToList(); foreach (var l in held.Take(6)) t.Log(l); Expect(held.Count == 0, "nothing in the interface holds the finished match");
        }

        /// <summary>Somebody who has only this one device.</summary>
        public abstract class Hand
        {
            public abstract string Name { get; } public abstract Device Device { get; } public abstract string NewKey { get; } public Action<string> Say = _ => { }; /// <summary>Presses so far, of any button or arrow.</summary>
            public int Presses;
            /// <summary>To something, without pressing it.</summary>
            public abstract IEnumerator Rest(string name); /// <summary>Turns what stands on the turntable to the right.</summary>
            public abstract IEnumerator Spin(RectTransform on);
            /// <summary>Has a button for back. The pointer has to find it on the page.</summary>
            public virtual bool Reads => true;
            public abstract IEnumerator Begin(); public abstract IEnumerator Choose(string name); public abstract IEnumerator Adjust(string row, int by); public abstract IEnumerator Tab(string name); public abstract IEnumerator Back(); public abstract IEnumerator Pause(); public abstract IEnumerator Scores(Action look); public abstract IEnumerator Rebind(string row); public abstract IEnumerator Scroll(float seconds); public abstract void Dispose();
            /// <summary>A picture leaves the pages laid out for its own size until the next frame.</summary>
            protected static IEnumerator Settled() { yield return null; yield return null; }
            protected static MenuEntry Current { get { var g = EventSystem.current.currentSelectedGameObject; return g ? g.GetComponent<MenuEntry>() : null; } }
            public string Highlight => Current ? Current.name : "nothing";
            protected static MenuEntry Entry(string name) => MenuHost.I.Top?.Root.GetComponentsInChildren<MenuEntry>().LastOrDefault(e => e.name == name && e.IsInteractable()); // the last: rows that were just replaced live until the end of the frame
        }

        /// <summary>Four directions, yes, back: keys and gamepad differ only in what they press.</summary>
        public abstract class Highlighter : Hand
        {
            protected abstract IEnumerator Press(MoveDirection d, float seconds = 0); protected abstract IEnumerator Yes(); protected abstract IEnumerator Next();
            public override IEnumerator Begin() => Yes(); public override IEnumerator Rest(string name) => To(name);
            public override IEnumerator Choose(string name) { yield return To(name); yield return Yes(); yield return null; }
            public override IEnumerator Adjust(string row, int by) { yield return To(row); yield return Press(by > 0 ? MoveDirection.Right : MoveDirection.Left); }
            /// <summary>By the keys that turn tabs, at most once around.</summary>
            public override IEnumerator Tab(string name) { for (var i = 0; i < 8 && !Marked(name); i++) yield return Next(); if (!Marked(name)) Say($"no tab {name}"); }
            static bool Marked(string name) { foreach (var s in MenuHost.I.Top.Root.GetComponentsInChildren<Shape>()) if (s.name == "Post" && s.enabled && s.transform.parent.Find("Name") is { } n && n.GetComponent<TMPro.TextMeshProUGUI>() is { } x && x.text == name && s.color == Style.Amber) return true; return false; }
            public override IEnumerator Scroll(float seconds) => Press(MoveDirection.Down, seconds);
            /// <summary>The shortest way there, one press at a time, looked up again after each: pages change under the highlight.</summary>
            protected IEnumerator To(string name)
            {
                yield return Settled();
                for (var i = 0; i < 80; i++)
                {
                    var at = Current; var goal = Entry(name); if (!goal) { Say($"no \"{name}\" on {MenuHost.I.Top?.GetType().Name}"); yield break; } if (at == goal) yield break; if (!at) { yield return Press(MoveDirection.Down); continue; }
                    var list = MenuHost.I.Top is TogetherScreen ? null : goal.GetComponentInParent<ScrollList>(); // a row is reached inside its list: one step over another tab turns the page. No tabs beside the list of games
                    var from = new Dictionary<MenuEntry, (MenuEntry, MoveDirection)>(); var todo = new Queue<MenuEntry>(); todo.Enqueue(at); while (todo.Count > 0 && !from.ContainsKey(goal)) { var e = todo.Dequeue(); foreach (var w in Reach.Ways) if (Reach.Beside(e, w) is { } n && n && n != at && !from.ContainsKey(n) && (!list || n.GetComponentInParent<ScrollList>() == list)) { from[n] = (e, w); todo.Enqueue(n); } }
                    if (!from.ContainsKey(goal)) { Say($"no way from \"{at.name}\" to \"{name}\""); yield break; } var step = goal; while (from[step].Item1 != at) step = from[step].Item1; yield return Press(from[step].Item2);
                }
                Say($"never got to \"{name}\", stuck on \"{Highlight}\"");
            }
        }

        public class Keys : Highlighter
        {
            readonly Keyboard _k = InputSystem.AddDevice<Keyboard>("TestKeys"); public Keys() => _k.MakeCurrent();
            public override string Name => "keys"; public override Device Device => Device.Trackpad; public override string NewKey => "W";
            public override IEnumerator Spin(RectTransform on) { yield break; }
            IEnumerator Hit(Key key, float seconds = 0) { Presses++; InputSystem.QueueStateEvent(_k, new KeyboardState(key)); yield return null; yield return null; if (seconds > 0) yield return MenuGallery.Wait(seconds); InputSystem.QueueStateEvent(_k, new KeyboardState()); yield return null; yield return null; }
            protected override IEnumerator Press(MoveDirection d, float s) => Hit(d switch { MoveDirection.Up => Key.UpArrow, MoveDirection.Down => Key.DownArrow, MoveDirection.Left => Key.LeftArrow, _ => Key.RightArrow }, s);
            protected override IEnumerator Yes() => Hit(Key.Enter); protected override IEnumerator Next() => Hit(Key.E); public override IEnumerator Back() => Hit(Key.Escape); public override IEnumerator Pause() => Hit(Key.Escape);
            public override IEnumerator Scores(Action look) { InputSystem.QueueStateEvent(_k, new KeyboardState(Key.Tab)); yield return MenuGallery.Wait(0.2f); look(); InputSystem.QueueStateEvent(_k, new KeyboardState()); yield return null; }
            public override IEnumerator Rebind(string row) { yield return Choose(row); yield return Hit(Key.W, 0.6f); }
            public override void Dispose() => InputSystem.RemoveDevice(_k);
        }

        public class Pad : Highlighter
        {
            readonly Gamepad _g = InputSystem.AddDevice<Gamepad>("TestPad"); public Pad() => _g.MakeCurrent();
            public override string Name => "gamepad"; public override Device Device => Device.Gamepad; public override string NewKey => "D-Pad Down";
            public override IEnumerator Spin(RectTransform on) { for (var f = 0f; f < 0.5f; f += UiTime.Delta) { InputSystem.QueueStateEvent(_g, new GamepadState { rightStick = new Vector2(1, 0) }); yield return null; } InputSystem.QueueStateEvent(_g, new GamepadState()); yield return null; }
            IEnumerator Hit(GamepadButton b, float seconds = 0) { Presses++; InputSystem.QueueStateEvent(_g, new GamepadState(b)); yield return null; yield return null; if (seconds > 0) yield return MenuGallery.Wait(seconds); InputSystem.QueueStateEvent(_g, new GamepadState()); yield return null; yield return null; }
            protected override IEnumerator Press(MoveDirection d, float s) => Hit(d switch { MoveDirection.Up => GamepadButton.DpadUp, MoveDirection.Down => GamepadButton.DpadDown, MoveDirection.Left => GamepadButton.DpadLeft, _ => GamepadButton.DpadRight }, s);
            protected override IEnumerator Yes() => Hit(GamepadButton.South); protected override IEnumerator Next() => Hit(GamepadButton.RightShoulder); public override IEnumerator Back() => Hit(GamepadButton.East); public override IEnumerator Pause() => Hit(GamepadButton.Start);
            public override IEnumerator Scores(Action look) { InputSystem.QueueStateEvent(_g, new GamepadState(GamepadButton.Select)); yield return MenuGallery.Wait(0.2f); look(); InputSystem.QueueStateEvent(_g, new GamepadState()); yield return null; }
            public override IEnumerator Rebind(string row) { yield return Choose(row); yield return Hit(GamepadButton.DpadDown, 0.6f); }
            public override void Dispose() => InputSystem.RemoveDevice(_g);
        }

        /// <summary>Points and presses. Esc comes from the left hand, which is on the keyboard during a match anyway.</summary>
        public class Pointer : Hand
        {
            readonly Mouse _m = InputSystem.AddDevice<Mouse>("TestPointer"); readonly Keyboard _k = InputSystem.AddDevice<Keyboard>("TestEsc"); Vector2 _at; public Pointer() { _m.MakeCurrent(); _k.MakeCurrent(); }
            public override string Name => "pointer"; public override Device Device => Device.Trackpad; public override string NewKey => "Mouse 1"; public override bool Reads => false;
            IEnumerator Point(RectTransform r)
            {
                yield return Settled();
                if (r.parent.GetComponentInParent<ScrollList>() is { } list) { Transform row = r; while (row.parent != list.Content) row = row.parent; list.Reveal((RectTransform)row); yield return MenuGallery.Wait(0.5f); }
                var c = new Vector3[4]; r.GetWorldCorners(c); _at = (c[0] + c[2]) / 2; InputSystem.QueueStateEvent(_m, new MouseState { position = _at, delta = new Vector2(3, 0) }); yield return null; yield return null;
            }
            public override IEnumerator Rest(string name) => Point((RectTransform)Entry(name).transform);
            public override IEnumerator Spin(RectTransform on) { yield return Point(on); for (var i = 0; i < 12; i++) { InputSystem.QueueStateEvent(_m, new MouseState { position = _at, scroll = new Vector2(6, 0) }); yield return null; } InputSystem.QueueStateEvent(_m, new MouseState { position = _at }); yield return null; }
            /// <summary>Pressed, moved and let go.</summary>
            public IEnumerator Drag(RectTransform on, Vector2 by) { yield return Point(on); for (var i = 0; i <= 10; i++) { InputSystem.QueueStateEvent(_m, new MouseState { position = _at + by * (i / 10f), delta = by / 10f }.WithButton(MouseButton.Left)); yield return null; } _at += by; InputSystem.QueueStateEvent(_m, new MouseState { position = _at }); yield return null; yield return null; }
            IEnumerator Click() { Presses++; InputSystem.QueueStateEvent(_m, new MouseState { position = _at }.WithButton(MouseButton.Left)); yield return null; yield return null; InputSystem.QueueStateEvent(_m, new MouseState { position = _at }); yield return null; yield return null; }
            public override IEnumerator Begin() { _at = new Vector2(Screen.width, Screen.height) / 2; yield return Click(); }
            public override IEnumerator Choose(string name) { var e = Entry(name); if (!e) { Say($"no \"{name}\" on {MenuHost.I.Top?.GetType().Name}"); yield break; } yield return Point((RectTransform)e.transform); yield return Click(); }
            /// <summary>On the plus or minus of a scale, or on the option beside the one that is on.</summary>
            public override IEnumerator Adjust(string row, int by)
            {
                var side = Entry(row).transform.Find("Side"); var button = side.Find(by > 0 ? "+" : "−"); if (!button) { var cells = side.GetComponentsInChildren<Tap>().Select(x => x.transform).ToList(); var on = cells.FindIndex(x => x.Find("Cell").GetComponent<Shape>().color == Style.Paper); button = cells[Mathf.Clamp(on + by, 0, cells.Count - 1)]; } yield return Point((RectTransform)button); yield return Click();
            }
            public override IEnumerator Tab(string name) { var tab = MenuHost.I.Top.Root.GetComponentsInChildren<MenuEntry>().FirstOrDefault(e => e.transform.Find("Name") is { } n && n.GetComponent<TMPro.TextMeshProUGUI>() is { } x && x.text == name); if (!tab) { Say("no tab " + name); yield break; } yield return Point((RectTransform)tab.transform); yield return Click(); }
            /// <summary>The button of the page itself: among the keys there is a row called Back as well.</summary>
            public override IEnumerator Back() { var back = MenuHost.I.Top.Root.Find("Back"); if (!back) { Say("no way back from " + MenuHost.I.Top.GetType().Name); yield break; } yield return Point((RectTransform)back); yield return Click(); }
            public override IEnumerator Pause() { InputSystem.QueueStateEvent(_k, new KeyboardState(Key.Escape)); yield return null; yield return null; InputSystem.QueueStateEvent(_k, new KeyboardState()); yield return null; yield return null; }
            public override IEnumerator Scores(Action look) { InputSystem.QueueStateEvent(_k, new KeyboardState(Key.Tab)); yield return MenuGallery.Wait(0.2f); look(); InputSystem.QueueStateEvent(_k, new KeyboardState()); yield return null; }
            public override IEnumerator Rebind(string row) { yield return Point((RectTransform)Entry(row).transform.Find("Side/Key")); yield return Click(); yield return Click(); }
            public override IEnumerator Scroll(float seconds) { yield return Point((RectTransform)MenuHost.I.Top.Root.GetComponentInChildren<ScrollList>().transform); for (var f = 0f; f < seconds; f += UiTime.Delta) { InputSystem.QueueStateEvent(_m, new MouseState { position = _at, scroll = new Vector2(0, -2.3f) }); yield return null; } InputSystem.QueueStateEvent(_m, new MouseState { position = _at }); yield return MenuGallery.Wait(0.3f); }
            public override void Dispose() { InputSystem.RemoveDevice(_m); InputSystem.RemoveDevice(_k); }
        }
    }
}
