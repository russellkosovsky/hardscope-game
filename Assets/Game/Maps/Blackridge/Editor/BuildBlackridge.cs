using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// ZM_Blackridge: an abandoned hillside asylum round a courtyard. Everything is built from the numbers here; run the menu item again after any change.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.BuildBlackridge.Build -- -hsBake none|nav|draft|final
    ///
    /// Plan, +Z north, metres. The courtyard is X -12..13, Z 0..20, open to the hill behind an iron fence on the north side.
    ///   South block, two storeys: stair hall | ward | dining | kitchen, with corridor leg A between the ward and the courtyard. Above: long hall with a caged balcony, nurses, cells, day room with the hole.
    ///   West wing, one storey: corridor leg B, the trap passage, the morgue. Boiler room west of it, 2.6 m down, reached by an open stair in the courtyard and a tunnel under leg B.
    ///   East: the round operating theatre. Its floor opens to the courtyard, its gallery to the upper hall.
    /// </summary>
    public static partial class BuildBlackridge
    {
        // Floor levels and ceilings
        const float Up = 4f, Low = -2.6f, CeilG = 3.7f, CeilU = 7.6f, Eaves = 7.9f, CeilB = 2.2f;
        // Wall centre lines. Outer walls are 0.4 thick.
        const float XStair = -20.4f, XWest = -15.8f, XCourt = -12.2f, XDining = -0.8f, XEast = 15.6f, XKitchen = 19.2f, XYard = 13f;
        const float ZNorth = -0.2f, ZMid = -3.72f, ZSouth = -13.04f, ZFence = 20f, ZMorgueS = 12.4f, ZMorgueN = 20.8f, XMorgueW = -24.6f;
        const float XBoilerW = -30.2f, ZBoilerS = -0.6f, ZBoilerN = 9.8f;
        // Theatre: a drum of 16 flat faces. Apothem of the wall's centre line, pit, tiers, gallery.
        static readonly Vector3 Drum = new(17.5f, 0, 10f); const float DrumA = 8f, DrumTop = 8.4f, PitR = 3.6f, GalleryR = 5.8f, DrumIn = 7.8f; const int Faces = 16;
        // The hole in the day-room floor (XZ), the open stair down to the boiler tunnel, the balcony.
        static readonly Rect Hole = new(2.2f, -9.9f, 3.6f, 3.5f), Areaway = new(-12f, 1.9f, 2.2f, 6.7f), Balcony = new(-2.5f, 0f, 9f, 2.4f);

        static MapKit k; static readonly Color Moon = new(0.76f, 0.85f, 1f), Sodium = new(1f, 0.62f, 0.26f), Tungsten = new(1f, 0.76f, 0.48f), Cold = new(0.90f, 0.98f, 1f);

        [MenuItem("Hardscope/Maps/Build Blackridge")]
        public static void Build()
        {
            k = new MapKit("Blackridge", "ZM_Blackridge"); var i = k.Info; i.displayName = "Blackstone"; i.ambienceCue = Cues.AmbBlackridge; i.killY = -12;
            i.playArea = new Bounds(new Vector3(-2, 4.5f, 3.5f), new Vector3(60, 18, 37)); i.minimapRect = new Rect(-33, -16, 62, 40);
            _walls.Clear(); Materials(); Shell(); Theatre(); Grounds(); Gameplay(); Joinery(); Roofs(); Dress(); Litter(); Stories(); Decals(); Lighting();
            var bake = ScenarioRunner.Arg("-hsBake", "draft"); Texels(bake == "final" ? 7f / 16 : 7f / 6); k.Finish(bake);
        }
        /// <summary>Four lightmaps for the whole map, so the texels go where people look: floors and walls of the rooms first, less for ceilings and the back of the house, hardly any for roofs and the hill. About 7 per metre in a draft and in the final bake alike.</summary>
        static void Texels(float scale)
        {
            var less = new (string name, float s)[] { ("Upper_Ceiling", 0.55f), ("Boiler_Roof", 0.45f), ("Laundry", 0.5f), ("Hill_", 0.5f), ("Facade_S", 0.7f), ("Parapet", 0.5f), ("Fence_Base", 0.6f), ("Roof_", 0.5f), ("Chimney", 0.5f), ("Drum_Boarding", 0.6f), ("Kitchen", 0.7f), ("Morgue_Ceiling", 0.7f), ("Bed_", 0.7f), ("Balcony_Floor", 0.7f) };
            foreach (var r in k.Root.GetComponentsInChildren<MeshRenderer>()) if (r.receiveGI == ReceiveGI.Lightmaps) { var s = less.FirstOrDefault(x => r.name.StartsWith(x.name)).s; r.scaleInLightmap *= scale * (s > 0 ? s : 1); }
        }

        // ---- helpers: walls along the axes with openings given by world position
        static Opening Hole_(float centre, float w, float h, float sill = 0) => new(centre - w / 2, sill, w, h);
        /// <summary>Wall along X at z. Openings: centre in world X.</summary>
        static GameObject WX(string n, float z, float x0, float x1, float y, float h, float t, Material north, Material south, params Opening[] o) { Remember(true, z, x0, x1, y, h, t, north, south, o); return k.Wall(n, new Vector3(x0, y, z), new Vector3(x1, y, z), h, t, north, south, o.Select(v => { v.X -= x0; return v; }).ToArray()); }
        /// <summary>Wall along Z at x. Openings: centre in world Z.</summary>
        static GameObject WZ(string n, float x, float z0, float z1, float y, float h, float t, Material west, Material east, params Opening[] o) { Remember(false, x, z0, z1, y, h, t, east, west, o); return k.Wall(n, new Vector3(x, y, z0), new Vector3(x, y, z1), h, t, west, east, o.Select(v => { v.X -= z0; return v; }).ToArray()); }
        static void Floor(string n, float x0, float x1, float z0, float z1, float y, Material top, Material under = null, float t = 0.3f, params Rect[] holes) => k.Slab(n, new Vector3(x0, y, z0), new Vector3(x1, y, z1), t, top, under, holes);
        static GameObject Block(string n, float x0, float x1, float y0, float y1, float z0, float z1, Material m, float chamfer = 0.012f) => k.Box(n, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), m, chamfer);
        static Vector3 Polar(float r, float deg, float y = 0) => Drum + new Vector3(r * Mathf.Cos(deg * Mathf.Deg2Rad), y, r * Mathf.Sin(deg * Mathf.Deg2Rad));
        static float YawOut(float deg) => 90 - deg;
    }
}
