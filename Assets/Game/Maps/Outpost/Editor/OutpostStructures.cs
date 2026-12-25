using UnityEngine;
using static Hardscope.EditorTools.OutpostGround;

namespace Hardscope.EditorTools
{
    public static partial class BuildOutpost
    {
        /// <summary>A prop with one plain box around it.</summary>
        static void Stand(string prop, float x, float z, float yaw, Vector3 box, SurfaceType s, float lift = -0.03f) { var p = At(x, z, lift); var g = k.Prop(prop, p, yaw); if (g) foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); Solid(p + Vector3.up * box.y / 2, box, s, Yaw(yaw)); }

        // ---------------------------------------------------------------- command bunker, 14 x 10 m
        const float BunkerFloor = 0.6f, RoofY = 4.05f;
        static void Bunker()
        {
            Group("Bunker"); const float t = 0.5f, x0 = -27, x1 = -13, z0 = 8.5f, z1 = 18.5f, y = BunkerFloor; const float h = RoofY - 0.45f - y; float cx0 = x0 + t / 2, cx1 = x1 - t / 2, cz0 = z0 + t / 2, cz1 = z1 - t / 2; var paint = _mat["WallPaint"];
            k.Slab("Floor", new Vector3(x0, y, z0), new Vector3(x1, y, z1), 0.7f, _floor, _concrete);
            k.Wall("South", new Vector3(x1, y, cz0), new Vector3(x0, y, cz0), h, t, _concrete, paint, new Opening(2.3f, 1.1f, 3.2f, 0.62f), Opening.Door(9.9f, 1.5f, 2.2f));
            k.Wall("West", new Vector3(cx0, y, z0), new Vector3(cx0, y, z1), h, t, _concrete, paint, new Opening(3f, 1.2f, 1.4f, 0.6f), Opening.Door(7.45f, 1.5f, 2.2f));
            k.Wall("North", new Vector3(x0, y, cz1), new Vector3(x1, y, cz1), h, t, _concrete, paint);
            k.Wall("East", new Vector3(cx1, y, z1), new Vector3(cx1, y, z0), h, t, _concrete, paint, Opening.Door(1.05f, 1.5f, 2.2f), new Opening(5f, 1.1f, 3.2f, 0.62f));
            k.Wall("Corridor", new Vector3(-26.5f, y, 15.25f), new Vector3(-13.5f, y, 15.25f), h, 0.3f, paint, paint, Opening.Door(1.3f, 1.4f, 2.2f), Opening.Door(10.2f, 1.4f, 2.2f));
            k.Wall("Divider", new Vector3(-20.6f, y, 15.1f), new Vector3(-20.6f, y, 9f), h, 0.3f, paint, paint, Opening.Door(1.2f, 1.5f, 2.2f));
            k.Slab("Roof", new Vector3(x0 - 0.35f, RoofY, z0 - 0.35f), new Vector3(x1 + 0.35f, RoofY, z1 + 0.35f), 0.45f, _concrete, null, new Rect(-16.71f, 9.99f, 1.42f, 2.02f));
            // Hatch over the operations room, 1.2 x 1.8 m: sun falls through it onto the map table, and people drop in (nobody gets back up). A sprinter's step height would carry them over a hole of this size, so
            // - the two far sides stand up like walls, flush with the hole: the lid (with a clip, because it leans back) and the guard rail. Whoever runs in from the north or east falls.
            // - kerb and concrete trim are one 12 cm thick piece down to the ceiling: a slab edge closer behind the kerb would be a second step to climb out on.
            var hatch = new Vector3(-16f, RoofY, 11f); Model("Hatch", hatch); void Steel(float x, float up, float z, float w, float height, float d, float roll = 0) => Solid(hatch + new Vector3(x, up, z), new Vector3(w, height, d), SurfaceType.Metal, Quaternion.Euler(0, 0, roll));
            foreach (var s in new[] { -1, 1 }) { Steel(s * 0.655f, -0.105f, 0, 0.12f, 0.75f, 2.03f); Steel(0, -0.105f, s * 0.955f, 1.2f, 0.75f, 0.12f); Steel(s * 0.655f, 0.68f, -0.915f, 0.05f, 0.88f, 0.05f); k.Box("HatchTrim", hatch + new Vector3(s * 0.655f, -0.24f, 0), new Vector3(0.11f, 0.48f, 2.02f), _concrete, 0.01f, null, false); k.Box("HatchTrim", hatch + new Vector3(0, -0.24f, s * 0.955f), new Vector3(1.2f, 0.48f, 0.11f), _concrete, 0.01f, null, false); }
            foreach (var up in new[] { 0.68f, 1.1f }) Steel(0, up, -0.915f, 1.35f, 0.05f, 0.05f); Steel(-0.914f, 0.893f, 0, 0.05f, 1.34f, 1.94f, 22); k.Clip(hatch + new Vector3(-0.67f, 0.75f, 0), new Vector3(0.16f, 1.6f, 1.93f));
            // Ceiling beams (4 cm into the ceiling and 10 into the walls: a chamfer that ends at one leaves a groove with a saw-toothed shadow), wall plinth, doorsteps.
            foreach (var x in new[] { -24.2f, -17f }) k.Box("Beam", new Vector3(x, y + h - 0.12f, 12.05f), new Vector3(0.32f, 0.32f, 6.3f), _concrete); foreach (var x in new[] { -24.2f, -20.6f, -17f }) k.Box("Beam", new Vector3(x, y + h - 0.12f, 16.7f), new Vector3(0.32f, 0.32f, 2.8f), _concrete);
            Block("StepS", -23.65f, 7.9f, 2.2f, 0.12f, 1.4f, _floor); Block("StepE", -12.4f, 16.7f, 1.4f, 0.12f, 2.2f, _floor); Block("StepW", -27.6f, 16.7f, 1.4f, 0.12f, 2.2f, _floor);
            foreach (var x in new[] { -13.1f, -19.6f, -22.2f, -26.9f }) k.Box("Buttress", new Vector3(x, y + 1.35f, z0 - 0.08f), new Vector3(0.45f, 2.9f, 0.3f), _concrete, 0.04f); foreach (var z in new[] { 8.7f, 14.9f, 18.3f }) k.Box("Buttress", new Vector3(x1 + 0.08f, y + 1.35f, z), new Vector3(0.3f, 2.9f, 0.45f), _concrete, 0.04f);
            Model("SlitFrame", new Vector3(-16.9f, y + 1.1f, z0 + 0.25f), 180); Model("SlitFrame", new Vector3(x1 - 0.25f, y + 1.1f, 11.9f), 90); Model("DoorSteel", new Vector3(-23.65f, y, cz0), 180); Model("DoorSteel", new Vector3(cx1, y, 16.7f), 90); Model("DoorSteel", new Vector3(cx0, y, 16.7f), 270);
            // Parapet with gaps for the stair (west) and the crates (north-east).
            void Lip(float ax, float az, float bx, float bz) => k.Box("Parapet", new Vector3((ax + bx) / 2, RoofY + 0.2f, (az + bz) / 2), new Vector3(Mathf.Abs(bx - ax) + 0.3f, 0.4f, Mathf.Abs(bz - az) + 0.3f), _concrete, 0.03f);
            Lip(-27.2f, 8.3f, -12.8f, 8.3f); Lip(-12.8f, 8.6f, -12.8f, 18.4f); Lip(-27.2f, 18.7f, -16.6f, 18.7f); Lip(-13.4f, 18.7f, -12.8f, 18.7f); Lip(-27.2f, 8.6f, -27.2f, 13.9f); Lip(-27.2f, 16f, -27.2f, 18.4f);
            void Roof(float x, float z, float yaw, bool big = false) { var q = Yaw(yaw); var p = new Vector3(x, RoofY - 0.02f, z); k.Prop(big ? "Bags_Wall35" : "Bags_Wall2", p, q); Solid(p + Vector3.up * 0.53f, new Vector3(big ? 3.7f : 2.25f, 1.06f, 0.66f), SurfaceType.Sand, q); }
            Roof(-17.6f, 8.85f, 0, true); Roof(-13.35f, 10.6f, 90, true); Roof(-13.35f, 15.6f, 90); Roof(-22.8f, 8.85f, 180); Roof(-18.6f, 18.1f, 0); k.Prop("Bags_Pile", new Vector3(-21f, RoofY, 17.5f), 30); k.Prop("Bags_Three", new Vector3(-17.9f, RoofY, 12.5f), 80);
            var ac = new Vector3(-20.6f, RoofY, 14.2f); k.Prop("AirconUnit", ac, 90); k.Prop("AirconUnit", ac + new Vector3(0.9f, 0, 0.1f), 95); Solid(ac + new Vector3(0.4f, 0.5f, 0), new Vector3(1.4f, 1f, 1.8f), SurfaceType.Metal); var tank = new Vector3(-24.6f, RoofY, 10.9f); k.Prop("WaterTote", tank, 6); Model("VentPipe", new Vector3(-18f, RoofY, 16.4f), 40); Model("VentPipe", new Vector3(-22.4f, RoofY, 12.6f), 200); k.Prop("SatDish", new Vector3(-25.4f, RoofY, 17.2f), 150);
            // Two ways up.
            var foot = At(-28.25f, 9f); k.Stairs("StairW", foot, 0, 1.4f, RoofY - foot.y, 5.2f, _concrete); var ly = Height(-28.25f, 15f); k.Box("StairLanding", new Vector3(-28.15f, (RoofY + ly - 0.3f) / 2, 14.9f), new Vector3(1.6f, RoofY - ly + 0.3f, 1.4f), _concrete); k.Pipe("StairRail", 0.022f, _green, true, foot + new Vector3(-0.66f, 0, 0), foot + new Vector3(-0.66f, 1f, 0), new Vector3(-28.91f, RoofY + 1f, 14.2f), new Vector3(-28.91f, RoofY + 1f, 15.55f), new Vector3(-28.91f, RoofY, 15.55f)); for (var i = 1; i < 5; i++) { var a = i / 5f; var p = foot + new Vector3(-0.66f, a * (RoofY - foot.y), a * 5.2f); k.Pipe("StairPost", 0.018f, _green, false, p, p + Vector3.up); }
            Crate(-16.35f, 19.65f, 0); Crate(-14.95f, 19.65f, 0); Crate(-14.95f, 19.65f, 3, 1.2f, 1.2f);
            BunkerRooms(y, h);
        }
        static void BunkerRooms(float y, float h)
        {
            Group("BunkerRooms"); Vector3 F(float x, float z, float up = 0) => new(x, y + up, z);
            void Put(string n, float x, float z, float yaw, float up = 0) => k.Prop(n, F(x, z, up), yaw);
            // Operations: map table in the light of the slits, radios and desks along the inner wall.
            Model("MapTable", F(-17f, 12.7f), 8); Solid(F(-17f, 12.7f, 0.44f), new Vector3(2.4f, 0.88f, 1.2f), SurfaceType.Wood, Yaw(8)); OnGround("M_Map", -17f, 12.7f, 8, 1.7f, 1.05f, 1, y + 0.875f, 15); Put("DeskLamp", -16.1f, 12.4f, 200, 0.875f); Put("RadioSet", -17.8f, 12.9f, 30, 0.875f); Put("AmmoCan", -16.3f, 13f, 70, 0.875f);
            Put("DeskMetal", -19.9f, 10.4f, 90); Put("RadioOld", -20f, 10.0f, 90, 0.79f); Put("RadioSet", -20f, 10.8f, 95, 0.79f); Put("RadioSet", -20f, 10.8f, 91, 0.925f); Put("ChairPlastic", -18.9f, 10.5f, 250); k.Box("BoardFrame", F(-13.514f, 14.28f, 1.55f), new Vector3(0.03f, 1f, 1.36f), _mat["PaintTan"], 0.006f, null, false); Board("S_Board", F(-13.532f, 14.28f, 1.55f), Yaw(270), 1.29f, 0.93f); Put("ShelfSteel1", -19.9f, 14.76f, 180); Put("CrateMunition", -14f, 9.6f, 90); Put("CrateMunition", -14f, 9.6f, 84, 0.4f); Put("CrateAmmoGreen", -15.2f, 9.5f, 5); Put("CaseMissile", -18.4f, 9.45f, 2); Put("Extinguisher", -13.8f, 13.9f, 270);
            // Bunk and signals room, flag A.
            Put("BunkBed", -25.9f, 10.3f, 90); Put("BunkBed", -21.4f, 9.7f, 90); Put("CrateMilitary2", -25.9f, 13.6f, 90); Put("UtilityBox2", -26.1f, 14.7f, 90); Put("ShelfSteel2", -21.2f, 14.6f, 180); Put("BoxCardboard", -21.7f, 14.5f, 20); Put("BoxCardboard", -21.65f, 14.45f, 50, 0.34f); Put("Jerrycan", -25f, 9.3f, 40); Put("FoldingChairs", -22.6f, 10.6f, 130);
            // Corridor.
            Put("CrateAmmoOld", -19.6f, 17.7f, 0); Put("CrateAmmoOld", -19.5f, 17.7f, 6, 0.41f); Put("CrateShells", -18.4f, 17.7f, 2); Put("GasBottle", -22.8f, 17.7f, 0); Put("GasBottle", -23.25f, 17.72f, 80); Put("PowerBox", -17.4f, 15.45f, 0, 1.4f); Put("Extinguisher", -21.4f, 15.6f, 0);
            OnWall("M_Map", new Vector3(-18.35f, y + 1.65f, 15.1f), Vector3.forward, 1.9f, 1.35f); OnWall("M_Map", new Vector3(-20.75f, y + 1.6f, 10.4f), Vector3.right, 1.3f, 1f, 1, 2); OnWall("S_Low", new Vector3(-20.45f, y + 2.45f, 13.15f), Vector3.left, 1.2f, 0.6f, 0.9f);
            // Conduit and lamps.
            foreach (var (a, b) in new[] { (F(-26.4f, 15.55f, h - 0.35f), F(-13.6f, 15.55f, h - 0.35f)), (F(-26.4f, 9.12f, h - 0.4f), F(-13.6f, 9.12f, h - 0.4f)), (F(-20.35f, 9.1f, h - 0.3f), F(-20.35f, 15f, h - 0.3f)) }) { k.Pipe("Conduit", 0.028f, _green, false, a, b); k.Pipe("Conduit", 0.018f, _mat["Rubber"], false, a + new Vector3(0, -0.07f, 0.01f), b + new Vector3(0, -0.07f, 0.01f)); }
            k.Pipe("Drop", 0.018f, _green, false, F(-17.4f, 15.55f, h - 0.35f), F(-17.4f, 15.55f, 1.85f)); k.Pipe("Duct", 0.16f, _iron, false, F(-26.4f, 17.75f, h - 0.25f), F(-13.6f, 17.75f, h - 0.25f));
            void Tube(float x, float z, float yaw, float power) { k.Box("LampBody", F(x, z, h - 0.33f), new Vector3(1.3f, 0.07f, 0.16f), _green, 0.01f, Yaw(yaw), false); k.Box("LampTube", F(x, z, h - 0.385f), new Vector3(1.2f, 0.04f, 0.05f), _mat["LampTube"], 0.01f, Yaw(yaw), false); if (power > 0) k.Lamp("Tube", F(x, z, h - 0.5f), new Color(1f, 0.93f, 0.8f), power, 8); }
            Tube(-17f, 11.4f, 0, 5f); Tube(-23.4f, 12.2f, 90, 4.5f); Tube(-16f, 16.7f, 0, 3.5f); Tube(-24f, 16.7f, 0, 3.5f);
        }

