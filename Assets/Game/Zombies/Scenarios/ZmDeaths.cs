using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// How everybody goes down: the bosses, the special undead, a Brute, a walker, a hound, each by everything that kills. Nobody who dies on his feet rises first, except who is meant to fly (whoever is no boss and stands in a blast or close before a shotgun).
    /// Measured in every picture against the last one alive: how far the hips rise, how far the lowest part leaves the floor, when he kneels, when he lies. Then the bosses again where it is tight: on stairs, at a wall, beside furniture; nothing of them may end up inside or behind something.
    /// -hsCases "butler:frag;gardener:ak:wall" (who:hit:where) picks. -hsOnly butler,gardener: only these. -hsLog 1: every step of physics of the first second with the speed of each limb and what it touches. -hsStrip 1: twelve moments from the side. -hsMap as ever.
    /// </summary>
    public class ZmDeaths : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        const float Watch = 4.2f; static readonly float[] Moments = { 0f, 0.15f, 0.3f, 0.45f, 0.6f, 0.8f, 1f, 1.2f, 1.4f, 1.7f, 2.2f, 4f };
        static readonly string[] Bosses = { "butler", "gardener", "general" };
        ScenarioRunner _t; ZombiesMode _m; Actor _hero; Camera _cam; Light _lamp; bool _strip, _log, _over; System.Action _see; int _n; readonly FallJudge _judge = new(); readonly List<(string me, string it, float up, float dig)> _touch = new();

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _strip = ScenarioRunner.Arg("-hsStrip", "0") != "0"; _log = ScenarioRunner.Arg("-hsLog", "0") != "0"; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && Local.Player != null, 25, "mode running"); _m = ZombiesMode.Current; _hero = _m.Hero; _hero.Invulnerable = true; ZmBosses.Quiet = true; GameSettings.Data.bloodAndGore = true;
            ZmKit.OpenEverything(_m); _m.SkipTo(14); _m.StopAllCoroutines(); Empty(); yield return new WaitForSeconds(1.5f); Empty();
            _cam = new GameObject("DeathCam").AddComponent<Camera>(); _cam.enabled = false; _cam.nearClipPlane = 0.05f; _cam.fieldOfView = 50; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(_cam).renderPostProcessing = true; _lamp = _cam.gameObject.AddComponent<Light>(); _lamp.type = LightType.Point; _lamp.range = 11f; _lamp.intensity = 9f; _lamp.enabled = false; for (var i = 0; i < 4; i++) { Capture.Render(_cam, 64, 64, false); yield return null; }
            _t.StartCoroutine(EachPicture()); t.Log("who:hit:where | hips rise | leaves the floor by | fastest limb up | knees at | lies at | rests at | at rest");
            foreach (var c in Cases()) yield return One(c.Split(':')); _over = true; ZmBosses.Quiet = false;
        }

        static IEnumerable<string> Cases()
        {
            if (ScenarioRunner.Arg("-hsCases") is { } pick) return pick.Split(';').Where(x => x.Length > 0); var l = new List<string>(); foreach (var b in Bosses) foreach (var h in new[] { "ak", "spx", "longbow", "frag", "knife", "trap", "nuke" }) l.Add($"{b}:{h}");
            foreach (var k in new[] { "Detail", "Wailer", "Burster", "Brute", "Walker", "Hound" }) foreach (var h in new[] { "ak", "spx", "frag", "trap" }) l.Add($"{k}:{h}"); foreach (var b in Bosses) foreach (var w in new[] { "wall", "prop", "up", "down", "back" }) l.Add($"{b}:ak:{w}");
            var only = ScenarioRunner.Arg("-hsOnly", "").Split(',').Where(x => x.Length > 0).ToArray(); return only.Length == 0 ? l : l.Where(c => only.Contains(c.Split(':')[0])).ToList();
        }
        void Empty() { _m.Undead.ClearAll(); _m.Undead.Pending = 0; foreach (var z in Object.FindObjectsByType<ZombieActor>(FindObjectsInactive.Exclude)) if (!z.IsAlive) z.ClearAt = 0; foreach (var x in _m.PowerUps.Live) x.Expire(); }
        IEnumerator EachPicture() { while (!_over) { if (_see != null) _t.AtFrameEnd(_see); yield return null; } }

        // ---- where
        static bool Down(Vector3 from, out RaycastHit h, float far = 3f) => Physics.Raycast(from, Vector3.down, out h, far, Layers.MoveMask, QueryTriggerInteraction.Ignore);
        /// <summary>A level floor with room to fall in every direction, as near to this place as there is one.</summary>
        static bool Open(Vector3 near, float half, out Vector3 at)
        {
            for (var i = 0; i < 400; i++)
            {
                var p = near + Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward * (0.45f * Mathf.Sqrt(i)); if (!NavMesh.SamplePosition(p, out var n, 1.2f, NavMesh.AllAreas) || !Down(n.position + Vector3.up * 0.5f, out var h) || h.normal.y < 0.995f || Physics.CheckBox(h.point + Vector3.up * 1.55f, new Vector3(half, 1.4f, half), Quaternion.identity, Layers.MoveMask, QueryTriggerInteraction.Ignore)) continue;
                var flat = true; for (var x = -1; x <= 1; x++) for (var z = -1; z <= 1; z++) flat &= Down(h.point + new Vector3(x * half, 0.5f, z * half), out var g) && Mathf.Abs(g.point.y - h.point.y) < 0.03f; if (flat) { at = h.point; return true; }
            }
            at = near; return false;
        }
        /// <summary>Beside something: "wall" right before a high thing that he faces, "back" with his back to it, "prop" before a low one.</summary>
        static bool Beside(Vector3 near, string what, out Vector3 at, out Vector3 facing)
        {
            for (var i = 0; i < 900; i++)
            {
                var p = near + Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward * (0.35f * Mathf.Sqrt(i)); if (!NavMesh.SamplePosition(p, out var n, 1f, NavMesh.AllAreas) || !Down(n.position + Vector3.up * 0.5f, out var f) || f.normal.y < 0.99f) continue;
                for (var k = 0; k < 8; k++)
                {
                    var way = Quaternion.Euler(0, k * 45f, 0) * Vector3.forward; if (!Physics.Raycast(f.point + Vector3.up * 0.45f, way, out var low, 1.1f, Layers.SolidMask, QueryTriggerInteraction.Ignore) || low.distance < 0.55f || Mathf.Abs(low.normal.y) > 0.2f || Vector3.Dot(low.normal, way) > -0.9f) continue; var high = Physics.Raycast(f.point + Vector3.up * 1.7f, way, 1.6f, Layers.SolidMask, QueryTriggerInteraction.Ignore);
                    if (high != (what != "prop")) continue; at = f.point; facing = what == "back" ? -way : way; return true;
                }
            }
            at = near; facing = Vector3.forward; return false;
        }
        /// <summary>The middle of a flight of stairs near this place, looking up or down it.</summary>
        static bool Stairs(Vector3 near, bool up, out Vector3 at, out Vector3 facing)
        {
            foreach (var c in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude).Where(c => c.sharedMesh && c.gameObject.layer is Layers.Default or Layers.Hull && c.sharedMesh.name.EndsWith("_Ramp")).OrderBy(c => (c.bounds.center - near).sqrMagnitude))
            {
                var b = c.bounds; if (!Down(new Vector3(b.center.x, b.max.y + 0.3f, b.center.z), out var h, b.size.y + 1f) || h.normal.y is > 0.985f or < 0.6f || !NavMesh.SamplePosition(h.point, out var n, 0.6f, NavMesh.AllAreas)) continue; at = n.position; var way = -new Vector3(h.normal.x, 0, h.normal.z).normalized; facing = up ? way : -way; return true;
            }
            at = near; facing = Vector3.forward; return false;
        }

        // ---- one death
        IEnumerator One(string[] c)
        {
            var who = c[0]; var how = c[1]; var where = c.Length > 2 && c[2].Length > 0 ? c[2] : "open"; var name = string.Join(":", c); if (ZmBosses.Here) ZmBosses.Here.Withdraw(); Empty(); yield return null; yield return null;
            var house = ZmKit.Map == ZmKit.WhiteHouse; var near = !house ? new Vector3(0.5f, 0f, 10.5f) : who == "gardener" || who == "general" ? new Vector3(-13f, -1.2f, -22f) : new Vector3(0f, 0f, 8.8f); if (house && where is "up" or "down" && who != "butler") near = new Vector3(0f, -0.5f, -14f); Vector3 at, facing = Quaternion.Euler(0, _n * 47f, 0) * Vector3.forward;
            if (!(where switch { "open" => Open(near, 1.9f, out at) || Open(near, 1.4f, out at), "up" or "down" => Stairs(near, where == "up", out at, out facing), _ => Beside(near, where, out at, out facing) })) { _t.Fail($"{name}: no such place"); yield break; }
            // The hero stands behind him or before him, wherever there is room, and does nothing.
            var shot = -facing; var stand = at + facing * 5f; if (NavMesh.Raycast(at, stand, out var stop, NavMesh.AllAreas)) stand = stop.distance > 2.2f ? stop.position : at - facing * 3f; _m.Player.Teleport(NavMesh.SamplePosition(stand, out var sh, 2f, NavMesh.AllAreas) ? sh.position : stand, Quaternion.LookRotation(at - stand).eulerAngles.y); yield return null;
            Actor a; UndeadVisual v; if (Bosses.Contains(who))
            {
                var b = ZmBosses.Summon(who, at, Quaternion.LookRotation(facing), 1f); if (!b) { _t.Fail($"{name}: he did not come"); yield break; } for (var end = Time.time + 9f; Time.time < end && b.State != ZmBoss.Mind.Fighting;) { b.transform.SetPositionAndRotation(at, Quaternion.LookRotation(facing)); yield return null; } a = b; v = b.Visual; yield return null; b.transform.SetPositionAndRotation(at, Quaternion.LookRotation(facing)); yield return null;
            }
            else
            {
                var kind = System.Enum.Parse<UndeadKind>(who, true); var z = _m.Undead.Spawn(kind, 1e4f, UndeadGait.Walk); if (!z) { _t.Fail($"{name}: he did not come"); yield break; } z.HuntFrom(at); z.transform.rotation = Quaternion.LookRotation(facing); a = z; v = z.Visual; yield return new WaitForSeconds(0.5f);
            }
            var r = v.GetComponentInChildren<Ragdoll>(true); if (!r) { _t.Fail($"{name}: no body"); yield break; } var man = r.bodies.Length == 12; var floor = at.y; var hips = r.bodies[0].transform; var chest = r.bodies[man ? 2 : 1].transform; var size = hips.lossyScale.y;
            float rise = 0f, riseAt = 0f, air = 0f, airAt = 0f, fast = 0f, knees = -1f, lies = -1f, rests = -1f, hips0 = 0f, low0 = 0f, hit = -1f, was = 0f; var shots = 0; var from = Vector3.zero; var last = new Vector3[r.bodies.Length]; var level = where == "open"; var gifts = -1f;
            _see = () =>
            {
                if (!v || !r) return; var low = Lowest(r) - floor; var y = hips.position.y; if (hit < 0f) { hips0 = y; low0 = low; was = Time.time; for (var i = 0; i < last.Length; i++) last[i] = r.bodies[i].transform.position; return; }
                var t = Time.time - hit; var dt = Time.time - was; was = Time.time; if (_log && t < 0.12f) _t.Log($"picture {t:0.000}: hips {y - floor:0.000}, body {r.bodies[0].position.y - floor:0.000}, root {r.transform.position.y - floor:0.000}, rig {hips.parent.position.y - floor:0.000}, {(r.Active ? "physics" : "posed")}"); if (y - hips0 > rise) { rise = y - hips0; riseAt = t; } if (level && low - Mathf.Max(0f, low0) > air) { air = low - Mathf.Max(0f, low0); airAt = t; }
                if (dt > 0f) for (var i = 0; i < last.Length; i++) { var p = r.bodies[i].transform.position; fast = Mathf.Max(fast, (p.y - last[i].y) / dt); last[i] = p; }
                var up = (y - floor) / Mathf.Max(0.1f, hips0 - floor); if (knees < 0f && up < 0.66f) knees = t; if (lies < 0f && level && y - floor < 0.34f * size && chest.position.y - floor < 0.5f * size) lies = t; if (rests < 0f && r.Frozen) rests = t; if (gifts < 0f && _m.PowerUps.Live.Count > 0) gifts = t;
                if (_strip && shots < Moments.Length && t >= Moments[shots] - 0.001f) Picture(at, $"{_n:00}_{name.Replace(':', '_')}_{shots++:00}");
            };
            yield return null; yield return null; if (_strip) Place(at, facing); if (c.Length > 4) foreach (var x in c[4].Split('+')) Try(r, x);

            // The last hit.
            var body = v.Head ? Vector3.Lerp(at, v.Head.position, 0.72f) : a.BodyCenter; from = hips.position; var gun = how is "ak" or "spx" or "longbow" or "p9" or "lmg" ? WeaponCatalog.Get(how) : null; var d = new DamageInfo { Amount = 1e7f, Type = how switch { "frag" => DamageType.Explosion, "knife" => DamageType.Melee, "trap" => DamageType.Electric, "nuke" or "fire" => DamageType.Fire, _ => DamageType.Bullet }, Flags = how == "nuke" ? ShotFlags.Ash : 0, Zone = c.Length > 3 && c[3].Length > 0 ? System.Enum.Parse<HitZone>(c[3], true) : HitZone.Chest, Point = body - shot * 0.2f, Direction = how == "frag" ? (shot + Vector3.up * 0.5f).normalized : shot, Normal = -shot, Attacker = how == "trap" ? null : _hero, Weapon = gun, Distance = how == "spx" ? 2.5f : 8f, Force = 80f }; var id = 900000 + who.Sum(x => x) * 31 + how.Sum(x => x) + _n * 17;
            if (_log) { foreach (var b in r.bodies) if (!b.GetComponent<LimbFeeler>()) b.gameObject.AddComponent<LimbFeeler>(); _touch.Clear(); LimbFeeler.Told = (me, it, up, dig) => _touch.Add((me, it, up, dig)); }
            for (var end = Time.time + 3f; a.IsAlive && Time.time < end;) { d.ShotId = id++; var y0 = hips.position.y; var root0 = a.transform.position.y; a.ApplyDamage(d); if (_log) _t.Log($"hips {y0 - floor:0.000} -> {hips.position.y - floor:0.000}, last picture {hips0 - floor:0.000}, root {root0 - floor:0.000} -> {a.transform.position.y - floor:0.000}, lowest {Lowest(r) - floor:0.000}"); if (a.IsAlive) yield return null; } if (a.IsAlive) { _t.Fail($"{name}: he does not die"); _see = null; yield break; } hit = Time.time; if (_strip) Picture(at, $"{_n:00}_{name.Replace(':', '_')}_{shots++:00}");
            if (_log) _t.StartCoroutine(Steps(name, r, floor)); while (Time.time < hit + Watch) yield return null; _see = null; LimbFeeler.Told = null;
            _judge.Look(r); var ash = how == "nuke"; var gone = who.Equals("Burster", System.StringComparison.OrdinalIgnoreCase); var through = !ash && !gone && Physics.Linecast(from, hips.position + Vector3.up * 0.12f, out var w, Layers.SolidMask, QueryTriggerInteraction.Ignore) ? w.collider.name : "";
            _t.Log($"{name,-22} | rise {rise * 100,5:0.0} cm ({riseAt:0.00} s) | air {air * 100,5:0.0} cm ({airAt:0.00} s) | up {fast:0.0} m/s | knees {knees:0.00} | lies {lies:0.00} | rests {rests:0.00} | gifts {gifts:0.00} | {(ash || gone ? "nothing left" : (_judge.Faults.Length == 0 ? "right" : "NOT RIGHT " + _judge.Faults) + " | " + _judge)}{(through.Length > 0 ? " | BEHIND " + through : "")}");
            var flies = !Bosses.Contains(who) && (how is "frag" or "spx") || who == "Hound" || ash; _t.Expect(flies || rise < 0.03f, $"{name}: nobody rises when he dies ({rise * 100:0.0} cm)"); if (!ash && !gone) _t.Expect(_judge.Faults.Length == 0 && through.Length == 0, $"{name}: lies as the dead lie"); _n++;
        }

        /// <summary>For the search: what if the feet did not reach into the floor (feet), if hips and legs were as wide as the man in the coat (coat), if his legs had no strength (weak)?</summary>
        static void Try(Ragdoll r, string what)
        {
            foreach (var c in r.colliders)
            {
                if (what == "feet" && c.name.EndsWith("Foot") && c is CapsuleCollider f) f.radius = Mathf.Min(f.radius, 0.035f); if (what == "coat" && c.name == "Doll_Hips" && c is BoxCollider b) { b.size = new Vector3(Mathf.Min(b.size.x, 0.28f), Mathf.Min(b.size.y, 0.18f), Mathf.Min(b.size.z, 0.24f)); b.center = Vector3.zero; b.transform.localPosition = new Vector3(0f, -0.02f, 0f); }
                if (what == "coat" && c.name.EndsWith("Thigh") && c is CapsuleCollider t) t.radius = Mathf.Min(t.radius, 0.085f); if (what == "coat" && c.name.EndsWith("Calf") && c is CapsuleCollider k) k.radius = Mathf.Min(k.radius, 0.066f);
            }
            if (what == "weak") r.muscle = 1f;
        }

        static float Lowest(Ragdoll r)
        {
            var y = float.MaxValue; foreach (var c in r.colliders)
            {
                var t = c.transform; var s = t.lossyScale.x; if (c is BoxCollider b) { var h = b.size * (0.5f * s); y = Mathf.Min(y, t.TransformPoint(b.center).y - Mathf.Abs(t.right.y) * h.x - Mathf.Abs(t.up.y) * h.y - Mathf.Abs(t.forward.y) * h.z); }
                else if (c is CapsuleCollider k) { var axis = k.direction == 0 ? t.right : k.direction == 1 ? t.up : t.forward; y = Mathf.Min(y, t.TransformPoint(k.center).y - Mathf.Abs(axis.y) * Mathf.Max(0f, k.height * 0.5f - k.radius) * s - k.radius * s); }
            }
            return y;
        }

        /// <summary>For the search: every step of the first second.</summary>
        IEnumerator Steps(string name, Ragdoll r, float floor)
        {
            _t.Log($"--- {name}: mass {r.bodies.Sum(b => b.mass):0}, muscle {r.muscle:0}"); var from = Time.fixedTime; for (var i = 0; i < 50 && r.Active; i++)
            {
                yield return new WaitForFixedUpdate(); var b = r.bodies; string V(int k) => $"{b[k].linearVelocity.y:0.0}"; var all = b.Sum(x => x.mass); var mid = b.Aggregate(Vector3.zero, (s, x) => s + x.worldCenterOfMass * x.mass) / all; var speed = b.Aggregate(Vector3.zero, (s, x) => s + x.linearVelocity * x.mass) / all;
                _t.Log($"{Time.fixedTime - from:0.00} hips {b[0].position.y - floor:0.00} middle {mid.y - floor:0.00} going {speed.y:0.00} | " + string.Join(" ", b.Select((x, k) => x.name.Replace("UpperArm", "Arm") + " " + V(k))) + " | " + string.Join(", ", _touch.OrderByDescending(x => Mathf.Abs(x.up) + Mathf.Max(0f, x.dig) * 100f).Where(x => Mathf.Abs(x.up) > 1f || x.dig > 0.005f).Take(9).Select(x => $"{x.me}|{x.it} up {x.up:0} deep {x.dig * 100:0.0}"))); _touch.Clear();
            }
        }
        void Place(Vector3 at, Vector3 facing)
        {
            var eye = at + Vector3.up * 1.25f; var best = -1f; foreach (var a in new[] { 90f, -90f, 60f, -60f, 120f, -120f, 30f, -30f, 150f, -150f }) { var way = Quaternion.Euler(0, a, 0) * facing; var free = Physics.SphereCast(eye, 0.15f, way, out var h, 4.2f, Layers.SolidMask, QueryTriggerInteraction.Ignore) ? h.distance : 4.2f; if (free > best + 0.4f) { best = free; _cam.transform.position = eye + way * (free - 0.05f) + Vector3.up * 0.1f; } }
            _cam.transform.LookAt(at + Vector3.up * 1.05f);
        }
        void Picture(Vector3 at, string name) { _lamp.enabled = true; File.WriteAllBytes($"{_t.OutDir}/{name}.png", Capture.Render(_cam, 360, 360, false)); _lamp.enabled = false; }
    }
}
