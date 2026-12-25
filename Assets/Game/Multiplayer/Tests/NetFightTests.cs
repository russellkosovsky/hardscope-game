using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A hit on its way, and what the host thinks possible.</summary>
    public class NetFightTests
    {
        static NetReader Read(NetWriter w, int length) => new NetReader().Set(w.Buffer, 0, length);
        static NetHit Hit() => new() { Victim = 34, Attacker = 3, Amount = 98.6f, Distance = 61.27f, Type = DamageType.Bullet, Zone = HitZone.Leg, Point = new Vector3(-31.5f, 7.25f, 22.125f), Direction = new Vector3(0.6f, -0.48f, 0.64f), Weapon = 5, Flags = ShotFlags.QuickScope | ShotFlags.Wallbang | ShotFlags.Collateral | ShotFlags.Ads, Shot = 123456 };
        static WeaponDef Gun(FireMode mode = FireMode.Auto, float rpm = 600f, float bolt = 0f, int pellets = 1) { var w = ScriptableObject.CreateInstance<WeaponDef>(); w.id = "test"; w.fireMode = mode; w.rpm = rpm; w.rechamberTime = bolt; w.pellets = pellets; w.maxPierce = 1; w.damageByRange = new[] { new DamagePoint(0f, 100f), new DamagePoint(20f, 100f), new DamagePoint(40f, 50f) }; return w; }

        [Test] public void AHitArrivesAsItWasSent()
        {
            var w = new NetWriter(); var a = Hit(); a.Write(w); var r = Read(w, w.Length); Assert.IsTrue(NetHit.Read(r, out var b)); Assert.AreEqual(0, r.Left); Assert.AreEqual(30, w.Length);
            Assert.AreEqual((a.Victim, a.Attacker, a.Type, a.Zone, a.Weapon, a.Flags, a.Shot, a.Amount), (b.Victim, b.Attacker, b.Type, b.Zone, b.Weapon, b.Flags, b.Shot, b.Amount)); Assert.AreEqual(a.Distance, b.Distance, 0.01f); Assert.Less(Vector3.Distance(a.Point, b.Point), 0.003f); Assert.Less(Vector3.Angle(a.Direction, b.Direction), 0.02f);
        }
        [Test] public void EveryTypeAndZoneSurvives() { for (var t = DamageType.Bullet; t <= DamageType.World; t++) for (var z = HitZone.Chest; z <= HitZone.Leg; z++) { var w = new NetWriter(); var a = Hit(); a.Type = t; a.Zone = z; a.Write(w); Assert.IsTrue(NetHit.Read(Read(w, w.Length), out var b)); Assert.AreEqual((t, z), (b.Type, b.Zone)); } }
        [Test] public void NobodyElsesHitIsInFirstPerson() { var w = new NetWriter(); var a = Hit(); a.Flags |= ShotFlags.FirstPerson; a.Write(w); NetHit.Read(Read(w, w.Length), out var b); Assert.AreEqual(ShotFlags.None, b.Flags & ShotFlags.FirstPerson); }
        [Test] public void ACutHitIsDropped() { var w = new NetWriter(); Hit().Write(w); for (var n = 0; n < w.Length; n++) Assert.IsFalse(NetHit.Read(Read(w, n), out _), n + " bytes"); }
        [Test] public void NoiseIsReadWithoutHarm() { var rnd = new System.Random(3); var b = new byte[64]; for (var n = 0; n < 2000; n++) { rnd.NextBytes(b); if (!NetHit.Read(new NetReader().Set(b, 0, rnd.Next(64)), out var h)) continue; Assert.IsTrue(h.Amount >= 0f && h.Type <= DamageType.World && h.Zone <= HitZone.Leg); } }

        [Test] public void AGunCanDoWhatItDoes()
        {
            var g = Gun(); foreach (var z in new[] { HitZone.Chest, HitZone.Head, HitZone.Leg }) foreach (var d in new[] { 0f, 19f, 30f, 60f }) Assert.GreaterOrEqual(ClaimCheck.Most(g, DamageType.Bullet, z, d), g.DamageAt(d) * g.ZoneMul(z));
            Assert.Less(ClaimCheck.Most(g, DamageType.Bullet, HitZone.Chest, 60f), 60f); Assert.Less(ClaimCheck.Most(g, DamageType.Bullet, HitZone.Leg, 5f), 100f); Assert.Less(ClaimCheck.Most(null, DamageType.Bullet, HitZone.Head, 5f), 1f); Assert.Greater(ClaimCheck.Most(null, DamageType.Melee, HitZone.Chest, 1f), 135f);
        }
        [Test] public void APointIsOnABodyOrNot()
        {
            var feet = new Vector3(3f, 1f, -4f); Assert.IsTrue(ClaimCheck.On(feet + new Vector3(0.3f, 1.7f, 0.2f), feet, 0f, 0f)); Assert.IsTrue(ClaimCheck.On(feet + new Vector3(1.4f, 1f, 0f), feet, 6.5f, 0f), "somebody who runs");
            Assert.IsFalse(ClaimCheck.On(feet + new Vector3(1.4f, 1f, 0f), feet, 0f, 0f)); Assert.IsFalse(ClaimCheck.On(feet + Vector3.up * 3f, feet, 9f, 0f)); Assert.IsFalse(ClaimCheck.On(feet + new Vector3(0f, 1f, 8f), feet, 9f, 0.8f));
        }
        [Test] public void ARifleHeldDownIsNeverTooFast() { var p = new ShotPace(); var g = Gun(); var no = 0; for (var i = 0; i < 300; i++) if (!p.Allow(1, i, ClaimCheck.Pace(g, DamageType.Bullet), 2, i * 0.1)) no++; Assert.AreEqual(0, no); }
        [Test] public void ALatePacketBringsSeveralAtOnce()
        {
            // Every half second a packet was lost: what was fired meanwhile comes together.
            var p = new ShotPace(); var g = Gun(); var no = 0; for (var i = 0; i < 300; i++) if (!p.Allow(1, i, ClaimCheck.Pace(g, DamageType.Bullet), 2, System.Math.Ceiling(i / 5.0) * 0.5)) no++; Assert.AreEqual(0, no);
        }
        [Test] public void ThreeTimesTooFastIsRefused() { var p = new ShotPace(); var g = Gun(); var yes = 0; for (var i = 0; i < 300; i++) if (p.Allow(1, i, ClaimCheck.Pace(g, DamageType.Bullet), 2, i * 0.1 / 3)) yes++; Assert.Less(yes, 140); Assert.Greater(yes, 90); }
        [Test] public void OnePullHasSoManyPelletsAndNoMore()
        {
            var p = new ShotPace(); var g = Gun(FireMode.Pump, 75f, 0.7f, 8); var most = ClaimCheck.Hits(g, DamageType.Bullet); Assert.AreEqual(16, most); var yes = 0; for (var i = 0; i < 40; i++) if (p.Allow(1, 7, ClaimCheck.Pace(g, DamageType.Bullet), most, 1.0)) yes++; Assert.AreEqual(most, yes);
        }
        [Test] public void AnotherGunHasItsOwnPace() { var p = new ShotPace(); var g = Gun(FireMode.Bolt, 60f, 0.85f); var pace = ClaimCheck.Pace(g, DamageType.Bullet); Assert.AreEqual(1f, pace, 0.01f); for (var i = 0; i < 3; i++) Assert.IsTrue(p.Allow(1, i, pace, 2, 1.0)); Assert.IsFalse(p.Allow(1, 3, pace, 2, 1.0)); Assert.IsTrue(p.Allow(2, 4, pace, 2, 1.0)); }

        [Test] public void EveryWeaponHasANumberOfItsOwn()
        {
            var c = WeaponCatalog.Instance; Assert.IsNotNull(c); var used = new System.Collections.Generic.HashSet<byte>(); foreach (var list in new[] { c.weapons, c.grenades }) foreach (var w in list) { if (!w) continue; var n = NetGuns.Number(w); Assert.AreNotEqual(0, n, w.id); Assert.IsTrue(used.Add(n), w.id); Assert.AreSame(w, NetGuns.Find(n)); }
            Assert.AreEqual(0, NetGuns.Number(null)); Assert.IsNull(NetGuns.Find(0)); Assert.IsNull(NetGuns.Find(199)); Assert.IsNull(NetGuns.Find(255)); foreach (var w in c.weapons) if (w) { var dressed = Gear.Fit(w, new GunSetup { camo = "gold" }); Assert.AreEqual(NetGuns.Number(w), NetGuns.Number(dressed)); }
        }
    }
}
