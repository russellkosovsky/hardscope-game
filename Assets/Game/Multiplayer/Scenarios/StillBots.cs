using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One bots-only match, watched for bots that stand about. -hsMap MP_Highline -hsMode Domination -hsBots Recruit -hsSeed 7; Tools/bots/still.py plays a set of them and adds them up.</summary>
    public class StillBots : BotsTdm
    {
        protected override GameMode Mode => Pick("-hsMode", GameMode.TeamDeathmatch);
        public override MatchConfig Config { get { var c = base.Config; c.scene = ScenarioRunner.Arg("-hsMap", "MP_Outpost"); c.seed = int.Parse(ScenarioRunner.Arg("-hsSeed", "1")); c.scoreLimit = int.Parse(ScenarioRunner.Arg("-hsLimit", c.mode switch { GameMode.Domination => "130", GameMode.FreeForAll => "25", GameMode.SnipersOnly => "40", GameMode.GunGame => "0", _ => "60" })); return c; } }
        public override IEnumerator Run(ScenarioRunner t)
        {
            var c = GameSession.Config; var tag = $"{c.scene[3..]}|{c.mode}|{c.difficulty}|{c.seed}"; var w = new GameObject("Watch").AddComponent<MatchWatch>(); t.Expect(Match.Current != null, "match started"); if (Match.Current == null) yield break;
            var stop = Time.time + 660f; while (Match.Current.ResultTitle.Length == 0 && Time.time < stop) yield return null;
            w.Report(t, false); w.Still.Report(t, tag); t.Expect(Match.Current.ResultTitle.Length > 0, "match reached its end");
        }
    }
}
