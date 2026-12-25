using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The one file a tester sends by hand, from Settings > Game: which game, which Mac, changed settings, what was played and how smoothly, and the ends of the logs. The game itself never sends anything.
    /// Whatever wrote them there, the user's folder and the names of the user and of the Mac are taken out of the whole text, see Clean.
    /// </summary>
    public static class TestReport
    {
        const int LogLines = 300, PadLines = 30, MostBytes = 1 << 19;
        /// <summary>Where reports go; the game's own folder with trackpad.log, which takes them when macOS keeps the game away from the desktop; the log of this run.</summary>
        public static string Desktop, Own, Log;

        /// <summary>A scripted run has one folder for all of it: never the desktop, the saves or the logs of whoever owns this Mac.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Folders()
        {
            if (GameSettings.Persist) { Desktop = Home + "/Desktop"; Own = Application.persistentDataPath; Log = Application.consoleLogPath; return; } // only the name: looking into it could bring up macOS' question at every start
            var a = Environment.GetCommandLineArgs(); var i = Array.IndexOf(a, "-hsOut"); Desktop = Own = i >= 0 && i + 1 < a.Length ? a[i + 1] : Application.temporaryCachePath; Log = Own + "/Player.log";
        }

        static Task<string> _running;
        /// <summary>For a button: starts to write one, unless that is going on already. The page asks Answer every frame.</summary>
        public static void Begin() => _running ??= Save();
        /// <summary>Once, when a report is done: the line to show. Otherwise null.</summary>
        public static string Answer()
        {
            if (_running is not { IsCompleted: true }) return null; var line = _running.Result; _running = null; Services.Audio.Play2D(line != null ? Cues.UiConfirm : Cues.UiDeny); return line ?? "The report could not be written.";
        }

        /// <summary>The result is the line to show, or null when no folder took it. Written on a thread of its own, because macOS may first ask the player whether the game may use the desktop.</summary>
        public static Task<string> Save()
        {
            var facts = Facts(); var (home, user, mac) = Who();
            return Task.Run(() => { try { return Write(Clean(facts + Logs(), home, user, mac)); } catch (Exception e) { Debug.LogException(e); return null; } });
        }

        static string Write(string text)
        {
            var name = FormattableString.Invariant($"HARDSCOPE report {DateTime.Now:yyyy-MM-dd HH.mm.ss}.txt");
            foreach (var folder in new[] { Desktop, Own })
                try { File.WriteAllText(Path.Combine(folder, name), text, Encoding.UTF8); return folder == Desktop ? "Saved. Send this file to whoever gave you the game." : "macOS refused the desktop. The report is in " + Clean(folder, Home); } // with its mark, so that TextEdit reads it as UTF-8
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogWarning("Test report: " + e.Message); }
            return null;
        }

        // ---------------------------------------------------------------- what is in it

        /// <summary>Everything but the logs. Asks the engine, so only on its main thread.</summary>
        static string Facts()
        {
            var b = new StringBuilder(FormattableString.Invariant($"HARDSCOPE test report, {DateTime.Now:yyyy-MM-dd HH:mm}\n\nWhat happened? A sentence in your own words helps more than everything below. Write it here:\n\n\n")); var r = Screen.currentResolution; var gpu = SystemInfo.graphicsDeviceName;
            Part(b, "Game", FormattableString.Invariant($"Version {Application.version}, commit {Commit}"), FormattableString.Invariant($"Started {Time.realtimeSinceStartup / 60:0} minutes ago"));
            Part(b, "Mac", FormattableString.Invariant($"{SystemInfo.deviceModel}, {SystemInfo.processorType}{(SystemInfo.processorType.Contains(gpu) ? "" : " with " + gpu)}, {SystemInfo.systemMemorySize / 1024f:0} GB of memory"), SystemInfo.operatingSystem, FormattableString.Invariant($"Screen {r.width} x {r.height} at {r.refreshRateRatio.value:0} Hz, the game draws {Screen.width} x {Screen.height} ({Screen.fullScreenMode}); battery: {SystemInfo.batteryStatus}"));
            Part(b, "Settings and progress that differ from a fresh start", Changed(GameSettings.Data).ToArray()); Part(b, "Matches since the game was started", Played.Matches.ToArray()); Part(b, "Frame times", Played.Smoothness.ToArray()); return b.ToString();
        }
        static string Logs()
        {
            var b = new StringBuilder(); Part(b, "Trackpad: what it is, and one line for every match", Lines(Own + "/trackpad.log").Where(l => l.Contains("  match ") || l.Contains("  framework ")).TakeLast(PadLines).ToArray());
            Part(b, "Log of this time", Lines(Log).TakeLast(LogLines).ToArray()); Part(b, "Log of the time before", Lines(Path.GetDirectoryName(Log) + "/Player-prev.log").TakeLast(LogLines).ToArray()); return b.ToString();
        }
        static void Part(StringBuilder b, string head, params string[] lines) { b.Append('\n').Append(head.ToUpperInvariant()).Append('\n'); foreach (var l in lines.DefaultIfEmpty("none")) b.Append(l).Append('\n'); }

        /// <summary>The commit this build was made from, see BuildCommit.</summary>
        static string Commit { get { try { return File.ReadAllText(Application.streamingAssetsPath + "/commit.txt").Trim(); } catch (IOException) { return "unknown"; } } }

        /// <summary>"fov 95 (80)" for everything saved that is not as it came. Classes and guns are left out.</summary>
        public static IEnumerable<string> Changed(SettingsData now)
        {
            string Say(object v) => Convert.ToString(v, CultureInfo.InvariantCulture); var fresh = GameSettings.Fresh();
            foreach (var f in typeof(SettingsData).GetFields()) if (f.Name != nameof(SettingsData.playerName) && (f.FieldType.IsValueType || f.FieldType == typeof(string)) && !Equals(f.GetValue(now), f.GetValue(fresh))) yield return $"{f.Name} {Say(f.GetValue(now))} ({Say(f.GetValue(fresh))})";
        }

        /// <summary>The lines of a log that say something; of a very long one only the end.</summary>
        static IEnumerable<string> Lines(string file)
        {
            try
            {
                using var s = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); var cut = s.Length > MostBytes; if (cut) s.Seek(-MostBytes, SeekOrigin.End);
                using var r = new StreamReader(s); return r.ReadToEnd().Split('\n').Skip(cut ? 1 : 0).Where(l => !string.IsNullOrWhiteSpace(l));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return Array.Empty<string>(); }
        }

        // ---------------------------------------------------------------- and what is not

        [DllImport("libSystem.dylib")] static extern uint getuid();
        [DllImport("libSystem.dylib")] static extern IntPtr getpwuid(uint id);
        static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        /// <summary>The user's folder, what the user is called, and what the Mac is called.</summary>
        public static (string home, string[] user, string[] mac) Who()
        {
            var full = ""; try { var p = getpwuid(getuid()); if (p != IntPtr.Zero) full = Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(p, 40)); } catch (EntryPointNotFoundException) { } // struct passwd: pw_gecos, the full name
            return (Home, new[] { Environment.UserName, full }, new[] { SystemInfo.deviceName, Environment.MachineName });
        }

        // Words in the name of a Mac that say nothing about its owner.
        static readonly HashSet<string> Common = new("macbook mac imac air pro max ultra mini neo studio book laptop computer local lan home host localhost the of and von van de".Split(' '));

        /// <summary>
        /// The user's folder becomes ~, and the names, whole and word by word, become (name), in whatever spelling. Serial numbers, hardware addresses and the names of disks go too. mac: names in which words like "MacBook Pro" stay readable.
        /// </summary>
        public static string Clean(string text, string home, string[] user = null, string[] mac = null)
        {
            text = text.Normalize(); if (home.Length > 1) text = Regex.Replace(text, "(/System/Volumes/Data)?" + Regex.Escape(home.Normalize()) + @"(?![\w-])", "~"); text = Regex.Replace(text, @"(/System/Volumes/Data)?/Users/(?!Shared/)[^/\s""']+", "~"); text = Regex.Replace(text, @"(?<!/System)/Volumes/(?!HARDSCOPE\b)[^/\n""]+", "/Volumes/(disk)");
            text = Regex.Replace(text, @"(serial(?: ?number)?\W{1,4})[\w-]{4,}", "$1(removed)", RegexOptions.IgnoreCase); text = Regex.Replace(text, @"\b[0-9a-f]{2}(?:[:-][0-9a-f]{2}){5}\b", "(address)", RegexOptions.IgnoreCase);
            var words = new HashSet<string>(); void Add(string name, bool all)
            {
                name = (name ?? "").Normalize().Trim(); var parts = Regex.Split(name, @"[^\p{L}\p{N}]+").Where(w => w.Length > 0 && (all || !Common.Contains(w.ToLowerInvariant()))).ToList(); if (parts.Count == 0 || name.Length < 2) return; words.Add(name); words.UnionWith(parts.Where(w => w.Length > 2));
            }
            foreach (var n in user ?? Array.Empty<string>()) Add(n, true); foreach (var n in mac ?? Array.Empty<string>()) { Add(n, false); Add(Regex.Replace(n ?? "", "['’]", ""), false); } // on the network Anna's Mac is Annas-Mac
            return words.Count == 0 ? text : Regex.Replace(text, $@"(?<![\p{{L}}\p{{N}}])(?:{string.Join("|", words.OrderByDescending(w => w.Length).Select(Regex.Escape))})(?![\p{{L}}\p{{N}}])", "(name)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
    }
}
