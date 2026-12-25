using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    public class AimHelpTests
    {
        const float Dt = 1f / 120f;
        static AimHelp.Target At(float x, float y, float drift = 0) => new() { Off = new Vector2(x, y), Radius = 0.5f, Drift = new Vector2(drift, 0) };

        [Test] public void AStillFingerGetsNothing([Values] bool aiming) { var h = new AimHelp(); for (var i = 0; i < 100; i++) Assert.AreEqual(Vector2.zero, h.Work(At(1, 0.3f, 10), Vector2.zero, 1, 0, false, aiming, aiming ? 1 : 0, Dt, 2)); }
        [Test] public void ATremblingFingerIsAStillFinger() { var b = new Bench(5); b.Hand.Land(new Vector2(78, 55)); b.Run(0.4); var worst = 0f; b.Run(3, () => worst = Mathf.Max(worst, b.Aim.MovingSpeed)); Assert.AreEqual(0f, worst); }
        [Test] public void FrictionSlowsNearATargetAndLetsFlicksThrough() { var h = new AimHelp(); var step = new Vector2(0.2f, 0); var near = h.Work(At(0.2f, 0), step, 1, 60, true, false, 0, Dt, 2).x; var far = h.Work(At(9, 0), step, 1, 60, true, false, 0, Dt, 2).x; var flick = h.Work(At(0.2f, 0), step, 1, 600, true, false, 0, Dt, 2).x; Assert.AreEqual(0.2f, far, 1e-4f); Assert.Less(near, 0.13f); Assert.Greater(flick, 0.17f); }
        [Test] public void PullingAClimbingGunDownIsNotSlowed()
        {
            Vector2 Work(Vector2 look, Vector2 climb) => new AimHelp().Work(At(0, -0.4f), look, 1, 60, true, false, 1, Dt, 2, climb); var down = new Vector2(0, -0.2f); var slowed = Work(down, default).y;
            Assert.Greater(slowed, -0.12f); Assert.AreEqual(-0.2f, Work(down, new Vector2(0, 1.5f)).y, 1e-4f); Assert.AreEqual(slowed, Work(down, new Vector2(0, -1f)).y, 1e-4f, "only what goes against it"); Assert.AreEqual(slowed * 0.5f - 0.1f, Work(down, new Vector2(0, 0.1f)).y, 1e-3f, "and no more than there is");
        }
        [Test] public void LevelsAreOrdered() { float last = 1; for (var l = 0; l < 3; l++) { var v = new AimHelp().Work(At(0, 0), new Vector2(0.2f, 0), 1, 60, true, false, 0, Dt, l).x; Assert.Less(v, last); last = v; } }
        [Test] public void RaisingTheSightsPullsTheRestOfTheWayThenStops()
        {
            var h = new AimHelp(); var off = new Vector2(1.5f, -0.4f); h.Work(At(1.5f, -0.4f), Vector2.zero, 1, 0, true, false, 0, Dt, 2); for (var t = 0f; t < 0.25f; t += Dt) off -= h.Work(At(off.x, off.y), Vector2.zero, 1, 30, true, true, t / 0.24f, Dt, 2);
            Assert.That(off.magnitude, Is.InRange(0.1f, 0.6f)); var left = off; for (var t = 0f; t < 0.5f; t += Dt) off -= h.Work(At(off.x, off.y), Vector2.zero, 1, 0, true, true, 1, Dt, 2); Assert.AreEqual(left, off, "pulled after the window: that would be a lock");
        }
        [Test] public void NoPullFromFarAway() { var h = new AimHelp(); h.Work(At(6, 0), Vector2.zero, 1, 0, true, false, 0, Dt, 2); Assert.AreEqual(Vector2.zero, h.Work(At(6, 0), Vector2.zero, 1, 30, true, true, 0.1f, Dt, 2)); }
        [Test] public void NoPullWhenTheFingerRestedBeforehand() { var h = new AimHelp(); h.Work(At(1, 0), Vector2.zero, 1, 0, false, false, 0, Dt, 2); for (var i = 0; i < 20; i++) Assert.AreEqual(Vector2.zero, h.Work(At(1, 0), Vector2.zero, 1, 0, false, true, 0.1f, Dt, 2)); }
        [Test] public void SteeringAwayRefusesThePull() { var h = new AimHelp(); h.Work(At(1.5f, 0), Vector2.zero, 1, 0, true, false, 0, Dt, 2); h.Work(At(1.5f, 0), new Vector2(-0.3f, 0), 1, 90, true, true, 0.5f, Dt, 2); Assert.AreEqual(Vector2.zero, h.Work(At(1.5f, 0), Vector2.zero, 1, 30, true, true, 0.5f, Dt, 2)); }
        [Test] public void FollowsAStrafingManOnlyWhileTheFingerMoves() { var h = new AimHelp(); Assert.Greater(h.Work(At(0.1f, 0, 20), new Vector2(0.001f, 0), 1, 20, true, false, 0, Dt, 2).x, 0.02f); Assert.AreEqual(0f, h.Work(At(0.1f, 0, 20), Vector2.zero, 1, 0, true, false, 0, Dt, 2).x); }
    }
}
