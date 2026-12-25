using NUnit.Framework;
using UnityEngine;
using Range = NUnit.Framework.RangeAttribute;

namespace Hardscope
{
    public class ForceTriggerTests
    {
        static readonly Vector2 Mid = new(78, 55), Beside = new(100, 58), Low = new(45, 12);
        static Bench Ready(out int finger, int firmness = 2, float weight = 34, int seed = 1) { var b = new Bench(seed, h => h.RestForce = weight); b.Aim.Trigger.Firmness = firmness; finger = b.Hand.Land(Mid); b.Run(0.4); b.View = Vector2.zero; return b; }

        [Test] public void AnyHandWeightRestsInSilence([Values(12f, 34f, 60f, 95f)] float weight, [Values(0, 2)] int firmness)
        {
            var b = new Bench(3, h => { h.RestForce = weight; h.ClickAt = 400; }); b.Aim.Trigger.Firmness = firmness;
            for (var i = 0; i < 6; i++) { var f = b.Hand.Land(Mid); b.Run(0.15); var g = b.Hand.Land(Beside); b.Run(0.3); b.Swipe(f, new Vector2(20, 3), 0.15); b.Run(0.2); b.Hand.Lift(g); b.Hand.Lift(f); b.Run(0.2); } Assert.AreEqual(0, b.Shots);
        }
        [Test] public void AnyHandWeightCanFire([Values(12f, 34f, 60f, 95f)] float weight, [Values(0, 1, 2, 3)] int firmness) { var b = Ready(out var f, firmness, weight); b.Hand.ClickAt = 400; for (var i = 0; i < 5; i++) { b.Hand.Press(f); b.Run(0.18); b.Hand.Release(); b.Run(0.25); } Assert.AreEqual(5, b.Shots); }
        [Test] public void FirmerMeansHarder()
        {
            float Needed(int firmness) { for (var force = 10f; force < 160; force += 2) { var b = Ready(out var f, firmness); b.Hand.ClickAt = 400; b.Hand.Press(f, force); b.Run(0.3); if (b.Shots > 0) return force; } return 999; }
            var last = 0f; for (var i = 0; i < 4; i++) { var n = Needed(i); TestContext.Out.WriteLine($"firmness {i}: a press of {n} above rest"); Assert.Greater(n, last + 5); last = n; } Assert.Less(last, 95);
        }
        [Test] public void ALightPressFiresWithoutTheSystemClick() { var b = Ready(out var f, 1); b.Hand.Press(f, 50); b.Run(0.3); Assert.AreEqual(1, b.Shots); Assert.IsFalse(b.Hand.Pressed); Assert.IsTrue(b.Aim.FireHeld); b.Hand.Release(); b.Run(0.1); Assert.IsFalse(b.Aim.FireHeld); }
        [Test] public void FirmWaitsForAFullPress() { var b = Ready(out var f, 3); b.Hand.Press(f, 50); b.Run(0.4); Assert.AreEqual(0, b.Shots); b.Hand.Press(f, 110); b.Run(0.2); Assert.AreEqual(1, b.Shots); }
        [Test] public void SlowPressesCount([Values(0.25f, 0.5f)] float seconds) { var b = Ready(out var f); b.Hand.PressTime = seconds; b.Hand.Press(f); b.Run(seconds + 0.1); Assert.AreEqual(1, b.Shots); }
        [Test] public void AFastPressIsCaughtOnTheWayUp()
        {
            double Delay(float time) { var b = Ready(out var f); b.Fps = 240; b.Hand.PressTime = time; var t = b.Now; b.Hand.Press(f); while (b.Shots == 0 && b.Now - t < 1) b.Frame(); return b.Now - t; }
            TestContext.Out.WriteLine($"press of 70 ms fires after {Delay(0.07f) * 1000:0} ms, of 40 ms after {Delay(0.04f) * 1000:0} ms"); Assert.Less(Delay(0.07f), 0.045); Assert.Less(Delay(0.04f), 0.035);
        }
        [Test] public void DriftIsFollowed([Values(-1, 1)] int sign)
        {
            var b = Ready(out var f, 1, 50); var t0 = b.Now; b.Hand.ForceDrift = t => sign * 28 * Mathf.Sin((float)(t - t0) * 0.5f); b.Run(9); Assert.AreEqual(0, b.Shots); for (var i = 0; i < 6; i++) { b.Hand.Press(f, 70); b.Run(0.2); b.Hand.Release(); b.Run(0.6); } Assert.AreEqual(6, b.Shots);
        }
        [Test] public void AHandThatLeansInDoesNotFire() { var b = Ready(out _, 1); var t0 = b.Now; b.Hand.ForceDrift = t => 45 * Mathf.Clamp01((float)(t - t0) / 2.5f); b.Run(4); Assert.AreEqual(0, b.Shots); }
        [Test] public void ARestingThumbIsNoTriggerAndNoObstacle() { var b = Ready(out var f); b.Hand.RestForce = 85; b.Hand.LandThumb(Low); b.Run(0.8); Assert.AreEqual(0, b.Shots); b.Hand.Press(f); b.Run(0.15); Assert.AreEqual(1, b.Shots); b.Hand.Release(); b.Run(0.2); Assert.IsFalse(b.Aim.FireHeld); }
        [Test] public void RapidFireNeedsOnlyAHalfLift([Values(5, 8)] int perSecond)
        {
            var b = Ready(out var f); var half = 0.5 / perSecond; b.Hand.PressTime = 0.045f; for (var i = 0; i < 10; i++) { b.Hand.Press(f, 110); b.Run(half); b.Hand.Release(48, 0.045f); b.Run(half); } Assert.AreEqual(10, b.Shots);
        }
        [Test] public void HoldingThroughAWobbleKeepsFiring() { var b = Ready(out var f); b.Hand.Press(f, 95); b.Run(0.2); var t0 = b.Now; b.Hand.ForceDrift = t => 18 * Mathf.Sin((float)(t - t0) * 9); var broke = false; b.Run(3, () => broke |= !b.Aim.FireHeld); Assert.IsFalse(broke); Assert.AreEqual(1, b.Shots); }
        [Test] public void LearnsWhereThisPadClicks([Values(90f, 180f)] float at) { var b = Ready(out var f); b.Hand.ClickAt = at; b.Hand.PressForce = at; for (var i = 0; i < 6; i++) { b.Hand.Press(f); b.Run(0.2); b.Hand.Release(); b.Run(0.3); } Assert.AreEqual(at - 34, b.Aim.Trigger.ClickForce, 28); Assert.AreEqual(6, b.Shots); }
        [Test] public void NonsenseForceFallsBackToTheSystemClick()
        {
            var b = new Bench(1, h => { h.RestForce = 34; }); var f = b.Hand.Land(Mid); b.Run(0.3); b.Hand.ForceDrift = _ => -1000; // the sensor now says 1 whatever happens
            b.Run(0.3); for (var i = 0; i < 6; i++) { b.Hand.Press(f); b.Run(0.2); b.Hand.Release(); b.Run(0.2); } Assert.IsFalse(b.Aim.Trigger.Healthy); Assert.GreaterOrEqual(b.Shots, 3); var n = b.Shots; b.Hand.Press(f); b.Run(0.15); Assert.AreEqual(n + 1, b.Shots); Assert.IsTrue(b.Aim.FireHeld);
        }
        [Test] public void SqueezeHasTwoPointsAndHoldsTheAim()
        {
            var b = Ready(out var f); b.Aim.Scheme = TrackpadScheme.Squeeze; b.Hand.ClickAt = 400; b.Hand.Press(f, 40); b.Run(0.25); Assert.IsTrue(b.Aim.AimHeld); Assert.AreEqual(0, b.Shots); for (var i = 0; i < 4; i++) { b.Hand.Press(f, 110); b.Run(0.15); b.Hand.Release(32); b.Run(0.15); Assert.IsTrue(b.Aim.AimHeld, "aim dropped between shots"); Assert.IsFalse(b.Aim.FireHeld); } Assert.AreEqual(4, b.Shots); b.Hand.Release(); b.Run(0.12); Assert.IsFalse(b.Aim.AimHeld);
        }
        [Test] public void AlmostPressesAreCounted() { var b = Ready(out var f, 3); b.Hand.ClickAt = 400; for (var i = 0; i < 3; i++) { b.Hand.Press(f, 56); b.Run(0.2); b.Hand.Release(); b.Run(0.35); } Assert.AreEqual(0, b.Shots); Assert.AreEqual(3, b.Aim.Trigger.NearMisses); }
        [Test] public void LandingHardFires() { var b = Ready(out var f); b.Hand.Lift(f); b.Run(0.3); f = b.Hand.Land(Mid); b.Hand.PressTime = 0.03f; b.Hand.Press(f, 150); b.Run(0.12); Assert.AreEqual(1, b.Shots); }
        [Test] public void EachPressIsReported() { var b = Ready(out var f); ForceTrigger.Press p = default; var n = 0; b.Aim.Trigger.Finished += x => { p = x; n++; }; b.Hand.Press(f); b.Run(0.2); b.Hand.Release(); b.Run(0.2); Assert.AreEqual(1, n); Assert.AreEqual(34, p.Rest, 8); Assert.AreEqual(120, p.Peak, 12); Assert.That(p.Broke - p.Rise, Is.InRange(0, 0.06)); Assert.Greater(p.Click, p.Broke - 0.001); }
        [Test] public void PressStaysSteadyAtEveryFirmness([Values(0, 1, 2, 3)] int firmness, [Range(1, 5)] int seed) { var b = Ready(out var f, firmness, 34, seed); b.Hand.Press(f); b.Run(0.25); Assert.AreEqual(1, b.Shots); Assert.Less(b.ViewAtShot.magnitude, 0.12f); }
    
