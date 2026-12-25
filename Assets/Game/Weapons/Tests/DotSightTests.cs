using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>Looks through dot sights and scopes the way the gun camera does, over a blue nothing, and measures the picture.</summary>
    public class DotSightTests
    {
        const int Size = 512; static readonly string[] Ids = { "carbine", "smg9", "gl6" }, All = { "carbine", "smg9", "gl6", "ak+dot", "smg45+dot", "lmg+dot", "carbine+holo", "ak+holo", "smg9+3x", "lmg+3x" }, Scopes = { "longbow", "warden", "reaper", "smg9+3x", "lmg+3x" };   // gun+attachment
        GameObject _gun, _eye; ViewmodelRig _rig; Camera _cam; RenderTexture _rt; Texture2D _px;

        [SetUp] public void Up()
        {
            _eye = new GameObject("Eye"); _cam = _eye.AddComponent<Camera>(); _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = Color.blue; _cam.nearClipPlane = 0.01f; _cam.farClipPlane = 4f; _cam.fieldOfView = 49f; _cam.cullingMask = 1 << Layers.Viewmodel; _cam.enabled = false; _cam.GetUniversalAdditionalCameraData().SetRenderer(1);
            _rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGBHalf); _cam.targetTexture = _rt; _px = new Texture2D(Size, Size, TextureFormat.RGBAHalf, false);
        }
        [TearDown] public void Down() { _cam.targetTexture = null; Object.DestroyImmediate(_eye); Object.DestroyImmediate(_gun); Object.DestroyImmediate(_rt); Object.DestroyImmediate(_px); }

        /// <summary>Aims the gun, turned by some degrees and moved by some metres, about the point the player module turns it, and takes the picture.</summary>
        Color[] Look(string id, Vector3 turn = default, Vector3 move = default)
        {
            Object.DestroyImmediate(_gun); var with = id.Split('+'); var def = WeaponCatalog.Get(with[0]); _gun = Object.Instantiate(def.viewmodelPrefab); _rig = _gun.GetComponent<ViewmodelRig>(); if (with.Length > 1) GearModels.Dress(_rig, Gear.Fit(def, new GunSetup { sight = with[1] })); _rig.TryGet(VmAction.Idle, out var idle); idle.clip.SampleAnimation(_rig.animator.gameObject, 0);
            var pivot = new Vector3(0, -0.03f, 0.12f); var q = Quaternion.Euler(turn); _gun.transform.SetPositionAndRotation(pivot + q * (_rig.adsPosition - pivot) + move, q * Quaternion.Euler(_rig.adsEuler)); foreach (var s in _gun.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;
            for (var i = 0; i < 3; i++) _cam.Render(); var was = RenderTexture.active; RenderTexture.active = _rt; _px.ReadPixels(new Rect(0, 0, Size, Size), 0, 0); RenderTexture.active = was; return _px.GetPixels();
        }
        Transform Glass => _rig.weaponRenderers.Single(r => r.name is "Lens" or "Glass" && r.gameObject.activeInHierarchy).transform;
        static bool Red(Color c) => c.r > 0.25f && c.r > 4 * c.g && c.r > 2 * c.b;   // a warm glint on steel is not red

        /// <summary>Not a keyhole: the background fills the glass, and the glass fills most of the housing.</summary>
        [TestCase("carbine"), TestCase("smg9"), TestCase("ak+dot"), TestCase("smg45+dot"), TestCase("lmg+dot"), TestCase("carbine+holo"), TestCase("ak+holo"), TestCase("smg9+3x"), TestCase("lmg+3x")]
        public void TheGlassIsClear(string id)
        {
            var p = Look(id); var g = Glass; var c = (Vector2)_cam.WorldToScreenPoint(g.position); var edge = ((Vector2)_cam.WorldToScreenPoint(g.position + _cam.transform.up * g.localScale.y) - c).magnitude; int all = 0, clear = 0; float left = 0, right = 0; var scope = System.Array.IndexOf(Scopes, id) >= 0; var part = scope ? 0.8f : 0.85f;   // a scope has a dark ring
            for (var y = 0; y < Size; y++) for (var x = 0; x < Size; x++) { var d = (new Vector2(x + 0.5f, y + 0.5f) - c).magnitude; var k = p[y * Size + x]; if (d < edge * part && !Red(k)) { all++; if (k.b > 0.8f) clear++; } if (y == (int)c.y && k.b < 0.5f && !Red(k) && d < edge * 2) { if (x < c.x) left = Mathf.Max(left, d); else right = Mathf.Max(right, d); } }
            var wide = Mathf.Min(left, right);   // a knob on one side is no housing
            TestContext.Out.WriteLine($"{id}: {100f * clear / all:0.0} % of the glass is clear, glass {edge:0} px, housing {left:0} and {right:0} px"); Assert.Greater(clear, all * (id.EndsWith("3x") ? 0.9f : id.EndsWith("holo") ? 0.95f : 0.97f), "clear"); if (!id.EndsWith("holo") && id is not ("longbow" or "warden" or "reaper")) Assert.Greater(edge / wide, 0.75f, "share of the housing");   // the 3x has fine lines, the holo ring a dark edge; its window is square, and nobody looks through the housing of a sniper's scope
        }

        /// <summary>Shots leave along the middle of the view. The mark stays there while kick and sway push the gun about.</summary>
        [Test, Combinatorial] public void TheMarkIsWhereTheShotGoes([ValueSource(nameof(All))] string id, [Values(-4f, 0, 1.5f)] float pitch, [Values(-1, 1)] float yaw)
        {
            var p = Look(id, new Vector3(pitch, yaw, 2), new Vector3(0.001f, -0.001f, -0.01f)); var sum = Vector2.zero; int n = 0, stray = 0; var ring = id == "gl6" ? 12f : id.EndsWith("holo") ? 17f : 4f;
            for (var y = 0; y < Size; y++) for (var x = 0; x < Size; x++) if (Red(p[y * Size + x])) { var at = new Vector2(x + 0.5f, y + 0.5f); var d = (at - Vector2.one * Size / 2).magnitude; if (d < 4) { sum += at; n++; } else if (d > ring) stray++; }
            Assert.Greater(n, 3, "a mark"); var off = sum / n - Vector2.one * Size / 2; TestContext.Out.WriteLine($"{id} turned {pitch}, {yaw}: mark of {n} px, {off.magnitude:0.00} px off the middle"); Assert.Less(off.magnitude, 0.75f); Assert.AreEqual(0, stray, "red anywhere else");
        }

        /// <summary>A camera that sees far draws gun and world together (the bench, pictures from outside). A window would cut the world there, so the glass keeps its real tube. Player and replay have a camera for the gun alone.</summary>
        [Test] public void NoWindowOutsideTheGunCamera() { _cam.farClipPlane = 1000f; var p = Look("carbine"); var hole = 0; var full = 0; for (var i = 0; i < p.Length; i++) if (p[i].b > 0.8f) hole++; _cam.farClipPlane = 4f; p = Look("carbine"); for (var i = 0; i < p.Length; i++) if (p[i].b > 0.8f) full++; Assert.Greater(full, hole + 500); }

        /// <summary>The window blanks the gun behind it, not what is drawn after the gun.</summary>
        [Test] public void AMuzzleFlashShowsThroughTheGlass()
        {
            var flash = GameObject.CreatePrimitive(PrimitiveType.Quad); var m = new Material(Shader.Find("Sprites/Default")) { color = Color.green };
            try { flash.layer = Layers.Viewmodel; flash.transform.position = new Vector3(0, -0.03f, 0.6f); flash.transform.localScale = Vector3.one * 0.05f; flash.GetComponent<Renderer>().sharedMaterial = m; var p = Look("carbine"); var at = _cam.WorldToScreenPoint(flash.transform.position); Assert.Greater(p[(int)at.y * Size + (int)at.x].g, 0.7f); }
            finally { Object.DestroyImmediate(flash); Object.DestroyImmediate(m); }
        }

        /// <summary>The eyepiece of a scope as the eye meets it while the gun comes up: moved aside by so many radii of its glass. What share of the glass shows what is behind the gun, and what the middle of the view shows.</summary>
        (float clear, Color middle, Color[] picture) Beside(string id, float radii)
        {
            Look(id); var p = Look(id, default, new Vector3(0.75f, -0.66f, 0) * (radii * Glass.localScale.x)); var g = Glass; var c = (Vector2)_cam.WorldToScreenPoint(g.position); var edge = ((Vector2)_cam.WorldToScreenPoint(g.position + _cam.transform.up * g.localScale.y) - c).magnitude; int all = 0, clear = 0;
            for (var y = 0; y < Size; y++) for (var x = 0; x < Size; x++) if ((new Vector2(x + 0.5f, y + 0.5f) - c).magnitude < edge * 0.8f) { all++; if (p[y * Size + x].b > 0.5f) clear++; }
            var middle = Color.clear; foreach (var y in new[] { Size / 2 - 5, Size / 2 + 4 }) foreach (var x in new[] { Size / 2 - 5, Size / 2 + 4 }) middle += p[y * Size + x] / 4;   // between the lines of a cross, beside its dot
            TestContext.Out.WriteLine($"{id}, {radii} radii beside it: {100f * clear / Mathf.Max(1, all):0} % of {all} px clear, middle {middle}"); return ((float)clear / Mathf.Max(1, all), middle, p);
        }

        /// <summary>From the hip the eyepiece is black glass: nothing of the world behind the gun, no bright disc.</summary>
        [Test] public void AScopeIsBlackFromTheHip([ValueSource(nameof(Scopes))] string id) { var (clear, _, p) = Beside(id, 4.7f); Assert.AreEqual(0, clear); var g = Glass; var at = _cam.WorldToScreenPoint(g.position); if (at.x < Size && at.y > 0) Assert.Less(p[(int)at.y * Size + (int)at.x].maxColorComponent, 0.15f, "black"); }

        /// <summary>The picture in it is a small spot at first, grows all the way, and holds the target from the moment the glass is in front of it.</summary>
        [Test] public void AScopeKeepsTheTargetInSight([ValueSource(nameof(Scopes))] string id)
        {
            float last = 0; foreach (var radii in new[] { 3f, 2.2f, 1.6f, 1.1f, 0.6f }) { var (clear, _, _) = Beside(id, radii); Assert.GreaterOrEqual(clear, last - 0.02f, $"{radii} radii"); last = clear; if (radii > 2) Assert.Less(clear, 0.3f, $"{radii} radii: still small"); }
            Assert.Greater(last, 0.85f, "open before the scope's own picture comes"); foreach (var radii in new[] { 0.75f, 0.5f, 0.25f }) Assert.Greater(Beside(id, radii).middle.b, 0.8f, $"{radii} radii: the middle of the view");
        }

        /// <summary>Red is lost in front of orange, white in front of the sky: so the dot has a hot middle, a red body and a dark line around it.</summary>
        [Test, Combinatorial] public void TheDotIsSeenOnEveryGround([Values("carbine", "gl6", "ak+dot", "carbine+holo", "smg9+3x")] string id, [Values("orange", "white", "black")] string ground)
        {
            _cam.fieldOfView = 6; var back = _cam.backgroundColor = ground switch { "orange" => new Color(0.95f, 0.35f, 0.12f), "white" => Color.white, _ => Color.black }; var p = Look(id); var glass = Glass.GetComponent<Renderer>().sharedMaterial; float dot = glass.GetFloat("_Dot"), line = glass.GetFloat("_Line"), mrad = Size / 2 / Mathf.Tan(3 * Mathf.Deg2Rad) / 1000;
            Color At(float r) { var sum = Color.clear; for (var i = 0; i < 16; i++) { var a = (i + 0.5f) * Mathf.PI / 8; sum += p[(int)(Size / 2 + Mathf.Sin(a) * r * mrad) * Size + (int)(Size / 2 + Mathf.Cos(a) * r * mrad)]; } return sum / 16; }
            Color hot = At(0), body = At(dot * 0.8f), edge = At(dot + line * 0.5f), far = At(dot + line + 1); TestContext.Out.WriteLine($"{id} on {ground}: middle {hot}, body {body}, line {edge}, beyond {far}, dot {dot} + {line} mrad"); Assert.Greater(hot.g, 0.35f * hot.r, "hot middle"); Assert.Greater(hot.r, body.r); Assert.Less(body.g, 0.12f * body.r, "red body"); if (ground != "black") Assert.Less(edge.maxColorComponent, 0.45f * far.maxColorComponent, "dark line");
        }

        [Test] public void OnlyTheFirstPersonGunHasAWindow() { foreach (var id in Ids.Concat(Scopes.Take(3))) { Assert.AreEqual(id is "longbow" or "warden" or "reaper" ? 2 : 3, WeaponCatalog.Get(id).viewmodelPrefab.GetComponent<ViewmodelRig>().weaponRenderers.Single(r => r.name == "Lens").sharedMaterials.Length, id); Assert.AreEqual(1, WeaponCatalog.Get(id).worldPrefab.GetComponent<WorldWeapon>().renderers.Single(r => r.name == "Lens").sharedMaterials.Length, id); } }
    }
}
