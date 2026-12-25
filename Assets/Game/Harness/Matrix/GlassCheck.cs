using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>
    /// Breaks glass in every way there is, on the real maps, and checks what must be true: first hole, burst, shotgun, blast, grenade in flight, knife, a jump through it, a bot shooting through it, a new match with whole panes.
    /// -hsMaps dhb: only these maps. -hsPictures 0: numbers only. -hsParts hole,burst,blast,knife,throw,jump,bot,again
    /// </summary>
    public class GlassCheck : ReelStage
    {
        public override MatchConfig Config => On(Highline);
        static readonly string Maps = ScenarioRunner.Arg("-hsMaps", "hdb"), Parts = ScenarioRunner.Arg("-hsParts", "hole,burst,tick,blast,knife,throw,roof,jump,bot,again"); static readonly bool Pictures = ScenarioRunner.Arg("-hsPictures", "1") == "1";
        static bool Do(string part) => Parts.Split(',').Contains(part);
        string _map; static IReadOnlyList<GlassPane> Panes => GlassService.Panes; [System.Runtime.InteropServices.DllImport("libSystem.dylib")] static extern ulong clock_gettime_nsec_np(int clock);

        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; GlassService.Clock = () => clock_gettime_nsec_np(16) / 1e6; if (Glass.Current == null) { t.Fail("no glass service: materials missing, run with -hsGlass <bundle>"); yield break; }
            foreach (var c in Maps)
            {
                var scene = c == 'h' ? Highline : c == 'd' ? Drydock : c == 'b' ? Blackridge : Outpost; _map = c.ToString(); yield return Enter(scene);
                t.Log($"{scene}: {Panes.Count} panes ({Panes.Count(p => p.Safety)} safety), found in {GlassService.FindMs:0.0} ms, whole stay: {string.Join(", ", GlassService.StaysWhole.Distinct())}"); foreach (var g in Panes.GroupBy(p => $"{p.Width:0.00} x {p.Height:0.00}").OrderByDescending(g => g.Count()).Take(6)) t.Log($"  {g.Count()} of {g.Key} m, takes {g.First().Hits:0.0}, e.g. at {g.First().Centre}");
                var all = Panes.Count; if (c == 'o') { t.Expect(Panes.Count == 0, "Outpost has no glass"); continue; } t.Expect(Panes.Count > 20, "panes are found"); t.Expect(Panes.All(p => p.Now == GlassPane.State.Whole), "all are whole at the start");
                if (Do("hole")) yield return Try("hole", Holes()); if (Do("burst")) yield return Try("burst", Spread()); if (Do("tick")) yield return Try("tick", Tick()); if (Do("blast")) yield return Try("blast", Blast()); if (Do("knife")) yield return Try("knife", Knife()); if (Do("throw")) yield return Try("throw", Thrown()); if (c == 'd' && Do("roof")) yield return Try("roof", Roof());
                var worst = GlassService.BreakMs; if (c != 'b' && Do("jump")) yield return Try("jump", Jump()); if (c == 'h' && Do("bot")) yield return Try("bot", BotThrough());
                t.Log($"{scene}, by the clock of the thread: worst break {worst:0.00} ms (with the panes hung up for the jump and the bot, larger than any window glass of the maps: {GlassService.BreakMs:0.00}), worst frame of dice {GlassService.RainMs:0.00} ms, {GlassService.PiecesMade} pieces so far, {GC.GetTotalMemory(false) / 1048576} MB managed"); t.Expect(worst < 2f, "no pane of the map takes more than 2 ms of this thread");
                if (Do("again")) { yield return Enter(scene); t.Expect(Panes.Count == all && Panes.All(p => p.Now == GlassPane.State.Whole), $"a new match has all {all} panes again"); t.Expect(GlassService.PiecesAlive == 0, "and nothing lies about"); }
            }
        }

        // ---- finding a pane one can stand in front of
        /// <summary>Whole panes with free ground at that distance on one side, best looking first: large and near eye height.</summary>
        GlassPane Some(float back, out Vector3 eye, Func<GlassPane, bool> also = null)
        {
            foreach (var p in Panes.Where(p => p.Now == GlassPane.State.Whole && (also == null || also(p))).OrderBy(p => Mathf.Abs(p.Normal.y) * 9 - p.Width * p.Height + Mathf.Abs(p.Centre.y - Me.transform.position.y - 1.6f) * 0.2f)) foreach (var s in new[] { 1f, -1f })
            {
                var from = p.Centre + p.Normal * (s * back); if (Hit(p.Centre + p.Normal * (s * 0.1f), p.Normal * s, back, out _) || Hit(p.Centre - p.Normal * (s * 0.1f), -p.Normal * s, 0.8f, out _)) continue; if (!Hit(from, Vector3.down, 9f, out var g) || g.normal.y < 0.8f) continue; eye = from; return p;
            }
            eye = default; return null;
        }
        void Picture(string name) { if (Pictures) T.Shot($"{_map}_{name}", Cam, 1400, 905); }
        void Aim(GlassPane p, Vector3 eye, float aside = 0.35f, float down = 0f, float fov = 55) { var side = Vector3.Cross(Vector3.up, p.Normal); var at = eye + side * ((eye - p.Centre).magnitude * aside) + Vector3.up * 0.1f; Eye(at, p.Centre + Vector3.down * down, fov); T.Log($"pane {p.Centre}, normal {p.Normal}, eye {at}"); }
        static bool Free(GlassPane p, float side) => !Physics.Linecast(p.Centre + p.Normal * (0.3f * side), p.Centre - p.Normal * (0.3f * side), Layers.BulletMask, QueryTriggerInteraction.Ignore);

        IEnumerator Holes()
        {
            var p = Some(2.2f, out var eye); if (!p) { T.Fail("no pane to shoot at"); yield break; } var s = Mathf.Sign(Vector3.Dot(eye - p.Centre, p.Normal)); Aim(p, eye); yield return W(0.4f); Picture("0_whole"); var hit = p.Centre + Vector3.Cross(Vector3.up, p.Normal) * 0.07f + Vector3.up * 0.05f;
            T.Expect(!Free(p, s), "a whole pane stops a line"); var made = GlassService.PiecesMade; Bullet(eye, hit); yield return null; yield return null; Picture("1_first"); T.Expect(p.Now == (p.Safety ? GlassPane.State.Crazed : GlassPane.State.Cracked), $"the first bullet: {p.Now}"); yield return W(0.12f); Picture("2_cracks");
            if (!p.Safety) { yield return W(0.6f); T.Expect(p.Now == GlassPane.State.Cracked, "window glass holds with one hole"); for (var i = 0; i < 4 && p.IsAlive; i++) { Bullet(eye, hit + Random.insideUnitSphere * 0.12f); yield return W(0.08f); } }
            yield return T.Until(() => !p.IsAlive || p.PiecesFall, 2, "it comes down"); yield return W(0.12f); Picture("3_falls"); yield return W(0.16f); Picture("4_falls"); yield return W(0.25f); Picture("5_lands"); T.Expect(Free(p, s), "nothing left for bullets"); T.Expect(BotSenses.Clear(eye, p.Centre - p.Normal * (s * 0.3f)), "and none for eyes"); yield return W(1.6f); Picture("6_lies"); T.Expect(!p.IsAlive, "it is broken"); T.Log($"{GlassService.PiecesMade - made} pieces from a pane of {p.Width:0.00} x {p.Height:0.00} m"); Rests(p); Aim(p, eye, 0.1f, 0.6f, 40); yield return null; Picture("7_frame"); if (Hit(p.Centre + p.Normal * (s * 0.4f), Vector3.down, 9f, out var g)) { Eye(g.point + p.Normal * (s * 1.1f) + Vector3.up * 0.5f, g.point, 50); yield return null; Picture("8_ground"); }
        }
        /// <summary>Do the pieces lie on something? Neither in the ground nor in the air.</summary>
        void Rests(GlassPane p)
        {
            int n = 0, deep = 0, high = 0; var where = ""; GlassService.Resting(at => { if ((new Vector2(at.x, at.z) - new Vector2(p.Centre.x, p.Centre.z)).magnitude > 6f) return; n++; if (!Physics.Raycast(at + Vector3.up * 0.25f, Vector3.down, out var h, 6f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) deep++; else if (h.distance > 0.34f) { if (high++ < 4) { var d = at - p.Centre; where += $" ({Vector3.Dot(d, Vector3.Cross(Vector3.up, p.Normal)):0.00} along, {Vector3.Dot(d, p.Normal):0.00} out, {d.y:0.00} up, {h.distance - 0.25f:0.00} over {h.collider.name})"; } } else if (h.distance < 0.2f) deep++; });
            T.Log($"at rest: {n}, more than 5 cm inside something {deep}, more than 9 cm in the air {high}{where}"); T.Expect(n > 20 && deep + high < n * 0.12f, "the pieces lie on the ground");
        }
        IEnumerator Spread()
        {
            var p = Some(3f, out var eye); if (!p) yield break; Aim(p, eye); yield return W(0.3f); var before = GC.GetTotalMemory(false); var w = WeaponCatalog.Get("spx"); for (var i = 0; i < w.pellets; i++) Ballistics.Fire(new Shot { Shooter = Me, Weapon = w, Origin = eye, Direction = Ballistics.Spread((p.Centre - eye).normalized, 2.2f), VisualOrigin = eye, DamageMul = 1, ShotId = 77 }); yield return W(0.2f); Picture("s1_shotgun"); yield return W(0.5f); T.Expect(!p.IsAlive || p.PiecesFall, "one load of shot brings it down");
        }
        /// <summary>Stand-ins for the pad and its motor, to hear what would be felt.</summary>
        sealed class Pad : ITrackpad { public bool Available => true; public bool Active => true; public TrackpadScheme Scheme => TrackpadScheme.TwoFinger; public Vector2 ConsumeLook(in LookContext c) => Vector2.zero; public bool AimHeld => false; public bool FireHeld => false; public bool FirePressed => false; public bool ZoomToggled => false; public void Haptic(HapticKind k) { } }
        sealed class Motor : IHaptics { public readonly List<(HapticKind kind, float at)> Felt = new(); public bool Available => true; public void Play(HapticKind k, float s = 1f, WeaponDef g = null) => Felt.Add((k, Time.time)); public void Shake(RumbleLane l, float a, float b) { } public void Hold(RumbleLane l, float a) { } public float SincePulse => 1f; public void StopAll() { } }
        IEnumerator Tick()
        {
            var p = Some(3f, out var eye); if (!p) yield break; var oldPad = Trackpad.Current; var oldMotor = Haptics.Current; var motor = new Motor(); Trackpad.Current = new Pad(); Haptics.Current = motor; var t0 = Time.time; var friend = BotOf(); int Ticks() => motor.Felt.Count(f => f.kind == HapticKind.Tick);
            if (friend) { var w = WeaponCatalog.Get("carbine"); var q = Some(3f, out var from, x => x != p); for (var i = 0; q && i < 5 && q.IsAlive && !q.PiecesFall; i++) { Ballistics.Fire(new Shot { Shooter = friend, Weapon = w, Origin = from, Direction = (q.Centre - from).normalized, VisualOrigin = from, DamageMul = 1, ShotId = Ballistics.NextShotId() }); yield return W(0.1f); } yield return W(0.3f); T.Expect(Ticks() == 0, "nothing is felt when somebody else breaks a pane"); }
            var broke = 0f; for (var i = 0; i < 5 && p.IsAlive && !p.PiecesFall && p.Now != GlassPane.State.Crazed; i++) { Bullet(eye, p.Centre + Random.insideUnitSphere * 0.05f); broke = Time.time; yield return W(0.12f); } yield return W(0.4f); Trackpad.Current = oldPad; Haptics.Current = oldMotor; T.Expect(Ticks() == 1, $"one tick in the pad when the player's own shot breaks it, {(Ticks() > 0 ? motor.Felt.First(f => f.kind == HapticKind.Tick).at - broke : 0) * 1000:0} ms after the shot");
        }
        BotActor BotOf() => ZombiesMode.Current ? null : BotWorld.Instance.Bots.FirstOrDefault(b => !b.IsHostileTo(Me));
        IEnumerator Blast()
        {
            var p = Some(4f, out var eye); if (!p) yield break; var g = Ground(p.Centre + p.Normal * (Mathf.Sign(Vector3.Dot(eye - p.Centre, p.Normal)) * 2.6f)); Aim(p, eye, 0.6f, 0.4f, 65); yield return W(0.4f); var whole = Panes.Count(x => x.Now == GlassPane.State.Whole); T.ResetFrameStats(); Ballistics.Explode(g + Vector3.up * 0.2f, 6f, 0, null, null); yield return W(0.15f); Picture("g1_blast"); yield return W(0.25f); Picture("g2_blast"); yield return W(1.5f);
            var gone = Panes.Count(x => !x.IsAlive); T.Log($"a frag at {Vector3.Distance(g, p.Centre):0.0} m: {whole - Panes.Count(x => x.Now == GlassPane.State.Whole)} panes hit, {gone} gone by now, {GlassService.PiecesAlive} pieces about"); T.Expect(!p.IsAlive, "a blast brings the pane down"); Picture("g3_after");
        }
        IEnumerator Knife()
        {
            GlassPane p = null; var tried = new HashSet<GlassPane>();
            while (!p && tried.Count < 8) { var q = Some(0.9f, out var eye, x => !tried.Contains(x) && Mathf.Abs(x.Normal.y) < 0.3f && x.Centre.y < 4f && (Hit(x.Centre + x.Normal * 0.9f, Vector3.down, 2.1f, out _) || Hit(x.Centre - x.Normal * 0.9f, Vector3.down, 2.1f, out _))); if (!q) break; tried.Add(q); yield return Stand(Ground(eye), q.Centre, 0.5f); if (Vector3.Distance(Me.EyePosition, q.Centre) < 1.3f) p = q; }   // what stands before a window may keep a body away from it
            if (!p) { T.Log($"no pane within reach of a knife here, {tried.Count} tried"); yield break; } Look(p.Centre); yield return null; var n = Panes.Count(x => x.IsAlive); Hands.Melee = true; yield return W(0.06f); Hands.Melee = false; yield return W(0.35f); if (Pictures) T.Shot($"{_map}_k_knife", null, 1400, 905); yield return W(0.6f); T.Expect(Panes.Count(x => x.IsAlive) < n, $"the knife breaks a pane {Vector3.Distance(Me.EyePosition, p.Centre):0.0} m from the eye");
        }
        IEnumerator Thrown()
        {
            var p = Some(4f, out var eye); if (!p) yield break; var n = Panes.Count(x => x.IsAlive); if (!Throwables.Current.Solve(eye, p.Centre, false, out var v)) v = (p.Centre - eye).normalized * 14f + Vector3.up * 1.2f; Throwables.Current.Throw(Me, LethalType.Frag, eye, v, 3f); yield return W(0.9f); T.Expect(Panes.Count(x => x.IsAlive && !x.PiecesFall) < n, $"a grenade at {v.magnitude:0} m/s goes through a window"); yield return W(3f);
        }

        /// <summary>The skylights of the shed, shot at from its floor.</summary>
        IEnumerator Roof()
        {
            var up = Panes.Where(p => p.Now == GlassPane.State.Whole && p.Normal.y > 0.5f).ToList(); var open = new List<GlassPane>(); var why = "";
            foreach (var p in up) { var from = new Vector3(p.Centre.x, 1.6f, p.Centre.z - 0.6f); if (Physics.Raycast(from, (p.Centre - from).normalized, out var h, 20f, Layers.BulletMask, QueryTriggerInteraction.Ignore) && h.collider.gameObject == p.gameObject) open.Add(p); else if (h.collider) why = h.collider.name; }
            T.Log($"{open.Count} of {up.Count} skylight panes can be hit from the floor, the last of the others is behind {why}"); if (open.Count == 0) yield break; var one = open[open.Count / 2]; var eye = new Vector3(one.Centre.x + 1.4f, 1.65f, one.Centre.z - 1.6f); Eye(eye, one.Centre, 45); yield return W(0.3f); for (var i = 0; i < 4; i++) { Bullet(eye, one.Centre + Random.insideUnitSphere * 0.1f); yield return W(0.1f); } yield return W(0.45f); Picture("r1_roof"); Eye(eye, new Vector3(one.Centre.x, 0.6f, one.Centre.z), 60); yield return W(1.5f); Picture("r2_floor"); T.Expect(!one.IsAlive, "a skylight comes down");
        }

        /// <summary>A pane of window glass, as tall as a door, that people may go through.</summary>
        static GameObject Sheet(Vector3 at, Vector3 ahead, Material m, float wide = 1.6f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = "TestPane"; g.transform.SetPositionAndRotation(at + Vector3.up * 1.15f, Quaternion.LookRotation(ahead)); g.transform.localScale = new Vector3(wide, 2.3f, 0.008f); g.GetComponent<MeshRenderer>().sharedMaterial = m; g.AddComponent<BoxCollider>(); g.AddComponent<SurfaceTag>().type = SurfaceType.Glass; var h = g.AddComponent<GlassHint>(); h.passable = true; h.kind = GlassHint.Kind.Window; return g;
        }
        /// <summary>No map has a pane one may jump through yet. So one is hung up here, in the open, and marked for it.</summary>
        IEnumerator Jump()
        {
            if (!Room(out var start, out var yaw)) { T.Fail("no room to run"); yield break; } Stage(start.x, start.y, start.z, yaw); var like = Panes[0]; var at = G(3f); var g = Sheet(at, Ahead, like.Material);
            yield return null; GlassService.Hang(g); var p = Panes.FirstOrDefault(x => x.Passable); if (!p) { T.Fail("the pane for jumping is not found"); yield break; } yield return Stand(G(-2.5f), G(6, 0, 1.5f), 0.4f); if (Pictures) T.Shot($"{_map}_j0_before", null, 1400, 905); var from = Me.transform.position; Hands.Move = new Vector2(0, 1); Hands.Sprint = true; var slowest = 99f; var t0 = Time.time; var shot = false;
            while (Time.time < t0 + 2.2f) { var d = Vector3.Dot(Me.transform.position - at, Ahead); if (d > -1.4f && !shot) { Hands.Jump = true; shot = true; } else Hands.Jump = false; if (d is > -1f and < 1f) slowest = Mathf.Min(slowest, new Vector2(Me.Velocity.x, Me.Velocity.z).magnitude); if (d > 1.2f) break; yield return null; } if (Pictures) T.Shot($"{_map}_j1_through", null, 1400, 905); Hands.Rest(); T.Expect(!p.IsAlive || p.PiecesFall, "a body breaks it"); T.Expect(Vector3.Dot(Me.transform.position - at, Ahead) > 0.8f, $"and goes through, never slower than {slowest:0.0} m/s"); yield return W(0.5f); Eye(G(6.5f, 1.5f, 1.6f), at + Vector3.up * 0.8f, 55); yield return null; Picture("j2_after"); Object.Destroy(g);
        }

        string _roomOf; Vector3 _room; float _way;
        /// <summary>Ten metres of level ground with nothing in the way, near where the player is. Once found, it stays the place of this map.</summary>
        bool Room(out Vector3 start, out float yaw)
        {
            if (_roomOf == _map) { start = _room; yaw = _way; return true; }
            for (var k = 0; k < 7200; k++) { var p = Me.transform.position + Quaternion.Euler(0, k / 8 * 137.5f, 0) * Vector3.forward * (1f + k / 8 * 0.04f); yaw = k * 45f; var way = Quaternion.Euler(0, yaw, 0) * Vector3.forward; if (!Hit(p + Vector3.up * 1.2f, Vector3.down, 2.5f, out var g) || Physics.CapsuleCast(g.point - way * 3f + Vector3.up * 0.7f, g.point - way * 3f + Vector3.up * 1.8f, 0.55f, way, 11f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) continue; var flat = true; for (var s = -3f; s < 8f && flat; s += 0.7f) flat = Hit(g.point + way * s + Vector3.up, Vector3.down, 1.6f, out var h) && Mathf.Abs(h.point.y - g.point.y) < 0.12f; if (!flat) continue; start = _room = g.point; _way = yaw; _roomOf = _map; return true; }
            start = default; yaw = 0; return false;
        }

        /// <summary>The player stands behind clean glass in full view of a bot that is wide awake. It has to see them, shoot, and hit them through the glass.</summary>
        IEnumerator BotThrough()
        {
            var p = Some(5f, out var eye, x => x.Clear); if (!p) { T.Fail("no clean pane"); yield break; } var s = Mathf.Sign(Vector3.Dot(eye - p.Centre, p.Normal)); GlassPane other = null; var stand = Vector3.zero; var foe = Vector3.zero;
            // Two places with only glass between them.
            foreach (var x in Panes.Where(x => x.Now == GlassPane.State.Whole && x.Clear && x.Height > 1f)) { for (var k = 0; k < 40 && !other; k++) { var side = k % 2 == 0 ? 1f : -1f; var a = x.Centre + x.Normal * (side * 1.4f); var way = Quaternion.Euler(0, (k / 2 - 10) * 4f, 0) * -x.Normal * side; if (!Hit(a, Vector3.down, 2.2f, out var ga) || Hit(a, -way, 0.5f, out _)) continue; for (var far = 8f; far < 34f; far += 2f) { var b = x.Centre + way * far; if (!Hit(b, Vector3.down, 12f, out var gb) || gb.normal.y < 0.9f) continue; var head = gb.point + Vector3.up * 1.55f; var chest = ga.point + Vector3.up * 1.5f; if (!BotSenses.Clear(head, chest) || !Physics.Linecast(head, chest, out var h, Layers.SightMask) || !h.collider.TryGetComponent<GlassPane>(out var first)) continue; other = first; stand = ga.point; foe = gb.point; break; } } if (other) break; }
            if (!other)
            {
                if (!Room(out var start, out var yaw)) { T.Fail("no room for the bot"); yield break; } Stage(start.x, start.y, start.z, yaw); var g = Sheet(G(1.3f), Ahead, p.Material, 3.4f); yield return null; GlassService.Hang(g); other = Panes[Panes.Count - 1]; stand = G(0); foe = G(8); T.Log("no two places on this map with only glass between them: one pane is hung up");
            }
            yield return Stand(stand, foe + Vector3.up * 1.5f, 0.3f); var b1 = Soldier(0, foe, stand, "ak"); b1.Invulnerable = true; Me.Invulnerable = false; Me.ResetHealth(100000); var health = Me.Health; Me.View.SetAim(Me.View.AimYaw, 0); T.Log($"player {stand}, bot {foe}, {Vector3.Distance(stand, foe):0.0} m, glass at {other.Centre}"); b1.Frozen = false; var t0 = Time.time; float hurt = 0, broke = 0; var pictured = false;
            while (Time.time < t0 + 12f && (hurt == 0 || broke == 0 || !pictured)) { if (hurt == 0 && Me.Health < health) hurt = Time.time - t0; if (broke == 0 && other.Now != GlassPane.State.Whole) broke = Time.time - t0; if (broke > 0 && !pictured && Time.time > t0 + broke + 0.25f) { pictured = true; if (Pictures) T.Shot($"{_map}_b_bot", null, 1400, 905); } yield return null; }
            T.Expect(broke > 0, $"the bot shoots at somebody behind glass: pane hit after {broke:0.0} s"); T.Expect(hurt > 0, $"and hurts them: after {hurt:0.0} s"); Me.Invulnerable = true; Away(b1); yield return W(1f);
        }
    }
}
