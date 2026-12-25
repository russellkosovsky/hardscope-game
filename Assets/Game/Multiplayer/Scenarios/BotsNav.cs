using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>One bot with its legs only: crosses every generated link, then long routes between the map's spots. Nothing may fail or take far longer than the distance allows.</summary>
    public class BotsNav : Scenario
    {
        public override string Scene => "MP_Drydock"; const int Routes = 240;
        public override IEnumerator Run(ScenarioRunner t)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); var w = BotWorld.Instance; t.Log($"{NavLinks.All.Count} links in {clock.Elapsed.TotalMilliseconds:0} ms: {NavLinks.All.Count(l => Mathf.Abs(l.To.y - l.From.y) < 0.6f)} jumps or vaults, {NavLinks.All.Count(l => l.BothWays && Mathf.Abs(l.To.y - l.From.y) >= 0.6f)} climbs, {NavLinks.All.Count(l => !l.BothWays)} one-way"); t.Expect(!NavLinks.All.Any(l => NavLinks.Solid(l.From) || NavLinks.Solid(l.To)), "no link leads into or out of something solid");
            var bot = BotActor.Create("Walker", Team.Alpha, BotTuning.Instance.regular, BotPersona.Make("Walker", BotStyle.Rusher, 0), null); bot.Spawn(w.Lanes[0].Position, 0, new Loadout()); w.enabled = false;
            var cam = new GameObject("Cam").AddComponent<Camera>(); Local.View = cam; int fails = 0, used = 0, shots = 0;
            foreach (var l in NavLinks.All.Take(80))
                foreach (var back in new[] { false, true })
                {
                    if (back && !l.BothWays) continue; var a = back ? l.To : l.From; var b = back ? l.From : l.To; var way = b - a; way.y = 0; bot.Motor.Place(a); bot.Aim.Reset(Quaternion.LookRotation(way).eulerAngles.y); yield return null;
                    var end = Time.time + 8f; var flew = false;
                    while (Time.time < end && !(bot.Motor.Arrived && Vector3.Distance(bot.transform.position, b) < 1.3f))
                    {
                        bot.Motor.GoTo(b, Pace.Run, 0.6f); Drive(bot);
                        if (!bot.Motor.Grounded && !flew)
                        {
                            flew = true; used++;
                            if (shots < 4 && Mathf.Abs(b.y - a.y) > 0.8f) { cam.transform.position = a - way.normalized * 3 + Vector3.up * 3f + Vector3.Cross(Vector3.up, way.normalized) * 3f; cam.transform.LookAt((a + b) / 2 + Vector3.up); for (var i = 0; i < 9; i++) { Drive(bot); yield return null; } t.Shot("link" + shots++, cam, 960, 540); }
                        }
                        yield return null;
                    }
                    if (Vector3.Distance(bot.transform.position, b) > 1.6f) { fails++; if (fails < 8) t.Log($"link failed {a} -> {b} back {back}, ended {bot.transform.position} failed {bot.Motor.Failed}"); }
                }
            t.Expect(fails == 0, $"every link crossed ({used} in the air, {fails} failed)"); var spots = w.Lanes.Concat(w.Perches).Concat(w.Covers).ToList(); var bad = 0; var slow = 0; bot.Motor.Place(spots[0].Position);
            for (var n = 0; n < Routes; n++)
            {
                var s = spots[Random.Range(0, spots.Count)]; if (!bot.Motor.GoTo(s.Position, Pace.Sprint) && bot.Motor.Failed) { bad++; t.Log($"no path {bot.transform.position} -> {s.Position}"); yield return new WaitForSeconds(0.6f); continue; }
                var length = bot.Motor.PathLength(); var at = Time.time; var trail = ""; var mark = at;
                while (Time.time - at < 6f + length / 3f && Vector3.Distance(bot.transform.position, s.Position) > 1.2f) { bot.Motor.GoTo(s.Position, Pace.Sprint); Drive(bot); if (Time.time > mark) { mark += 1f; trail += $" {bot.transform.position:0.0}{(bot.Motor.Going ? "" : "!")}{bot.Motor.Remaining:0}"; } yield return null; }
                if (Vector3.Distance(bot.transform.position, s.Position) > 1.3f) { slow++; t.Log($"late: at {bot.transform.position}, wanted {s.Position}, path {length:0} m, trail{trail}"); bot.Motor.Place(s.Position); }
                yield return new WaitForSeconds(0.55f);
            }
            t.Expect(bad == 0 && slow == 0, $"{Routes} routes walked, {bad} without a path, {slow} late, nudges {bot.Motor.Unstuck}");
            yield return Corners(t, bot, spots);
        }
        /// <summary>From rest, three to thirty centimetres before a bend in the path. The agent strikes a corner off only within one centimetre, so legs that stop just short of it wait there for good.</summary>
        static IEnumerator Corners(ScenarioRunner t, BotActor bot, List<Spot> spots)
        {
            var path = new NavMeshPath(); int tried = 0, stood = 0;
            for (var n = 0; n < 1000 && tried < 120; n++)
            {
                var to = spots[Random.Range(0, spots.Count)].Position; if (!NavMesh.CalculatePath(spots[Random.Range(0, spots.Count)].Position, to, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete || path.corners.Length < 4) continue;
                var c = path.corners; var i = Random.Range(1, c.Length - 2); if (Vector3.Distance(c[i - 1], c[i]) < 0.5f || Vector3.Distance(c[i], c[i + 1]) < 1.5f || NavMesh.Raycast(c[i - 1], c[i], out _, NavMesh.AllAreas) || NavMesh.Raycast(c[i], c[i + 1], out _, NavMesh.AllAreas)) continue; // jumps have their own check
                tried++; bot.Motor.Place(c[i] + (c[i - 1] - c[i]).normalized * Random.Range(0.03f, 0.3f)); var from = bot.transform.position; var far = 0f;
                for (var end = Time.time + 1f; Time.time < end && far < 1f;) { bot.Motor.GoTo(to, Pace.Run); Drive(bot); far = Mathf.Max(far, Vector3.Distance(from, bot.transform.position)); yield return null; }
                if (far < 1f) stood++;
            }
            t.Expect(tried > 60 && stood == 0, $"sets off from a standstill just before a corner ({stood} of {tried} stood there)");
        }
        static void Drive(BotActor b)
        {
            var to = b.Motor.Ahead(2f) - b.transform.position; if (new Vector2(to.x, to.z).sqrMagnitude > 0.05f) b.Aim.Step(new Vector2(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0), 2.5f, 0.9f, 500f, 0, 10f, Time.deltaTime);
            b.Motor.Step(Time.time, Time.deltaTime); b.Body.SetLocomotion(b.Motor.Velocity, b.Motor.Grounded, b.Motor.Stance, b.Motor.Sprinting, b.Motor.Sliding); b.Body.SetAim(b.Aim.Direction, 0.2f); b.transform.rotation = Quaternion.Euler(0, b.Aim.Angles.x, 0);
        }
    }
    public class BotsNavOutpost : BotsNav { public override string Scene => "MP_Outpost"; }
}