        // ---------------------------------------------------------------- guns
        static void Gun(Bench b, float weight, float reset = 0) { b.Aim.Trigger.GunWeight = weight; b.Aim.Trigger.GunReset = reset; }
        static float Needed(float weight, System.Action<Bench> setup = null) { for (var force = 8f; force < 200; force += 2) { var b = Ready(out var f); b.Hand.ClickAt = 400; Gun(b, weight); setup?.Invoke(b); b.Run(0.4); b.Hand.Press(f, force); b.Run(0.3); if (b.Shots > 0) return force; } return 999; }
        [Test] public void HeavyGunsNeedMore() { var light = Needed(0.8f); var normal = Needed(1); var heavy = Needed(1.5f); TestContext.Out.WriteLine($"gun 0.8: {light}, 1: {normal}, 1.5: {heavy} above rest"); Assert.Greater(normal, light + 4); Assert.Greater(heavy, normal + 12); }
        [Test] public void NoGunAsksForMoreThanTheHandGives() { void Calibrated(Bench b) { var t = b.Aim.Trigger; t.Firmness = 4; t.CustomFire = 40; t.CustomRelease = 22; t.HandGives = 50; } Assert.LessOrEqual(Needed(1.6f, Calibrated), 50); }
        [Test] public void SwappingGunsUnderAHeldPressChangesNothing([Values(0.7f, 1.6f)] float to) { var b = Ready(out var f); b.Hand.ClickAt = 400; b.Hand.Press(f, 58); b.Run(0.3); Assert.AreEqual(1, b.Shots); Gun(b, to, 0.8f); var dropped = false; b.Run(1, () => dropped |= !b.Aim.FireHeld); Assert.IsFalse(dropped); Assert.AreEqual(1, b.Shots); b.Hand.Release(); b.Run(0.3); Assert.IsFalse(b.Aim.FireHeld); Assert.AreEqual(1, b.Shots); }
        [Test] public void ALighterGunDoesNotGoOffUnderAnAlmostPress() { var b = Ready(out var f); b.Hand.ClickAt = 400; Gun(b, 1.6f); b.Run(0.4); b.Hand.Press(f, 58); b.Run(0.3); Assert.AreEqual(0, b.Shots); Gun(b, 0.7f); b.Run(1); Assert.AreEqual(0, b.Shots); b.Hand.Release(); b.Run(0.4); b.Hand.Press(f, 58); b.Run(0.2); Assert.AreEqual(1, b.Shots); }
        [Test] public void SqueezeKeepsItsGapWithAnyGun([Values(0.7f, 1f, 1.6f)] float weight) { var b = Ready(out _); b.Aim.Scheme = TrackpadScheme.Squeeze; Gun(b, weight); b.Run(0.6); var t = b.Aim.Trigger; Assert.Less(t.AimPoint, t.FirePoint * 0.61f); Assert.Less(t.AimRelease, t.AimPoint); Assert.That(t.FireRelease, Is.InRange(t.AimPoint, t.FirePoint * 0.9f)); }
        [Test] public void AShortResetTapsFaster() { int Taps(float reset) { var b = Ready(out var f); Gun(b, 1, reset); b.Hand.ClickAt = 400; b.Hand.PressTime = 0.03f; for (var i = 0; i < 10; i++) { b.Hand.Press(f, 60); b.Run(0.1); b.Hand.Release(34, 0.06f); b.Run(0.1); } return b.Shots; } Assert.AreEqual(10, Taps(0.75f)); Assert.Less(Taps(0.4f), 5); }

