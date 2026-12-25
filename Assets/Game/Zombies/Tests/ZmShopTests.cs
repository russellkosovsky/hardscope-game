using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope.Tests
{
    public class ZmShopTests
    {
        [Test] public void OnlyTheWhiteHouseHoldsTheArcBack()
        {
            var arc = WeaponCatalog.Get("arc"); var ak = WeaponCatalog.Get("ak"); var old = ZmSheet.For("ZM_Blackridge").shop; Assert.AreEqual(0f, old.arcHands); for (var step = 0; step < 3; step++) { Assert.AreEqual(1f, old.Forged(arc, step)); Assert.AreEqual(1f, ZmSheet.For("ZM_WhiteHouse").shop.Forged(ak, step)); }
            var shop = ZmSheet.For("ZM_WhiteHouse").shop; Assert.AreEqual(1f, shop.Forged(arc, 0)); Assert.AreEqual(1.25f, shop.Forged(arc, 1) * arc.forgeDamageMul, 1e-4f); Assert.AreEqual(1.5f, shop.Forged(arc, 2) * arc.forgeDamageMul * Tempering.Damage, 1e-4f); Assert.That(shop.arcHands, Is.InRange(0.5f, Tempering.ArcKeeps));
        }
        [Test] public void AMapThatSaysNothingSellsAsBlackridgeAlwaysDid()
        {
            foreach (var s in new[] { ZmSheet.For("ZM_Blackridge").shop, new ZmShop() })
            {
                Assert.IsEmpty(s.walls); Assert.IsEmpty(s.force); Assert.IsFalse(s.crateLearns); Assert.AreEqual(0, s.forgeAgainFrom); Assert.AreEqual("", s.locker);
                foreach (var g in WeaponCatalog.Instance.weapons) if (g.wallCost > 0) { Assert.AreEqual(Mathf.Max(50, g.wallCost / 2 / 10 * 10), s.Ammo(g, 0, g.wallCost), g.id); Assert.AreEqual(g.zombiesDamageMul, ZmSheet.For("ZM_Blackridge").Against(g), g.id); }
                Assert.AreEqual(4500, s.Ammo(WeaponCatalog.Get("ak"), 1, 1400));
            }
        }
        [Test] public void EveryGunOfTheWhiteHouseHasItsPlace()
        {
            var sheet = ZmSheet.For("ZM_WhiteHouse"); var s = sheet.shop; Assert.AreEqual(12, s.walls.Length); foreach (var w in s.walls) { Assert.IsTrue(w.gun == "frag" || WeaponCatalog.Get(w.gun), w.gun); var (at, _) = ZmShop.Place(w.at); Assert.AreEqual(w.zone, sheet.ZoneAt(new Vector3(at.x, at.y - 1.3f, at.z) + Quaternion.Euler(0, ZmShop.Place(w.at).yaw, 0) * Vector3.forward, ""), w.gun); }
            foreach (var f in s.force) Assert.IsTrue(WeaponCatalog.Get(f.gun), f.gun); foreach (var wonder in new[] { "arc", "inferno", "gl6" }) Assert.IsNull(s.Of(wonder), wonder + " is only in the crate"); Assert.Less(s.forgedAmmo, s.temperedAmmo);
        }
        /// <summary>For somebody who has never played this: every gun that hangs on a wall has its sign, every figure of its price is there, and the crate's light exists.</summary>
        [Test] public void TheWhiteHouseSaysWhatItSells()
        {
            var s = ZmSheet.For("ZM_WhiteHouse").shop; Assert.IsTrue(s.signs); Assert.IsTrue(ZmArt.Material("Figures"), "the figures of the prices"); foreach (var w in s.walls) if (w.look != "cage") Assert.IsTrue(ZmArt.Find("Sign_" + w.gun), "no sign for " + w.gun);
            foreach (var id in new[] { s.crateLight, new ZmShop().crateLight, "zm/engine_smoke", "zm/vault_dust" }) Assert.IsTrue(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Vfx/Prefabs/P_{id.Replace('/', '_')}.prefab"), id);
            var wall = new GameObject("Wall").transform; try { Assert.IsTrue(ZmSign.Draw("ak", 2750, wall, false)); var price = wall.Find("Sign_ak/Price").GetComponent<MeshFilter>().sharedMesh; Assert.AreEqual(16, price.vertexCount, "four figures"); Assert.Greater(price.bounds.size.x, 0.3f); } finally { Object.DestroyImmediate(wall.gameObject); }
        }
        /// <summary>Where the power is and where a door leads: told in the White House, and Blackridge says what it always said.</summary>
        [Test] public void OnlyTheWhiteHouseTellsWhereThePowerIs()
        {
            var old = ZmSheet.For("ZM_Blackridge"); Assert.AreEqual("", old.power.where); Assert.AreEqual("The machines are awake", old.power.news); Assert.IsFalse(old.power.engine); Assert.AreEqual((0.4f, 0.36f, 10f, 0.3f, 0.45f, 1.5f), (old.power.dark, old.power.left, old.power.reach, old.power.lifts, old.power.first, old.power.tells)); Assert.IsFalse(old.shop.signs); Assert.AreEqual("zm/box_light", old.shop.crateLight);
            var house = ZmSheet.For("ZM_WhiteHouse"); StringAssert.Contains("bunker", house.power.where); Assert.IsTrue(house.power.engine); Assert.Greater(house.power.first, ZmGenerator.Catches, "the engine catches before the first lamp");
            foreach (var a in house.areas) if (a.zone is "oath" or "vault") Assert.IsTrue(string.IsNullOrEmpty(a.name), a.zone + " is a secret"); else Assert.IsFalse(string.IsNullOrEmpty(a.name), a.zone);
        }
        [Test] public void TheCrateOnlyGetsBetter()
        {
            for (var tier = 0; tier < 4; tier++) Assert.AreEqual(1f, ZmRules.CrateWeight(tier, 0f), 1e-4f, "at the start every gun has its own weight");
            Assert.AreEqual(0f, ZmRules.CrateLuck(1, 0f)); Assert.AreEqual(1f, ZmRules.CrateLuck(20, 1f), 1e-4f); Assert.Greater(ZmRules.CrateLuck(8, 0.5f), ZmRules.CrateLuck(7, 0.5f)); Assert.Greater(ZmRules.CrateLuck(8, 0.6f), ZmRules.CrateLuck(8, 0.5f)); Assert.Greater(ZmRules.CrateWeight(3, 1f), ZmRules.CrateWeight(0, 1f) * 10f);
        }
        [Test] public void TwiceForgedIsTheSameGunWithTwiceTheDamage()
        {
            foreach (var g in WeaponCatalog.Instance.weapons.Where(g => g.weaponClass != WeaponClass.Melee)) foreach (var t in new[] { Temper.Fire, Temper.Lightning, Temper.Frost, Temper.Burst })
            {
                var d = Tempering.Forge(g, t); Assert.AreEqual(g.id, d.id); Assert.AreEqual(g.forgeDamageMul * 2f, d.forgeDamageMul, 1e-3f); Assert.AreEqual(t, d.temper); Assert.AreNotEqual(g.forgeName, d.forgeName, g.id); Assert.AreSame(d, Tempering.Forge(g, t)); Assert.AreEqual(d.forgeDamageMul, Tempering.Forge(d, Temper.Fire).forgeDamageMul, 1e-3f, "another effect, not twice again"); Assert.AreEqual(Temper.None, g.temper);
            }
        }
        [Test] public void AnotherEffectIsNeverTheOneItHas()
        {
            for (var i = 0; i < 400; i++) foreach (var had in new[] { Temper.None, Temper.Fire, Temper.Lightning, Temper.Frost, Temper.Burst }) { var t = ZmTempers.Draw(had); Assert.AreNotEqual(had, t); Assert.That((int)t, Is.InRange(1, 4)); }
        }
        [Test] public void AnEffectIsAShareOfABoss()
        {
            foreach (var type in new[] { DamageType.Fire, DamageType.Electric, DamageType.Explosion, DamageType.Gas }) Assert.That(BossRules.Share(new DamageInfo { Flags = ShotFlags.Temper, Type = type, Amount = 1e6f }, true), Is.InRange(0f, 0.002f), type.ToString());
        }
    }
}
