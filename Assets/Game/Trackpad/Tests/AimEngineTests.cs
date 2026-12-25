using System;
using NUnit.Framework;
using UnityEngine;
using Range = NUnit.Framework.RangeAttribute;

namespace Hardscope
{
    public class AimEngineTests
    {
        static readonly Vector2 Mid = new(78, 55), Beside = new(100, 58);
        static Bench Ready(out int finger, int seed = 1) { var b = new Bench(seed); finger = b.Hand.Land(Mid); b.Run(0.15); b.View = Vector2.zero; b.MaxStep = 0; return b; }

        [Test] public void StillFingerNeverMovesTheView([Values(1, 2, 3)] int seed) { var b = Ready(out _, seed); b.Run(3); Assert.Less(b.View.magnitude, 0.08f); Assert.Less(b.MaxStep, 0.07f); }
        [Test] public void LandingDoesNotMoveTheView([Range(1, 8)] int seed) { var b = new Bench(seed); b.Hand.Land(Mid); b.Run(0.3); Assert.Less(b.View.magnitude, 0.18f); }
        [Test] public void LiftingDoesNotMoveTheView([Range(1, 8)] int seed) { var b = Ready(out var f, seed); b.Hand.Lift(f); b.Run(0.3); Assert.Less(b.View.magnitude, 0.3f); }

        [Test] public void SlowIsPreciseAndASwipeIsHalfATurn()
        {
            var b = Ready(out var f); b.Drift(new Vector2(10, 0), f); b.Run(2); Assert.That(b.View.x / 20f, Is.InRange(0.95f, 1.25f), "degrees per mm at 10 mm/s");
            b = new Bench(); f = b.Hand.Land(new Vector2(40, 55)); b.Run(0.1); b.View = Vector2.zero; b.Swipe(f, new Vector2(44, 0), 0.2); b.Run(0.1); Assert.That(b.View.x, Is.InRange(160f, 210f), "one natural 44 mm swipe");
        }
        [Test] public void SteadySwipeTurnsSteadily([Values(60f, 90f, 120f, 144f)] float fps)
        {
            var b = Ready(out var f); b.Fps = fps; b.Hand.Noise = 0.01f; b.Hand.Place(f, new Vector2(30, 55)); b.Run(0.2); b.Drift(new Vector2(120, 0), f); b.Run(0.25); float lo = 1e9f, hi = 0, sum = 0; var n = 0;
            b.Run(0.4, () => { lo = Mathf.Min(lo, b.LastStep.x); hi = Mathf.Max(hi, b.LastStep.x); sum += b.LastStep.x; n++; }); Assert.Less((hi - lo) / (sum / n), 0.35f, "frame to frame variation of the turn");
        }
        [Test] public void SameTurnAtAnyFrameRate([Values(30f, 60f, 144f, 240f)] float fps) { var a = Ready(out var f); a.Swipe(f, new Vector2(40, 10), 0.2); a.Run(0.1); var b = Ready(out f); b.Fps = fps; b.Swipe(f, new Vector2(40, 10), 0.2); b.Run(0.1); Assert.Less((a.View - b.View).magnitude, a.View.magnitude * 0.04f); }