        // ---------------------------------------------------------------- a gun from the Forge and a plain one change places under a finger that presses
        /// <summary>Weight, weight out of the Forge and reset, as in docs/HAPTICS_WEAPONS.md.</summary>
        static readonly (string id, float plain, float forged, float reset)[] Guns = { ("warden", 0.75f, 0.7875f, 0.68f), ("smg9", 0.85f, 0.8925f, 0.69f), ("p9", 1f, 1.05f, 0.62f), ("ak", 1.1f, 1.155f, 0.52f), ("lmg", 1.15f, 1.2f, 0.45f), ("r357", 1.42f, 1.491f, 0.45f) };
        static Bench With(TrackpadScheme scheme, float weight, float reset, out int finger) { var b = Ready(out finger); b.Hand.ClickAt = 9999; b.Aim.Scheme = scheme; Gun(b, weight, reset); b.Run(0.4); return b; }
        static void Swaps(System.Action<string, float, float, float, float> each) { foreach (var a in Guns) foreach (var c in Guns) { each($"{a.id} to forged {c.id}", a.plain, a.reset, c.forged, c.reset); each($"forged {a.id} to {c.id}", a.forged, a.reset, c.plain, c.reset); } }

        /// <summary>However hard the finger still presses, the swap alone does nothing to a gun that is firing. Letting go works as before.</summary>
        [Test] public void ASwapNeverStopsAHeldTrigger([Values(TrackpadScheme.TwoFinger, TrackpadScheme.Squeeze)] TrackpadScheme scheme, [Values(0.2f, 0.6f, 1f)] float grip) => Swaps((name, w0, r0, w1, r1) =>
        {
            var b = With(scheme, w0, r0, out var f); var t = b.Aim.Trigger; float full = t.FirePoint * 1.4f, low = t.FireRelease + 4; b.Hand.Press(f, full); b.Run(0.2); b.Hand.Release(Mathf.Lerp(low, full, grip), 0.4f); b.Run(0.5); Assert.IsTrue(b.Aim.FireHeld, name + ": held before the swap");
            Gun(b, w1, r1); var dropped = false; b.Run(0.8, () => dropped |= !b.Aim.FireHeld); Assert.IsFalse(dropped, name + ": let go by itself"); Assert.AreEqual(1, b.Shots, name + ": fired by itself"); b.Hand.Release(); b.Run(0.12); Assert.IsFalse(b.Aim.FireHeld, name + ": did not let go"); b.Run(0.3); Assert.AreEqual(1, b.Shots, name);
        });
        /// <summary>A quick half lift lets go of a gun with a short reset. A finger that holds on to a deep one and shifts its weight must not be taken for that because another gun came up meanwhile.</summary>
        [Test] public void AShiftOfWeightAfterTheSwapDoesNotStopAHeldTrigger() => Swaps((name, w0, r0, w1, r1) =>
        {
            if (r0 > 0.5f) return; var b = With(TrackpadScheme.TwoFinger, w0, r0, out var f); var dropped = false; void Shift() { b.Hand.Release(78, 0.016f); b.Run(0.2, () => dropped |= !b.Aim.FireHeld); b.Hand.Release(90, 0.1f); b.Run(0.3, () => dropped |= !b.Aim.FireHeld); }
            b.Hand.Press(f, 120); b.Run(0.2); b.Hand.Release(90, 0.5f); b.Run(0.7); Shift(); Assert.IsFalse(dropped, name + ": before the swap"); Gun(b, w1, r1); b.Run(0.4); Shift(); Assert.IsFalse(dropped, name); Assert.AreEqual(1, b.Shots, name);
        });
        /// <summary>Squeeze: the sights stay up through the swap, and as soon as the finger rests where one aims with the new gun, that gun's own trigger is in charge: just short of its point nothing happens, just past it one shot.</summary>
        [Test] public void AHeldAimGetsTheNewGunsTrigger([Values(0.1f, 0.5f, 0.85f)] float grip) => Swaps((name, w0, r0, w1, r1) =>
        {
            var own = With(TrackpadScheme.Squeeze, w1, r1, out _).Aim.Trigger; var b = With(TrackpadScheme.Squeeze, w0, r0, out var f); var t = b.Aim.Trigger; b.Hand.Press(f, t.AimPoint * 1.2f); b.Run(0.2); b.Hand.Release(Mathf.Lerp(t.AimRelease + 3, t.FirePoint - 3, grip), 0.2f); b.Run(0.3); Assert.IsTrue(b.Aim.AimHeld, name + ": aims before the swap"); Assert.AreEqual(0, b.Shots, name);
            var lost = false; void Watch() => lost |= !b.Aim.AimHeld; Gun(b, w1, r1); b.Run(0.6, Watch); Assert.IsFalse(lost, name + ": sights dropped by themselves"); Assert.AreEqual(0, b.Shots, name + ": fired by itself");
            b.Hand.Release(own.AimPoint * 1.1f, 0.15f); b.Run(0.3, Watch); Assert.AreEqual(own.FirePoint, t.FirePoint, 0.5f, name + ": press point"); Assert.AreEqual(own.FireRelease, t.FireRelease, 0.5f, name + ": release point");
            b.Hand.Press(f, own.FirePoint * 0.88f); b.Run(0.3, Watch); Assert.AreEqual(0, b.Shots, name + ": too light"); b.Hand.Press(f, own.FirePoint * 1.2f); b.Run(0.2, Watch); Assert.AreEqual(1, b.Shots, name + ": fires at its own point"); b.Hand.Release(own.AimPoint * 1.1f); b.Run(0.2, Watch); Assert.IsFalse(b.Aim.FireHeld, name); Assert.IsFalse(lost, name + ": sights stay up");
        });

