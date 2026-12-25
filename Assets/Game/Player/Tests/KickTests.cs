using NUnit.Framework;

namespace Hardscope
{
    /// <summary>How hard the player module asks the pad to hit. What the gun itself adds, plain or forged, is the haptics engine's part.</summary>
    public class KickTests
    {
        [Test] public void AForgeShotIsNotBoostedHere([Values(HapticKind.Shot, HapticKind.ShotHeavy)] HapticKind shot, [Values] bool upgraded) => Assert.AreEqual(0.8f, PlayerWeapons.Force(shot, 0.8f, upgraded));
        [Test] public void AForgeGunWorksAQuarterHarder([Values(HapticKind.Reload, HapticKind.Rechamber, HapticKind.DryFire)] HapticKind kind) { Assert.AreEqual(0.5f, PlayerWeapons.Force(kind, 0.5f, false)); Assert.AreEqual(0.625f, PlayerWeapons.Force(kind, 0.5f, true), 1e-5f); Assert.AreEqual(1f, PlayerWeapons.Force(kind, 0.9f, true)); }
    }
}