        // ---------------------------------------------------------------- second finger
        [Test] public void SecondFingerAimsWithinOneTouchFrame([Range(1, 6)] int seed)
        {
            var b = Ready(out _, seed); b.Fps = 240; b.Hand.Land(Beside); var t0 = b.Now; while (!b.Aim.AimHeld && b.Now - t0 < 0.1) b.Frame(); Assert.LessOrEqual(b.Now - t0, 0.0168, "one touch frame, its transport and one picture");
            b.Run(0.3); Assert.Less(b.View.magnitude, 0.2f, "adding the finger moved the view"); Assert.IsTrue(b.Aim.AimHeld);
        }
        [Test] public void LiftingEitherFingerStopsAiming([Values] bool first) { var b = Ready(out var f); var g = b.Hand.Land(Beside); b.Run(0.3); var v = b.View; b.Hand.Lift(first ? f : g); b.Run(0.06); Assert.IsFalse(b.Aim.AimHeld); b.Run(0.2); Assert.Less((b.View - v).magnitude, 0.3f); }
        [Test] public void AimingMidFlickIsInstant() { var b = new Bench(); var f = b.Hand.Land(new Vector2(40, 55)); b.Run(0.1); b.Drift(new Vector2(300, 0), f); b.Run(0.1); b.Hand.Land(b.Hand.At(f) + new Vector2(22, 4)); var t = b.Now; while (!b.Aim.AimHeld && b.Now - t < 0.2) b.Frame(); Assert.LessOrEqual(b.Now - t, 0.026); }
        [Test] public void RestingFingerDoesNotDampTheLook() { var a = Ready(out var f); a.Swipe(f, new Vector2(12, 0), 0.3); a.Run(0.1); var b = Ready(out f); b.Hand.Land(Beside); b.Run(0.2); b.View = Vector2.zero; b.Swipe(f, new Vector2(12, 0), 0.3); b.Run(0.1); Assert.AreEqual(a.View.x, b.View.x, a.View.x * 0.08f); }
        [Test] public void SloppyRegripDoesNotFlashTheSights([Range(1, 12)] int seed)
        {
            var b = new Bench(seed); var f = b.Hand.Land(new Vector2(40, 55)); b.Run(0.05); b.Swipe(f, new Vector2(90, 0), 0.3, false, 0.6f); b.Drift(new Vector2(200, 0), f); b.AimStarts = 0;
            var g = b.Hand.Land(new Vector2(45 + seed, 52)); b.Run(0.01 + 0.004 * seed); b.Hand.Lift(f); b.Drift(new Vector2(200, 0), g); b.Run(0.2); Assert.AreEqual(0, b.AimStarts);
        }
        [Test] public void AimSurvivesAGripChange()
        {
            var b = Ready(out var f); b.Hand.Land(Beside + new Vector2(20, 0)); b.Run(0.3); b.AimStarts = 0; b.Swipe(f, new Vector2(-40, 0), 0.25, true, 0.6f); b.Run(0.07); b.Hand.Land(Mid); b.Run(0.2); Assert.IsTrue(b.Aim.AimHeld); Assert.AreEqual(0, b.AimStarts, "the sights dropped and came back");
        }
        [Test] public void PinchChangesZoomOnce()
        {
            var b = Ready(out var f); var g = b.Hand.Land(Mid + new Vector2(22, 0)); b.Aim.Scoped = true; b.Run(0.3); b.View = Vector2.zero; b.Hand.Script = _ => { b.Hand.Move(f, new Vector2(-0.45f, 0)); b.Hand.Move(g, new Vector2(0.45f, 0)); };
            b.Run(0.35); b.Hand.Script = null; b.Run(0.3); Assert.AreEqual(1, b.Zooms); Assert.Less(b.View.magnitude, 1.5f, "pinching steered the view");
        }
        [Test] public void MovingTwoFingersTogetherIsNoPinch() { var b = Ready(out var f); var g = b.Hand.Land(Beside); b.Aim.Scoped = true; b.Run(0.2); b.Hand.Script = _ => { var m = new Vector2(-0.65f, 0.04f); b.Hand.Move(f, m); b.Hand.Move(g, m * 0.9f); }; b.Run(0.6); Assert.AreEqual(0, b.Zooms); }

