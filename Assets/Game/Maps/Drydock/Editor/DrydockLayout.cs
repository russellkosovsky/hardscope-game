using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Every number that decides how DRYDOCK plays, in one place. Metres; X = west to east (Alpha west, Bravo east), Z = south (water) to north (shed). Ground is y = 0.
    ///
    ///   z  25  +--------------- SHED 40 x 16 ----------------+
    ///          |  aisle / racks / aisle / racks              |
    ///          |        [office mezzanine, y 3.4]            |
    ///   z   9  +-D1----slot-------D2-------slot----D3--------+
    ///            dock road
    ///   z   2  [20]     [20 x2]   crane    [20 x2]     [20]        row 3
    ///   z  -3  [40 tunnel + 20]   FLAG B   [40 tunnel + 20]        row 2
    ///   z  -8       [20]          plaza        [chute]             cross pieces
    ///   z -14  [40 + 20]  [20]            [20]  [40 + 20]          row 1
    ///   z -18            stair -> crane S platform <- stair
    ///   z -26  ================ quay lane ===================  water, ship to the south-east
    /// </summary>
    public static class DrydockLayout
    {
        public const float ContainerW = 2.438f, ContainerH = 2.591f, Feet20 = 6.058f, Feet40 = 12.192f;
        public const float QuayEdge = -26f, West = -37.6f, East = 37.6f, North = 25.3f;
        public const float WaterY = -2.4f;
        public const float SunPitch = 17f, SunYaw = 55f;

        // ---- crane
        public const float RailS = -16.6f, RailN = 5.2f, LegX = 3.6f, WalkY = 8f;
        // ---- shed
        public const float ShedW = -20.15f, ShedE = 20.15f, ShedS = 9.15f, ShedN = 25.15f, BrickH = 4f, EavesH = 6.2f, RidgeH = 8.9f, MezzY = 3.4f;

        public enum Kind { Closed, Tunnel, OpenEast, OpenWest }
        public readonly struct Can
        {
            public readonly int Feet, Level; public readonly float X, Z, Yaw; public readonly string Paint; public readonly Kind Kind;
            public Can(int feet, float x, float z, float yaw, int level, string paint, Kind kind = Kind.Closed) { Feet = feet; X = x; Z = z; Yaw = yaw; Level = level; Paint = paint; Kind = kind; }
            public float Length => Feet == 40 ? Feet40 : Feet20;
        }

        /// <summary>Containers people fight around. feet, x, z, yaw (0 = long axis along X), level, paint.</summary>
        public static readonly Can[] Containers =
        {
            // Row 1, along the quay
            new(40, -16.30f, -14.0f, 0, 0, "Blue"), new(20, -19.35f, -14.0f, 0, 1, "Rust"), new(20, -4.15f, -14.0f, 0, 0, "Orange"),
            new(40, 16.30f, -14.0f, 0, 0, "Green"), new(20, 19.35f, -14.0f, 0, 1, "Orange"), new(20, 4.60f, -13.9f, 5, 0, "Grey"),
            // Cross piece (its eastern twin is the fallen container, see Chute)
            new(20, -15.20f, -7.75f, 90, 0, "Grey"),
            // Row 2, run-through
            new(40, -15.00f, -3.5f, 0, 0, "Rust", Kind.Tunnel), new(20, -11.95f, -3.5f, 0, 1, "Green"),
            new(40, 15.00f, -3.5f, 180, 0, "Blue", Kind.Tunnel), new(20, 11.95f, -3.5f, 180, 1, "White"),
            // Row 3, along the dock road
            new(20, -21.20f, 2.0f, 0, 0, "White"), new(20, -10.20f, 2.0f, 180, 0, "Green"), new(20, -10.20f, 2.0f, 0, 1, "Blue"),
            new(20, 21.20f, 2.0f, 0, 0, "Orange"), new(20, 10.20f, 2.0f, 0, 0, "Rust"), new(20, 10.20f, 2.0f, 180, 1, "Grey"),
            // Screens between the yards and the maze
            new(40, -26.60f, -5.8f, 90, 0, "Green"), new(40, -26.60f, -5.8f, 270, 1, "Orange"), new(20, -26.60f, -18.3f, 90, 0, "Rust"), new(20, -26.60f, -18.3f, 270, 1, "Blue"),
            new(40, 26.60f, -5.8f, 90, 0, "Rust"), new(40, 26.60f, -5.8f, 90, 1, "Blue"), new(20, 26.60f, -18.3f, 270, 0, "White"), new(20, 26.60f, -18.3f, 90, 1, "Green"),
        };
        /// <summary>A container that fell off the crane: open at both ends, it leans on row 2 and is the ramp up to it. Foot (x, z), rising north.</summary>
        public static readonly Vector3 ChuteFoot = new(17.4f, 0, -10.05f);
        public const float ChutePitch = 25.3f;

        public static readonly Vector3 FlagA = new(-32.6f, 0, -4.5f), FlagB = new(0, 0, -6.6f), FlagC = new(32.6f, 0, -4.5f);

        /// <summary>x, z, yaw. Bravo is the mirror image.</summary>
        public static readonly Vector3[] SpawnsWest =
        {
            new(-35.6f, 22.6f, 125), new(-31.6f, 23.4f, 140), new(-27.2f, 23.0f, 150), new(-23.4f, 22.6f, 170), new(-35.8f, 18.9f, 100), new(-31.4f, 18.8f, 100),
            new(-35.6f, 13.6f, 95), new(-30.6f, 14.2f, 95), new(-26.0f, 12.4f, 120), new(-35.6f, 8.6f, 120), new(-35.8f, 2.6f, 140), new(-31.4f, 3.4f, 150),
        };
    }
}
