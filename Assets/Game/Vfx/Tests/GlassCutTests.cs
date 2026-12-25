using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Glass is cut without loss: the pieces cover exactly the pane, none lies outside its frame, all are convex.</summary>
    public class GlassCutTests
    {
        static readonly (float w, float h)[] Sizes = { (0.48f, 0.41f), (0.94f, 1.84f), (0.94f, 0.76f), (0.36f, 0.31f), (2.4f, 2.6f), (0.2f, 0.9f) };

        static void Sound(GlassCut g, float w, float h, string what)
        {
            var sum = 0f; Assert.LessOrEqual(g.Count, GlassCut.MaxCells);
            for (var c = 0; c < g.Count; c++)
            {
                var n = g.Cells[c].N; Assert.That(n, Is.InRange(3, GlassCut.Corners), what); var a = 0f;
                for (var i = 0; i < n; i++)
                {
                    var p = g.P[c * GlassCut.Corners + i]; var q = g.P[c * GlassCut.Corners + (i + 1) % n]; var r = g.P[c * GlassCut.Corners + (i + 2) % n]; a += GlassCut.Cross(p, q) * 0.5f;
                    Assert.LessOrEqual(Mathf.Abs(p.x), w / 2 + 1e-5f, what + ": corner outside the frame"); Assert.LessOrEqual(Mathf.Abs(p.y), h / 2 + 1e-5f, what + ": corner outside the frame"); Assert.GreaterOrEqual(GlassCut.Cross((q - p).normalized, (r - q).normalized), -0.02f, what + ": not convex");
                }
                Assert.Greater(a, 0f, what + ": turned over"); sum += a;
            }
            Assert.AreEqual(w * h, sum, w * h * 1e-4f, what + ": area of the pieces");
        }

        [Test] public void PiecesCoverThePaneAfterEveryHit()
        {
            var g = new GlassCut(); var most = 0;
            for (var k = 0; k < 600; k++)
            {
                var (w, h) = Sizes[k % Sizes.Length]; var dice = new GlassDice(k + 1); g.Whole(w, h); var hits = 1 + k % 5;
                for (var i = 0; i < hits; i++) { g.Hit(new Vector2(dice.Range(-0.49f, 0.49f) * w, dice.Range(-0.49f, 0.49f) * h), 0.009f, 0.35f, i, ref dice); Sound(g, w, h, $"pane {k}, hit {i + 1}"); }
                g.Open(9f); g.Shatter(Mathf.Max(0.03f, w * h / 60f), ref dice); Sound(g, w, h, $"pane {k}, shattered"); g.LetGo(0.5f, ref dice); Sound(g, w, h, $"pane {k}, let go"); most = Mathf.Max(most, g.Count);
            }
            Assert.Less(most, GlassCut.MaxCells, "room for every piece");
        }
        [Test] public void ARoundHoleIsLeftAndCracksEndAtTheFrame()
        {
            var g = new GlassCut(); var dice = new GlassDice(7); g.Whole(0.94f, 1.84f); var gone = g.Hit(Vector2.zero, 0.009f, 0.35f, 0f, ref dice); Assert.That(gone, Is.InRange(6, 13)); Assert.AreEqual(-1, g.At(Vector2.zero), "no glass in the hole"); Assert.GreaterOrEqual(g.At(new Vector2(0.05f, 0f)), 0, "glass beside it");
            var rays = 0; for (var i = 0; i < g.CrackCount; i++) { var k = g.Cracks[i]; if (k.Ring) continue; rays++; Assert.That(Mathf.Min(0.47f - Mathf.Abs(k.B.x), 0.92f - Mathf.Abs(k.B.y)), Is.EqualTo(0f).Within(1e-4f), "a ray runs to the frame"); } Assert.That(rays, Is.InRange(7, 13));
        }
        [Test] public void NewCracksStopAtOldOnes()
        {
            var g = new GlassCut(); var dice = new GlassDice(3); g.Whole(0.94f, 1.84f); g.Hit(new Vector2(-0.1f, 0.2f), 0.009f, 0.35f, 0f, ref dice); var at = new Vector2(0.25f, -0.3f); var c = g.At(at); var n = g.Cells[c].N; var old = new Vector2[n]; System.Array.Copy(g.P, c * GlassCut.Corners, old, 0, n); var before = g.CrackCount; g.Hit(at, 0.009f, 0.35f, 1f, ref dice);
            for (var i = before; i < g.CrackCount; i++) for (var e = 0; e < n; e++) Assert.GreaterOrEqual(GlassCut.Cross((old[(e + 1) % n] - old[e]).normalized, g.Cracks[i].B - old[e]), -1e-4f, "stays within the old piece");
        }
        [Test] public void TeethStayOnlyAtTheFrame()
        {
            var g = new GlassCut(); var stays = 0; for (var k = 0; k < 60; k++) { var dice = new GlassDice(k + 40); g.Whole(0.48f, 0.41f); g.Hit(new Vector2(0.05f, 0.03f), 0.009f, 0.35f, 0f, ref dice); g.Shatter(0.03f, ref dice); g.LetGo(0.55f, ref dice); var area = 0f; for (var c = 0; c < g.Count; c++) if (g.Cells[c].Fate == GlassCut.Fate.Stands) { stays++; area += g.Cells[c].Area; Assert.IsTrue(g.Cells[c].Rim, "a tooth hangs in the frame"); } Assert.Less(area, 0.48f * 0.41f * 0.45f, "most of it falls"); }
            Assert.Greater(stays, 120, "teeth are left");
        }
        [Test] public void TheNetOfSafetyGlassCoversThePane()
        {
            foreach (var (w, h) in Sizes) for (var s = 0; s < 40; s++)
            {
                var net = GlassCut.Net.For(w, h, 1400, s * 31); var sum = 0f;
                for (var j = 0; j < net.Y; j++) for (var i = 0; i < net.X; i++)
                {
                    Vector2 a = net.Corner(i, j), b = net.Corner(i + 1, j), c = net.Corner(i + 1, j + 1), d = net.Corner(i, j + 1); sum += (GlassCut.Cross(b - a, c - a) + GlassCut.Cross(c - a, d - a)) * 0.5f;
                    Assert.LessOrEqual(Mathf.Abs(c.x), w / 2 + 1e-5f); Assert.LessOrEqual(Mathf.Abs(c.y), h / 2 + 1e-5f);
                }
                Assert.AreEqual(w * h, sum, w * h * 1e-3f);
            }
        }
        [Test] public void DiceAreFair() { var d = new GlassDice(5); var sum = 0f; for (var i = 0; i < 20000; i++) { var x = d.Next(); Assert.That(x, Is.InRange(0f, 1f)); sum += x; } Assert.AreEqual(0.5f, sum / 20000f, 0.01f); }
    }
}
