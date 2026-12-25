using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The special undead and the bosses of the White House in motion, on a bare floor high above a map: how far a standing foot slips when they walk, whether their feet step round when they turn on the spot, whether every act of the list is there and its blow falls when it was ordered, and what garbage they make.
    /// -hsWho "Butler;General" picks bodies, -hsFilm 1 takes twelve pictures of every act, every walk and a turn.
    /// </summary>
    public class HouseMoves : Scenario
    {
        const float High = 150f, Rate = 60f;
        static readonly (string who, string acts)[] All =
        {
            ("Detail", "break"), ("Burster", "swell:1.2"), ("Wailer", "breathe:1.5 scream:0.14 choke:0.15"), ("Butler", "enter:2 swipe:0.85 slam:1 throw:0.9 catch:0.3 bell:1.2 reel:0.4 bow:0.6"), ("Gardener", "enter:2.4 shears:1 roots:1 furrow:1.1 reel:0.4"),
            ("General", "enter:3 slash:0.9 lunge:1 brand:0.9 plant:1.2 douse:0.3 slam:1.1 burnout:2.5")
        };
        ScenarioRunner _t; Camera _cam; bool _film;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return null; _film = ScenarioRunner.Arg("-hsFilm", "0") != "0"; var only = ScenarioRunner.Arg("-hsWho")?.Split(';');
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.position = new Vector3(0, High - 0.5f, 0); floor.transform.localScale = new Vector3(300, 1, 300); floor.GetComponent<Renderer>().sharedMaterial = new Material(Resources.Load<Material>("Zm/M_Plain")) { color = new Color(0.32f, 0.32f, 0.34f) };
            _cam = new GameObject("MovesCam").AddComponent<Camera>(); _cam.enabled = false; _cam.nearClipPlane = 0.05f; _cam.fieldOfView = 24; var sun = new GameObject("MovesSun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = _film ? 1.8f : 0f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42, 40, 0);
            foreach (var (who, acts) in All) if (only == null || only.Contains(who)) yield return Go(who, acts); if (only == null || only.Contains("Dance")) yield return Dance(); if (only == null || only.Contains("GoodBoy")) yield return Dog(); if (only == null || only.Contains("Cost")) yield return Cost(); Object.Destroy(floor);
        }

        /// <summary>Three dead guests waltz: they are turned on the spot and carried slowly in a circle, as the music box does it.</summary>
        IEnumerator Dance()
        {
            var all = new List<UndeadVisual>(); for (var i = 0; i < 3; i++) { var b = Object.Instantiate(Resources.Load<UndeadVisual>("Undead_Walker")); b.transform.position = new Vector3(i * 1.6f - 1.6f, High, 0); b.Randomize(i + 2, "gala"); all.Add(b); } yield return null;
            foreach (var b in all) _t.Expect(b.PlayAct("waltz", 0f), "a guest knows how to waltz"); var one = all[1]; var slip = new Slip(one.GetComponentInChildren<BodyRig>()); var shots = 0;
            for (var i = 0; i < 6 * Rate; i++)
            {
                yield return null; foreach (var b in all) b.transform.rotation *= Quaternion.Euler(0, 60f / Rate, 0); if (i > 60) _t.AtFrameEnd(slip.Add); if (!_film || i % 28 != 5 || shots >= 12) continue; var file = $"Dance_{shots++:00}"; _t.AtFrameEnd(() => { _cam.transform.position = new Vector3(0, High + 1.7f, 9f); _cam.transform.rotation = Quaternion.LookRotation(new Vector3(0, High + 1f, 0) - _cam.transform.position); _t.Shot(file, _cam, 640, 460); });
            }
            var (mean, worst, steps) = slip.Sum(); _t.Log($"waltz: a standing foot slips {mean:0.0} cm a step, worst {worst:0.0} ({steps} steps)"); _t.Expect(mean < 3f, "waltz: feet step round"); one.StopActions(); yield return new WaitForSeconds(1f); foreach (var b in all) Object.Destroy(b.gameObject); yield return null;
        }

        IEnumerator Dog()
        {
            var dog = Object.Instantiate(Resources.Load<UndeadVisual>("Undead_GoodBoy")); var at = dog.transform; at.position = new Vector3(0, High, 0); dog.Randomize(1); yield return null;
            yield return Drive(at, 1.6f, _ => 3f, _ => 0f, dog, "GoodBoy_run", 0.4f, 1.5f, null); at.position = new Vector3(0, High, 0);
            foreach (var act in new[] { "sit", "lie", "dig" }) { _t.Expect(dog.PlayAct(act, 0f), "Good Boy knows " + act); yield return Drive(at, 1.8f, _ => 0f, _ => 0f, dog, "GoodBoy_" + act, 0f, 1.7f, null); _t.Expect(dog.PlayAct("up", 0f), "and gets up"); yield return Drive(at, 0.8f, _ => 0f, _ => 0f, dog, "GoodBoy_up" + act, 0f, 0.75f, null, 4); }
            Object.Destroy(dog.gameObject); yield return null;
        }

        /// <summary>What twelve of a kind cost the processor every frame while they walk, against nobody (no pictures are drawn in batch mode).</summary>
        IEnumerator Cost()
        {
            var empty = 0f; var watch = new System.Diagnostics.Stopwatch();
            foreach (var who in new[] { "", "Walker", "Detail", "Burster", "Butler", "Gardener", "General", "" })
            {
                var all = new List<UndeadVisual>(); for (var i = 0; i < 12 && who != ""; i++) { var b = Object.Instantiate(Resources.Load<UndeadVisual>("Undead_" + who)); b.transform.position = new Vector3(i * 2f, High, 0); b.Randomize(i); b.SetGait(UndeadGait.Walk); if (who == "Butler") b.SetStance("guard"); if (who == "General") b.SetStance("fire"); all.Add(b); }
                for (var i = 0; i < 30; i++) yield return null; var ms = new List<float>(); for (var i = 0; i < 240; i++) { watch.Restart(); foreach (var b in all) b.transform.position += Vector3.forward * (b.GaitSpeed(UndeadGait.Walk) / Rate); yield return null; ms.Add((float)watch.Elapsed.TotalMilliseconds); }
                ms.Sort(); var m = ms[120]; if (who == "") empty = m; else _t.Log($"cost of twelve {who}: {(m - empty) * 1000f / 12f:0} microseconds each a frame"); foreach (var b in all) Object.Destroy(b.gameObject); yield return null;
            }
        }

        IEnumerator Go(string who, string acts)
        {
            var body = Object.Instantiate(Resources.Load<UndeadVisual>("Undead_" + who)); var at = body.transform; at.position = new Vector3(0, High, 0); body.Randomize(3); yield return null; var rig = body.GetComponentInChildren<BodyRig>(); _t.Log($"{who}: {rig.Body.name}, {body.Head.position.y - High:0.00} m to the neck joint of the head, scale {rig.Root.lossyScale.y:0.00}, {string.Join("/", rig.Body.lods.Select(l => l.triangles.Length / 3))} triangles");
            if (who == "Butler") body.SetStance("guard"); if (who == "General") body.SetStance("fire");
            foreach (var gait in new[] { UndeadGait.Walk, UndeadGait.Jog })
            {
                body.SetGait(gait); var speed = body.GaitSpeed(gait); at.SetPositionAndRotation(new Vector3(0, High, 0), Quaternion.identity); body.StopActions(); var slip = new Slip(rig);
                yield return Drive(at, 3.2f, _ => speed, _ => 0f, body, $"{who}_{gait}", 0.4f, 1.6f, now => { if (now > 0.6f) slip.Add(); }); var (mean, worst, steps) = slip.Sum(); _t.Log($"{who} {gait}: {speed:0.00} m/s, a standing foot slips {mean:0.0} cm a step, worst {worst:0.0} ({steps} steps)"); _t.Expect(mean < (gait == UndeadGait.Walk ? 3.5f : 6f), $"{who} {gait}: feet do not slide");
            }
            body.SetGait(UndeadGait.Walk);
            foreach (var turn in new[] { 70f, 160f })
            {
                yield return Drive(at, 0.8f, _ => 0f, _ => 0f, body, null, 0, 0, null); var slip = new Slip(rig); yield return Drive(at, 2.6f, _ => 0f, _ => turn, body, turn < 100f ? $"{who}_turn" : null, 0.1f, 1.6f, now => { if (now > 0.2f) slip.Add(); });
                var (mean, worst, steps) = slip.Sum(); _t.Log($"{who} turns {turn:0} degrees a second on the spot: a standing foot slips {mean:0.0} cm a step, worst {worst:0.0} ({steps} steps)"); _t.Expect(mean < 3f, $"{who} turning at {turn:0}: feet step round");
            }
            yield return Drive(at, 0.6f, _ => 0f, _ => 0f, body, null, 0, 0, null); at.rotation = Quaternion.identity;
            var tell = body.PlayAttack(); yield return Drive(at, tell + 1.2f, _ => 0f, _ => 0f, body, $"{who}_attack", 0f, tell + 1.0f, null);
            foreach (var a in acts.Split(' '))
            {
                var n = a.Split(':'); var seconds = n.Length > 1 ? float.Parse(n[1], System.Globalization.CultureInfo.InvariantCulture) : 0.1f; if (who == "General") body.SetStance(n[0] == "douse" ? "wet" : n[0] == "burnout" ? "fire" : "fire"); yield return null;
                var ok = body.PlayAct(n[0], seconds); _t.Expect(ok, $"{who} knows {n[0]}"); var length = seconds + (n[0] is "reel" ? 3.4f : n[0] is "roots" ? 2.6f : n[0] is "burnout" ? 2.2f : 1.5f);
                yield return Drive(at, length, _ => 0f, _ => 0f, body, $"{who}_{n[0]}", 0f, length - 0.1f, now => { if (who == "General" && n[0] == "burnout" && now > 2f) body.SetStance("burnt"); });
            }
            // What it leaves behind every frame, walking and in a move.
            using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                long Quiet() { long s = 0; for (var i = 0; i < gc.Count; i++) s += gc.GetSample(i).Value; return s; } var with = 0L; var without = 0L; body.SetGait(UndeadGait.Walk); body.StopActions();
                for (var i = 0; i < 60; i++) { at.position += at.forward * (body.GaitSpeed(UndeadGait.Walk) / Rate); yield return null; if (i > 5) with += gc.LastValue; } body.gameObject.SetActive(false); for (var i = 0; i < 60; i++) { yield return null; if (i > 5) without += gc.LastValue; } body.gameObject.SetActive(true); _t.Log($"{who}: {(with - without) / 54f:0} bytes of garbage a frame"); _t.Expect(with - without < 54 * 60, $"{who} makes no garbage");
            }
            if (who == "Detail") { body.ArmourLeft(0.5f); yield return Drive(at, 0.3f, _ => 0f, _ => 0f, body, "Detail_half", 0.1f, 0.25f, null, 2); }
            var kill = new KillInfo { Final = new DamageInfo { Amount = 200, Zone = HitZone.Chest, Direction = -at.forward, Point = rig[Bone.Spine2].position } }; if (who == "Burster") body.Act(UndeadAct.Burst, 0f); body.Die(kill); yield return Drive(at, 2.5f, _ => 0f, _ => 0f, body, $"{who}_die", 0f, 2.4f, null); Object.Destroy(body.gameObject); yield return null;
        }

        IEnumerator Drive(Transform at, float seconds, System.Func<float, float> speed, System.Func<float, float> turn, UndeadVisual body, string name, float from, float to, System.Action<float> each, int pictures = 12)
        {
            var next = from; var shots = 0; var start = at.position;
            for (var i = 0; i < seconds * Rate; i++)
            {
                yield return null; var now = i / Rate; at.rotation *= Quaternion.Euler(0, turn(now) / Rate, 0); at.position += at.forward * (speed(now) / Rate); if (each != null) _t.AtFrameEnd(() => each(now));
                if (!_film || name == null || now < next || shots >= pictures) continue; next += (to - from) / (pictures - 1f); var file = $"{name}_{shots++:00}"; var mid = at.position + Vector3.up * 1.15f;
                _t.AtFrameEnd(() => { _cam.transform.position = mid + new Vector3(4.6f, 0.7f, 7.4f); _cam.transform.rotation = Quaternion.LookRotation(mid - _cam.transform.position); _t.Shot(file, _cam, 400, 460); });
            }
        }

        /// <summary>How far each foot moves over the floor while it is the one that stands.</summary>
        sealed class Slip
        {
            readonly BodyRig _rig; readonly List<Vector3>[] _pads = { new(), new() }; public Slip(BodyRig rig) => _rig = rig;
            public void Add() { for (var i = 0; i < 2; i++) { var foot = _rig[i == 0 ? Bone.L_Foot : Bone.R_Foot]; var toe = _rig[i == 0 ? Bone.L_Toe : Bone.R_Toe]; _pads[i].Add(Vector3.Lerp(foot.position, toe.position, 0.6f)); } }
            public (float mean, float worst, int steps) Sum()
            {
                var all = new List<float>(); foreach (var p in _pads)
                {
                    var low = p.Min(v => v.y); var way = 0f; var n = 0; for (var f = 1; f < p.Count; f++) { var stands = p[f].y < low + 0.022f && p[f - 1].y < low + 0.022f; if (stands) { var d = p[f] - p[f - 1]; d.y = 0; way += d.magnitude * 100f; n++; } if ((!stands || f == p.Count - 1) && n > 0) { if (n > 5) all.Add(way); way = 0f; n = 0; } }
                }
                return all.Count > 0 ? (all.Average(), all.Max(), all.Count) : (99f, 99f, 0);
            }
        }
    }
}