        // ---------------------------------------------------------------- thumbs and palms
        [Test] public void RestingThumbNeitherLooksNorAims([Values] bool thumbFirst)
        {
            var b = new Bench(3); var thumb = 0; if (thumbFirst) { thumb = b.Hand.LandThumb(new Vector2(45, 12)); b.Run(0.4); } b.Hand.Land(Mid); b.Run(0.3); if (!thumbFirst) thumb = b.Hand.LandThumb(new Vector2(45, 12)); b.Run(0.2); Assert.AreEqual(0, b.AimStarts);
            b.View = Vector2.zero; b.Hand.Script = _ => b.Hand.Move(thumb, new Vector2(0.03f, 0.02f)); b.Run(0.3); Assert.Less(b.View.magnitude, 0.3f); b.Hand.Land(Beside); b.Run(0.05); Assert.IsTrue(b.Aim.AimHeld, "a resting thumb blocked the aim finger");
        }
        [Test] public void ThumbPressFires() { var b = Ready(out _); var thumb = b.Hand.LandThumb(new Vector2(45, 12)); b.Run(0.3); b.Hand.Press(thumb); b.Run(0.15); Assert.AreEqual(1, b.Shots); Assert.IsFalse(b.Aim.AimHeld); }
        [Test] public void PalmIsIgnored() { var b = Ready(out _); var p = b.Hand.LandPalm(new Vector2(130, 30)); b.Run(0.15); b.View = Vector2.zero; b.Hand.Script = _ => b.Hand.Move(p, new Vector2(0.3f, 0.2f)); b.Run(0.4); Assert.Less(b.View.magnitude, 0.3f); Assert.IsFalse(b.Aim.AimHeld); }
        [Test] public void PlayingLowOnThePadWorks() { var b = new Bench(); var f = b.Hand.Land(new Vector2(60, 14)); b.Run(0.1); b.Swipe(f, new Vector2(30, 0), 0.25); Assert.Greater(b.View.x, 25f); b.Hand.Land(new Vector2(112, 17)); b.Run(0.05); Assert.IsTrue(b.Aim.AimHeld); }

