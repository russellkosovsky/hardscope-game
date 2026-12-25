using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Hardscope
{
    /// <summary>How the dead get in: every riser of Blackridge and every window, watched from close by. -hsParts places,rise,window</summary>
    public class ZmEntry : Scenario
    {
        public override MatchConfig Config { get { ZombiesMode.HeroFactory = null; return new MatchConfig { mode = GameMode.Zombies, scene = "ZM_Blackridge" }; } }
        ScenarioRunner _t; ZombiesMode _m; Actor _hero; Camera _cam;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && Local.Player != null, 25, "mode running"); _m = ZombiesMode.Current; _hero = _m.Hero; _hero.Invulnerable = true; _m.StopAllCoroutines(); foreach (var g in _m.Gates.ToList()) g.Open(_hero.transform.position); Clear(); yield return new WaitForSeconds(3f);
            _cam = new GameObject("EntryCam").AddComponent<Camera>(); _cam.enabled = false; _cam.nearClipPlane = 0.05f; _cam.fieldOfView = 50; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(_cam).renderPostProcessing = true; var parts = ScenarioRunner.Arg("-hsParts", "places").Split(',');
            if (parts.Contains("places")) yield return Places(); if (parts.Contains("rise")) foreach (var c in ScenarioRunner.Arg("-hsCases", "5.4/7.4:walk:1;9.6/3:sprint:2;-6.4/5.6:jog:3;13.4/-10.6:walk:4;3.6/-7.8:walk:5;-28.2/8.2:walk:6").Split(';')) yield return Rise(c.Split(':'));
            if (parts.Contains("window")) foreach (var c in ScenarioRunner.Arg("-hsWindows", "ward1:5;ward2:21;hatch:22;roof:23;coal:24;morgue1:25").Split(';')) yield return Window(c.Split(':'));
        }

        void Clear() { _m.Undead.ClearAll(); _m.Undead.Pending = 0; foreach (var z in Object.FindObjectsByType<ZombieActor>(FindObjectsInactive.Exclude)) if (!z.IsAlive) z.ClearAt = 0; foreach (var x in _m.PowerUps.Live) x.Expire(); }
        void Seed(int s) { Random.InitState(s); typeof(UndeadDirector).GetField("_seed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_m.Undead, s); }
        static float Free(Vector3 eye, Vector3 way) => Physics.SphereCast(eye, 0.15f, way, out var h, 3.4f, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.distance : 3.4f;
        void Take(string name, int w = 480, int h = 360) => File.WriteAllBytes($"{_t.OutDir}/{name}.png", Capture.Render(_cam, w, h, false));

        static readonly float[] Moments = { 0.32f, 0.6f, 0.95f, 1.4f, 1.85f, 2.2f, 2.55f, 2.9f, 3.35f, 3.8f, 4.3f };
        /// <summary>One comes out of the ground: riser, gait, seed and, if he is to die on the way, when.</summary>
        IEnumerator Rise(string[] c)
        {
            var xz = c[0].Split('/').Select(float.Parse).ToArray(); var p = _m.SpawnPoints.Where(x => x.At && !x.Hounds).OrderBy(x => (new Vector2(x.At.position.x, x.At.position.z) - new Vector2(xz[0], xz[1])).sqrMagnitude).First(); var gait = c[1] switch { "sprint" => UndeadGait.Sprint, "jog" => UndeadGait.Jog, _ => UndeadGait.Walk }; var seed = int.Parse(c[2]); var die = c.Length > 3 ? float.Parse(c[3]) : 99f; Clear(); var at = p.At.position; var best = Vector3.forward; var far = 0f; for (var a = 0; a < 360; a += 30) { var way = Quaternion.Euler(0, a, 0) * Vector3.forward; var f = Free(at + Vector3.up * 1.2f, way); if (f > far + 0.05f) { far = f; best = way; } }
            _m.Player.Teleport(at + best * 6f, 0); yield return null; yield return null; var z = _m.Undead.Spawn(UndeadKind.Walker, 1e5f, gait); z.Leave(); Seed(seed); z.Begin(p, 100f, gait, seed); var side = Vector3.Cross(Vector3.up, best); _cam.transform.position = at + best * 2.3f + side * 1.2f + Vector3.up * 1.35f; _cam.transform.LookAt(at + best * 0.2f + Vector3.up * 0.5f); var t0 = Time.time; var up = 0f; var name = string.Join("_", c).Replace("/", "_");
            for (var i = 0; i < Moments.Length;)
            {
                yield return null; var t = Time.time - t0; if (up <= 0f && z.State == ZombieActor.Mind.Hunting) up = t; if (t >= die && z.IsAlive) z.ApplyDamage(new DamageInfo { Amount = 1e4f, Type = DamageType.Bullet, Zone = HitZone.Chest, Point = z.EyePosition, Direction = -best, Normal = best, Attacker = _hero, Weapon = WeaponCatalog.Get("carbine"), Distance = 5 });
                if (t < Moments[i]) continue; var h = z.Visual.Head.position; _cam.transform.LookAt(Vector3.Lerp(at + Vector3.up * 0.45f, h, 0.35f)); foreach (var r in z.GetComponentsInChildren<SkinnedMeshRenderer>()) r.forceMatrixRecalculationPerRender = true; _t.AtFrameEnd(() => Take($"rise_{name}_{i:00}", 400, 300)); yield return null; i++;
            }
            _t.Log($"rise {name}: {p.Zone}, through {(p.Breach ? p.Breach.Through.ToString() : "nothing")}, on his feet after {up:0.00} s, {Vector3.Distance(at, z.transform.position):0.0} m away at the end, {(z.IsAlive ? z.State.ToString() : "dead")}"); if (die > 50f) _t.Expect(up > 1.6f && up < 3.6f, $"rise {name}: takes his time");
        }

        /// <summary>
        /// One tears all six boards off a window and climbs in: how far are his palms from the board while he holds it, and how deep is his skin in the wall when he comes through? window, seed.
        /// </summary>
        IEnumerator Window(string[] c)
        {
            var b = _m.Barriers.FirstOrDefault(x => x.name == "Barrier " + c[0]); if (!b) { _t.Fail("no window " + c[0]); yield break; } Clear(); b.NailAll(); var w = b.transform; var size = (Vector3)typeof(ZmBarrier).GetField("_size", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(b); _m.Player.Teleport(w.position + w.forward * 9f, 0); yield return new WaitForSeconds(1f); var seed = int.Parse(c[1]); var p = _m.SpawnPoints.First(x => x.Window == b); var z = _m.Undead.Spawn(UndeadKind.Walker, 1e5f, UndeadGait.Walk); z.Leave(); Seed(seed); z.Begin(p, 1e5f, UndeadGait.Walk, seed);
            var skin = z.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(x => x.sharedMesh.vertexCount).First(); var bones = skin.bones; var baked = new Mesh(); var points = new System.Collections.Generic.List<Vector3>(); var of = skin.sharedMesh.boneWeights; Transform Bone(string n) => bones.First(x => x.name == n); var hands = new[] { Bone("L_Middle1"), Bone("R_Middle1") }; var board = typeof(ZombieActor).GetField("_board", BindingFlags.NonPublic | BindingFlags.Instance);
            var boards = new System.Collections.Generic.Dictionary<ZmPlank, float>(); var claimed = 0f; ZmPlank last = null; var deep = 0f; var where = ""; var when = 0f; var climb = -1f; var off = 0; var shot = 0; var end = Time.time + 60f; var frame = 0; var clear = new System.Collections.Generic.List<string>();
            _cam.transform.position = w.TransformPoint(size.x * 0.5f + 0.55f, 0.85f, size.z * 0.5f + 1.9f); _cam.transform.LookAt(w.TransformPoint(-0.05f, 0.62f, 0)); foreach (var r in z.GetComponentsInChildren<SkinnedMeshRenderer>()) r.forceMatrixRecalculationPerRender = true;
            while (Time.time < end && !z.Inside)
            {
                _t.AtFrameEnd(() =>
                {
                    if (!z || z.Inside) return; frame++; var now = Time.time;
                    if (z.State == ZombieActor.Mind.AtWindow && board.GetValue(z) is ZmPlank k && k)
                    {
                        if (k != last) { last = k; claimed = now; boards[k] = 0f; } var t = now - claimed; if (t > 0.34f && t < 0.9f) foreach (var h in hands) boards[k] = Mathf.Max(boards[k], Vector3.Distance(h.position, k.GetComponentInChildren<Collider>().ClosestPoint(h.position)));
                        var n = boards.Count; var moment = t < 0.4f ? 0 : t < 0.8f ? 1 : t < 0.94f ? 2 : t < 1.12f ? 3 : 4; if (n is 1 or 2 or 4 or 6 && off < n * 5 + moment && t > new[] { 0.36f, 0.76f, 0.88f, 1.06f, 1.28f }[moment]) { off = n * 5 + moment; Take($"window_{c[0]}_a{n}{moment}", 400, 300); }
                    }
                    if (z.State != ZombieActor.Mind.Climbing) return; if (climb < 0f) climb = now; var u = now - climb; if (shot < 9 && u >= shot * 0.18f) Take($"window_{c[0]}_b{shot++}", 400, 300); if (frame % 2 > 0) return; skin.BakeMesh(baked, true); baked.GetVertices(points); var m = skin.transform.localToWorldMatrix;
                    for (var i = 0; i < points.Count; i++) { var q = w.InverseTransformPoint(m.MultiplyPoint3x4(points[i])); if (Mathf.Abs(q.z) > size.z * 0.5f) continue; var d = Mathf.Min(size.z * 0.5f - Mathf.Abs(q.z), Mathf.Max(-q.y, q.y - size.y, Mathf.Abs(q.x) - size.x * 0.5f)); if (d > deep) { deep = d; where = bones[of[i].boneIndex0].name; when = u; } }
                }); yield return null;
            }
            yield return new WaitForSeconds(0.3f); _t.Log($"window {c[0]} seed {seed}: {skin.sharedMesh.name.Replace("SK_Undead_", "").Replace("_LOD0", "")}, palms from the board at worst {string.Join(" ", boards.Values.Select(x => (x * 100).ToString("0")))} cm; climbing, skin in the wall {deep * 100:0.0} cm ({where} at {when:0.00} s); over after {(climb < 0 ? 0 : Time.time - climb):0.0} s"); _t.Expect(boards.Count == 6 && boards.Values.Max() < 0.16f && deep < 0.08f, $"window {c[0]}: hands on all six boards, no body in the wall"); Object.Destroy(baked); b.NailAll();
        }

        IEnumerator Places()
        {
            var i = 0; foreach (var p in _m.SpawnPoints.Where(x => x.At && !x.Hounds))
            {
                var at = p.At.position; var hit = Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var h, 4f, 1 << Layers.Default, QueryTriggerInteraction.Ignore); var best = Vector3.forward; var far = 0f; for (var a = 0; a < 360; a += 30) { var way = Quaternion.Euler(0, a, 0) * Vector3.forward; var f = Free(at + Vector3.up * 1.5f, way); if (f > far + 0.05f) { far = f; best = way; } }
                _cam.transform.position = at + best * Mathf.Min(far, 2.7f) + Vector3.up * 1.6f; _cam.transform.LookAt(at + Vector3.up * 0.1f); yield return null; Take($"place_{i:00}");
                _t.Log($"{i} {p.Zone} {at} ground {(hit ? h.point.y - at.y : 99):0.000} {(hit ? h.collider.name + " " + Surface.Of(h.collider) : "none")} free {far:0.0}"); i++;
            }
        }
    }
}
