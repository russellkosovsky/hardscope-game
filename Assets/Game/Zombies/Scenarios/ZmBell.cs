using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// The Butler rings, in every part of the house: how soon does the hero see a waiter, on which side, how near did he step in, and did anybody appear before his eyes out of nothing? -hsStrip 1: a picture of each place 1.5 s after the bell. White House only.
    /// </summary>
    public class ZmBell : Scenario
    {
        public override MatchConfig Config { get { ZmKit.Map = ZmKit.WhiteHouse; return ZmKit.Real(); } }
        static readonly (string name, Vector3 at)[] Places = { ("entrance hall", new(0f, 0f, 8f)), ("cross hall", new(-6f, 0f, 0.5f)), ("blue room", new(0f, 0f, -6f)), ("east room", new(19f, 0f, 1f)), ("dining room", new(-17f, 0f, -4f)), ("lawn", new(-13f, -1.2f, -22f)), ("rose garden", new(-32f, -1.2f, -2f)), ("west wing", new(-46f, -1.2f, -2f)), ("oval office", new(-45f, -1.2f, -8f)), ("upstairs", new(4f, 5.4f, 0.5f)), ("east wing", new(32f, -1.2f, 4.7f)), ("bunker", new(48f, -5.6f, 1f)) };

        /// <summary>Floor near this place that hangs together with the house, not the top of a table.</summary>
        static bool Floor(Vector3 at, Vector3 home, int turn, out NavMeshHit h)
        {
            var path = new NavMeshPath(); for (var i = turn * 3; i < 60; i++) if (NavMesh.SamplePosition(at + Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward * (0.4f * Mathf.Sqrt(i)), out h, 1.2f, NavMesh.AllAreas) && NavMesh.CalculatePath(h.position, home, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) return true; h = default; return false;
        }

        /// <summary>What may come between the bell and the waiters: the hero runs to that very door, the house is full, the Butler falls; and what a waiter must not leave to the next life of his body.</summary>
        IEnumerator Trouble(ScenarioRunner t, ZombiesMode m)
        {
            var u = m.Undead; var hero = m.Hero; void Empty() { u.ClearAll(); u.Pending = 0; } bool Linen(ZombieActor z) => z.GetComponentsInChildren<Transform>(true).Any(x => x.name == "Cloth"); var staff = new ZmWaiters(m); var come = new List<(ZombieActor z, bool wine)>(); staff.Came += (z, w) => come.Add((z, w));
            // In the Cross Hall, the Butler to the west: there are doors on both sides.
            var here = NavMesh.SamplePosition(new Vector3(-1f, 0f, 0.5f), out var h, 2f, NavMesh.AllAreas) ? h.position : hero.transform.position; var boss = NavMesh.SamplePosition(new Vector3(-7f, 0f, 0.5f), out h, 2f, NavMesh.AllAreas) ? h.position : here; void Stand() => m.Player.Teleport(here + Vector3.up * 0.05f, Quaternion.LookRotation(boss - here).eulerAngles.y);
            IEnumerator Bell(int n, bool wine) { Empty(); come.Clear(); Stand(); yield return new WaitForSeconds(0.5f); staff.Prepare(boss); for (var k = 0; k < 72; k++) { staff.Tick(Time.time); yield return null; } staff.Ring(boss, n, wine, Time.time); }
            IEnumerator Wait(float s) { for (var end = Time.time + s; Time.time < end;) { staff.Tick(Time.time); yield return null; } }

            m.SkipTo(27); m.StopAllCoroutines(); yield return Bell(2, true); yield return Wait(2f); t.Expect(come.Count == 2 && come.All(c => c.wine && c.z.Gait == UndeadGait.Walk), $"with wine they walk in round 27 as well ({string.Join(", ", come.Select(c => c.z.Gait))})");
            yield return Bell(3, false); yield return Wait(3f); t.Expect(come.Count == 3 && come.All(c => c.z.Extra), $"three are rung for, three come ({come.Count}), and the round waits for them");
            // The same bell, and before the first steps in the hero stands at that door.
            var doors = come.Where(c => c.z.IsAlive).Select(c => c.z.BornAt).Count(); var before = staff.ByDoor; yield return Bell(2, false); foreach (var at in staff.Doors) { m.Player.Teleport(at + Vector3.up * 0.05f, 0f); break; } var beside = 99f; for (var end = Time.time + 2f; Time.time < end;) { var n = come.Count; staff.Tick(Time.time); for (; n < come.Count; n++) if (come[n].z.State == ZombieActor.Mind.Hunting) beside = Mathf.Min(beside, Vector3.Distance(come[n].z.transform.position, hero.transform.position)); yield return null; } t.Expect(beside > 4f, $"he has run to their door: nobody is put beside him ({(beside > 90f ? "they come another way" : beside.ToString("0.0") + " m")})");

            // A full house: nobody on top of what the game can show; they come when there is room.
            yield return Bell(3, false); var most = m.Numbers.maxAlive; while (u.Alive.Count < most) { var z = u.Spawn(UndeadKind.Walker, 5000, UndeadGait.Walk); if (!z) break; z.HuntFrom(boss + new Vector3(-6f + u.Alive.Count % 6, 0, 0)); z.Stun(20); } var full = u.Alive.Count; yield return Wait(2f); t.Expect(full < most || u.Alive.Count <= most, $"with {full} here nobody more comes ({u.Alive.Count} of {most})"); t.Expect(full < most || u.Called == 3, $"they wait for room ({u.Called})"); Empty();

            // The Butler himself: he goes while they are on their way.
            Stand(); u.Unlure(); var b = ZmBosses.Summon("butler", boss, Quaternion.LookRotation(here - boss)) as ZmButler; for (var end = Time.time + 20; b && b.State != ZmBoss.Mind.Fighting && Time.time < end;) yield return null; if (!b) t.Fail("the Butler did not come"); else
            {
                Empty(); b.Staff.Prepare(boss); b.Staff.Ring(boss, 3, false, Time.time); b.ApplyDamage(new DamageInfo { Amount = 1f, Type = DamageType.Bullet, Point = b.BodyCenter, Direction = Vector3.forward, Attacker = hero }); b.Withdraw(); var n = u.Alive.Count; for (var end = Time.time + 3f; Time.time < end;) { u.Pending = 0; yield return null; } t.Expect(u.Alive.Count <= n, $"he is gone: nobody comes for a bell without a butler ({u.Alive.Count - n})");
            }
            // The next life of the same body.
            yield return Bell(2, false); yield return Wait(1f); var bodies = come.Select(c => c.z).Where(z => z && z.IsAlive).ToList(); t.Expect(bodies.Count > 0 && bodies.All(Linen), $"{bodies.Count} waiters wear their linen"); Empty(); yield return null; yield return null; var again = new List<ZombieActor>(); for (var i = 0; i < 6; i++) if (u.Spawn(UndeadKind.Walker, 100, UndeadGait.Walk) is { } z) again.Add(z); yield return new WaitForSeconds(0.5f); var same = again.Where(bodies.Contains).ToList();
            t.Expect(same.Count > 0 && again.All(z => !Linen(z)), $"{same.Count} of them live again, none with a cloth over the arm"); var glow = Shader.PropertyToID("_GlowColor"); float Eyes(ZombieActor z) => z.GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterial && r.sharedMaterial.HasProperty(glow)).Select(r => r.sharedMaterial.GetColor(glow).maxColorComponent).DefaultIfEmpty(0f).Max(); var brightest = same.Select(Eyes).DefaultIfEmpty(0f).Max(); var others = again.Except(same).Select(Eyes).DefaultIfEmpty(brightest).Max(); t.Expect(brightest <= Mathf.Max(others, 0.01f) * 1.5f, $"nor with burning eyes ({brightest:0.0}, others {others:0.0})"); Empty();
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && Local.Player != null, 25, "mode running"); var m = ZombiesMode.Current; var hero = m.Hero; hero.Invulnerable = true; ZmBosses.Quiet = true; ZmKit.OpenEverything(m); m.SkipTo(9); m.StopAllCoroutines(); m.Undead.ClearAll(); m.Undead.Pending = 0; yield return new WaitForSeconds(2f); var strip = ScenarioRunner.Arg("-hsStrip", "0") != "0"; var home = NavMesh.SamplePosition(hero.transform.position, out var spawn, 3f, NavMesh.AllAreas) ? spawn.position : hero.transform.position; var both = 0; var soon = 0; var clock = new System.Diagnostics.Stopwatch(); var worst = 0.0;
            foreach (var (name, at) in Places) for (var turn = 0; turn < 3; turn++)
            {
                m.Undead.ClearAll(); m.Undead.Pending = 0; if (!Floor(at, home, turn, out var h)) { t.Fail(name + ": no floor"); break; }
                // The Butler six metres off, wherever the room is longest, a little to the side each time.
                var far = 0f; var boss = h.position; for (var k = 0; k < 24; k++) { var a = k * 15f + turn * 5f; var to = h.position + Quaternion.Euler(0, a, 0) * Vector3.forward * 6f; NavMesh.Raycast(h.position, to, out var end, NavMesh.AllAreas); var d = end.distance - (turn > 0 && k % 3 != turn ? 2f : 0f); if (d > far) { far = d; boss = end.position; } }
                m.Player.Teleport(h.position + Vector3.up * 0.05f, Quaternion.LookRotation(boss - h.position).eulerAngles.y); yield return new WaitForSeconds(0.6f); foreach (var _ in m.SpawnPoints) yield return null;
                var staff = new ZmWaiters(m); var come = new List<(ZombieActor z, float since)>(); var bell = Time.time; staff.Came += (z, _) => come.Add((z, Time.time - bell)); staff.Prepare(boss); for (var k = 0; k < 72; k++) { clock.Restart(); staff.Tick(Time.time); clock.Stop(); worst = System.Math.Max(worst, clock.Elapsed.TotalMilliseconds); yield return null; } bell = Time.time; staff.Ring(boss, 2, false, Time.time);
                var seen = new Dictionary<ZombieActor, (float t, float side, float far)>(); var near = new Dictionary<ZombieActor, float>(); var popped = 0; var born = new HashSet<ZombieActor>(); var shot = false;
                while (Time.time < bell + 4f)
                {
                    m.Undead.Pending = 0; staff.Tick(Time.time); yield return null; var cam = Local.View; foreach (var (z, _) in come)
                    {
                        if (!z.IsAlive || z.State == ZombieActor.Mind.ToWindow) continue; var v = cam.WorldToViewportPoint(z.EyePosition); var on = v.z > 0f && v.x is > 0f and < 1f && v.y is > -0.2f and < 1.2f && !Physics.Linecast(cam.transform.position, z.EyePosition, Layers.SightMask, QueryTriggerInteraction.Ignore);
                        if (born.Add(z) && on) popped++; if (on && !seen.ContainsKey(z)) seen[z] = (Time.time - bell, v.x - 0.5f, Vector3.Distance(z.transform.position, hero.transform.position)); if (!near.ContainsKey(z)) near[z] = Vector3.Distance(z.transform.position, hero.transform.position);
                    }
                    if (strip && !shot && turn == 0 && Time.time > bell + 1.5f) { shot = true; t.Shot("bell_" + name.Replace(' ', '_'), null, 1000, 646); }
                }
                var early = seen.Values.Count(s => s.t < 1.6f); if (early > 0) soon++; if (seen.Values.Any(s => s.side < 0f) && seen.Values.Any(s => s.side > 0f)) both++;
                t.Log($"{name,-14} {turn}: {staff.ByDoor} by a door ({string.Join(", ", near.Values.Select(f => f.ToString("0")))} m), {staff.Else} another way | seen {(seen.Count == 0 ? "nobody in four seconds" : string.Join(", ", seen.Values.Select(s => $"after {s.t:0.0} s {(s.side < 0f ? "left" : "right")} {s.far:0.0} m off")))}{(popped > 0 ? $" | {popped} OUT OF NOTHING" : "")}{(staff.Else > 0 ? " | " + staff.Found : "")} | {staff.Heard} doors heard"); if (name == "lawn") t.Expect(staff.Heard == 0, $"{name}: no door slams in the open"); t.Expect(popped == 0 || staff.Else > 0, $"{name}: nobody appears before his eyes"); t.Expect(staff.Else > 0 || near.Values.All(f => f > 4.4f), $"{name}: nobody steps in right beside him ({string.Join(", ", near.Values.Select(f => f.ToString("0.0")))} m)");
            }
            yield return Trouble(t, m); m.Undead.ClearAll(); ZmKit.Map = null; t.Log($"of {Places.Length * 3} bells {soon} brought somebody into the picture within 1.6 s, {both} on both sides; the search took {worst:0.00} ms a picture at worst"); t.Expect(soon >= Places.Length, "at least every third bell is answered at once (the lawn and rooms without a door in the picture count too)"); t.Expect(worst < 6.0, "no picture waits for the search");
        }
    }
}
