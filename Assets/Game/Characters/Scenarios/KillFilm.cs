using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// How a kill looks and what it does to the body: a film strip of each (from the side and through the shooter's eye, seven moments) and its numbers.
    /// -hsKills "ak:stand:chest;spx:wall:chest:Undead_Walker" picks kills (weapon:situation:zone[:body[:lost limb]]); without it six weapons in four situations. situation: stand, run, sprint, slide, air, crouch, prone, back (shot from behind), wall. zone: head, chest, stomach, legs, arm. -hsPictures 0 = numbers only. -hsStrict 1 = judge picked kills like the 24. -hsDump 1 = every joint at the shot and at rest. -hsClose 1 = also the arm that holds the gun. -hsCost 1 = also what six bodies at once cost the physics.
    /// </summary>
    public class KillFilm : Scenario
    {
        public override string Scene => "Dev_Range";
        const string Default = "p9:stand:head;p9:run:chest;p9:slide:chest;p9:air:head;smg9:stand:chest;smg9:run:legs;smg9:slide:head;smg9:air:stomach;ak:stand:chest;ak:run:chest;ak:slide:legs;ak:air:chest;" +
            "spx:stand:chest;spx:run:stomach;spx:slide:chest;spx:air:chest;longbow:stand:chest;longbow:run:head;longbow:slide:chest;longbow:air:legs;frag:stand:chest;frag:run:chest;frag:slide:chest;frag:air:chest";
        static readonly int[] Moments = { 0, 3, 6, 12, 24, 48, 90 }; const int Watch = 150;
        static readonly Dictionary<string, string> Aim = new() { ["head"] = "Hit_Head", ["chest"] = "Hit_Spine2", ["stomach"] = "Hit_Spine", ["legs"] = "Hit_R_Calf", ["arm"] = "Hit_R_UpperArm" };
        ScenarioRunner _t; Camera _side, _eye; Vector3 _o; Quaternion _face; DummyActor _shooter; bool _pictures; GameObject _wall;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _pictures = ScenarioRunner.Arg("-hsPictures", "1") != "0"; yield return new WaitForSeconds(1.5f);
            if (Match.Current is MonoBehaviour mode) mode.gameObject.SetActive(false); foreach (var a in Actor.All.ToArray()) a.gameObject.SetActive(false); foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) c.enabled = false; foreach (var c in Camera.allCameras) c.enabled = false;
            _side = Cam("SideCam"); _eye = Cam("EyeCam"); Local.View = _eye; if (!Stage()) { t.Fail("no open floor"); yield break; }
            _shooter = DummyActor.Make("Soldier", _o - _face * Vector3.forward * 9f, _face.eulerAngles.y, 1, Team.Alpha); _shooter.Soldier.SetVisible(false); yield return null;
            t.Log("  # weapon  how   zone    | first move | at 0.1 s: head, body | thrown (along shot) | top speed trunk, limb | spin | still after | joint gap worst, at rest | bent too far at rest | foot below floor worst, at rest | hovering | head above floor at rest");
            var n = 0; foreach (var k in ScenarioRunner.Arg("-hsKills", Default).Split(';')) if (k.Length > 0) { yield return Kill(n++, k.Split(':')); }
            if (ScenarioRunner.Arg("-hsCost", "1") != "0") yield return Cost();
        }

        static Camera Cam(string name) { var c = new GameObject(name).AddComponent<Camera>(); c.nearClipPlane = 0.05f; c.farClipPlane = 600; c.enabled = false; c.GetUniversalAdditionalCameraData().renderPostProcessing = true; return c; }

        /// <summary>An open, level floor of ten by ten metres, as near to a marker of the map as possible.</summary>
        bool Stage()
        {
            foreach (var half in new[] { 5.5f, 4.5f, 3.5f }) foreach (var m in Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).OrderBy(m => m.name + m.transform.position.x))
                for (var k = 0; k < 8; k++)
                {
                    var q = Quaternion.Euler(0, k * 45f, 0); if (!Floor(m.transform.position + q * new Vector3(0, 0.5f, k == 0 ? 0 : 4f), out var p) || Physics.CheckBox(p + Vector3.up * 1.6f, new Vector3(half, 1.45f, half), q, Layers.MoveMask) || Physics.CheckBox(p + q * new Vector3(0, 1.6f, -7f), new Vector3(1f, 1.2f, 4f), q, Layers.MoveMask)) continue;
                    var flat = true; for (var x = -1; x <= 1; x++) for (var z = -1; z <= 1; z++) flat &= Floor(p + q * new Vector3(x * half, 0.5f, z * half), out var g) && Mathf.Abs(g.y - p.y) < 0.04f; if (!flat) continue;
                    _o = p; _face = q; _t.Log($"stage at {p} facing {k * 45}, {half * 2} m wide, near {m.name}"); return true;
                }
            return false;
        }
        static bool Floor(Vector3 from, out Vector3 p) { var ok = Physics.Raycast(from, Vector3.down, out var h, 3f, Layers.MoveMask, QueryTriggerInteraction.Ignore) && h.normal.y > 0.98f; p = h.point; return ok; }

        IEnumerator Kill(int number, string[] k)
        {
            var (weapon, how, zone) = (k[0], k[1], k[2]); var prefab = k.Length > 3 && k[3].Length > 0 ? k[3] : "Soldier"; var def = WeaponCatalog.Get(weapon); Random.InitState(100 + number);
            var speed = how switch { "run" => 5.6f, "sprint" => 6.8f, "slide" => 6.4f, "air" => 4.6f, _ => 0f }; var yaw = how switch { "run" or "sprint" => 40f, "slide" => 20f, "air" => -35f, "back" => 180f, _ => 0f }; var lead = how == "slide" ? 0.45f : 0.7f;
            var facing = _face * Quaternion.Euler(0, 180 + yaw, 0); var at = _o - facing * Vector3.forward * (speed * lead); var v = DummyActor.Make(prefab, at, facing.eulerAngles.y, 3 + number, Team.Bravo); v.Move = new Vector3(0, 0, speed); v.Sprint = how is "run" or "sprint"; v.Slide = how == "slide"; v.AimWeight = how is "stand" or "wall" ? 1f : 0.4f;
            if (v.Soldier) v.Soldier.SetWeapon(WeaponCatalog.Get(number % 2 == 0 ? "carbine" : "smg45")); if (how == "wall") Wall(true); v.Pose = how == "prone" ? Stance.Prone : how == "crouch" ? Stance.Crouch : Stance.Stand;
            foreach (var r in v.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.forceMatrixRecalculationPerRender = true;
            var far = weapon is "spx" or "sawnoff" ? 2.6f : 8f; var body = v.GetComponentInChildren<Ragdoll>(true); _shooter.transform.SetPositionAndRotation(_o - _face * Vector3.forward * far, _face);
            if (k.Length > 4) { yield return null; var hit = new DamageInfo { Amount = 1, Type = DamageType.Bullet, Zone = k[4].EndsWith("arm") ? HitZone.Arm : HitZone.Leg, Point = v.Undead.GetComponent<BodyRig>()?[k[4] switch { "larm" => Bone.L_UpperArm, "rarm" => Bone.R_UpperArm, "lleg" => Bone.L_Thigh, _ => Bone.R_Thigh }].position ?? Vector3.zero, Direction = _face * Vector3.forward }; v.Undead.Dismember(hit.Zone, hit); }
            for (var s = 0f; s < lead; s += Time.deltaTime) { if (how == "air" && !v.Air && s > lead - 0.36f) { v.Air = true; v.Move.y = 5f; } yield return null; }

            // The shot, through the same code as every shot in the game.
            var strip = new Strip(this, number, v, body, _face * Vector3.forward); var after = v.gameObject.AddComponent<AfterPose>(); var eye = _shooter.EyePosition; eye.y = _o.y + 1.65f; var target = v.GetComponentsInChildren<Hitbox>().FirstOrDefault(h => h.name == Aim[zone]); var mark = target ? target.GetComponent<Collider>().bounds.center : v.BodyCenter; Physics.SyncTransforms();
            var a = _o + Vector3.up * 0.95f; var go = v.transform.rotation * new Vector3(0, 0, speed * 0.26f); var mid = Vector3.Project(go, _face * Vector3.forward); _side.transform.position = a + mid + _face * new Vector3(5.6f, 0.35f, 0.7f); _side.transform.rotation = Quaternion.LookRotation(a + mid + _face * new Vector3(0, how == "air" ? 0.25f : -0.15f, 0.7f) - _side.transform.position); _side.fieldOfView = how == "air" ? 50f : 40f; _eye.transform.position = eye; _eye.transform.rotation = Quaternion.LookRotation(a + Vector3.down * 0.15f - eye); _eye.fieldOfView = Mathf.Min(62f, 2f * Mathf.Atan(1.75f / far) * Mathf.Rad2Deg);
            if (ScenarioRunner.Arg("-hsClose") != null) { var c = v.transform; _eye.transform.position = c.TransformPoint(1.15f, 1.5f, 0.75f); _eye.transform.rotation = Quaternion.LookRotation(c.TransformPoint(0.12f, 1.38f, 0.12f) - _eye.transform.position); _eye.fieldOfView = 38f; yield return null; File.WriteAllBytes($"{_t.OutDir}/{number:00}_close.png", Capture.Render(_eye, 480, 480, false)); }
            v.ResetHealth(1f);
            if (weapon == "frag") Ballistics.Explode(_o + _face * new Vector3(0.5f, 0.1f, -1.5f), 6f, 200f, _shooter, def); else if (weapon == "longbow") Shoot(def, eye, mark + _face * new Vector3(-0.1f, 0.05f, 0)); else Shoot(def, eye, mark);
            if (v.IsAlive) v.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = weapon == "frag" ? DamageType.Explosion : DamageType.Bullet, Zone = zone == "head" ? HitZone.Head : zone == "legs" ? HitZone.Leg : zone == "stomach" ? HitZone.Stomach : HitZone.Chest, Point = mark, Direction = (mark - eye).normalized, Normal = _face * Vector3.back, Attacker = _shooter, Weapon = def, Force = 60f });
            var frame = 0; after.Do = () => { if (frame <= Watch) strip.See(frame, _pictures && System.Array.IndexOf(Moments, frame) is >= 0 and var m ? m : -1); frame++; };
            while (frame <= Watch) yield return null;
            _t.Log(strip.Report(k)); if (number < 24 && ScenarioRunner.Arg("-hsKills") == null || ScenarioRunner.Arg("-hsStrict") == "1") strip.Judge(_t, string.Join(" ", k)); if (_wall) Wall(false); Object.Destroy(v.gameObject); foreach (var g in Object.FindObjectsByType<WorldWeapon>(FindObjectsInactive.Exclude)) if (!g.transform.parent) Object.Destroy(g.gameObject); yield return null;
        }

        void Shoot(WeaponDef def, Vector3 from, Vector3 to) { for (var i = 0; i < Mathf.Max(1, def.pellets); i++) Ballistics.Fire(new Shot { Shooter = _shooter, Weapon = def, Origin = from, Direction = i == 0 ? (to - from).normalized : Ballistics.Spread((to - from).normalized, 2f), DamageMul = 1e5f, ShotId = 1 }); }
        void Wall(bool on) { if (_wall) Object.Destroy(_wall); if (!on) return; _wall = GameObject.CreatePrimitive(PrimitiveType.Cube); _wall.transform.SetPositionAndRotation(_o + _face * new Vector3(0, 1.5f, 0.55f), _face); _wall.transform.localScale = new Vector3(5f, 3f, 0.3f); _wall.GetComponent<Renderer>().sharedMaterial = new Material(Object.FindAnyObjectByType<MeshRenderer>().sharedMaterial.shader); Physics.SyncTransforms(); }

        /// <summary>One kill: its pictures, and what the body did as the player sees it (after interpolation).</summary>
        class Strip
        {
            readonly KillFilm _f; readonly int _n; readonly Ragdoll _r; readonly Vector3 _dir, _run, _from; readonly Vector3[] _start, _last, _home; readonly DummyActor _v; int _first = -1; string _worst; float _head01, _body01, _top, _limb, _spin, _still, _gap, _foot, _far; Vector3 _end;
            public float Thrown, Along, Still, GapRest, Bent, FootRest, Hover, HeadUp;
            public Strip(KillFilm f, int n, DummyActor v, Ragdoll r, Vector3 dir) { _f = f; _n = n; _r = r; _v = v; _dir = dir; _run = v.transform.rotation * v.Move; _start = r.bodies.Select(b => b.transform.position).ToArray(); _last = (Vector3[])_start.Clone(); _home = r.bodies.Select(b => b.transform.localPosition).ToArray(); _from = _start[0]; }
            public void See(int frame, int picture)
            {
                var dt = Time.deltaTime; var t = frame * dt; var move = _run * t; if (_v.Air) move.y -= 7f * t * t; var most = 0f; var fast = 0f;
                for (var i = 0; i < _start.Length; i++)
                {
                    var b = _r.bodies[i]; var p = b.transform.position; var off = (p - _start[i] - move).magnitude; most = Mathf.Max(most, off); var s = (p - _last[i]).magnitude / dt; if (frame > 0) fast = Mathf.Max(fast, s); if (frame > 0) { if (i is 0 or 2) _top = Mathf.Max(_top, s); else _limb = Mathf.Max(_limb, s); } _last[i] = p;
                    if (frame == 6) { if (i == 3) _head01 = off; if (i is 0 or 1 or 2) _body01 = Mathf.Max(_body01, off); } if (!b.isKinematic && i < 3) _spin = Mathf.Max(_spin, b.angularVelocity.magnitude);
                }
                Dump = ScenarioRunner.Arg("-hsDump") != null && frame is 0 or Watch; if (_first < 0 && most > 0.01f) _first = frame; if (frame > 0 && fast > 0.2f) Still = t; Gap(out var gap, out Bent); _gap = Mathf.Max(_gap, gap); GapRest = gap; var foot = -99f; var low = 99f;
                foreach (var c in _r.colliders) { var y = Lowest(c, out var p); if (!Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var h, 6f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) continue; low = Mathf.Min(low, y - h.point.y); if (c.name.EndsWith("Foot")) foot = Mathf.Max(foot, h.point.y - y); }
                if (_v.Air ? frame > 45 : frame > 0) _foot = Mathf.Max(_foot, foot); FootRest = foot; Hover = low; _end = _r.bodies[0].transform.position; var flat = _end - _from; flat.y = 0; Thrown = flat.magnitude; Along = Vector3.Dot(flat, _dir); HeadUp = _r.bodies[Mathf.Min(3, _r.bodies.Length - 1)].transform.position.y - _f._o.y;
                if (picture < 0) return; File.WriteAllBytes($"{_f._t.OutDir}/{_n:00}_side_{picture}.png", Capture.Render(_f._side, 300, 300, false)); File.WriteAllBytes($"{_f._t.OutDir}/{_n:00}_eye_{picture}.png", Capture.Render(_f._eye, 300, 300, false));
            }
            /// <summary>Lowest point of a shape, at the size of the flesh around it (the shapes are 16 to 20 % thinner).</summary>
            static float Lowest(Collider c, out Vector3 p)
            {
                var t = c.transform; var s = t.lossyScale.x; if (c is CapsuleCollider k) { var half = t.up * ((k.height * 0.5f - k.radius) * s); var a = t.TransformPoint(k.center) + half; var b = t.TransformPoint(k.center) - half; p = a.y < b.y ? a : b; return p.y - k.radius * s / 0.84f; }
                var x = (BoxCollider)c; p = Vector3.up * 1e6f; for (var i = 0; i < 8; i++) { var q = t.TransformPoint(x.center + Vector3.Scale(x.size * 0.5f, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); if (q.y < p.y) p = q; } return p.y;
            }
            public bool Dump; void Gap(out float gap, out float bent)
            {
                gap = bent = 0; foreach (var j in _r.joints)
                {
                    var parent = j.connectedBody.transform; var b = System.Array.IndexOf(_r.bodies, j.GetComponent<Rigidbody>()); gap = Mathf.Max(gap, (j.transform.localPosition - _home[b]).magnitude * j.transform.parent.lossyScale.y);
                    var f = Vector3.Cross(j.axis, j.secondaryAxis).normalized; var space = Quaternion.LookRotation(f, Vector3.Cross(f, j.axis).normalized); var q = Quaternion.Inverse(space) * (Quaternion.Inverse(j.transform.rotation) * parent.rotation) * space; if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    var x = 2f * Mathf.Atan2(q.x, q.w) * Mathf.Rad2Deg; var w = q * Quaternion.Inverse(Quaternion.AngleAxis(x, Vector3.right)); float A(float c) => Mathf.Abs(2f * Mathf.Atan2(c, w.w) * Mathf.Rad2Deg);
                    var own = Mathf.Max(Mathf.Max(x - j.highAngularXLimit.limit, j.lowAngularXLimit.limit - x), A(w.y) - j.angularYLimit.limit, A(w.z) - j.angularZLimit.limit); if (own > bent) { bent = own; _worst = $"{j.name} {x:0} {A(w.y):0} {A(w.z):0}"; } if (Dump) _f._t.Log($"joint {j.name} x {x:0} in {j.lowAngularXLimit.limit:0}..{j.highAngularXLimit.limit:0}, y {A(w.y):0}/{j.angularYLimit.limit:0}, z {A(w.z):0}/{j.angularZLimit.limit:0}");
                }
            }
            public string Report(string[] k) => $"{_n,3} {k[0],-7} {k[1],-5} {k[2],-7} | {_first} | {_head01 * 100:0} {_body01 * 100:0} cm | {Thrown:0.00} ({Along:0.00}) m | {_top:0.0} {_limb:0.0} m/s | {_spin:0.0} | {Still:0.00} s | {_gap * 100:0.0} {GapRest * 100:0.0} cm | {Bent:0} deg {_worst} | {_foot * 100:0.0} {FootRest * 100:0.0} cm | {Hover * 100:0.0} cm | {HeadUp:0.00} m {(_r.Frozen ? "" : "NOT FROZEN")}";
            public void Judge(ScenarioRunner t, string name)
            {
                t.Expect(_first is 0 or 1, $"{name}: moves within a frame ({_first})"); t.Expect(Along < 3.3f && Thrown < 4.2f, $"{name}: does not fly ({Thrown:0.00} m, {Along:0.00} along the shot)"); t.Expect(Still <= 1.9f, $"{name}: still after {Still:0.00} s"); t.Expect(GapRest < 0.015f && Bent < 20f, $"{name}: joints whole ({GapRest * 100:0.0} cm, {Bent:0} deg)");
                t.Expect(FootRest < 0.03f, $"{name}: feet above the floor ({FootRest * 100:0.0} cm below)"); t.Expect(Hover < 0.02f, $"{name}: lies on the floor ({Hover * 100:0.0} cm above)"); t.Expect(HeadUp < 0.95f, $"{name}: does not stand ({HeadUp:0.00} m)");
            }
        }

        /// <summary>Six soldiers killed in the same moment, each by another gun: what they cost until all lie still, the physics and what Ragdoll itself does in every step.</summary>
        IEnumerator Cost()
        {
            const int steps = 200; const float dt = 0.02f; var guns = new[] { "ak", "p9", "spx", "longbow", "smg9", "lmg" }; var zones = new[] { HitZone.Chest, HitZone.Head, HitZone.Chest, HitZone.Stomach, HitZone.Leg, HitZone.Arm }; var least = Enumerable.Repeat(1e9, steps).ToArray(); var own = Enumerable.Repeat(1e9, steps).ToArray(); var rest = 0; var waste = 0L; var step = typeof(Ragdoll).GetMethod("FixedUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            for (var run = 0; run < 8; run++)
            {
                Random.InitState(7); var men = Enumerable.Range(0, 6).Select(i => DummyActor.Make("Soldier", _o + _face * new Vector3(i % 3 * 1.6f - 1.6f, 0, i / 3 * 1.8f - 0.9f), _face.eulerAngles.y + 180 + i * 25, 40 + i, Team.Bravo)).ToArray(); foreach (var m in men) m.Soldier.SetWeapon(WeaponCatalog.Get("ak"));
                yield return new WaitForSeconds(0.4f); Physics.simulationMode = SimulationMode.Script; var w = new Stopwatch(); for (var i = 0; i < 20; i++) { Physics.Simulate(dt); yield return null; }
                for (var i = 0; i < 6; i++) { var c = men[i].BodyCenter + Vector3.up * 0.3f; men[i].ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.Bullet, Zone = zones[i], Point = c, Direction = _face * Vector3.forward, Normal = _face * Vector3.back, Attacker = _shooter, Weapon = WeaponCatalog.Get(guns[i]), Distance = 6f, Force = 60f }); }
                var dolls = men.Select(m => m.GetComponentInChildren<Ragdoll>()).ToArray(); var each = dolls.Select(d => (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), d, step)).ToArray(); foreach (var d in dolls) d.enabled = false; var last = 0;
                for (var i = 0; i < steps; i++) { var held = System.GC.GetTotalMemory(false); w.Restart(); foreach (var e in each) e(); w.Stop(); var t = w.Elapsed.TotalMilliseconds; waste += System.Math.Max(0L, System.GC.GetTotalMemory(false) - held); w.Start(); Physics.Simulate(dt); own[i] = System.Math.Min(own[i], t); least[i] = System.Math.Min(least[i], w.Elapsed.TotalMilliseconds); if (dolls.Any(d => !d.Frozen)) last = i + 1; if (i % 4 == 3) yield return null; }
                rest = Mathf.Max(rest, last); Physics.simulationMode = SimulationMode.FixedUpdate; foreach (var m in men) Object.Destroy(m.gameObject); foreach (var g in Object.FindObjectsByType<WorldWeapon>(FindObjectsInactive.Exclude)) if (!g.transform.parent) Object.Destroy(g.gameObject); yield return null;
            }
            var idle = least.Skip(steps - 20).Min(); _t.Log($"six bodies at once, from the shot until all lie still ({rest * dt:0.00} s): {least.Take(rest).Sum() - rest * idle:0.00} ms, {own.Take(rest).Sum():0.00} of it in Ragdoll (an idle step of this scene, taken off: {idle:0.0000} ms); dearest step {least.Max() - idle:0.000} ms (each step at its best of eight runs); {waste / 1024f:0} kB of garbage by Ragdoll in {8 * steps} steps");
        }
    }
}
