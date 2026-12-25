using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>The loading picture, the way the game uses it: up in the frame of the press, one load per press, the old match frozen behind it, gone as soon as the new scene is past its first frames.</summary>
    public class LoadingFlow : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        int _loads; float _loadedAt; int _loadedFrame;
        void Count(Scene s, LoadSceneMode m) { _loads++; _loadedAt = Time.realtimeSinceStartup; _loadedFrame = Time.frameCount; }

        /// <summary>Follows one load from press to clear view.</summary>
        IEnumerator Follow(ScenarioRunner t, string what, bool frozen, int loads = 1)
        {
            var click = Time.realtimeSinceStartup; _loads = 0; t.Expect(LoadingCard.Up, what + ": the card is up in the frame of the press"); var still = true; var blocked = true; var steps = 0; var last = -1f; yield return null; blocked &= UiState.MenuOpen;
            while (LoadingCard.Up)
            {
                if (_loads == 0) { still &= !frozen || Time.timeScale == 0; if (LoadingCard.Progress > last) { steps++; last = LoadingCard.Progress; } }
                else Capture.Glimpse();   // the real game draws behind the card, see there
                blocked &= UiState.MenuOpen; yield return null;
            }
            t.Expect(_loads == loads, $"{what}: {loads} load{(loads > 1 ? "s" : "")} ({_loads})"); t.Expect(still, what + ": what is left behind stands still"); t.Expect(blocked, what + ": no input reaches the player"); t.Expect(Time.timeScale == 1, what + ": time runs in the new scene");
            t.Log($"{what}: loaded after {_loadedAt - click:0.00} s, clear {Time.realtimeSinceStartup - _loadedAt:0.00} s and {Time.frameCount - _loadedFrame} frames later, {steps} progress steps");
        }

        /// <summary>Every enemy hits the player once, a blast touches everybody around and everybody throws grenades: whatever remembers them must have let go of them in the menu. A routine of its own, because the names in a running one hold on to them as well.</summary>
        static IEnumerator Hurt(ScenarioRunner t)
        {
            var me = Local.Actor; me.Invulnerable = false; var hits = 0; foreach (var a in Match.Current.Players) if (a.IsHostileTo(me)) { me.ApplyDamage(new DamageInfo { Amount = 5, Type = DamageType.Bullet, Attacker = a, Point = me.BodyCenter, Direction = Vector3.forward }); hits++; }
            Ballistics.Explode(me.BodyCenter + Vector3.up, 40f, 10f, null, null);
            // The player kills one of them and gets a medal for it: the interface shows both and must not remember who it was.
            foreach (var a in Match.Current.Players) if (a.IsHostileTo(me) && a.IsAlive) { a.ApplyDamage(new DamageInfo { Amount = 1000, Type = DamageType.Bullet, Attacker = me, Point = a.BodyCenter, Direction = Vector3.forward }); t.Expect(!a.IsAlive, "the player has killed one of them"); break; }
            GameEvents.RaiseMedal(me, "headshot", "Headshot", 25);
            // Everybody throws, high above the map: half of it has gone off when the match is left, half is still in the air.
            var n = 0; foreach (var a in Match.Current.Players) foreach (var kind in new[] { LethalType.Frag, LethalType.Sticky }) Throwables.Current.Throw(a, kind, a.EyePosition + Vector3.up * 60f, Vector3.up * 12f, n++ % 2 == 0 ? 0.1f : 60f);
            foreach (var kind in new[] { TacticalType.Flash, TacticalType.Smoke }) Throwables.Current.Throw(me, kind, me.EyePosition + Vector3.up * 60f, Vector3.up, 0.1f); yield return new WaitForSeconds(0.2f); t.Expect(me.Health < me.MaxHealth, $"{hits} enemies and a blast have hurt the player ({me.Health:0} of {me.MaxHealth:0})");
        }

        static float Textures => Texture.currentTextureMemory / 1048576f;
        /// <summary>What a finished match leaves behind while the player looks at the menu: nothing that another sweep would find, and nothing that somebody still holds on to. (The editor keeps textures for itself, so the second part counts in the finished game.)</summary>
        static IEnumerator Swept(ScenarioRunner t, string what, float before, System.Collections.Generic.Dictionary<string, int> had)
        {
            const float most = 30;
            var left = Textures; System.GC.Collect(); yield return Resources.UnloadUnusedAssets(); yield return null; t.Expect(left - Textures < 8, $"{what} is swept out ({left:0} MB of textures, {Textures:0} after another sweep)");
            var held = Textures - before; t.Expect(Application.isEditor || held < most, $"{what} is held by nobody ({held:0} MB more than before it, {most:0} allowed)"); if (held < most || Application.isEditor) yield break; foreach (var l in Held.Textures(had)) t.Log("held: " + l); foreach (var l in Held.Report(20)) t.Log("gone, but held: " + l);
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            LoadingCard.Install(); InputHints.Forced = Device.Trackpad; SceneManager.sceneLoaded += Count; var h = MenuHost.I; yield return MenuGallery.Wait(0.3f); h.Page<MainMenu>().Begin(); yield return MenuGallery.Wait(0.3f); if (h.Showing<IntroOffer>()) h.Back();
            var c = Play.Last; c.mode = GameMode.Domination; c.scene = "MP_Drydock"; c.friendlyBots = c.enemyBots = 3; c.scoreLimit = 200; h.Open<PlayScreen>(); yield return MenuGallery.Wait(0.3f); for (var i = 0; i < 4; i++) { Capture.Glimpse(); yield return null; } var menu = Textures; var had = Held.Now();

            // Start pressed three times in a row.
            MenuGallery.Press(); MenuGallery.Press(); yield return null; MenuGallery.Press(); yield return Follow(t, "match", false);
            yield return t.Until(() => h.Showing<ClassPicker>(), 3, "the class picker is waiting under the card"); t.Expect(Match.Current is { Phase: MatchPhase.Loading }, "and the match has not started without the player"); MenuGallery.Press(); yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing, 12, "the match plays"); yield return new WaitForSeconds(1);
            yield return Hurt(t);
            h.Open<PauseMenu>(); yield return MenuGallery.Wait(0.3f); GameSession.ToMenu(); GameSession.ToMenu(); yield return Follow(t, "leave", true); t.Expect(h.Showing<MainMenu>(), "the main menu is there"); yield return Swept(t, "the match", menu, had);
            Play.Zombies("ZM_Blackridge"); yield return Follow(t, "zombies", false); yield return new WaitForSeconds(2); t.Expect(HudState.Round >= 0 && Match.Current != null, "Zombies runs"); yield return Hurt(t); Play.Range(); yield return Follow(t, "range", true); GameSession.ToMenu(); yield return Follow(t, "home", true); yield return Swept(t, "Zombies and the range", menu, had);

            // Another destination while the first is still loading, and once more while the card fades: the last word counts.
            Play.Range(); yield return null; yield return null; GameSession.ToMenu(); yield return Follow(t, "change of mind", false, 2); t.Expect(h.Showing<MainMenu>() && SceneManager.GetActiveScene().name == GameSession.MenuScene, "the change of mind ends in the menu");
            _loads = 0; Play.Range(); while (_loads == 0) yield return null; for (var i = 0; i < 6; i++) yield return null; t.Expect(LoadingCard.Up, "the card is still fading"); GameSession.ToMenu(); yield return Follow(t, "during the fade", true); t.Expect(h.Showing<MainMenu>(), "and that ends in the menu too");

            // The first picture of a scene makes the editor compile its shaders, which would count as loading: so pictures come after the clock has stopped.
            foreach (var (name, scene, mode) in new[] { ("drydock", "MP_Drydock", GameMode.Domination), ("outpost", "MP_Outpost", GameMode.SnipersOnly), ("blackridge", "ZM_Blackridge", GameMode.Zombies), ("range", MenuHooks.PracticeScene, GameMode.TeamDeathmatch), ("menu", GameSession.MenuScene, GameMode.TeamDeathmatch) }) { GameSession.Config = new MatchConfig { mode = mode, scene = scene, scoreLimit = scene == MenuHooks.PracticeScene ? 0 : 50 }; LoadingCard.Show(scene); yield return null; t.Shot("card_" + name); }
            foreach (var (name, w, hgt) in new[] { ("1280", 1280, 800), ("3456", 3456, 2234), ("wide", 2560, 1080) }) { GameSession.Config = new MatchConfig { mode = GameMode.Domination, scoreLimit = 200 }; LoadingCard.Show("MP_Drydock"); yield return null; t.Shot("size_" + name, w: w, h: hgt); }
            LoadingCard.Hide(); SceneManager.sceneLoaded -= Count;
        }
    }
}