        [Test] public void SqueezeAutomaticStopsWhenTheFingerEases([Values(18f, 34f, 80f)] float weight, [Range(1, 4)] int seed)
        {
            var b = Ready(out var f, weight < 20 ? 1 : 2, weight, seed); b.Aim.Scheme = TrackpadScheme.Squeeze; b.Run(0.3); for (var i = 0; i < 5; i++) { var t0 = b.Now; b.Hand.ForceDrift = t => 9 * UnityEngine.Mathf.Sin((float)(t - t0) * 11); b.Hand.Press(f, b.Aim.Trigger.FirePoint * (1.35f + 0.3f * i)); b.Run(0.3); Assert.IsTrue(b.Aim.FireHeld, "firing"); var gap = false; b.Run(0.8, () => gap |= !b.Aim.FireHeld); Assert.IsFalse(gap, "kept firing"); b.Hand.Release(); b.Run(0.09); Assert.IsFalse(b.Aim.FireHeld, "stopped"); var n = b.Shots; b.Run(0.4); Assert.AreEqual(n, b.Shots); Assert.IsFalse(b.Aim.FireHeld); b.Hand.ForceDrift = null; b.Run(0.2); }
        }

        /// <summary>A hand that swipes, grips again, brings a thumb and leans in and out, but never presses.</summary>
        static int Fidget(TrackpadScheme scheme, float weight, int firmness, float click, int seed, double seconds = 14)
        {
            var b = Ready(out var f, firmness, weight, seed); b.Hand.Noise = 0.02f; b.Hand.ClickAt = 9999; b.Aim.Scheme = scheme; b.Aim.Trigger.ClickForce = click; var r = new System.Random(seed); float R(float a, float c) => Mathf.Lerp(a, c, (float)r.NextDouble()); var t0 = b.Now; b.Hand.ForceDrift = t => 8 * Mathf.Sin((float)(t - t0) * 1.7f) + 5 * Mathf.Sin((float)(t - t0) * 6.1f); var thumb = 0;
            for (var i = 0; b.Now - t0 < seconds; i++) { b.Swipe(f, new Vector2((i % 2 == 0 ? 1 : -1) * R(15, 45), R(-8, 8)), R(0.12f, 0.3f)); b.Run(R(0.05f, 0.5f)); if (i % 4 == 1) { if (thumb == 0) thumb = b.Hand.LandThumb(new Vector2(44, 13)); else { b.Hand.Lift(thumb); thumb = 0; } } if (i % 5 == 2) { b.Hand.Lift(f); b.Run(0.09); f = b.Hand.Land(Mid); } }
            return b.Shots;
        }
        [Test] public void AFidgetingHandFiresNothing([Values(TrackpadScheme.TwoFinger, TrackpadScheme.Squeeze)] TrackpadScheme scheme, [Values(8f, 18f, 34f, 80f)] float weight, [Values(50f, 75f, 90f)] float click)
        {
            for (var seed = 1; seed <= 6; seed++) for (var firmness = click < 60 ? 1 : 0; firmness < 3; firmness++) Assert.AreEqual(0, Fidget(scheme, weight, firmness, click, seed), $"firmness {firmness}, seed {seed}");
        }
        [Test] public void ALightTriggerStillTakesASlowPress([Values(0.25f, 0.5f, 0.8f)] float seconds, [Values(0, 1)] int firmness) { var b = Ready(out var f, firmness, 18); b.Hand.ClickAt = 9999; for (var i = 0; i < 4; i++) { b.Hand.PressTime = seconds; b.Hand.Press(f, 48); b.Run(seconds + 0.1); Assert.AreEqual(i + 1, b.Shots); b.Hand.Release(); b.Run(0.3); } }

