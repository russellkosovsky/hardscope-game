using UnityEngine;

namespace Hardscope
{
    /// <summary>Where a blow has carried the hands at a moment: metres and degrees in the view.</summary>
    public readonly struct BlowKey { public readonly float Time; public readonly Vector3 Move, Turn; public BlowKey(float time, Vector3 move, Vector3 turn) { Time = time; Move = move; Turn = turn; } }

    /// <summary>
    /// What shoulder and hips add to the clip of a blow: drawn back, thrown forward so that it lands 0.12 s after the key (PlayerWeapons.MeleeHit), carried on a little, and home. The clip alone only turned the gun over in front of the eye.
    /// </summary>
    public static class Blows
    {
        static BlowKey K(float t, float x, float y, float z, float pitch, float yaw, float roll) => new(t, new Vector3(x, y, z), new Vector3(pitch, yaw, roll));
        /// <summary>A long gun: the butt comes from the right shoulder across the picture.</summary>
        public static readonly BlowKey[] Butt = { K(0, 0, 0, 0, 0, 0, 0), K(0.05f, 0.05f, -0.04f, -0.06f, 6, 14, -8), K(0.12f, -0.01f, 0.05f, 0.13f, -9, -24, 10), K(0.17f, -0.03f, 0.03f, 0.12f, -4, -31, 14), K(0.27f, -0.01f, -0.02f, 0.04f, 2, -12, 5), K(0.42f, 0, 0, 0, 0, 0, 0) };
        /// <summary>A pistol: up beside the head and down with the grip.</summary>
        public static readonly BlowKey[] Pistol = { K(0, 0, 0, 0, 0, 0, 0), K(0.05f, 0.02f, 0.02f, -0.05f, -16, 6, -8), K(0.12f, -0.07f, 0.09f, 0.13f, 10, -12, 16), K(0.17f, -0.10f, 0.06f, 0.13f, 16, -16, 22), K(0.27f, -0.04f, 0.02f, 0.04f, 6, -6, 8), K(0.42f, 0, 0, 0, 0, 0, 0) };
        public static readonly BlowKey[] Stab = { K(0, 0, 0, 0, 0, 0, 0), K(0.06f, 0.02f, 0.02f, -0.05f, -6, 4, 0), K(0.12f, -0.05f, -0.01f, 0.10f, 8, -6, 4), K(0.18f, -0.08f, -0.06f, 0.13f, 18, -10, 8), K(0.28f, -0.03f, -0.05f, 0.03f, 8, -4, 3), K(0.42f, 0, 0, 0, 0, 0, 0) };
        public static readonly BlowKey[] Slash = { K(0, 0, 0, 0, 0, 0, 0), K(0.06f, 0.01f, 0, -0.03f, 0, 5, -4), K(0.12f, 0.01f, 0, 0.05f, 0, -2, 6), K(0.18f, -0.02f, -0.02f, 0.06f, 4, -8, 10), K(0.28f, -0.01f, -0.02f, 0.02f, 2, -3, 3), K(0.42f, 0, 0, 0, 0, 0, 0) };

        /// <summary>A curve through the keys that never stands still between them.</summary>
        public static (Vector3 move, Vector3 turn) At(BlowKey[] way, float t)
        {
            var k = 0; while (k < way.Length - 2 && t >= way[k + 1].Time) k++; var a = way[k]; var b = way[k + 1]; var long_ = b.Time - a.Time; var u = Mathf.Clamp01((t - a.Time) / long_); var before = way[Mathf.Max(0, k - 1)]; var after = way[Mathf.Min(way.Length - 1, k + 2)];
            var inA = k == 0 ? 0f : long_ / (b.Time - before.Time); var outB = k == way.Length - 2 ? 0f : long_ / (after.Time - a.Time);
            return (Go(a.Move, b.Move, (b.Move - before.Move) * inA, (after.Move - a.Move) * outB, u), Go(a.Turn, b.Turn, (b.Turn - before.Turn) * inA, (after.Turn - a.Turn) * outB, u));
        }
        static Vector3 Go(Vector3 a, Vector3 b, Vector3 da, Vector3 db, float u) { var u2 = u * u; var u3 = u2 * u; return a * (2 * u3 - 3 * u2 + 1) + da * (u3 - 2 * u2 + u) + b * (3 * u2 - 2 * u3) + db * (u3 - u2); }
    }
}
