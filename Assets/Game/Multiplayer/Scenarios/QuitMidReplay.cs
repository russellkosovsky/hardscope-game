using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Leaves for the menu in the middle of a kill cam, of the final replay and of a falling nuke, starting a new match each time. Any error in the log fails the run; nothing of a match may survive it.</summary>
    public class QuitMidReplay : Scenario
    {
        public override MatchConfig Config => Plan(); static MatchConfig Plan() => new() { mode = GameMode.TeamDeathmatch, scene = "MP_Outpost", friendlyBots = 5, enemyBots = 6, scoreLimit = 0, timeLimit = 600 };
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t, "first match"); var me = Local.Actor; BotActor foe; while (!(foe = Living(Team.Bravo))) yield return null; Shoot(foe, me); yield return t.Until(() => Playing, 3f, "kill cam runs"); yield return new WaitForSeconds(0.5f); yield return Leave(t, "kill cam");

            GameSession.Start(Plan()); yield return null; yield return null; yield return Begin(t, "second match"); while (!(foe = Living(Team.Bravo))) yield return null; Shoot(Local.Actor, foe); yield return null; MultiplayerMatch.Current.Win(Local.Actor);
            yield return t.Until(() => Playing, 6f, "final replay runs"); yield return new WaitForSeconds(0.6f); yield return Leave(t, "final replay");

            GameSession.Start(Plan()); yield return null; yield return null; yield return Begin(t, "third match"); MultiplayerMatch.Current.Streaks.Use(Local.Actor, 3, null); MultiplayerMatch.Current.Streaks.Use(Local.Actor, 2, null); yield return new WaitForSeconds(4f); yield return Leave(t, "nuke and gunship");

            GameSession.Start(Plan()); yield return null; yield return null; yield return Begin(t, "fourth match"); var kills = 0; void Count(KillInfo k) => kills++; GameEvents.ActorKilled += Count; yield return new WaitForSeconds(30f); GameEvents.ActorKilled -= Count; t.Expect(kills > 3, $"which plays normally ({kills} kills in 30 s)"); t.Expect(BotWorld.Instance.Bots.Count == 11, "with eleven bots");
        }
        static bool Playing => MultiplayerMatch.Current && MultiplayerMatch.Current.GetComponent<Replay>().Playing;
        internal static BotActor Living(Team team) => BotWorld.Instance.Bots.Find(b => b.IsAlive && b.Team == team && !b.Invulnerable);
        internal static void Shoot(Actor by, Actor at) { at.Invulnerable = false; at.ApplyDamage(new DamageInfo { Amount = 900, Attacker = by, Weapon = by.CurrentWeapon, Type = DamageType.Bullet, Zone = HitZone.Chest, Point = at.BodyCenter, Direction = (at.BodyCenter - by.EyePosition).normalized, Distance = 20, Force = 40 }); }
        /// <summary>From the loading screen to three seconds of play, picking a class the way the menu would.</summary>
        internal static IEnumerator Begin(ScenarioRunner t, string what)
        {
            t.Expect(MultiplayerMatch.Current, what + " exists"); yield return new WaitForSeconds(0.4f); t.Expect(UiState.MenuOpen == (Match.Current.Mode != GameMode.GunGame), $"class picker {(Match.Current.Mode == GameMode.GunGame ? "stays away" : "comes up")} for the {what}"); Match.Current.RequestSpawn(new Loadout()); yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing, 12f, what + " is being played"); yield return new WaitForSeconds(3f);
        }
        /// <summary>Quits to the menu and checks that the match is really gone.</summary>
        internal static IEnumerator Leave(ScenarioRunner t, string during)
        {
            GameSession.ToMenu(); yield return null; yield return null; yield return new WaitForSecondsRealtime(0.3f); int Left<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include).Length;
            var actors = 0; foreach (var a in Actor.All) if (a is BotActor or AirTarget || a.IsLocalPlayer) actors++;
            t.Expect(Left<MultiplayerMatch>() + Left<Replay>() + Left<BotWorld>() + Left<BotActor>() + Left<GunshipActor>() + actors == 0 && !BotWorld.Exists && Match.Current == null, $"nothing left after quitting during the {during}"); t.Expect(Mathf.Approximately(Time.timeScale, 1f), "time runs normally"); t.Expect(Local.View == null || Local.View.isActiveAndEnabled, "no dead camera in Local.View"); var ears = 0; foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude)) if (l.enabled) ears++; t.Expect(Left<SoldierVisual>() == 0 && ears == 1, $"no bodies left behind and one pair of ears ({Left<SoldierVisual>()}, {ears})");
        }
    }
}
