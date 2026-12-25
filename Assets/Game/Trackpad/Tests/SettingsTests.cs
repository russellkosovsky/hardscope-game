using NUnit.Framework;

namespace Hardscope
{
    public class SettingsTests
    {
        /// <summary>Each setting is moved off its default and has to arrive where the hand is read. Six of them once did not.</summary>
        [Test] public void EverySettingReachesTheEngine()
        {
            var a = new AimEngine(); var d = new SettingsData { trackpadScheme = TrackpadScheme.Toggle, trackpadSpeed = 2, trackpadPrecision = 1.5f, trackpadEdgeGlide = false, trackpadCoast = false, trackpadFlick = 2, trackpadSteadyPress = false, trackpadTapToFire = true, trackpadFirmness = 4, trackpadFireForce = 51, trackpadReleaseForce = 27, trackpadPressForce = 66, trackpadAimFirmness = 4, trackpadAimForce = 21, trackpadAimReleaseForce = 11 }; TrackpadService.Configure(a, d, true); var t = a.Trigger;
            Assert.AreEqual(TrackpadScheme.Toggle, a.Scheme); Assert.AreEqual(2, a.Speed); Assert.AreEqual(1.5f, a.Precision); Assert.IsFalse(a.EdgeGlide); Assert.IsFalse(a.Coast); Assert.AreEqual(2, a.Flick); Assert.IsFalse(a.SteadyPress); Assert.IsTrue(a.TapToFire);
            Assert.AreEqual(4, t.Firmness); Assert.AreEqual(51, t.CustomFire); Assert.AreEqual(27, t.CustomRelease); Assert.AreEqual(66, t.HandGives); Assert.AreEqual(4, t.AimFirmness); Assert.AreEqual(21, t.CustomAim); Assert.AreEqual(11, t.CustomAimRelease); Assert.AreEqual(51, t.FirePoint, 0.01f); Assert.AreEqual(27, t.FireRelease, 0.01f);
        }
        [Test] public void SpeedTurnsFaster() { float Turn(float speed) { var b = new Bench(); TrackpadService.Configure(b.Aim, new SettingsData { trackpadSpeed = speed }, true); var f = b.Hand.Land(new UnityEngine.Vector2(60, 55)); b.Run(0.2); b.View = default; b.Swipe(f, new UnityEngine.Vector2(20, 0), 0.2); b.Run(0.1); return b.View.x; } Assert.AreEqual(2, Turn(2) / Turn(1), 0.05f); }
        [Test] public void SqueezeNeedsForce() { var a = new AimEngine(); TrackpadService.Configure(a, new SettingsData { trackpadScheme = TrackpadScheme.Squeeze }, false); Assert.AreEqual(TrackpadScheme.TwoFinger, a.Scheme); }
    }
}
