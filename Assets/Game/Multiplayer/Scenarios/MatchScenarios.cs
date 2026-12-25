using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A bots-only match to the score limit. Override the scene with --scene, the rest in the subclasses.</summary>
    public class BotsTdm : Scenario
    {
        protected virtual GameMode Mode => GameMode.TeamDeathmatch; protected virtual int Limit => 75; protected virtual float Minutes => 10f;
        protected static T Pick<T>(string key, T fallback) where T : struct => System.Enum.TryParse(ScenarioRunner.Arg(key, ""), true, out T v) ? v : fallback;
        public override MatchConfig Config => new() { mode = Mode, scene = "Dev_Range", friendlyBots = 6, enemyBots = 6, difficulty = Pick("-hsBots", BotDifficulty.Regular), scoreLimit = Limit, timeLimit = Minutes * 60f, spectate = true };
        public override IEnumerator Run(ScenarioRunner t)
        {
            var w = new GameObject("Watch").AddComponent<MatchWatch>(); t.Expect(Match.Current != null, "match started"); if (Match.Current == null) yield break;
            yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing, 12f, "play begins"); var shots = int.Parse(ScenarioRunner.Arg("-hsShots", "4")); var next = Time.time + 6f; var n = 0; var stop = Time.time + Minutes * 60f + 30f;
            while (Match.Current.Phase == MatchPhase.Playing && Time.time < stop) { if (n < shots && Time.time > next) { t.Shot($"{Mode}_{n++:00}", null, 1280, 720); next = Time.time + 7f; } yield return null; }
            t.Expect(Match.Current.Phase == MatchPhase.Ended, "match reached its end"); w.Report(t); Check(t, w);
        }
        protected virtual void Check(ScenarioRunner t, MatchWatch w)
        {
            t.Expect(w.Stuck == 0, "nobody stuck"); t.Expect(w.QuickKills == 0, "no kill within 250 ms of first sight"); t.Expect(w.FairSpawns, $"nobody comes back in an enemy's face ({w.Faced.Bad} of {w.Faced.All} did)");
        }
    }
    public class BotsFfa : BotsTdm { protected override GameMode Mode => GameMode.FreeForAll; protected override int Limit => 30; }
    public class BotsDom : BotsTdm { protected override GameMode Mode => GameMode.Domination; protected override int Limit => 200; }
    public class BotsSnipers : BotsTdm { protected override GameMode Mode => GameMode.SnipersOnly; protected override int Limit => 50; }
    public class BotsGunGame : BotsTdm { protected override GameMode Mode => GameMode.GunGame; protected override int Limit => 0; }
}