        // ---------------------------------------------------------------- edge and coast
        [Test] public void EdgeKeepsTurningUntilTheFingerComesBack()
        {
            var b = new Bench(); var f = b.Hand.Land(new Vector2(90, 55)); b.Run(0.05); b.Swipe(f, new Vector2(62, 0), 0.25); b.Run(0.15); var v = b.View.x; b.Run(0.5); Assert.That((b.View.x - v) / 0.5f, Is.InRange(90f, 262f));
            b.Swipe(f, new Vector2(-4, 0), 0.08); b.Run(0.05); v = b.View.x; b.Run(0.3); Assert.Less(Mathf.Abs(b.View.x - v), 0.5f, "still gliding after coming back");
            b.Swipe(f, new Vector2(4, 0), 0.08); b.Run(0.1); v = b.View.x; b.Run(0.2); Assert.Greater(b.View.x - v, 15f, "pushing out again glides again"); b.Hand.Lift(f); b.Run(0.05); v = b.View.x; b.Run(0.3); Assert.Less(Mathf.Abs(b.View.x - v), 0.5f, "gliding without a finger");
        }
        [Test] public void LandingAtTheEdgeDoesNotTurn() { var b = new Bench(); b.Hand.Land(new Vector2(152, 55)); b.Run(1); Assert.Less(Mathf.Abs(b.View.x), 0.3f); }
        [Test] public void CreepingToTheEdgeWhileAimingDoesNotKickOff() { var b = new Bench(); var f = b.Hand.Land(new Vector2(143, 55)); b.Hand.Land(new Vector2(120, 55)); b.Run(0.2); b.View = Vector2.zero; b.Hand.Script = _ => { if (b.Hand.At(f).x < 150) b.Hand.Move(f, new Vector2(0.1f, 0)); }; b.Run(0.7); Assert.Less(b.View.x, 14f); Assert.AreEqual(0, b.Aim.GlideRate); }
        [Test] public void FlickCoastsAndATouchStopsIt()
        {
            var b = new Bench(); var f = b.Hand.Land(new Vector2(50, 55)); b.Run(0.05); b.Swipe(f, new Vector2(60, 0), 0.22, true, 0.6f); b.Run(0.04); var v = b.View.x; b.Run(0.5); Assert.That(b.View.x - v, Is.InRange(25f, 120f)); v = b.View.x; b.Run(0.3); Assert.Less(Mathf.Abs(b.View.x - v), 0.01f);
            b = new Bench(); f = b.Hand.Land(new Vector2(50, 55)); b.Run(0.05); b.Swipe(f, new Vector2(60, 0), 0.22, true, 0.6f); b.Run(0.08); b.Hand.Land(Mid); b.Run(0.025); v = b.View.x; b.Run(0.3); Assert.Less(Mathf.Abs(b.View.x - v), 0.3f, "a touch must stop the coast dead");
        }
        [Test] public void StoppedFingerDoesNotCoast() { var b = Ready(out var f); b.Swipe(f, new Vector2(40, 0), 0.2); b.Run(0.05); var v = b.View.x; b.Hand.Lift(f); b.Run(0.4); Assert.Less(Mathf.Abs(b.View.x - v), 0.4f); }
        /// <summary>A bell-shaped swipe of so many mm in so many seconds, let go after this part of its time; returns how far the view went on turning by itself.</summary>
        static float Carried(Vector2 by, double seconds, float part, int flick = 1, float speed = 1f)
        {
            var b = new Bench(); b.Aim.Flick = flick; b.Aim.Speed = speed; var f = b.Hand.Land(new Vector2(40, 50) - (by.y > 0 ? new Vector2(0, 25) : default)); b.Run(0.08); b.Swipe(f, by, seconds, true, part); b.Run(0.04); var v = b.View.x; b.Run(0.5); return Mathf.Abs(b.View.x - v);
        }
        /// <summary>The owner: "it was too easy to trigger". Letting go in the middle of an everyday swipe (left the pad at 65 to 165 mm/s) turns nobody round, whatever the view speed.</summary>
        [Test] public void EverydaySwipesDoNotTurnYouRound([Values(10f, 15f, 20f, 25f)] float mm, [Values(0.5f, 0.6f, 0.7f)] float part, [Values(0.6f, 1f, 2f)] float speed) { Assert.Less(Carried(new Vector2(mm, 0), 0.28, part, 1, speed), 0.5f); }
        [Test] public void AThrowTurnsYouRound([Values(35f, 45f, 60f)] float mm, [Values(0.5f, 0.6f, 0.68f)] float part) { Assert.That(Carried(new Vector2(mm, 0), 0.2, part), Is.InRange(35f, 120f)); }
        /// <summary>Fast, but already stopping when the finger leaves: that swipe had a target.</summary>
        [Test] public void ASwipeThatBrakesStopsWhereItWas([Values(0.8f, 0.85f, 0.9f)] float part) { Assert.Less(Carried(new Vector2(70, 0), 0.22, part), 0.5f); }
        [Test] public void OnlyASidewaysThrowCounts() { Assert.Less(Carried(new Vector2(5, 45), 0.2, 0.6f), 0.5f); Assert.Less(Carried(new Vector2(35, 40), 0.2, 0.6f), 0.5f); Assert.Greater(Carried(new Vector2(50, 15), 0.2, 0.6f), 35f); }
        /// <summary>Leaving the pad at about 140, 220 and 330 mm/s.</summary>
        [Test] public void EasyNormalAndHardDiffer()
        {
            float C(float mm, int flick) => Carried(new Vector2(mm, 0), 0.25, 0.55f, flick); float a = 19f, b = 30f, c = 45f;
            Assert.Greater(C(a, 0), 10f); Assert.Less(C(a, 1), 0.5f); Assert.Less(C(a, 2), 0.5f); Assert.Greater(C(b, 0), 30f); Assert.Greater(C(b, 1), 15f); Assert.Less(C(b, 2), 0.5f); Assert.Greater(C(c, 0), 60f); Assert.Greater(C(c, 1), 60f); Assert.Greater(C(c, 2), 30f);
        }
        [Test] public void NoCoastWhileAiming() { var b = new Bench(); var f = b.Hand.Land(new Vector2(50, 55)); var g = b.Hand.Land(new Vector2(72, 55)); b.Run(0.1); b.Swipe(f, new Vector2(60, 0), 0.22, true, 0.6f); b.Hand.Lift(g); b.Run(0.05); var v = b.View.x; b.Run(0.4); Assert.Less(Mathf.Abs(b.View.x - v), 0.3f); }

