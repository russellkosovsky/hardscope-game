using System.Collections.Generic;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// The operating theatre: a sixteen-sided drum. In from the courtyard on the west into a lobby open to the dome, twin curved stairs up to the gallery, four standing tiers down to the pit where The Forge stands.
    /// Under the stands on the east a service passage leads outside: that is where the undead come from.
    /// </summary>
    public static partial class BuildBlackridge
    {
        const float CutHalf = 1.3f, StairLow = 24f, StairHigh = 78f; // the way in is cut 2.6 m wide; the stairs climb from 24 to 78 degrees either side of west
        static readonly float[] TierY = { 0.9f, 1.65f, 2.4f, 3.15f };

        static void Theatre()
        {
            k.Group("Theatre"); var side = 2 * DrumA * Mathf.Tan(Mathf.PI / Faces);
            for (var i = 0; i < Faces; i++)
            {
                var mid = i * 360f / Faces; var half = 180f / Faces; var r = DrumA / Mathf.Cos(half * Mathf.Deg2Rad); var o = new List<Opening>();
                if (i == 8) o.Add(new Opening(side / 2 - 1, 0, 2f, 2.5f)); else if (i == 0) o.Add(new Opening(side / 2 - 1, 0, 2f, 2.2f)); else if (i == 12) o.Add(new Opening(side / 2 - 1, Up, 2f, 2.4f));
                if (i % 2 == 0 && i != 12) o.Add(new Opening(side / 2 - 0.6f, 5.2f, 1.2f, 2.4f));
                k.Wall("Drum_" + i, Polar(r, mid - half), Polar(r, mid + half), DrumTop, 0.4f, mTheatre, mBrick, o.ToArray());
            }
            k.Custom("Theatre_Floor", MapKit.RingTris(Drum, 0, 7.95f, -0.3f, 0.02f, 0, 360, 32), mTileFloor);
            // Stands: open under the treads, with room for the service passage on the east.
            for (var t = 0; t < 4; t++)
            {
                var r0 = PitR + t * 0.55f; var gap = Mathf.Asin((CutHalf + 0.05f) / r0) * Mathf.Rad2Deg; var y1 = TierY[t]; var y0 = t == 3 ? 2.4f : y1 - 0.9f;
                if (t == 3) k.Custom("Tier3", MapKit.RingTris(Drum, r0, r0 + 0.55f, y0, y1, 180 + gap, 540 - gap, 60), mWood);
                else { var e = Mathf.Asin(1.15f / r0) * Mathf.Rad2Deg; k.Custom($"Tier{t}_S", MapKit.RingTris(Drum, r0, r0 + 0.55f, y0, y1, 180 + gap, 360 - e, 28), mWood); k.Custom($"Tier{t}_N", MapKit.RingTris(Drum, r0, r0 + 0.55f, y0, y1, e, 180 - gap, 28), mWood); }
                foreach (var s in new[] { -1, 1 }) Block("Cut_" + t, Drum.x - r0 - 0.55f, Drum.x - r0, 0, y1 + 0.1f, Drum.z + (s < 0 ? -CutHalf - 0.3f : CutHalf), Drum.z + (s < 0 ? -CutHalf : CutHalf + 0.3f), mWood);
            }
            k.Custom("Pit_Wall", MapKit.RingTris(Drum, PitR - 0.12f, PitR, 0, 1.1f, 180 + 21.5f, 360 - 18.5f, 28), mWood); k.Custom("Pit_Wall2", MapKit.RingTris(Drum, PitR - 0.12f, PitR, 0, 1.1f, 18.5f, 180 - 21.5f, 28), mWood);
            k.Custom("Tier_Back", MapKit.RingTris(Drum, GalleryR - 0.05f, GalleryR + 0.08f, 0, 3.75f, 180 + 13f, 360 - 10.5f, 30), mWood); k.Custom("Tier_Back2", MapKit.RingTris(Drum, GalleryR - 0.05f, GalleryR + 0.08f, 0, 3.75f, 10.5f, 180 - 13f, 30), mWood);
            k.Custom("Tier_Fill", MapKit.RingTris(Drum, GalleryR - 0.05f, GalleryR + 0.08f, 2.4f, 3.75f, -10.5f, 10.5f, 8), mWood);
            k.Custom("Gallery", MapKit.RingTris(Drum, GalleryR, 7.9f, Up - 0.25f, Up, 180 + StairHigh, 540 - StairHigh, 44), mBoardsUp);
            // Twin stairs, drawn as steps, walked as one smooth ramp each.
            const int n = 23; foreach (var s in new[] { 1, -1 })
            {
                var tris = new List<Vector3>(); for (var i = 0; i < n; i++) { var a = 180 + s * Mathf.Lerp(StairLow, StairHigh, i / (float)n); var b = 180 + s * Mathf.Lerp(StairLow, StairHigh, (i + 1f) / n); tris.AddRange(MapKit.RingTris(Drum, GalleryR + 0.06f, 7.85f, 0, Up * (i + 1) / n, Mathf.Min(a, b), Mathf.Max(a, b), 1)); }
                k.Custom(s > 0 ? "Stair_S" : "Stair_N", tris, mWood, false); float lo = 180 + s * (StairLow - 1.2f), hi = 180 + s * (StairHigh + 0.2f);
                k.Collision(s > 0 ? "Stair_S_Ramp" : "Stair_N_Ramp", s > 0 ? MapKit.RingTris(Drum, GalleryR, 7.9f, 0, 0.01f, lo, hi, 24, Up) : MapKit.RingTris(Drum, GalleryR, 7.9f, 0, Up, hi, lo, 24, 0.01f), mWood);
            }
            // Portal in the pit wall and the passage behind it.
            var x = Drum.x; WZ("Portal", x + PitR - 0.1f, Drum.z - 1.15f, Drum.z + 1.15f, 0, 2.5f, 0.2f, mWood, mBrick, Hole_(Drum.z, 1.5f, 1.3f, 0.7f)); Block("Portal_Top", x + PitR - 0.2f, x + GalleryR - 0.5f, 2.35f, 2.5f, Drum.z - 1.15f, Drum.z + 1.15f, mWood);
            foreach (var s in new[] { -1, 1 }) Block("Portal_Side", x + PitR, x + 7.85f, 0, 2.38f, Drum.z + (s < 0 ? -1.15f : 1f), Drum.z + (s < 0 ? -1f : 1.15f), mBrick);
        }
    }
}
