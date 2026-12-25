using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    public class CalibrationTests
    {
        /// <summary>Goes through the calibration the way the screen does and returns the result set on a fresh trigger.</summary>
        static (Bench b, CalibrationMaths m, int finger) Calibrate(float weight, float press, float seconds, float sway = 5, float thumb = 0)
        {
            var b = new Bench(4, h => { h.RestForce = weight; h.PressForce = press; h.PressTime = seconds; }); var m = new CalibrationMaths(); if (thumb > 0) { b.Hand.RestForce = thumb; b.Hand.LandThumb(new Vector2(45, 12)); b.Run(0.3); b.Hand.RestForce = weight; } var f = b.Hand.Land(new Vector2(78, 55)); b.Run(0.3); var t0 = b.Now; b.Hand.ForceDrift = t => sway * Mathf.Sin((float)(t - t0) * 7); void Read() => m.Read(b.Aim.Fingers, 1 / b.Fps);
            b.Run(2.5, Read); m.EndRest(); b.Drift(new Vector2(30, 0), f); b.Run(2, Read); b.Drift(new Vector2(-30, 0), f); b.Run(2, Read); b.Hand.Script = null; m.EndLook(); for (var i = 0; i < 8 && m.Presses < 5; i++) { b.Hand.Press(f); b.Run(seconds + 0.12, Read); b.Hand.Release(); b.Run(0.4, Read); } Assert.AreEqual(5, m.Presses, "presses seen"); m.Solve();
            var t = b.Aim.Trigger; t.Firmness = 4; t.CustomFire = m.Fire; t.CustomRelease = m.Release; b.Run(0.5); b.Shots = 0; return (b, m, f);
        }
        [Test] public void FitsTheHand([Values(18f, 34f, 80f)] float weight, [Values(35f, 70f, 160f)] float press, [Values(0.06f, 0.25f)] float seconds)
        {
            var (b, m, f) = Calibrate(weight, press, seconds); if (seconds < 0.1f) TestContext.Out.WriteLine($"weight {weight}, presses {press}: rest {m.Rest:0}, wander {m.Wander:0}, fires at {m.Fire:0}, lets go at {m.Release:0}"); Assert.AreEqual(weight, m.Rest, weight * 0.2f + 6); Assert.That(m.Fire, Is.InRange(press * 0.3f, press * 0.8f)); Assert.Less(m.Release, m.Fire);
            b.Run(6); Assert.AreEqual(0, b.Shots, "fires by itself"); for (var i = 0; i < 6; i++) { b.Hand.Press(f); b.Run(seconds + 0.12); b.Hand.Release(); b.Run(0.4); } Assert.AreEqual(6, b.Shots, "own way of pressing");
        }
        [Test] public void AHeavyThumbDoesNotSpoilIt() { var (_, alone, _) = Calibrate(34, 90, 0.08f); var (b, m, f) = Calibrate(34, 90, 0.08f, 5, 95); Assert.AreEqual(alone.Rest, m.Rest, 6); Assert.AreEqual(alone.Fire, m.Fire, 8); for (var i = 0; i < 4; i++) { b.Hand.Press(f); b.Run(0.2); b.Hand.Release(); b.Run(0.4); } Assert.AreEqual(4, b.Shots); }
        [Test] public void ASummaryLineSaysWhatHappened()
        {
            var b = new Bench(2); var s = new PadStats(); s.Clear(b.Aim); b.Aim.Trigger.Finished += s.OnPress; b.Aim.Trigger.SystemClicked += s.OnSystemClick; var f = b.Hand.Land(new Vector2(60, 55)); void Note() => s.Frame(b.Aim, b.LastStep, b.Now, 1 / b.Fps); b.Run(0.3, Note);
            for (var i = 0; i < 8; i++) { var from = b.Hand.At(f); var start = b.Now; var by = new Vector2(i % 2 == 0 ? 50 : -50, 0); b.Hand.Script = t => b.Hand.Place(f, from + by * Mathf.SmoothStep(0, 1, (float)((t - start) / 0.25))); b.Run(0.4, Note); b.Hand.Script = null; var g = b.Hand.Land(b.Hand.At(f) + new Vector2(20, 3)); b.Run(0.25, Note); b.Hand.Press(f); b.Run(0.3, Note); b.Hand.Release(); b.Run(0.2, Note); b.Hand.Lift(g); b.Run(1, Note); }
            var line = s.Line(b.Aim, new SettingsData()); TestContext.Out.WriteLine(line); Assert.IsNotNull(line); Assert.AreEqual(8, s.Swipes); Assert.AreEqual(8, s.SightsUp); Assert.AreEqual(0, s.SightsBrief); Assert.AreEqual(8, s.Presses); Assert.AreEqual(0.28f, s.SightsToShot.At(0.5f), 0.05f); Assert.AreEqual(120, s.Peak.At(0.5f), 15); Assert.AreEqual(74, s.ClickForce.At(0.5f), 20); StringAssert.Contains("force: firmness 2", line); StringAssert.Contains("flicks normal 0", line);
        }
    }
}