        // ---------------------------------------------------------------- press
        [Test] public void PressDoesNotKnockTheAim([Range(1, 12)] int seed) { var b = Ready(out var f, seed); b.Hand.Press(f); b.Run(0.25); Assert.AreEqual(1, b.Shots); Assert.Less(b.ViewAtShot.magnitude, 0.12f, "at the shot"); Assert.Less(b.View.magnitude, 0.4f, "after it"); }
        [Test] public void WithoutSteadyPressItDoes() { var worst = 0f; for (var s = 1; s < 8; s++) { var b = Ready(out var f, s); b.Aim.SteadyPress = false; b.Hand.Press(f); b.Run(0.25); worst = Mathf.Max(worst, b.View.magnitude); } Assert.Greater(worst, 0.5f); }
        [Test] public void OnThePointerBackendTheShoveIsUndoneAtTheClick([Range(1, 6)] int seed) { var b = new Bench(seed, h => h.HasMultitouch = false); var f = b.Hand.Land(Mid); b.Run(0.2); b.Swipe(f, new Vector2(1, 0), 0.1); b.Run(0.2); b.View = Vector2.zero; b.Hand.Press(f); b.Run(0.2); Assert.AreEqual(1, b.Shots); Assert.Less(b.ViewAtShot.magnitude, 0.15f); }
        [Test] public void TrackingWhilePressingIsLeftAlone() { var b = Ready(out var f); b.Hand.Place(f, new Vector2(40, 55)); b.Run(0.2); b.Drift(new Vector2(60, 0), f); b.Run(0.2); var v = b.View.x; b.Run(0.3); var before = (b.View.x - v) / 0.3f; b.Hand.Press(f); b.Run(0.05); v = b.View.x; b.Run(0.4); Assert.AreEqual(before, (b.View.x - v) / 0.4f, before * 0.2f); }
        [Test] public void SprayStaysOnWhileMovingAndEndsOnRelease() { var b = Ready(out var f); b.Hand.Press(f); b.Run(0.2); b.Swipe(f, new Vector2(15, -5), 0.4); Assert.IsTrue(b.Aim.FireHeld); Assert.Greater(b.View.x, 8f); b.Hand.Release(); b.Run(0.1); Assert.IsFalse(b.Aim.FireHeld); Assert.AreEqual(1, b.Shots); }
        [Test] public void TwoFingerPressIsFireAndAim() { var b = Ready(out var f); b.Hand.Land(Beside); b.Run(0.2); b.Hand.Press(f); b.Run(0.12); Assert.AreEqual(1, b.Shots); Assert.IsTrue(b.Aim.AimHeld); Assert.IsTrue(b.Aim.FireHeld); }
        [Test] public void TapsFireOnlyWhenAllowed([Values] bool allow, [Values] bool pointerBackend) { var b = new Bench(1, h => h.HasMultitouch = !pointerBackend); b.Aim.TapToFire = allow; for (var i = 0; i < 4; i++) { var f = b.Hand.Land(Mid); b.Run(0.09); b.Hand.Lift(f); b.Run(0.4); } Assert.AreEqual(allow ? 4 : 0, b.Shots); Assert.IsFalse(b.Aim.FireHeld); }

