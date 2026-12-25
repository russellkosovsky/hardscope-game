using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Hardscope
{
    /// <summary>Blows in, line out.</summary>
    public class ZmFateTests
    {
        /// <summary>"walker, walker 2, hound:120" are three blows: by whom, which one of them (1 if not said), how much it took (45).</summary>
        static List<ZmFate.Blow> Blows(string s)
        {
            var l = new List<ZmFate.Blow>(); foreach (var one in s.Split(',', StringSplitOptions.RemoveEmptyEntries)) { var p = one.Trim().Split(':'); var w = p[0].Split(' '); l.Add(new ZmFate.Blow { By = Enum.Parse<ZmHarm>(w[0], true), Who = (w.Length > 1 ? int.Parse(w[1]) : 1) + 100 * (int)Enum.Parse<ZmHarm>(w[0], true), At = l.Count, Took = p.Length > 1 ? float.Parse(p[1]) : 45f }); } return l;
        }
        static string Line(string blows, int about = 0, bool room = true) => ZmFate.Line(Blows(blows), about > 0, about, room);

        // the dead
        [TestCase("runner 1, hound, runner 2, runner 3", "Torn down by three runners and a hound.")]
        [TestCase("walker 1, walker 2, walker 1, walker 3", "Torn down by three walkers.")]
        [TestCase("walker, walker, walker, walker", "One walker. One was enough.")]
        [TestCase("hound:40", "One hound. One was enough.")]
        [TestCase("crawler, crawler", "A crawler. They still have hands.")]
        [TestCase("brute:95, brute:55", "The Brute. It never needs many blows.")]
        [TestCase("vest:60, vest:60", "The man in the vest. He wears no helmet.")]
        [TestCase("wailer:30", "She had stopped screaming.")]
        [TestCase("walker 1, vest:60, walker 2", "Torn down by two walkers and a man in a vest.")]
        [TestCase("runner 1, walker 1, hound 1, walker 2", "Torn down by two walkers, a runner and a hound.")]
        [TestCase("runner 1, walker 1, runner 2, walker 2, hound 1, walker 3", "Three walkers, two runners and a hound.")]
        [TestCase("runner 1, crawler 1, brute, vest 1, walker 1, walker 2, walker 3", "Torn down by three walkers and four others.")]
        // bosses, by what struck
        [TestCase("tray:65, tray:65", "The Butler's silver tray.")]
        [TestCase("tray:65, hand:65", "The Butler's other hand.")]
        [TestCase("hand:65, slam:65", "The Butler put down his tray. Hard.")]
        [TestCase("shears:65", "The Gardener's shears. They reach that far.")]
        [TestCase("shears:65, roots:50", "Roots. The Gardener knew where you stood.")]
        [TestCase("embers:12, sabre:72", "A sabre, from before your time.")]
        [TestCase("embers:12, embers:12", "An old fire found you.")]
        // everything else
        [TestCase("burst:50", "The swollen one went off beside you.")]
        [TestCase("burst:50, gas:7, gas:7", "The swollen one went off beside you.")]
        [TestCase("burst:12, gas:7, gas:7", "You stayed in the gas.")]
        [TestCase("current:22, current:22", "You paid for the trap. It worked.")]
        [TestCase("chandelier:80", "The chandelier came down. So did you.")]
        [TestCase("fall:150", "It was not the fall. It was the floor.")]
        [TestCase("grenade:100", "Your own grenade.")]
        [TestCase("held:150", "You held the grenade too long.")]
        [TestCase("launcher:90", "Your own shot, too close.")]
        // one began, another ended it: only when the first took more
        [TestCase("tray:65, tray:65, walker:20", "A walker finished what the Butler began.")]
        [TestCase("walker 1, walker 2, gas:7", "The gas finished what two walkers began.")]
        [TestCase("walker 1, hound 1, fall:20", "The fall finished what two of them began.")]
        [TestCase("walker 1, tray:65", "The Butler's silver tray.")]
        [TestCase("burst:50, vest:20", "The swollen one first, then a man in a vest.")]
        // nobody knows
        [TestCase("", null)]
        [TestCase("walker, none:9999", null)]
        [TestCase("none:9999, walker", "One walker. One was enough.")]
        public void BlowsInLineOut(string blows, string line) => Assert.AreEqual(line, Line(blows));

        [TestCase("walker 1, runner 2", 4, true, "Reloading with four of them in the room.")]
        [TestCase("walker 1, runner 2", 4, false, "Reloading with four of them around you.")]
        [TestCase("walker 1", 17, true, "Reloading with a crowd of them in the room.")]
        [TestCase("hound", 1, true, "Reloading in reach of a hound.")]
        [TestCase("tray:65, shears:65", 1, true, "Reloading in reach of the Gardener.")]
        [TestCase("tray:65, hand:65", 3, true, "Reloading in reach of the Butler.")]
        [TestCase("tray:65", 3, true, "The Butler's silver tray.")]
        [TestCase("fall:150", 3, true, "It was not the fall. It was the floor.")]
        public void WithTheMagazineOut(string blows, int about, bool room, string line) => Assert.AreEqual(line, Line(blows, about, room));

        /// <summary>Whatever brings somebody down, whoever began it and however many they were: the line fits, is a sentence, and gives nothing of the secret away.</summary>
        [Test] public void EveryLineFits()
        {
            var all = (ZmHarm[])Enum.GetValues(typeof(ZmHarm)); var said = new HashSet<string>();
            void Look(List<ZmFate.Blow> b, bool reloading, int about, bool room)
            {
                var s = ZmFate.Line(b, reloading, about, room); if (s == null) { Assert.AreEqual(ZmHarm.None, b[^1].By); return; } said.Add(s);
                Assert.LessOrEqual(s.Length, ZmFate.Longest, s); Assert.IsTrue(char.IsUpper(s[0]) && s.EndsWith("."), s); foreach (var no in new[] { "General", "1814", "secret", "  ", "a a", " ." }) StringAssert.DoesNotContain(no, s);
            }
            foreach (var last in all) foreach (var before in all) foreach (var third in all) for (var n = 1; n <= 12; n++)
            {
                var b = new List<ZmFate.Blow>(); for (var i = 0; i < n; i++) b.Add(new ZmFate.Blow { By = before, Who = i, Took = 50 }); b.Add(new ZmFate.Blow { By = third, Who = 50, Took = 40 }); b.Add(new ZmFate.Blow { By = last, Who = 60, Took = 30 });
                Look(b, false, 0, true); Look(b, true, n * 2, n % 2 == 0); Look(b.GetRange(n + 1, 1), false, 0, true);
            }
            Assert.Greater(said.Count, 100);
        }

        [Test] public void OnlyTheLastFiveSecondsCount()
        {
            var f = new ZmFate(); f.Add(ZmHarm.Tray, 1, 65, 10f); f.Add(ZmHarm.Walker, 2, 45, 15.5f); Assert.AreEqual("One walker. One was enough.", f.Line(false, 0, true));
            f.Add(ZmHarm.Walker, 3, 45, 20.4f); Assert.AreEqual("Torn down by two walkers.", f.Line(false, 0, true)); f.Clear(); Assert.IsNull(f.Line(false, 0, true));
        }
    }
}
