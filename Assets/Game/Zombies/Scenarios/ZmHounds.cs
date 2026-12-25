using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// How hounds bite: how often, how hard, and where they are while they do it. A hero who cannot die stands, backs off, strafes and sprints in the yard, against one hound and against four.
    /// The rate decides how dangerous a hound round is, so a change to their moves must leave it alone; the places decide whether one sees a head with teeth or a dog's back.
    /// </summary>
    public class ZmHounds : Scenario
    {
        public override MatchConfig Config => ZmKit.Match("ZM_Blackridge");
        const float Seconds = 40f;
        /// <summary>damage: a second, the mean of six runs since they gallop (23 December; 208 to 242 all together). The hounds of f7040960, which stood inside the player, did a tenth more.</summary>
        static readonly (string how, float speed, int hounds, float damage)[] Cases = { ("stands", 0f, 1, 35f), ("stands", 0f, 4, 75f), ("walks", 4.6f, 1, 17f), ("strafes", 4.9f, 1, 13f), ("strafes", 4.9f, 4, 45f), ("sprints", 7.4f, 1, 23f), ("sprints", 7.4f, 4, 16f) };

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZmKit.Mode && ZmKit.Mode.Phase == MatchPhase.Playing, 8, "mode running"); var m = ZmKit.Mode; var h = ZmKit.Hero; m.StopAllCoroutines(); m.Undead.Pending = 0; m.Undead.ClearAll(); foreach (var g in m.Gates.ToList()) g.Open(h.transform.position); yield return new WaitForSeconds(2f);
            NavMesh.SamplePosition(new Vector3(4.4f, 0, 7.6f), out var spot, 2f, NavMesh.AllAreas); var far = Vector3.zero; for (var a = 0; a < 360; a += 5) { NavMesh.Raycast(spot.position, spot.position + Quaternion.Euler(0, a, 0) * Vector3.forward * 14f, out var end, NavMesh.AllAreas); if (end.distance > far.magnitude) far = end.position - spot.position; } far *= 0.9f; var way = far.normalized; var side = Vector3.Cross(Vector3.up, way); h.Invulnerable = false;
            var all = 0f; var were = 0f;
            foreach (var c in Cases)
            {
                m.Undead.ClearAll(); Random.InitState(7); h.ResetHealth(1e6f); h.Teleport(spot.position + way * 2f, 0); var pack = new List<ZombieActor>(); var bites = 0; var damage = 0f; var tries = 0; var inside = 0; var frames = 0; var nearest = 9f; var low = 0f; var gap = 0f; var state = new Dictionary<ZombieActor, bool>();
                for (var i = 0; i < c.hounds; i++) { var z = m.Undead.Spawn(UndeadKind.Hound, 1e6f, UndeadGait.Sprint); if (!z) { t.Fail("no hound came"); yield break; } NavMesh.SamplePosition(spot.position + way * (8f + i) + side * (i - 1.5f), out var at, 3f, NavMesh.AllAreas); z.HuntFrom(at.position); pack.Add(z); }
                Vector3 Head(ZombieActor z) => z.Visual.Head.position - h.EyePosition;
                void Bitten(Actor who, DamageInfo d) { bites++; damage += d.Amount; if (d.Attacker is ZombieActor z) { var at = Head(z); low += at.y; at.y = 0; gap += at.magnitude; } }
                h.Damaged += Bitten; var start = Time.time; var there = false; h.WalkSpeed = c.speed;
                while (Time.time < start + Seconds)
                {
                    var p = h.transform.position; var foe = pack.OrderBy(z => (z.transform.position - p).sqrMagnitude).First();
                    if (c.speed > 0f && !h.Walking) { there = !there; h.WalkTo(c.how == "strafes" ? spot.position + way * 2f + side * (there ? 1.7f : -1.7f) : spot.position + (there ? far : Vector3.zero)); }
                    // Like the real player: nobody walks through a hound.
                    foreach (var z in pack) { var off = h.transform.position - z.transform.position; off.y = 0f; if (off.magnitude is < 0.65f and > 0.01f) { NavMesh.Raycast(h.transform.position, z.transform.position + off.normalized * 0.65f, out var to, NavMesh.AllAreas); h.transform.position = to.position; } }
                    h.LookAt(foe.EyePosition); yield return null; frames++;
                    foreach (var z in pack) { var biting = z.State == ZombieActor.Mind.Attacking; if (biting && !(state.TryGetValue(z, out var was) && was)) tries++; state[z] = biting; var at = Head(z); at.y = 0; nearest = Mathf.Min(nearest, at.magnitude); if (at.magnitude < 0.4f) inside++; }
                }
                h.Damaged -= Bitten; var rate = damage / Seconds; t.Log($"{c.how} at {c.speed} m/s, {c.hounds} hound{(c.hounds > 1 ? "s" : "")}: {rate:0.0} damage a second, {bites} of {tries} bites land; head at the bite {gap / Mathf.Max(1, bites):0.00} m from the body, {-low / Mathf.Max(1, bites):0.00} m below the eyes; never nearer than {nearest:0.00} m, inside the player {100f * inside / frames / c.hounds:0} % of the time"); all += rate; were += c.damage;
                t.Expect(Mathf.Abs(rate - c.damage) < Mathf.Max(12f, c.damage * 0.35f), $"{c.how}, {c.hounds}: {rate:0} damage a second, was {c.damage:0}"); t.Expect(inside < frames * c.hounds * 0.05f, "no hound stands in the player"); if (bites > 0) t.Expect(gap / bites is > 0.4f and < 1f && -low / bites is > 0f and < 0.45f, "it bites before the player's face");
            }
            m.Undead.ClearAll(); t.Expect(Mathf.Abs(all / were - 1f) < 0.15f, $"all together {all:0} damage a second, was {were:0}");
        }
    }
}
