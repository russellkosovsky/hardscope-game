using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Measures every difficulty on the range: time from sight to first shot, and share of shots that hit a strafing target at 30 m (rifle) and 40 m (sniper). -hsBots Regular -hsGuns carbine measures only that, under three minutes of game.</summary>
    public class BotsAim : Scenario
    {
        public override string Scene => "Dev_Range"; const int Trials = 22;
        public override IEnumerator Run(ScenarioRunner t)
        {
            var only = ScenarioRunner.Arg("-hsBots", "");
            foreach (BotDifficulty d in System.Enum.GetValues(typeof(BotDifficulty)))
                foreach (var gun in ScenarioRunner.Arg("-hsGuns", "carbine,longbow").Split(','))
                {
                    if (!d.ToString().Contains(only)) continue;
                    var goal = d switch { BotDifficulty.Recruit => 0.08f, BotDifficulty.Regular => 0.14f, BotDifficulty.Hardened => 0.4f, _ => 0.46f };
                    var bot = BotActor.Create(d.ToString(), Team.Alpha, BotTuning.Instance.For(d), BotPersona.Make(d.ToString(), BotStyle.Objective, 0), null); var go = new GameObject("Dummy"); go.SetActive(false); var dummy = go.AddComponent<DummyActor>(); dummy.Team = Team.Bravo; dummy.Watcher = bot.transform; dummy.Distance = gun == "longbow" ? 40f : 30f; dummy.ResetHealth(1e6f);
                    var react = 0f; var first = 0f; var fastest = 9f; var n = 0; var flags = 0; void OnShot(ShotEvent e) { if (e.Shooter == bot && (e.Flags & ShotFlags.QuickScope) != 0) flags++; } GameEvents.ShotFired += OnShot;
                    for (var i = 0; i < Trials; i++)
                    {
                        go.SetActive(false); bot.Spawn(new Vector3(-5, 0, 14), Random.Range(-25f, 25f), new Loadout { primary = gun, secondary = "", lethal = LethalType.None, tactical = TacticalType.None }, 0f); yield return new WaitForSeconds(0.6f); bot.Brain.Reset();
                        dummy.Place(); go.SetActive(true); var at = Time.time; var shots = bot.Gun.ShotsFired; var aware = 0f; Contact c = null;
                        while (Time.time - at < 7f) { c ??= bot.Senses.Contacts.Find(x => x.Actor == dummy); if (aware == 0f && c != null && c.Aware(Time.time)) aware = Time.time - c.VisibleSince; if (bot.Gun.ShotsFired > shots) { var s = Time.time - c.VisibleSince; first += s; fastest = Mathf.Min(fastest, s); react += aware; n++; shots = int.MaxValue; } yield return null; }
                    }
                    GameEvents.ShotFired -= OnShot; var acc = (float)bot.Gun.ShotsHit / Mathf.Max(1, bot.Gun.ShotsFired); t.Log($"{d} {gun}: acts after {react / n * 1000:0} ms, first shot {first / n * 1000:0} ms (fastest {fastest * 1000:0}), hits {acc:P0} of {bot.Gun.ShotsFired} shots, {bot.Gun.ShotsFired / (Trials * 7f):0.0} shots/s, quickscoped {flags}");
                    if (gun == "carbine") t.Expect(Mathf.Abs(acc - goal) < Mathf.Max(0.035f, goal * 0.2f), $"{d} accuracy near {goal:P0}"); t.Expect(fastest >= BotTuning.Instance.For(d).firstDamage, "never fires sooner than promised"); Object.Destroy(bot.gameObject); Object.Destroy(go); yield return null;
                }
        }
    }
}
