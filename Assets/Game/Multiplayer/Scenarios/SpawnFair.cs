using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One bots-only match, and every life in it on a line: does anybody come back in an enemy's face? -hsMap MP_Highline -hsMode GunGame -hsSeed 7. Tools/bots/spawns.py plays a set of them and prints the table.</summary>
    public class SpawnFair : StillBots
    {
        protected override GameMode Mode => Pick("-hsMode", GameMode.FreeForAll);
        public override IEnumerator Run(ScenarioRunner t)
        {
            var c = GameSession.Config; var w = new GameObject("Watch").AddComponent<MatchWatch>(); t.Expect(Match.Current != null, "match started"); if (Match.Current == null) yield break; var stop = Time.time + 660f; while (Match.Current.ResultTitle.Length == 0 && Time.time < stop) yield return null;
            w.Report(t, false); w.Lives.Report(t, $"{c.scene[3..]}|{c.mode}|{c.seed}", true); t.Log($"slowest choice of a place {((MultiplayerMatch)Match.Current).Spawns.Slowest:0.00} ms, of {((MultiplayerMatch)Match.Current).Spawns.Places.Count()} places"); t.Expect(Match.Current.ResultTitle.Length > 0, "match reached its end"); t.Expect(w.FairSpawns, $"nobody comes back in an enemy's face ({w.Faced.Bad} of {w.Faced.All} did)");
        }
    }
}
