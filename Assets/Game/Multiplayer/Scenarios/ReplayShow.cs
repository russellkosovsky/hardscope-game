using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A short match, then pictures through its final-kill replay.</summary>
    public class ReplayShow : Scenario
    {
        public override MatchConfig Config => new() { mode = ScenarioRunner.Arg("-hsMode", "") == "snipers" ? GameMode.SnipersOnly : GameMode.TeamDeathmatch, scene = "MP_Outpost", friendlyBots = 6, enemyBots = 6, difficulty = BotDifficulty.Hardened, scoreLimit = 6, timeLimit = 600, spectate = true };
        public override IEnumerator Run(ScenarioRunner t)
        {
            var m = MultiplayerMatch.Current; var r = m.GetComponent<Replay>(); KillInfo last = default; void Keep(KillInfo k) => last = k; GameEvents.ActorKilled += Keep;
            yield return t.Until(() => r.Playing, 400f, "final kill plays"); GameEvents.ActorKilled -= Keep; t.Log($"{last.Killer.DisplayName} with {last.Final.Weapon.id} at {last.Final.Distance:0} m, {last.Final.Flags}"); var n = 0;
            while (r.Playing) { if (Time.frameCount % 22 == 0 && n < 9) t.Shot($"replay{n++}", null, 1280, 720); yield return null; }
            yield return t.Until(() => m.Phase == MatchPhase.Ended, 5f, "then the match ends"); t.Expect(Mathf.Approximately(Time.timeScale, 1f), "time runs normally again"); var shown = 0; foreach (var b in BotWorld.Instance.Bots) if (b.Body) shown++; t.Log($"{shown} live bodies back"); t.Shot("after", null, 1280, 720);
        }
    }
}
