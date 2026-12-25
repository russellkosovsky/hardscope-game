using NUnit.Framework;

namespace Hardscope
{
    public class BossRulesTests
    {
        [Test] public void No_blow_kills_from_full_health_two_hurt_and_three_put_down()
        {
            foreach (var blow in new[] { BossRules.Blow, BossRules.Hard }) { Assert.Less(2 * blow, ZmRules.PlayerHealth); Assert.GreaterOrEqual(3 * blow, ZmRules.PlayerHealth); }
            Assert.Less(BossRules.Grasp, BossRules.Blow); Assert.GreaterOrEqual(BossRules.LeastWarning, 0.7f);
        }

        [Test] public void Health_grows_with_the_round_but_slower_than_the_dead()
        {
            foreach (var k in new[] { UndeadKind.Butler, UndeadKind.Gardener, UndeadKind.General })
                for (var r = 9; r < 28; r++) { Assert.GreaterOrEqual(BossRules.Health(k, r + 1), BossRules.Health(k, r)); if (r >= 10) Assert.Less(BossRules.Health(k, r + 1) / BossRules.Health(k, r), ZmRules.Health(r + 1) / ZmRules.Health(r)); }
        }

        [Test] public void What_kills_the_others_takes_a_share()
        {
            Assert.That(BossRules.Share(new DamageInfo { Flags = ShotFlags.Ash, Type = DamageType.Fire, Amount = 1e7f }, false), Is.InRange(0.08f, 0.2f)); Assert.That(BossRules.Share(new DamageInfo { Type = DamageType.Electric }, false), Is.InRange(0.004f, 0.02f)); Assert.That(BossRules.Share(new DamageInfo { Type = DamageType.Bullet, Amount = 1e6f }, true), Is.InRange(0.005f, 0.02f)); Assert.Less(BossRules.Share(new DamageInfo { Type = DamageType.Bullet, Amount = 40f }, false), 0f);
        }

        [Test] public void Every_fifth_round_one_of_them_by_turns_and_later_both()
        {
            for (var r = 1; r < 60; r++) { var (b, g) = BossRules.Due(r); var slot = r >= 7 && (r - 7) % 5 == 0; Assert.AreEqual(slot, b || g, "round " + r); if (r >= 27) Assert.AreEqual(b, g); else Assert.IsFalse(b && g); }
            Assert.IsTrue(BossRules.Due(7).butler && BossRules.Due(12).gardener && BossRules.Due(17).butler && BossRules.Due(22).gardener);
        }
    }
}
