using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// The undead shot down and shot off their legs while they walk, jog and sprint, on level floor, up and down a staircase, and in the middle of climbing out of the ground, climbing in, striking and tearing: is any of the skin in the floor, does the body hang in the air?
    /// Measured on the skin itself, every picture, against the floor one sees (the steps, not the smooth ramp under them).
    /// -hsCases "legs:up:sprint;kill:flat:walk:spx" picks cases (what:where:gait or act[:weapon[:seed]]), -hsStrip 1 takes pictures of them from the side.
    /// </summary>
    public class ZmFalls : Scenario
    {
        public override MatchConfig Config { get { ZombiesMode.HeroFactory = null; return new MatchConfig { mode = GameMode.Zombies, scene = "ZM_Blackridge" }; } }
        const float Watch = 3.6f; static readonly float[] Moments = { 0f, 0.1f, 0.2f, 0.3f, 0.4f, 0.55f, 0.8f, 1.2f, 2f, 3.2f };
        ScenarioRunner _t; ZombiesMode _m; Actor _hero; IPlayer _player; readonly Skin _skin = new(); Camera _cam; bool _strip; bool _over; System.Action _see; int _case; readonly List<Result> _all = new();

        /// <summary>One flight of the map: where it starts, which way it goes up, its steps.</summary>
        class Flight { public string Name; public Vector3 Foot, Up; public float Rise, Run; public int Steps; public float Along(Vector3 p) => Vector3.Dot(p - Foot, Up); public float Top(float s) => Foot.y + Rise / Steps * Mathf.Clamp(Mathf.Floor(s / (Run / Steps)) + 1, 0, Steps); }
        static readonly Flight[] Flights = { new() { Name = "Flight1", Foot = new Vector3(-19.2f, 0, -6f), Up = Vector3.back, Rise = 2, Run = 3.2f, Steps = 11 }, new() { Name = "Flight2", Foot = new Vector3(-17f, 2, -9.2f), Up = Vector3.forward, Rise = 2, Run = 3.2f, Steps = 11 } };

        class Result { public string Name, InBone = "", AfterBone = "", RestBone = ""; public bool Legs, Ground, Out; public float Speed, In, InAt, Deep, After, Air, High, Down, RestLow, RestDeep, RestHigh, Slid, Gone, Arms, Body; }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _strip = ScenarioRunner.Arg("-hsStrip", "0") != "0"; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && Local.Player != null, 25, "mode running"); _m = ZombiesMode.Current; _hero = _m.Hero; _player = _m.Player; _hero.Invulnerable = true; _m.StopAllCoroutines(); GameSettings.Data.bloodAndGore = true;
            foreach (var g in _m.Gates.ToList()) g.Open(_hero.transform.position); Clear(); yield return new WaitForSeconds(3f); _t.StartCoroutine(EachPicture()); _cam = new GameObject("FallCam").AddComponent<Camera>(); _cam.enabled = false; _cam.nearClipPlane = 0.05f; _cam.fieldOfView = 42; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(_cam).renderPostProcessing = true;
            t.Log("  #  case                                     | speed | in the floor: worst (when), the deepest hundredth of the skin, worst once down | in the air once down | highest at the shot, at rest | down after | lowest at rest | slid");
            foreach (var c in ScenarioRunner.Arg("-hsCases") is { } pick ? pick.Split(';').Where(x => x.Length > 0) : Standard()) yield return Case(c.Split(':'));
            foreach (var (name, l) in new[] { ("legs lost", _all.Where(r => r.Legs).ToList()), ("killed", _all.Where(r => !r.Legs).ToList()) }) if (l.Count > 0) t.Log($"{name}, {l.Count} times: in the floor at worst {l.Max(r => r.In) * 100:0.0} cm (mean {l.Average(r => r.In) * 100:0.0}; the deepest hundredth of the skin {l.Max(r => r.Deep) * 100:0.0}, mean {l.Average(r => r.Deep) * 100:0.0}), once down {l.Max(r => r.After) * 100:0.0}; in the air once down {l.Max(r => r.Air) * 100:0.0} cm; down after {l.Average(r => r.Down):0.00} s (slowest {l.Max(r => r.Down):0.00}); highest point at rest {l.Max(r => r.RestHigh):0.00} m");
            _see = null; _over = true; Clear();
        }

        static IEnumerable<string> Standard()
        {
            foreach (var where in new[] { "flat", "up", "down" }) foreach (var gait in new[] { "walk", "jog", "sprint" }) for (var s = 0; s < 4; s++) yield return $"legs:{where}:{gait}::{s}";
            var guns = new[] { "carbine", "p9", "spx", "longbow" }; foreach (var where in new[] { "flat", "up", "down" }) foreach (var gait in new[] { "walk", "jog", "sprint" }) for (var s = 0; s < 4; s++) yield return $"kill:{where}:{gait}:{guns[s]}:{s}";
            foreach (var what in new[] { "legs", "kill" }) foreach (var act in new[] { "rise0.5", "rise1.0", "rise1.4", "rise1.8", "rise2.3", "strike", "tear", "climb0.4", "climb0.8", "climb1.2" }) yield return $"{what}:act:{act}";
        }

        /// <summary>Looks at the body at the end of every picture, when its pose is final.</summary>
        IEnumerator EachPicture() { while (!_over) { if (_see != null) _t.AtFrameEnd(_see); yield return null; } }
        void Clear() { _m.Undead.ClearAll(); _m.Undead.Pending = 0; foreach (var z in Object.FindObjectsByType<ZombieActor>(FindObjectsInactive.Exclude)) if (!z.IsAlive) z.ClearAt = 0; foreach (var x in _m.PowerUps.Live) x.Expire(); }
        void Seed(int s) { Random.InitState(s); typeof(UndeadDirector).GetField("_seed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_m.Undead, s); }
        static Vector3 Ground(Vector3 p) => Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var h, 4f, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.point : p;

        IEnumerator Case(string[] c)
        {
            var legs = c[0] == "legs"; var act = c[2]; var gun = c.Length > 3 && c[3].Length > 0 ? c[3] : "carbine"; var seed = c.Length > 4 ? int.Parse(c[4]) : 0; Clear(); yield return null; yield return null; Seed(300 + seed * 17 + act.Length); ZombieActor z = null; var gait = act switch { "jog" => UndeadGait.Jog, "sprint" => UndeadGait.Sprint, _ => UndeadGait.Walk }; System.Func<bool> now;
            if (c[1] == "act")
            {
                var ground = act.StartsWith("rise"); var p = _m.SpawnPoints.Where(x => ground ? !x.Window && !x.Hounds : x.Window && x.Zone == "ward").OrderBy(x => (x.Position - new Vector3(4, 0, 8)).sqrMagnitude).First(); var w = p.Window; var way = w ? w.transform.forward : Vector3.ProjectOnPlane(new Vector3(4, 0, 8) - p.Position, Vector3.up).normalized; _player.Teleport(Ground(p.Position + way * (act == "strike" ? 4f : 9f)), Quaternion.LookRotation(-way).eulerAngles.y);
                yield return null; z = _m.Undead.Spawn(UndeadKind.Walker, 1e5f, gait); z.Leave(); if (w) while (w.PlanksLeft > (act == "tear" ? 4 : 0)) w.Tear(z); Seed(300 + seed); z.Begin(p, 1e5f, gait, 300 + seed); var time = float.TryParse(act.TrimStart('r', 'i', 's', 'e', 'c', 'l', 'm', 'b', 't', 'a', 'k'), out var f) ? f : 0.3f; var t0 = -1f; var want = act == "strike" ? ZombieActor.Mind.Attacking : act == "tear" ? ZombieActor.Mind.AtWindow : ground ? ZombieActor.Mind.Rising : ZombieActor.Mind.Climbing;
                now = () => { if (t0 < 0 && z.State == want) t0 = Time.time; return t0 >= 0 && Time.time >= t0 + time; };
            }
            else
            {
                Vector3 from, to; float gate; Vector3 dir; if (c[1] == "flat") { dir = Vector3.forward; from = new Vector3(4.4f, 0, 5.4f); to = from + dir * 15; gate = gait == UndeadGait.Sprint ? 3.4f : 1.6f; } else { var up = c[1] == "up"; var f = Flights[0]; dir = up ? f.Up : -f.Up; from = up ? f.Foot - f.Up * 1.3f : f.Foot + f.Up * (f.Run + 0.9f) + Vector3.up * f.Rise; to = up ? new Vector3(-16.9f, 2, -10.4f) : new Vector3(-16.6f, 0, -4.4f); gate = Vector3.Dot(f.Foot + f.Up * (up ? 1.3f : 2.0f) - from, dir); }
                _player.Teleport(Ground(to), Quaternion.LookRotation(-dir).eulerAngles.y); yield return null; NavMesh.SamplePosition(from, out var floor, 1.5f, NavMesh.AllAreas); z = _m.Undead.Spawn(UndeadKind.Walker, 1e5f, gait); z.HuntFrom(floor.position); z.transform.rotation = Quaternion.LookRotation(dir); var start = floor.position; now = () => Vector3.Dot(z.transform.position - start, dir) > gate;
            }
            _skin.Take(z); var r = new Result { Name = string.Join(" ", c), Legs = legs, Ground = act.StartsWith("rise") && float.Parse(act.Substring(4)) < 2.1f }; var hit = -1f; var frame = 0; var shots = 0; var limit = Time.time + 14f; var hitAt = Vector3.zero; var last = z.transform.position; var pace = 0f; var log = ScenarioRunner.Arg("-hsFrames") != null; var side = Vector3.zero;
            _see = () =>
            {
                if (_see == null || !z) return; var p = z.transform.position; if (Time.deltaTime > 0 && hit < 0) pace = Mathf.Lerp(pace, (p - last).magnitude / Time.deltaTime, 0.15f); last = p; var s = _skin.Look(); var since = hit < 0 ? -1f : Time.time - hit;
                if (log) _t.Log($"   {since:0.000} low {s.Low * 100:0.0} high {s.High:0.00} root {p.y:0.00} {z.State}");
                if (hit < 0) { r.High = s.High; r.Speed = pace; return; }
                if (!_skin.Shown) { if (r.Gone <= 0) r.Gone = since; return; }
                // Whoever was still in the ground is judged from the moment he is out of it.
                if (r.Ground && !r.Out) { if (s.Deep > 0.06f || s.High < 0.2f) return; r.Out = true; }
                if (r.Down <= 0 && _skin.Lies) r.Down = since; var down = r.Down > 0 && since > r.Down + 0.12f; if (-s.Low > r.In) { r.In = -s.Low; r.InAt = since; r.InBone = _skin.Deepest; } if (down) { if (-s.Low > r.After) { r.After = -s.Low; r.AfterBone = _skin.Deepest; } r.Air = Mathf.Max(r.Air, s.Low); r.Arms = Mathf.Max(r.Arms, -_skin.Arm); r.Body = Mathf.Max(r.Body, -_skin.Rest); } r.RestBone = _skin.Deepest; r.Deep = Mathf.Max(r.Deep, s.Deep); r.RestDeep = s.Deep; r.RestLow = s.Low; r.RestHigh = s.High; r.Slid = Vector3.ProjectOnPlane(_skin.Middle - hitAt, Vector3.up).magnitude;
                if (_strip && shots < Moments.Length && since >= Moments[shots] - 0.001f) Picture(z, side, shots++); frame++;
            };
            while (!now() && Time.time < limit) yield return null; if (Time.time >= limit) { _t.Fail($"{r.Name}: never got there ({z.State} at {z.transform.position})"); _see = null; yield break; }

            // The shots, from where the player stands.
            var shot = z.transform.forward * -1f; hitAt = _skin.Middle; side = z.transform.right; r.Down = 0; hit = Time.time; var gone = WeaponCatalog.Get(gun);
            void Hurt(HitZone zone, float share, Vector3 at) => z.ApplyDamage(new DamageInfo { Amount = z.MaxHealth * share, Type = DamageType.Bullet, Zone = zone, Point = at, Direction = shot, Normal = -shot, Attacker = _hero, Weapon = legs ? null : gone, Distance = gun == "spx" ? 3 : 8, Force = 60, ShotId = 1 });
            Vector3 Leg(float right) => z.transform.position + Vector3.up * 0.5f + z.transform.right * right;
            if (legs) { Hurt(HitZone.Leg, 0.4f, Leg(0.1f)); yield return new WaitForSeconds(0.13f); Hurt(HitZone.Leg, 0.4f, Leg(-0.1f)); } else Hurt(HitZone.Chest, 10f, z.EyePosition + Vector3.down * 0.35f);
            while (Time.time < hit + Watch) yield return null; _see = null; if (r.Down <= 0) r.Down = r.Gone > 0 ? r.Gone : 99f; _all.Add(r);
            _t.Log($"{_case,3}  {r.Name,-40} | {r.Speed:0.0} | {r.In * 100,5:0.0} cm ({r.InAt:0.00} s), 1 % {r.Deep * 100:0.0}, {r.After * 100:0.0} | {r.Air * 100:0.0} | {r.High:0.00}, {r.RestHigh:0.00} m | {r.Down:0.00} s | {r.RestLow * 100:0.0} cm, 1 % {r.RestDeep * 100:0.0} | {r.Slid:0.00} m  {_skin.Name}  {r.InBone}, {r.AfterBone}, {r.RestBone}; arms {r.Arms * 100:0.0}, rest {r.Body * 100:0.0}{(r.Gone > 0 ? $" GONE after {r.Gone:0.00} s" : "")}{(z.IsAlive == legs ? "" : legs ? " DIED" : " LIVES")}"); _case++;
            _t.Expect(r.In < 0.035f && r.After < 0.03f && r.Air < 0.03f && r.Down < 0.8f, $"{r.Name}: neither in the floor nor in the air");
        }

        void Picture(ZombieActor z, Vector3 side, int i)
        {
            var c = z.IsAlive ? z.transform.position : _skin.Middle; c.y = z.transform.position.y; if (i == 0 || (c - _cam.transform.position).magnitude > 5.5f) { var eye = c + Vector3.up * 0.8f; var a = Free(eye, side); var b = Free(eye, -side); _cam.transform.position = eye + (a >= b ? side * a : -side * b) + Vector3.up * 0.35f; }
            _cam.transform.LookAt(c + Vector3.up * 0.55f); File.WriteAllBytes($"{_t.OutDir}/{_case:000}_{i}.png", Capture.Render(_cam, 400, 300, false));
        }
        static float Free(Vector3 eye, Vector3 way) => Physics.SphereCast(eye, 0.12f, way, out var h, 3.4f, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.distance : 3.4f;

        /// <summary>The skin that is seen, against the floor that is seen.</summary>
        class Skin
        {
            const float Cell = 0.04f; SkinnedMeshRenderer _r; readonly Mesh _baked = new(); readonly List<Vector3> _v = new(); static readonly Dictionary<Mesh, byte[]> Parts = new(); readonly Dictionary<(int, int, int), float[]> _floor = new(); readonly RaycastHit[] _hits = new RaycastHit[16]; Transform _hips; readonly int[] _depth = new int[400]; Transform[] _bones; Transform _head; static readonly Dictionary<Mesh, byte[]> BoneOf = new();
            public Vector3 Middle => _hips.position; public string Name => _r.sharedMesh.name.Replace("SK_Undead_", "").Replace("_LOD0", "");
            public void Take(ZombieActor z) { _r = z.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(x => x.sharedMesh.vertexCount).First(); _hips = z.GetComponentsInChildren<Transform>(true).First(x => x.name == "Hips"); _head = z.Visual.Head; _bones = _r.bones; }
            public string Deepest { get; private set; } /// <summary>The lowest skin of the arms and of everything else.</summary>
            public float Arm, Rest; public bool Shown => _r.enabled;
            /// <summary>Hips and head near the floor under them.</summary>
            public bool Lies => Above(_hips.position, false) < 0.5f && Above(_head.position, false) < 0.62f;

            /// <summary>Low: distance of the lowest skin from the floor (below 0: that deep inside). Deep: how deep the hundredth part of the skin is that is deepest inside. High: highest skin above the floor under it.</summary>
            public (float Low, float High, float Deep) Look()
            {
                var mesh = _r.sharedMesh; if (!Parts.TryGetValue(mesh, out var part)) { part = mesh.colors32.Select(c => (byte)Mathf.RoundToInt(c.r / 8f)).ToArray(); Parts[mesh] = part; BoneOf[mesh] = mesh.boneWeights.Select(w => (byte)w.boneIndex0).ToArray(); }
                _r.BakeMesh(_baked, true); _baked.GetVertices(_v); var m = _r.transform.localToWorldMatrix; var gone = (int)_r.sharedMaterial.GetFloat("_Gone"); var low = 99f; var high = -99f; System.Array.Clear(_depth, 0, _depth.Length); var seen = 0; var sunk = _hips.position.y < Floor(_hips.position, true); var bone = 0; var of = BoneOf[mesh]; Arm = Rest = 9f; var under = _hips.position.y - Mathf.Clamp(Above(_hips.position, sunk), -3f, 3f);
                for (var i = 0; i < _v.Count; i++)
                {
                    int k = part[i]; if (k == 7) continue; var stump = k >= 8; var limb = stump ? k - 8 : k; if (limb > 0 && (gone >> limb & 1) != 0 != stump) continue;
                    var p = m.MultiplyPoint3x4(_v[i]); var d = Above(p, sunk); if (d > 50f) continue; seen++; if (d < low) { low = d; bone = i; } if (of[i] is >= 7 and <= 14 or >= 23) Arm = Mathf.Min(Arm, d); else Rest = Mathf.Min(Rest, d); high = Mathf.Max(high, Mathf.Min(d, p.y - under)); if (d < 0) _depth[Mathf.Min(_depth.Length - 1, (int)(-d * 200f))]++;
                }
                Deepest = _bones[of[bone]].name; var sum = 0; var deep = 0f; for (var i = _depth.Length - 1; i >= 0; i--) if ((sum += _depth[i]) * 100 > seen) { deep = (i + 0.5f) / 200f; break; } return (low, high, deep);
            }

            float Above(Vector3 p, bool sunk)
            {
                foreach (var q in Flights)
                {
                    var s = q.Along(p); if (s < 0 || s > q.Run || Mathf.Abs(p.x - q.Foot.x) > 1f) continue; var top = q.Top(s); if (p.y < top - 0.7f && !sunk || p.y > top + 2.6f) continue; var up = p.y - top; if (up >= 0) return up;
                    // Inside a step: the shorter way out counts, up through the tread or back through the riser.
                    var sd = q.Run / q.Steps; var sh = q.Rise / q.Steps; var back = s - sd * Mathf.Max(0, Mathf.Floor((p.y - q.Foot.y) / sh)); return -Mathf.Min(-up, Mathf.Max(0, back));
                }
                var f = Floor(p, sunk); return f == 999f ? 99f : p.y - f;
            }

            /// <summary>Height of the floor at this point: the highest level face that is not far above it. Skin that seems to be inside is looked at again exactly, or a kerb beside it would count.</summary>
            float Floor(Vector3 p, bool sunk)
            {
                var ix = Mathf.FloorToInt(p.x / Cell); var iz = Mathf.FloorToInt(p.z / Cell); var iy = Mathf.RoundToInt(p.y / 1.5f); var key = (ix, iy, iz);
                if (!_floor.TryGetValue(key, out var l)) _floor[key] = l = Faces((ix + 0.5f) * Cell, iy * 1.5f + 2.3f, (iz + 0.5f) * Cell);
                var y = Top(l, p.y, sunk); return y == 999f || p.y > y - 0.015f ? y : Top(Faces(p.x, iy * 1.5f + 2.3f, p.z), p.y, sunk);
            }
            float[] Faces(float x, float y, float z) { var n = Physics.RaycastNonAlloc(new Vector3(x, y, z), Vector3.down, _hits, 5.5f, Layers.SightMask, QueryTriggerInteraction.Ignore); return _hits.Take(n).Where(h => h.normal.y > 0.5f).Select(h => h.point.y).ToArray(); }
            static float Top(float[] l, float y, bool sunk) { var best = 999f; foreach (var f in l) if (f < y + (sunk ? 2.2f : 0.3f) && (best == 999f || f > best)) best = f; return best; }
        }
    }
}