        // ---------------------------------------------------------------- schemes
        [Test] public void Squeeze() { var b = Ready(out var f); b.Aim.Scheme = TrackpadScheme.Squeeze; b.Hand.Press(f, 42); b.Run(0.2); Assert.IsTrue(b.Aim.AimHeld); Assert.AreEqual(0, b.Shots); b.Hand.Release(); b.Run(0.12); Assert.IsFalse(b.Aim.AimHeld); b.Hand.Press(f); b.Run(0.2); Assert.IsTrue(b.Aim.AimHeld); Assert.AreEqual(1, b.Shots); }
        [Test] public void ToggleByTapAndByClick()
        {
            var b = Ready(out var f); b.Aim.Scheme = TrackpadScheme.Toggle; var g = b.Hand.Land(Beside); b.Run(0.1); b.Hand.Lift(g); b.Run(0.3); Assert.IsTrue(b.Aim.AimHeld, "tap on"); b.Hand.Press(f); b.Run(0.2); Assert.AreEqual(1, b.Shots); b.Hand.Release(); b.Run(0.2); Assert.IsTrue(b.Aim.AimHeld);
            g = b.Hand.Land(Beside); b.Run(0.3); b.Hand.Press(g); b.Run(0.1); Assert.IsFalse(b.Aim.AimHeld, "click off"); Assert.AreEqual(1, b.Shots, "a two-finger click must not fire here"); b.Hand.LiftAll(); b.Run(0.4); Assert.IsFalse(b.Aim.AimHeld);
            b.Hand.Land(Mid); b.Hand.Land(Beside); b.Run(0.1); b.Hand.LiftAll(); b.Run(0.3); Assert.IsTrue(b.Aim.AimHeld, "tap with both");
        }
        [Test] public void KeyAimIgnoresTheSecondFinger() { var b = Ready(out _); b.Aim.Scheme = TrackpadScheme.KeyAim; b.Hand.Land(Beside); b.Run(0.3); Assert.IsFalse(b.Aim.AimHeld); }

