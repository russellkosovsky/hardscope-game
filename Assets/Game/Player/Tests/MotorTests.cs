using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The motor against the numbers in DESIGN.md, at every frame rate we care about.</summary>
    public class MotorTests
    {
        static readonly int[] Rates = { 30, 60, 120, 240 };
        MovementTuning _t; PlayerMotor _m; MoveInput _i;

        [SetUp] public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Box(new Vector3(0, -0.5f, 0), new Vector3(400, 1, 400));
            _t = ScriptableObject.CreateInstance<MovementTuning>();
            _m = new PlayerMotor(_t, new GameObject("Body") { layer = Layers.Player }.AddComponent<CapsuleCollider>());
            Place(Vector3.zero);
        }

        static GameObject Box(Vector3 centre, Vector3 size, Quaternion? turn = null)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.SetPositionAndRotation(centre, turn ?? Quaternion.identity); g.transform.localScale = size; Physics.SyncTransforms(); return g;
        }
        static GameObject Wall(float z, float height, float depth) => Box(new Vector3(0, height / 2, z + depth / 2), new Vector3(20, height, depth));

        void Place(Vector3 p) { _m.Teleport(p); _i = new MoveInput { Speed = 1, SprintSpeed = 1, Aim = 1, ToggleCrouch = true }; }

        /// <summary>Runs for a time; presses last one frame. Stops early when until says so. Returns the seconds that passed.</summary>
        float Run(int fps, float seconds, Func<bool> until = null, Action each = null)
        {
            var dt = 1f / fps; var frames = Mathf.RoundToInt(seconds * fps);
            for (var f = 1; f <= frames; f++)
            {
                _m.Tick(_i, dt); _i.JumpDown = _i.CrouchDown = _i.ProneDown = _i.SprintDown = false; each?.Invoke();
                if (until != null && until()) return f * dt;
            }
            return seconds;
        }

        void Sprint(int fps, float seconds = 0.5f) { _i.Move = Vector2.up; _i.SprintHeld = true; Run(fps, seconds); }

        [Test] public void Speeds([ValueSource(nameof(Rates))] int fps)
        {
            foreach (var (move, speed) in new[] { (Vector2.up, 5.3f), (Vector2.right, 4.9f), (Vector2.down, 4.6f) })
            {
                Place(Vector3.zero); _i.Move = move;
                var t = Run(fps, 0.5f, () => _m.Speed > speed * 0.999f); Assert.LessOrEqual(t, 0.09f + 1.01f / fps, "time to full speed"); Assert.AreEqual(speed, _m.Speed, 0.02f);
                _i.Move = Vector2.zero; t = Run(fps, 0.5f, () => _m.Speed < 0.001f); Assert.LessOrEqual(t, 0.07f + 1.01f / fps, "time to stop");
            }
            Place(Vector3.zero); Sprint(fps); Assert.AreEqual(7.4f, _m.Speed, 0.02f);
        }

        [Test] public void ReversalIsAsQuickAsAStart([ValueSource(nameof(Rates))] int fps)
        {
            _i.Move = Vector2.right; Run(fps, 0.5f); _i.Move = Vector2.left;
            Assert.LessOrEqual(Run(fps, 0.5f, () => _m.Velocity.x < -4.85f), 0.125f + 1f / fps);
        }

        [Test] public void DistanceMatchesAcrossRates()
        {
            var d = new List<float>(); foreach (var fps in Rates) { Place(Vector3.zero); _i.Move = Vector2.up; Run(fps, 1f); _i.Move = Vector2.zero; Run(fps, 0.5f); d.Add(_m.Position.z); }
            Spread(d, 0.01f, "one second of running, then stopping");
        }

        [Test] public void JumpHeightAndLengthMatchAcrossRates()
        {
            var length = new List<float>();
            foreach (var fps in Rates)
            {
                Place(Vector3.zero); Sprint(fps); var from = _m.Position.z; var top = 0f; _i.JumpDown = true;
                Run(fps, 2f, () => _m.Grounded, () => top = Mathf.Max(top, _m.Position.y)); length.Add(_m.Position.z - from); Assert.AreEqual(1.05f, top, 0.012f, $"apex at {fps}");
            }
            Spread(length, 0.06f, "jump length");
        }

        [Test] public void SlideMatchesDesignAcrossRates()
        {
            var length = new List<float>();
            foreach (var fps in Rates)
            {
                Place(Vector3.zero); Sprint(fps); var from = _m.Position.z; var top = 0f; var last = 0f; var end = 0f; void Ended() => end = _m.Position.z; _m.SlideEnded += Ended; _i.CrouchDown = true; _i.CrouchHeld = true;
                var t = Run(fps, 2f, () => !_m.Sliding, () => { if (_m.Sliding) { top = Mathf.Max(top, _m.Speed); last = _m.Speed; } });
                _m.SlideEnded -= Ended; length.Add(end - from); Assert.AreEqual(10f, top, 0.45f); Assert.AreEqual(4.5f, last, 0.6f); Assert.AreEqual(0.7f, t, 1.01f / fps); Assert.AreEqual(Stance.Crouch, _m.Stance, "still holding crouch");
            }
            Spread(length, 0.06f, "slide length"); Debug.Log($"[HS] slide {length[2]:0.00} m");
        }

        [Test] public void SlideJumpKeepsMomentumUnderTheCap([ValueSource(nameof(Rates))] int fps)
        {
            Sprint(fps); _i.CrouchDown = true; Run(fps, 0.1f); _i.JumpDown = true; Run(fps, 0.1f);
            Assert.IsFalse(_m.Sliding); Assert.IsFalse(_m.Grounded); Assert.That(_m.Speed, Is.InRange(9f, 9.5f)); Assert.AreEqual(Stance.Stand, _m.Stance);
        }

        [Test] public void SecondSlideIsSlowUntilTheCooldown()
        {
            Sprint(120); _i.CrouchDown = true; Run(120, 0.75f); Run(120, 0.2f); _i.CrouchDown = true; var top = 0f; Run(120, 0.2f, null, () => top = Mathf.Max(top, _m.Speed)); Assert.Less(top, 7.6f);
            Place(Vector3.zero); Sprint(120); _i.CrouchDown = true; Run(120, 0.75f); Run(120, 0.4f); _i.CrouchDown = true; top = 0f; Run(120, 0.2f, null, () => top = Mathf.Max(top, _m.Speed)); Assert.Greater(top, 9.8f);
        }

        [Test] public void CrouchAgainCancelsTheSlide()
        {
            Sprint(120); _i.CrouchDown = true; Run(120, 0.2f); Assert.IsTrue(_m.Sliding); _i.CrouchDown = true; Run(120, 0.02f); Assert.IsFalse(_m.Sliding); Assert.AreEqual(Stance.Stand, _m.Stance);
        }

        [Test] public void CrouchInTheAirSlidesOnLanding()
        {
            Sprint(120); _i.JumpDown = true; Run(120, 0.3f); _i.CrouchDown = true; Run(120, 0.6f, () => _m.Grounded); Assert.IsTrue(_m.Sliding);
        }

        [Test] public void CoyoteAndBuffer([ValueSource(nameof(Rates))] int fps)
        {
            Box(new Vector3(0, 1.5f, -5), new Vector3(4, 3, 10));
            foreach (var (late, jumps) in new[] { (0.034f, true), (0.2f, false) })
            {
                Place(new Vector3(0, 3, -2)); _i.Move = Vector2.up; Run(fps, 2f, () => !_m.Grounded); Run(fps, late); _i.JumpDown = true; Run(fps, 0.05f); Assert.AreEqual(jumps, _m.Velocity.y > 2f, $"jump {late} s after the edge");
            }
            Place(new Vector3(0, 0, 20)); _i.JumpDown = true; Run(fps, 0.034f); Run(fps, 1f, () => _m.Velocity.y < 0f && _m.Position.y < 0.5f); _i.JumpDown = true; Run(fps, 0.14f); Assert.Greater(_m.Velocity.y, 2f, "buffered jump");
        }

        [Test] public void AirSteeringNeverAddsSpeed()
        {
            Sprint(120); _i.CrouchDown = true; Run(120, 0.1f); _i.JumpDown = true; Run(120, 0.05f); var cap = _m.Speed; var k = 0;
            Run(120, 0.5f, null, () => { _i.Yaw += 1.5f; _i.Move = new Vector2(k++ % 2, 1); Assert.LessOrEqual(_m.Speed, cap + 0.01f); });
            Assert.Greater(Mathf.Abs(_m.Velocity.x), 3f, "it did turn");
        }

        [Test] public void TacticalSprintRunsOutAndRecharges()
        {
            _i.Move = Vector2.up; _i.SprintHeld = true; _i.SprintDown = true; Run(120, 0.1f); _i.SprintDown = true; Run(120, 0.3f); Assert.AreEqual(8.8f, _m.Speed, 0.05f);
            var t = Run(120, 4f, () => !_m.TacSprinting); Assert.AreEqual(2.2f, t, 0.12f); Run(120, 0.5f); Assert.AreEqual(7.4f, _m.Speed, 0.05f); Run(120, 3.6f); Assert.AreEqual(1f, _m.TacLeft, 0.02f);
        }

        [Test] public void StairsDoNotSlowTheRun([ValueSource(nameof(Rates))] int fps)
        {
            for (var s = 0; s < 12; s++) Box(new Vector3(0, (s + 1) * 0.1f, 5 + s * 0.3f + 5), new Vector3(4, (s + 1) * 0.2f, 10));
            _i.Move = Vector2.up; Run(fps, 0.5f); var from = _m.Position.z; var airborne = 0; Run(fps, 1.4f, null, () => airborne += _m.Grounded ? 0 : 1);
            Assert.AreEqual(5.3f * 1.4f, _m.Position.z - from, 0.05f); Assert.AreEqual(2.4f, _m.Position.y, 0.02f); Assert.AreEqual(0, airborne);
            _i.Yaw = 180; Run(fps, 2f, null, () => airborne += _m.Grounded ? 0 : 1); Assert.AreEqual(0f, _m.Position.y, 0.02f); Assert.AreEqual(0, airborne, "stays on the stairs going down");
        }

        [Test] public void RampsDoNotHop([ValueSource(nameof(Rates))] int fps)
        {
            Box(new Vector3(0, 0, 10), new Vector3(6, 4, 4), Quaternion.Euler(45, 0, 0)); Sprint(fps, 0.8f); var airborne = 0; var high = 0f;
            Run(fps, 1.2f, null, () => { airborne += _m.Grounded ? 0 : 1; high = Mathf.Max(high, _m.Position.y); });
            Assert.Greater(high, 2.5f); Assert.Greater(_m.Position.z, 13.5f); Assert.LessOrEqual(airborne * 1f / fps, 0.12f, "seconds in the air");
        }

        [Test] public void SteepSlopeIsAWall()
        {
            Box(new Vector3(0, 0, 10), new Vector3(20, 12, 6), Quaternion.Euler(-25, 0, 0)); _i.Move = Vector2.up; Run(120, 3f); Assert.Less(_m.Position.y, 0.05f); Assert.IsTrue(_m.Grounded);
            _i.Move = new Vector2(1, 1).normalized; Run(120, 0.5f); Assert.Greater(_m.Velocity.x, 3f, "slides along it");
        }

        [Test] public void WallsAndCornersDoNotCatch([ValueSource(nameof(Rates))] int fps)
        {
            Wall(3, 3, 1); _i.Yaw = 45; _i.Move = Vector2.up; Run(fps, 1.5f); Assert.Greater(_m.Velocity.x, 3.5f); Assert.AreEqual(2.69f, _m.Position.z, 0.03f);
            Place(new Vector3(0, 0, -20)); Box(new Vector3(1.29f, 1, -15), new Vector3(2, 2, 2)); _i.Move = Vector2.up; Run(fps, 1.5f); Assert.Greater(_m.Position.z, -13f, "grazing a corner");
            Place(new Vector3(0, 0, -40)); Box(new Vector3(0, 1, -36), new Vector3(8, 2, 1)); Box(new Vector3(2, 1, -40), new Vector3(1, 2, 8)); _i.Yaw = 45; _i.Move = Vector2.up; Run(fps, 1.5f); var p = _m.Position; Run(fps, 1f); Assert.Less((p - _m.Position).magnitude, 0.01f, "rests in an inner corner");
        }

        [Test] public void Mantles([Values(0.5f, 0.9f, 1.3f, 1.7f, 1.88f)] float height, [ValueSource(nameof(Rates))] int fps)
        {
            Wall(3, height, 4); Place(new Vector3(0, 0, 2.4f)); _i.Move = Vector2.up; _i.JumpDown = true;
            var t = Run(fps, 1.5f, () => _m.Grounded && _m.Position.y > height - 0.05f); Assert.AreEqual(height, _m.Position.y, 0.03f); Assert.LessOrEqual(t, 0.55f + 1.5f / fps); Run(fps, 0.2f); Assert.AreEqual(Stance.Stand, _m.Stance); Assert.Greater(_m.Speed, 3f);
        }

        /// <summary>A lorry under canvas: the bed is low enough to climb, but cloth stands flush with its edge, and behind it is a box without a door. On 23 December that kept a player for the rest of the match.</summary>
        [Test] public void NobodyClimbsThroughAThinWall([Values(0.9f, 1.3f, 1.6f)] float bed, [Values(0.02f, 0.05f, 0.12f)] float skin, [Values(30, 120)] int fps)
        {
            Wall(3, bed, 4); Box(new Vector3(0, bed + 0.8f, 3 + skin / 2), new Vector3(20, 1.6f, skin));
            foreach (var (from, yaw) in new[] { (2.6f, 0f), (1.5f, 0f), (-1f, 0f), (2.2f, 40f), (1.8f, -30f) }) for (var n = 0; n < 5; n++) { if (n == 0) { Place(new Vector3(0, 0, from)); _i.Yaw = yaw; _i.Move = Vector2.up; _i.SprintHeld = from < 0; _i.JumpHeld = true; } _i.JumpDown = true; Run(fps, 0.45f); Assert.Less(_m.Position.z, 3f, $"through the cloth from {from} m at {yaw} degrees, now at {_m.Position}"); }
        }

        /// <summary>The same ledge with an opening above it, a window without glass, stays a way in: straight, at an angle, and close to its side.</summary>
        [Test] public void ClimbsThroughAWindow([Values(0.8f, 1.1f, 1.4f)] float sill, [Values(0.1f, 0.3f)] float depth, [Values(30, 120)] int fps)
        {
            Wall(3, sill, depth); Box(new Vector3(0, sill + 1.3f + 0.5f, 3 + depth / 2), new Vector3(20, 1f, depth)); foreach (var s in new[] { -1, 1 }) Box(new Vector3(s * 5.7f, sill + 0.65f, 3 + depth / 2), new Vector3(10, 1.3f, depth)); // 1.4 m wide, 1.3 m high
            foreach (var (x, yaw) in new[] { (0f, 0f), (0.3f, 0f), (-0.3f, 0f), (0f, 25f), (-0.2f, -20f) }) { Place(new Vector3(x - Mathf.Sin(yaw * Mathf.Deg2Rad) * 0.55f, 0, 2.45f)); _i.Yaw = yaw; _i.Move = Vector2.up; _i.JumpDown = _i.JumpHeld = true; Run(fps, 1.5f, () => _m.Position.z > 3 + depth); Assert.Greater(_m.Position.z, 3 + depth, $"not through the window from x {x} at {yaw} degrees, stopped at {_m.Position}"); }
        }

        [Test] public void TooHighStaysAWall()
        {
            Wall(3, 2.2f, 4); Place(new Vector3(0, 0, 2)); _i.Move = Vector2.up; _i.JumpHeld = true; for (var n = 0; n < 8; n++) { _i.JumpDown = true; Run(120, 0.4f); Assert.Less(_m.Position.y, 1.3f); }
        }

        [Test] public void VaultsLowCoverWithoutStopping([ValueSource(nameof(Rates))] int fps)
        {
            Wall(6, 1f, 0.3f); Sprint(fps, 0.01f); Run(fps, 2f, () => _m.Position.z > 4.7f); _i.JumpDown = true; var slowest = 99f; Run(fps, 0.8f, null, () => slowest = Mathf.Min(slowest, _m.Speed));
            Assert.Greater(_m.Position.z, 8f); Assert.AreEqual(0f, _m.Position.y, 0.02f); Assert.Greater(slowest, 4.5f);
        }

        [Test] public void SlidesUnderABarAndWaitsForHeadroom()
        {
            Box(new Vector3(0, 1.65f, 8), new Vector3(8, 0.9f, 0.3f)); Sprint(120, 0.6f); _i.CrouchDown = true; Run(120, 1.2f); Assert.Greater(_m.Position.z, 9f);
            Place(new Vector3(0, 0, 20)); Box(new Vector3(0, 1.7f, 32), new Vector3(8, 1, 14)); Sprint(120, 0.55f); _i.CrouchDown = true; Run(120, 0.9f); Assert.AreEqual(Stance.Crouch, _m.Stance, "no room to stand"); Run(120, 6f); Assert.AreEqual(Stance.Stand, _m.Stance, "stands once clear");
        }

        [Test] public void DownedCrawls()
        {
            _i.Downed = true; _i.Move = Vector2.up; _i.SprintHeld = true; _i.JumpDown = true; Run(60, 0.5f); Assert.AreEqual(Stance.Prone, _m.Stance); Assert.AreEqual(0.8f, _m.Speed, 0.01f); Assert.IsTrue(_m.Grounded);
        }

        [Test] public void StandsUpAfterBeingDowned()
        {
            _i.Downed = true; Run(60, 0.5f); Assert.AreEqual(Stance.Prone, _m.Stance); _i.Downed = false; _m.StandUp(); Run(60, 0.1f); Assert.AreEqual(Stance.Stand, _m.Stance);
            var roof = Box(new Vector3(0, 1.4f, 0), new Vector3(3, 1f, 3)); _i.Downed = true; Run(60, 0.2f); _i.Downed = false; _m.StandUp(); Run(60, 0.3f); Assert.AreNotEqual(Stance.Stand, _m.Stance, "no headroom yet"); UnityEngine.Object.DestroyImmediate(roof); Physics.SyncTransforms(); Run(60, 0.1f); Assert.AreEqual(Stance.Stand, _m.Stance, "up as soon as there is");
        }

        /// <summary>A knife lunge covers its distance and then hands back the speed that was there before it, on the ground and in the air.</summary>
        [Test] public void LungeLeavesNoSpeedBehind([ValueSource(nameof(Rates))] int fps, [Values(false, true)] bool air)
        {
            _i.Move = Vector2.up; Run(fps, 0.4f); if (air) { _i.JumpDown = true; Run(fps, 0.1f); } var from = _m.Position.z; _m.Lunge(Vector3.forward * 14f, 0.12f); Run(fps, 0.12f); Assert.AreEqual(14f * 0.12f, _m.Position.z - from, 14f / fps + 0.05f, "distance of the lunge");
            Run(fps, 0.05f); Assert.LessOrEqual(_m.Speed, 5.35f, "speed after it"); if (air) Assert.IsFalse(_m.Grounded);
        }

        /// <summary>Two minutes of a monkey on the keyboard in a cluttered yard: never through the floor, never inside anything, never stuck for good.</summary>
        [Test] public void Soak([Values(1, 2, 3)] int seed)
        {
            var r = new System.Random(seed); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            for (var k = 0; k < 90; k++) Box(new Vector3(R(-18, 18), R(0, 1), R(-18, 18)), new Vector3(R(0.3f, 4), R(0.3f, 4), R(0.3f, 4)), Quaternion.Euler(k % 3 == 0 ? R(-40, 40) : 0, R(0, 360), 0));
            foreach (var x in new[] { -20f, 20f }) { Box(new Vector3(x, 4, 0), new Vector3(1, 8, 41)); Box(new Vector3(0, 4, x), new Vector3(41, 8, 1)); }
            Place(new Vector3(0, 6, 0)); var touching = new Collider[8]; var inside = 0; var travelled = 0f; var last = _m.Position;
            for (var f = 0; f < 9000; f++)
            {
                if (f % 20 == 0) { _i.Move = Vector2.ClampMagnitude(new Vector2(R(-1, 1), R(-0.4f, 1.2f)), 1); _i.SprintHeld = r.Next(2) == 0; _i.JumpHeld = r.Next(2) == 0; _i.Yaw += R(-60, 60); }
                _i.JumpDown = r.Next(25) == 0; _i.CrouchDown = r.Next(40) == 0; _i.ProneDown = r.Next(200) == 0; _i.SprintDown = r.Next(50) == 0;
                var was = $"{_m.Position} v {_m.Velocity} ground {_m.Grounded} {_m.Stance} slide {_m.Sliding} mantle {_m.Mantling}"; _m.Tick(_i, 1f / Rates[r.Next(4)]); var p = _m.Position; travelled += (p - last).magnitude; last = p;
                Assert.Greater(p.y, -0.05f, $"fell through the floor at frame {f}: was {was}, now {p.ToString("F4")} v {_m.Velocity} ground {_m.Grounded} {_m.Stance} mantle {_m.Mantling} on {(_m.Ground ? _m.Ground.transform.position.ToString() : "-")} n {_m.GroundNormal}"); Assert.Less(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)), 20f, "left the yard"); Assert.IsFalse(float.IsNaN(p.x + p.y + p.z));
                if (!_m.Mantling && Physics.OverlapSphereNonAlloc(p + Vector3.up * (_m.Height - 0.25f), 0.12f, touching, Layers.MoveMask) > 0) inside++;
            }
            Debug.Log($"[HS] soak {seed}: {travelled:0} m, head inside something on {inside} of 9000 frames"); Assert.Less(inside, 45); Assert.Greater(travelled, 120f);
        }

        static void Spread(List<float> v, float tolerance, string what)
        {
            var lo = Mathf.Min(v.ToArray()); var hi = Mathf.Max(v.ToArray()); Assert.LessOrEqual(hi - lo, tolerance, $"{what}: {string.Join(", ", v)}");
        }
    }
}
