using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Starts matches the way the menu does, one after another, and leaves each at a different moment: alive, dead, at the class picker, in the countdown, on the end screen.
    /// The class picker must come up every time, nothing of a match may survive it, and the firing range must stay a range.
    /// </summary>
    public class ComeAndGo : Scenario
    {
        enum When { Alive, Dead, Picker, Countdown, Ended }
        static readonly (GameMode mode, string map, When leave)[] Visits =
        {
            (GameMode.TeamDeathmatch, "MP_Outpost", When.Alive), (GameMode.FreeForAll, "MP_Drydock", When.Alive), (GameMode.Domination, "MP_Outpost", When.Alive), (GameMode.SnipersOnly, "MP_Outpost", When.Picker), (GameMode.Domination, "MP_Drydock", When.Countdown),
            (GameMode.GunGame, "MP_Outpost", When.Alive), (GameMode.TeamDeathmatch, "MP_Drydock", When.Dead), (GameMode.SnipersOnly, "MP_Outpost", When.Ended), (GameMode.TeamDeathmatch, "MP_Outpost", When.Alive)
        };
        public override string Scene => GameSession.MenuScene;

        public override IEnumerator Run(ScenarioRunner t)
        {
            foreach (var (mode, map, leave) in Visits)
            {
                GameSession.Start(new MatchConfig { mode = mode, scene = map, friendlyBots = 5, enemyBots = 6, scoreLimit = mode == GameMode.GunGame ? 0 : 500, timeLimit = 600 }); yield return null; yield return null; var what = $"{mode} on {map}";
                if (leave is When.Picker or When.Countdown)
                {
                    yield return new WaitForSeconds(0.4f); t.Expect(Match.Current is { Phase: MatchPhase.Loading } && UiState.MenuOpen, "class picker comes up for " + what);
                    if (leave == When.Countdown) { Match.Current.RequestSpawn(new Loadout()); yield return new WaitForSeconds(2f); t.Expect(Match.Current.Phase == MatchPhase.Warmup, "counting down"); }
                }
                else
                {
                    yield return QuitMidReplay.Begin(t, what); var m = MultiplayerMatch.Current; if (m.Rules.StreaksAllowed > 0) m.Streaks.Use(Local.Actor, 0, null); if (m.Rules.StreaksAllowed > 2) m.Streaks.Use(Local.Actor, 2, null); yield return new WaitForSeconds(3f);
                    if (leave == When.Dead) { BotActor foe; while (!(foe = QuitMidReplay.Living(Team.Bravo))) yield return null; if (Local.Actor.IsAlive) QuitMidReplay.Shoot(foe, Local.Actor); yield return null; t.Expect(!Local.Actor.IsAlive, "dead when leaving"); }
                    if (leave == When.Alive) { yield return t.Until(() => Local.Actor.IsAlive, 8f, "alive when leaving"); }
                    if (leave == When.Ended) { m.Win(Local.Actor); yield return t.Until(() => m.Phase == MatchPhase.Ended, 20f, "match over"); yield return new WaitForSeconds(1f); }
                }
                yield return QuitMidReplay.Leave(t, $"{leave} moment of {what}");
            }
            // What "Firing range" in the main menu does.
            GameSession.Start(new MatchConfig { scene = MenuHooks.PracticeScene, friendlyBots = 0, enemyBots = 0, scoreLimit = 0, timeLimit = 0 }); yield return new WaitForSeconds(3f);
            var players = 0; foreach (var a in Actor.All) if (a.IsLocalPlayer) players++; t.Expect(!MultiplayerMatch.Current && !BotWorld.Exists && HudState.Streaks.Count == 0, "no match on the firing range"); t.Expect(players == 1, $"one player on the range ({players})"); t.Shot("range", null, 1280, 720);
            GameSession.ToMenu(); yield return null; yield return null;
        }
    }
}
