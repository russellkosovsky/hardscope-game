using NUnit.Framework;

namespace Hardscope
{
    public class DreadMindTests
    {
        static readonly string[] Kinds = { "a", "b", "c" }; static readonly float[] Weights = { 1f, 1f, 1f }; static readonly int[] Places = { 1, 2, 3 };
        [Test] public void AFightIsNoTimeForFrights()
        {
            var m = new DreadMind(0f); for (var t = 0f; t < 200f; t += 0.1f) m.Feel(0.1f, t, 3f, 0f, true); Assert.Greater(m.Tension, 0.9f); Assert.IsFalse(m.Due(200f)); var due = -1f; for (var t = 200f; t < 260f && due < 0f; t += 0.1f) { m.Feel(0.1f, t, 0f, 0f, false); if (m.Due(t)) due = t; } Assert.Greater(due, 200f + DreadMind.QuietFor); Assert.Less(due, 215f);
        }
        [Test] public void NeverTheSameKindOrPlaceTwice()
        {
            var m = new DreadMind(0f); var last = ""; var place = 0; var r = new System.Random(5); for (var i = 0; i < 300; i++) { var k = m.Pick(Kinds, Weights, Places, (float)r.NextDouble()); Assert.GreaterOrEqual(k, 0); Assert.AreNotEqual(last, Kinds[k]); Assert.AreNotEqual(place, Places[k]); last = Kinds[k]; place = Places[k]; m.Done(last, place, i, 5, 0.5f); }
            Assert.AreEqual(-1, m.Pick(new[] { last }, new[] { 1f }, new[] { 9 }, 0.5f));
        }
        [Test] public void AtLeastAMinuteBetweenTwo() { var m = new DreadMind(0f); for (var round = 1; round < 40; round++) foreach (var r in new[] { 0f, 0.5f, 1f }) { m.Done("a", 1, 100f, round, r); Assert.GreaterOrEqual(m.Next, 160f); Assert.LessOrEqual(m.Next, 230f); } }
    }
}
