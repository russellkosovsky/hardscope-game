using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Hardscope
{
    /// <summary>The test report: nobody can be recognised in it, and what is measured for it costs nothing.</summary>
    public class ReportTests
    {
        static readonly string[] User = { "jdoe", "Jane Doe-Müller" }, Mac = { "Jane’s MacBook Pro", "Janes-MacBook-Pro.local" };
        static string Clean(string s) => TestReport.Clean(s, "/Users/jdoe", User, Mac);

        [TestCase("at /Users/jdoe/Library/Logs/Player.log", "at ~/Library/Logs/Player.log")] [TestCase("/System/Volumes/Data/Users/jdoe/x", "~/x")] [TestCase("built in /Users/otto/Dev/Game.cs:12", "built in ~/Dev/Game.cs:12")]
        [TestCase("Output: Jane’s AirPods Pro", "Output: (name)’s AirPods Pro")] [TestCase("JANE'S MACBOOK PRO", "(name)'S MACBOOK PRO")] [TestCase("host janes-macbook-pro.local, port 3", "host (name), port 3")] [TestCase("user=JDoe;", "user=(name);")]
        [TestCase("Doe, Jane; Mu\u0308ller", "(name), (name); (name)")] [TestCase("/Volumes/Jane's disk/HARDSCOPE.app/x", "/Volumes/(disk)/HARDSCOPE.app/x")] [TestCase("{\"serial\":\"C02XK0AAJG5H\"}", "{\"serial\":\"(removed)\"}")] [TestCase("Serial number: 4c-1f", "Serial number: (removed)")] [TestCase("pad a4:83:E7:01:2b:9c lost", "pad (address) lost")]
        public void TakesOut(string said, string shown) => Assert.AreEqual(shown, Clean(said));

        [TestCase("Mac15,6, Apple M3 Pro, 18 GB, macOS 27.3.0")] [TestCase("a MacBook Pro with a local disk")] [TestCase("/Volumes/HARDSCOPE/HARDSCOPE.app")] [TestCase("/Users/Shared/x")] [TestCase("/System/Volumes/Preboot/Cryptexes/OS/usr/lib/libobjc.A.dylib")] [TestCase("Janet, jdoes, hijdoe")] [TestCase("10:05:31.123 serialized 12 files at 10-20-30")]
        public void Leaves(string said) => Assert.AreEqual(said, Clean(said));

        /// <summary>The whole file, on this Mac, with logs that hold everything it could give away.</summary>
        [Test] public void NamesNobody()
        {
            var dir = Path.Combine(Application.temporaryCachePath, "report"); if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir); var (home, user, mac) = TestReport.Who(); var was = (TestReport.Desktop, TestReport.Own, TestReport.Log); (TestReport.Desktop, TestReport.Own, TestReport.Log) = (dir, dir, dir + "/Player.log");
            try
            {
                Assert.That(user.Concat(mac).Append(home), Has.All.Length.GreaterThan(1)); var all = string.Join(" and ", user.Concat(mac)) + " in " + home + "/x"; File.WriteAllText(dir + "/Player.log", "now " + all); File.WriteAllText(dir + "/Player-prev.log", "before " + all); File.WriteAllText(dir + "/trackpad.log", "2026-12-01 20:09:00.000  match 312 s " + all);
                Assert.AreEqual("Saved. Send this file to whoever gave you the game.", TestReport.Save().Result); var text = File.ReadAllText(Directory.GetFiles(dir, "HARDSCOPE report *.txt").Single());
                foreach (var part in new[] { "now ", "before ", "match 312 s", SystemInfo.deviceModel }) StringAssert.Contains(part, text); foreach (var secret in user.Concat(mac).Append(home)) Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(text, $@"(?i)(?<!\w){System.Text.RegularExpressions.Regex.Escape(secret)}(?!\w)"), "one of the names is in it");
            }
            finally { (TestReport.Desktop, TestReport.Own, TestReport.Log) = was; Directory.Delete(dir, true); }
        }

        [Test] public void OnlyChangedSettings() { var d = new SettingsData(); Assert.IsEmpty(TestReport.Changed(d)); d.fov = 95.5f; d.invertY = true; d.trackpadScheme = TrackpadScheme.Squeeze; CollectionAssert.AreEquivalent(new[] { "fov 95.5 (80)", "invertY True (False)", "trackpadScheme Squeeze (TwoFinger)" }, TestReport.Changed(d)); }

        [Test] public void PaceIsRight()
        {
            var p = new Played.Pace(); for (var i = 0; i < 980; i++) p.Add(0.0083f); for (var i = 0; i < 18; i++) p.Add(0.021f); p.Add(0.06f); p.Add(0.4f);
            Assert.AreEqual(8.3f, p.Within(0.5f), 0.2f); Assert.AreEqual(21, p.Within(0.99f), 0.2f); Assert.AreEqual(400, p.Within(1), 0.01f); Assert.AreEqual(2, p.Hitches); Assert.AreEqual(1000, p.Frames);
        }

        class Pretend : IMatch { public GameMode Mode => GameMode.Domination; public MatchPhase Phase { get; set; } = MatchPhase.Playing; public string ModeName => ""; public float TimeLeft => 60; public int ScoreLimit => 200; public int ScoreOf(Team t) => t == Team.Alpha ? 120 : 90; public IReadOnlyList<Actor> Players => new Actor[0]; public IReadOnlyList<IObjective> Objectives => new IObjective[0]; public string ResultTitle => "VICTORY"; public void RequestSpawn(Loadout l) { } }

        [Test] public void WatchingAMatchLeavesNoGarbage()
        {
            if (!Application.isBatchMode) Assert.Ignore("needs the focus"); var was = Match.Current; var m = new Pretend(); Match.Current = m;
            try { for (var i = 0; i < 5; i++) Played.Watch(); Assert.That(() => { for (var i = 0; i < 100; i++) Played.Watch(); }, Is.Not.AllocatingGCMemory()); StringAssert.Contains("still running, 120 to 90", Played.Matches.Last()); m.Phase = MatchPhase.Ended; Played.Watch(); Played.Watch(); StringAssert.Contains("Victory, 120 to 90", Played.Matches.Last()); }
            finally { Match.Current = was; Played.Watch(); }
        }
    }
}