        // ---------------------------------------------------------------- the wreck
        static void Crash()
        {
            Group("Crash"); // nose north-west, torn off behind the cabin, tail thrown to the south-east
            var q = Yaw(-45) * Quaternion.Euler(2.5f, 0, -7); var c = At(-1.6f, 1.6f, -0.18f); var body = c + Yaw(-45) * new Vector3(0, 0, -1.6f); Model("Wreck", body, q, "Wreck_Front", 1f);
            void S(float x, float y, float z, float w, float h, float d) => Solid(body + q * new Vector3(x, y, z), new Vector3(w, h, d), SurfaceType.Metal, q); // x right, z towards the nose, metres in the helicopter's frame
            S(0, 1.05f, 4.25f, 1.35f, 1.9f, 2.6f); S(0, 0.75f, 5.9f, 0.9f, 1.1f, 1.1f); S(0, 1.6f, -1.6f, 1.75f, 2.7f, 3.1f); S(0, 2.35f, 1.4f, 1.7f, 1.1f, 3.0f); S(0, 0.2f, 1.4f, 1.6f, 0.36f, 3.0f); S(0, 1.1f, 0.6f, 1.55f, 1.6f, 1.3f); S(-1.9f, 1.35f, -0.7f, 1.7f, 0.35f, 1.3f); S(0, 3.55f, 0.45f, 0.5f, 0.9f, 0.5f);
            var tail = At(7f, -5.8f, -1f); var tq = Yaw(-52) * Quaternion.Euler(-6, 0, -24); Model("Wreck", tail, tq, "Wreck_Tail", 0.8f); void T(float x, float y, float z, float w, float h, float d) => Solid(tail + tq * new Vector3(x, y, z), new Vector3(w, h, d), SurfaceType.Metal, tq);
            T(0, 1.75f, 2.2f, 1.1f, 1.3f, 2.4f); T(-0.05f, 1.85f, -0.3f, 0.75f, 0.95f, 2.8f); T(-0.3f, 2.5f, -3f, 0.35f, 1.8f, 1.7f);
            var w = At(1.6f, 6.1f, 0.18f); Model("Wreck", w, Yaw(20) * Quaternion.Euler(4, 0, 8), "Wreck_Wing"); Solid(w + new Vector3(0, 0.1f, 0), new Vector3(2, 0.5f, 1.3f), SurfaceType.Metal, Yaw(20));
            void Loose(string part, float x, float z, float yaw, float lift = 0.02f, float tilt = 0) { var (p, q) = Lie(x, z, yaw, 0.8f, part.Contains("Blade") ? 5 : 1.2f, -lift); Model("Wreck", p, q * Quaternion.Euler(tilt, 0, 0), part); }
            Loose("Wreck_Blade1", 5.4f, 9.2f, 62, 0); Loose("Wreck_Blade2", 8.7f, -0.8f, 8, 0.03f, 4); Loose("Wreck_Panel1", 3.1f, -0.2f, 40); Loose("Wreck_Panel2", 4.4f, -2.2f, 130, 0.05f, 8); Loose("Wreck_Panel3", 1.2f, -3.9f, 10); Loose("Wreck_Panel4", -3.2f, -0.9f, 75, -0.05f); Loose("Wreck_Panel1", 8.8f, -1.8f, 200); Loose("Wreck_Panel3", 10.6f, -10.6f, 90); Loose("Wreck_Panel3", -7.4f, 1.2f, 300);
            Bags(-7.4f, -3.4f, 60, 2.6f); Hide(-8.3f, -3.9f, 60); k.Prop("ScrapPile", At(4.9f, 0.9f, -0.05f), 70, 0.8f);
        }

