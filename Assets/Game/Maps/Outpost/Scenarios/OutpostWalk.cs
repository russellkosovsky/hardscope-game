using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// OUTPOST walked from end to end. A quick agent runs to every marker, over the bots' climbs as well. Then the real player, with their width, steps and jumps, sprints to every marker
    /// that needs no climbing. Then the roof hatch: down through it, never up. Last the pictures, at eye height with the gun in view: spawns and lanes with a soldier 40 m away
    /// (each again without them, so the difference can be measured), the operations room, the hatch from the roof, and the intro cameras.
    ///   python3 -I Tools/u.py play OutpostWalk .swarm/walk --seconds 300          add  -- -hsOnly Pictures  for the pictures alone (40 s), Fire for the wreck from all sides, Holes for eight rounds into each kind of wall
    /// </summary>
    public class OutpostWalk : Scenario
    {
        const int OnFoot = ~(1 << 2);   // area 2 = links that only bots can use
        const float Floor = 0.6f, Roof = 4.05f; static readonly Vector3 Hole = new(-16f, Roof, 11f), RoofSide = new(-14.6f, Roof, 11f), RoomSide = new(-16f, Floor, 10.2f);
        public override string Scene => "MP_Outpost";
        /// <summary>What this map lives from, close up and from afar: the truck at flag C, the earth walls, the smoke over the crash.</summary>
        static readonly (string name, Vector3 eye, Vector3 look)[] Spots =
        {
            ("fire_back_near", new(4.3f, 1.95f, 5.7f), new(-3f, 1.5f, 3.2f)), ("fire_back_far", new(8.6f, 2f, 9.4f), new(-1.5f, 1.4f, 2.4f)), ("fire_north", new(-2.6f, 1.95f, 9.6f), new(-0.2f, 1.2f, 2.6f)), ("fire_front", new(-8.5f, 1.7f, -5.5f), new(-1.5f, 2.2f, 3)),
            ("truck_1", new(16.2f, 1.75f, -1.5f), new(15.6f, 1.5f, -3.4f)), ("truck_4", new(18.4f, 1.75f, 0.9f), new(14.9f, 1.5f, -3.6f)), ("truck_15", new(9.4f, 1.75f, 9.4f), new(14.7f, 1.5f, -3.7f)),
            ("wall_1", new(-17.6f, 1.85f, -9.9f), new(-17.2f, 1.3f, -8f)), ("wall_top", new(-21.8f, 4.4f, -11f), new(-17.6f, 2f, -8f)), ("wall_long", new(-29.2f, 1.9f, 3f), new(-32f, 2f, 16f)),
            ("smoke_far", new(-22f, 1.9f, -20f), new(0, 13f, 4f)), ("smoke_near", new(4.6f, 1.75f, -6.4f), new(-1f, 9f, 5f))
        };
        static WaitForSeconds W(float s) => new(s);
        static bool InRoom(Vector3 p) => p.x > -20.4f && p.x < -13.5f && p.z > 9f && p.z < 15.1f && p.y < Floor + 0.3f;
        ScenarioRunner _t; PlayerActor _p; ScriptedInput _h; int _soldiers;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; foreach (var type in new[] { MarkerType.SpawnAlpha, MarkerType.SpawnBravo, MarkerType.SpawnAny, MarkerType.Flag, MarkerType.Snipe, MarkerType.Cover, MarkerType.Lane }) t.Log($"{type}: {MapMarker.Find(type).Count}");
            var stops = Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).Where(m => m.type is not (MarkerType.HeliPath or MarkerType.IntroCamera)).OrderBy(m => (m.transform.position.x * 7.3f + m.transform.position.z * 13.7f) % 17f).ToArray();
            var only = ScenarioRunner.Arg("-hsOnly"); if (only == "Holes") { yield return Holes(); yield break; } if (only == "Fire") { yield return Fire(); yield break; } var all = only != "Pictures"; if (all) yield return Agent(stops); _p = ScriptedInput.Enter(out _h, MapMarker.Find(MarkerType.SpawnAlpha)[0].transform.position, 0, new Loadout { primary = "carbine", secondary = "longbow" });
            if (all) { yield return Player(stops.ToList()); yield return HatchDown(); yield return HatchUp(); } yield return Pictures();
            _p.gameObject.SetActive(false); var cam = new GameObject("WalkCam").AddComponent<Camera>(); cam.fieldOfView = 58; cam.farClipPlane = 1500; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true; Local.View = cam;
            foreach (var m in MapMarker.Find(MarkerType.IntroCamera)) { cam.transform.SetPositionAndRotation(m.transform.position, m.transform.rotation); yield return W(0.5f); t.Shot("intro_" + m.id, cam); }
            foreach (var (name, eye, look) in Spots) { cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); yield return W(0.5f); t.Shot(name, cam); }
            // What the smoke costs where it hurts most: standing under it, straight up into the column. The middle of the picture proves that it was drawn.
            var smoke = GameObject.Find("WreckSmoke"); cam.transform.SetPositionAndRotation(new Vector3(-3.2f, 1.7f, 5f), Quaternion.LookRotation(new Vector3(-0.8f, 18, 0.4f))); yield return W(0.5f); t.Shot("smoke_up", cam); var rt = Capture.Target(1728, 1117); var px = new Texture2D(1, 1); cam.targetTexture = rt;
            (double ms, Color middle) Cost(bool on) { smoke.SetActive(on); void Sync() { RenderTexture.active = rt; px.ReadPixels(new Rect(864, 558, 1, 1), 0, 0); RenderTexture.active = null; } for (var i = 0; i < 10; i++) cam.Render(); Sync(); var w = System.Diagnostics.Stopwatch.StartNew(); for (var i = 0; i < 60; i++) cam.Render(); Sync(); return (w.Elapsed.TotalMilliseconds / 60, px.GetPixel(0, 0)); }
            for (var i = 0; i < 3; i++) { var with = Cost(true); var without = Cost(false); t.Log($"smoke looking up under it: {with.ms:0.00} ms a picture with it (middle {with.middle}), {without.ms:0.00} without (middle {without.middle})"); } smoke.SetActive(true); cam.targetTexture = null;
        }

        /// <summary>The burning wreck from all sides, each twice, a second apart: flames move, a still can catch them low.</summary>
        IEnumerator Fire()
        {
            _p = ScriptedInput.Enter(out _h, MapMarker.Find(MarkerType.SpawnAlpha)[0].transform.position, 0, new Loadout { primary = "carbine", secondary = "longbow" }); HudState.Visible = false; yield return W(1); _p.gameObject.SetActive(false);
            var cam = new GameObject("FireCam").AddComponent<Camera>(); cam.fieldOfView = 58; cam.farClipPlane = 1500; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true; Local.View = cam;
            foreach (var (name, eye, look) in Spots.Where(s => s.name.StartsWith("fire"))) { cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); yield return W(3); _t.Shot(name + "_1", cam); yield return W(1); _t.Shot(name + "_2", cam); }
        }

        /// <summary>Eight rounds into each kind of wall, seen from two metres: does every one leave its hole?</summary>
        IEnumerator Holes()
        {
            _p = ScriptedInput.Enter(out _h, MapMarker.Find(MarkerType.SpawnAlpha)[0].transform.position, 0, new Loadout { primary = "carbine", secondary = "longbow" }); _p.Invulnerable = true; HudState.Visible = false; yield return W(1); _p.gameObject.SetActive(false); var gun = WeaponCatalog.Get("carbine");
            var cam = new GameObject("HoleCam").AddComponent<Camera>(); cam.fieldOfView = 46; cam.farClipPlane = 1500; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true; Local.View = cam;
            foreach (var (name, at, normal) in Walls)
            {
                var side = Vector3.Cross(normal, Vector3.up); cam.transform.position = at + normal * 1.9f + side * 0.7f + Vector3.up * 0.1f; cam.transform.LookAt(at); yield return W(0.6f); _t.Shot(name + "_a", cam); Random.InitState(5); var from = at + normal * 2 + Vector3.up * 0.1f; var id = Ballistics.NextShotId();
                for (var i = 0; i < 8; i++) { var to = at + side * (i % 4 * 0.13f - 0.2f) + Vector3.up * (i / 4 * 0.18f - 0.09f); if (i == 0) _t.Log($"{name}: {(Physics.Raycast(from, to - from, out var h, 6, Layers.BulletMask, QueryTriggerInteraction.Ignore) ? $"hits {h.collider.name} at {h.point:0.00}, wanted {to:0.00}" : "hits nothing")}"); Ballistics.Fire(new Shot { Shooter = _p, Weapon = gun, Origin = from, Direction = (to - from).normalized, VisualOrigin = from, DamageMul = 0.01f, ShotId = id }); yield return W(0.08f); }
                yield return W(2.2f); _t.Shot(name + "_b", cam);
            }
        }
        static readonly (string name, Vector3 at, Vector3 normal)[] Walls =
        {
            ("south", new(-25.4f, 2.1f, 8.5f), Vector3.back), ("south_low", new(-25.4f, 1.1f, 8.5f), Vector3.back), ("south_mid", new(-20.6f, 2.1f, 8.5f), Vector3.back), ("east", new(-13f, 2.1f, 14.2f), Vector3.right), ("west", new(-27f, 2.1f, 12.9f), Vector3.left), ("inside", new(-19.5f, 2.1f, 9f), Vector3.forward), ("twall", new(2.6f, 1.6f, 13.46f), Vector3.back), ("container", new(23.4f, 1.6f, 8.78f), Vector3.back)
        };

        // ---------------------------------------------------------------- the agent
        IEnumerator Agent(MapMarker[] stops)
        {
            var body = new GameObject("Agent"); NavMesh.SamplePosition(stops[0].transform.position, out var h, 2, -1); body.transform.position = h.position; var a = body.AddComponent<NavMeshAgent>(); a.speed = 24; a.acceleration = 400; a.angularSpeed = 2000; a.autoBraking = true; a.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            var bad = 0; foreach (var m in stops)
            {
                var ok = NavMesh.SamplePosition(m.transform.position, out h, 0.8f, -1) && a.SetDestination(h.position); var until = Time.time + 14; while (ok && Time.time < until && (a.pathPending || a.remainingDistance > 0.6f || a.isOnOffMeshLink)) yield return null;
                if (!ok || Vector3.Distance(a.transform.position, h.position) > 1.6f) { bad++; _t.Log($"did not reach {m.name} at {m.transform.position}, stopped at {a.transform.position}"); a.Warp(h.position); }
            }
            _t.Expect(bad == 0, $"agent reached all {stops.Length} markers");
            foreach (var down in new[] { true, false })
            {
                a.Warp(down ? RoofSide : RoomSide); var goal = down ? RoomSide : RoofSide; a.SetDestination(goal); var hatch = false; var until = Time.time + 14;
                while (Time.time < until && (a.pathPending || a.remainingDistance > 0.4f || a.isOnOffMeshLink)) { if (a.isOnOffMeshLink) { var l = a.currentOffMeshLinkData; hatch |= Mathf.Abs(l.startPos.y - l.endPos.y) > 2.5f && Flat(l.startPos - Hole) < 2f && Flat(l.endPos - Hole) < 2f; } yield return null; }
                var there = Vector3.Distance(a.transform.position, goal) < 1f; _t.Expect(there && hatch == down, down ? $"agent drops through the hatch into the room (arrived {there}, by the hatch {hatch})" : $"agent goes back to the roof by the stairs, not up the hatch (arrived {there}, by the hatch {hatch})");
            }
            Object.Destroy(body);
        }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // ---------------------------------------------------------------- the player
        /// <summary>Sprints to the nearest marker left, along the ground only. A place that stops them for longer than a jump cures is a failure.</summary>
        IEnumerator Player(List<MapMarker> left)
        {
            ScriptedInput.Blind(_p); _p.Invulnerable = true; GameSettings.Data.autoSprint = false; yield return W(0.5f); var path = new NavMeshPath(); int reached = 0, climbs = 0, stuck = 0; var hops = new List<string>(); var metres = 0f;
            while (left.Count > 0)
            {
                var here = _p.transform.position; var m = left.OrderBy(x => (x.transform.position - here).sqrMagnitude).First(); left.Remove(m);
                if (!NavMesh.SamplePosition(here, out var from, 1.2f, OnFoot) || !NavMesh.SamplePosition(m.transform.position, out var to, 0.8f, OnFoot) || !NavMesh.CalculatePath(from.position, to.position, OnFoot, path) || path.status != NavMeshPathStatus.PathComplete) { climbs++; continue; }
                var c = path.corners; var near = float.MaxValue; var since = Time.time; var hopped = false; var last = here;
                for (var i = 1; i < c.Length;)
                {
                    var p = _p.transform.position; metres += Flat(p - last); last = p; var d = c[i] - p; d.y = 0; if (d.magnitude < 0.45f) { i++; near = float.MaxValue; since = Time.time; hopped = false; continue; }
                    if (d.magnitude < near - 0.15f) { near = d.magnitude; since = Time.time; } var still = Time.time - since; if (still > 2.5f) break;
                    if (still > 0.4f && !hopped) { hopped = true; hops.Add($"{p:0.0} at {(Physics.CapsuleCast(p + Vector3.up * 0.4f, p + Vector3.up * 1.5f, 0.28f, d.normalized, out var wall, 0.6f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? wall.collider.name + " in " + wall.collider.transform.parent.name : "nothing solid")} towards {c[i]:0.0},"); } _h.Jump = still > 0.4f && still % 0.5f < 0.1f; _p.View.SetAim(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0); _h.Move = Vector2.up; _h.Sprint = d.magnitude > 1f; yield return null;
                }
                _h.Rest(); if (Vector3.Distance(_p.transform.position, to.position) < 1.3f) { reached++; continue; }
                stuck++; _t.Fail($"player stopped at {_p.transform.position:0.0} on the way from {here:0.0} to {m.name} {to.position:0.0}"); _p.Teleport(to.position, 0); yield return W(0.2f);
            }
            _t.Expect(stuck == 0 && reached > 100, $"player reached {reached} markers on foot, {metres:0} m; {climbs} need a climb, {stuck} times stuck"); _t.Log($"places where the player had to jump: {hops.Count} {string.Join(" ", hops.Take(10))}");
        }

        IEnumerator HatchDown()
        {
            _p.Teleport(MapMarker.Find(MarkerType.SpawnAlpha)[0].transform.position, 0); // out of the motor's way
            var body = new GameObject("Body") { layer = Layers.Player }.AddComponent<CapsuleCollider>(); var all = Sweep(new PlayerMotor(_p.Tuning, body), Hole, Floor); Object.Destroy(body.gameObject); var kept = all.Where(x => !x.fell).ToList();
            _t.Expect(kept.Count == 0, $"the motor falls through the hatch in {all.Count - kept.Count} of {all.Count} runs from the north and east{string.Concat(kept.Take(6).Select(x => $"; {x.pace} at {x.fps} fps towards {x.yaw:0} ended {x.end:0.00} from the hole"))}");
            _p.Invulnerable = false; foreach (var (from, yaw, sprint) in new[] { (RoofSide, 270f, false), (RoofSide, 270f, true), (new Vector3(-16.1f, Roof, 14.6f), 180f, false), (new Vector3(-16.1f, Roof, 14.6f), 180f, true), (new Vector3(-14.4f, Roof, 13.2f), 216f, true) })
            {
                _p.ResetHealth(_p.MaxHealth); _p.Teleport(from + Vector3.up * 0.03f, yaw); yield return W(0.4f); var top = _p.transform.position; _h.Move = Vector2.up; _h.Sprint = sprint; var end = Time.time + 2.5f; while (Time.time < end && _p.transform.position.y > Floor + 0.1f) yield return null;
                _h.Rest(); yield return W(0.5f); var p = _p.transform.position; _t.Expect(top.y > Roof - 0.1f && InRoom(p) && _p.Health >= _p.MaxHealth, $"player {(sprint ? "sprinting" : "running")} at the hatch from {top:0.0} lands in the room at {p:0.0}, health {_p.Health:0} of {_p.MaxHealth:0}");
            }
        }

        /// <summary>The motor alone, run at the hole from the open sides: every pace and frame rate, a little off centre, and caught at different moments of a step. Forward stays pressed.</summary>
        public static List<(string pace, int fps, float yaw, bool fell, Vector3 end)> Sweep(PlayerMotor m, Vector3 hole, float floor, float yaw0 = 180, float yaw1 = 270)
        {
            var all = new List<(string, int, float, bool, Vector3)>();
            foreach (var pace in new[] { "crouched", "running", "sprinting", "tactical sprint", "sliding" }) foreach (var fps in new[] { 30, 60, 120, 240 }) for (var yaw = yaw0; yaw <= yaw1; yaw += 15) foreach (var side in new[] { -0.3f, 0f, 0.3f }) for (var k = 0; k < 5; k++)
            {
                var slide = pace == "sliding"; m.Teleport(hole + Quaternion.Euler(0, yaw, 0) * new Vector3(side, 0.03f, -1.9f - k * 0.015f));
                var i = new MoveInput { Move = Vector2.up, Yaw = yaw, Speed = 1, SprintSpeed = 1, Aim = 1, ToggleCrouch = true, AutoSprint = pace is not ("crouched" or "running"), SprintDown = pace == "tactical sprint", CrouchDown = pace == "crouched" };
                for (var f = 0; f < fps * 1.5f && m.Position.y > floor + 0.3f; f++) { if (slide && Flat(m.Position - hole) < 1.5f) { i.CrouchDown = true; slide = false; } m.Tick(i, 1f / fps); i.CrouchDown = i.SprintDown = false; }
                all.Add((pace, fps, yaw, m.Position.y <= floor + 0.3f, m.Position - hole));
            }
            return all;
        }

        /// <summary>From everything in the room that can be stood on, jumping at the hole as hard as the body can.</summary>
        IEnumerator HatchUp()
        {
            var high = 0f; var stood = 0f; foreach (var from in new[] { new Vector3(-16f, 0, 9.9f), new Vector3(-16.3f, 0.95f, 12.35f), new Vector3(-17.2f, 0.95f, 12.5f), new Vector3(-14f, 0.95f, 9.65f), new Vector3(-15.2f, 0.7f, 9.5f), new Vector3(-19.8f, 0.95f, 10.6f) }) foreach (var run in new[] { false, true })
            {
                var to = Hole - from; _p.Teleport(from + Vector3.up * (Floor + 0.03f), Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); yield return W(0.4f); stood = Mathf.Max(stood, _p.transform.position.y); _h.Move = Vector2.up; _h.Sprint = run; if (run) yield return W(0.12f);
                for (var end = Time.time + 1.6f; Time.time < end;) { _h.Jump = Time.time % 0.3f < 0.15f; high = Mathf.Max(high, _p.transform.position.y); yield return null; } _h.Rest(); yield return null;
            }
            _t.Expect(high < Roof - 1f, $"no way back up the hatch: best stand {stood:0.00} m, best jump {high:0.00} m, roof {Roof:0.00} m");
        }

        // ---------------------------------------------------------------- pictures
        IEnumerator Pictures()
        {
            _p.Invulnerable = true; _p.ResetHealth(_p.MaxHealth); _p.View.World.enabled = true; HudState.Visible = false;
            foreach (var type in new[] { MarkerType.SpawnAlpha, MarkerType.SpawnBravo }) yield return Lane(type.ToString(), MapMarker.Find(type));
            foreach (var g in MapMarker.Find(MarkerType.Lane).GroupBy(m => m.id).OrderBy(g => g.Key)) yield return Lane("lane_" + g.Key, g);
            yield return Take("ops_room", new Vector3(-14.3f, Floor, 10.9f), 312, 0); yield return Take("ops_lamp", new Vector3(-14.3f, Floor, 10.8f), 285, 20); yield return Take("ops_board", new Vector3(-15.3f, Floor, 14.1f), 90, 0); yield return Take("ops_board_far", new Vector3(-18.6f, Floor, 14.0f), 92, 0); yield return Take("roof_hatch", new Vector3(-14.3f, Roof, 12.9f), 228, -14);
        }

        /// <summary>From the marker whose own direction shows a standing soldier 40 m away best.</summary>
        IEnumerator Lane(string name, IEnumerable<MapMarker> from)
        {
            MapMarker best = null; var mark = Vector3.zero; var turn = 999f;
            foreach (var m in from) for (var k = 0; k <= 24 && k * 2.5f < turn; k++) foreach (var side in new[] { 1, -1 })
            {
                var eye = m.transform.position + Vector3.up * 1.64f; var q = m.transform.position + Quaternion.Euler(0, m.transform.eulerAngles.y + side * k * 2.5f, 0) * Vector3.forward * 40f; q.y = 0.8f; if (k * 2.5f >= turn || !NavMesh.SamplePosition(q, out var h, 1.5f, -1)) continue;
                if (new[] { 0.35f, 1.1f, 1.7f }.All(up => !Physics.Linecast(eye, h.position + Vector3.up * up, Layers.SightMask, QueryTriggerInteraction.Ignore))) { best = m; mark = h.position; turn = k * 2.5f; }
            }
            if (!best) { var m = from.First(); _t.Log($"{name}: no open line of 40 m near any marker's direction"); yield return Take(name, m.transform.position, m.transform.eulerAngles.y, 0); yield break; }
            var d = mark - best.transform.position; yield return Take(name, best.transform.position, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0, mark);
        }

        IEnumerator Take(string name, Vector3 feet, float yaw, float pitch, Vector3? mark = null)
        {
            _h.Rest(); _p.Teleport(feet + Vector3.up * 0.03f, yaw); GameObject g = null; SoldierVisual s = null; var face = Quaternion.Euler(0, yaw + 180, 0);
            if (mark is { } at) { g = Object.Instantiate(Resources.Load<GameObject>("Soldier"), at, face); s = g.GetComponent<SoldierVisual>(); s.SetSkin(_soldiers++ % 2 == 0 ? Team.Bravo : Team.Alpha, 1); s.SetWeapon(WeaponCatalog.Get("carbine")); }
            for (var end = Time.time + 1.4f; Time.time < end;) { _p.View.SetAim(yaw, pitch); if (s) { s.SetLocomotion(Vector3.zero, true, Stance.Stand, false, false); s.SetAim(face * Vector3.forward, 1); } yield return null; }
            _t.Shot(name); if (!g) yield break; var c = _p.View.World; Vector3 lo = c.WorldToViewportPoint(mark.Value), hi = c.WorldToViewportPoint(mark.Value + Vector3.up * 1.85f);
            _t.Log($"soldier in {name}: {Vector3.Distance(c.transform.position, mark.Value):0.0} m from {feet:0.0} at {mark.Value:0.0}, {(_soldiers % 2 == 1 ? "Bravo" : "Alpha")}, box {lo.x:0.0000} {1 - hi.y:0.0000} {1 - lo.y:0.0000}"); g.SetActive(false); _t.Shot(name + "_empty"); Object.Destroy(g);
        }
    }
}