        // ---------------------------------------------------------------- our own motor
        [Test] public void OurMotorNeitherFiresNorDropsNorSteers([Range(1, 4)] int seed)
        {
            var b = Ready(out var f, 1, 34, seed); bool Run(double t) => (t % 0.08) < 0.035; b.Hand.Motor = Run; b.Aim.Shaking = Run; b.Run(4); Assert.AreEqual(0, b.Shots, "fired by its own shaking"); Assert.Less(b.View.magnitude, 0.6f, "steered by its own shaking");
            b.Hand.Press(f, 70); b.Run(0.2); var dropped = false; b.Run(4, () => dropped |= !b.Aim.FireHeld); Assert.IsFalse(dropped, "let go by its own shaking"); Assert.AreEqual(1, b.Shots); b.Hand.Release(); b.Run(0.12); Assert.IsFalse(b.Aim.FireHeld);
        }
        [Test] public void ShakingDoesNotSlowARealPress()
        {
            double Mean(bool shake) { var sum = 0.0; for (var s = 1; s <= 30; s++) { var b = Ready(out var f, 2, 34, s); b.Fps = 240; if (shake) { b.Hand.Motor = _ => true; b.Aim.Shaking = _ => true; } b.Run(0.2); var n = b.Shots; var t = b.Now; b.Hand.Press(f); while (b.Shots == n && b.Now - t < 0.3) b.Frame(); sum += b.Now - t; } return sum / 30; }
            var calm = Mean(false); var shaken = Mean(true); TestContext.Out.WriteLine($"press to shot: calm {calm * 1000:0.0} ms, motor running {shaken * 1000:0.0} ms"); Assert.Less(shaken - calm, 0.009);
        }

