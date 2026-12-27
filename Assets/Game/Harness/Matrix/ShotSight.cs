using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Do bullets go where the eye sees? From many places a person can stand on every map, rays towards places where somebody else can stand: what is drawn lets the eye through, but a collider stops the bullet (blocked),
    /// or the other way round (ghost). Says which colliders and pictures do it. The drawn meshes become colliders of their own here, on layers nobody uses.
    ///   python3 -I Tools/app.py play ShotSight dir --seconds 900 [-- -hsMaps MP_Drydock,ZM_Blackridge -hsRays 300000 -hsTop 14]
    /// </summary>
    public class ShotSight : Scenario
    {
        public const string Maps = "MP_Drydock,MP_Outpost,MP_Highline,ZM_Blackridge,ZM_WhiteHouse"; const int Eye = 30, Soft = 29; public override string Scene => GameSession.MenuScene;
        const QueryTriggerInteraction No = QueryTriggerInteraction.Ignore;

        public override IEnumerator Run(ScenarioRunner t)
        {
            foreach (var map in ScenarioRunner.Arg("-hsMaps", Maps).Split(',')) { yield return Load(map); Draw(t); yield return null; yield return Measure(t, map); }
        }

        public static IEnumerator Load(string map)
        {
            var dead = map.StartsWith("ZM_"); GameSession.Config = new MatchConfig { scene = map, mode = dead ? GameMode.Zombies : GameMode.TeamDeathmatch, friendlyBots = 0, enemyBots = 0, spectate = !dead };
            yield return SceneManager.LoadSceneAsync(map); yield return new WaitForSeconds(0.5f); if (Match.Current is MonoBehaviour m) m.enabled = false; yield return null;
        }

        /// <summary>A collider for every drawn thing.</summary>
        public static void Draw(ScenarioRunner t)
        {
            var known = new Dictionary<(Mesh, Material, bool), Mesh>(); var n = 0; var bad = new HashSet<string>();
            foreach (var r in DrawnMesh.Standing())
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh; var mats = r.sharedMaterials;
                foreach (var soft in new[] { false, true })
                {
                    var key = (mesh, mats.Length > 0 ? mats[0] : null, soft); if (!known.TryGetValue(key, out var only)) { try { only = DrawnMesh.Shape(mesh, mats, soft); } catch (System.Exception e) { bad.Add(mesh.name + ": " + e.Message); } known[key] = only; }
                    if (!only) continue; var go = new GameObject("Drawn " + Path(r.transform)) { layer = soft ? Soft : Eye }; go.transform.SetParent(r.transform, false); var c = go.AddComponent<MeshCollider>(); c.excludeLayers = ~0; c.sharedMesh = only; n++;
                }
            }
            Physics.SyncTransforms(); t.Log($"{n} drawn things{(bad.Count > 0 ? $", {bad.Count} unreadable: " + string.Join("; ", bad.Take(3)) : "")}");
        }

        public static string Path(Transform x) { var s = x.name; for (var i = 0; i < 2 && x.parent; i++) { x = x.parent; s = x.name + "/" + s; } return s; }
        /// <summary>One name for a thing and its copies: Bar, Bar (3), Bar_12.</summary>
        static string Kind(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"[ _]?\(?\d+\)?(?=/|$)", "");

        static IEnumerator Measure(ScenarioRunner t, string map)
        {
            Random.InitState(7); var places = new List<Vector3>(); var tri = NavMesh.CalculateTriangulation(); var size = new float[tri.indices.Length / 3]; var sum = 0f;
            for (var i = 0; i < size.Length; i++) { var a = tri.vertices[tri.indices[i * 3]]; sum += size[i] = Vector3.Cross(tri.vertices[tri.indices[i * 3 + 1]] - a, tri.vertices[tri.indices[i * 3 + 2]] - a).magnitude; }
            for (var k = 0; k < 1500 && sum > 0; k++)
            {
                var at = Random.value * sum; var i = 0; while (i < size.Length - 1 && (at -= size[i]) > 0) i++; float u = Random.value, v = Random.value; if (u + v > 1) { u = 1 - u; v = 1 - v; }
                var a = tri.vertices[tri.indices[i * 3]]; places.Add(a + (tri.vertices[tri.indices[i * 3 + 1]] - a) * u + (tri.vertices[tri.indices[i * 3 + 2]] - a) * v);
            }
            int rays = int.Parse(ScenarioRunner.Arg("-hsRays", "300000")), seen = 0, blocked = 0, ghost = 0, both = 0, leaves = 0; var up = new[] { 0.35f, 0.9f, 1.35f, 1.65f };
            var who = new Dictionary<string, (int n, string what)>(); var ghosts = new Dictionary<string, (int n, string what)>();
            void Note(Dictionary<string, (int n, string what)> d, string name, Vector3 at, Vector3 from, Vector3 to) => d[name] = d.TryGetValue(name, out var w) ? (w.n + 1, w.what) : (1, $"at {at:0.0} from {from:0.0} to {to:0.0}");
            for (var k = 0; k < rays; k++)
            {
                if (k % 20000 == 0) yield return null;
                var from = places[Random.Range(0, places.Count)] + Vector3.up * (k % 5 == 0 ? 1.1f : 1.65f); var to = places[Random.Range(0, places.Count)] + Vector3.up * up[k % 4]; var d = to - from; var len = d.magnitude; if (len < 2f || len > 90f) continue; d /= len;
                var eye = !Physics.Raycast(from, d, out var e, len, 1 << Eye, No); var shot = !Stopped(from, d, len, out var b); if (!eye && !shot) { both++; continue; } if (eye && shot) { seen++; continue; }
                if (!eye) { ghost++; Note(ghosts, Kind(e.collider.name), e.point, from, to); continue; }
                if (Physics.Raycast(from, d, len, 1 << Soft, No)) { leaves++; continue; }
                seen++; blocked++; Note(who, $"{Kind(Path(b.collider.transform))} [{b.collider.GetType().Name.Replace("Collider", "")}{(b.collider is MeshCollider m ? " " + Kind(m.sharedMesh.name) : "")}] {Surface.Of(b.collider)}", b.point, from, to);
            }
            t.Log($"SIGHT|{map}|see their target {seen}|stopped in thin air {blocked}|{100f * blocked / Mathf.Max(1, seen):0.00} %|pass through what is drawn {ghost}|{100f * ghost / Mathf.Max(1, both + ghost):0.00} % of the hidden|behind leaves or wire {leaves}");
            var top = int.Parse(ScenarioRunner.Arg("-hsTop", "14")); foreach (var w in who.OrderByDescending(w => w.Value.n).Take(top)) t.Log($"  blocked {w.Value.n,5}  {w.Key} {w.Value.what}");
            foreach (var w in ghosts.OrderByDescending(w => w.Value.n).Take(top / 2)) t.Log($"  ghost   {w.Value.n,5}  {w.Key} {w.Value.what}");
        }

        /// <summary>The first thing that stops a bullet. Glass does not, and what can move is not looked at.</summary>
        static bool Stopped(Vector3 from, Vector3 d, float len, out RaycastHit hit)
        {
            var at = 0f; for (var i = 0; i < 12; i++) { if (!Physics.Raycast(from + d * at, d, out hit, len - at, Layers.BulletMask & ~(1 << Layers.Hitbox), No)) return false; if (Surface.Of(hit.collider) != SurfaceType.Glass && !hit.rigidbody) return true; at += hit.distance + 0.05f; if (at >= len) break; }
            hit = default; return false;
        }
    }
}
