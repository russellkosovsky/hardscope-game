using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Menu to match to menu with the real modules: main menu, start, class picker, countdown, play, pause, leave, Zombies.</summary>
    public class RealFlow : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        public override IEnumerator Run(ScenarioRunner t)
        {
            LoadingCard.Install(); var h = MenuHost.I; yield return MenuGallery.Wait(0.5f); h.Page<MainMenu>().Begin(); yield return MenuGallery.Wait(0.3f); if (h.Showing<IntroOffer>()) h.Back(); h.Open<PlayScreen>(); yield return MenuGallery.Wait(0.3f); Play.Last.mode = GameMode.Domination; Play.Last.scoreLimit = 200; Play.Match(); yield return MenuGallery.Loaded();
            t.Log("in " + SceneManager.GetActiveScene().name); yield return t.Until(() => h.Showing<ClassPicker>(), 20, "class picker opens in the real match"); yield return MenuGallery.Wait(0.4f); t.Shot("r1_pick"); MenuGallery.Press(); yield return t.Until(() => Match.Current is { Phase: MatchPhase.Warmup }, 5, "picking starts the countdown"); yield return new WaitForSeconds(1.5f); t.Expect(Local.Actor && HudState.Visible, "the player is in and the HUD is up"); t.Shot("r2_countdown");
            yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing, 10, "match starts"); yield return new WaitForSeconds(9); t.Shot("r3_play"); h.Open<PauseMenu>(); h.Pause(true); yield return MenuGallery.Wait(0.4f); t.Shot("r4_pause"); h.Back(); yield return new WaitForSeconds(0.5f);
            if (Local.Actor && Local.Actor.IsAlive) { Local.Actor.Invulnerable = false; var foe = Actor.All.First(a => a.IsHostileTo(Local.Actor)); Local.Actor.ApplyDamage(new DamageInfo { Amount = 500, Attacker = foe, Weapon = WeaponCatalog.Get("longbow"), Zone = HitZone.Head, Distance = 48, Direction = Vector3.forward, Type = DamageType.Bullet }); } yield return new WaitForSeconds(0.8f); t.Shot("r5_death"); GameSession.ToMenu(); yield return MenuGallery.Loaded(); yield return MenuGallery.Wait(0.6f); t.Expect(h.Showing<MainMenu>(), "leaving returns to the main menu"); t.Expect(!HudState.Visible || HudRoot.I.Canvas.enabled == false, "no HUD over the menu"); t.Shot("r6_menu");
            Play.Zombies("ZM_Blackridge"); yield return MenuGallery.Loaded(); yield return new WaitForSeconds(6); t.Shot("r7_zombies"); yield return new WaitForSeconds(10); t.Shot("r8_zombies"); GameSession.ToMenu(); yield return MenuGallery.Loaded();
        }
    }
}
