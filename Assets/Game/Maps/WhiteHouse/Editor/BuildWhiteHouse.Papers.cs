using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// What one can read in the ruin, and by it how each zone fell. A dresser writes one line in his room: Read("dining"); and all sheets and writings of that zone hang where they belong. Move one: Read("dining", "Menu", x, y, z, yaw) in the line before it.
    /// The words stand in Tools/maps/whitehouse/papers.json, the plan in S/briefs/WH_PAPERS.md. Never nearer than 0.6 m to a ZmQuest marker; WhitePapers.Look checks it and takes a picture of each.
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        /// <summary>A sheet (prefab P_Paper + Name) or, with Wide above 0, a writing: cell of an atlas on the wall, that many metres wide. At = on the face of the wall, 1.5 m above the floor; yaw = where it looks; Lie = laid down, tilted this much towards the reader.</summary>
        public class Reading { public string Zone, Name, Atlas; public int Cell, Grid; public Vector3 At; public float Yaw, Wide, Lie, Roll; }
        static Reading Sheet(string zone, string name, float x, float y, float z, float yaw, float roll = 0, float lie = 0) => new() { Zone = zone, Name = name, At = new Vector3(x, y, z), Yaw = yaw, Roll = roll, Lie = lie };
        static Reading Writing(string zone, string name, string atlas, int grid, int cell, float x, float y, float z, float yaw, float wide, float roll = 0) => new() { Zone = zone, Name = name, Atlas = atlas, Grid = grid, Cell = cell, At = new Vector3(x, y, z), Yaw = yaw, Wide = wide, Roll = roll };
        /// <summary>On an oval wall. It is made of flat pieces, so a sheet hangs 14 mm off the true oval or its edge sinks in.</summary>
        static Reading Round(string zone, string name, Vector3 c, float rx, float rz, float deg, float y, float roll, bool outside = false) { var o = OvalOut(rx, rz, deg); var p = OnOval(c, rx, rz, deg) + o * (outside ? Inner : -0.014f); return Sheet(zone, name, p.x, c.y + y, p.z, YawOf(outside ? o : -o), roll); }

        /// <summary>Made when first asked for: the numbers of the oval rooms stand in another file, and nobody knows which file is ready first.</summary>
        public static Reading[] Readings => _readings ??= new[]
        {
            Sheet("hall", "HallGuard", 6.05f, 1.6f, 10.8f, S, -2), Sheet("hall", "HallPicture", -6.5f, 1.58f, -1.35f, N, 3), Round("hall", "BlueFloor", Blue, BlueRx, BlueRz, 123, 1.5f, -4), Sheet("hall", "Gate", 11.1f, 1.6f, 2.35f, S, 2),
            Sheet("dining", "Menu", -14.15f, 1.42f, -2.3f, W, 5), Sheet("dining", "Triage", -16.3f, 1.55f, 0.85f, S, -3), Sheet("dining", "Pantry", -16.2f, 1.6f, 1.15f, N, 2),
            Sheet("east_room", "Ella", 14.15f, 1.55f, 7.4f, E, -2), Sheet("east_room", "Music", 17.5f, 1.6f, 10.8f, S, 4), Sheet("east_room", "Lamps", 8.1f, 1.55f, -1.65f, S, -4),
            Sheet("rose", "Rose", -32.2f, Low + 1.55f, 6.35f, S, 3),
            Sheet("west_wing", "Press", -49.85f, Low + 1.6f, 4.3f, E, 1), Sheet("west_wing", "Cabinet", -54.15f, Low + 1.55f, -6.5f, W, -3), Writing("west_wing", "HeadNotVest", "WallStory", 2, 2, -51.02f, Low + 1.75f, -6.2f, W, 1.5f, -2),
            Round("oval_office", "Host", Oval, OvalRx, OvalRz, 97, 1.55f, 2),
            Sheet("east_wing", "Cloak", 40.2f, Low + 1.5f, 2.75f, E, -3), Sheet("east_wing", "Exchange", 54.25f, Low + 1.55f, 5.4f, W, 2), Sheet("east_wing", "Theatre", 28.4f, Low + 1.55f, 6.35f, S, -2),
            Writing("east_wing", "Calls", "WallCalls", 1, 0, 54.25f, Low + 1.65f, 4.35f, W, 1.45f),
            Sheet("bunker", "Bunker", 53.3f, Deep + 1.55f, -7.8f, N, 2),
            Sheet("situation", "Heat", -53.7f, Deep + 1.55f, -12.8f, N, -1),
            Sheet("tunnel", "Levers", -2.35f, Deep + 1.55f, 3.5f, N, 3), Writing("tunnel", "Hurry", "WallStory", 2, 1, -1.6f, Deep + 1.5f, 6.5f, S, 1.9f, 1),
            Sheet("vault", "Vault", -2.9f, Deep + 1.55f, -9f, N, -3), Writing("vault", "Kept", "WallStory", 2, 0, 7.8f, Deep + 1.5f, -1.9f, W, 2, -2),
            Sheet("upstairs", "Nursery", -7.2f, Up + 1.3f, -1.65f, S, -5), Writing("upstairs", "Stairs", "WallStory", 2, 3, 11.05f, Up + 1.65f, -1.35f, N, 1.6f, 2),
            Round("balcony", "Balcony", Yellow, BlueRx, BlueRz, 287, 1.55f, 3, true),
            Sheet("lawn", "Pilot", 9.6f, Low, -27.2f, 200, 0, 30),
        };

        static Reading[] _readings;
        /// <summary>Hangs up everything one can read in a zone.</summary>
        static void Read(string zone) { foreach (var r in Readings.Where(r => r.Zone == zone)) Put(r); }
        /// <summary>One of them somewhere else than in the list (take care that Read(zone) does not hang it a second time: call this before it).</summary>
        static void Read(string zone, string name, float x, float y, float z, float yaw) { var r = Readings.First(r => r.Zone == zone && r.Name == name); r.At = new Vector3(x, y, z); r.Yaw = yaw; }

        public static GameObject Put(Reading r)
        {
            var turn = Quaternion.Euler(0, r.Yaw, 0) * Quaternion.Euler(0, 0, r.Roll); GameObject g;
            if (r.Wide > 0) { var m = AssetDatabase.LoadAssetAtPath<Material>($"{Art}Materials/M_{r.Atlas}.mat"); if (!m) return null; g = Mark(m, r.Grid, r.Cell, r.At, Quaternion.Euler(0, r.Yaw, 0) * Vector3.back, r.Roll, r.Wide, r.Wide).gameObject; g.name = "Writing_" + r.Name; return g; }
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}Props/Paper{r.Name}/P_Paper{r.Name}.prefab"); if (!p) return null; g = (GameObject)PrefabUtility.InstantiatePrefab(p); k?.Adopt(g); if (r.Lie > 0) turn = Quaternion.Euler(0, r.Yaw, 0) * Quaternion.Euler(-90 + r.Lie, 0, r.Roll); g.transform.SetPositionAndRotation(r.At + (r.Lie > 0 ? Vector3.up * (0.02f + 0.15f * Mathf.Sin(r.Lie * Mathf.Deg2Rad)) : Vector3.zero), turn); return g;
        }
        /// <summary>One cell of an atlas (grid x grid, from the upper left) on a wall or floor.</summary>
        public static DecalProjector Mark(Material m, int grid, int cell, Vector3 at, Vector3 into, float roll, float w, float h, float fade = 1, float depth = 0.25f)
        {
            var d = new GameObject("Decal").AddComponent<DecalProjector>(); k?.Adopt(d.gameObject); d.transform.SetPositionAndRotation(at, Quaternion.LookRotation(into, Mathf.Abs(into.y) > 0.9f ? Quaternion.Euler(0, roll, 0) * Vector3.forward : Quaternion.AngleAxis(roll, into) * Vector3.up));
            d.material = m; d.size = new Vector3(w, h, depth); d.pivot = Vector3.zero; d.uvScale = Vector2.one / grid; d.uvBias = new Vector2(cell % grid / (float)grid, 1 - (cell / grid + 1f) / grid); d.fadeFactor = fade; d.drawDistance = 32; d.fadeScale = 0.8f; return d;
        }
    }
}
