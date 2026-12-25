using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One actor's way over a made-up link, frame by frame, without the engine.</summary>
    public class PoseTests
    {
        /// <summary>Somebody who strafes, turns and stops: speeds and changes of direction as the player has them.</summary>
        static NetActor.Pose Truth(double t)
        {
            var x = (float)t; Vector3 At(float s) => new(8f * Mathf.Sin(s * 0.62f) + 0.8f * Mathf.Sin(s * 3f), 0f, 7f * Mathf.Cos(s * 0.5f)); var v = (At(x + 0.001f) - At(x - 0.001f)) / 0.002f;
            return new NetActor.Pose { At = At(x), Velocity = v, Aim = PoseBuffer.Way(170f + 60f * Mathf.Sin(x * 1.3f), 10f * Mathf.Sin(x)), Eye = 1.62f, Grounded = true };
        }

        sealed class Run
        {
            public double Fps = 60, SendFps = 60, Lag = 0.003, Jitter, Loss, Double, Swap, Wrong; public Func<double, bool> Stall = _ => false; public Func<double, double> Set = _ => 0; public float Seconds = 20;
            public float WorstError, WorstStep, WorstSlip, Mean; public double Behind; public float Delay; public bool Back;
            public Run Go()
            {
                var dice = new System.Random(7); var clock = new PoseClock(); var way = new PoseBuffer(); var air = new List<(double due, double stamp, NetActor.Pose p)>(); var w = new NetWriter(); var r = new NetReader();
                double held = 0, send = 0, last = double.MinValue; Vector3 before = default; var has = false; var n = 0; var sum = 0f; var dt = 1.0 / Fps;
                for (var now = 0.0; now < Seconds; now += dt)
                {
                    for (; send <= now; send += 1.0 / SendFps)
                    {
                        if (dice.NextDouble() < Loss) continue; w.Clear(); NetPoses.Write(w, Truth(send)); Assert.IsTrue(NetPoses.Read(r.Set(w.Buffer, 0, w.Length), out var p));
                        for (var c = dice.NextDouble() < Double ? 2 : 1; c > 0; c--) { var due = send + Lag + Jitter * dice.NextDouble() + (dice.NextDouble() < Swap ? 0.03 : 0); if (Stall(send)) { held = Math.Max(held, send); due = double.MaxValue; } air.Add((due, send, p)); }
                    }
                    if (!Stall(now)) for (var i = 0; i < air.Count; i++) if (air[i].due == double.MaxValue) air[i] = (now, air[i].stamp, air[i].p); // the whole jam arrives at once
                    var mine = now + Wrong + Set(now); air.Sort((a, b) => a.due.CompareTo(b.due)); while (air.Count > 0 && air[0].due <= now) { clock.Heard(air[0].stamp, mine); way.Add(air[0].stamp, air[0].p); air.RemoveAt(0); }
                    clock.Step(mine, (float)dt); if (clock.Runs && clock.Shown < last) Back = true; last = clock.Runs ? clock.Shown : last;
                    if (!clock.Runs || !way.Show(clock.Shown, (float)dt, clock.Rate, out var shown)) continue;
                    var error = (shown.At - Truth(clock.Shown).At).magnitude; if (has && now > 1)
                    {
                        var step = (shown.At - before) / (float)dt; WorstError = Mathf.Max(WorstError, error); sum += error; n++; WorstStep = Mathf.Max(WorstStep, step.magnitude); WorstSlip = Mathf.Max(WorstSlip, (step - shown.Velocity).magnitude); Behind = Math.Max(Behind, now - clock.Shown);
                    }
                    before = shown.At; has = true;
                }
                Mean = sum / Mathf.Max(1, n); Delay = clock.Delay; TestContext.WriteLine($"delay {Delay * 1000:0} ms, at most {Behind * 1000:0} behind, error mean {Mean * 100:0.00} cm worst {WorstError * 100:0.0} cm, fastest {WorstStep:0.0} m/s, feet slip at most {WorstSlip:0.00} m/s"); return this;
            }
        }
        const float Fastest = 9f; // what Truth reaches, with room for time that runs a tenth faster

        [Test] public void AGoodNetworkIsShownAboutFiftyMillisecondsLate()
        {
            var r = new Run { Jitter = 0.003 }.Go(); Assert.Less(r.Delay, 0.06f); Assert.Less(r.WorstError, 0.02f); Assert.Less(r.WorstSlip, 0.6f); Assert.IsFalse(r.Back);
        }
        [Test] public void AFasterScreenIsNoWorse() { var r = new Run { Fps = 120, Jitter = 0.003 }.Go(); Assert.Less(r.Delay, 0.05f); Assert.Less(r.WorstError, 0.02f); }
        [Test] public void ASlowHostIsWaitedFor() { var r = new Run { SendFps = 30, Jitter = 0.003 }.Go(); Assert.Less(r.Delay, 0.09f); Assert.Less(r.WorstError, 0.04f); }
        [Test] public void JitterLossDoublesAndSwaps()
        {
            var r = new Run { Jitter = 0.03, Loss = 0.05, Double = 0.05, Swap = 0.05 }.Go(); Assert.LessOrEqual(r.Delay, PoseClock.Most); Assert.Less(r.Mean, 0.01f); Assert.Less(r.WorstError, 0.15f); Assert.Less(r.WorstStep, Fastest + 3f); Assert.IsFalse(r.Back);
        }
        [Test] public void AJamOfAThirdOfASecondEndsInASlideNotAJump()
        {
            var r = new Run { Jitter = 0.003, Stall = t => t % 6 is > 4 and < 4.3 }.Go(); Assert.Less(r.Mean, 0.03f); Assert.Less(r.WorstStep, 45f); Assert.IsFalse(r.Back); // 2 m behind is made up in about a twentieth of a second and more
        }
        [Test] public void AClockThatIsWrongDoesNotMatter() { foreach (var wrong in new[] { -0.2, 0.2, 1.5 }) { var r = new Run { Jitter = 0.003, Wrong = wrong }.Go(); Assert.Less(r.Delay, 0.06f); Assert.Less(r.WorstError, 0.02f); } }
        [Test] public void AClockThatIsSetSettlesAgain()
        {
            foreach (var by in new[] { 0.04, -0.04, 0.8, -0.8 }) { var r = new Run { Jitter = 0.003, Set = t => t > 8 ? by : 0, Seconds = 24 }.Go(); Assert.Less(r.Delay, 0.06f, $"set by {by}"); Assert.Less(r.Mean, 0.03f, $"set by {by}"); }
        }

        [Test] public void AFrameMakesNoGarbage()
        {
            var clock = new PoseClock(); var way = new PoseBuffer(); var trail = new PoseTrail(); var w = new NetWriter(); var r = new NetReader(); long before = 0;
            for (var i = 0; i < 2000; i++)
            {
                if (i == 500) before = GC.GetAllocatedBytesForCurrentThread(); var t = i / 60.0; NetPoses.Write(w.Clear(), Truth(t)); NetPoses.Read(r.Set(w.Buffer, 0, w.Length), out var p); clock.Heard(t, t + 0.01 * (i % 3)); way.Add(t, p); clock.Step(t, 1f / 60f); way.Show(clock.Shown, 1f / 60f, clock.Rate, out var o); trail.Add(t, o.At, o.Eye); trail.At(t - 0.1, out _, out _);
            }
            before = GC.GetAllocatedBytesForCurrentThread() - before; Assert.AreEqual(0, before);
        }

        static NetActor.Pose Standing(float x) => new() { At = new Vector3(x, 0, 0), Aim = Vector3.forward, Eye = 1.6f, Grounded = true };
        [Test] public void ANewPlaceIsNotAWay()
        {
            var b = new PoseBuffer(); for (var i = 0; i < 20; i++) b.Add(i / 60.0, Standing(i < 10 ? 0f : 20f)); for (var t = 0.0; t < 0.33; t += 0.004) { Assert.IsTrue(b.Show(t, 0.004f, 1f, out var p)); Assert.IsTrue(Mathf.Abs(p.At.x) < 0.001f || Mathf.Abs(p.At.x - 20f) < 0.001f, $"{p.At.x} at {t}"); }
        }
        [Test] public void PosesOfTheOldLifeAreNotShownInTheNew()
        {
            var b = new PoseBuffer(); for (var i = 0; i < 30; i++) b.Add(i / 60.0, Standing(0f)); b.Begin(new Vector3(30, 0, 0), 0.5, false); Assert.AreEqual(0, b.Count); Assert.IsFalse(b.Add(0.6, Standing(0f))); Assert.IsTrue(b.Add(0.7, Standing(30.1f))); Assert.IsTrue(b.Show(0.7, 0.016f, 1f, out var p)); Assert.AreEqual(30.1f, p.At.x, 0.001f);
        }
        [Test] public void PosesOfTheNewLifeMayComeBeforeTheNewsOfIt() { var b = new PoseBuffer(); for (var i = 0; i < 30; i++) b.Add(i / 60.0, Standing(i < 25 ? 0f : 30f)); b.Begin(new Vector3(30, 0, 0), 0.5, false); Assert.AreEqual(5, b.Count); }
        [Test] public void NewsThatComesASecondLateFindsHimWhereHeIs()
        {
            // Dead at 0.5, back at 2 and running at once; the word of it comes at 3.2.
            var b = new PoseBuffer(); for (var i = 0; i < 30; i++) b.Add(i / 60.0, Standing(0f)); for (var i = 0; i < 72; i++) b.Add(2.0 + i / 60.0, Standing(30f + i * 0.1f)); b.Begin(new Vector3(30, 0, 0), 3.2, true); Assert.Greater(b.Count, 50); Assert.IsTrue(b.Show(3.15, 0.016f, 1f, out var p)); Assert.AreEqual(36.9f, p.At.x, 0.05f);
            b.Clear(); for (var i = 0; i < 30; i++) b.Add(i / 60.0, Standing(0f)); b.Begin(new Vector3(30, 0, 0), 2.0, true); Assert.AreEqual(0, b.Count); Assert.IsTrue(b.Add(2.02, Standing(30f)));
        }
        [Test] public void ItNeverWaitsForAPlaceForEver() { var b = new PoseBuffer(); b.Begin(Vector3.zero, 0.0, false); for (var i = 0; i < 70; i++) b.Add(i / 60.0, Standing(50f)); Assert.Greater(b.Count, 0); }
        [Test] public void WithoutNewsHeCoastsAndStands()
        {
            var b = new PoseBuffer(); var p = Standing(0f); p.Velocity = new Vector3(6, 0, 0); b.Add(0, p); b.Show(0, 0.01f, 1f, out _); b.Show(0.1, 0.01f, 1f, out var a); b.Show(3, 0.01f, 1f, out var c); Assert.AreEqual(0.3f, a.At.x, 0.01f); Assert.AreEqual(0.3f, c.At.x, 0.01f); Assert.AreEqual(0f, c.Velocity.magnitude, 0.01f);
        }
        [Test] public void DoublesAndLateOnesFindTheirPlace()
        {
            var b = new PoseBuffer(); b.Add(0.0, Standing(0)); b.Add(0.2, Standing(2)); Assert.IsFalse(b.Add(0.2, Standing(9))); Assert.IsTrue(b.Add(0.1, Standing(0.5f))); Assert.AreEqual(3, b.Count); b.Show(0.1, 0.01f, 1f, out var p); Assert.AreEqual(0.5f, p.At.x, 0.001f);
            for (var i = 0; i < 500; i++) b.Add(0.3 + i * 0.01, Standing(i * 0.01f)); Assert.LessOrEqual(b.Count, 64); b.Show(4.0, 0.01f, 1f, out p); Assert.IsFalse(b.Add(4.0, Standing(0)));
        }
        [Test] public void ATurnTakesTheShortWay() { var b = new PoseBuffer(); var p = Standing(0); p.Aim = PoseBuffer.Way(175, 0); b.Add(0, p); p.Aim = PoseBuffer.Way(-175, 0); b.Add(0.1, p); b.Show(0.05, 0.01f, 1f, out var o); Assert.Less(Vector3.Angle(o.Aim, Vector3.back), 0.1f); }

        [Test] public void TheTrailKnowsWhereHeWas()
        {
            var t = new PoseTrail(); for (var i = 0; i < 100; i++) t.Add(i * 0.01, new Vector3(i * 0.05f, 0, 0), 1.6f); Assert.IsTrue(t.At(0.605, out var at, out var eye)); Assert.AreEqual(3.025f, at.x, 0.03f); Assert.AreEqual(1.6f, eye, 0.001f); Assert.IsTrue(t.At(1.02, out at, out _)); Assert.IsFalse(t.At(1.5, out _, out _)); Assert.IsFalse(t.At(-0.5, out _, out _));
        }
        [Test] public void AcrossARespawnHeWasHereOrThere() { var t = new PoseTrail(); t.Add(0, Vector3.zero, 1.6f); t.Add(0.02, new Vector3(20, 0, 0), 1.6f); t.At(0.005, out var a, out _); t.At(0.015, out var b, out _); Assert.AreEqual(0f, a.x); Assert.AreEqual(20f, b.x); }

        [Test] public void APoseSurvivesTheWire()
        {
            var dice = new System.Random(3); float R(float a, float b) => (float)(a + (b - a) * dice.NextDouble()); var w = new NetWriter(); var r = new NetReader();
            for (var i = 0; i < 500; i++)
            {
                var p = new NetActor.Pose { At = new Vector3(R(-60, 60), R(-20, 20), R(-60, 60)), Aim = PoseBuffer.Way(R(-180, 180), R(-89, 89)), Velocity = new Vector3(R(-11, 11), R(-40, 7), R(-11, 11)), Eye = R(0.3f, 1.7f), Ads = R(0, 1), Up = R(0, 1), Stance = (Stance)(i % 3), Grounded = i % 2 == 0, Sliding = i % 5 == 0, Sprinting = i % 7 == 0 };
                NetPoses.Write(w.Clear(), p); Assert.AreEqual(20, w.Length); Assert.IsTrue(NetPoses.Read(r.Set(w.Buffer, 0, w.Length), out var q)); Assert.Less((p.At - q.At).magnitude, 0.004f); Assert.Less(Vector3.Angle(p.Aim, q.Aim), 0.05f); Assert.Less((p.Velocity - q.Velocity).magnitude, 0.02f); Assert.AreEqual(p.Eye, q.Eye, 0.005f);
                Assert.AreEqual((p.Stance, p.Grounded, p.Sliding, p.Sprinting), (q.Stance, q.Grounded, q.Sliding, q.Sprinting)); for (var cut = 0; cut < w.Length; cut += 3) Assert.IsFalse(NetPoses.Read(r.Set(w.Buffer, 0, cut), out _));
            }
        }
    }
}