        // ---------------------------------------------------------------- with the Mac's click silenced
        [Test] public void SilencedClickTeachesNothingAndIsNotNeeded([Values(true, false)] bool eventsStillCome) { var b = Ready(out var f); b.Aim.Trigger.ClickForce = 80; b.Aim.Trigger.Silenced = true; if (!eventsStillCome) b.Hand.ClickAt = 9999; for (var i = 0; i < 20; i++) { b.Hand.PressTime = 0.04f + 0.01f * i; b.Hand.Press(f, 60 + 5 * i); b.Run(0.35); b.Hand.Release(); b.Run(0.2); } Assert.AreEqual(20, b.Shots); Assert.AreEqual(80, b.Aim.Trigger.ClickForce); Assert.AreEqual(0, b.Aim.Trigger.RescuedSilently); }
        [Test] public void ASensorThatGoesMuteIsNoticedWithoutTheClick() { var b = Ready(out _); b.Aim.Trigger.Silenced = true; b.Hand.ClickAt = 9999; Assert.IsTrue(b.Aim.Trigger.Healthy); b.Hand.ForceDrift = _ => -1000; b.Run(0.8); Assert.IsFalse(b.Aim.Trigger.Healthy, "then the service gives the click back"); b.Hand.ForceDrift = null; b.Run(0.2); Assert.IsTrue(b.Aim.Trigger.Healthy); }
    }
}
