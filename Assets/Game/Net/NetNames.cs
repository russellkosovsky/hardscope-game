using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Hardscope
{
    /// <summary>What people are called in a match. A name comes from somebody's keyboard, or from the wire: it goes into labels that read TextMeshPro tags, so it is cleaned on both sides.</summary>
    public static class NetNames
    {
        public const int Longest = 16; public const string Nobody = "Player";

        /// <summary>One line, at most 16 characters, nothing a label would obey, never empty.</summary>
        public static string Clean(string raw)
        {
            var b = new StringBuilder(); var gap = false; var text = Regex.Replace(raw ?? "", "<[^<>]*>", "");
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i]; var pair = char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]); if (char.IsSurrogate(c) && !pair) continue;
                if (char.IsWhiteSpace(c)) { gap = b.Length > 0; continue; }
                if (c is '<' or '>' or '\\' || Unseen(char.GetUnicodeCategory(text, i))) { if (pair) i++; continue; }
                var need = (pair ? 2 : 1) + (gap ? 1 : 0); if (b.Length + need > Longest) break; if (gap) { b.Append(' '); gap = false; } b.Append(c); if (pair) b.Append(text[++i]);
            }
            return b.Length == 0 ? Nobody : b.ToString();
        }
        static bool Unseen(UnicodeCategory c) => c is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;

        /// <summary>The second "Anna" becomes "Anna 2".</summary>
        public static string Unique(string name, IEnumerable<string> taken)
        {
            var there = new HashSet<string>(taken, System.StringComparer.OrdinalIgnoreCase); if (!there.Contains(name)) return name;
            for (var n = 2; ; n++)
            {
                var tail = " " + n; var most = Longest - tail.Length; var head = name.Length > most ? name.Substring(0, char.IsHighSurrogate(name[most - 1]) ? most - 1 : most).TrimEnd() : name;
                if (!there.Contains(head + tail)) return head + tail;
            }
        }
    }
}
