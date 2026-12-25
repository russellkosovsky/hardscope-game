using Unity.AI.Navigation;
using UnityEngine;
using static Hardscope.EditorTools.HighlineLayout;

namespace Hardscope.EditorTools
{
    public static partial class BuildHighline
    {
        /// <summary>Given for the east side; the west gets the mirror image.</summary>
        static void Both(MarkerType t, float x, float y, float z, float yaw, string id = "") { k.Marker(t, V(x, y, z), yaw, id); k.Marker(t, V(-x, y, z), -yaw, id); }

        static void Gameplay()
        {
            k.Group("Spawns"); foreach (var p in Spawns) { k.Marker(MarkerType.SpawnBravo, V(p.x, 0, p.y), p.z); k.Marker(MarkerType.SpawnAlpha, V(-p.x, 0, p.y), -p.z); }
            foreach (var (x, y, z, yaw) in new (float, float, float, float)[] { (32.8f, 0, 13.0f, 220), (31.2f, 0, -8.4f, 250), (25.2f, 0, 14.0f, 250), (25.2f, 0, -8.8f, 200), (25.3f, 0, 0.6f, 180), (25.4f, Up, 7.0f, 300), (18.6f, Up, 14.4f, 250), (25.0f, Down, -5.6f, 200), (31.6f, Down, -14.0f, 270), (14.6f, Down, -14.0f, 0), (19.2f, 0, 14.6f, 200), (20.4f, 0, -13.4f, 300) }) Both(MarkerType.SpawnAny, x, y, z, yaw);
            k.Group("Flags"); k.Marker(MarkerType.Flag, FlagA, 90, "A", radius: 4); k.Marker(MarkerType.Flag, FlagB, 180, "B", radius: 4); k.Marker(MarkerType.Flag, FlagC, 270, "C", radius: 4);

            k.Group("Snipe"); Both(MarkerType.Snipe, 14.7f, Up, 14.4f, 268, "bridge"); Both(MarkerType.Snipe, 14.5f, Up, 7.2f, 262, "bridge"); Both(MarkerType.Snipe, 14.2f, Up, 2.9f, 250, "bridge"); Both(MarkerType.Snipe, 3.2f, Up, -11.8f, 330, "scaffold");
            Both(MarkerType.Snipe, 22.9f, 2.6f, -9.4f, 265, "south"); Both(MarkerType.Snipe, 25.2f, 0, -13.4f, 270, "south"); Both(MarkerType.Snipe, 22.8f, 0, 12.4f, 268, "north"); Both(MarkerType.Snipe, 17.4f, Down, -1.4f, 270, "under"); Both(MarkerType.Snipe, 8.4f, Up, 11.6f, 200, "bridge");

            k.Group("CoverPoints");
            foreach (var (x, y, z, yaw) in new (float, float, float, float)[]
            {
                (7.1f, 0, -4.8f, 270), (6.2f, 0, -0.4f, 270), (4.1f, 0, 2.7f, 270), (8.6f, 0, -12.6f, 270), (3.7f, 0, -11.9f, 270), (3.3f, Up, -12.4f, 330), (16.3f, 0, 13.9f, 270), (19.5f, 0, 11.6f, 270), (22.7f, 0, 14.0f, 270), (17.0f, 0, 9.0f, 270),
                (17.3f, 0, 0.2f, 270), (15.6f, 0, -1.6f, 270), (18.9f, 0, -10.4f, 270), (16.3f, 0, -9.0f, 270), (16.9f, 0, -13.8f, 270), (18.1f, Up, 10.4f, 270), (17.4f, Up, 3.2f, 270), (21.8f, Up, 12.4f, 270), (24.9f, Up, 8.6f, 270), (25.6f, Up, 13.4f, 270),
                (16.0f, Down, -8.6f, 270), (16.9f, Down, -1.8f, 270), (23.0f, Down, -9.2f, 270), (24.7f, Down, -13.6f, 270), (18.2f, Down, -12.8f, 270), (6.4f, Down, -1.6f, 270), (3.8f, Down, 1.9f, 270), (24.6f, 0, 11.0f, 270)
            }) Both(MarkerType.Cover, x, y, z, yaw);

            k.Group("Lanes");
            void Lane(string id, params (float x, float y, float z)[] east) { for (var i = 0; i < east.Length; i++) { var p = east[i]; k.Marker(MarkerType.Lane, V(-p.x, p.y, p.z), 90, id); if (p.x > 0.01f) k.Marker(MarkerType.Lane, V(p.x, p.y, p.z), 270, id); } }
            Lane("bridge", (25.2f, 4f, 12.6f), (18.7f, 4f, 7.8f), (14.9f, 4f, 11.8f), (10f, 4f, 11.6f), (5f, 4f, 11.6f), (2.5f, 4f, 11.6f));
            Lane("deck", (25.2f, 0, 3.4f), (17.5f, 0, -2.3f), (14.2f, 0, 1.8f), (10.4f, 0, 2.2f), (6.8f, 0, 2.0f), (2.4f, 0, -4.4f));
            Lane("north", (25.0f, 0, 7.4f), (20.2f, 0, 12.6f), (14.4f, 0, 6.0f), (2.4f, 0, 9.4f), (0f, 0, 7.4f));
            Lane("south", (25.2f, 0, -11.6f), (20.2f, 0, -13.0f), (15.6f, 0, -12.6f), (11.8f, 0, -12.4f), (5f, 0, -12f), (0, 0, -12.6f));
            Lane("scaffold", (10.0f, 0, -10.4f), (3.2f, 4f, -10.4f), (0, 4f, -11f));
            Lane("under", (30.5f, -4f, -12.9f), (25.2f, -4f, -6f), (19.4f, -4f, -7.6f), (14.4f, -4f, -4.4f), (10f, -4f, -1.6f), (4.0f, -4f, 0f), (0f, -4f, 3.4f));

            k.Group("Links"); Link(V(-2.5f, Up, 11.6f), V(2.5f, Up, 11.6f), 1.2f); foreach (var s in Sides) { Link(V(s * 11.5f, 0, -3.7f), V(s * 7.1f, 0, -3.7f), 1.4f); Link(V(s * 19.5f, 0, -8.5f), V(s * 22.6f, 2.6f, -8.5f), 0.6f); }

            k.Group("Sky"); foreach (var (x, z, yaw) in new[] { (-34f, -32f, 90f), (34f, -32f, 0f), (34f, 32f, 270f), (-34f, 32f, 180f) }) k.Marker(MarkerType.HeliPath, V(x, 24, z), yaw);
            k.Group("IntroCameras"); Intro("1", V(-13.2f, 6.4f, 3f), V(6.5f, 1.6f, -7.4f)); Intro("2", V(-9.6f, 1.6f, -12.8f), V(8, 2.4f, 4)); Intro("3", V(16.3f, 1.4f, -11.4f), V(-6, 3.4f, 3)); Intro("4", V(4.0f, 5.9f, -13.0f), V(-14, 1.0f, 8));

            k.Group("Probes"); var gap = k.Reflection(V(0, 3f, 0), V(27, 16, 34)); gap.transform.position = V(-2.7f, 2.2f, -3.0f); gap.center = V(2.7f, 0.8f, 3.0f); /* beside the crane, not inside it */ foreach (var s in Sides) { k.Reflection(V(s * 19.8f, 1.9f, 9.2f), V(13.4f, 3.7f, 13.6f)); k.Reflection(V(s * 30.3f, 3f, 0), V(7.6f, 6f, 32f)); k.Reflection(V(s * 19.8f, 3f, -7f), V(13.4f, 6f, 18f)); k.Reflection(V(s * 19.8f, 7f, 9f), V(13.6f, 6f, 14.6f)); k.Reflection(V(s * 19.8f, -2.2f, -7.5f), V(13.4f, 3.7f, 17.4f)); k.Reflection(V(s * 21.2f, 1.3f, -2.3f), V(5.6f, 2.6f, 2.1f), 128, 0.3f); }
            k.Reflection(V(0, -2f, 1.5f), V(16.4f, 3.8f, 9.4f)); foreach (var s in Sides) { k.Indoor(V(s * 19.8f, 1.8f, 9f), V(13.4f, 3.7f, 14f)); k.Indoor(V(s * 19.8f, -2.2f, -7.5f), V(13.4f, 3.7f, 17)); k.Indoor(V(s * 21.2f, 1.3f, -2.3f), V(5.8f, 2.6f, 2.2f)); }
        }
        /// <summary>The jumps this map is about, and the climb to the cabin roof. Bots find the others by themselves (NavLinks). Navigation ends 0.5 to 0.6 m before every edge; an end of a link that is not at least 0.2 m inside it does not connect, and nothing says so.</summary>
        static void Link(Vector3 a, Vector3 b, float width) { var l = k.Adopt(new GameObject("Link")).AddComponent<NavMeshLink>(); l.transform.position = a; l.startPoint = Vector3.zero; l.endPoint = b - a; l.width = width; l.bidirectional = true; l.costModifier = 5; l.area = 2; }
        static void Intro(string id, Vector3 from, Vector3 at) { var m = k.Marker(MarkerType.IntroCamera, from, 0, id); m.transform.rotation = Quaternion.LookRotation(at - from); }
    }
}
