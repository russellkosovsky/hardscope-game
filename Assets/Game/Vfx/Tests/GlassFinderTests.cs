using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Panes are found in whatever mesh they are hidden, and the box that stood for a whole window becomes panes, bars and a barrier for bodies.</summary>
    public class GlassFinderTests
    {
        readonly List<Object> _made = new(); readonly List<GlassPane> _panes = new(); readonly List<string> _said = new(); Transform _root;
        T Keep<T>(T o) where T : Object { _made.Add(o); return o; }
        [SetUp] public void Start() { _panes.Clear(); _said.Clear(); _root = Keep(new GameObject("Root")).transform; }
        [TearDown] public void End() { foreach (var o in _made) if (o) Object.DestroyImmediate(o); _made.Clear(); }

        Material See() { var m = Keep(new Material(Shader.Find("Universal Render Pipeline/Lit"))); m.name = "M_GlassTest"; m.renderQueue = 3000; m.SetColor("_BaseColor", new Color(0.5f, 0.6f, 0.6f, 0.3f)); return m; }
        GameObject Thing(string name, List<Vector3> v, List<int> t, List<Vector2> uv)
        {
            var m = Keep(new Mesh()); m.SetVertices(v); m.SetTriangles(t, 0); m.SetUVs(0, uv); m.RecalculateNormals(); var g = Keep(new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer))); g.GetComponent<MeshFilter>().sharedMesh = m; g.GetComponent<MeshRenderer>().sharedMaterial = See(); return g;
        }
        static void Face(List<Vector3> v, List<int> t, List<Vector2> uv, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { var n = v.Count; v.AddRange(new[] { a, b, c, d }); uv.AddRange(new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }); t.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); }
        static void Box(List<Vector3> v, List<int> t, List<Vector2> uv, Vector3 c, Vector3 s)
        {
            var h = s / 2; Vector3 P(int x, int y, int z) => c + new Vector3(x * h.x, y * h.y, z * h.z); Face(v, t, uv, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1)); Face(v, t, uv, P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1)); Face(v, t, uv, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1)); Face(v, t, uv, P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1)); Face(v, t, uv, P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1)); Face(v, t, uv, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
        }
        BoxCollider Solid(string name, Vector3 at, Vector3 size) { var g = Keep(new GameObject(name)); g.transform.position = at; g.AddComponent<SurfaceTag>().type = SurfaceType.Glass; var b = g.AddComponent<BoxCollider>(); b.size = size; return b; }

        [Test] public void AWindowWithBarsBecomesItsPanes()
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); for (var x = 0; x < 3; x++) for (var y = 0; y < 2; y++) if (x != 2 || y != 1) Box(v, t, uv, new Vector3(x * 0.5f - 0.5f, y * 0.4f - 0.2f, 0), new Vector3(0.48f, 0.38f, 0.006f)); var g = Thing("Panes", v, t, uv); g.transform.SetPositionAndRotation(new Vector3(40, 60, 0), Quaternion.Euler(0, 90, 0));
            var box = Solid("GlassCollider", g.transform.position, new Vector3(1.5f, 0.8f, 0.03f)); box.transform.rotation = g.transform.rotation; GlassFinder.Find(new[] { g }, _root, _panes, _said);
            Assert.AreEqual(5, _panes.Count, "five panes, one was missing"); Assert.AreEqual(Layers.PlayerClip, box.gameObject.layer, "the old box only stops bodies"); foreach (var p in _panes) { Assert.AreEqual(0.48f, p.Width, 1e-3f); Assert.AreEqual(0.38f, p.Height, 1e-3f); Assert.AreEqual(Layers.Default, p.gameObject.layer); }
            Physics.SyncTransforms(); bool Free(Vector3 at) => !Physics.Raycast(at + Vector3.right, Vector3.left, 2f, 1 << Layers.Default | 1 << Layers.BulletClip); var o = g.transform.position; Assert.IsTrue(Free(o + g.transform.rotation * new Vector3(0.5f, 0.2f, 0)), "the missing pane is open"); Assert.IsFalse(Free(o + g.transform.rotation * new Vector3(0.25f, 0.2f, 0)), "a bar is not"); Assert.IsFalse(Free(o), "nor the crossing of two bars");
        }
        [Test] public void PanesThatTouchAreToldApart()
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); for (var x = 0; x < 3; x++) for (var y = 0; y < 3; y++) if (x != 1 || y != 1) Face(v, t, uv, new Vector3(x * 0.4f, y * 0.3f, 0), new Vector3(x * 0.4f, y * 0.3f + 0.3f, 0), new Vector3(x * 0.4f + 0.4f, y * 0.3f + 0.3f, 0), new Vector3(x * 0.4f + 0.4f, y * 0.3f, 0));
            var n = v.Count; v.AddRange(new[] { new Vector3(0.4f, 0.3f, 0), new Vector3(0.45f, 0.42f, 0), new Vector3(0.55f, 0.3f, 0) }); uv.AddRange(new Vector2[3]); t.AddRange(new[] { n, n + 1, n + 2 }); var g = Thing("Sash", v, t, uv); g.transform.position = new Vector3(-40, 60, 0); GlassFinder.Find(new[] { g }, _root, _panes, _said);
            Assert.AreEqual(8, _panes.Count, "eight whole panes, the splinter in the ninth is none"); foreach (var p in _panes) { Assert.AreEqual(0.4f, p.Width, 1e-3f); Assert.AreEqual(0.3f, p.Height, 1e-3f); Assert.AreEqual(Layers.BulletClip, p.gameObject.layer, "no eyes and no bodies were stopped here before, so none are now"); }
        }
        [Test] public void ThePictureOnThePaneStaysWhereItWas()
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); Face(v, t, uv, new Vector3(-1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0), new Vector3(1, -1, 0)); var g = Thing("One", v, t, uv); g.transform.position = new Vector3(0, 90, 0); GlassFinder.Find(new[] { g }, _root, _panes, _said); var f = _panes.Single().Fit;
            for (var i = 0; i < 4; i++) { var d = g.transform.TransformPoint(v[i]) - f.O; var at = new Vector2(Vector3.Dot(d, f.U), Vector3.Dot(d, f.V)); Assert.Less(Vector2.Distance(uv[i], (Vector2)f.Front.Uv(at)), 1e-3f); }
        }
        [Test] public void GlassThatIsCoverStaysWhole()
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); Box(v, t, uv, Vector3.zero, new Vector3(2.4f, 1.9f, 0.02f)); var g = Thing("P_GlassRack", v, t, uv); g.transform.position = new Vector3(0, 120, 0); g.AddComponent<SurfaceTag>().type = SurfaceType.Glass; var b = g.AddComponent<BoxCollider>(); b.size = new Vector3(2.5f, 2.2f, 1f); GlassFinder.Find(new[] { g }, _root, _panes, _said); Assert.AreEqual(0, _panes.Count); Assert.AreEqual(Layers.Default, g.layer); CollectionAssert.Contains(_said, "P_GlassRack");
        }
    }
}
