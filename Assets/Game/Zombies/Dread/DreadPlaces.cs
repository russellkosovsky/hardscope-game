using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Where in the White House somebody may stand, run by or pass outside for a moment. Metres of docs/WHITEHOUSE.md. ZmDread asks the floor and the walls again before it uses one, so a wardrobe in the way only costs the place.</summary>
    public static class DreadPlaces
    {
        const float Low = -1.2f, Up = 5.4f, Deep = -5.6f;
        /// <summary>Ends of halls and far corners: a figure stands here and looks.</summary>
        public static readonly Vector3[] Ends =
        {
            new(-13.1f, 0, 0.5f), new(13.1f, 0, 0.5f), new(0, 0, 10.1f), new(0, 0, -11.4f), new(-5.6f, 0, 9.8f), new(5.6f, 0, 9.8f), new(-22.6f, 0, -9.8f), new(-22.6f, 0, 0), new(-15.4f, 0, -9.8f), new(-22.4f, 0, 9.4f), new(-15.2f, 0, 9.6f), new(-12.8f, 0, -9.8f), new(22.6f, 0, 9.8f), new(15.4f, 0, 9.8f), new(22.6f, 0, -9.8f), new(15.4f, 0, -9.8f), new(6.8f, 0, -9.8f), new(12.8f, 0, -9.8f),
            new(-19, Up, 0.5f), new(19, Up, 0.5f), new(0, Up, -11.2f), new(20.8f, Up, -9.8f), new(-6.8f, Up, -9.8f), new(8, Up, 9.8f),
            new(-41.2f, Low, -3.2f), new(-52.4f, Low, -3.2f), new(-52.4f, Low, -11.8f), new(-60.6f, Low, 7.6f), new(-55.2f, Low, 7.8f), new(-48.8f, Low, 7.8f), new(-41.2f, Low, 7.8f), new(-60.6f, Low, -11.8f), new(-45, Low, -12.4f), new(-39, Low, 4.75f), new(-29, Low, 4.75f), new(-38.4f, Low, -9.4f), new(-25.4f, Low, -9.4f),
            new(39.2f, Low, 4.75f), new(29, Low, 4.75f), new(39, Low, 12), new(56.8f, Low, -6.8f), new(41.2f, Low, -6.8f), new(47, Low, 9), new(53.2f, Low, 2),
            new(41.2f, Deep, -6.8f), new(56.8f, Deep, -6.8f), new(56.6f, Deep, 5), new(41.2f, Deep, 5), new(39, Deep, -4), new(15, Deep, -4), new(14, Deep, 4.4f), new(-13.4f, Deep, 5), new(-14, Deep, -5.2f), new(-46.8f, Deep, -6), new(-60.8f, Deep, -11.8f), new(-49.4f, Deep, -11.8f), new(-6.8f, Deep, -8), new(6.8f, Deep, -8), new(-6.8f, Deep, 1.8f),
            new(-24, Low, -47.5f), new(24, Low, -47.5f), new(0, Low, -48), new(-24, Low, -20), new(24, Low, -20)
        };
        /// <summary>From one hidden place to another across a hall. Whoever stands at its end sees somebody for a second.</summary>
        public static readonly (Vector3 a, Vector3 b)[] Crossings =
        {
            (new(0, 0, -5), new(0, 0, 6)), (new(-4, 0, 5), new(0, 0, -6)), (new(10, 0, 7), new(1, 0, -5)), (new(9, Up, -6), new(10.5f, Up, 7)), (new(17, Up, -5), new(-9, Up, -5)), (new(0, Up, -6), new(-14, Up, 0.5f)),
            (new(-52.4f, Low, -10), new(-52.4f, Low, 6)), (new(-46, Low, 5), new(-45, Low, -7)), (new(-58, Low, 4), new(-58, Low, -9)), (new(44, Low, 6), new(45, Low, -5)), (new(51, Low, 6), new(52, Low, -5)), (new(34, Low, 9.75f), new(34, Low, 4.5f)),
            (new(44, Deep, -7), new(44, Deep, 5)), (new(53, Deep, -7), new(53, Deep, 5)), (new(14, Deep, 0), new(24, Deep, -4)), (new(-14, Deep, 0), new(-4, Deep, 5)), (new(-16, Deep, -6), new(-14, Deep, 3))
        };
        /// <summary>Along the outside of the house, in front of its windows.</summary>
        public static readonly (Vector3 a, Vector3 b)[] Outside =
        {
            (new(-23.4f, 0, 11.75f), new(-7, 0, 11.75f)), (new(7, 0, 11.75f), new(23.4f, 0, 11.75f)), (new(-6.4f, 0, 12.3f), new(6.4f, 0, 12.3f)), (new(-25, 0, -11.8f), new(-10.4f, 0, -11.8f)), (new(10.4f, 0, -11.8f), new(25, 0, -11.8f)),
            (new(-62.75f, Low, -12.4f), new(-62.75f, Low, 8.4f)), (new(-61.6f, Low, -13.75f), new(-54.6f, Low, -13.75f)), (new(-61, Low, 9.75f), new(-41, Low, 9.75f)), (new(41, Low, 10.75f), new(53.6f, Low, 10.75f)), (new(41, Low, -8.75f), new(57, Low, -8.75f)), (new(58.75f, Low, -7.4f), new(58.75f, Low, 0.4f))
        };
        /// <summary>Holes in ceilings with a floor above: the middle at the height of that floor, and half its size (BuildWhiteHouse.Ruin: HoleBed, HolePantry).</summary>
        public static readonly (Vector3 at, Vector2 half)[] Holes = { (new(20.1f, Up, -3.75f), new(1.4f, 1.25f)), (new(-20.4f, Up, 7.2f), new(1.2f, 1f)) };
        public static string Clothes(string zone) => zone switch { "rose" or "lawn" => "garden", "west_wing" or "oval_office" or "situation" => "staff", "upstairs" or "balcony" => "night", "hall" or "dining" or "east_room" => "gala", _ => "hazmat" };
    }
}
