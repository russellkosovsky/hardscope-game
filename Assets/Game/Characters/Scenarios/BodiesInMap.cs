using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Bodies in real maps, in the editor or the built app: -hsPlan "Dev_Range:test,stairs;ZM_Blackridge:range,shader,perf" (or one map with -hsScene and -hsParts). test = BodiesTest.
    /// range: the dead at 3, 8 and 24 m (or as far as the map lets you see).  shader: every body, dissolving, dismembered, burning.  stairs: feet on steps and a slope.  faces: every dead face at arm's length, in moonlight and under a lamp.  teams, cloth, line: see BodiesInMapTeams.  gear: see BodiesInMapGear.  skin: see BodiesInMapSkin.  perf: a frame with and without 24 undead and 12 soldiers.
    /// </summary>
    public partial class BodiesInMap : Scenario
    {
        public override string Scene => "Dev_Range";
        Camera _cam; string _map; Vector3 _o; Quaternion _face; float _clear; ScenarioRunner _t; readonly List<GameObject> _made = new();

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; var plan = ScenarioRunner.Arg("-hsPlan") ?? ScenarioRunner.Arg("-hsScene", Scene) + ":" + ScenarioRunner.Arg("-hsParts", "range,shader,stairs,perf");
            foreach (var leg in plan.Split(';'))
            {
                var bits = leg.Split(':'); _map = bits[0]; if (SceneManager.GetActiveScene().name != _map) { GameSession.Config.scene = _map; yield return SceneManager.LoadSceneAsync(_map); yield return null; }
                var parts = bits[1].Split(',').ToList(); if (parts.Remove("test")) yield return new BodiesTest().Run(t); if (parts.Count == 0) continue;
                yield return new WaitForSeconds(1.5f); JustThePlace(); Stage();
                foreach (var part in parts) { yield return part switch { "range" => Range(), "shader" => Shader(), "stairs" => Stairs(), "faces" => Faces(), "teams" => Teams(), "cloth" => Cloth(), "line" => Line(), "gear" => Gear(), "skin" => Skin(), _ => Perf() }; Clear(); yield return null; }
            }
        }

        /// <summary>Only the map and its light: whatever mode started itself is sent home.</summary>
        void JustThePlace()
        {
            if (Match.Current is MonoBehaviour mode) mode.gameObject.SetActive(false);
            foreach (var a in Actor.All.ToArray()) a.gameObject.SetActive(false); foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) c.enabled = false; foreach (var c in Camera.allCameras) c.enabled = false;
            _cam = new GameObject("BodiesCam").AddComponent<Camera>(); _cam.nearClipPlane = 0.05f; _cam.farClipPlane = 600; _cam.fieldOfView = 50; _cam.enabled = false; _cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; Local.View = _cam;
        }

        void Stage() { (_o, _face, _clear) = Longest(); _t.Log($"stage at {_o}, {_clear:0} m clear in {_map}"); }
        /// <summary>The longest clear, level view from any marker in the map.</summary>
        internal static (Vector3 at, Quaternion face, float clear) Longest()
        {
            (Vector3 at, Quaternion face, float clear) best = (default, Quaternion.identity, -1f); foreach (var m in Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).OrderBy(m => m.transform.position.x).ThenBy(m => m.transform.position.z))
            {
                if (!Floor(m.transform.position + Vector3.up * 0.5f, out var p)) continue;
                for (var k = 0; k < 16; k++)
                {
                    var q = Quaternion.Euler(0, k * 22.5f, 0); var d = 0f; for (; d < 34f; d += 1f) { var at = p + q * new Vector3(0, 0, d); if (Physics.CheckCapsule(at + Vector3.up * 0.7f, at + Vector3.up * 1.6f, 0.55f, Layers.MoveMask) || !Floor(at + Vector3.up * 0.5f, out var g) || Mathf.Abs(g.y - p.y) > 0.25f) break; }
                    if (d > best.clear) best = (p, q, d);
                }
            }
            return best;
        }
        static bool Floor(Vector3 from, out Vector3 p) { var ok = Physics.Raycast(from, Vector3.down, out var h, 2f, Layers.MoveMask, QueryTriggerInteraction.Ignore) && h.normal.y > 0.9f; p = h.point; return ok; }
        Vector3 At(float side, float ahead) { var p = _o + _face * new Vector3(side, 0, ahead); return Floor(p + Vector3.up, out var g) ? g : p; }
        DummyActor Put(string prefab, float side, float ahead, float yaw, int seed, Team team) { Random.InitState(seed * 7 + _made.Count); var a = DummyActor.Make(prefab, At(side, ahead), _face.eulerAngles.y + 180 + yaw, seed, team); _made.Add(a.gameObject); return a; }
        void Eye(float side, float up, float ahead, float lookSide, float lookUp, float lookAhead, float fov) { var from = At(side, ahead) + Vector3.up * up; var to = At(lookSide, lookAhead) + Vector3.up * lookUp; _cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); _cam.fieldOfView = fov; }
        void Clear() { foreach (var g in _made) Object.Destroy(g); _made.Clear(); }

        IEnumerator Range()
        {
            foreach (var d in new[] { 3f, 8f, Mathf.Min(24f, _clear - 1.5f) })
            {
                var side = Mathf.Min(1.1f, 0.5f + d * 0.04f); for (var i = 0; i < 5; i++) { var a = Put(i == 4 ? "Undead_Hound" : "Undead_Walker", (i - 2) * side, d + i % 2 * 0.8f, (i - 2) * 6, 3 + i * 5, Team.Undead); a.Undead.SetGait(i % 2 == 0 ? UndeadGait.Walk : UndeadGait.Sprint); }
                Eye(0, 1.68f, 0, 0, 1.2f, d, 51f); yield return new WaitForSeconds(1.2f); _t.Shot($"{_map}_range_{d:00}"); Clear(); yield return null;
            }
            var b = Put("Undead_Brute", 0.9f, 6f, 0, 1, Team.Undead); b.Undead.SetGait(UndeadGait.Walk); Put("Undead_Walker", -0.7f, 2.1f, 0, 8, Team.Undead); Eye(0, 1.68f, 0, 0, 1.5f, 5, 51f); yield return new WaitForSeconds(0.8f); _t.Shot(_map + "_range_close");
        }

        /// <summary>From the front and from the side, always in the same pose: the light in the eyes has to stay round and inside the lids, skin and hair must not shine like porcelain.</summary>
        IEnumerator Faces()
        {
            foreach (var (light, at, yaw) in Lights())
            {
                var seen = new HashSet<string>();
                for (var seed = 0; seed < 300 && seen.Count < 9; seed++)
                {
                    Random.InitState(seed); var a = DummyActor.Make("Undead_Walker", at, yaw, seed, Team.Undead); var body = (UndeadBody)a.Undead; var rig = body.Rig; if (!seen.Add(rig.Body.name)) { Object.Destroy(a.gameObject); continue; }
                    _made.Add(a.gameObject); var frames = 0;
                    a.gameObject.AddComponent<AfterPose>().Do = () =>
                    {
                        body.Hold("Idle_0", 0.4f); if (++frames != 4) return; var head = rig[Bone.Head]; var eyes = head.position + head.rotation * new Vector3(0, 0.09f, 0.1f) * rig.Root.localScale.x; _cam.fieldOfView = 51;
                        foreach (var side in new[] { 0f, 40f }) { _cam.transform.position = eyes + head.rotation * Quaternion.Euler(0, side, 0) * new Vector3(0, 0, 0.45f); _cam.transform.LookAt(eyes); _t.Shot($"{_map}_face_{rig.Body.name.Substring(7)}_{light}_{side:0}"); }
                    };
                    for (var i = 0; i < 6; i++) yield return null; Clear(); yield return null;
                }
            }
        }

        /// <summary>Two places to stand, and which way to look so that the light falls on the face: under the open sky far from every lamp, and at the foot of the lamp nearest to the stage.</summary>
        IEnumerable<(string name, Vector3 at, float yaw)> Lights()
        {
            var all = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude); var lamps = all.Where(l => l.type == LightType.Point && l.isActiveAndEnabled && l.intensity > 2f).Select(l => l.transform.position).ToArray(); var sky = all.FirstOrDefault(l => l.type == LightType.Directional);
            if (sky)
            {
                var up = -sky.transform.forward; var best = -1f; var at = _o; foreach (var m in Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude)) for (var k = 0; k < 9; k++)
                {
                    var step = k == 0 ? Vector3.zero : Quaternion.Euler(0, k * 45, 0) * Vector3.forward * 2.5f;
                    if (!Floor(m.transform.position + step + Vector3.up * 0.8f, out var p) || Physics.Raycast(p + Vector3.up * 1.6f, up, 200f, ~0, QueryTriggerInteraction.Ignore) || Physics.CheckCapsule(p + Vector3.up * 0.9f, p + Vector3.up * 1.8f, 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var far = lamps.Length == 0 ? 1f : lamps.Min(l => Vector3.Distance(l, p)); if (far > best) { best = far; at = p; }
                }
                _t.Log($"moonlight at {at}, {best:0} m from the nearest lamp"); yield return ("moon", at, Quaternion.LookRotation(new Vector3(up.x, 0, up.z)).eulerAngles.y + 30f);
            }
            foreach (var l in lamps.OrderBy(l => Vector3.Distance(l, _o))) for (var k = 0; k < 16; k++)
            {
                var to = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward; if (!Floor(new Vector3(l.x, _o.y + 0.8f, l.z) + to * 1.5f, out var p) || Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.6f, 0.4f, Layers.MoveMask)) continue;
                _t.Log($"lamp at {l}, face at {p}"); yield return ("lamp", p, Quaternion.LookRotation(-to).eulerAngles.y + 25f); yield break;
            }
        }

        /// <summary>A place where a row of nine, seven metres away, stands free and is seen from end to end.</summary>
        void Wide()
        {
            var best = (-1, _o, _face); foreach (var m in Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).OrderBy(m => m.transform.position.x).ThenBy(m => m.transform.position.z)) for (var k = 0; k < 16; k++)
            {
                if (!Floor(m.transform.position + Vector3.up * 0.5f, out var p)) continue; var q = Quaternion.Euler(0, k * 22.5f, 0); var eye = p + Vector3.up * 1.6f; var n = 0;
                for (var side = -3.6f; side < 3.7f; side += 0.9f) if (Floor(p + q * new Vector3(side, 0, 7) + Vector3.up, out var at) && Mathf.Abs(at.y - p.y) < 0.3f && !Physics.CheckCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 1.5f, 0.35f, ~0, QueryTriggerInteraction.Ignore) && new[] { 0.3f, 1f, 1.7f }.All(h => !Physics.SphereCast(eye, 0.2f, at + Vector3.up * h - eye, out _, Vector3.Distance(eye, at + Vector3.up * h) - 0.3f, ~0, QueryTriggerInteraction.Ignore))) n++;
                if (n > best.Item1 && new[] { -2.7f, 0f, 2.7f }.All(x => Seen(eye, p + q * new Vector3(x, 0, 7)) > 0.9f)) best = (n, p, q);
            }
            (_, _o, _face) = best; _t.Log($"row at {_o}, {best.Item1} of 9 places free in {_map}");
        }

        IEnumerator Shader()
        {
            var stage = (_o, _face); Wide(); var seen = new HashSet<string>(); var k = 0; for (var seed = 0; seed < 300 && seen.Count < 9; seed++) { var a = Put("Undead_Walker", -3.6f + k * 0.9f, 7f, 0, seed, Team.Undead); var rig = ((UndeadBody)a.Undead).Rig; if (!seen.Add(rig.Body.name)) { Object.Destroy(a.gameObject); continue; } k++; }
            Eye(0, 1.6f, 0, 0, 0.95f, 7, 62); yield return new WaitForSeconds(0.5f); _t.Shot(_map + "_shader_undead"); Clear(); yield return null;
            for (var i = 0; i < 9; i++) { var a = Put("Soldier", -3.6f + i * 0.9f, 7f, 0, i < 5 ? i : i - 5, i < 5 ? Team.Alpha : Team.Bravo); a.Soldier.SetWeapon(WeaponCatalog.Get(i % 2 == 0 ? "carbine" : "longbow")); } yield return new WaitForSeconds(0.5f); _t.Shot(_map + "_shader_soldiers"); Clear(); yield return null;
            // A dead man at your feet is looked at closely: falling, then lying still, from arm's length.
            var fallen = new List<DummyActor>(); for (var i = 0; i < 3; i++) { var a = Put("Soldier", -1.4f + i * 1.4f, 5f, i * 60, i == 0 ? 4 : i == 1 ? 1 : 0, i == 2 ? Team.Bravo : Team.Alpha); a.Soldier.SetWeapon(WeaponCatalog.Get("carbine")); fallen.Add(a); }
            void Over(DummyActor a, float up) { var arm = a.Soldier.Rig[Bone.L_Forearm].position; _cam.transform.position = arm - _face * Vector3.forward * 0.75f + Vector3.up * up; _cam.transform.LookAt(arm); _cam.fieldOfView = 55; }
            yield return new WaitForSeconds(0.3f); foreach (var a in fallen) a.ApplyDamage(new DamageInfo { Amount = 999, Zone = HitZone.Chest, Point = a.BodyCenter, Direction = _face * Vector3.forward, Force = 55 }); yield return new WaitForSeconds(0.4f); for (var i = 0; i < 3; i++) { Over(fallen[i], 0.15f); _t.Shot($"{_map}_shader_falling{i}"); }
            yield return new WaitForSeconds(1.8f); for (var i = 0; i < 3; i++) { Over(fallen[i], 0.8f); _t.Shot($"{_map}_shader_corpse{i}"); } Clear(); yield return null;
            var hit = new DamageInfo { Direction = _face * Vector3.forward }; for (var i = 0; i < 8; i++)
            {
                var a = Put("Undead_Walker", -3.15f + i * 0.9f, 6f, 0, 40, Team.Undead); var u = (UndeadBody)a.Undead; yield return null;
                if (i is 1 or 4) u.Dismember(HitZone.Head, hit); if (i is 2 or 4) { u.Dismember(HitZone.Arm, hit); u.Dismember(HitZone.Arm, hit); } if (i == 3) { u.Dismember(HitZone.Leg, hit); u.SetGait(UndeadGait.Crawl); } if (i >= 6) u.SetBurning(true); if (i == 5) _fade.Add(u.Rig.Material);
            }
            Eye(0, 1.5f, 0.6f, 0, 0.9f, 6, 62); var end = Time.time + 1.6f; while (Time.time < end) { foreach (var m in _fade) m.SetColor("_BaseColor", new Color(1, 1, 1, 0.5f)); yield return null; } _t.Shot(_map + "_shader_effects"); var burning = ((UndeadBody)_made[6].GetComponent<DummyActor>().Undead).Rig.Material.GetFloat("_Burn"); _t.Expect(burning > 0.5f, "burning chars the body"); _fade.Clear(); Clear(); yield return null;
            // Hound and Brute: whole, burning, dissolving; then all three kinds killed, half gone and gone, the way the game does it.
            for (var i = 0; i < 6; i++) { var a = Put(i < 3 ? "Undead_Hound" : "Undead_Brute", i < 3 ? -3.3f + i * 1.05f : -0.3f + (i - 3) * 1.6f, 6.5f, 25, 2, Team.Undead); if (i % 3 == 1) a.Undead.SetBurning(true); if (i % 3 == 2) _fade.Add(a.GetComponentInChildren<BodyRig>().Material); }
            Eye(0, 1.5f, 0.6f, 0, 0.9f, 6, 62); end = Time.time + 1.6f; while (Time.time < end) { foreach (var m in _fade) m.SetColor("_BaseColor", new Color(1, 1, 1, 0.5f)); yield return null; } _t.Shot(_map + "_shader_beasts"); _fade.Clear(); Clear(); yield return null;
            var dead = new[] { "Undead_Walker", "Undead_Hound", "Undead_Brute" }.Select((n, i) => Put(n, -2.2f + i * 2.2f, 5.5f, i * 50, 4, Team.Undead)).ToArray(); yield return new WaitForSeconds(0.3f); foreach (var a in dead) a.ApplyDamage(new DamageInfo { Amount = 99999, Zone = HitZone.Chest, Point = a.BodyCenter, Direction = _face * Vector3.forward, Force = 40 }); var died = Time.time; Eye(0, 1.6f, 1.2f, 0, 0.2f, 6, 58);
            foreach (var (at, name) in new[] { (4.5f, "lie"), (6.5f, "fade"), (7.4f, "gone") }) { while (Time.time < died + at) yield return null; _t.Shot($"{_map}_shader_corpse_{name}"); }
            _t.Expect(!dead.Any(a => a.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r is not ParticleSystemRenderer)), "nothing is left of the dead after they have dissolved"); (_o, _face) = stage;
        }
        readonly List<Material> _fade = new();

        IEnumerator Stairs()
        {
            // Our own flight: 18 cm up, 30 cm along, a landing on top, and a 22 degree slope beside it.
            const float rise = 0.18f, run = 0.30f; const int n = 12; var root = new GameObject("Flight"); _made.Add(root); root.transform.SetPositionAndRotation(At(0, 5), _face);
            void Box(Vector3 p, Vector3 s, Quaternion q) { var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.transform.SetParent(root.transform, false); b.transform.localPosition = p; b.transform.localScale = s; b.transform.localRotation = q; }
            for (var i = 0; i < n; i++) Box(new Vector3(-1.4f, (i + 1) * rise / 2, (i + 0.5f) * run), new Vector3(2.4f, (i + 1) * rise, run), Quaternion.identity); Box(new Vector3(-1.4f, n * rise / 2, n * run + 0.6f), new Vector3(2.4f, n * rise, 1.2f), Quaternion.identity); var slope = Mathf.Tan(22 * Mathf.Deg2Rad); Box(new Vector3(1.6f, slope * 2f - 0.27f, 2f - 0.1f), new Vector3(2.4f, 0.5f, 4.8f), Quaternion.Euler(-22, 0, 0)); Physics.SyncTransforms();
            float Along(Vector3 p) => root.transform.InverseTransformPoint(p).z; var base_ = root.transform.position.y; float OnStairs(Vector3 p) => base_ + Mathf.Clamp(Along(p) + run * 0.5f, 0, n * run) / run * rise; float OnSlope(Vector3 p) => base_ + Mathf.Clamp(Along(p), 0, 4.2f) * slope;
            DummyActor Climber(string prefab, float x, float z, System.Func<Vector3, float> g, float yaw, int seed) { var a = DummyActor.Make(prefab, root.transform.TransformPoint(new Vector3(x, 0, z)), _face.eulerAngles.y + yaw, seed, prefab == "Soldier" ? Team.Alpha : Team.Undead); a.Ground = g; if (a.Soldier) a.Soldier.SetWeapon(WeaponCatalog.Get("carbine")); _made.Add(a.gameObject); return a; }
            var s1 = Climber("Soldier", -2.1f, 1.1f, OnStairs, 90, 0); var s2 = Climber("Soldier", 1.2f, 1.6f, OnSlope, 70, 1); var z1 = Climber("Undead_Walker", -1.0f, 1.9f, OnStairs, 200, 7); var z2 = Climber("Undead_Walker", 2.1f, 2.4f, OnSlope, 180, 12); Eye(-0.2f, 1.7f, 0.9f, -0.1f, 0.9f, 6.2f, 48); yield return new WaitForSeconds(1.2f); _t.Shot("stairs_stand");
            foreach (var a in new[] { s1, s2, z1, z2 }) Object.Destroy(a.gameObject); yield return null;
            float Level(Vector3 p) => base_; var level = new Dictionary<string, float>();
            foreach (var (prefab, x, from, way, g, name) in new (string, float, float, int, System.Func<Vector3, float>, string)[] {
                ("Soldier", 0, -4.6f, 1, Level, "soldier on the level"), ("Soldier", -1.4f, -0.4f, 1, OnStairs, "soldier up stairs"), ("Soldier", -1.4f, 3.9f, -1, OnStairs, "soldier down stairs"), ("Soldier", 1.6f, -0.4f, 1, OnSlope, "soldier up a slope"),
                ("Undead_Walker", 0, -4.6f, 1, Level, "undead on the level"), ("Undead_Walker", -1.4f, -0.4f, 1, OnStairs, "undead up stairs"), ("Undead_Walker", -1.4f, 3.9f, -1, OnStairs, "undead down stairs"), ("Undead_Walker", 1.6f, -0.4f, 1, OnSlope, "undead up a slope") })
            {
                const int starts = 5; float gap = 0, inside = 0, stood = 0, stands = 0; var under = new List<float>();     // where in its stride a body meets the first step moves the result by centimetres: one start is a lottery
                for (var k = 0; k < starts; k++)
                {
                    Random.InitState(k); var a = Climber(prefab, x, from, g, way > 0 ? 0 : 180, 5 + k); if (a.Soldier) a.Move = new Vector3(0, 0, 2.8f); else { a.Undead.SetGait(UndeadGait.Walk); a.Move = new Vector3(0, 0, a.Undead.GaitSpeed(UndeadGait.Walk)); }
                    var rig = a.Soldier ? a.Soldier.Rig : ((UndeadBody)a.Undead).Rig; var size = rig.Root.localScale.x; float Gone() => (Along(a.transform.position) - from) * way - 0.4f; float off = 0, count = 0, sunk = 0; var shots = g == Level || k > 0 ? 9 : 0;
                    float Over(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 1.5f, Layers.SightMask) ? p.y - h.point.y : 0f;
                    float Sole(Bone foot) { var heel = rig[foot].position + rig[foot].rotation * new Vector3(0, -rig.Body.joints[(int)foot].y, -0.055f) * size; var ball = rig[foot + 1].position + Vector3.down * (rig.Body.joints[(int)foot + 1].y * size); return Mathf.Min(Over(heel), Over(ball)); }
                    var was = new Vector3[2]; void Stands(int i, Bone foot, float over) { var p = rig[foot].position; var v = p - was[i]; was[i] = p; v.y = 0; if (v.magnitude < 0.3f * Time.deltaTime) { stood += over; stands++; under.Add(over); } }
                    a.gameObject.AddComponent<AfterPose>().Do = () =>
                    {
                        var l = Sole(Bone.L_Foot); var r = Sole(Bone.R_Foot); if (Gone() < 0.4f) { was[0] = rig[Bone.L_Foot].position; was[1] = rig[Bone.R_Foot].position; return; } Stands(0, Bone.L_Foot, l); Stands(1, Bone.R_Foot, r); off += Mathf.Max(0f, Mathf.Min(l, r)); if (Mathf.Min(l, r) < -0.04f) sunk++; count++;
                        if (shots < 2 && Gone() > 1.3f + shots * 0.8f) { var at = a.transform.position; _cam.transform.position = at + _face * new Vector3(2.1f, 0.75f, -0.1f); _cam.transform.LookAt(at + Vector3.up * 0.35f); _cam.fieldOfView = 44; _t.Shot($"stairs_{name.Replace(' ', '_')}{shots++}"); }
                    };
                    while (Gone() < 3.1f) yield return null;
                    gap += off / count / starts; inside += sunk / count / starts; Object.Destroy(a.gameObject); yield return null;
                }
                under.Sort(); _t.Log($"{name}: a foot that stands is {stood / Mathf.Max(1, stands) * 100:0.0} cm above what it stands on ({stands:0} pictures; middle {(under.Count > 0 ? under[under.Count / 2] * 100 : 0):0.0}, highest tenth {(under.Count > 0 ? under[under.Count * 9 / 10] * 100 : 0):0.0})"); if (g == Level) level[prefab] = gap; _t.Expect(gap < level[prefab] + 0.04f && inside < 0.12f, $"{name}: {gap * 100:0.0} cm under the standing foot, a foot inside a step {inside * 100:0} % of the time");
            }
        }

        IEnumerator Perf()
        {
            var crowd = new GameObject("Crowd"); _made.Add(crowd); var undead = new GameObject("Undead").transform; var soldiers = new GameObject("Soldiers").transform; undead.SetParent(crowd.transform); soldiers.SetParent(crowd.transform);
            for (var i = 0; i < 36; i++) { var und = i >= 12; var ahead = 4f + i % 12 * 1.5f; var a = Put(und ? "Undead_Walker" : "Soldier", ((i / 12) - 1) * 1.5f + (i % 2 - 0.5f) * 0.7f, ahead, i * 13 % 40 - 20, i, und ? Team.Undead : Team.Alpha); a.transform.SetParent(und ? undead : soldiers, true); if (a.Soldier) { a.Soldier.SetWeapon(WeaponCatalog.Get("carbine")); a.Turn = 3; } else a.Undead.SetGait(UndeadGait.Walk); }
            Eye(0, 1.68f, 0, 0, 1.1f, 12, 51f); foreach (var a in crowd.GetComponentsInChildren<DummyActor>()) { a.gameObject.AddComponent<Treadmill>(); } yield return new WaitForSeconds(0.6f); _t.Shot(_map + "_perf_crowd");
            var rt = new RenderTexture(1728, 1117, 24, RenderTextureFormat.ARGB32); var px = new Texture2D(1, 1); var cap = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 120f;
            var cases = new (string name, bool u, bool s)[] { ("empty", false, false), ("24 undead", true, false), ("12 soldiers", false, true), ("both", true, true) }; var whole = cases.ToDictionary(c => c.name, _ => new List<float>()); var draw = cases.ToDictionary(c => c.name, _ => new List<float>());
            // Round robin, so that other work on the Mac falls on every case alike.
            for (var round = 0; round < 9; round++) foreach (var (name, u, s) in cases)
            {
                undead.gameObject.SetActive(u); soldiers.gameObject.SetActive(s); _cam.targetTexture = rt; for (var f = 0; f < 8; f++) { _cam.Render(); yield return null; }
                var w = Stopwatch.StartNew(); for (var f = 0; f < 24; f++) { _cam.Render(); RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; yield return null; } whole[name].Add((float)w.Elapsed.TotalMilliseconds / 24);
                w.Restart(); for (var f = 0; f < 10; f++) _cam.Render(); RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; draw[name].Add((float)w.Elapsed.TotalMilliseconds / 10); _cam.targetTexture = null;
            }
            Time.captureDeltaTime = cap; rt.Release(); float Low(List<float> l) { l.Sort(); return l[l.Count / 4]; }   // lower quartile: the least disturbed runs
            var e = Low(whole["empty"]); var d = Low(draw["empty"]); _t.Log($"perf {_map} {QualitySettings.names[QualitySettings.GetQualityLevel()]} 1728x1117: empty frame {e:0.00} ms, drawing alone {d:0.00} ms");
            foreach (var (name, _, _) in cases.Skip(1)) _t.Log($"perf {name}: whole frame +{Low(whole[name]) - e:0.00} ms (animation, skinning, shadows, drawing), of which drawing +{Low(draw[name]) - d:0.00} ms");
        }
    }
}
