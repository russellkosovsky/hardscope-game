using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardscope
{
    /// <summary>
    /// Attachments and camos in the class editor, with pointer, keys and gamepad: from the class to a changed sight in three presses, what is looked at shows on the gun and in the numbers and is not kept, what is pressed is.
    /// Then what is saved, gold, another gun, the count of headshots, the class picker, and what the page leaves in memory.
    ///   python3 -I Tools/app.py play InterfaceSuite .swarm/gear --seconds 900 -- -hsShotScale 2 -hsOnly ClassGear
    /// </summary>
    public class ClassGear : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        static float Textures => Texture.currentTextureMemory / 1048576f;
        static IEnumerator Sweep() { System.GC.Collect(); yield return Resources.UnloadUnusedAssets(); yield return null; }
        static string Text(string name) => MenuGallery.Find(MenuHost.I.Top, name) is { } r && r ? r.GetComponent<TextMeshProUGUI>().text : "";
        /// <summary>The change beside one of the five scales, "" when there is none.</summary>
        static string Change(int i) => MenuHost.I.Top.Root.GetComponentsInChildren<TextMeshProUGUI>().Where(x => x.name == "Change").ElementAt(i).text;
        static void Both(ScenarioRunner t, string name) { t.Shot(name); t.Shot(name + "_3200", w: 3200, h: 1960); }
        static WeaponDef On(int k) => Gear.Fit(WeaponCatalog.Get(Classes.Get(k).primary), Classes.Get(k).primaryGear);

        public override IEnumerator Run(ScenarioRunner t)
        {
            MenuStage.Shape = 1728f / 1117; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; var h = MenuHost.I; h.Page<MainMenu>().Begin(); yield return MenuGallery.Wait(0.4f); if (h.Showing<IntroOffer>()) h.Back(); h.Open<ClassEditor>(); yield return MenuGallery.Wait(2); h.Back(); yield return MenuGallery.Wait(0.3f); yield return Sweep(); var before = Textures; // after one visit: by then the walls of the set have streamed in, which is not the page's doing
            foreach (var hand in new EveryHand.Hand[] { new EveryHand.Pointer(), new EveryHand.Keys(), new EveryHand.Pad() }) { JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SettingsData()), GameSettings.Data); InputHints.Forced = hand.Device; hand.Say = what => t.Fail($"{hand.Name}: {what}"); yield return Page(t, hand); hand.Dispose(); }
            InputHints.Forced = Device.Trackpad; yield return Sweep(); t.Expect(Application.isEditor || Textures - before < 8, $"the page leaves nothing behind ({Textures - before:0.0} MB of textures more than before it)"); t.Expect(!MenuStage.Shown, "no gun is left on the turntable");
            yield return Saved(t); yield return Gold(t); yield return Counted(t); yield return Told(t); yield return Picker(t);
        }

        static IEnumerator Page(ScenarioRunner t, EveryHand.Hand hand)
        {
            var h = MenuHost.I; var l = Classes.Get(1); var me = hand.Name; void Expect(bool ok, string what) => t.Expect(ok, $"{me}: {what}"); yield return hand.Choose("Loadouts"); Expect(h.Showing<ClassEditor>(), "on the page"); yield return hand.Tab(l.name); Expect(GameSettings.Data.selectedClass == 1, "the class is chosen"); yield return MenuGallery.Wait(0.8f); if (hand is EveryHand.Pointer) Both(t, "gear_class");
            var from = hand.Presses; yield return hand.Choose("Sight0"); yield return hand.Rest("Holographic"); if (hand is EveryHand.Keys) { yield return MenuGallery.Wait(2); t.Shot("gear_sight"); } yield return hand.Choose("Holographic"); Expect(l.primaryGear.sight == "holo" && hand.Presses - from <= 3, $"a changed sight in {hand.Presses - from} presses ({l.primaryGear.sight})"); Expect(On(1).adsZoom == 1.6f, "and the gun has its zoom");
            // Only looked at.
            yield return hand.Choose("Muzzle0"); yield return hand.Rest("Suppressor"); yield return MenuGallery.Wait(1.2f); WeaponDef plain = Gear.Fit(WeaponCatalog.Get("carbine"), new GunSetup { sight = "holo" }), quiet = Gear.Fit(plain, new GunSetup { sight = "holo", muzzle = "suppressor" }); var less = GunBars.Number(plain, 1) - GunBars.Number(quiet, 1);
            Expect(l.primaryGear.muzzle == "", "looking keeps nothing"); Expect(less > 0 && Change(1) == $"\u2212{less:0} m", $"the range shows what Gear.Fit says ({Change(1)}, {less:0} m less)"); Expect(Change(0) == "" && Change(4) == "", "and nothing else moves"); if (hand is EveryHand.Pointer) Both(t, "gear_muzzle"); else t.Shot("gear_muzzle_" + me);
            yield return hand.Choose("Suppressor"); Expect(l.primaryGear.muzzle == "suppressor" && Change(1) == "", "pressed: on, and the numbers are the gun's own now"); yield return hand.Choose("Magazine0"); yield return hand.Rest("Extended mag"); yield return MenuGallery.Wait(0.8f); Expect(Text("Kind").Contains("45 rounds"), $"the bigger magazine is in the line under the name ({Text("Kind")})"); if (hand is EveryHand.Pointer) t.Shot("gear_magazine"); yield return hand.Choose("Extended mag"); Expect(On(1).magSize == 45, "and on the gun");
            // Turned by the finger, the paint, and a camo that has to be earned.
            yield return hand.Choose("Camo0"); yield return MenuGallery.Wait(0.3f); var a = MenuStage.Angle; yield return hand.Spin(MenuGallery.Find(h.Top, "Turntable")); if (hand is EveryHand.Keys == false) Expect(MenuStage.Angle < a - 20, $"the gun follows the hand ({a:0} to {MenuStage.Angle:0} degrees)"); if (hand is EveryHand.Pointer p) { yield return MenuGallery.Wait(1); a = MenuStage.Angle; yield return p.Drag(MenuGallery.Find(h.Top, "Turntable"), new Vector2(-300, 0)); Expect(MenuStage.Angle > a + 20, $"and a drag to the left ({a:0} to {MenuStage.Angle:0})"); }
            yield return hand.Rest("Tiger"); yield return MenuGallery.Wait(1.5f); Expect(l.primaryGear.camo == "", "looking at a camo keeps nothing"); Expect(MenuStage.Shown && MenuStage.Shown.GetComponentsInChildren<Renderer>().Any(r => r.sharedMaterial && r.sharedMaterial.name.EndsWith("_tiger")) || !Swatches.Of("tiger"), "but the gun on the turntable wears it"); if (hand is EveryHand.Pointer) Both(t, "gear_camo"); yield return hand.Choose("Tiger"); Expect(l.primaryGear.camo == "tiger" && On(1).parts.camo == "tiger", "tiger is on"); yield return hand.Choose("Camo0"); yield return hand.Choose("Gold"); Expect(l.primaryGear.camo == "tiger", "gold cannot be had for nothing");
            yield return hand.Choose("Muzzle0"); yield return hand.Choose("As it comes"); Expect(l.primaryGear.muzzle == "", "a part comes off again"); yield return hand.Tab(Classes.Get(0).name); yield return MenuGallery.Wait(0.3f); Expect(!Usable("Sight0") && Usable("Muzzle0"), "the Longbow keeps its scope, its muzzle is free"); yield return hand.Back(); Expect(h.Showing<MainMenu>(), "and back");
        }
        static bool Usable(string cell) => MenuGallery.Find(MenuHost.I.Top, cell).GetComponent<MenuEntry>().IsInteractable();

        /// <summary>The way through the saved text, and a class from before there were any parts.</summary>
        static IEnumerator Saved(ScenarioRunner t)
        {
            var h = MenuHost.I; Classes.Get(1).primaryGear = new GunSetup { sight = "3x", muzzle = "brake", camo = "rust" }; var again = JsonUtility.FromJson<SettingsData>(JsonUtility.ToJson(GameSettings.Data)); var g = again.classes[1].primaryGear; t.Expect(g.sight == "3x" && g.muzzle == "brake" && g.magazine == "" && g.camo == "rust", "a class comes back with its parts");
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(JsonUtility.FromJson<SettingsData>("{\"classes\":[{\"name\":\"Old\",\"primary\":\"ak\",\"secondary\":\"p9\",\"perks\":[\"swift\"]}]}")), GameSettings.Data); h.Open<ClassEditor>(); yield return MenuGallery.Wait(0.4f); t.Expect(Text("Weapon") == "KR-74" && Classes.Get(0).primaryGear.Bare, "a class from before opens with a gun as it comes"); h.Back();
        }

        static IEnumerator Gold(ScenarioRunner t)
        {
            var h = MenuHost.I; var d = GameSettings.Data; JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SettingsData()), d); h.Open<ClassEditor>(); yield return MenuGallery.Wait(2); t.Shot("gear_longbow"); h.Back(); d.selectedClass = 1; var l = Classes.Get(1); MenuEntry At(string name) => h.Top.Root.GetComponentsInChildren<MenuEntry>().LastOrDefault(e => e.name == name); void Press(string name) => At(name).Click();
            d.gunHeadshots.Add(new GunCount { gun = "carbine", count = 12 }); yield return Sweep(); h.Open<ClassEditor>(); yield return null; var watch = System.Diagnostics.Stopwatch.StartNew(); Press("Camo0"); t.Log($"the nine patterns opened in {watch.Elapsed.TotalMilliseconds:0} ms"); yield return null; t.Expect(Text("Goal") == "Gold: headshots 12 of 50", $"the way to gold is written there ({Text("Goal")})"); At("Gold").Focus(); yield return MenuGallery.Wait(1.2f); Both(t, "gear_gold"); Press("Gold"); t.Expect(l.primaryGear.camo == "", "at 12 it stays locked");
            d.gunHeadshots[0].count = 50; Press("Camo0"); yield return null; Press("Gold"); t.Expect(l.primaryGear.camo == "gold", "at 50 it is open"); l.primaryGear.sight = "holo"; l.primaryGear.magazine = "extended"; Press("Primary0"); yield return null; Press("Longbow .338"); t.Expect(l.primary == "longbow" && l.primaryGear.sight == "" && l.primaryGear.magazine == "extended" && l.primaryGear.camo == "", $"another gun keeps what fits it and what was earned on it (\"{l.primaryGear.sight}\", \"{l.primaryGear.magazine}\", \"{l.primaryGear.camo}\")"); h.Back(); yield return MenuGallery.Wait(0.3f);
        }

        /// <summary>Which headshots count, and when.</summary>
        static IEnumerator Counted(ScenarioRunner t)
        {
            var d = GameSettings.Data; d.gunHeadshots.Clear(); var g = new FakeGame(Local.View); var gun = Gear.Fit(WeaponCatalog.Get("ak"), new GunSetup { sight = "dot" }); GameSession.Config = new MatchConfig { scene = "MP_Outpost" }; yield return null;
            void Kill(Actor by, Actor who, HitZone zone) => GameEvents.RaiseKilled(new KillInfo { Killer = by, Victim = who, Final = new DamageInfo { Zone = zone, Weapon = gun, Type = DamageType.Bullet, Attacker = by } });
            Kill(g[0], g[7], HitZone.Head); Kill(g[0], g[8], HitZone.Head); Kill(g[0], g[9], HitZone.Chest); Kill(g[3], g[9], HitZone.Head); Kill(g[7], g[0], HitZone.Head); yield return null; t.Expect(Earned.Headshots("ak") == 0, "nothing is added while the match runs"); g.Phase = MatchPhase.Ended; yield return null; yield return null; t.Expect(Earned.Headshots("ak") == 2, $"two of the player's own at the end ({Earned.Headshots("ak")})"); yield return null; t.Expect(Earned.Headshots("ak") == 2, "and only once");
            MenuHost.I.CloseAll(); g.Phase = MatchPhase.Playing; g.Mode = GameMode.Zombies; Kill(g[0], g[7], HitZone.Head); g.Mode = GameMode.TeamDeathmatch; GameSession.Config = new MatchConfig { scene = MenuHooks.PracticeScene }; Kill(g[0], g[7], HitZone.Head); GameSession.Config = new MatchConfig { scene = "MP_Outpost" }; yield return null; Kill(g[0], g[7], HitZone.Head); Match.Current = null; yield return null; yield return null; t.Expect(Earned.Headshots("ak") == 3, $"neither Zombies nor the range, but a match that was left ({Earned.Headshots("ak")})");
            foreach (var a in g.Actors) UnityEngine.Object.Destroy(a.gameObject); Local.Player = null; HudState.Clear();
        }

        /// <summary>Gold is told at the end of the match that brought it, then on the class page until somebody has looked at it; a match without one says nothing.</summary>
        static IEnumerator Told(ScenarioRunner t)
        {
            var h = MenuHost.I; h.CloseAll(); var d = GameSettings.Data; JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SettingsData()), d); d.selectedClass = 0; Classes.Get(1).primary = "carbine"; Classes.Get(0).primary = "longbow"; d.gunHeadshots.Add(new GunCount { gun = "carbine", count = 49 }); GameSession.Config = new MatchConfig { scene = "MP_Outpost" };
            var g = new FakeGame(Local.View); yield return null; void Kill(string gun) => GameEvents.RaiseKilled(new KillInfo { Killer = g[0], Victim = g[7], Final = new DamageInfo { Zone = HitZone.Head, Weapon = WeaponCatalog.Get(gun), Type = DamageType.Bullet, Attacker = g[0] } });
            string Gold() => MenuGallery.Find(h.Top, "Gold line") is { } r && r.gameObject.activeInHierarchy ? r.GetComponent<TextMeshProUGUI>().text : "";
            Kill("ak"); Kill("carbine"); Kill("carbine"); g.Phase = MatchPhase.Ended; h.Open<EndScreen>(); yield return MenuGallery.Wait(3); t.Expect(Gold() == "Gold earned: VK-4 Carbine", $"the end of the match tells it ({Gold()})"); t.Shot("gold_end"); t.Expect(Earned.Headshots("carbine") == 51 && Earned.Headshots("ak") == 1, "and everything is counted"); h.CloseAll();
            foreach (var a in g.Actors) UnityEngine.Object.Destroy(a.gameObject); Match.Current = null; Local.Player = null; HudState.Clear(); yield return null; JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(JsonUtility.FromJson<SettingsData>(JsonUtility.ToJson(d))), d); // through the saved text
            int Marks() => h.Top.Root.GetComponentsInChildren<Shape>().Count(s => s.name == "New" && s.enabled); MenuEntry At(string name) => h.Top.Root.GetComponentsInChildren<MenuEntry>().LastOrDefault(e => e.name == name);
            h.Page<MainMenu>().Begin(); h.Open<ClassEditor>(); yield return MenuGallery.Wait(1.5f); t.Expect(Text("News") == "Gold earned: VK-4 Carbine", $"the class page says it ({Text("News")})"); t.Expect(Marks() == 3, $"marks beside the line, on the class and on the gun in the list ({Marks()})"); t.Shot("gold_news");
            At("Class 2").Click(); yield return null; t.Expect(Marks() == 4, $"in that class also on its camo ({Marks()})"); At("Camo0").Click(); yield return MenuGallery.Wait(2.5f); t.Expect(Text("News") == "" && Marks() == 1, $"looked at: only the pattern itself is still marked (\"{Text("News")}\", {Marks()})"); t.Shot("gold_seen"); At("Sight0").Click(); yield return null; At("Camo0").Click(); yield return null; t.Expect(Marks() == 0, $"and then nothing ({Marks()})"); h.Back(); yield return null;
        }

        static IEnumerator Picker(ScenarioRunner t)
        {
            var h = MenuHost.I; h.CloseAll(); JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SettingsData()), GameSettings.Data); Classes.Get(0).primaryGear.muzzle = "suppressor"; Classes.Get(1).primaryGear = new GunSetup { sight = "holo", muzzle = "brake", magazine = "extended", camo = "tiger" }; Classes.Get(1).secondaryGear.muzzle = "suppressor"; Classes.Get(4).primaryGear.sight = "3x"; var g = new FakeGame(Local.View) { Phase = MatchPhase.Loading, TimeLeft = 18 }; HudState.Alive = false; GameSettings.Data.selectedClass = 1; yield return MenuGallery.Wait(0.6f); if (!h.Showing<ClassPicker>()) h.Open<ClassPicker>(); yield return MenuGallery.Wait(0.4f); Both(t, "gear_picker");
            var marks = h.Top.Root.GetComponentsInChildren<UnityEngine.UI.Image>().Count(i => i.name == "Part" && i.enabled); t.Expect(marks == 6 || !IconSet.Get("gear_dot"), $"six parts are marked on the cards ({marks})"); var words = h.Top.Root.GetComponentsInChildren<TextMeshProUGUI>().Where(x => x.name == "Line").Select(x => x.text).ToList(); t.Expect(words[0] == "Assault rifle, 45 rounds\nHolographic, Muzzle brake, Extended mag", $"and named below them ({words[0].Replace("\n", " / ")})"); h.CloseAll(); foreach (var a in g.Actors) UnityEngine.Object.Destroy(a.gameObject); Match.Current = null; Local.Player = null; HudState.Clear(); yield return null;
        }
    }
}
