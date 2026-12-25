using System.IO;
using System.Linq;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// The two shell holes. What one sees in the thickness of the wall (stone facing, three rows of brick, laths, beams) is a kit, Tools/maps/whitehouse/breach.py; the wall round it is built here, in its own paint and with its own light,
    /// from the triangles the kit's maker leaves in skin.json, so that both meet on one broken line. Then what came down, and the smoke that went up.
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        [System.Serializable] class Skin { public float x0, x1, y0, y1; public float[] v; public int[] t; }
        [System.Serializable] class Skins { public Skin outer, inner; }

        /// <summary>Which hole, its middle in the wall, and the way out.</summary>
        static (string kit, Vector3 mid, Vector3 outward) HoleOf(bool alongX, float at, float y, Material plus, Cut c) => (c.H > 2.8f ? "ShellHoleDining" : "ShellHoleBed", On(alongX, c.C, y + c.Sill + c.H / 2, at), (alongX ? Vector3.forward : Vector3.right) * (plus == mOut ? 1 : -1));

        /// <summary>The stretch of wall from a to b with the hole in it, as wide as the plaster is gone.</summary>
        static void Blown(string n, bool alongX, float at, float a, float b, float y, float h, float t, Material plus, Material minus, Cut c)
        {
            var (kit, mid, outward) = HoleOf(alongX, at, y, plus, c); var right = Vector3.Cross(outward, Vector3.up); var skins = JsonUtility.FromJson<Skins>(File.ReadAllText($"{Art}Props/{kit}/skin.json")); var s = new Shape(); var turned = alongX ? right.x < 0 : right.z < 0;
            foreach (var (skin, face, m) in new[] { (skins.outer, 1, plus == mOut ? plus : minus), (skins.inner, -1, plus == mOut ? minus : plus) })
            {
                Vector3 P(float u, float v) => mid + right * u + Vector3.up * v + outward * (face * t / 2); s.Patch(m, Enumerable.Range(0, skin.v.Length / 2).Select(i => P(skin.v[i * 2], skin.v[i * 2 + 1])).ToArray(), skin.t, outward * face);
                float[] U = { turned ? c.C - b : a - c.C, skin.x0, skin.x1, turned ? c.C - a : b - c.C }, V = { y - mid.y, skin.y0, skin.y1, y + h - mid.y }; if (U[0] > U[1] || U[2] > U[3] || V[0] > V[1] || V[2] > V[3]) throw new System.Exception($"[HS] {kit} is larger than its stretch of wall");
                for (var i = 0; i < 3; i++) for (var j = 0; j < 3; j++) if (i != 1 || j != 1) s.Flat(m, P(U[i], V[j]), P(U[i + 1], V[j]), P(U[i + 1], V[j + 1]), P(U[i], V[j + 1]), outward * face);
            }
            s.Emit(n + "_Ruin", k.SurfaceOf(plus)); k.Clip(mid, alongX ? new Vector3(c.W + 0.5f, c.H + 0.5f, 0.16f) : new Vector3(0.16f, c.H + 0.5f, c.W + 0.5f));
        }

        /// <summary>Bricks and laths are smaller than a texel of the lightmap and came out of it black: they take their light from the probes.</summary>
        static GameObject Small(GameObject g) { if (g) foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) r.receiveGI = ReceiveGI.LightProbes; return g; }

        /// <summary>The broken wall itself, the heap under it, on the lawn what flew further, and a few stones in the room.</summary>
        static void Breaches()
        {
            foreach (var w in _walls) foreach (var c in w.Cuts.Where(c => c.Kind == Gap.Breach))
                {
                    var (kit, mid, outward) = HoleOf(w.AlongX, w.At, w.Y, w.Plus, c); var yaw = YawOf(outward); Small(k.Prop(kit, mid, yaw, 1, false)); var up = w.Y > 4; var foot = mid + outward * (w.T / 2); foot.y = up ? 0 : Low;
                    Snowed(Small(P("BrickHeap", foot.x, foot.y, foot.z, yaw, up ? 1.1f : 1, false)), -0.05f, false); var room = mid - outward * (w.T / 2 + 0.02f); Small(P("BrickHeap", room.x, w.Y - 0.02f, room.z, yaw + 180, 0.62f, false));
                    if (up) Snowed(Small(P("BrickHeap", 15.1f, Low - 0.02f, ZTerrace - 0.03f, S, 0.9f, false)), -0.05f, false);
                }
        }
    }
}