        // ---------------------------------------------------------------- tents
        /// <summary>Centre, and whether the ridge runs north-south (0) or east-west (90). 6 x 12 m each.</summary>
        static readonly (float x, float z, float yaw, string id)[] TentPlan = { (10.5f, -21f, 0, "Triage"), (19.5f, -21f, 0, "Ward"), (22f, -9f, 90, "Mess") };
        static void Tents()
        {
            foreach (var (x, z, yaw, id) in TentPlan)
            {
                Group("Tent_" + id); var q = Yaw(yaw); var c = At(x, z); Vector3 P(float a, float b, float d) => c + q * new Vector3(a, b, d); Model("Tent", c, yaw + (id == "Ward" ? 180 : 0), id == "Mess" ? "Tent_(Roof|Walls|Frame)" : null, 0.5f);
                foreach (var s in new[] { -1, 1 })
                {
                    var slope = Mathf.Atan2(1.3f, 3f) * Mathf.Rad2Deg; Solid(P(s * 2.98f, 0.97f, 0), new Vector3(0.05f, 1.95f, 12), SurfaceType.Fabric, q); Solid(P(s * 1.5f, 2.6f, 0), new Vector3(3.3f, 0.05f, 12.3f), SurfaceType.Fabric, q * Quaternion.Euler(0, 0, -s * slope));
                    foreach (var e in new[] { -1, 1 }) { Solid(P(s * 2.14f, 1.2f, e * 5.97f), new Vector3(1.7f, 2.4f, 0.05f), SurfaceType.Fabric, q); if (s > 0) Solid(P(0, 2.7f, e * 5.97f), new Vector3(2.6f, 0.9f, 0.05f), SurfaceType.Fabric, q); }
                }
                k.Reflection(P(0, 1.6f, 0), yaw == 0 ? new Vector3(6, 3.2f, 12) : new Vector3(12, 3.2f, 6), 128, 0.6f);
            }
            Group("TentFurniture"); void Bed(float x, float z, float yaw) { k.Prop("HospitalBed", At(x, z), yaw); }
            void Cot(float x, float z, float yaw) { Model("Cot", At(x, z), yaw); Solid(At(x, z, 0.22f), new Vector3(1.9f, 0.44f, 0.7f), SurfaceType.Fabric, Yaw(yaw)); }
            void Table(float x, float z, float yaw) { Model("FieldTable", At(x, z), yaw); Solid(At(x, z, 0.38f), new Vector3(1.8f, 0.76f, 0.75f), SurfaceType.Wood, Yaw(yaw)); } Vector3 On(float x, float z, float up) => At(x, z, up);
            Bed(8.75f, -24.4f, 0); Bed(8.75f, -21.8f, 4); Bed(8.75f, -19.2f, -3); Table(12.9f, -22.8f, 90); k.Prop("BoxCardboard", On(12.9f, -22.3f, 0.755f), 40); k.Prop("CratePlastic", On(12.8f, -23.2f, 0.755f), 80); k.Prop("CratePlastic", At(12.8f, -21.4f), 15); k.Prop("CratePlastic", At(12.85f, -21.4f, 0.26f), 5); k.Prop("ShelfSteel2", At(12.9f, -18f), 270, 0.9f); k.Prop("CrateMilitary2", At(12.9f, -25f), 88); foreach (var (x, z) in new[] { (9.6f, -23.6f), (9.7f, -20.9f), (17.0f, -19.2f) }) k.Prop("IVStand", At(x, z), x * 60); k.Prop("MedCabinet", At(12.55f, -16.6f), 270); // both clear of the cloth: the roof is 2.1 m high at the shelf, the cabinet's open door reaches 0.55 m east
            Cot(21.4f, -24.8f, 0); Cot(21.4f, -23.2f, 2); Cot(21.4f, -21.5f, -2); Cot(21.4f, -19.7f, 3); Cot(17.6f, -20f, 1); Cot(17.6f, -18.3f, -3); k.Prop("CrateMunition", At(17.3f, -23f), 0); k.Prop("CrateMunition", At(17.3f, -23f, 0.4f), 5); k.Prop("CrateAmmoOld", At(17.3f, -24.4f), 92); k.Prop("BoxCardboard", At(17.2f, -21.7f), 10); k.Prop("Jerrycan", At(22.1f, -17.6f), 30);
            Table(19.8f, -7.4f, 0); Table(21.6f, -7.4f, 0); Table(24.4f, -10.6f, 0); Table(22.6f, -10.6f, 0); foreach (var (x, z) in new[] { (20.7f, -6.75f), (20.7f, -8.1f), (23.5f, -9.95f), (23.5f, -11.25f) }) { Model("BenchPlank", At(x, z), 0); } k.Prop("CratePlastic", On(19.4f, -7.4f, 0.755f), 20); k.Prop("Jerrycan", On(25f, -10.6f, 0.755f), 80); k.Prop("CrateWood2", At(26.6f, -7f), 90); k.Prop("CrateWood2", At(26.7f, -7.1f, 0.46f), 84); k.Prop("CrateWood1", At(26.6f, -8.3f), 10); k.Prop("GasBottle", At(17.2f, -11.2f), 0); k.Prop("GasBottle", At(17.65f, -11.3f), 60); k.Prop("ChairPlastic", At(18.6f, -10.3f), 120);
        }

