using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Aiming from straight up to straight down, for every gun and all nine bodies: nine men in a row, each at his own angle. In numbers: wrists bent, hands off their places, butt off the shoulder, elbows, muzzle off the aim, and where the head is.
    /// -- -hsGuns carbine,p9: pictures of these from the side and from the front. -hsOnly ak: only these guns. -hsHow 0.25 or 1: carried or aimed, -hsBody 6: the body in the pictures. -hsFar 40: one man reloads and looks up and down, through a scope from so many metres.
    /// </summary>
    public class AimCheck : Scenario
    {
        public override string Scene => "MP_Outpost";
        static readonly int[] Up = { 80, 60, 40, 20, 0, -20, -40, -60, -80 }; const float Gap = 1.5f;
        static readonly Vector3 Stage = new(0, 45, 0);

        public override IEnumerator Run(ScenarioRunner t)
        {
            var cam = new GameObject("Eye").AddComponent<Camera>(); cam.transform.SetPositionAndRotation(Stage + new Vector3(16, 1.2f, 0), Quaternion.Euler(0, -90, 0)); Local.View = cam; var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.position = Stage + Vector3.down * 0.5f; floor.transform.localScale = new Vector3(7, 1, 17); Physics.SyncTransforms();
            var men = new DummyActor[9]; for (var i = 0; i < 9; i++) { Random.InitState(5); men[i] = DummyActor.Make("Soldier", Stage + Vector3.forward * ((i - 4) * Gap), 0, 1, Team.Bravo); men[i].AimUp = Up[i]; }
            var shown = ScenarioRunner.Arg("-hsGuns", "").Split(','); var only = ScenarioRunner.Arg("-hsOnly")?.Split(','); var pictured = int.Parse(ScenarioRunner.Arg("-hsBody", "6")); var hows = ScenarioRunner.Arg("-hsHow", "0.25,1").Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); var heads = new Vector3[9]; var counted = 0;
            if (ScenarioRunner.Arg("-hsFar") is { } metres)
            {
                var far = float.Parse(metres, System.Globalization.CultureInfo.InvariantCulture); var a = men[4]; foreach (var m in men) m.gameObject.SetActive(m == a); a.Soldier.SetWeapon(WeaponCatalog.Get("carbine")); a.AimUp = 0; a.AimWeight = 0.25f; var way = Quaternion.Euler(0, 60, 0) * Vector3.forward; cam.fieldOfView = 128f / far; yield return new WaitForSeconds(0.5f); a.Soldier.PlayReload(1.85f);
                for (var f = 0; f <= 230; f++) { if (f == 125) a.AimWeight = 1f; a.AimUp = f < 130 ? 0 : f < 180 ? Mathf.SmoothStep(0, 60, (f - 130) / 25f) : Mathf.SmoothStep(60, -55, (f - 180) / 30f); if (f % 10 == 0) { var n = f; t.AtFrameEnd(() => { cam.transform.SetPositionAndRotation(a.transform.position + way * far + Vector3.up * 2f, Quaternion.LookRotation(Vector3.down * 0.95f - way * far)); t.Shot($"far_{n:000}", cam, 420, 420); }); } yield return null; }
                foreach (var m in men) m.gameObject.SetActive(true); yield return null; if (only is { Length: 0 }) yield break; for (var i = 0; i < 9; i++) men[i].AimUp = Up[i];
            }
            foreach (var d in WeaponCatalog.Instance.weapons)
            {
                if (!d.worldPrefab || d.weaponClass == WeaponClass.Melee || only != null && !only.Contains(d.id)) continue;
                foreach (var how in hows)
                {
                    var bends = new float[2, 9]; var worst = new (float v, string at)[8]; void Note(int k, float v, string at) { if (v > worst[k].v) worst[k] = (v, at); }
                    for (var body = 0; body < 9; body++)
                    {
                        foreach (var a in men) { a.Soldier.SetSkin(body < 5 ? Team.Alpha : Team.Bravo, body % 5); a.Soldier.SetWeapon(d); a.AimWeight = how; } yield return new WaitForSeconds(0.4f);
                        var done = false; var after = men[8].gameObject.AddComponent<AfterPose>(); after.Do = () =>
                        {
                            if (done) return; done = true; for (var i = 0; i < 9; i++)
                            {
                                var a = men[i]; var r = a.Soldier.Rig; var g = a.GetComponentInChildren<WorldWeapon>(); var at = $"body {body} at {Up[i]}"; var s = r.Root.localScale.x;
                                var lw = Bent(r, Bone.L_Forearm, Bone.L_Middle1); var rw = Bent(r, Bone.R_Forearm, Bone.R_Middle1); bends[0, i] = Mathf.Max(bends[0, i], lw); bends[1, i] = Mathf.Max(bends[1, i], rw); Note(0, lw, at); Note(1, rw, at); Note(2, Vector3.Distance(a.Soldier.Palm(false), a.Soldier.Palm(g.leftHandGrip)) * 100, at); Note(3, Vector3.Distance(a.Soldier.Palm(true), a.Soldier.Palm(g.rightHandGrip)) * 100, at);
                                if (a.Soldier.Butt is { } butt) { var v = Quaternion.Inverse(g.transform.rotation) * (butt - a.Soldier.Pocket); Note(4, v.z * 100, at); Note(5, new Vector2(v.x, v.y).magnitude * 100, at); }
                                var spine = r[Bone.Spine1].position; var axis = (r[Bone.Neck].position - spine).normalized; foreach (var e in new[] { Bone.L_Forearm, Bone.R_Forearm }) { var v = r[e].position - spine; Note(6, 40 - Vector3.ProjectOnPlane(v, axis).magnitude * 100 / s, at); }
                                Note(7, Vector3.Angle(g.transform.forward, a.AimDirection), at); heads[i] += a.transform.InverseTransformPoint(r[Bone.Head].position);
                            }
                            counted++;
                        };
                        yield return null; yield return null; Object.Destroy(after);
                        if (body == pictured && shown.Contains(d.id))
                        {
                            var name = $"{d.id}_{(how < 0.5f ? "carried" : "aimed")}"; t.AtFrameEnd(() => { cam.transform.SetPositionAndRotation(Stage + new Vector3(24, 1.15f, 0), Quaternion.Euler(0, -90, 0)); cam.fieldOfView = 6f; t.Shot(name + "_side", cam, 2000, 330); }); yield return null; yield return null;
                            // From the front they stand behind each other: turned a quarter, one beside the other.
                            foreach (var a in men) a.transform.rotation = Quaternion.Euler(0, 90, 0); yield return new WaitForSeconds(0.6f); t.AtFrameEnd(() => t.Shot(name + "_front", cam, 2000, 330)); yield return null; yield return null; foreach (var a in men) a.transform.rotation = Quaternion.identity; yield return new WaitForSeconds(0.6f);
                        }
                    }
                    var m = worst; t.Expect(m[0].v < 47 && m[1].v < 47 && m[2].v < 2.5f && m[3].v < 1.5f, $"{d.id}, {(how < 0.5f ? "carried" : "aimed")}: wrists left {m[0].v:0} deg ({m[0].at}), right {m[1].v:0} ({m[1].at}); hands off {m[2].v:0.0} cm ({m[2].at}), {m[3].v:0.0}; butt in front of the shoulder {m[4].v:0.0} cm ({m[4].at}), beside it {m[5].v:0.0} ({m[5].at}); elbow {40 - m[6].v:0} cm from the spine ({m[6].at}); muzzle off {m[7].v:0} deg ({m[7].at}); wrists from {Up[0]} up to {-Up[8]} down: left {string.Join(" ", Enumerable.Range(0, 9).Select(i => $"{bends[0, i]:0}"))}, right {string.Join(" ", Enumerable.Range(0, 9).Select(i => $"{bends[1, i]:0}"))}");
                }
            }
            t.Log("head above and ahead of the feet, cm, by degrees up: " + string.Join("  ", Enumerable.Range(0, 9).Select(i => $"{Up[i]}: {heads[i].y / counted * 100:0.0} {heads[i].z / counted * 100:0.0} {heads[i].x / counted * 100:0.0}")));
        }
        static float Bent(BodyRig r, Bone forearm, Bone knuckle) => Vector3.Angle(r[forearm + 1].position - r[forearm].position, r[knuckle].position - r[forearm + 1].position);
    }
}
