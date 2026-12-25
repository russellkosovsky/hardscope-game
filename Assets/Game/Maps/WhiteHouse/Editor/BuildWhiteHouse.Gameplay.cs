using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Every marker of docs/WHITEHOUSE.md: ways in for the undead, doors, machines, the secret, the bosses, and the invisible walls that keep people in.</summary>
    public static partial class BuildWhiteHouse
    {
        const float N = 0, E = 90, S = 180, W = 270; // yaw of +Z

        static void Gameplay()
        {
            Spawns(); Barriers(); Doors(); Machines(); Quest(); Bosses(); Links(); Clips();
            k.Group("Cameras"); void Cam(string id, float x, float y, float z, float yaw, float pitch) => k.Marker(MarkerType.IntroCamera, new Vector3(x, y, z), 0, id).transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            Cam("1", 0, 0.6f, -46.5f, 0, -8); Cam("2", 0.4f, 1.6f, 9.6f, 180, 1); Cam("3", -49.4f, Low + 1.6f, -6.2f, 125, 4); Cam("4", 12.6f, Deep + 1.5f, 4.6f, 262, 0); Cam("5", 22.6f, 2.2f, 9.4f, 212, 5);
        }

        static void Spawns()
        {
            k.Group("Spawns"); foreach (var (x, z, yaw) in new[] { (-0.95f, 6.9f, 174f), (0f, 7.9f, 180f), (0.95f, 6.9f, 186f), (0f, 5.7f, 180f) }) k.Marker(MarkerType.ZmPlayerSpawn, new Vector3(x, 0, z), yaw, "", "hall");
            void Riser(string z, float x, float y, float zz) => k.Marker(MarkerType.ZmRiser, new Vector3(x, y, zz), x * 37 + zz * 11, "", z);
            // The special ones walk in: out of a corner, a closet or round a bend, +Z into the room
            void Walk(string z, string who, float x, float y, float zz, float yaw) => k.Marker(MarkerType.ZmRiser, new Vector3(x, y, zz), yaw, "", z, who);
            void Hound(string z, float x, float y, float zz) => k.Marker(MarkerType.ZmHoundSpawn, new Vector3(x, y, zz), 0, "", z);
            foreach (var (x, z) in new[] { (-20f, -24f), (-8.5f, -28f), (8f, -26f), (20f, -23f), (-17f, -40f), (17f, -42f), (-6f, -44f), (7f, -45f), (22f, -33f), (-23f, -33f) }) Riser("lawn", x, Low, z); foreach (var (x, z) in new[] { (-36.5f, -5f), (-30f, -8.5f), (-27f, -1.5f), (-32f, 0.5f) }) Riser("rose", x, Low, z);
            Riser("tunnel", 33, Deep, -4); Riser("tunnel", 0, Deep, 5.4f); Riser("tunnel", -26, Deep, -6); Riser("tunnel", -41, Deep, -6); Riser("vault", -6, Deep, -7); Riser("vault", 6, Deep, 1); Riser("bunker", 52.4f, Deep, 4.4f); Riser("situation", -60, Deep, -3); Riser("oath", -4.4f, Deep, -11.4f); Riser("oath", 4.2f, Deep, -11.4f); Riser("oath", -4.4f, Deep, -18.8f);
            Riser("balcony", -2.6f, Up, -14.2f);
            Walk("west_wing", "detail", -52.4f, Low, -12, N); Walk("west_wing", "detail", -60.8f, Low, 7.8f, S); Walk("oval_office", "detail", -41.4f, Low, -11, W); Walk("situation", "detail", -52, Deep, 0.2f, S); Walk("situation", "detail", -49, Deep, -12, N);
            Walk("east_wing", "burster", 53.4f, Low, 2, N); Walk("east_wing", "burster", 56.8f, Low, -7, W); Walk("bunker", "burster", 41, Deep, 5, E); Walk("bunker", "burster", 53.4f, Deep, 5, S); Walk("tunnel", "burster", 27, Deep, -1.4f, S); Walk("tunnel", "burster", -32, Deep, -3.4f, S); Walk("vault", "burster", 7, Deep, -8, W);
            Walk("upstairs", "wailer", -19, Up, 0.5f, E); Walk("upstairs", "wailer", 19, Up, 0.5f, W); Walk("upstairs", "wailer", 20.8f, Up, -10, W);
            Hound("hall", -12.6f, 0, 0.5f); Hound("hall", 6, 0, 9.6f); Hound("dining", -22.4f, 0, 9.4f); Hound("dining", -7.4f, 0, -9.8f); Hound("east_room", 22.6f, 0, 9.6f); Hound("east_room", 7.4f, 0, -9.8f); Hound("rose", -37, Low, -3); Hound("rose", -26, Low, -9.4f); Hound("lawn", -23, Low, -47); Hound("lawn", 23, Low, -47); Hound("lawn", 22, Low, -20); Hound("lawn", -22, Low, -20);
            Hound("west_wing", -60.4f, Low, -11.6f); Hound("west_wing", -41.4f, Low, 7.6f); Hound("oval_office", -48, Low, -11); Hound("east_wing", 38.4f, Low, 11.6f); Hound("east_wing", 41.6f, Low, -6.4f); Hound("bunker", 42, Deep, -6.6f); Hound("situation", -60.4f, Deep, -11.6f); Hound("tunnel", -8, Deep, 7.4f); Hound("tunnel", 38, Deep, -4); Hound("vault", -6.6f, Deep, 1.6f); Hound("upstairs", -10.6f, Up, -9.8f); Hound("upstairs", 13.4f, Up, -9.8f); Hound("oath", 4.4f, Deep, -14.6f); Hound("balcony", 2.4f, Up, -14.2f);
        }

        static MapMarker Barrier(string id, string zone, Vector3 sill, float yaw, float w, float h, params Vector3[] from)
        {
            var m = k.Marker(MarkerType.ZmBarrier, sill, yaw, id, zone, "", 0, new Vector3(w, h, 0.47f)); for (var i = 0; i < from.Length; i++) { var t = new GameObject("Spawn" + i).transform; t.SetParent(m.transform, false); t.SetPositionAndRotation(from[i], Quaternion.Euler(0, yaw, 0)); }
            return m;
        }
        static void Barriers()
        {
            k.Group("Barriers"); Vector3 V(float x, float y, float z) => new(x, y, z); const float sill = 0.8f, wing = Low + 0.8f, deep = Deep + 0.8f;
            // State floor: from the forecourt in the north, from the terraces in the south, out of the ushers' room
            void North(string id, string zone, float x, float dx) => Barrier(id, zone, V(x, sill, ZH), S, 1.4f, Sash, V(x + dx, 0, 18.6f), V(x + dx * 0.3f, 0, 20.4f)); void South(string id, string zone, float x, float dx) => Barrier(id, zone, V(x, sill, -ZH), N, 1.4f, Sash, V(x + dx, 0, -14.9f), V(x + dx * 0.3f, 0, -15.6f));
            North("hall1", "hall", -4.4f, -0.5f); North("hall2", "hall", 4.4f, 0.5f); Barrier("hall3", "hall", V(-10.6f, 0.8f, CrossN), S, 1.4f, 1.5f, V(-12.6f, 0, 9.6f), V(-8.6f, 0, 9.6f)); North("pantry1", "dining", -17.6f, -3); North("ball2", "east_room", 19, 3); South("dining1", "dining", -19, -4.4f); South("red1", "dining", -11.5f, -3.6f); South("ball1", "east_room", 19, 4.4f); South("green1", "east_room", 11.5f, 3.6f);
            // Upstairs: out of shut-up rooms
            Barrier("linen", "upstairs", V(-10.6f, Up + 0.8f, CrossN), S, 1.4f, 1.5f, V(-12.6f, Up, 9.4f), V(-8.6f, Up, 9.4f)); Barrier("trunks", "upstairs", V(17, Up + 0.8f, CrossN), S, 1.4f, 1.5f, V(15.4f, Up, 9.4f), V(18.6f, Up, 9.4f)); Barrier("nursery", "upstairs", V(-12, Up + 0.8f, -7), E, 1.4f, 1.5f, V(-18, Up, -5), V(-18, Up, -9)); Barrier("bath", "upstairs", V(22, Up + 0.8f, -6), W, 1.4f, 1.5f, V(23, Up, -2.4f), V(23, Up, -10));
            // West wing
            Barrier("press1", "west_wing", V(-43.6f, wing, WNorth), S, 1.4f, Sash, V(-45.4f, Low, 15.5f), V(-41.6f, Low, 16)); Barrier("roosevelt1", "west_wing", V(WWest, wing, 2.6f), E, 1.4f, Sash, V(-68.6f, Low, 4.4f), V(-69, Low, 0.6f)); Barrier("cabinet1", "west_wing", V(WWest, wing, -7.6f), E, 1.4f, Sash, V(-68.6f, Low, -9.4f), V(-69, Low, -6)); Barrier("cabinet2", "west_wing", V(-58, wing, WSouth), N, 1.4f, Sash, V(-59.6f, Low, -19.4f), V(-56.4f, Low, -19.8f));
            foreach (var (id, deg, dx) in new[] { ("oval1", 250f, -1f), ("oval2", 290f, 1f) }) { var out_ = OvalOut(OvalRx, OvalRz, deg); var at = InOval(Oval, OvalRx, OvalRz, Inner, deg); Barrier(id, "oval_office", at + Vector3.up * 0.8f, YawOf(-out_), 1.4f, Sash, at + out_ * 6.4f + Vector3.right * dx, at + out_ * 7 - Vector3.right * dx); }
            Barrier("rose1", "rose", V(-36, Low + 0.8f, -ZH), N, 1.4f, 1.5f, V(-37.4f, Low, -17.6f), V(-34.6f, Low, -18)); Barrier("rose2", "rose", V(-28, Low + 0.8f, -ZH), N, 1.4f, 1.5f, V(-29.6f, Low, -17.6f), V(-28, Low, -18.4f));
            // East wing
            Barrier("cloak1", "east_wing", V(45, wing, ENorth), S, 1.4f, Sash, V(43.4f, Low, 16.4f), V(46.6f, Low, 16.8f)); Barrier("garden1", "east_wing", V(44.6f, wing, ESouth), N, 1.4f, Sash, V(43, Low, -14.4f), V(46.2f, Low, -14.8f)); Barrier("garden2", "east_wing", V(53, wing, ESouth), N, 1.4f, Sash, V(51.4f, Low, -14.4f), V(54.6f, Low, -14.8f)); Barrier("garden3", "east_wing", V(EEast, wing, -2.6f), W, 1.4f, Sash, V(64.4f, Low, -1), V(64.8f, Low, -4.2f)); Barrier("cinema", "east_wing", V(34, Low + 0.8f, 13), S, 1.4f, 1.5f, V(32.4f, Low, 19.4f), V(35.6f, Low, 19.8f));
            // Lawn, through the hedge
            Barrier("lawn1", "lawn", V(-11, Low + 0.8f, ZLawn), N, 1.4f, 1.5f, V(-12.6f, Low, -56.6f), V(-9.4f, Low, -57)); Barrier("lawn2", "lawn", V(10, Low + 0.8f, ZLawn), N, 1.4f, 1.5f, V(8.4f, Low, -56.6f), V(11.6f, Low, -57)); Barrier("lawn3", "lawn", V(-XLawn, Low + 0.8f, -30), E, 1.4f, 1.5f, V(-32.6f, Low, -28.4f), V(-33, Low, -31.6f)); Barrier("lawn4", "lawn", V(XLawn, Low + 0.8f, -36), W, 1.4f, 1.5f, V(32.6f, Low, -34.4f), V(33, Low, -37.6f));
            // Below
            Barrier("pump", "bunker", V(44.6f, deep, ESouth), N, 1.4f, 1.5f, V(43, Deep, -13), V(47, Deep, -13)); Barrier("shaft", "bunker", V(EEast, deep, -3.6f), W, 1.4f, 1.5f, V(63, Deep, -6.4f), V(63, Deep, -0.6f)); Barrier("server", "situation", V(-51, deep, WSouth), N, 1.4f, 1.5f, V(-53.2f, Deep, -18), V(-49, Deep, -18)); Barrier("cables", "situation", V(WWest, deep, -9.6f), E, 1.4f, 1.5f, V(-67, Deep, -11.8f), V(-67, Deep, -6.8f));
            Barrier("cellar1", "vault", V(8, deep, -4.6f), W, 1.4f, 1.5f, V(10.8f, Deep, -8.4f), V(10.8f, Deep, 0.4f)); Barrier("cellar2", "vault", V(-8, deep, -1.6f), E, 1.4f, 1.5f, V(-10.8f, Deep, -6.4f), V(-10.8f, Deep, 1.6f));
        }

        static MapMarker Door(string id, string zones, int cost, Vector3 floor, float yaw, float w, float h, string param = "", float d = 0.4f, MarkerType type = MarkerType.ZmDoor)
        {
            var m = k.Marker(type, floor, yaw, id, zones, param, cost, new Vector3(w, h, d)); if (param is "open" or "drop") return m;
            m.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true; var back = m.transform.parent; k.Under(m.transform); DoorArt(id, m.transform, w, h, d); foreach (var t in m.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); foreach (var r in m.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = ReceiveGI.LightProbes; k.Under(back); return m;
        }
        static void Doors()
        {
            k.Group("Doors"); Vector3 V(float x, float y, float z) => new(x, y, z); var ovalN = InOval(Oval, OvalRx, OvalRz, Inner, OvalDoor);
            Door("hall_dining", "hall,dining", 750, V(-XWing, 0, -0.35f), W, 2, 2.8f, "", 0.3f); Door("hall_east", "hall,east_room", 750, V(XWing, 0, 0.5f), E, 2.4f, 2.8f, "back", 0.3f); Door("hall_lawn", "hall,lawn", 1000, V(0, 0, -12.35f), S, 2, 3.1f, "back", 0.3f);
            // Shortcuts between the parlours, from the side one has paid for
            Door("red_blue", "dining,hall", 0, V(-5.8f, 0, -7), W, 1.68f, 2.6f, "inside", 0.5f); Door("green_blue", "east_room,hall", 0, V(5.8f, 0, -7), E, 1.68f, 2.6f, "inside", 0.5f);
            Door("dining_rose", "dining,rose", 1000, V(-XH, 0, 4.75f), W, 1.9f, 2.6f); Door("east_colonnade", "east_room,east_wing", 1000, V(XH, 0, 4.75f), E, 1.9f, 2.6f); Door("rose_west", "rose,west_wing", 1250, V(WEast, Low, 4.75f), W, 2.2f, 2.6f); Door("west_garden", "west_wing,rose", 0, V(WEast, Low, -2), W, 1.8f, 2.6f, "inside");
            Door("east_bunker", "east_wing,bunker", 1250, V(EStair, Low, 9), E, 1.6f, 2.4f, "", 0.3f); Door("west_situation", "west_wing,situation", 1250, V(-50, Low, 7.9f), W, 1.7f, 2.4f, "", 0.3f);
            Door("stair_gate", "hall,upstairs", 0, V(8.8f, 0, CrossN), N, 2.4f, 2.8f, "power", 0.3f); Door("oval_north", "west_wing,oval_office", 0, ovalN, YawOf(-OvalOut(OvalRx, OvalRz, OvalDoor)), 1.9f, 2.5f, "power", 0.3f); Door("oval_west", "west_wing,oval_office", 0, V(-50.65f, Low, -9), E, 1.68f, 2.5f, "power", 0.5f); Door("bunker_tunnel", "bunker,tunnel", 0, V(EWest, Deep, -4), W, 2.2f, 2.4f, "power");
            Door("situation_tunnel", "situation,tunnel", 0, V(-48, Deep, -6), W, 2.2f, 2.4f, "inside"); Door("balcony_way", "upstairs,balcony", 0, V(0, Up, -12.35f), S, 1.9f, 2.8f, "open"); Door("bed_drop", "upstairs,east_room", 0, V(HoleBed.center.x, Up, HoleBed.center.y), W, 2.4f, 1, "drop"); Door("balcony_drop", "balcony,lawn", 0, OnOval(Portico, PortRx - 0.9f, PortRz - 0.9f, 349, Up), YawOf(OvalOut(PortRx, PortRz, 349)), 1.8f, 1, "drop");
            // These two and the forgotten stair belong to the secret: whquest opens them
            Door("blastdoor", "tunnel,vault", 0, V(0, Deep, 3.25f), S, 2.6f, 2.5f, "", 0.5f, MarkerType.ZmQuest); Door("ashdoor", "vault,oath", 0, V(0, Deep, -9.2f), N, 2.2f, 2.4f, "", 0.4f, MarkerType.ZmQuest); Door("oathexit", "oath,lawn", 0, V(6.2f, Deep, -18.6f), W, 2, 2.4f, "", 0.4f, MarkerType.ZmQuest);
        }
        /// <summary>What fills a doorway until it is opened. Nothing here is static: the mode moves it.</summary>
        static void DoorArt(string id, Transform m, float w, float h, float d)
        {
            GameObject Piece(string n, Vector3 local, Vector3 size, Material mat, float turn = 0) { var g = k.Box(n, m.TransformPoint(local), size, mat, 0.012f, m.rotation * Quaternion.Euler(0, 0, turn), true, null, 0.3f); return g; }
            if (id == "ashdoor") { Piece("Door_Ash", new Vector3(0, h / 2, 0), new Vector3(w, h, d - 0.02f), mOldBrick); return; }
            if (id == "blastdoor") { foreach (var s in new[] { -1, 1 }) k.Prop(s > 0 ? "BlastLeafL" : "BlastLeafR", m.TransformPoint(s * 0.65f, 0, 0), m.rotation).name = "Door_Blast"; return; }
            // One child per leaf, everything of a leaf below it: the mode topples the children one by one
            Frame Hang(string n, float x, float lw) { var g = new GameObject(n).transform; g.SetParent(m, false); g.localPosition = new Vector3(x, 0, 0); k.Under(g); var c = g.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, h / 2, 0); c.size = new Vector3(lw, h, 0.08f); c.sharedMaterial = CalibrationScene.Phys("S_" + (id is "oathexit" or "stair_gate" or "east_bunker" or "bunker_tunnel" or "situation_tunnel" ? "Metal" : "Wood")); return new Frame { O = g.position, N = g.forward }; }
            if (id is "oathexit" or "stair_gate")
            {
                foreach (var s in new[] { -1, 1 }) { var f = Hang("Door_Gate", s * w / 4, w / 2 - 0.01f); var x = w / 4 - 0.01f; var top = h - 0.03f; foreach (var y in new[] { 0.06f, 0.16f, h * 0.45f, top - 0.14f, top - 0.03f }) Put(f, mIron, -x, x, y, y + 0.03f, -0.018f, 0.018f); foreach (var t in new[] { -1, 1 }) Put(f, mIron, t * x, t * (x - 0.045f), 0.02f, top, -0.022f, 0.022f); var c = Mathf.RoundToInt((2 * x) / 0.13f); for (var i = 1; i < c; i++) { var p = Mathf.Lerp(-x, x, i / (float)c); Put(f, mIron, p - 0.009f, p + 0.009f, 0.08f, top - 0.02f, -0.009f, 0.009f); } if (id == "stair_gate") Put(f, mBrass, -s * x - 0.07f, -s * x + 0.07f, h * 0.45f - 0.09f, h * 0.45f + 0.11f, -0.04f, 0.04f); Flush("Gate", false, 0.002f); }
                return;
            }
            // Two leaves of whprops, the knobs where they meet
            var steel = id is "east_bunker" or "bunker_tunnel" or "situation_tunnel"; foreach (var s in new[] { -1, 1 }) { var g = k.Prop(steel ? "DoorLeafSteel" : "DoorLeafMahogany", m.TransformPoint(s * w / 4, 0, 0), m.rotation * Quaternion.Euler(0, s < 0 ? 0 : 180, 0)); g.name = "Door"; g.transform.localScale = new Vector3((w / 2 - 0.006f) / (steel ? 1.1f : 1), (h - 0.015f) / (steel ? 2.4f : 2.6f), 1); if (!steel) Smoked(g); }
        }

        /// <summary>Takes the polish off a leaf: three weeks of smoke lie on it. The leaves of the props shine like new; at the west end of the Cross Hall they face the flood lamp of the other end, and its reflection, 30 times as bright as the wood, stood pale grey on the whole door.</summary>
        static void Smoked(GameObject leaf)
        {
            Material Dull(string wood) => Tint("Leaf" + wood, wood, Color.white, SurfaceType.Wood, 0.36f); var frame = Dull("Mahogany"); var panel = Dull("MahoganyFlame"); foreach (var r in leaf.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m => !m ? m : m.name == "M_Mahogany" ? frame : m.name == "M_MahoganyFlame" ? panel : m);
        }

        /// <summary>The marker of the breaker. What belongs to its moment hangs below it: the hands of the switchgear, its red lamp (ZmGenerator).</summary>
        static Transform _breaker;
        static void Machines()
        {
            // Machine markers: bottom centre of the footprint, back 5 cm off the wall.
            k.Group("Machines"); void Perk(string id, string zone, float x, float y, float z, float yaw) => k.Marker(MarkerType.ZmPerk, new Vector3(x, y, z), yaw, id, zone, id, 0, new Vector3(1.1f, 2.1f, 0.9f));
            Perk("secondwind", "hall", -6.35f, 0, 8, E); Perk("hairtrigger", "east_wing", 40.7f, Low, 8, E); Perk("fleetfoot", "rose", -33.4f, Low, 5.85f, S); Perk("quickhands", "west_wing", -45, Low, 0.65f, N);
            void Round(string id, string zone, Vector3 c, float rx, float rz, float deg) { var o = OvalOut(rx, rz, deg); var at = OnOval(c, rx, rz, deg) - o * 0.62f; Perk(id, zone, at.x, at.y, at.z, YawOf(-o)); } Round("ironhide", "oval_office", Oval, OvalRx, OvalRz, 128); Round("deadeye", "upstairs", Yellow, BlueRx, BlueRz, 48);
            k.Marker(MarkerType.ZmForge, new Vector3(0, Deep, -3.4f), N, "forge", "vault", "", 0, new Vector3(2.4f, 2.2f, 1.3f)); _breaker = k.Marker(MarkerType.ZmPower, new Vector3(51.2f, Deep, -7.63f), N, "power", "bunker", "", 0, new Vector3(1.1f, 1.9f, 0.3f)).transform;
            void Box(string zone, float x, float y, float z, float yaw, string p = "") => k.Marker(MarkerType.ZmBox, new Vector3(x, y, z), yaw, zone, zone, p, 0, new Vector3(1.5f, 1f, 0.7f));
            Box("east_room", 23.4f, 0, 0.4f, W, "start"); Box("dining", -23.4f, 0, 9, E); Box("west_wing", -57.6f, Low, 8.4f, S); Box("bunker", 45.2f, Deep, 5.4f, S); Box("upstairs", 14.2f, Up, -2.05f, S); Box("lawn", -8.6f, Low, -33, 80);
            void Gun(string id, string zone, float x, float y, float z, float yaw, int cost = 0) => k.Marker(MarkerType.ZmWallBuy, new Vector3(x, y + 1.4f, z), yaw, id, zone, id, cost, new Vector3(1.3f, 0.6f, 0.1f));
            Gun("r357", "hall", 6.85f, 0, 7.6f, W, 600); Gun("sawnoff", "hall", 12, 0, -1.35f, N, 750); Gun("smg45", "dining", -14.15f, 0, 6, W, 1000); Gun("spx", "east_room", 23.8f, 0, -3.6f, W, 1250); Gun("smg9", "rose", -29.5f, Low, 6.35f, S, 1400); Gun("carbine", "east_wing", 48.15f, Low, 8, E, 1600); Gun("ak", "west_wing", -53.85f, Low, -5.6f, E, 2000); Gun("lmg", "bunker", 49.55f, Deep, 0, E, 2750); Gun("longbow", "upstairs", -11.85f, Up, -3.6f, E, 1800); Gun("reaper", "situation", -49.4f, Deep, -1.15f, S, 3500); Gun("frag", "rose", -36.4f, Low, 6.35f, S);
            void Trap(string id, string zone, Vector3 at, float yaw, Vector3 size, Vector3 sw, float swYaw) { var t = k.Marker(MarkerType.ZmTrap, at, yaw, id, zone, id, 1000, size); var g = new GameObject("Switch").transform; g.SetParent(t.transform, false); g.SetPositionAndRotation(sw, Quaternion.Euler(0, swYaw, 0)); }
            Trap("arcs", "tunnel", new Vector3(22, Deep, -4), W, new Vector3(3, 2.4f, 2), new Vector3(24.6f, Deep + 1.3f, -2.5f), S); Trap("chandelier", "east_room", new Vector3(19, 0, -7.1f), N, new Vector3(4, 3, 4), new Vector3(14.15f, 1.3f, -1.4f), E);
        }

        static void Quest()
        {
            k.Group("Quest"); void Q(string id, string zone, Vector3 at, float yaw, Vector3 size, float radius = 1, string param = "") => k.Marker(MarkerType.ZmQuest, at, yaw, id, zone, param, 0, size, radius); Vector3 V(float x, float y, float z) => new(x, y, z);
            var clock = V(0.6f, 2.4f, 0.4f); var fire = V(1.2f, 1, 0.37f); var eagle = V(0.9f, 2.2f, 0.9f);
            Q("clock_hall", "hall", V(-1.7f, 0, CrossS + 0.15f), N, clock); var cb = OnOval(Blue, BlueRx, BlueRz, 140); Q("clock_blue", "hall", cb - OvalOut(BlueRx, BlueRz, 140) * 0.05f, YawOf(-OvalOut(BlueRx, BlueRz, 140)), clock); Q("clock_dining", "dining", V(-14.15f, 0, -8), W, clock); Q("clock_east", "east_room", V(14.15f, 0, -8), E, clock);
            Q("watch", "hall", V(1.25f, 0, 3.15f), 340, V(0.4f, 1.4f, 0.4f)); Q("letter", "dining", V(-7.2f, 0.78f, -2.3f), S, V(0.4f, 0.02f, 0.3f)); Q("portrait", "hall", V(-4.2f, 0, CrossS + 0.15f), N, V(1.8f, 2.4f, 0.1f));
            // The fireplaces stand on the wall; the marker lies on the front edge of their opening, 40 cm out
            void Hearth(string id, string zone, Vector3 wall, float yaw) { var out_ = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var hearth = k.Prop("Fireplace" + char.ToUpper(id[0]) + id[1..], wall, yaw); if (hearth) { var plate = Tint("HearthPlate", "Iron", new Color(0.10f, 0.095f, 0.09f), SurfaceType.Metal, 0.12f); foreach (var o in hearth.GetComponentsInChildren<Renderer>()) o.sharedMaterials = o.sharedMaterials.Select(m => m && m.name.Contains("Seal") ? plate : m).ToArray(); } // the plate behind the fire must not shine like a moon
                Q("hearth_" + id, zone, wall + out_ * 0.4f, yaw, fire, 1, "open"); }
            Hearth("red", "dining", V(-13.85f, 0, -7.6f), E); Hearth("green", "east_room", V(13.85f, 0, -7.6f), W); Hearth("gold", "dining", V(-23.8f, 0, -5), E); const float hb = 40; Hearth("blue", "hall", OnOval(Blue, BlueRx, BlueRz, hb) - OvalOut(BlueRx, BlueRz, hb) * 0.12f, YawOf(-OvalOut(BlueRx, BlueRz, hb)));
            Q("desk", "oval_office", V(-45, Low, -11.6f), N, V(1.8f, 0.8f, 0.9f)); Q("phone", "oval_office", V(-45.6f, Low + 0.8f, -11), N, V(0.3f, 0.2f, 0.25f)); Q("switchboard", "east_wing", V(51.4f, Low, 9.8f), S, V(2, 2, 0.5f)); Q("wallmap", "situation", V(-57.4f, Deep + 1.7f, -12.8f), N, V(3, 1.8f, 0.05f));
            Q("eagle_rose", "rose", V(-32, Low, -6.4f), N, eagle); Q("eagle_theatre", "east_wing", V(29.4f, Low, 11.4f), 110, eagle); Q("eagle_upstairs", "upstairs", V(-17.6f, Up, 0.5f), E, eagle);
            // The three small secrets: eyes in five paintings and the sixth that opens; music boxes; the dog
            var eyes = V(0.9f, 1.2f, 0.1f); Q("eyes_1", "hall", V(-6.35f, 0, CrossS + 0.15f), N, eyes); Q("eyes_2", "dining", V(-16.1f, 0, 0.85f), S, eyes); Q("eyes_3", "east_room", V(14.15f, 0, 6), E, eyes); Q("eyes_4", "west_wing", V(-45, Low, WCorrN - 0.15f), S, eyes); Q("eyes_5", "upstairs", V(6.85f, Up, CrossS + 0.15f), N, eyes); Q("eyes_prize", "hall", V(-8.3f, 0, CrossN - 0.15f), S, V(0.5f, 0.7f, 0.25f)); Block("Prize_Back", -8.62f, -7.98f, 0.94f, 1.76f, CrossN + 0.11f, CrossN + 0.19f, mOldBrick);
            Q("musicbox_1", "east_room", V(XH - 0.06f, 0.815f, -5.4f), W, V(0.22f, 0.15f, 0.15f)); Q("musicbox_2", "upstairs", V(17.45f, 6.16f, -10.55f), N, V(0.22f, 0.15f, 0.15f)); Q("musicbox_3", "east_wing", V(28.35f, Low + 1.05f, 9.28f), E, V(0.22f, 0.15f, 0.15f));
            Q("collar", "upstairs", V(-6.35f, 6.02f, -8.22f), W, V(0.2f, 0.1f, 0.15f)); Q("bowl", "dining", V(-16.05f, 0, 9.75f), S, V(0.3f, 0.1f, 0.3f)); /* on the floor before the left end of the stove, clear of the tipped trolley */ Q("kennel", "rose", V(-XH - 0.26f, Low, -5), W, V(1.1f, 1.1f, 1.4f));
            Q("oathstone", "oath", V(0, Deep, -15), N, V(1.2f, 1, 1.2f), 5); for (var i = 0; i < 4; i++) Q($"brazier_{i + 1}", "oath", V((i % 2 == 0 ? -1 : 1) * 3.3f, Deep, -15 + (i < 2 ? 3 : -3)), 0, V(0.7f, 1, 0.7f)); Q("newspaper", "oath", V(-5.6f, Deep + 0.9f, -15), E, V(0.6f, 0.02f, 0.4f));
            Q("fountain", "lawn", V(0, Low, -34), N, V(7.4f, 2, 7.4f), 3.7f); for (var i = 0; i < 3; i++) { var a = 90 + i * 120; var at = OnOval(V(0, Low, -34), 5.6f, 5.6f, a); Q($"valve_{i + 1}", "lawn", at, YawOf(at - V(0, Low, -34)), V(0.5f, 1.1f, 0.5f)); }
            Q("standard_1", "lawn", V(-15, Low, -36), N, Vector3.one); Q("standard_2", "lawn", V(13, Low, -40), N, Vector3.one); Q("standard_3", "lawn", V(-6, Low, -23), N, Vector3.one);
            Q("lever_bunker", "bunker", V(40.2f, Deep + 1.2f, 2), E, V(0.4f, 0.6f, 0.3f)); Q("lever_situation", "situation", V(-48.2f, Deep + 1.2f, -3.2f), W, V(0.4f, 0.6f, 0.3f));
        }
        static void Bosses()
        {
            k.Group("Bosses"); void B(string id, string zone, float x, float y, float z, float yaw, float r) => k.Marker(MarkerType.ZmBoss, new Vector3(x, y, z), yaw, id, zone, "", 0, null, r);
            B("butler", "hall", 0, 0, 0.6f, N, 3.5f); B("butler", "hall", 0, 0, -6, S, 3.5f); B("butler", "dining", -16.2f, 0, -8.6f, N, 3.5f); B("butler", "dining", -10, 0, -5.4f, N, 3.5f); B("butler", "east_room", 19, 0, 8, S, 4.5f); B("butler", "east_room", 9.8f, 0, -5.4f, N, 3.5f); B("gardener", "rose", -32, Low, -3, N, 5); B("gardener", "lawn", -13, Low, -22, S, 9); B("gardener", "oath", 0, Deep, -11, S, 5); B("general", "lawn", 0, Low, -41.5f, N, 9);
        }

        /// <summary>One-way jumps, so that the undead can follow: off the balcony.</summary>
        static void Links()
        {
            k.Group("Links"); void Drop(Vector3 a, Vector3 b, float w) { var g = new GameObject("Drop"); k.Adopt(g); g.transform.position = a; var l = g.AddComponent<NavMeshLink>(); l.startPoint = Vector3.zero; l.endPoint = b - a; l.width = w; l.bidirectional = false; l.area = 2; }
            Drop(new Vector3(4.4f, Up, -12.6f), new Vector3(7.6f, 0, -13.7f), 1); // through the bedroom floor onto the heap in the East Room
            Drop(new Vector3(18, Up, -3.8f), new Vector3(19.4f, 0.75f, -3.8f), 1.4f); Drop(new Vector3(20.1f, Up, -5.7f), new Vector3(20.1f, 0.6f, -4.7f), 1.4f);
        }
        static void Clips()
        {
            k.Group("Clips"); foreach (var s in new[] { -1, 1 })
            {
                // Terraces are for the undead only
                float a = s < 0 ? -XLawn : XTerrace, b = s < 0 ? -XTerrace : XLawn; Clip(a, b, 0, 12, ZTerrace - 0.1f, ZTerrace + 0.1f); Clip(s * XTerrace - 0.1f, s * XTerrace + 0.1f, 0, 12, ZTerrace, -ZH - 0.2f);
            }
            // Nobody climbs the roofs of the wings from the garden
            Clip(-40, -24, 2.9f, 12, 2.5f, 2.7f); Clip(WEast + 0.1f, WEast + 0.3f, 2.9f, 12, -ZH, 2.6f); Clip(-7.9f, 7.9f, Roof - 0.2f, 14, -17.2f, -17f);
        }

        /// <summary>Rooms for reverb, wind and rain: everything with a roof except balcony, portico and the open colonnade.</summary>
        static void Indoors()
        {
            void In(float x0, float x1, float y0, float y1, float z0, float z1) => k.Indoor(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0));
            In(-XH, XH, -0.4f, UpCeil + 0.2f, -ZH, ZH); In(-3.6f, 3.6f, -0.4f, UpCeil + 0.2f, -12.3f, -ZH); In(WWest, WEast, Low - 0.3f, LowCeil + 0.2f, WSouth, WNorth); In(-48.4f, -41.6f, Low - 0.3f, LowCeil + 0.2f, -13.7f, WSouth); In(EWest, EEast, Low - 0.3f, LowCeil + 0.2f, ESouth, ENorth); In(28, 40, Low - 0.3f, LowCeil + 0.2f, ColN, 13); In(XH, 40, Low - 0.3f, LowCeil + 0.2f, ColS, ColN);
            In(39.8f, 64, Deep - 0.3f, -1.5f, -14, 10); In(-68, -47.8f, Deep - 0.3f, -1.5f, -19, 9); In(-47.8f, 39.8f, Deep - 0.3f, DeepCeil + 0.2f, -9.4f, 8.6f); In(-6.2f, 10.4f, Deep - 0.3f, DeepCeil + 0.4f, -20.8f, -9.4f);
        }
    }
}
