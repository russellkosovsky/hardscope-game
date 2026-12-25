using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Every number that decides how HIGHLINE plays, in one place. Metres; X = west to east (Alpha west, Bravo east), Z = south to north. The working floor is y = 0, a hundred metres and more above the city.
    /// The map is the same left and right: numbers are given for the east tower (positive x) and mirrored.
    ///
    ///            tower (3 levels)              the gap, 26 m wide               tower
    ///   z  16  +hall-+----------------+                                  +----------------+-----+
    ///          | up  | upper floor +4 |===== HIGHLINE bridge, +4 = = ====|                |     |   the bridge is not finished: 3.2 m to jump in the middle
    ///          |     N  (roofed below)|        [north platform 0]        |                N     |
    ///          |     |   +------+     |--gangway--+----------+--gangway--|     +------+   |     |
    ///   z   0  |     M   | CORE |     |           | MID DECK |           |     | CORE |   M     |   crane mast and flag B in the middle; a hung deck below at -4
    ///          |     |   +------+     |=platform  +----------+  platform=|     +------+   |     |   2.6 m to jump
    ///          |     S  open to sky   |                |                 |                S     |
    ///          | down| lower floor -4 |-------- south walk 0, scaffold +4 ---------------- |     |
    ///   z -16  +-----+----------------+                                  +----------------+-----+
    ///
    /// N, M, S are the doors from the spawn hall. Nothing in the gap can see through them: a baffle, the core and the site cabin stand in the way.
    /// Tools/maps/highline/structures.py builds the steel, the bridge and the scaffold to the same numbers.
    /// </summary>
    public static class HighlineLayout
    {
        // ---- towers
        public const float Edge = 13f, Partition = 26.5f, Outer = 34f, Half = 16f, Up = 4f, Down = -4f, Slab = 0.35f;
        public const float CoreIn = 18.5f, CoreOut = 24f, CoreZ = 4.5f, CoreTop = 9.2f;
        public const float UpperS = 2f, LowerN = 1f;
        public const float StairIn = 16f, StairOut = 21.5f;             // stairs beside the core, up on the north side and down on the south side
        public const float HallStairIn = 26.7f, HallStairOut = 32f;     // stairs in the hall, up at the north end and down at the south end
        // ---- the gap
        public const float DeckX = 8f, DeckZ = 6f;
        public const float BridgeS = 10.4f, BridgeN = 12.8f, BridgeEnd = 1.6f;
        public const float WalkS = -13.6f, WalkN = -11.2f, WalkWideN = -9.6f, WalkWideX = 11f, ScaffoldX = 3.8f, ScaffoldFoot = 9f;
        public const float GangS = 1f, GangN = 3.4f, PlatformX = 10.6f, PlatformS = -5.2f, PlatformN = -2.2f;
        public const float HungS = -3f, HungN = 6f, CatS = -2.6f, CatN = -0.6f;
        public const float HatchIn = 1.2f, HatchOut = 6.2f;                 // stairs from the mid deck to the hung deck
        public const float NorthX = 5f, NorthS = 8.6f, NorthN = 13.6f, NorthLink = 1f;
        public const float KillY = -9f, CityY = -128f;
        // ---- the last light: sun in the south, sky turned so that its open strip stands there
        public const float SunPitch = 7f, SunYaw = 8f, SkyTurn = 244f, SkyLight = 1.15f; // the last two are numbers in Shaders/Far.hlsl too

        public static readonly Vector3 FlagA = new(-20f, 0, -12.4f), FlagB = new(0, 0, -3.3f), FlagC = new(20f, 0, -12.4f);

        /// <summary>x, z, yaw of the Bravo spawns, in the hall behind the partition. Alpha is the mirror image.</summary>
        public static readonly Vector3[] Spawns =
        {
            new(32.8f, 11.6f, 230), new(30.2f, 11.8f, 215), new(32.6f, 9.4f, 262), new(29.8f, 9.2f, 270), new(32.8f, 7.0f, 285), new(30.0f, 6.4f, 235),
            new(32.6f, 4.6f, 268), new(29.8f, 3.6f, 270), new(32.8f, 2.0f, 285), new(30.0f, 0.8f, 305), new(32.6f, -0.6f, 300), new(30.0f, -2.0f, 215),
        };
    }
}
