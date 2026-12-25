using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A class on its way from one Mac to another.</summary>
    public class NetMatchTests
    {
        static Loadout Kit() => new() { primary = "longbow", secondary = "p9", lethal = LethalType.Sticky, tactical = TacticalType.Smoke, perks = { "swift", "ghost", "steady" }, primaryGear = new GunSetup { muzzle = "suppressor", magazine = "extended", camo = "gold" }, secondaryGear = new GunSetup { muzzle = "brake" } };
        static NetReader Read(NetWriter w, int length) => new NetReader().Set(w.Buffer, 0, length);

        [Test] public void AClassArrivesAsItWasSent()
        {
            var w = new NetWriter(); NetMatch.Write(w, Kit()); var r = Read(w, w.Length); var l = NetMatch.ReadLoadout(r); var k = Kit(); k.name = l.name;
            Assert.IsFalse(r.Bad); Assert.AreEqual(0, r.Left); Assert.AreEqual(JsonUtility.ToJson(k), JsonUtility.ToJson(l)); Assert.Less(w.Length, 128);
        }
        [Test] public void ACutMessageIsBadAndNeverThrows()
        {
            var w = new NetWriter(); NetMatch.Write(w, Kit()); for (var n = 0; n < w.Length; n++) { var r = Read(w, n); var l = NetMatch.ReadLoadout(r); Assert.IsTrue(r.Bad, n + " bytes"); Assert.IsNotNull(l.primaryGear); }
        }
        [Test] public void NonsenseLeavesAGunInTheHands()
        {
            var k = Kit(); k.primary = "banana"; k.secondary = "stone"; k.perks = null; k.primaryGear = null; k.lethal = (LethalType)77; k.tactical = (TacticalType)99; var w = new NetWriter(); NetMatch.Write(w, k); var r = Read(w, w.Length); var l = NetMatch.ReadLoadout(r);
            Assert.IsFalse(r.Bad); Assert.AreEqual("carbine", l.primary); Assert.AreEqual("", l.secondary); Assert.AreEqual(LethalType.None, l.lethal); Assert.AreEqual(TacticalType.None, l.tactical); Assert.AreEqual(0, l.perks.Count);
        }
        [Test] public void NoiseIsReadWithoutHarm()
        {
            var rnd = new System.Random(5); var b = new byte[200]; for (var n = 0; n < 500; n++) { rnd.NextBytes(b); var l = NetMatch.ReadLoadout(new NetReader().Set(b, 0, rnd.Next(200))); Assert.LessOrEqual(l.perks.Count, 8); Assert.IsTrue(Arsenal.Known(l.primary)); }
        }
        [Test] public void OnlyRealGunsAreKnown() { Assert.IsTrue(Arsenal.Known("carbine")); Assert.IsFalse(Arsenal.Known("")); Assert.IsFalse(Arsenal.Known(null)); Assert.IsFalse(Arsenal.Known("banana")); }
    }
}
