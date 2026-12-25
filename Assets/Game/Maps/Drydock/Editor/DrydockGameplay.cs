using UnityEngine;
using static Hardscope.EditorTools.DrydockLayout;

namespace Hardscope.EditorTools
{
    public static partial class BuildDrydock
    {
        /// <summary>Mirrors a pose across the map's north-south axis.</summary>
        static (Vector3 p, float yaw) Mirror(Vector3 p, float yaw) => (V(-p.x, p.y, p.z), -yaw);

        static void Both(MarkerType t, float x, float y, float z, float yaw, string id = "")
        {
            k.Marker(t, V(x, y, z), yaw, id); var (p, m) = Mirror(V(x, y, z), yaw); k.Marker(t, p, m, id);
        }

        static void Gameplay()
        {
            k.Group("Spawns"); foreach (var s in SpawnsWest) { k.Marker(MarkerType.SpawnAlpha, V(s.x, 0, s.y), s.z); var (p, yaw) = Mirror(V(s.x, 0, s.y), s.z); k.Marker(MarkerType.SpawnBravo, p, yaw); }
            foreach (var (x, z, yaw) in new (float, float, float)[] { (-34.5f, -14.6f, 90), (-29.6f, -17.2f, 60), (-35.6f, -18.6f, 60), (-23.8f, -9.6f, 0), (-19.4f, -11.4f, 0), (-19.6f, -0.6f, 90), (-15.8f, 6.2f, 200), (-18.2f, 11.2f, 60), (-18.0f, 23.6f, 120), (-6.8f, 23.6f, 180) }) Both(MarkerType.SpawnAny, x, 0, z, yaw);
            k.Group("Flags"); k.Marker(MarkerType.Flag, FlagA, 90, "A", radius: 4); k.Marker(MarkerType.Flag, FlagB, 0, "B", radius: 4); k.Marker(MarkerType.Flag, FlagC, 270, "C", radius: 4);

            k.Group("Snipe"); Both(MarkerType.Snipe, -32.0f, 0, -23.8f, 90, "quay"); Both(MarkerType.Snipe, -34.6f, 0.7f, -23.4f, 88, "quay"); Both(MarkerType.Snipe, -3.5f, WalkY, -9.0f, 270, "crane"); Both(MarkerType.Snipe, -3.5f, WalkY, 2.4f, 290, "crane"); Both(MarkerType.Snipe, -3.4f, WalkY, -18.1f, 262, "crane");
            Both(MarkerType.Snipe, -3.9f, MezzY, 9.9f, 190, "shed"); Both(MarkerType.Snipe, -5.8f, MezzY, 13.8f, 330, "shed"); Both(MarkerType.Snipe, -18.6f, 0, 19.8f, 90, "shed"); Both(MarkerType.Snipe, -17.6f, ContainerH, -3.5f, 80, "maze");

            k.Group("CoverPoints");
            foreach (var (x, y, z, yaw) in new (float, float, float, float)[]
            {
                (-25.4f, 0, -23.2f, 90), (-16.6f, 0, -22.2f, 90), (-11.2f, 0, -25.0f, 90), (-13.9f, 0, -19.9f, 90), (-20.4f, 0, -23.4f, 90), (-31.2f, 0, -23.6f, 90), (-35.0f, 0, -2.0f, 100), (-31.8f, 0, -9.8f, 60),
                (-24.6f, 0, 7.4f, 90), (-18.9f, 0, 5.8f, 100), (-7.0f, 0, 6.6f, 100), (-17.3f, 0, -11.6f, 70), (-8.2f, 0, -8.0f, 90), (-8.0f, 0, -0.8f, 90), (-18.6f, 0, 12.4f, 90), (-13.0f, 0, 15.4f, 90), (-18.4f, 0, 21.4f, 90), (-6.9f, 0, 19.6f, 90), (-4.2f, 0, 11.6f, 90), (-4.6f, MezzY, 13.9f, 40)
            }) Both(MarkerType.Cover, x, y, z, yaw);
            k.Marker(MarkerType.Cover, V(-3.4f, 0, -10.6f), 0, "plaza"); k.Marker(MarkerType.Cover, V(4.2f, 0, -3.5f), 180, "plaza"); k.Marker(MarkerType.Cover, V(1.0f, 0, 2.4f), 180, "plaza");

            k.Group("Lanes");
            foreach (var (x, z) in new[] { (-33f, -20f), (-24.6f, -21.2f), (-17f, -23.4f), (-9.4f, -22.8f), (0f, -22.6f), (9.4f, -22.8f), (17f, -23.4f), (24.6f, -21.2f), (33f, -20f) }) k.Marker(MarkerType.Lane, V(x, 0, z), 90, "quay");
            foreach (var (x, z) in new[] { (-29.8f, -13.6f), (-23.8f, -12.6f), (-18.6f, -11.8f), (-10.6f, -9.6f), (-2.2f, -8.0f), (2.4f, -8.0f), (10.6f, -9.6f), (13.4f, -11.8f), (23.8f, -12.6f), (29.8f, -13.6f) }) k.Marker(MarkerType.Lane, V(x, 0, z), 90, "maze");
            foreach (var (x, z) in new[] { (-23f, 7.6f), (-15.6f, 6.0f), (-6f, 5.6f), (6f, 5.6f), (15.6f, 6.0f), (23f, 7.6f) }) k.Marker(MarkerType.Lane, V(x, 0, z), 90, "road");
            foreach (var (x, z) in new[] { (-23f, 17f), (-17.4f, 17f), (-12f, 19.9f), (-4f, 19.8f), (4f, 19.8f), (12f, 19.9f), (17.4f, 17f), (23f, 17f) }) k.Marker(MarkerType.Lane, V(x, 0, z), 90, "shed");
            foreach (var (x, y, z) in new[] { (-16f, 0f, -17.9f), (-9.5f, 4f, -17.9f), (-3.4f, 8f, -17.6f), (-3.5f, 8f, -6f), (0f, 8f, 5.6f), (3.5f, 8f, -6f), (3.4f, 8f, -17.6f), (9.5f, 4f, -17.9f), (16f, 0f, -17.9f) }) k.Marker(MarkerType.Lane, V(x, y, z), 0, "crane");

            k.Group("Sky"); k.Marker(MarkerType.HeliPath, V(-32, 28, -34), 90); k.Marker(MarkerType.HeliPath, V(32, 28, -34), 0); k.Marker(MarkerType.HeliPath, V(34, 28, 22), 270); k.Marker(MarkerType.HeliPath, V(-34, 28, 22), 180);
            k.Group("IntroCameras"); Intro("1", V(-23.2f, 1.85f, -20.5f), V(7, 4.5f, -23.4f)); Intro("2", V(-3.2f, 9.8f, -18.0f), V(-30.8f, 5.0f, -29.7f)); Intro("3", V(-8.2f, 1.5f, -9.4f), V(0.6f, 2.95f, -4.3f)); Intro("4", V(-18.6f, 2.5f, 11.5f), V(-9.4f, 2.35f, 15.6f));

            k.Group("Probes"); var shed = k.Reflection(V(0, 3f, 21.3f), V(40, 8.4f, 15.6f)); shed.center = V(0, 0.2f, -4.2f); /* between the racks: in the middle of the shed it saw nothing but one orange beam */ k.Reflection(V(0, 4.9f, 11.1f), V(12, 2.7f, 3.4f)); k.Reflection(V(0, 3, -21), V(76, 14, 11)); k.Reflection(V(0, 3f, -5), V(50, 12, 26)); k.Reflection(V(-31, 3, 4), V(14, 12, 44)); k.Reflection(V(31, 3, 4), V(14, 12, 44));
            foreach (var p in Puddles) Mirror(p.x, p.z, p.x0, p.z0, p.x1, p.z1, Mathf.Abs(p.x) < 12 ? 256 : 128);
            k.Indoor(V(0, 4, 17.15f), V(40, 9, 15.7f));
        }
        /// <summary>The probe of one puddle. It looks from just above the water, so what stands beside the puddle begins at its feet in the mirror too. The middle of the map gets the sharp ones, the rest a quarter of the pixels: every bake is stored for good.</summary>
        static ReflectionProbe Mirror(float x, float z, float x0, float z0, float x1, float z1, int res)
        {
            var p = k.Reflection(V(x, 0.3f, z), V(x1 - x0, 13, z1 - z0), res, 0.5f); p.name = "Mirror"; p.center = V((x0 + x1) / 2 - x, 5.2f, (z0 + z1) / 2 - z); p.nearClipPlane = 0.05f; p.importance = 2; return p;
        }
        static void Intro(string id, Vector3 from, Vector3 at) { var m = k.Marker(MarkerType.IntroCamera, from, 0, id); m.transform.rotation = Quaternion.LookRotation(at - from); }
    }
}
