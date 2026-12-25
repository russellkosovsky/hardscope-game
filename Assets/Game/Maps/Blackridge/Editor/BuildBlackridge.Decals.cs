using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>Stains, cracks, old blood and stencilled signs, all from one atlas (Tools/maps/blackridge/decals.py).</summary>
    public static partial class BuildBlackridge
    {
        enum D { LeakA, LeakB, LeakC, Rust, Drag, Pool, Spatter, Hands, CrackA, CrackB, Mould, Soot, Tally, Ward, Mortuary, NoEntry }
        static Material mDecal;

        static void Stain(D d, Vector3 at, Vector3 into, float roll, float w, float h, float fade = 1, float depth = 0.3f) { var p = k.Decal(mDecal, at, into, roll, w, h, depth); var i = (int)d; p.uvScale = Vector2.one * 0.25f; p.uvBias = new Vector2(i % 4 * 0.25f, 0.75f - i / 4 * 0.25f); p.fadeFactor = fade; p.drawDistance = 32; }

        static void Decals()
        {
            k.Group("Decals"); var tex = Art + "Textures/T_BlackridgeDecals_BC.png"; var ti = (TextureImporter)AssetImporter.GetAtPath(tex); if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048; ti.SaveAndReimport(); }
            mDecal = PropBuilder.Load(Dir("Materials"), "M_Decals", "Shader Graphs/Decal"); mDecal.SetTexture("Base_Map", AssetDatabase.LoadAssetAtPath<Texture2D>(tex)); mDecal.SetFloat("Normal_Blend", 0); mDecal.enableInstancing = true; EditorUtility.SetDirty(mDecal);
            var r = new Random(17); Vector3 S = Vector3.back, N = Vector3.forward, E = Vector3.right, W = Vector3.left, Dn = Vector3.down;
            // Wall runs: x or z range, face position, direction into the wall, floor, ceiling.
            void WallX(float a, float b, float z, Vector3 into, float y, float ceil, int leaks, int cracks) { for (var i = 0; i < leaks; i++) { var w = Rnd(r, 0.9f, 2f); var h = Rnd(r, 1.3f, 2.8f); Stain((D)r.Next(3), new Vector3(Rnd(r, a, b), ceil - h / 2 - Rnd(r, 0, 0.12f), z), into, 0, w, h, Rnd(r, 0.6f, 1)); } for (var i = 0; i < cracks; i++) Stain(D.CrackA + r.Next(2), new Vector3(Rnd(r, a, b), Rnd(r, y + 1.4f, ceil - 0.6f), z), into, Rnd(r, -40, 40), Rnd(r, 1, 1.9f), Rnd(r, 1, 1.9f)); }
            void WallZ(float a, float b, float x, Vector3 into, float y, float ceil, int leaks, int cracks) { for (var i = 0; i < leaks; i++) { var w = Rnd(r, 0.9f, 2f); var h = Rnd(r, 1.3f, 2.8f); Stain((D)r.Next(3), new Vector3(x, ceil - h / 2 - Rnd(r, 0, 0.12f), Rnd(r, a, b)), into, 0, w, h, Rnd(r, 0.6f, 1)); } for (var i = 0; i < cracks; i++) Stain(D.CrackA + r.Next(2), new Vector3(x, Rnd(r, y + 1.4f, ceil - 0.6f), Rnd(r, a, b)), into, Rnd(r, -40, 40), Rnd(r, 1, 1.9f), Rnd(r, 1, 1.9f)); }
            WallX(-15, -1.5f, -12.84f, S, 0, CeilG, 4, 2); WallX(-15, -1.5f, -3.84f, N, 0, CeilG, 3, 2); WallZ(-12, -7, -15.6f, W, 0, CeilG, 2, 1); WallZ(-12, -4, -1, E, 0, CeilG, 2, 1); WallX(-15, -1.5f, -3.6f, S, 0, CeilG, 4, 2); WallZ(3, 10, -15.6f, W, 0, CeilG, 3, 1); WallZ(0, 10, -12.4f, E, 0, CeilG, 2, 1); WallX(0, 15, -12.84f, S, 0, CeilG, 4, 2); WallZ(-12, -1, 15.4f, E, 0, CeilG, 2, 2); WallZ(-12, -4, -0.6f, W, 0, CeilG, 3, 1); WallX(4.5f, 15, -0.4f, N, 0, CeilG, 3, 1);
            WallX(-12, 18.5f, -3.6f, S, Up, CeilU, 6, 3); WallX(-15, 18.5f, -0.4f, N, Up, CeilU, 6, 2); WallX(-15, -1.5f, -9.2f, S, Up, CeilU, 4, 1); WallX(0, 7, -12.84f, S, Up, CeilU, 3, 1); WallZ(-12, -4, 7.42f, E, Up, CeilU, 2, 1); WallZ(-15 + 2, -4, -0.6f, W, Up, CeilU, 2, 1); WallX(-24, -13, 12.6f, S, 0, CeilG, 3, 1); WallX(-24, -13, 20.6f, N, 0, CeilG, 3, 1); WallZ(13, 20, -24.4f, W, 0, CeilG, 2, 1); WallX(-29.5f, -17, -0.4f, S, Low, CeilB, 4, 2); WallX(-29.5f, -17, 9.6f, N, Low, CeilB, 4, 1); WallZ(0, 9, -30, W, Low, CeilB, 3, 1);
            // Outside: the façade streaks below every sill and under the balcony.
            foreach (var x in new[] { -10.2f, -7.4f, -4.6f, 8.4f, 11.2f }) { Stain(D.LeakC, new Vector3(x - 0.5f, 0.35f + 0.3f, 0), S, 0, 0.9f, 1.2f); Stain(D.LeakC, new Vector3(x + 0.4f, 3.7f, 0), S, 0, 1.4f, 2.4f, 0.9f); } foreach (var z in new[] { 1.4f, 4.2f, 9.7f, 13.6f, 19f }) Stain(D.LeakC, new Vector3(-12, 2.6f, z), W, 0, 1.6f, 2.8f, 0.9f); foreach (var a in new[] { 157.5f, 202.5f, 180f }) { var p = Polar(8.2f, a, 3f); Stain(D.LeakC, p, -(p - Drum - Vector3.up * p.y).normalized, 0, 2, 2.6f, 0.9f); }
            foreach (var (x, z, s) in new[] { (-3f, 9.35f, 1f), (-20f, 9.6f, 1.3f) }) Stain(D.Rust, new Vector3(x, 1f, z), N, 0, s, 2f);
            // Rust below pipes and drawers, soot above the fires, mould in the corners.
            Stain(D.Soot, new Vector3(-25.5f, 1.4f, 9.6f), N, 0, 3, 2.4f, 0.8f); Stain(D.Soot, new Vector3(-22, 1.4f, 9.6f), N, 0, 2.6f, 2.2f, 0.7f); foreach (var (x, y, z, d) in new[] { (-15.6f, 0.6f, -12.2f, W), (-1f, 0.7f, -12.3f, E), (-15.6f, 0.7f, 9.6f, W), (15.4f, 0.7f, -12.2f, E), (-0.6f, 0.7f, -12.2f, W), (-15.6f, Up + 0.7f, -8f, W), (-24.4f, 0.7f, 20f, W) }) Stain(D.Mould, new Vector3(x, y, z), d, r.Next(4) * 90, 2, 1.6f);
            // What happened here. Kept to a few places, old and dry.
            Stain(D.Drag, new Vector3(-7.4f, 0, -1.9f), Dn, 86, 1.1f, 3.4f, 0.8f); Stain(D.Pool, new Vector3(-9.4f, 0, -1.7f), Dn, 20, 1.3f, 1.2f, 0.85f); Stain(D.Hands, new Vector3(-11.6f, 1.25f, -3.6f), S, 8, 0.9f, 1, 0.8f); Stain(D.Pool, new Vector3(-13.9f, 0, 16.3f), Dn, 70, 1.5f, 1.4f, 0.8f); Stain(D.Drag, new Vector3(-13.6f, 0, 13.4f), Dn, 5, 1, 3, 0.7f); Stain(D.Spatter, new Vector3(-15.6f, 1.3f, 9.2f), W, 0, 1.6f, 1.6f, 0.8f); Stain(D.Spatter, new Vector3(1.2f, 0.02f, -10.2f), Dn, 30, 1.8f, 1.8f, 0.8f); Stain(D.Pool, Polar(1.6f, 300, 0.02f), Dn, 0, 1.4f, 1.3f, 0.8f); Stain(D.Hands, new Vector3(-0.6f, Up + 1.2f, -6.2f), W, -6, 0.9f, 1, 0.8f); Stain(D.Pool, new Vector3(-6.2f, Up, -11.4f), Dn, 0, 1.1f, 1, 0.8f);
            Stain(D.Tally, new Vector3(-10.8f, Up + 1.35f, -12.84f), S, 0, 1.5f, 1.5f); Stain(D.Tally, new Vector3(-9.98f, Up + 1.2f, -12.2f), E, 0, 1.2f, 1.2f, 0.9f); Stain(D.Tally, new Vector3(-7.08f, Up + 1.3f, -10.4f), E, 0, 1.4f, 1.4f, 0.8f); Stain(D.Mortuary, new Vector3(-13.98f, 2.98f, 10.2f), N, 0, 1.9f, 1.9f); Stain(D.NoEntry, new Vector3(16.05f, Up + 1.8f, -0.4f), N, 0, 1, 1);
        }
    }
}