        // ---------------------------------------------------------------- robustness
        [Test] public void PointerBackendPlaysTheWholeScheme()
        {
            var b = new Bench(2, h => h.HasMultitouch = false); Assert.AreEqual(TouchBackend.Pointer, b.Reader.Backend); var f = b.Hand.Land(new Vector2(40, 55)); b.Run(0.1); b.Swipe(f, new Vector2(40, 0), 0.25); b.Run(0.1); Assert.That(b.View.x, Is.InRange(60f, 170f)); b.View = Vector2.zero; b.Swipe(f, new Vector2(0, 12), 0.2); Assert.Greater(b.View.y, 5f);
            var g = b.Hand.Land(b.Hand.At(f) + new Vector2(22, 0)); b.Run(0.05); Assert.IsTrue(b.Aim.AimHeld, "resting two fingers aims"); b.View = Vector2.zero; b.Drift(new Vector2(40, 20), f, g); b.Run(0.3); Assert.Greater(b.View.x, 6f, "looking while aiming, right"); Assert.Greater(b.View.y, 2f, "and up"); b.Hand.Script = null;
            b.Hand.Press(f); b.Run(0.15); Assert.AreEqual(1, b.Shots); Assert.IsTrue(b.Aim.AimHeld); b.Hand.LiftAll(); b.Run(0.1); Assert.IsFalse(b.Aim.AimHeld); Assert.IsFalse(b.Aim.FireHeld);
        }
        [Test] public void BlindBackendIsReplacedWithinHalfASecondAndComesBack()
        {
            var b = Ready(out var f); b.Hand.Alive = false; b.Hand.Place(f, new Vector2(20, 55)); b.Drift(new Vector2(60, 0), f); b.Run(0.55); Assert.AreEqual(TouchBackend.Pointer, b.Reader.Backend); Assert.IsTrue(b.Reader.PadInUse); var v = b.View.x; b.Run(0.3); Assert.Greater(b.View.x - v, 10f);
            b.Hand.Alive = true; b.Run(0.1); Assert.AreEqual(TouchBackend.Multitouch, b.Reader.Backend); Assert.AreEqual(2, b.Log.FindAll(l => l.Contains("switching")).Count);
        }
        /// <summary>The pointer alone cannot tell a second finger, so aiming would be gone until the game is started again.</summary>
        [Test] public void WhenTheFirstSourceGoesBlindTheSecondTakesOver()
        {
            var b = new Bench(3, h => h.HasNsTouch = true); var f = b.Hand.Land(new Vector2(20, 55)); b.Run(0.2); Assert.AreEqual(TouchBackend.Multitouch, b.Reader.Backend); b.Hand.FirstBlind = true; b.Drift(new Vector2(60, 0), f); b.Run(0.7); Assert.AreEqual(TouchBackend.NsTouch, b.Reader.Backend); Assert.IsTrue(b.Reader.PadInUse);
            b.Hand.Script = null; var g = b.Hand.Land(new Vector2(110, 60)); b.Run(0.3); Assert.IsTrue(b.Aim.AimHeld, "a second finger still aims"); b.Hand.Lift(g); b.Run(0.3); Assert.IsFalse(b.Aim.AimHeld);
            b.Hand.FirstBlind = false; b.Run(0.2); Assert.AreEqual(TouchBackend.Multitouch, b.Reader.Backend, "and the first has it back as soon as it sees again");
        }
        [Test] public void AMouseTakesOverAtOnceAndFingersTakeItBack() { var b = Ready(out var f); b.Hand.Lift(f); b.Run(0.3); b.Hand.MouseAttached = true; for (var i = 0; i < 4; i++) { b.Hand.MouseMove(new Vector2(4, 0)); b.Frame(); } Assert.IsFalse(b.Reader.PadInUse); f = b.Hand.Land(Mid); b.Run(0.1); b.Swipe(f, new Vector2(10, 0), 0.1); Assert.IsTrue(b.Reader.PadInUse); }
        [Test] public void AMagicMouseIsNotABlindPad() { var b = Ready(out var f); b.Hand.Lift(f); b.Hand.MouseAttached = true; b.Run(0.3); for (var i = 0; i < 90; i++) { b.Hand.MouseScroll(new Vector2(0, 3)); b.Frame(); } Assert.AreEqual(TouchBackend.Multitouch, b.Reader.Backend); Assert.IsFalse(b.Reader.PadInUse); }
        [Test] public void AGamepadTakesOverOnlyFromAnIdleHand() { var b = Ready(out var f); b.Swipe(f, new Vector2(10, 0), 0.2); b.Run(0.3); b.Reader.StandDown(b.Now); Assert.IsTrue(b.Reader.PadInUse, "took the pad from a moving hand"); b.Run(1); b.Reader.StandDown(b.Now); Assert.IsFalse(b.Reader.PadInUse); b.Run(0.5); Assert.IsFalse(b.Reader.PadInUse, "a resting finger is no reason to come back"); b.Hand.Lift(f); b.Run(0.2); f = b.Hand.Land(Mid); b.Run(0.1); b.Swipe(f, new Vector2(10, 0), 0.15); Assert.IsTrue(b.Reader.PadInUse); }
        [Test] public void MouseClicksAreNotOurs() { var b = Ready(out var f); b.Hand.Lift(f); b.Hand.MouseAttached = true; b.Run(0.5); b.Hand.MouseClick(true); b.Run(0.4); Assert.AreEqual(0, b.Shots); }
        [Test] public void HingedPadFiresOnTheButton() { var b = new Bench(4, h => h.Force = false); var f = b.Hand.Land(Mid); b.Run(0.3); b.Hand.Press(f); b.Run(0.12); Assert.AreEqual(1, b.Shots); b.Hand.Release(); b.Run(0.1); Assert.IsFalse(b.Aim.FireHeld); }
        [Test] public void SmallOlderPadStillTurnsHalfwayInASwipe() { var b = new Bench(1, h => h.SizeMm = new Vector2(105, 76)); b.Aim.Width = 105; b.Aim.Height = 76; var f = b.Hand.Land(new Vector2(20, 45)); b.Run(0.1); b.View = Vector2.zero; b.Swipe(f, new Vector2(55, 0), 0.2); Assert.Greater(b.View.x, 150f); }
        [Test] public void StuckButtonIsReleasedWhenTheFingerLeaves() { var b = Ready(out var f); b.Hand.Press(f); b.Run(0.1); Assert.IsTrue(b.Aim.FireHeld); b.Hand.Lift(f); b.Run(0.2); Assert.IsFalse(b.Aim.FireHeld); }
        [Test] public void PressHeldThroughAMenuDoesNotFire() { var b = Ready(out var f); b.Hand.Press(f); b.Run(0.1); b.Reader.Restart(); b.Run(0.2); Assert.IsFalse(b.Aim.FireHeld); b.Hand.Release(); b.Run(0.1); b.Hand.Press(f); b.Run(0.1); Assert.AreEqual(2, b.Shots); }
        [Test] public void LosingFocusLetsGo() { var b = Ready(out var f); b.Hand.Land(Beside); b.Run(0.1); b.Hand.Press(f); b.Run(0.1); b.Hand.Focused = false; b.Run(0.05); Assert.IsFalse(b.Aim.AimHeld || b.Aim.FireHeld); }
        [Test] public void NoGarbage() { var b = Ready(out _); b.Run(1); var before = System.GC.GetAllocatedBytesForCurrentThread(); for (var i = 0; i < 200; i++) { b.Aim.Begin(b.Now); b.Reader.Read(b.Now, 0); b.Aim.End(0.008f); } Assert.Less(System.GC.GetAllocatedBytesForCurrentThread() - before, 200); }

