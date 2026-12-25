using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static Hardscope.EditorTools.HighlineLayout;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// What the wind has hold of: nets, pennants, a tarpaulin that came loose. Shaders/Cloth.shader moves it; the vertex colour says how: R = held (1) or free (0), G = own rhythm, B = the way it is pushed, A = whole (0 = torn off).
    /// It blows from the west-south-west, 128 m up and never still.
    /// </summary>
    public static partial class BuildHighline
    {
        static readonly Vector3 Gale = new(0.8f, 0, 0.6f); static Random _w = new(3); static float W(float a, float b) => a + (float)_w.NextDouble() * (b - a);
        static Color32 Held(float held, float own, Vector3 push, float whole = 1) => new((byte)(Mathf.Clamp01(held) * 255), (byte)(own * 255), (byte)Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(push.x, push.z) / (2 * Mathf.PI), 1) * 255), (byte)(Mathf.Clamp01(whole) * 255));
        sealed class Sail { public readonly List<Vector3> V = new(); public readonly List<Vector2> U = new(); public readonly List<Color32> C = new(); public readonly List<int> T = new(); public void Grid(int first, int nx, int ny) { for (var i = 0; i < nx; i++) for (var j = 0; j < ny; j++) { var q = first + i * (ny + 1) + j; T.AddRange(new[] { q, q + 1, q + ny + 2, q, q + ny + 2, q + ny + 1 }); } } public Mesh Done() { var m = new Mesh(); m.SetVertices(V); m.SetUVs(0, U); m.SetColors(C); m.SetTriangles(T, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); var b = m.bounds; b.Expand(0.8f); m.bounds = b; return m; } }

        /// <summary>A hanging net between two posts: slack in the middle, blown out by the wind, tied along the posts and both hems. Every third one has lost its lower corner, which flaps and frays.</summary>
        static void Net(Vector3 a, Vector3 b, float h, float blow = 0.18f)
        {
            var d = b - a; var l = d.magnitude; var side = Vector3.Cross(Vector3.up, d.normalized); int nx = Mathf.Max(3, Mathf.RoundToInt(l / 0.36f)), ny = Mathf.Max(3, Mathf.RoundToInt(h / 0.36f)); float seed = R(0, 9), own = W(0, 1); var torn = h > 1.5f && W(0, 1) < 0.34f; var s = new Sail(); var push = side * Mathf.Sign(blow);
            for (var i = 0; i <= nx; i++) for (var j = 0; j <= ny; j++)
                {
                    float x = i / (float)nx, y = j / (float)ny, bay = Mathf.Abs(Mathf.Sin(x * l / 2.4f * Mathf.PI)), belly = Mathf.Sin(y * Mathf.PI), o = blow * (bay * belly + 0.25f * Mathf.Sin(x * l * 2.3f + y * 5 + seed) * belly), free = Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(x * Mathf.PI) * belly)), whole = 1, up = h * y - 0.07f * bay * y;
                    if (torn) { var c = new Vector2((1 - x) * l, y * h).magnitude; var loose = Mathf.Clamp01(1 - c / 1.7f); free = Mathf.Max(free, Mathf.Sqrt(loose)); o += Mathf.Sign(blow) * 0.55f * loose * loose; up += 0.4f * loose * loose; whole = 0.2f + c / 0.6f; }
                    s.V.Add(Vector3.Lerp(a, b, x) + Vector3.up * up + side * o); s.U.Add(new Vector2(x * l, y * h)); s.C.Add(Held(1 - free, own, push, whole));
                }
            s.Grid(0, nx, ny); k.Raw("Net", s.Done(), new[] { net }).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static readonly Sail[] _flags = { new(), new() };
        /// <summary>A line of small three-cornered flags, orange and white by turns: the site's warning at every edge.</summary>
        static void Pennants(Vector3 a, Vector3 b, float sag, float length = 0.30f)
        {
            Cable(a, b, sag); var along = b - a; along.y = 0; along.Normalize(); var push = Vector3.Cross(Vector3.up, along); if (Vector3.Dot(push, Gale) < 0) push = -push; var n = Mathf.FloorToInt((b - a).magnitude / 0.44f);
            for (var i = 0; i < n; i++)
            {
                var t = (i + 0.5f) / n; var p = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); var s = _flags[i % 2]; var first = s.V.Count; var own = W(0, 1); var l = length * W(0.9f, 1.1f);
                for (var x = 0; x < 2; x++) for (var y = 0; y <= 3; y++) { var f = y / 3f; s.V.Add(p + along * ((x - 0.5f) * 0.27f * (1 - f * 0.96f)) + Vector3.down * (l * f * (1 - 0.18f * f)) + push * (0.12f * f * f)); s.U.Add(new Vector2(x * 0.2f, f * l)); s.C.Add(Held(1 - f * f, own, push)); }
                s.Grid(first, 1, 3);
            }
        }

        static void Wind()
        {
            foreach (var s in _flags) { s.V.Clear(); s.U.Clear(); s.C.Clear(); s.T.Clear(); }
            foreach (var s in Sides)
            {
                Vector3 P(float x, float y, float z) => V(s * x, y, z); foreach (var z in new[] { 10.32f, 12.88f }) Pennants(P(13.6f, Up + 3.3f, z), P(1.75f, Up + 1.22f, z), 0.55f); // down to the open end of the bridge
                Pennants(P(12.9f, 3.0f, -13.68f), P(ScaffoldX, Up + 1.95f, -13.68f), 0.35f); Pennants(P(13.02f, Up + 1.05f, 3.7f), P(13.02f, Up + 1.05f, 10.2f), 0.03f, 0.26f); Pennants(P(13.02f, 1.05f, -10.9f), P(13.02f, 1.05f, -8.3f), 0.02f, 0.26f); Pennants(P(34.0f, 3.1f, -Half + 0.05f), P(31.2f, 3.1f, -Half + 0.05f), 0.2f);
            }
            for (var i = 0; i < 2; i++) k.Raw("Pennants", _flags[i].Done(), new[] { HighlineAssets.Cloth(i == 0 ? "PennantOrange" : "PennantWhite", i == 0 ? new Color(0.86f, 0.17f, 0.02f) : new Color(0.72f, 0.72f, 0.69f), null, 0.17f, 2.2f, 0.45f, i == 0 ? new Color(0.62f, 0.11f, 0.01f) : new Color(0.42f, 0.41f, 0.38f)) }).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // the sheet over the formwork of the west core: tied along the top, one tie has gone, and the free corner beats against the panels
            const int nx = 22, ny = 14; const float w = 6.2f, h = 3.9f; var tarp = new Sail(); var east = Vector3.right;
            for (var i = 0; i <= nx; i++) for (var j = 0; j <= ny; j++)
                {
                    float x = i / (float)nx, y = j / (float)ny, down = 1 - y, gone = Mathf.Clamp01((x - 0.76f) / 0.24f), tie = Mathf.Pow(Mathf.Sin(x / 0.76f * 4 * Mathf.PI), 2) * (x < 0.76f ? 1 : 0), fold = 0.09f * Mathf.Sin(x * 27) * (0.25f + down) + 0.06f * Mathf.Sin(x * 11 + y * 5);
                    tarp.V.Add(V(-17.62f, 11.62f, 3.6f) + Vector3.back * (x * w - 0.35f * gone * y) + Vector3.down * (down * h * (1 - 0.05f * gone) + 0.10f * tie * y + 1.15f * gone * gone * y) + east * (0.18f + 1.05f * down * down + 0.55f * gone * gone * (0.4f + y) + fold)); tarp.U.Add(new Vector2(x * w, y * h)); tarp.C.Add(Held(1 - Mathf.Max(Mathf.Pow(down, 0.8f), gone), 0.3f, east));
                }
            tarp.Grid(0, nx, ny); k.Raw("Tarpaulin", tarp.Done(), new[] { HighlineAssets.Sheeting() });
        }
    }
}
