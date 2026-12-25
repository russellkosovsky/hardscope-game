using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// The light on the gun in the class editor, and on nothing else: lamps that end before the wall, and softboxes for its metal to mirror (gold shows only what it reflects). Made here and not in the scene, so that the set stays as dark as it is baked.
    /// Places are seen from the camera: right, up, toward us, in metres from the turntable.
    /// </summary>
    public static class GunLight
    {
        public static GameObject Make(Vector3 at, Quaternion facing)
        {
            var root = new GameObject("Gun light"); root.transform.SetPositionAndRotation(at, facing);
            Lamp(root, "Key", new Vector3(-0.75f, 1.0f, 0.95f), new Color(1f, 0.93f, 0.84f), 6.4f, 2.15f, true); Lamp(root, "Key, wide", new Vector3(-1.15f, 0.45f, 0.95f), new Color(1f, 0.93f, 0.84f), 2.8f, 2.1f);   // two lamps close together: the edge of the shade is soft
            Lamp(root, "Low", new Vector3(0.25f, -0.75f, 1.0f), new Color(0.80f, 0.86f, 1f), 1.5f, 1.9f); Lamp(root, "Rim", new Vector3(0.65f, 0.75f, -1.05f), new Color(0.74f, 0.86f, 1f), 13f, 1.9f); Lamp(root, "Rim, low", new Vector3(-0.85f, -0.35f, -0.95f), new Color(0.74f, 0.86f, 1f), 6f, 1.8f);
            var p = new GameObject("Softboxes").AddComponent<ReflectionProbe>(); p.transform.SetParent(root.transform, false); p.transform.rotation = Quaternion.identity; p.size = new Vector3(1.7f, 1.3f, 1.7f); p.blendDistance = 0.1f; p.importance = 100; p.boxProjection = false; p.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom; p.customBakedTexture = Room(facing); return root;
        }
        /// <summary>With the gun goes its light.</summary>
        public static void Drop(GameObject light) { Object.Destroy(light.GetComponentInChildren<ReflectionProbe>().customBakedTexture); Object.Destroy(light); }
        static void Lamp(GameObject root, string name, Vector3 from, Color colour, float strength, float range, bool shadows = false)
        {
            var l = new GameObject(name).AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(from.x, from.y, -from.z); l.transform.localRotation = Quaternion.LookRotation(-l.transform.localPosition); l.type = LightType.Spot; l.spotAngle = 62; l.innerSpotAngle = 40; l.color = colour; l.intensity = strength; l.range = range; l.shadows = shadows ? LightShadows.Soft : LightShadows.None; l.GetUniversalAdditionalLightData().affectsVolumetricFog = false;
        }

        /// <summary>What the metal sees: a large warm window up on the left, a long cool one behind, a narrow one overhead, a dim room, a dark floor.</summary>
        static Cubemap Room(Quaternion facing)
        {
            const int n = 64; var c = new Cubemap(n, TextureFormat.RGBAHalf, true) { name = "Softboxes", hideFlags = HideFlags.DontSave }; var px = new Color[n * n]; var back = Quaternion.Inverse(facing);
            for (var f = 0; f < 6; f++)
            {
                for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2 - 1, v = 1 - (y + 0.5f) / n * 2; var d = (back * (f switch { 0 => new Vector3(1, v, -u), 1 => new Vector3(-1, v, u), 2 => new Vector3(u, 1, -v), 3 => new Vector3(u, -1, v), 4 => new Vector3(u, v, 1), _ => new Vector3(-u, v, -1) })).normalized; // right, up, away from us
                    var room = 0.05f + 0.20f * Mathf.Clamp01(0.5f - 0.6f * d.z + 0.3f * d.y - 0.2f * d.x); var sum = new Color(0.95f, 0.97f, 1f) * (d.y < -0.2f ? room * 0.45f : room);
                    sum += new Color(1f, 0.93f, 0.84f) * (1.9f * Box(d, new Vector3(-0.60f, 0.52f, -0.60f), 0.46f, 0.34f)) + new Color(1f, 0.97f, 0.93f) * (1.5f * Box(d, new Vector3(0.1f, 1f, -0.1f), 0.75f, 0.16f)) + new Color(0.74f, 0.86f, 1f) * (2.4f * Box(d, new Vector3(0.55f, 0.30f, 0.78f), 0.16f, 0.55f)); sum.a = 1; px[y * n + x] = sum;
                }
                c.SetPixels(px, (CubemapFace)f);
            }
            c.Apply(true, true); return c;
        }
        /// <summary>A lit rectangle with soft edges around a direction, half as wide and high as given.</summary>
        static float Box(Vector3 d, Vector3 to, float wide, float high)
        {
            to.Normalize(); var ahead = Vector3.Dot(d, to); if (ahead <= 0.05f) return 0; var right = Vector3.Cross(Mathf.Abs(to.y) > 0.9f ? Vector3.forward : Vector3.up, to).normalized; var up = Vector3.Cross(to, right); static float Edge(float at, float half) => Mathf.SmoothStep(1, 0, (Mathf.Abs(at) - half * 0.7f) / (half * 0.6f)); return Edge(Vector3.Dot(d, right) / ahead, wide) * Edge(Vector3.Dot(d, up) / ahead, high);
        }
    }
}
