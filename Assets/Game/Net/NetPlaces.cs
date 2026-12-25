using System;
using System.Globalization;
using System.Net;

namespace Hardscope
{
    /// <summary>Addresses as people type them.</summary>
    public static class NetPlaces
    {
        /// <summary>"192.168.1.20" or "192.168.1.20:43870". Names are not looked up: that would ask a server somewhere.</summary>
        public static bool Read(string text, int usual, out IPEndPoint to)
        {
            to = null; var parts = (text ?? "").Trim().Split(':'); if (parts.Length > 2) return false; var port = usual; if (parts.Length == 2 && (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out port) || port is < 1 or > 65535)) return false;
            if (parts[0].Equals("localhost", StringComparison.OrdinalIgnoreCase)) { to = new IPEndPoint(IPAddress.Loopback, port); return true; }
            var four = parts[0].Split('.'); if (four.Length != 4) return false; var b = new byte[4]; for (var i = 0; i < 4; i++) if (!byte.TryParse(four[i], NumberStyles.None, CultureInfo.InvariantCulture, out b[i])) return false;
            if (b[0] == 0 || b[0] >= 224) return false; to = new IPEndPoint(new IPAddress(b), port); return true;
        }
    }
}
