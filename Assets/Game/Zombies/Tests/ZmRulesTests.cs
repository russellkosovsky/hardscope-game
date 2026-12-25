using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    public class ZmRulesTests
    {
        [Test] public void CountsFollowTheDesign()
        {
            var want = new[] { 6, 8, 13, 18, 24, 27, 28, 28, 29, 33 }; for (var r = 1; r <= 10; r++) Assert.AreEqual(want[r - 1], ZmRules.Count(r), "round " + r);
            for (var r = 10; r < 60; r++) Assert.GreaterOrEqual(ZmRules.Count(r + 1), ZmRules.Count(r));
        }
        [Test] public void HealthGrowsByHundredThenTenPercent()
        {
            Assert.AreEqual(150f, ZmRules.Health(1)); Assert.AreEqual(950f, ZmRules.Health(9)); Assert.AreEqual(1045f, ZmRules.Health(10), 0.5f); Assert.AreEqual(1.1f, ZmRules.Health(25) / ZmRules.Health(24), 1e-3f);
        }
        [Test] public void NobodyRunsEarly()
        {
            for (var i = 0; i <= 100; i++) { var roll = i / 100f; for (var r = 1; r <= 3; r++) Assert.That(ZmRules.Gait(r, roll), Is.EqualTo(UndeadGait.Shamble).Or.EqualTo(UndeadGait.Walk)); for (var r = 4; r <= 6; r++) Assert.AreNotEqual(UndeadGait.Sprint, ZmRules.Gait(r, roll)); Assert.AreEqual(roll < 0.5f, ZmRules.Gait(10, roll) == UndeadGait.Sprint); if (roll < 1f) Assert.AreEqual(UndeadGait.Sprint, ZmRules.Gait(14, roll)); }
        }
        [Test] public void HoundsComeEveryFourOrFiveRounds()
        {
            var last = 0; for (var i = 0; i < 50; i++) { var next = ZmRules.NextHoundRound(last, (i % 10) / 10f); Assert.That(next - last, Is.InRange(4, 6)); last = next; }
        }
        [Test] public void DelaysShrinkButNeverVanish() { for (var r = 1; r < 80; r++) { Assert.LessOrEqual(ZmRules.SpawnDelay(r + 1), ZmRules.SpawnDelay(r)); Assert.Greater(ZmRules.SpawnDelay(r), 0.1f); } }
        [Test] public void TheQuietGrowsAndStays() { Assert.Less(ZmRules.Breather(1), ZmRules.Breather(2)); Assert.Less(ZmRules.Breather(2), ZmRules.Breather(3)); for (var r = 3; r < 60; r++) Assert.That(ZmRules.Breather(r), Is.InRange(10f, 12f)); Assert.That(ZmRules.LeadIn, Is.InRange(3f, 4f)); }
        [Test] public void JoinedZonesOpenTogether()
        {
            var z = new ZmZones(); z.Join("corridor,dining", false); z.Join("upper,dining", true); z.Open("dining"); Assert.IsTrue(z.IsOpen("corridor")); Assert.IsFalse(z.IsOpen("upper"));
            z = new ZmZones(); z.Open("upper"); z.Join("upper,dining", true); z.Join("dining, corridor", false); Assert.IsTrue(z.IsOpen("corridor")); Assert.IsTrue(z.IsOpen(""));
        }
        [Test] public void AMapWithoutASheetPlaysAsBefore()
        {
            foreach (var s in new[] { ZmSheet.For("ZM_Blackridge"), ZmSheet.For("Dev_Zombies"), new ZmSheet() })
            {
                Assert.AreEqual(24, s.maxAlive); Assert.AreEqual(ZmRules.FirstBruteRound, s.firstBrute); Assert.Less(s.firstSecondWind, 0); Assert.IsEmpty(s.kinds); Assert.IsNull(s.Clothes("ward")); Assert.AreEqual("", s.ZoneAt(Vector3.zero, "")); Assert.IsFalse(s.Has(UndeadKind.Detail));
                for (var r = 1; r < 30; r++) for (var i = 0; i < 50; i++) { Assert.AreEqual(ZmRules.Gait(r, i / 50f), s.Gait(r, i / 50f)); Assert.IsNull(s.Pick(r, "ward", 0, i / 50f)); }
            }
        }
        [Test] public void WithoutASheetNumbersAreTheOldOnes()
        {
            var s = new ZmSheet(); Assert.IsFalse(s.HasRhythm); for (var n = 1; n < 12; n++) { Assert.AreEqual(ZmRules.HoundCount(n), s.HoundCount(n)); Assert.AreEqual(ZmRules.HoundsAlive(n), s.HoundsAlive(n)); } for (var r = 1; r < 60; r++) { Assert.AreEqual(ZmRules.Count(r), s.Count(r)); Assert.AreEqual(ZmRules.Health(r), s.Health(r), ZmRules.Health(r) * 1e-5f); Assert.AreEqual(ZmRules.HoundHealth(r), s.HoundHealth(r), 0.1f); Assert.AreEqual(ZmRules.SpawnDelay(r), s.Gap(r)); Assert.AreEqual(1f, s.Hurt(r)); Assert.AreEqual(ZmSlot.Ordinary, s.SlotOf(r)); }
        }
        [Test] public void EveryRoundOfTheWhiteHouseIsHarder()
        {
            var s = ZmSheet.For("ZM_WhiteHouse"); Assert.AreEqual((1, 2, 3, 6), (s.HoundNth(6, 0), s.HoundNth(11, 0), s.HoundNth(16, 1), s.HoundNth(31, 0))); Assert.AreEqual(2, new ZmSheet().HoundNth(11, 2)); for (var n = 1; n < 12; n++) { Assert.GreaterOrEqual(s.HoundCount(n + 1), s.HoundCount(n)); Assert.That(s.HoundsAlive(n), Is.InRange(2, 12)); } for (var r = 1; r < 45; r++) { Assert.Greater(s.Health(r + 1), s.Health(r)); Assert.Greater(s.Count(r + 1), s.Count(r), "round " + (r + 1)); Assert.GreaterOrEqual(s.Hurt(r + 1), s.Hurt(r)); }
            float Runs(int r) { var n = 0; for (var i = 0; i < 100; i++) if (s.Gait(r, (i + 0.5f) / 100f) == UndeadGait.Sprint) n++; return n; }
            for (var r = 3; r < 30; r++) if (s.SlotOf(r) == ZmSlot.Meaner && r > 6) { Assert.GreaterOrEqual(Runs(r), Runs(r - 1)); Assert.Less(s.Gap(r), s.Gap(r - 1)); Assert.Greater(s.SpecialsAtOnce(r), s.SpecialsAtOnce(r - 1)); }
        }
        [Test] public void TheRhythmOfFive()
        {
            var s = ZmSheet.For("ZM_WhiteHouse"); var want = new[] { ZmSlot.Ordinary, ZmSlot.Ordinary, ZmSlot.Ordinary, ZmSlot.New, ZmSlot.Meaner, ZmSlot.Hounds, ZmSlot.Boss, ZmSlot.Ordinary, ZmSlot.New, ZmSlot.Meaner, ZmSlot.Hounds, ZmSlot.Boss, ZmSlot.Ordinary }; for (var r = 1; r <= want.Length; r++) Assert.AreEqual(want[r - 1], s.SlotOf(r), "round " + r);
            for (var r = 1; r < 60; r++) Assert.AreEqual(BossRules.Due(r) != (false, false), s.SlotOf(r) == ZmSlot.Boss, "a boss every fifth round, round " + r);
        }
        [Test] public void TheWhiteHouseKeepsItsPromises()
        {
            var s = ZmSheet.For("ZM_WhiteHouse"); Assert.AreEqual(0, s.firstSecondWind); Assert.AreEqual(0, ZmRules.Brutes(20, 9, 0f, s.firstBrute));
            for (var i = 0; i < 100; i++) { for (var r = 1; r <= 8; r++) Assert.AreNotEqual(UndeadGait.Sprint, s.Gait(r, i / 100f)); Assert.IsFalse(i >= 95 && s.Gait(17, i / 100f) == UndeadGait.Sprint); }
            foreach (var zone in new[] { "hall", "dining", "east_room", "lawn", "rose", "west_wing", "oval_office", "east_wing", "bunker", "situation", "tunnel", "vault", "upstairs", "balcony", "oath" })
            {
                var a = s.Named(zone); Assert.IsNotNull(a, zone); Assert.IsNotEmpty(a.clothes, zone); for (var r = 1; r <= 5; r++) Assert.IsNull(s.Pick(r, zone, 0, 0f), zone + " is quiet in round " + r); Assert.IsNull(s.Pick(9, zone, 2, 0f)); Assert.AreEqual(a.Kind == null ? UndeadKind.Wailer : null, s.Pick(12, zone, 3, 0f)?.Is, zone + ": no fourth in round 12 but the Wailer who roams"); Assert.IsNull(s.Pick(18, zone, 3, 0f)); if (a.Kind == null) continue;
                Assert.IsNull(s.Pick(a.Kind.from - 1, zone, 0, 0f)); Assert.AreEqual(a.Kind, s.Pick(a.Kind.from, zone, 0, 0f)); Assert.IsNull(s.Pick(20, zone, 0, 0.34f), "two in three are ordinary"); Assert.AreEqual(a.Kind, s.Pick(13, zone, 2, 0f));
            }
            // From round 10 a Wailer may come anywhere, and until round 16 the special ones more often; the pace has no step in it, neither where its table begins nor where it ends.
            Assert.IsNull(s.Pick(9, "hall", 0, 0.01f)); Assert.AreEqual(UndeadKind.Wailer, s.Pick(10, "hall", 0, 0.01f).Is); Assert.IsNull(s.Pick(12, "west_wing", 0, 0.5f)); Assert.AreEqual(UndeadKind.Detail, s.Pick(12, "west_wing", 0, 0.4f).Is); Assert.AreNotEqual(UndeadKind.Detail, s.Pick(17, "west_wing", 0, 0.32f)?.Is);
            float Fast(int r) { var n = 0f; for (var i = 0; i < 1000; i++) n += ZmRules.Speed(s.Gait(r, (i + 0.5f) / 1000f)); return n / 1000f; }
            for (var r = 6; r < 40; r++) if (s.SlotOf(r) != ZmSlot.Meaner && s.SlotOf(r + 1) != ZmSlot.Meaner) { Assert.GreaterOrEqual(Fast(r + 1), Fast(r) - 0.001f, "pace of round " + (r + 1)); Assert.Less(Fast(r + 1) - Fast(r), 0.55f, "pace of round " + (r + 1)); }
            Assert.AreEqual((6, 7, 8), (s.Of(UndeadKind.Detail).from, s.Of(UndeadKind.Burster).from, s.Of(UndeadKind.Wailer).from));
        }
        [TestCase(0, 0, 5, "hall")] [TestCase(0, 0, -7, "hall")] [TestCase(-20, 0, -5, "dining")] [TestCase(-10, 0, -6, "dining")] [TestCase(18, 0, 0, "east_room")] [TestCase(10, 2.7f, 7, "upstairs")] [TestCase(0, 5.4f, 0, "upstairs")] [TestCase(0, 5.4f, -14, "balcony")] [TestCase(0, 0, -14, "lawn")] [TestCase(14, -1.2f, -30, "lawn")]
        [TestCase(-30, -1.2f, 5, "rose")] [TestCase(-45, -1.2f, -9, "oval_office")] [TestCase(-55, -1.2f, 4, "west_wing")] [TestCase(34, -1.2f, 10, "east_wing")] [TestCase(50, -1.2f, 0, "east_wing")] [TestCase(50, -5.6f, 0, "bunker")] [TestCase(-55, -5.6f, -6, "situation")] [TestCase(20, -5.6f, -4, "tunnel")] [TestCase(0, -5.6f, 0, "vault")] [TestCase(0, -5.6f, -15, "oath")] [TestCase(12, -3f, -18, "oath")] [TestCase(8, 0, -12, "lawn")] [TestCase(56, -4f, 8, "bunker")] [TestCase(-52, -4f, 5, "situation")] [TestCase(200, 0, 0, "last")]
        public void EveryRoomKnowsItsName(float x, float y, float z, string zone) => Assert.AreEqual(zone, ZmSheet.For("ZM_WhiteHouse").ZoneAt(new Vector3(x, y + 0.1f, z), "last"));
        [Test] public void ABurstNeverKillsFromFullHealth() { Assert.Less(ZmRules.Burst(0f), ZmRules.PlayerHealth * 0.5f); Assert.AreEqual(0f, ZmRules.Burst(ZmRules.BurstReach + 0.1f)); Assert.Greater(ZmRules.Burst(1f), ZmRules.Burst(3f)); Assert.Less(ZmRules.GasDamage * ZmRules.GasFor, ZmRules.PlayerHealth); }
        [Test] public void DarkCornersTakeOnlyTheirOwn()
        {
            var p = new ZmSpawnPoint { Only = ZmSpawnPoint.Read("detail, Wailer") }; Assert.IsTrue(p.Takes(UndeadKind.Detail)); Assert.IsTrue(p.Takes(UndeadKind.Wailer)); Assert.IsFalse(p.Takes(UndeadKind.Walker)); Assert.IsFalse(p.Takes(UndeadKind.Burster)); Assert.IsFalse(p.Takes(UndeadKind.Hound));
            p.Only = ZmSpawnPoint.Read(""); Assert.IsTrue(p.Takes(UndeadKind.Walker)); Assert.IsTrue(p.Takes(UndeadKind.Detail)); Assert.IsFalse(p.Takes(UndeadKind.Hound));
        }
        [Test] public void PerksAreFoundHoweverTheyAreSpelt() { foreach (var n in new[] { "hairtrigger", "Hair Trigger", "HAIR_TRIGGER" }) { Assert.IsTrue(ZmPerks.TryFind(n, out var p)); Assert.AreEqual("hairtrigger", p.Id); } Assert.IsFalse(ZmPerks.TryFind("nonsense", out _)); }
    }
}
