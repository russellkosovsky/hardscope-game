using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>
    /// Custom classes with pointer, keys and gamepad: made as a copy, named, changed without touching the default class they came from, renamed, and taken away after a second press. A default class that was changed goes back.
    /// Then the class picker with both sets and the number keys, and the line of classes under the kill cam with all ten.
    ///   python3 -I Tools/app.py play InterfaceSuite .swarm/own --seconds 600 -- -hsOnly ClassOwn
    /// </summary>
    public class ClassOwn : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        static string Text(string name) => MenuGallery.Find(MenuHost.I.Top, name) is { } r && r ? r.GetComponentInChildren<TextMeshProUGUI>().text : "";
        static string Tab(int i) => Text("Class " + (i + 1)); static bool There(string name) => MenuHost.I.Top.Root.GetComponentsInChildren<MenuEntry>().Any(e => e.name == name);
        /// <summary>On the keyboard that every hand has in front of it.</summary>
        static IEnumerator Type(string words, Key end)
        {
            var k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>("TestWords"); foreach (var c in words) { InputSystem.QueueTextEvent(k, c); yield return null; } yield return null;
            InputSystem.QueueStateEvent(k, new KeyboardState(end)); yield return null; yield return null; InputSystem.QueueStateEvent(k, new KeyboardState()); yield return null; yield return null;
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            MenuStage.Shape = 1728f / 1117; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; var h = MenuHost.I; h.Page<MainMenu>().Begin(); yield return MenuGallery.Wait(0.4f); if (h.Showing<IntroOffer>()) h.Back();
            foreach (var hand in new EveryHand.Hand[] { new EveryHand.Pointer(), new EveryHand.Keys(), new EveryHand.Pad() }) { JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SettingsData()), GameSettings.Data); InputHints.Forced = hand.Device; hand.Say = what => t.Fail($"{hand.Name}: {what}"); yield return Page(t, hand); yield return Picker(t, hand); hand.Dispose(); }
            InputHints.Forced = Device.Trackpad; yield return Dead(t);
        }

        static IEnumerator Page(ScenarioRunner t, EveryHand.Hand hand)
        {
            var h = MenuHost.I; var me = hand.Name; var d = GameSettings.Data; void Expect(bool ok, string what) => t.Expect(ok, $"{me}: {what}"); var words = hand is EveryHand.Pad == false;
            yield return hand.Choose("Loadouts"); Expect(!There("Rename") && !There("Delete") && !There("Reset"), "a default class as it came has nothing to rename, to delete or to put back"); yield return hand.Choose("Custom"); Expect(Classes.Count == 5 && Classes.Chosen == 0 && Tab(0) == "+  New class", $"no custom class yet, only the way to one ({Tab(0)})"); Expect(Text("How") == "It starts as a copy of Quickscope.", Text("How")); t.Shot("own_none_" + me);

            yield return hand.Choose("Class 1"); Expect(Classes.Count == 6 && Classes.Chosen == 5 && !h.Top.Listens, "made, in use, and waiting for a name"); if (words) { yield return Type("Night shift", Key.Q); Expect(Classes.Chosen == 5, "a letter that turns the tabs elsewhere only types"); t.Shot("own_naming_" + me); }
            if (hand is EveryHand.Pointer) { yield return hand.Choose("Muzzle0"); Expect(h.Showing<ClassEditor>() && h.Top.Listens, "a press beside it ends the typing"); } else if (words) yield return Type("", Key.Enter); else yield return hand.Choose("Class 1");
            var name = words ? "Night shift" : "Custom 1"; Expect(h.Top.Listens && Classes.Count == 6 && Classes.Get(5).name == name && Tab(0) == name && Tab(1) == "+  New class", $"its name is {Classes.Get(5).name}, and the next one can be made ({Tab(0)}, {Tab(1)})");
            yield return hand.Choose("Muzzle0"); yield return hand.Choose("Suppressor"); Expect(Classes.Get(5).primaryGear.muzzle == "suppressor" && Classes.Get(0).primaryGear.muzzle == "", "changed, and the class it came from is not"); t.Shot("own_class_" + me);

            yield return hand.Choose("Default"); Expect(Classes.Chosen == 0 && Tab(0) == "Quickscope", $"back to the default ones ({Tab(0)})"); yield return hand.Choose("Custom"); Expect(Classes.Chosen == 5 && Tab(0) == name, "and to the custom one that was in use");
            yield return hand.Choose("Rename"); Expect(!h.Top.Listens, "waiting for another name"); yield return Type("x", Key.Escape); Expect(h.Showing<ClassEditor>() && Classes.Get(5).name == name && h.Top.Listens, $"Esc keeps the old one and stays on the page ({Classes.Get(5).name})"); if (words) { yield return hand.Choose("Rename"); yield return Type("", Key.Backspace); yield return Type("s", Key.Enter); Expect(Classes.Get(5).name == "Night shifs", $"the last letter can be taken back ({Classes.Get(5).name})"); }

            yield return hand.Choose("Delete"); Expect(Classes.Count == 6 && Text("Delete") == "Sure?", $"asked once more ({Text("Delete")})"); t.Shot("own_sure_" + me); yield return MenuGallery.Wait(3.3f); Expect(Text("Delete") == "Delete", "and forgotten after three seconds"); yield return hand.Choose("Delete"); yield return hand.Choose("Delete"); Expect(Classes.Count == 5 && Classes.Chosen == 0 && Tab(0) == "Quickscope", $"gone ({Classes.Count}, {Tab(0)})");
            yield return hand.Choose("Muzzle0"); yield return hand.Choose("Muzzle brake"); Expect(There("Reset"), "a changed default class can be put back"); yield return hand.Choose("Reset"); yield return hand.Choose("Reset"); Expect(!Classes.Changed(0) && Classes.Get(0).primaryGear.muzzle == "" && !There("Reset"), "as it came"); yield return hand.Back(); Expect(h.Showing<MainMenu>(), "and back");
        }

        static IEnumerator Picker(ScenarioRunner t, EveryHand.Hand hand)
        {
            var h = MenuHost.I; var me = hand.Name; var d = GameSettings.Data; void Expect(bool ok, string what) => t.Expect(ok, $"{me}: {what}"); void Open(FakeGame g) { h.CloseAll(); g.Phase = MatchPhase.Loading; g.TimeLeft = 18; HudState.Alive = false; h.Open<ClassPicker>(); }
            var game = new FakeGame(Local.View); Classes.Select(1); Open(game); yield return MenuGallery.Wait(0.5f); Expect(!There("Custom"), "without custom classes there is no switch"); Classes.Add(); Classes.Rename(5, "Night shift"); Classes.Get(5).primary = "warden"; Classes.Select(2); Classes.Add(); Classes.Select(0); Open(game); yield return MenuGallery.Wait(0.5f);
            Expect(There("Custom") && There("Class 5"), "both sets, and the default one first"); yield return hand.Choose("Custom"); Expect(There("Class 2") && !There("Class 3") && Text("Class 1") != "", "two custom ones"); t.Shot("own_picker_" + me); yield return hand.Choose("Class 2"); Expect(Classes.Chosen == 6 && !h.Showing<ClassPicker>(), $"picked ({Classes.Chosen})");
            Open(game); yield return MenuGallery.Wait(0.5f); Expect(There("Class 2") && !There("Class 3"), "opens on the set in use"); if (hand is EveryHand.Pad == false) { yield return Type("", Key.Digit6); Expect(Classes.Chosen == 5 && !h.Showing<ClassPicker>(), $"by its number from anywhere ({Classes.Chosen})"); }
            h.CloseAll(); foreach (var a in game.Actors) Object.Destroy(a.gameObject); Match.Current = null; Local.Player = null; HudState.Clear(); yield return null; h.Open<MainMenu>(); yield return MenuGallery.Wait(0.3f);
        }

        /// <summary>All ten on one line under the kill cam.</summary>
        static IEnumerator Dead(ScenarioRunner t)
        {
            var h = MenuHost.I; h.CloseAll(); JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SettingsData()), GameSettings.Data); while (Classes.Add()) { } Classes.Rename(5, "Night shift"); Classes.Rename(9, "Longest names"); Classes.Select(6); var g = new FakeGame(Local.View); yield return null;
            HudState.Visible = true; HudState.Alive = false; HudState.Health = 0; HudState.RespawnIn = 2.4f; HudState.LastDeath = new KillInfo { Killer = g[8], Victim = g[0], Final = new DamageInfo { Weapon = g.Sniper, Zone = HitZone.Head, Distance = 62 } }; yield return null; yield return Type("", Key.Digit2); t.Expect(Classes.Chosen == 6, $"a gun key pressed a moment too late does not change the class ({Classes.Chosen})"); yield return new WaitForSeconds(0.8f);
            var names = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None).Where(x => x.name == "Class" && x.isActiveAndEnabled).ToArray(); var wide = names.Length == 0 ? 0 : names.Max(x => x.rectTransform.TransformPoint(x.rectTransform.rect.max).x) - names.Min(x => x.rectTransform.TransformPoint(x.rectTransform.rect.min).x); var all = names.Length == 0 ? 1 : ((RectTransform)names[0].canvas.rootCanvas.transform).rect.width * names[0].canvas.rootCanvas.transform.lossyScale.x; t.Expect(names.Length == 10 && wide < all * 0.95f, $"ten classes on one line ({names.Length}, {wide / all:0.00} of the width)"); t.Shot("own_death");
            yield return Type("", Key.Digit0); t.Expect(Classes.Chosen == 9, $"0 is the tenth ({Classes.Chosen})"); foreach (var a in g.Actors) Object.Destroy(a.gameObject); Match.Current = null; Local.Player = null; HudState.Clear(); yield return null;
        }
    }
}