        // ---------------------------------------------------------------- motor pool
        const float CarportY = 3.72f;
        static void MotorPool()
        {
            Group("MotorPool"); const float x0 = 14.5f, x1 = 28.5f, z0 = 0f, z1 = 8f; k.Slab("Hardstand", new Vector3(x0 - 0.6f, 0.18f, z0 - 0.6f), new Vector3(x1 + 0.4f, 0.18f, z1 + 0.6f), 0.4f, _floor);
            Model("Carport", new Vector3(21.5f, 0.18f, 4f), 180, null, 0.5f); Solid(new Vector3(21.5f, CarportY - 0.05f, 4f), new Vector3(14.8f, 0.09f, 8.8f), SurfaceType.Metal, Quaternion.Euler(1.43f, 0, 0)); for (var i = 0; i < 4; i++) foreach (var z in new[] { z0, z1 }) Solid(new Vector3(x0 + i * 14f / 3, 1.9f, z), new Vector3(0.18f, 3.5f, 0.18f), SurfaceType.Metal);
            Btr(24.2f, 4.2f, 93); TruckUral(14.7f, -3.7f, 102); Container("ContainerOpen_Tan", 24.8f, 10f, 0); Crate(20.6f, 10.2f, 0);
            Model("Workbench", new Vector3(16.4f, 0.18f, 7.3f), 180); Solid(new Vector3(16.4f, 0.65f, 7.3f), new Vector3(2.2f, 0.94f, 0.75f), SurfaceType.Wood); Solid(new Vector3(16.4f, 1.53f, 7.66f), new Vector3(2.2f, 0.85f, 0.03f), SurfaceType.Wood); Vector3 W(float x, float z, float up) => new(x, 0.18f + up, z);
            k.Prop("BenchVice", W(15.6f, 7.1f, 0.925f), 180); k.Prop("Toolbox", W(16.5f, 7.35f, 0.925f), 200); k.Prop("DrillPress", W(17.2f, 7.4f, 0.925f), 180); k.Prop("ToolChest", W(18.2f, 7.4f, 0), 180); k.Prop("Compressor", W(19.8f, 7.2f, 0), 90); k.Prop("Jerrycan", W(15.1f, 6.7f, 0), 50); k.Prop("Jerrycan", W(15.2f, 6.4f, 0), 80); k.Prop("PipeWrench", W(16f, 7.0f, 0.93f), Quaternion.Euler(90, 40, 0)); k.Prop("ShelfSteel1", W(15f, 5.6f, 0), 90);
            foreach (var (x, z, y) in new[] { (27.2f, -1.9f, 0f), (27.85f, -2.2f, 30f), (28.3f, -1.6f, 80f), (27.7f, -1.5f, 140f), (28.6f, -2.3f, 200f) }) k.Prop(y > 100 ? "BarrelRust" : "Barrel3", At(x, z), y); k.Prop("BarrelBlue", At(26.6f, -1.6f), 0);
            Stand("FuelTanks", 26.8f, -4.5f, 92, new Vector3(2.6f, 1.72f, 3.1f), SurfaceType.Metal); Stand("TyreStack", 22.5f, -2.4f, 60, new Vector3(1.05f, 1f, 2f), SurfaceType.Fabric); foreach (var (x, z, yw) in new[] { (20.6f, -1.6f, 0f), (17.7f, 8.9f, 30f), (13.4f, 6.8f, 70f) }) k.Prop("TyreOld", At(x, z, 0.02f), Quaternion.Euler(90, yw, 0));
            Hide(18.3f, 8.5f, 180); Hide(20.4f, 11.3f, 180); Hide(24.5f, -2.1f, 265); Hide(24.6f, -4.4f, 265); Hide(14.8f, -1.6f, 200); Hide(19.4f, 5f, 260);
        }
        static void Btr(float x, float z, float yaw) { var p = new Vector3(x, 0.16f, z); var q = Yaw(yaw); k.Prop("BTR", p, q); Solid(p + q * new Vector3(0, 1.2f, 0), new Vector3(2.7f, 1.75f, 7.3f), SurfaceType.Metal, q); Solid(p + q * new Vector3(0, 2.3f, 0.6f), new Vector3(1.6f, 0.5f, 1.8f), SurfaceType.Metal, q); }
        /// <summary>Canvas-topped truck: bullets pass through the cover but not the bed, cab or engine. Front = +Z.</summary>
        static void TruckUral(float x, float z, float yaw)
        {
            var p = At(x, z, -0.05f); var q = Lean(x, z, yaw, 0.6f); k.Prop("TruckUral", p, q); void S(float a, float b, float c, float w, float h, float d, SurfaceType s = SurfaceType.Metal) => Solid(p + q * new Vector3(a, b, c), new Vector3(w, h, d), s, q);
            S(0, 1.1f, -1.5f, 2.45f, 1f, 4.2f); S(0, 1.65f, 1.4f, 2.3f, 2f, 1.6f); S(0, 1.2f, 2.95f, 2f, 1.3f, 1.5f); foreach (var s in new[] { -1, 1 }) { S(s * 1.2f, 2.35f, -1.5f, 0.05f, 1.6f, 4.2f, SurfaceType.Fabric); S(0, 2.35f, -1.5f + s * 2.08f, 2.4f, 1.6f, 0.05f, SurfaceType.Fabric); } S(0, 3.14f, -1.5f, 2.4f, 0.05f, 4.2f, SurfaceType.Fabric);
        }
        /// <summary>Box-bodied truck. Front = +Z.</summary>
        static void TruckBox(float x, float z, float yaw) { var p = At(x, z, -0.05f); var q = Lean(x, z, yaw, 0.6f); k.Prop("TruckBox", p, q); Solid(p + q * new Vector3(0, 1.65f, -0.85f), new Vector3(2.25f, 2.05f, 4f), SurfaceType.Metal, q); Solid(p + q * new Vector3(0, 1.3f, 2f), new Vector3(2.1f, 1.9f, 1.7f), SurfaceType.Metal, q); }
        static void Ambulance(float x, float z, float yaw) { var p = At(x, z, -0.05f); var q = Yaw(yaw); k.Prop("AmbulanceOld", p, q); Solid(p + q * new Vector3(0, 1.3f, 0), new Vector3(5.1f, 2.1f, 2f), SurfaceType.Metal, q); }
        static void Pickup(float x, float z, float yaw) { var p = At(x, z, -0.04f); var q = Lean(x, z, yaw); k.Prop("PickupArmed", p, q); Solid(p + q * new Vector3(0, 0.75f, 0), new Vector3(1.7f, 0.9f, 4.8f), SurfaceType.Metal, q); Solid(p + q * new Vector3(0, 1.35f, 0.2f), new Vector3(1.45f, 0.45f, 1.6f), SurfaceType.Metal, q); }
        static void CarBurnt(float x, float z, float yaw) { var p = At(x, z, -0.12f); var q = Lean(x, z, yaw); k.Prop("CarBurnt", p, q); Solid(p + q * new Vector3(0, 0.55f, 0), new Vector3(4.3f, 0.85f, 1.8f), SurfaceType.Metal, q); Solid(p + q * new Vector3(0, 1.2f, 0), new Vector3(2.3f, 0.5f, 1.5f), SurfaceType.Metal, q); }
        /// <summary>20 ft container open at both ends: run through it, or climb it.</summary>
        static void Container(string model, float x, float z, float yaw)
        {
            var q = Yaw(yaw); var c = At(x, z); Model(model, c, yaw); void W(Vector3 p, Vector3 s, SurfaceType t = SurfaceType.Metal) => Solid(c + q * p, s, t, q);
            W(new Vector3(0, 0.07f, 0), new Vector3(6.06f, 0.16f, 2.44f), SurfaceType.Wood); W(new Vector3(0, 2.57f, 0), new Vector3(6.06f, 0.08f, 2.44f)); foreach (var s in new[] { -1, 1 }) W(new Vector3(0, 1.3f, s * 1.18f), new Vector3(6.06f, 2.5f, 0.05f));
            foreach (var s in new[] { -1, 1 }) k.Lamp("Fill", c + q * new Vector3(s * 1.5f, 1.9f, 0), new Color(1f, 0.94f, 0.85f), 0.8f, 3.5f); // what the bright ground at both ends throws in; without it dark paint is a black hole
        }
        static void GuardShack(float x, float z)
        {
            var y = Height(x, z); const float h = 1.4f; k.Wall("ShackS", new Vector3(x + h, y, z - h), new Vector3(x - h, y, z - h), 2.7f, 0.05f, _ply); k.Wall("ShackW", new Vector3(x - h, y, z - h), new Vector3(x - h, y, z + h), 2.7f, 0.05f, _ply, _ply, Opening.Window(0.8f, 1.3f, 0.9f, 1.05f));
            k.Wall("ShackN", new Vector3(x - h, y, z + h), new Vector3(x + h, y, z + h), 2.7f, 0.05f, _ply, _ply, Opening.Window(0.7f, 1.4f, 0.9f, 1.05f)); k.Wall("ShackE", new Vector3(x + h, y, z + h), new Vector3(x + h, y, z - h), 2.7f, 0.05f, _ply, _ply, Opening.Door(0.7f, 1.3f, 2.1f)); Model("ShackFrame", new Vector3(x, y, z), 180); k.Lamp("Fill", new Vector3(x, y + 1.7f, z), new Color(1f, 0.94f, 0.85f), 0.9f, 3f); Solid(new Vector3(x, y + 2.8f, z), new Vector3(3.4f, 0.08f, 3.6f), SurfaceType.Metal);
            k.Prop("ChairPlastic", new Vector3(x - 0.7f, y, z - 0.6f), 40); k.Prop("CrateMilitary2", new Vector3(x - 0.6f, y, z + 1f), 0); Bags(x, z + 2f, 0, 2); Bags(x - 2f, z - 0.2f, 90, 2); Model("BarrierArm", At(x - 1.9f, z + 2.6f), 180);
        }

