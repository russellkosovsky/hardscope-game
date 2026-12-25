using System.Linq;
using NUnit.Framework;

namespace Hardscope
{
    /// <summary>The numbers of the White House's secret: whatever the night draws, it can be solved, and no order of doing things leads into a dead end.</summary>
    public class SecretTests
    {
        [Test] public void EveryNightIsFair()
        {
            for (var seed = 1; seed <= 4000; seed++)
            {
                var p = SecretPlan.Draw(seed); Assert.That(p.Moment, Is.InRange(0, 47)); Assert.AreNotEqual(0, p.Moment % 4);
                foreach (var c in p.Stopped) { var way = SecretPlan.Wrap(p.Moment - c); Assert.That(way, Is.InRange(3, 14), "a clock is right already, or an endless way off"); } Assert.AreEqual(4, p.Stopped.Distinct().Count());
                CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, p.Hearths); Assert.AreEqual(4, p.Call.Distinct().Count()); foreach (var c in p.Call) Assert.That(c, Is.InRange(0, 11));
                Assert.IsFalse(p.Call.Contains(0) && p.Call.Contains(7), "church and clock in one call"); Assert.LessOrEqual(p.Call.Count(c => c is 1 or 8 or 10), 1); Assert.LessOrEqual(p.Call.Count(c => c is 5 or 6 or 9), 1);
            }
        }

        [Test] public void TheSameSeedIsTheSameNight() { var a = SecretPlan.Draw(77); var b = SecretPlan.Draw(77); Assert.AreEqual(a.Moment, b.Moment); CollectionAssert.AreEqual(a.Stopped, b.Stopped); CollectionAssert.AreEqual(a.Hearths, b.Hearths); CollectionAssert.AreEqual(a.Call, b.Call); }

        [Test] public void NightsDiffer()
        {
            var all = Enumerable.Range(1, 500).Select(SecretPlan.Draw).ToArray(); Assert.AreEqual(36, all.Select(p => p.Moment).Distinct().Count()); Assert.AreEqual(24, all.Select(p => string.Join("", p.Hearths)).Distinct().Count()); Assert.AreEqual(12, all.SelectMany(p => p.Call).Distinct().Count()); Assert.AreEqual(3, all.Select(p => p.Valve).Distinct().Count());
        }

        [Test] public void TheMomentInWords()
        {
            Assert.AreEqual("a quarter past nine", SecretPlan.Spoken(37)); Assert.AreEqual("half past twelve", SecretPlan.Spoken(2)); Assert.AreEqual("a quarter to twelve", SecretPlan.Spoken(47)); Assert.AreEqual("a quarter to one", SecretPlan.Spoken(3)); Assert.AreEqual("three o'clock", SecretPlan.Spoken(12));
            Assert.AreEqual(277.5f, SecretPlan.HourHand(37)); Assert.AreEqual(90f, SecretPlan.MinuteHand(37) % 360f);
        }

        /// <summary>Every order the player can think of, the power at any moment: there is always something open, and it always ends.</summary>
        [Test] public void NoOrderBlocks()
        {
            for (var seed = 0; seed < 3000; seed++)
            {
                var r = new System.Random(seed); var s = new SecretState(); var power = r.Next(0, 8); var steps = 0;
                while (!s.AllDone)
                {
                    if (steps == power || s.Done(SecretStep.Hearths) && s.Done(SecretStep.Clocks) && r.Next(3) == 0) s.Power = true;
                    var open = Enumerable.Range(0, SecretState.Count).Select(i => (SecretStep)i).Where(s.Open).ToArray();
                    if (open.Length == 0) { Assert.IsFalse(s.Power, "dead end with the power on"); s.Power = true; continue; }
                    Assert.IsTrue(s.Finish(open[r.Next(open.Length)])); Assert.Less(++steps, 8);
                }
                Assert.AreEqual(7, s.DoneCount);
            }
        }

        [Test] public void NothingCountsBeforeItsTime() { var s = new SecretState(); Assert.IsFalse(s.Finish(SecretStep.General)); Assert.IsFalse(s.Finish(SecretStep.Call)); s.Power = true; Assert.IsTrue(s.Open(SecretStep.Clocks)); Assert.IsTrue(s.Finish(SecretStep.Call)); Assert.IsFalse(s.Finish(SecretStep.Call)); Assert.IsFalse(s.Open(SecretStep.Desk)); Assert.AreEqual(1, s.DoneCount); }

        [Test] public void HelpComesAfterOneAndTwoRounds()
        {
            var s = new SecretState(); Assert.IsFalse(s.Lamps); s.NewRound(2); Assert.IsTrue(s.Lamps); Assert.IsFalse(s.Portrait); s.NewRound(3); Assert.IsTrue(s.Portrait); s.NewRound(5);
            s.Progress(); Assert.IsFalse(s.Lamps); s.NewRound(4); Assert.AreEqual(5, s.Round); s.NewRound(7); Assert.IsTrue(s.Lamps); s.Finish(SecretStep.Clocks); Assert.AreEqual(0, s.Stuck);
        }
    }
}
