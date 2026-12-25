using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Settings > Game > Test report, next to old logs that are full of the names of this Mac and its user: what the file says, what it must not say, and what happens when macOS closes the desktop to the game. Everything stays in the folder of the run.
    ///   python3 -I Tools/app.py play ReportFlow .swarm/report --seconds 120
    /// </summary>
    public class ReportFlow : Scenario
    {
        public override string Scene => GameSession.MenuScene;

        public override IEnumerator Run(ScenarioRunner t)
        {
            var h = MenuHost.I; var d = GameSettings.Data; InputHints.Forced = Device.Trackpad; d.fov = 95; d.trackpadSpeed = 1.35f; d.brightness = -0.2f; GameSettings.Save(); var (home, user, mac) = TestReport.Who(); var prev = t.OutDir + "/Player-prev.log"; var pad = t.OutDir + "/trackpad.log";
            t.Expect(TestReport.Desktop == t.OutDir && TestReport.Own == t.OutDir && TestReport.Log.StartsWith(t.OutDir), "a scripted run has its own folder for the report and the logs"); t.Expect(Application.isEditor || string.Equals(Path.GetFullPath(Application.consoleLogPath), Path.GetFullPath(t.OutDir + "/player.log"), StringComparison.OrdinalIgnoreCase), "and the log that is being written is found: " + TestReport.Clean(Application.consoleLogPath, home));
            t.Expect(home.Length > 1 && user.All(n => n.Length > 1) && mac.All(n => n.Length > 1), "folder, user and Mac are known by name, so they can be taken out");
            File.WriteAllLines(prev, Enumerable.Range(1, 400).Select(i => $"old line {i}").Append($"Loading {home}/Library/Caches/x").Append($"Audio device: {user[1]}'s headphones, serial number: C02XK0AAJG5H").Append($"{user[0]}@{mac[1]} calls this Mac {mac[0]}")); File.WriteAllLines(pad, new[] { "2026-12-01 20:00:00.000  --- HARDSCOPE", "2026-12-01 20:00:00.001  framework 1, pads 1, force 1, surface 156.0 x 96.0 mm", "2026-12-01 20:00:02.000  using the trackpad", "2026-12-01 20:09:00.000  match 312 s | scheme TwoFinger, speed 1.35" });

            // A match for the list, over after two seconds: ten shots, three of them hit, one of those went through two people.
            var g = new FakeGame(Local.View); g.Phase = MatchPhase.Playing; yield return null; yield return null; for (var i = 0; i < 10; i++) GameEvents.RaiseShot(new ShotEvent { Shooter = g.Actor, Weapon = g.Rifle }); foreach (var i in new[] { 1, 2, 2, 3 }) GameEvents.RaiseDamaged(new DamageEvent { Victim = g[8], Info = new DamageInfo { Attacker = g.Actor, Weapon = g.Rifle, Type = DamageType.Bullet, Flags = ShotFlags.FirstPerson, ShotId = -i } });
            yield return MenuGallery.Wait(2); g.ResultTitle = "VICTORY"; g.Phase = MatchPhase.Ended; yield return null; yield return null; Match.Current = null; h.CloseAll(); h.Open<MainMenu>(); yield return null;

            h.Open<SettingsScreen>().Go("Game"); yield return MenuGallery.Wait(0.4f); t.Shot("report_row"); Press(h); yield return Written(); t.Expect(Says(h) == "Saved. Send this file to whoever gave you the game.", "says that it is saved: " + Says(h)); t.Shot("report_saved"); Check(t, "report");
            var text = File.ReadAllText(Newest(t)); foreach (var part in new[] { "commit ", SystemInfo.deviceModel, "fov 95 (80)", "trackpadSpeed 1.35 (1)", "brightness -0.2 (0)", "Victory, 42 to 38", "3 of 10 shots hit (30 %)", "typical ", "match 312 s", "framework 1", "old line 400", "serial number: (removed)" }) t.Expect(text.Contains(part), "it says \"" + part + "\""); t.Expect(!text.Contains("old line 100\n") && !text.Contains("using the trackpad\n2026"), "and leaves out what is older than the last 300 lines");

            // The player said no, or the desktop is not where it should be.
            yield return MenuGallery.Wait(1); foreach (var f in Reports(t)) File.Delete(f); TestReport.Desktop = "/System/Library"; h.Page<SettingsScreen>().Go("Game", true); yield return MenuGallery.Wait(0.4f); Press(h); yield return Written(); t.Expect(Says(h).Contains("The report is in ") && Reports(t).Length == 1, "without the desktop it goes to the game's own folder and says so: " + Says(h).Split('/')[0]);
            TestReport.Own = "/System/Library"; h.Page<SettingsScreen>().Go("Game", true); yield return MenuGallery.Wait(0.4f); Press(h); yield return Written(); t.Expect(Says(h) == "The report could not be written." && Reports(t).Length == 1, "and with neither it admits it"); TestReport.Desktop = TestReport.Own = t.OutDir;

            // How long that line is with the real folder.
            h.Top.Root.Find("Help").GetComponent<TextMeshProUGUI>().text = "macOS refused the desktop. The report is in " + TestReport.Clean(Application.persistentDataPath, home); t.Shot("report_refused"); File.Delete(prev); File.Delete(pad); h.Back(); InputHints.Forced = null;
        }
        static void Press(MenuHost h) { h.Top.Root.GetComponentsInChildren<MenuEntry>().Last(e => e.name == "Test report").Focus(); MenuGallery.Press(); }
        static string Says(MenuHost h) => (h.Top.Root.Find("Help") ?? h.Top.Root.Find("Said")).GetComponent<TextMeshProUGUI>().text;
        /// <summary>Until the page has an answer. In real time: a scripted run draws a second in a few milliseconds, and the file is written beside it.</summary>
        public static IEnumerator Written() { var h = MenuHost.I; var before = Says(h); for (var end = Time.realtimeSinceStartup + 60; Says(h) == before && Time.realtimeSinceStartup < end;) yield return null; yield return MenuGallery.Wait(0.3f); }
        static string[] Reports(ScenarioRunner t) => Directory.GetFiles(t.OutDir, "HARDSCOPE report *.txt");
        static string Newest(ScenarioRunner t) => Reports(t).OrderBy(f => f).LastOrDefault();

        /// <summary>The newest report of this run is there and says nothing about whose Mac this is.</summary>
        public static void Check(ScenarioRunner t, string who)
        {
            var f = Newest(t); t.Expect(f != null && DateTime.Now - File.GetLastWriteTime(f) < TimeSpan.FromSeconds(30), who + ": a report was written"); if (f == null) return; var text = File.ReadAllText(f); var left = Traces(text); t.Expect(left.Count == 0, $"{who}: no folder, user or Mac named in {text.Length / 1024} KB{(left.Count > 0 ? ", but trace " + string.Join(", ", left) : "")}");
        }
        /// <summary>Numbers of the names that can still be read in it, not the names.</summary>
        static List<int> Traces(string text)
        {
            var (home, user, mac) = TestReport.Who(); var own = "macbook mac imac air pro mini studio local lan".Split(' '); var names = user.Concat(mac).SelectMany(n => Regex.Split(n, @"[\s.’'-]+").Append(n)).Where(n => n.Length > 2 && !own.Contains(n.ToLowerInvariant())).Append(home).ToList();
            return Enumerable.Range(0, names.Count).Where(i => Regex.IsMatch(text, $@"(?<![A-Za-z0-9]){Regex.Escape(names[i])}(?![A-Za-z0-9])", RegexOptions.IgnoreCase)).ToList();
        }
    }
}
