using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Do the dead lie as the dead lie? On every map people are killed where people were killed in bot matches (FallPlaces: same place, way, speed, hit and gun; every third one with another gun, so that all classes come up, every fourth one a body of the other kind),
    /// then on its stairs and right beside what stands about. Once at rest FallJudge looks at each. Same cases, same seeds every time, so two versions of the code can be laid side by side (falls.csv: where hips and head were on the way).
    /// -hsMaps MP_Outpost,ZM_Blackridge: only these. -hsFalls 72: how many a map. -hsOnly 12,40: only these numbers. -hsPictures 0: none (1: everyone who does not lie right or holds a limb in the air, 2: everybody). -hsStrip 1: nine moments instead of the last.
    /// -hsPlaces file: other places, from -hsDeathLog. -hsPoses 1: writes down the pose of everybody who lies well (for RestPoses).
    /// </summary>
    public class Falls : Scenario
    {
        const float Warm = 0.4f, Lead = 0.35f, Watch = 3.8f; const int AtOnce = 8, Wide = 320, High = 240; static readonly float[] Moments = { 0.2f, 0.5f, 0.8f, 1f, 1.2f, 1.4f, 1.7f, 2f, Watch }, Way = { 0.3f, 0.6f, 0.9f, 1.3f };
        static readonly string[] Maps = { "MP_Drydock", "MP_Outpost", "MP_Highline", "ZM_Blackridge" }, Guns = { "spx", "longbow", "lmg", "p9", "frag", "smg9", "ak", "knife", "warden" };
        static readonly Dictionary<HitZone, string> Aim = new() { [HitZone.Head] = "Hit_Head", [HitZone.Neck] = "Hit_Neck", [HitZone.Chest] = "Hit_Spine2", [HitZone.Stomach] = "Hit_Spine", [HitZone.Leg] = "Hit_R_Calf", [HitZone.Arm] = "Hit_R_UpperArm" };

        class Case { public int N; public string Kind = "Soldier", Gun = "ak", From = "match"; public Vector3 At, Start, Dir; public float Yaw, Far = 12f; public Stance Stance; public bool Ground = true, Slide; public DamageType Type; public HitZone Zone; public float Speed => (At - Start).magnitude / Lead; }
        class Fall { public Case C; public DummyActor V; public Ragdoll R; public float Born, Hit = -1f, Still, Twitch, Rest; public Vector3[] Last; public string Track = ""; public int Shot, Step; public Vector3 Eye; }
        ScenarioRunner _t; Camera _cam; Light _lamp; DummyActor _shooter; StreamWriter _csv; int _pictures; bool _strip; readonly List<Fall> _all = new(); readonly FallJudge _judge = new(); readonly Dictionary<string, int> _faults = new(); int _seen, _bad, _propped, _gone, _stiff, _helped, _laid; float _twitch, _still;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _pictures = int.Parse(ScenarioRunner.Arg("-hsPictures", "1")); _strip = ScenarioRunner.Arg("-hsStrip", "0") != "0"; _csv = new StreamWriter(t.OutDir + "/falls.csv"); foreach (var map in ScenarioRunner.Arg("-hsMaps", string.Join(",", Maps)).Split(',')) yield return On(map); _csv.Dispose();
        }

        IEnumerator On(string map)
        {
            GameSession.Config = new MatchConfig { scene = map, mode = map.StartsWith("ZM") ? GameMode.Zombies : GameMode.TeamDeathmatch, friendlyBots = 0, enemyBots = 0, scoreLimit = 0, timeLimit = 0, spectate = true }; yield return SceneManager.LoadSceneAsync(map); yield return new WaitForSeconds(1f);
            if (Match.Current is MonoBehaviour mode) mode.gameObject.SetActive(false); foreach (var a in Actor.All.ToArray()) a.gameObject.SetActive(false); foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) c.enabled = false; foreach (var c in Camera.allCameras) c.enabled = false;
            _cam = new GameObject("FallCam").AddComponent<Camera>(); _cam.enabled = false; _cam.nearClipPlane = 0.05f; _cam.fieldOfView = 45f; _cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; Local.View = _cam; _lamp = _cam.gameObject.AddComponent<Light>(); _lamp.type = LightType.Point; _lamp.range = 9f; _lamp.intensity = map.StartsWith("ZM") ? 6f : 0f; _lamp.enabled = false;
            _shooter = DummyActor.Make("Soldier", Vector3.down * 40f, 0f, 1, Team.Alpha); _shooter.Soldier.SetVisible(false); _faults.Clear(); _seen = _bad = _propped = _gone = _stiff = _helped = _laid = 0; _twitch = _still = 0f;
            var only = ScenarioRunner.Arg("-hsOnly", "").Split(',').Where(x => x.Length > 0).Select(int.Parse).ToHashSet(); var wait = Cases(map, int.Parse(ScenarioRunner.Arg("-hsFalls", "72"))).Where(c => only.Count == 0 || only.Contains(c.N)).ToList();
            // Sixty pictures and fifty steps of physics a second meet every tenth of a second. Everybody starts at such a moment, so nothing depends on how long the map took to load.
            while (Mathf.Repeat(Time.time - Time.fixedTime + 0.004f, 0.02f) > 0.008f || Mathf.Repeat(Time.time + 0.004f, 0.1f) > 0.008f) yield return null; var tick = 0; _t.StartCoroutine(EachPicture());
            while (wait.Count > 0 || _all.Count > 0)
            {
                if (tick++ % 6 == 0 && _all.Count < AtOnce) { var c = wait.FirstOrDefault(c => _all.All(f => (f.C.At - c.At).sqrMagnitude > 30f)); if (c != null) { wait.Remove(c); Begin(c); } }
                foreach (var f in _all) Move(f); foreach (var f in _all.Where(f => f.Hit >= 0f && Time.time - f.Hit > Watch + 0.05f).ToList()) { Object.Destroy(f.V.gameObject); _all.Remove(f); }
                if (_all.Count == 0) foreach (var g in Object.FindObjectsByType<WorldWeapon>(FindObjectsInactive.Exclude)) if (!g.transform.parent) Object.Destroy(g.gameObject); yield return null;
            }
            _over = true; yield return null; yield return null; _over = false; var each = string.Join(", ", _faults.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}"));
            _t.Log($"{map}: {_seen} falls, {_bad} not right ({each}); {_propped} lean on something, {_stiff} hold a limb in the air, {_gone} fell off the map; {_helped} were helped, {_laid} of them laid into a known pose; still after {_still / Mathf.Max(1, _seen):0.00} s; fastest part after 1.3 s {_twitch / Mathf.Max(1, _seen):0.00} m/s on average"); _t.Expect(_bad == 0 || only.Count > 0, $"{map}: everybody lies as the dead lie"); Object.Destroy(_shooter.gameObject);
        }

        // ------------------------------------------------------------ who, where, how
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        List<Case> Cases(string map, int n)
        {
            var file = ScenarioRunner.Arg("-hsPlaces"); var lines = (file != null ? File.ReadAllText(file) : FallPlaces.All).Split('\n').Where(l => l.StartsWith(map + " ")).ToArray(); var l = new List<Case>(); var match = Mathf.Min(lines.Length, n * 2 / 3); var undead = map.StartsWith("ZM");
            for (var i = 0; i < match; i++)
            {
                var w = lines[i * lines.Length / match].Trim().Split(' '); var c = new Case { N = i, Kind = w[1], At = new(F(w[2]), F(w[3]), F(w[4])), Start = new(F(w[5]), F(w[6]), F(w[7])), Yaw = F(w[8]), Stance = (Stance)(w[9][0] - '0'), Ground = w[9].Contains('g'), Slide = w[9].Contains('s'), Type = System.Enum.Parse<DamageType>(w[10]), Zone = System.Enum.Parse<HitZone>(w[11]), Gun = w[12], Far = F(w[13]), Dir = new Vector3(F(w[14]), F(w[15]), F(w[16])).normalized };
                if (i % 3 == 2) { c.Zone = (HitZone)(i / 3 * 5 % 6); Arm(c, i / 3); } if (i % 4 == 3) c.Kind = undead ? "Soldier" : "Walker"; l.Add(c);
            }
            foreach (var (at, way, what) in Hard(map).Take(n - match)) { var i = l.Count; var c = new Case { N = i, From = what, At = at, Start = at - way * Lead, Yaw = way.sqrMagnitude > 0.1f ? Quaternion.LookRotation(new Vector3(way.x, 0, way.z)).eulerAngles.y : i * 77f, Kind = i % 2 == 0 ? "Soldier" : "Walker", Dir = Quaternion.Euler(4f, i * 137.5f, 0) * Vector3.forward, Zone = (HitZone)(i * 5 % 6) }; Arm(c, i); l.Add(c); }
            if (undead) for (var i = 4; i < l.Count; i += 9) l[i].Kind = "Brute"; return l;
        }
        static void Arm(Case c, int i) { c.Gun = Guns[i % Guns.Length]; c.Type = c.Gun == "frag" ? DamageType.Explosion : c.Gun == "knife" ? DamageType.Melee : DamageType.Bullet; if (c.Gun == "spx") c.Far = 3f; if (c.Type == DamageType.Explosion) c.Dir = new Vector3(c.Dir.x, 0.5f, c.Dir.z).normalized; }

        /// <summary>Every flight of stairs once up, once down; then places at most 0.6 m from a wall, an edge, cover.</summary>
        static IEnumerable<(Vector3, Vector3, string)> Hard(string map)
        {
            var stairs = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude).Where(c => c.sharedMesh && c.gameObject.layer is Layers.Default or Layers.Hull && c.sharedMesh.name.EndsWith("_Ramp")).OrderBy(c => c.bounds.center.x * 31f + c.bounds.center.z).ToList(); var k = 0;
            foreach (var c in stairs.Take(6)) for (var way = 1; way >= -1; way -= 2) { var b = c.bounds; if (!Physics.Raycast(new Vector3(b.center.x, b.max.y + 0.2f, b.center.z), Vector3.down, out var h, b.size.y + 1f, Layers.MoveMask, QueryTriggerInteraction.Ignore) || h.normal.y > 0.985f) continue; var up = Vector3.ProjectOnPlane(-new Vector3(h.normal.x, 0, h.normal.z).normalized, h.normal).normalized; yield return (h.point, up * (way * (k++ % 3 == 2 ? 4.5f : 2.6f)), way > 0 ? "upstairs" : "downstairs"); }
            var tri = NavMesh.CalculateTriangulation(); var r = new System.Random(11); float R() => (float)r.NextDouble();
            for (var i = 0; i < 4000; i++)
            {
                var t = r.Next(tri.indices.Length / 3) * 3; float u = R(), v = R(); if (u + v > 1f) { u = 1f - u; v = 1f - v; } var a = tri.vertices[tri.indices[t]]; var p = a + (tri.vertices[tri.indices[t + 1]] - a) * u + (tri.vertices[tri.indices[t + 2]] - a) * v; if (!NavMesh.FindClosestEdge(p, out var e, NavMesh.AllAreas) || e.distance > 0.35f || !Physics.Raycast(p + Vector3.up, Vector3.down, out var g, 2f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) continue;
                var out_ = (e.position - p); out_.y = 0; yield return (g.point, i % 3 == 0 ? Vector3.zero : Quaternion.Euler(0, R() * 160f - 80f, 0) * (out_.sqrMagnitude > 1e-4f ? out_.normalized : Vector3.forward) * (1f + 3.5f * R()), "edge");
            }
        }

        void Begin(Case c)
        {
            Random.InitState(100 + c.N); var walker = c.Kind != "Soldier"; var v = DummyActor.Make(walker ? "Undead_" + c.Kind : "Soldier", c.Start, c.Yaw, 3 + c.N, Team.Bravo); v.Lift = !c.Ground; v.Move = Quaternion.Inverse(v.transform.rotation) * ((c.At - c.Start) / Lead); v.Sprint = c.Speed > 5.8f; v.Slide = c.Slide; v.Pose = c.Stance; v.AimWeight = c.N % 3 * 0.5f; v.ResetHealth(1f);
            if (v.Soldier) v.Soldier.SetWeapon(WeaponCatalog.Get(c.N % 2 == 0 ? "carbine" : "smg45")); else v.Undead.SetGait(c.Speed > 3.2f ? UndeadGait.Sprint : c.Speed > 1.6f ? UndeadGait.Jog : UndeadGait.Walk); var r = v.GetComponentInChildren<Ragdoll>(true); _all.Add(new Fall { C = c, V = v, R = r, Born = Time.time, Last = new Vector3[r.bodies.Length] });
        }
        /// <summary>He walks on the spot until his legs have found the step, then the last third of a second as he did in the match.</summary>
        void Move(Fall f)
        {
            if (f.Hit >= 0f) return; var t = Time.time - f.Born - Warm; f.V.transform.position = Vector3.Lerp(f.C.Start, f.C.At, t / Lead); if (t < Lead - 0.001f) return; f.Hit = Time.time; Physics.SyncTransforms(); var c = f.C; var v = f.V; Random.InitState(500 + c.N);
            var box = v.GetComponentsInChildren<Hitbox>().FirstOrDefault(h => h.name == Aim[c.Zone]); var mark = box ? box.GetComponent<Collider>().bounds.center : v.BodyCenter; var hit = new DamageInfo { Amount = 1e6f, Type = c.Type, Zone = c.Zone, Point = mark - c.Dir * 0.1f + Vector3.Cross(Vector3.up, c.Dir).normalized * ((c.N * 37 % 9 - 4) * 0.012f), Direction = c.Dir, Normal = -c.Dir, Attacker = _shooter, Weapon = WeaponCatalog.Get(c.Gun), Distance = c.Far, ShotId = c.N, Force = 60f };
            if (v.Undead && (c.Zone is HitZone.Head && c.Type == DamageType.Bullet || c.Zone is HitZone.Leg or HitZone.Arm)) v.Undead.Dismember(c.Zone, hit); for (var i = 0; i < f.Last.Length; i++) f.Last[i] = f.R.bodies[i].transform.position; v.ApplyDamage(hit);
        }

        // ------------------------------------------------------------ looking
        bool _over; IEnumerator EachPicture() { while (!_over) { _t.AtFrameEnd(() => { foreach (var f in _all) if (f.Hit >= 0f && f.V) See(f); }); yield return null; } }
        void See(Fall f)
        {
            var since = Time.time - f.Hit; var fast = 0f; if (since > 0.001f) for (var i = 0; i < f.Last.Length; i++) { var p = f.R.bodies[i].transform.position; fast = Mathf.Max(fast, (p - f.Last[i]).magnitude / Time.deltaTime); f.Last[i] = p; }
            if (fast > 0.2f) f.Still = since; if (since > 1.3f) f.Twitch = Mathf.Max(f.Twitch, fast); string P(Vector3 p) => string.Format(CultureInfo.InvariantCulture, "{0:0.000},{1:0.000},{2:0.000}", p.x, p.y, p.z);
            if (f.Step < Way.Length && since >= Way[f.Step] - 0.001f) { f.Step++; f.Track += $";{P(f.R.bodies[0].transform.position)};{P(f.R.bodies[3].transform.position)}"; }
            if (_strip) { if (f.Shot < Moments.Length && since >= Moments[f.Shot] - 0.001f) Picture(f, $"{f.C.N:000}_{f.Shot++}"); }
            if (since < Watch - 0.001f || f.Rest > 0f) return; f.Rest = since; _judge.Look(f.R); _seen++; var ok = _judge.Faults.Length == 0; if (_judge.Propped) _propped++; if (_judge.Gone) _gone++; if (_judge.Stiff) _stiff++; if (f.R.Helped >= 0f) _helped++; if (f.R.Helped > Ragdoll.Patience) _laid++; _twitch += f.Twitch; _still += f.Still; if (!ok) { _bad++; foreach (var x in _judge.Faults.Split(' ')) { _faults.TryGetValue(x, out var n); _faults[x] = n + 1; } }
            var c = f.C; var name = $"{c.N,3} {c.Kind,-7} {c.From,-10} {c.Gun,-8} {c.Zone,-7} {c.Speed:0.0} m/s"; _t.Log($"{name} | {(ok ? "right" : "NOT RIGHT: " + _judge.Faults)} | {_judge} | still {f.Still:0.00} s, after 1.3 s {f.Twitch:0.0} m/s{(f.R.Frozen ? "" : " NOT FROZEN")}{(f.R.Helped >= 0f ? $" helped {f.R.Helped:0.00} s" : "")} at {f.R.bodies[0].transform.position}");
            if (ok && ScenarioRunner.Arg("-hsPoses") != null && f.R.bodies.Length == 12 && !_judge.Gone && !_judge.Stiff && _judge.Hips < 0.05f && _judge.Chest < 0.06f && Mathf.Abs(_judge.Lean) < 12f && _judge.Fold > 115f) _t.Log($"POSE {c.N} {Pose(f.R)}");
            _csv.WriteLine($"{SceneManager.GetActiveScene().name};{c.N};{c.Kind};{c.From};{c.Gun};{c.Zone};{_judge.Faults};{f.Still:0.00}{f.Track};{P(f.R.bodies[0].transform.position)};{P(f.R.bodies[3].transform.position)}"); if (!_strip && (_pictures > 1 || _pictures == 1 && (!ok || _judge.Stiff))) Picture(f, $"{c.N:000}_rest");
        }

        /// <summary>The turn of the hips without their heading, then of every part against the one it hangs on.</summary>
        static string Pose(Ragdoll r)
        {
            string Q(Quaternion q) => string.Format(CultureInfo.InvariantCulture, "{0:0.###} {1:0.###} {2:0.###} {3:0.###}", q.x, q.y, q.z, q.w); var hips = r.bodies[0].transform; var along = r.bodies[2].transform.position - hips.position; var text = Q(Quaternion.Inverse(Quaternion.LookRotation(new Vector3(along.x, 0, along.z))) * hips.rotation); foreach (var j in r.joints) text += ", " + Q(Quaternion.Inverse(j.connectedBody.transform.rotation) * j.transform.rotation); return text;
        }

        /// <summary>From the side of the body that has most room.</summary>
        void Picture(Fall f, string name)
        {
            var b = f.R.bodies; var c = (b[0].transform.position + b[2].transform.position) * 0.5f; if (f.Shot <= 1 || !_strip) { var along = b[3].transform.position - b[0].transform.position; along.y = 0; var side = Vector3.Cross(Vector3.up, along.sqrMagnitude > 0.01f ? along.normalized : Vector3.forward); var best = -1f; var eye = c + Vector3.up * 0.25f; for (var i = 0; i < 8; i++) { var way = Quaternion.Euler(-22f, 0, 0) * Vector3.forward; way = Quaternion.LookRotation(Quaternion.Euler(0, i * 45f, 0) * side) * way; var free = Physics.SphereCast(eye, 0.12f, way, out var h, 2.9f, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.distance : 2.9f; free -= i is 0 or 4 ? 0f : i % 2 == 1 ? 0.25f : 0.5f; if (free > best) { best = free; f.Eye = way * Mathf.Max(0.8f, free); } } }
            _cam.transform.position = c + Vector3.up * 0.25f + f.Eye; _cam.transform.LookAt(c); _lamp.enabled = _lamp.intensity > 0f; File.WriteAllBytes($"{_t.OutDir}/{SceneManager.GetActiveScene().name}_{name}.png", Capture.Render(_cam, Wide, High, false)); _lamp.enabled = false;
        }
    }
}
