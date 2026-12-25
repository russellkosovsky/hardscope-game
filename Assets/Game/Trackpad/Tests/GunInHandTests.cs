using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The real guns at the real trigger, plain and out of the Forge. Weapon data needs Unity, so these do not run in Tools/quicktest.</summary>
    public class GunInHandTests
    {
        static IEnumerable<WeaponDef> Guns => WeaponCatalog.Instance.weapons.Where(w => w && w.weaponClass != WeaponClass.Melee);
        static Bench Hold(TrackpadScheme scheme, WeaponDef gun, bool forged, out int finger)
        {
            var b = new Bench(1, h => h.ClickAt = 9999); b.Aim.Scheme = scheme; b.Aim.Trigger.Firmness = 2; TrackpadService.Fit(b.Aim.Trigger, gun, forged); finger = b.Hand.Land(new Vector2(78, 55)); b.Run(0.4); return b;
        }

        [Test] public void AForgeGunPullsHeavierByItsOwnFeel()
        {
            foreach (var g in Guns)
            {
                var plain = Hold(TrackpadScheme.TwoFinger, g, false, out _).Aim.Trigger; var forged = Hold(TrackpadScheme.TwoFinger, g, true, out _).Aim.Trigger; TestContext.Out.WriteLine($"{g.id,-8} fires at {plain.FirePoint:0.0}, forged at {forged.FirePoint:0.0}; resets at {plain.FireRelease:0.0}, forged at {forged.FireRelease:0.0}");
                Assert.AreEqual((g.triggerWeight, g.triggerReset), (plain.GunWeight, plain.GunReset), g.id); Assert.AreEqual((g.Feel(true).Weight, g.Feel(true).Reset), (forged.GunWeight, forged.GunReset), g.id); Assert.AreEqual(g.Feel(true).Weight / g.triggerWeight, forged.FirePoint / plain.FirePoint, 0.01f, g.id);
            }
        }
        [Test] public void WithoutAGunThePlayersOwnPointCounts([Values] bool upgraded) { var t = new ForceTrigger { GunWeight = 1.4f, GunReset = 0.4f }; TrackpadService.Fit(t, null, upgraded); Assert.AreEqual((1f, 0f), (t.GunWeight, t.GunReset)); }

        /// <summary>Every plain gun for every forged one and back, while the finger holds on.</summary>
        [Test] public void SwappingWithTheForgeUnderAHeldPressIsSmooth([Values(TrackpadScheme.TwoFinger, TrackpadScheme.Squeeze)] TrackpadScheme scheme, [Values] bool firing)
        {
            if (scheme == TrackpadScheme.TwoFinger && !firing) return;
            foreach (var from in Guns) foreach (var to in Guns) foreach (var forge in new[] { true, false })
            {
                var name = $"{(forge ? "" : "forged ")}{from.id} to {(forge ? "forged " : "")}{to.id}"; var b = Hold(scheme, from, !forge, out var f); var t = b.Aim.Trigger; b.Hand.Press(f, firing ? t.FirePoint * 1.3f : (t.AimPoint + t.FireRelease) * 0.5f); b.Run(0.25); var shots = firing ? 1 : 0; bool Holds() => firing ? b.Aim.FireHeld : b.Aim.AimHeld && !b.Aim.FireHeld; Assert.IsTrue(Holds(), name + ": before");
                TrackpadService.Fit(t, to, forge); var smooth = true; b.Run(0.5, () => smooth &= Holds()); Assert.IsTrue(smooth && b.Shots == shots, $"{name}: fired {b.Shots} times, kept hold: {smooth}"); b.Hand.Release(); b.Run(0.15); Assert.IsFalse(b.Aim.FireHeld || b.Aim.AimHeld, name + ": lets go"); b.Run(0.2); Assert.AreEqual(shots, b.Shots, name); Assert.AreEqual(to.Feel(forge).Weight / from.Feel(!forge).Weight, t.FirePoint / Hold(scheme, from, !forge, out _).Aim.Trigger.FirePoint, 0.01f, name + ": weight of the next press");
            }
        }
    }
}
