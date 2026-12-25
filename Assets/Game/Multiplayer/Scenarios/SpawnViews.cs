using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Does everybody who comes to life see where they are? On every map: which spawn markers look at a wall or stand at one, what SpawnView makes of them, and that every place a match uses (all modes take theirs from SpawnDirector) has its six metres of view and its metre of room.
    ///   python3 -I Tools/app.py play SpawnViews dir --seconds 300 [-- -hsMaps MP_Drydock -hsPictures 1]    pictures: every marker that was changed, before and after; 2 = all places; 3 = also those of the modes without sides
    /// </summary>
    public class SpawnViews : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        static readonly MarkerType[] Kinds = { MarkerType.SpawnAlpha, MarkerType.SpawnBravo, MarkerType.SpawnAny };

        public override IEnumerator Run(ScenarioRunner t)
        {
            var pictures = int.Parse(ScenarioRunner.Arg("-hsPictures", "0")); foreach (var map in ScenarioRunner.Arg("-hsMaps", "MP_Drydock,MP_Outpost,MP_Highline").Split(',')) yield return Map(t, map, pictures);
        }

        static IEnumerator Map(ScenarioRunner t, string map, int pictures)
        {
            GameSession.Config = new MatchConfig { scene = map, mode = GameMode.TeamDeathmatch, friendlyBots = 0, enemyBots = 0, spectate = true }; yield return SceneManager.LoadSceneAsync(map); yield return new WaitForSeconds(0.5f); if (Match.Current is MonoBehaviour m) m.enabled = false; var cam = Reel.Eye(Vector3.up * 3, Vector3.forward, 60); yield return null;
            var w = Physics.defaultPhysicsScene; int turned = 0, moved = 0, lost = 0, all = 0; var sides = new System.Collections.Generic.List<(Vector3 raw, Vector3 at)>[3]; void Shot(string n, Vector3 feet, float yaw) { cam.transform.SetPositionAndRotation(feet + Vector3.up * SpawnView.Eye, Quaternion.Euler(0, yaw, 0)); cam.fieldOfView = 58; t.Shot(n, cam, 480, 310); }
            foreach (var kind in Kinds)
            {
                var list = sides[(int)kind] = new(); foreach (var x in MapMarker.Find(kind).OrderBy(x => x.transform.position.x).ThenBy(x => x.transform.position.z))
                {
                    all++; if (!NavMesh.SamplePosition(x.transform.position, out var h, 2f, NavMesh.AllAreas)) { t.Fail($"{map}: {kind} at {x.transform.position:0.0} is off the navmesh"); continue; }
                    var (from, look) = (h.position, x.transform.eulerAngles.y); var advice = SpawnView.Advice(w, from, look, out var ok, out var at, out var yaw); list.Add((from, at)); if (advice == null) continue;
                    if (!ok) lost++; else if ((from - at).sqrMagnitude > 0.0025f) moved++; else turned++; var name = $"{map[3..]}_{kind.ToString()[5..]}_{all:00}"; t.Log($"{name} {advice}");
                    if (pictures > 0) { Shot(name + "_a", from, look); yield return null; Shot(name + "_b", at, yaw); yield return null; }
                }
            }
            t.Log($"{map}: {all} markers, {turned} have to be turned, {moved} moved, {lost} beyond help"); if (lost > 0) t.Log($"{map}: a match leaves those out");
            bool Sees(Vector3 a, Vector3 b) => new[] { 1f, 1.65f }.Any(u => new[] { -0.6f, 0f, 0.6f }.Any(d => !Physics.Linecast(a + new Vector3(d, 1.68f, 0), b + Vector3.up * u, Layers.SightMask, QueryTriggerInteraction.Ignore)));
            int before = 0, after = 0; foreach (var a in sides[0]) foreach (var b in sides[1]) { if (Sees(a.raw, b.raw)) before++; if (Sees(a.at, b.at)) after++; } t.Expect(after <= before, $"{map}: no more spawns of the two sides see each other than before ({before}, now {after})");
            // As at the start of a match: without the jumps and drops bots are taught, a place must be left on foot.
            NavLinks.Clear(); var path = new NavMeshPath(); var home = sides[0][0].at; bool Leaves(Vector3 p) => NavMesh.CalculatePath(p, home, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            for (var i = 0; i < 10; i++)
            {
                var alone = i >= 5; Random.InitState(100 + i); var clock = System.Diagnostics.Stopwatch.StartNew(); var d = new SpawnDirector(alone); var took = clock.Elapsed.TotalMilliseconds; var places = d.Places.ToArray(); var bad = places.Where(p => !SpawnView.Good(w, p.at, p.yaw) || !p.marked && !Leaves(p.at)).ToArray();
                t.Expect(bad.Length == 0, $"{map}, match {i + 1}{(alone ? " without sides" : "")}: all {places.Length} places are good, {places.Count(p => !p.marked)} of them found by itself, in {took:0} ms {string.Join("; ", bad.Take(4).Select(p => $"{p.at:0.0} yaw {p.yaw:0}"))}");
                if (i % 5 == 0) t.Log($"{map}{(alone ? " without sides" : "")}, places by height: " + string.Join(", ", places.GroupBy(p => Mathf.RoundToInt(p.at.y)).OrderBy(g => g.Key).Select(g => $"{g.Key} m {g.Count()}")));
                if (alone && i == 5) foreach (var p in places) t.Log($"PLACE|{map}|{p.at.x:0.0}|{p.at.y:0.0}|{p.at.z:0.0}|{p.yaw:0}|{p.marked}");
                if (pictures > 1 && (alone ? i == 5 && pictures > 2 : i == 0)) for (var k = 0; k < places.Length; k++) { Shot($"all_{map[3..]}_{k:000}", places[k].at, places[k].yaw); yield return null; }
            }
        }
    }
}
