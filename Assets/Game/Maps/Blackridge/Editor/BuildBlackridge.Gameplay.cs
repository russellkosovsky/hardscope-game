using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Everything the zombies mode reads: spawns, barriers, doors, machines, and the invisible walls that keep people in.</summary>
    public static partial class BuildBlackridge
    {
        const float N = 0, E = 90, S = 180, W = 270; // yaw of +Z

        static void Gameplay()
        {
            Spawns(); Barriers(); Doors(); Machines(); Links(); Clips();
            k.Group("Cameras"); void Cam(string id, float x, float y, float z, float yaw, float pitch) => k.Marker(MarkerType.IntroCamera, new Vector3(x, y, z), 0, id).transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            Cam("1", 3.1f, 1.4f, 3.1f, -17, -6); Cam("2", -15.1f, 1.5f, -2.2f, 89, 0); Cam("3", 3.6f, 1.5f, 18.7f, 190, -7); Cam("4", -17.2f, -0.95f, 9.0f, 247, 1);
        }

        static void Spawns()
        {
            k.Group("Spawns"); foreach (var (x, z, yaw) in new[] { (-10.4f, -7.4f, 150f), (-9f, -7.4f, 180f), (-7.6f, -7.2f, 200f), (-9f, -8.9f, 180f) }) k.Marker(MarkerType.ZmPlayerSpawn, new Vector3(x, 0, z), yaw, "", "ward");
            void Riser(string z, float x, float y, float zz) => k.Marker(MarkerType.ZmRiser, new Vector3(x, y, zz), x * 37 + zz * 11, "", z);
            Riser("courtyard", -9.6f, 0, 11.4f); Riser("courtyard", -3.6f, 0, 16.8f); Riser("courtyard", 3f, 0, 16.2f); Riser("courtyard", 7.2f, 0, 13.6f); Riser("courtyard", 5.4f, 0, 7.4f); Riser("courtyard", -6.4f, 0, 5.6f); Riser("courtyard", 9.6f, 0, 3f); Riser("courtyard", 10.4f, 0, 18f);
            Riser("dining", 3.6f, 0, -7.8f); Riser("dining", 13.4f, 0, -10.6f); Riser("boiler", -28.2f, Low, 8.2f); Riser("boiler", -19.6f, Low, 8.4f);
            void Hound(string z, float x, float y, float zz) => k.Marker(MarkerType.ZmHoundSpawn, new Vector3(x, y, zz), 0, "", z);
            Hound("ward", -14f, 0, -11.4f); Hound("ward", -2.4f, 0, -11.2f); Hound("corridor", -14f, 0, 4.4f); Hound("dining", 13.8f, 0, -2f); Hound("dining", 0.8f, 0, -12f); Hound("upper", 14f, Up, -2f); Hound("upper", 1f, Up, -11.4f);
            Hound("courtyard", -10f, 0, 18f); Hound("courtyard", 11f, 0, 1.6f); Hound("courtyard", 1f, 0, 18.4f); Hound("morgue", -22.8f, 0, 14.2f); Hound("boiler", -28.4f, Low, 1.2f); Hound("theatre", 17.5f, 0, 12.6f);
        }

        static MapMarker Barrier(string id, string zone, Vector3 sill, float yaw, float w, float h, params Vector3[] from)
        {
            var m = k.Marker(MarkerType.ZmBarrier, sill, yaw, id, zone, "", 0, new Vector3(w, h, 0.47f)); for (var i = 0; i < from.Length; i++) { var t = new GameObject("Spawn" + i).transform; t.SetParent(m.transform, false); t.SetPositionAndRotation(from[i], Quaternion.Euler(0, yaw, 0)); }
            return m;
        }
        static void Barriers()
        {
            k.Group("Barriers"); void South(string id, string zone, float x) => Barrier(id, zone, new Vector3(x, 0.8f, ZSouth), N, 1.4f, 1.5f, new Vector3(x - 1.6f, 0, -20f), new Vector3(x + 1.4f, 0, -20.6f), new Vector3(x, 0, -19f));
            South("ward1", "ward", -13f); South("ward2", "ward", -8.3f); South("ward3", "ward", -3.6f); South("dining1", "dining", 3.4f); South("dining2", "dining", 11.4f);
            Barrier("hatch", "dining", new Vector3(XEast, 0.9f, -6.4f), W, 1.6f, 1.2f, new Vector3(17.6f, 0, -11.8f), new Vector3(17.6f, 0, -1.4f)); Barrier("alley", "corridor", new Vector3(XWest, 0.8f, -2f), E, 1.4f, 1.5f, new Vector3(-22.4f, 0, -2f), new Vector3(-21f, 0, -2.4f));
            Barrier("roof", "upper", new Vector3(XStair, Up + 0.8f, -4.9f), E, 1.4f, 1.5f, new Vector3(-26.6f, Up, -5.4f), new Vector3(-26f, Up, -8.4f)); Barrier("attic", "upper", new Vector3(7.5f, Up + 0.8f, -11.4f), W, 1.4f, 1.4f, new Vector3(13.8f, Up, -11.4f), new Vector3(13f, Up, -7f));
            Barrier("yard1", "courtyard", new Vector3(-7f, 0.7f, ZFence), S, 1.4f, 1.4f, new Vector3(-8.4f, 0, 27f), new Vector3(-5.6f, 0, 27.4f)); Barrier("yard2", "courtyard", new Vector3(6.5f, 0.7f, ZFence), S, 1.4f, 1.4f, new Vector3(5f, 0, 27f), new Vector3(8f, 0, 27.4f));
            Barrier("morgue1", "morgue", new Vector3(-20.4f, 0.8f, ZMorgueN), S, 1.4f, 1.5f, new Vector3(-21.8f, 0, 27.4f), new Vector3(-19f, 0, 27.6f)); Barrier("coal", "boiler", new Vector3(XBoilerW, Low + 0.8f, 5f), E, 1.5f, 1.4f, new Vector3(-36.8f, Low, 4f), new Vector3(-36.8f, Low, 6f));
            Barrier("stands", "theatre", new Vector3(Drum.x + PitR - 0.1f, 0.7f, Drum.z), W, 1.5f, 1.3f, new Vector3(28f, 0, 10f), new Vector3(29.4f, 0, 9.4f));
        }

        static MapMarker Door(string id, string zones, int cost, Vector3 floor, float yaw, float w, float h, string param = "", float d = 0.4f)
        {
            var m = k.Marker(MarkerType.ZmDoor, floor, yaw, id, zones, param, cost, new Vector3(w, h, d)); if (param is "open" or "drop") return m;
            m.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true; k.Under(m.transform); DoorArt(id, m.transform, w, h); k.Under(m.transform.parent); return m;
        }
        static void Doors()
        {
            k.Group("Doors");
            Door("ward", "ward,corridor", 750, new Vector3(-5f, 0, ZMid), N, 2f, 2.4f, "", 0.24f); Door("stairs", "ward,upper", 1000, new Vector3(XWest, 0, -5.2f), W, 2f, 2.4f);
            Door("hall_dining", "corridor,dining", 0, new Vector3(XDining, 0, -2f), E, 2.2f, 2.5f, "open"); Door("hall_morgue", "corridor,morgue", 0, new Vector3(-14f, 0, 11.4f), N, 2.4f, 2.4f, "open"); Door("hole", "upper,dining", 0, new Vector3(Hole.center.x, Up, Hole.center.y), N, Hole.width, 1, "drop");
            Door("dining_yard", "dining,courtyard", 1000, new Vector3(2f, 0, ZNorth), N, 2f, 2.5f); Door("morgue_yard", "morgue,courtyard", 1000, new Vector3(XCourt, 0, 17.2f), E, 2f, 2.4f); Door("boiler", "courtyard,boiler", 1250, new Vector3(XCourt, Low, 7.4f), W, 2f, 2.25f);
            Door("boiler_exit", "boiler,corridor", 0, new Vector3(XWest, 0, 0.7f), W, 1.8f, 2.3f, "inside"); Door("theatre_yard", "courtyard,theatre", 0, new Vector3(Drum.x - DrumA, 0, Drum.z), E, 2f, 2.5f, "power"); Door("theatre_upper", "upper,theatre", 0, new Vector3(17.5f, Up, ZNorth), N, 2f, 2.4f, "power");
        }
        /// <summary>Real leaves for the doors, a heaped barricade for the stairs. Nothing here is static: the mode moves it.</summary>
        static void DoorArt(string id, Transform m, float w, float h)
        {
            GameObject At(string prop, Vector3 local, Quaternion turn, Vector3 scale, string name = null) { var g = k.Prop(prop, m.TransformPoint(local), m.rotation * turn); if (!g) return null; g.transform.localScale = scale; g.name = name ?? prop; foreach (var t in g.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = ReceiveGI.LightProbes; return g; }
            if (id == "stairs")
            {
                At("WoodCabinet", new Vector3(-0.35f, 0, -0.05f), Quaternion.Euler(0, 8, 0), Vector3.one); At("BedFrameRust", new Vector3(0.3f, 0.05f, 0.1f), Quaternion.Euler(-82, 6, 0), Vector3.one); At("WoodChair", new Vector3(-0.45f, 1.18f, -0.05f), Quaternion.Euler(12, 150, 8), Vector3.one * 0.8f); At("Nightstand", new Vector3(0.62f, 0, -0.42f), Quaternion.Euler(0, 24, 0), Vector3.one); At("Mattress", new Vector3(0.05f, 0.95f, 0.36f), Quaternion.Euler(76, 4, 6), Vector3.one); At("WoodBench", new Vector3(0.1f, 0, -0.55f), Quaternion.Euler(0, -10, 0), Vector3.one * 0.9f); At("Crutches", new Vector3(-0.8f, 0, 0.32f), Quaternion.Euler(-14, 0, 0), Vector3.one);
                return;
            }
            var half = w / 2 - 0.02f; foreach (var s in new[] { -1, 1 })
            {
                var c = new Vector3(s * half / 2, 0, 0); if (id == "boiler") At("GridDoor", c, Quaternion.Euler(0, s < 0 ? 0 : 180, 0), new Vector3(half / 1.01f, h / 2.17f, 1), "Door"); else if (id is "boiler_exit" or "morgue_yard") SteelLeaf(m, c, half - 0.01f, h - 0.03f, s); else At("HospitalDoor", c, Quaternion.Euler(0, s < 0 ? 90 : 270, 0), new Vector3(1, (h - 0.03f) / 2.1f, half), "Door");
            }
        }

        /// <summary>Riveted plate door with a wired-glass slot, bar handle and strap hinges.</summary>
        static void SteelLeaf(Transform m, Vector3 local, float w, float h, int s)
        {
            var d = new GameObject("Door").transform; d.SetParent(m, false); d.localPosition = local; k.Under(d); void B(Material mat, float x, float y, float z, float sx, float sy, float sz) => Part(mat, d.TransformPoint(x, y, z), new Vector3(sx, sy, sz), d.rotation);
            var y0 = h * 0.72f; B(mGreen, 0, y0 / 2 - 0.13f, 0, w, y0 - 0.26f, 0.045f); B(mGreen, 0, (y0 + 0.13f + h) / 2, 0, w, h - y0 - 0.13f, 0.045f); foreach (var x in new[] { -1, 1 }) B(mGreen, x * (w / 2 + 0.17f) / 2, y0, 0, w / 2 - 0.17f, 0.26f, 0.045f); foreach (var z in new[] { -0.028f, 0.028f }) { foreach (var y in new[] { 0.09f, h * 0.45f, h - 0.09f }) B(mRust, 0, y, z, w - 0.02f, 0.13f, 0.014f); foreach (var x in new[] { -1, 1 }) B(mRust, x * (w / 2 - 0.05f), h / 2, z, 0.09f, h - 0.02f, 0.012f); for (var i = 0; i < 11; i++) foreach (var x in new[] { -1, 1 }) B(mIron, x * (w / 2 - 0.05f), 0.12f + i * (h - 0.24f) / 10, z * 1.35f, 0.024f, 0.024f, 0.012f); B(mSteel, -s * (w / 2 - 0.16f), 1.02f, z * 2.6f, 0.028f, 0.34f, 0.028f); }
            for (var i = -2; i <= 2; i++) B(mIron, i * 0.06f, y0, 0, 0.01f, 0.28f, 0.01f); Flush("Leaf", false, 0.004f); var c = d.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, h / 2, 0); c.size = new Vector3(w, h, 0.08f); c.sharedMaterial = CalibrationScene.Phys("S_Metal"); foreach (var r in d.GetComponentsInChildren<MeshRenderer>()) { r.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0); }
        }

        static void Machines()
        {
            // Machine markers: bottom centre of the machine's footprint, back 5 cm off the wall.
            k.Group("Machines"); void Perk(string id, string zone, float x, float y, float z, float yaw) => k.Marker(MarkerType.ZmPerk, new Vector3(x, y, z), yaw, id, zone, id, 0, new Vector3(1.1f, 2.1f, 0.9f));
            Perk("secondwind", "ward", -1.5f, 0, -6.6f, W); Perk("quickhands", "dining", 14.9f, 0, -4.1f, W); Perk("hairtrigger", "upper", -12.1f, Up, -5.2f, E); Perk("fleetfoot", "courtyard", 9.6f, 0, 0.5f, N); Perk("deadeye", "morgue", -23.9f, 0, 14.6f, E); Perk("ironhide", "boiler", -23.4f, Low, 0.1f, N);
            k.Marker(MarkerType.ZmForge, Drum, W, "forge", "theatre", "", 0, new Vector3(2.4f, 2.2f, 1.3f)); k.Marker(MarkerType.ZmPower, new Vector3(-29.83f, Low, 7f), E, "power", "boiler", "", 0, new Vector3(1.1f, 1.9f, 0.3f));
            void Box(string zone, float x, float y, float z, float yaw, string p = "") => k.Marker(MarkerType.ZmBox, new Vector3(x, y, z), yaw, zone, zone, p, 0, new Vector3(1.5f, 1f, 0.7f));
            Box("dining", 7.4f, 0, -12.45f, N, "start"); Box("upper", 6.4f, Up, -4.25f, S); Box("courtyard", -11.55f, 0, 13.6f, E); Box("boiler", -26f, Low, 9.2f, S); Box("corridor", -13.2f, 0, -3.2f, N);
            void Gun(string id, string zone, float x, float y, float z, float yaw) => k.Marker(MarkerType.ZmWallBuy, new Vector3(x, y + 1.4f, z), yaw, id, zone, id, 0, new Vector3(1.3f, 0.6f, 0.1f));
            Gun("r357", "ward", -10.65f, 0, -12.84f, N); Gun("spx", "ward", -10.4f, 0, -3.84f, S); Gun("smg9", "corridor", -9.4f, 0, -3.6f, N); Gun("carbine", "dining", -0.6f, 0, -6.4f, E); Gun("ak", "upper", 5.4f, Up, -3.6f, N); Gun("smg45", "courtyard", -12f, 0, 11f, E); Gun("lmg", "morgue", -16.4f, 0, 20.6f, S); Gun("longbow", "boiler", -20f, Low, 9.6f, S); Gun("frag", "corridor", -15.6f, 0, 4.6f, E);
            var trap = k.Marker(MarkerType.ZmTrap, new Vector3(-14f, 0, 11.4f), N, "passage", "corridor", "", 1000, new Vector3(2.4f, 2.4f, 2f)); var sw = new GameObject("Switch").transform; sw.SetParent(trap.transform, false); sw.SetPositionAndRotation(new Vector3(-15.6f, 1.3f, 8.8f), Quaternion.Euler(0, E, 0));
        }

        /// <summary>One-way jumps so the undead can follow: down the hole, and over the stands into the pit.</summary>
        static void Links()
        {
            k.Group("Links"); void Drop(Vector3 a, Vector3 b, float w) { var g = new GameObject("Drop"); k.Adopt(g); g.transform.position = a; var l = g.AddComponent<NavMeshLink>(); l.startPoint = Vector3.zero; l.endPoint = b - a; l.width = w; l.bidirectional = false; l.area = 2; }
            var c = Hole.center; Drop(new Vector3(Hole.xMin - 0.7f, Up, c.y), new Vector3(Hole.xMin + 1.2f, 0, c.y), 1.6f); Drop(new Vector3(c.x, Up, Hole.yMax + 0.7f), new Vector3(c.x, 0, Hole.yMax - 1.2f), 1.6f); Drop(new Vector3(c.x, Up, Hole.yMin - 0.7f), new Vector3(c.x, 0, Hole.yMin + 1.2f), 1.6f);
            foreach (var a in new[] { 300f, 45f, 95f }) Drop(Polar(6.9f, a, Up), Polar(2.7f, a), 1.4f);
        }

        static void Clips()
        {
            k.Group("Clips"); void C(float x0, float x1, float y0, float y1, float z0, float z1) => k.Clip(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0));
            void PaneX(float x, float w, float y, float h, float z) => C(x - w / 2, x + w / 2, y, y + h, z - 0.1f, z + 0.1f); void PaneZ(float z, float w, float y, float h, float x) => C(x - 0.1f, x + 0.1f, y, y + h, z - w / 2, z + w / 2);
            foreach (var x in new[] { -10.2f, -7.4f, -4.6f, 5.6f, 8.4f, 11.2f }) PaneX(x, 1.3f, 0.9f, 2.2f, ZNorth); foreach (var x in new[] { -14f, -10.2f, -7.4f, -4.6f, 8.4f, 11.4f, 14.4f }) PaneX(x, 1.2f, Up + 0.9f, 2, ZNorth); foreach (var z in new[] { 2.4f, 5.2f, 8f }) PaneZ(z, 1.3f, 0.9f, 2.2f, XCourt);
            foreach (var x in new[] { 1.6f, 5.4f }) PaneX(x, 1.2f, Up + 0.9f, 2, ZSouth); PaneX(-18.1f, 1.4f, 2.9f, 2.8f, ZSouth); PaneZ(-2, 1.2f, Up + 0.9f, 2, XWest); PaneZ(-2, 1.2f, Up + 0.9f, 2, XKitchen); foreach (var x in new[] { -14.2f, -5.55f, -2.55f }) PaneX(x, 1, Up, 2.1f, -9.3f);
            for (var i = 0; i < Faces; i += 2) if (i != 12) { var g = Polar(DrumA, i * 360f / Faces, 6.4f); k.Clip(g, new Vector3(1.2f, 2.4f, 0.3f), YawOut(i * 360f / Faces)); }
            // On top of the boilers: a leap over the railing of the landing led there, and nobody reaches 2.7 m up.
            foreach (var x in new[] { -25.5f, -22f }) C(x - 1.15f, x + 1.15f, 0.1f, CeilB, 2.54f, 7.06f);
            // Balcony cage, fence, and everything above head height round the yard.
            var b = Balcony; C(b.xMin, b.xMax, Up, 7.3f, b.yMax - 0.12f, b.yMax); C(b.xMin, b.xMin + 0.12f, Up, 7.3f, 0, b.yMax); C(b.xMax - 0.12f, b.xMax, Up, 7.3f, 0, b.yMax);
            foreach (var (x0, x1) in new[] { (-12f, -7.7f), (-6.3f, 5.8f), (7.2f, 13f) }) C(x0, x1, 0.7f, 9, ZFence - 0.15f, ZFence + 0.15f); foreach (var g in new[] { -7f, 6.5f }) C(g - 0.7f, g + 0.7f, 2.1f, 9, ZFence - 0.15f, ZFence + 0.15f);
            C(-12.4f, -12f, 3.4f, 12, 0, 20); C(-12, -2.6f, 3.4f, 12, -0.3f, 0); C(6.6f, 13.2f, 3.4f, 12, -0.3f, 0); C(XYard - 0.2f, XYard + 0.2f, 3.4f, 12, 0, 4.4f); C(XYard - 0.2f, XYard + 0.2f, 3.4f, 12, 15.6f, 20); for (var i = 5; i < 12; i++) { var a = i * 360f / Faces; k.Clip(Polar(DrumA, a, 8f), new Vector3(3.4f, 9f, 0.5f), YawOut(a)); }
        }
    }
}