        // ---------------------------------------------------------------- guard towers
        /// <summary>A tower's own frame: stairs at local -Z, the side it watches at +Z and +X. The northern tower is the mirror image of the southern one.</summary>
        readonly struct Frame { public readonly Vector3 C; public readonly Quaternion Q; public readonly bool Mirror; public Frame(Vector3 c, float yaw, bool mirror) { C = c; Q = Quaternion.Euler(0, yaw, 0); Mirror = mirror; } public Vector3 Dir(float x, float y, float z) => Q * new Vector3(Mirror ? -x : x, y, z); public Vector3 P(float x, float y, float z) => C + Dir(x, y, z); }
        static Frame SwTower => new(At(-28.4f, -6.4f), 0, false); static Frame NTower => new(At(6.4f, 28.4f), -90, true);
        const float DeckY = 5f;
        static Vector3 Deck(Frame f, float x, float z) => f.P(x, DeckY, z);
        static void Towers()
        {
            foreach (var (f, id) in new[] { (SwTower, "TowerMirror"), (NTower, "Tower") }) // the import turns x round, so each model is the other one's mirror image: what you see has to lie on what you walk on
            {
                Group(id); Model(id, f.C, f.Q, null, 0.5f); void B(float x, float y, float z, float sx, float sy, float sz, SurfaceType s) => Solid(f.P(x, y, z), new Vector3(sx, sy, sz), s, f.Q);
                B(0.6f, DeckY - 0.06f, 0, 4.2f, 0.12f, 3.6f, SurfaceType.Wood); B(2f, DeckY - 0.06f, -2.5f, 1.4f, 0.12f, 1.42f, SurfaceType.Wood); B(-2.6f, 2.44f, -3.3f, 1.4f, 0.12f, 2.9f, SurfaceType.Wood);
                foreach (var (xa, ya, xb, yb, z) in new[] { (1.45f, -0.05f, -1.9f, 2.5f, -4.05f), (-1.9f, 2.5f, 1.3f, 5f, -2.55f) }) { var a = f.P(xa, ya, z); var b = f.P(xb, yb, z); var d = b - a; Solid((a + b) / 2 - Quaternion.LookRotation(d) * Vector3.up * 0.06f, new Vector3(1.3f, 0.12f, d.magnitude), SurfaceType.Wood, Quaternion.LookRotation(d)); }
                foreach (var x in new[] { -1.4f, 2.6f }) foreach (var z in new[] { -1.7f, 1.7f }) B(x, 3.7f, z, 0.16f, 7.9f, 0.16f, SurfaceType.Wood);
                B(0.6f, 7.62f, 0, 4.9f, 0.08f, 4.5f, SurfaceType.Metal); B(0.6f, DeckY + 0.42f, 1.84f, 4.2f, 1.2f, 0.03f, SurfaceType.Metal); B(2.74f, DeckY + 0.42f, 0, 0.03f, 1.2f, 3.6f, SurfaceType.Metal);
                void Thin(float x, float z, float yaw) => k.Prop("Bags_Thin2", f.P(x, DeckY - 0.01f, z), f.Q * Yaw(yaw)); Thin(-0.45f, 1.5f, 0); Thin(1.6f, 1.52f, 180); Thin(2.38f, 0.1f, 90); B(0.6f, DeckY + 0.47f, 1.52f, 4.0f, 0.95f, 0.42f, SurfaceType.Sand); B(2.4f, DeckY + 0.47f, 0.1f, 0.42f, 0.95f, 2.3f, SurfaceType.Sand);
                B(-1.45f, DeckY + 0.5f, 0, 0.08f, 0.95f, 3f, SurfaceType.Wood); B(-0.1f, DeckY + 0.5f, -1.75f, 2.4f, 0.95f, 0.08f, SurfaceType.Wood); B(-3.25f, 3f, -3.3f, 0.08f, 0.95f, 2.8f, SurfaceType.Wood); B(-2.6f, 3f, -4.74f, 1.2f, 0.95f, 0.08f, SurfaceType.Wood); B(2.66f, DeckY + 0.5f, -2.5f, 0.08f, 0.95f, 1.3f, SurfaceType.Wood);
                k.Prop("CrateAmmoGreen", f.P(-0.9f, DeckY, -1.3f), f.Q * Yaw(4)); k.Prop("AmmoCan", f.P(0.5f, DeckY, 1.1f), f.Q * Yaw(70)); k.Prop("Searchlight", f.P(2.4f, DeckY + 0.98f, 1.5f), f.Q * Yaw(f.Mirror ? -45 : 45)); k.Prop("ChairPlastic", f.P(-0.6f, DeckY, -0.3f), f.Q * Yaw(30));
                // Bastions packed around the feet.
                foreach (var z in new[] { -0.85f, 0.85f }) { k.Prop("Hesco3", f.P(0.6f, -0.06f, z), f.Q * Yaw(z > 0 ? 0 : 180)); } B(0.6f, 0.62f, 0, 3.2f, 1.45f, 2.75f, SurfaceType.Sand); { var m = f.P(0.6f, 0, 0); var e = f.Dir(1, 0, 0); _spills.Clear(); Drift(new Vector2(m.x, m.z), new Vector2(e.x, e.z), 1.6f, 1.38f); }
            }
        }
    }
}