        /// <summary>The gun on the class page: 40 mm of two fingers are about half a turn, swing included, at any usual pace; a gentle end does not swing, one finger does nothing.</summary>
        [Test] public void TwoFingersTurnAThingInAMenu([Values(60, 120)] int fps)
        {
            Vector2 Go(float mm, double seconds, float part, int fingers)
            {
                var b = new Bench(); var sum = Vector2.zero; void Run(double s) { var end = b.Hand.Now + s; while (b.Hand.Now < end - 1e-6) { b.Hand.Advance(1f / fps); b.Aim.Begin(b.Hand.Now); b.Reader.Read(b.Hand.Now, 0); sum += b.Aim.Turn(1f / fps, out _); } }
                Vector2 A = new(50, 50), B = new(68, 54); var one = b.Hand.Land(A); var two = fingers == 2 ? b.Hand.Land(B) : 0; Run(0.1); var start = b.Hand.Now; b.Hand.Script = t => { var u = Mathf.Clamp01((float)((t - start) / seconds)); var by = new Vector2(mm * u * u * u * (10 - 15 * u + 6 * u * u), 0); b.Hand.Place(one, A + by); if (fingers == 2) b.Hand.Place(two, B + by); };
                Run(seconds * part); b.Hand.Script = null; b.Hand.Lift(one); if (fingers == 2) b.Hand.Lift(two); Run(0.8); return sum;
            }
            foreach (var seconds in new[] { 0.3, 0.45, 0.6 }) { var thrown = Go(50, seconds, 0.7f, 2).x; Assert.That(thrown, Is.InRange(140f, 260f), $"{seconds} s"); Console.WriteLine($"{fps} fps, {seconds} s: {thrown:0} degrees"); }
            var slow = Go(40, 0.8, 1f, 2); var longer = Go(40, 0.3, 1f, 2); Console.WriteLine($"stopped first: {slow.x:0} in 0.8 s, {longer.x:0} in 0.3 s"); Assert.That(slow.x, Is.InRange(60f, 170f)); Assert.That(Go(40, 0.3, 0.7f, 1).magnitude, Is.LessThan(0.5f)); Assert.That(Go(-40, 0.3, 0.7f, 2).x, Is.LessThan(-100f));
        }
    }
}
