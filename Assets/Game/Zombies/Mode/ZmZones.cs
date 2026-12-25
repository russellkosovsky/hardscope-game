using System.Collections.Generic;

namespace Hardscope
{
    /// <summary>Which parts of the map the player has bought their way into. The undead only come from open zones. Zones joined without a door open together.</summary>
    public sealed class ZmZones
    {
        readonly HashSet<string> _open = new(); readonly List<(string from, string to)> _joins = new();

        public void Open(string zones) { foreach (var z in Split(zones)) OpenOne(z); }
        void OpenOne(string z) { if (!_open.Add(z)) return; foreach (var (from, to) in _joins) if (from == z) OpenOne(to); }

        /// <summary>"a,b": reaching a means reaching b, and the other way round unless it is a one-way drop.</summary>
        public void Join(string zones, bool oneWay)
        {
            var s = Split(zones); if (s.Length < 2) return;
            _joins.Add((s[0], s[1])); if (!oneWay) _joins.Add((s[1], s[0]));
            if (_open.Contains(s[0])) OpenOne(s[1]); else if (!oneWay && _open.Contains(s[1])) OpenOne(s[0]);
        }

        /// <summary>A marker without a zone always counts as open.</summary>
        public bool IsOpen(string zone) => string.IsNullOrEmpty(zone) || _open.Contains(zone);

        public static string[] Split(string zones)
        {
            if (string.IsNullOrEmpty(zones)) return System.Array.Empty<string>();
            var parts = zones.Split(','); for (var i = 0; i < parts.Length; i++) parts[i] = parts[i].Trim(); return parts;
        }
    }
}
