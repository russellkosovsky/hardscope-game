using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static Hardscope.EditorTools.OutpostGround;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// OUTPOST: a half-abandoned desert base around a helicopter crash. About 65 x 65 m, +X east, +Z north. Alpha starts south-west, Bravo north-east.
    /// The wreck lies along the line from the command bunker (north-west) to the tents (south-east) and splits the middle between the teams. The layout is close to a mirror
    /// across that line: each side has a guard tower on its own flank and a hesco screen in front of its spawn. The drainage cut behind the tents is the low way round.
    /// Everything stands on OutpostGround.Height. Files: this one = plan, cover and gameplay; Structures = buildings; Dressing = clutter, decals, light; Backdrop = the valley.
    /// </summary>
    public static partial class BuildOutpost
    {
        static MapKit k;
        static Material _ground, _tent, _sand, _concrete, _cast, _floor, _planks, _ply, _canvas, _burlap, _green, _rust, _iron;

        [MenuItem("Hardscope/Maps/Build Outpost")] public static void Build() => Run("draft");
        public static void BuildNav() => Run("nav");
        public static void BuildFinal() => Run("final");

        /// <summary>Build, audit and take pictures in one editor run:  u.py method Hardscope.EditorTools.BuildOutpost.Batch -- -hsBake nav|draft|final|audit|skip -hsScene MP_Outpost -hsOut dir -hsViews "..."</summary>
        public static void Batch()
        {
            var bake = ScenarioRunner.Arg("-hsBake", "nav"); if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-hsProps") >= 0) { HescoSkin(); PropBuilder.Build(Home); } if (bake != "skip") { if (bake != "audit") Run(bake); OutpostAudit.Run(); if (bake is "draft" or "final") OutpostAudit.Light(); }
            if (ScenarioRunner.Arg("-hsViews") != null) Shots.Run(); if (ScenarioRunner.Arg("-hsLevels") != null) { OutpostAudit.Cost(ScenarioRunner.Arg("-hsViews")); Shots.Perf(); }
        }

        static void Run(string bake)
        {
            k = new MapKit("Outpost", "MP_Outpost"); k.Info.displayName = "OUTPOST"; k.Info.ambienceCue = Cues.AmbOutpost; k.Info.playArea = new Bounds(new Vector3(0, 8, 0), new Vector3(68, 24, 68)); k.Info.minimapRect = new Rect(-36, -36, 72, 72); k.Info.killY = -8;
            _covers.Clear(); Materials();
            Group("Ground"); OutpostGround.Build(k, _ground);
            Perimeter(); Bunker(); Crash(); Tents(); MotorPool(); Towers(); Yards(); Cover(); Dressing(); Backdrop(); Gameplay(); Lighting();
            Economy(); k.Finish(bake); Preview();
        }

        /// <summary>1280 x 720 picture for the menus, from the first intro camera.</summary>
        [MenuItem("Hardscope/Maps/Outpost Preview Picture")]
        public static void Preview()
        {
            var m = System.Array.Find(Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude), x => x.type == MarkerType.IntroCamera && x.id == "1"); if (!m) return;
            var c = new GameObject("PreviewCam").AddComponent<Camera>(); c.transform.SetPositionAndRotation(m.transform.position, m.transform.rotation); c.fieldOfView = 50; c.farClipPlane = 1500; c.nearClipPlane = 0.05f; c.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var urp = UniversalRenderPipeline.asset; var scale = urp.renderScale; urp.renderScale = 1; for (var i = 0; i < 6; i++) Capture.Render(c, 320, 180, false); System.IO.File.WriteAllBytes(Home + "/Preview.png", Capture.Render(c, 1280, 720, false)); urp.renderScale = scale; Object.DestroyImmediate(c.gameObject); AssetDatabase.ImportAsset(Home + "/Preview.png");
            var ti = (TextureImporter)AssetImporter.GetAtPath(Home + "/Preview.png"); if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
        }

        // ---------------------------------------------------------------- building blocks
        static Quaternion Yaw(float y) => Quaternion.Euler(0, y, 0);
        /// <summary>A box standing on the ground, sunk a little so slopes never show a gap.</summary>
        static GameObject Block(string name, float x, float z, float w, float h, float d, Material m, float yaw = 0, float lift = 0, float chamfer = 0.02f) { const float sink = 0.25f; var s = lift > 0 ? 0 : sink; return k.Box(name, At(x, z, lift + (h - s) / 2), new Vector3(w, h + s, d), m, chamfer, yaw == 0 ? null : Yaw(yaw)); }
        static int _turn;
        /// <summary>Row of earth-filled bastions from a to b. Low = 1.37 m (shoot over it standing), tall = two high, 2.4 m. torn = which piece of four is ripped open: 1, 2.. on the left of a to b, negative on the right.</summary>
        static void Hesco(float x0, float z0, float x1, float z1, bool tall = false, int torn = 0)
        {
            const float cell = 1.06f; var a = new Vector2(x0, z0); var d = new Vector2(x1, z1) - a; var n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / cell)); d.Normalize(); var c = a + d * (n * cell / 2); var yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg - 90; var h = tall ? 2.38f : 1.36f; var low = 9f; for (var i = 0; i <= n; i++) { var p = a + d * (i * cell); low = Mathf.Min(low, Height(p.x, p.y)); }
            Solid(new Vector3(c.x, low - 0.3f + (h + 0.3f) / 2, c.y), new Vector3(n * cell, h + 0.3f, 1.0f), SurfaceType.Sand, Yaw(yaw)); _spills.Clear();
            Bastions(new Vector3(a.x, low - 0.03f, a.y), new Vector3(d.x, 0, d.y), n, false, torn); if (tall) Bastions(new Vector3(a.x, low + 1.33f, a.y), new Vector3(d.x, 0, d.y), n, true); Drift(c, d, n * cell / 2, 0.53f);
        }
        static void Bastions(Vector3 a, Vector3 d, int n, bool low, int torn = 0)
        {
            for (int i = 0, piece = 1, m; i < n; i += m, piece++)
            {
                m = Mathf.Min(n - i, 4); if (low && m == 3) m = 2; var rip = m == 4 && torn != 0 && piece == Mathf.Abs(torn); var name = rip ? "Hesco4T" : (low ? "HescoLow" : "Hesco") + m + (m < 4 ? "" : low ? new[] { "", "B" }[_turn / 2 % 2] : new[] { "", "B", "C" }[_turn % 3]); var flip = rip ? torn < 0 : _turn % 2 == 1; _turn++;
                var c = a + d * ((i + m / 2f) * 1.06f); k.Prop(name, c, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90 + (flip ? 180 : 0)); if (rip) { var s = flip ? 1 : -1; var p = c + (d * 0.53f + new Vector3(d.z, 0, -d.x) * 0.53f) * s; _spills.Add(new Vector2(p.x, p.z)); }
            }
        }
        static readonly List<Vector2> _spills = new();
        /// <summary>Sand blown against the foot of a wall, all the way round it: half = its half length along d, deep = its half depth.</summary>
        static void Drift(Vector2 c, Vector2 d, float half, float deep)
        {
            var e = new Vector2(-d.y, d.x); var rim = new List<(Vector2 p, Vector2 n)>(); void Side(Vector2 u, Vector2 w, float hu, float hw) { var n = Mathf.Max(2, Mathf.CeilToInt(hu * 2 / 0.3f)); for (var i = 0; i <= n; i++) rim.Add((c + w * hw + u * Mathf.Lerp(-hu, hu, i / (float)n), i == 0 ? (w - u * 0.7f).normalized : i == n ? (w + u * 0.7f).normalized : w)); }
            Side(-d, e, half, deep); Side(-e, -d, deep, half); Side(d, -e, half, deep); Side(e, d, deep, half); Drift(rim, true);
        }
        /// <summary>The same along any foot line: points on it with the direction away from the wall. It lies on the ground in the ground's own material, highest at the wall and on the side the wind comes from, with a heap at every spill.</summary>
        static void Drift(List<(Vector2 p, Vector2 n)> rim, bool loop)
        {
            const int rows = 6; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); float N(Vector2 q, float size, float o) => Mathf.PerlinNoise(q.x / size + 50 + o, q.y / size + 50 - o);
            for (var i = 0; i < rim.Count; i++)
            {
                var (p, n) = rim[i]; var wind = 0.5f - 0.5f * Vector2.Dot(n, new Vector2(-0.84f, 0.54f)); var h = 0.05f + 0.30f * Mathf.Pow(N(p, 1.7f, 3), 1.4f) * (0.5f + 0.8f * wind); var w = 0.24f + 0.62f * N(p, 2.6f, 9) * (0.6f + 0.6f * wind); foreach (var q in _spills) { var g = Mathf.Exp(-(q - p).sqrMagnitude / 0.13f) * Mathf.Clamp01(Vector2.Dot(n, p - q) * 4 + 1); h += 0.34f * g; w += 0.42f * g; }
                var end = loop ? 1 : Mathf.Clamp01(Mathf.Min(i, rim.Count - 1 - i) / 3f); for (var j = 0; j < rows; j++) { var u = j / (rows - 1f); var q = p + n * (Mathf.Lerp(-0.07f, w, u)); var lift = h * end * Mathf.Pow(1 - u, 1.7f) + 0.03f * (N(q, 0.35f, 5) - 0.5f) * u * (1 - u) * 4 - 0.02f * u; v.Add(At(q.x, q.y, lift)); c.Add(Color.Lerp(new Color(0, 0.1f, 0, 1), Mask(q.x, q.y), u)); }
            }
            for (var i = 0; i < (loop ? rim.Count : rim.Count - 1); i++) for (var j = 0; j < rows - 1; j++) { int a = i * rows + j, b = (i + 1) % rim.Count * rows + j; t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); }
            var mesh = new Mesh { vertices = v.ToArray(), colors = c.ToArray(), triangles = t.ToArray() }; mesh.RecalculateNormals(); if (mesh.normals[1].y < 0) { t.Reverse(); mesh.triangles = t.ToArray(); mesh.RecalculateNormals(); } mesh.RecalculateBounds(); k.Raw("Drift", mesh, new[] { _ground }).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        static Quaternion Lean(float x, float z, float yaw, float amount = 1) => Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Normal(x, z)), amount) * Yaw(yaw);
        /// <summary>Lays a thing on the ground by its whole foot (w by d) and not by one point: tilted like the ground under its corners, and down until the last of them touches.</summary>
        static (Vector3 p, Quaternion q) Lie(float x, float z, float yaw, float w, float d, float sink = 0.03f)
        {
            var r = Yaw(yaw); float H(float a, float b) { var o = r * new Vector3(a * w / 2, 0, b * d / 2); return Height(x + o.x, z + o.z); } float pp = H(1, 1), pn = H(1, -1), np = H(-1, 1), nn = H(-1, -1), sx = (pp + pn - np - nn) / (2 * w), sz = (pp + np - pn - nn) / (2 * d), y = (pp + pn + np + nn) / 4, gap = 0;
            for (var i = 0; i < 9; i++) { float a = i % 3 - 1, b = i / 3 - 1; gap = Mathf.Max(gap, y + sx * a * w / 2 + sz * b * d / 2 - H(a, b)); } return (new Vector3(x, y - gap - sink, z), Quaternion.FromToRotation(Vector3.up, r * new Vector3(-sx, 1, -sz)) * r);
        }
        static void Jersey(float x, float z, float yaw) { var (p, q) = Lie(x, z, yaw, 2.9f, 0.55f, 0.04f); k.Prop("JerseyBarrier", p, q); Solid(p + q * new Vector3(0, 0.52f, 0), new Vector3(3.05f, 1.05f, 0.4f), SurfaceType.Concrete, q); }
        static void TWall(float x, float z, float yaw) { var p = At(x, z, -0.08f); var v = "ABC"[_turn++ % 3]; var q = Yaw(yaw + (_turn % 2) * 180) * Quaternion.Euler(0, 0, (_turn * 37 % 5 - 2) * 0.25f); Model("TWall_" + v, p, q); Solid(p + Vector3.up * 1.78f, new Vector3(1.5f, 3.56f, 0.28f), SurfaceType.Concrete, Yaw(yaw)); Solid(p + Vector3.up * 0.14f, new Vector3(1.5f, 0.28f, 1.16f), SurfaceType.Concrete, Yaw(yaw)); }
        /// <summary>Sandbag wall about as long as asked: 2.4 or 3.9 m pieces, waist high.</summary>
        static void Bags(float x, float z, float yaw, float length, float lift = 0) { var q = Lean(x, z, yaw, 0.7f); var p = At(x, z, lift - 0.04f); var big = length > 3; k.Prop(big ? "Bags_Wall35" : _turn++ % 2 == 0 ? "Bags_Wall2" : "Bags_Wall2B", p, q); Solid(p + q * new Vector3(0, 0.53f, 0), new Vector3(big ? 3.7f : 2.25f, 1.06f, 0.66f), SurfaceType.Sand, q); }
        static float _crate;
        /// <summary>Timber transport crate; the box you ask for decides which one. It stands level, its lowest corner in the ground; with a lift it stands on the crate placed before it.</summary>
        static void Crate(float x, float z, float yaw, float h = 1.2f, float lift = 0)
        {
            var p = At(x, z); if (lift > 0) p.y = _crate + lift - 0.005f; else { for (var i = 0; i < 4; i++) { var o = Yaw(yaw) * new Vector3((i % 2 - 0.5f) * 1.15f, 0, (i / 2 - 0.5f) * 1.05f); p.y = Mathf.Min(p.y, Height(x + o.x, z + o.z)); } p.y = _crate = p.y - 0.02f; }
            var name = h < 1f ? "CrateSmall" : h < 1.15f ? "CrateLong" : _turn++ % 2 == 0 ? "CrateBig_A" : "CrateBig_B"; var s = name == "CrateSmall" ? new Vector3(0.92f, 0.9f, 0.92f) : name == "CrateLong" ? new Vector3(1.7f, 1.05f, 0.96f) : new Vector3(1.22f, 1.2f, 1.22f); Model(name, p, yaw); Solid(p + Vector3.up * s.y / 2, s, SurfaceType.Wood, Yaw(yaw));
        }

        static readonly List<(Vector3 p, float yaw)> _covers = new();
        /// <summary>A place to crouch behind something; yaw is where to shoot.</summary>
        static void Hide(float x, float z, float yaw) => _covers.Add((At(x, z), yaw));

        // ---------------------------------------------------------------- the walls
        const float Wall = 32f, GateL = -12.2f, GateR = -5.8f;
        static void Perimeter()
        {
            Group("Perimeter"); _spills.Clear(); const float cell = 1.06f, w = Wall + 0.53f; var r = new System.Random(4);
            // Three tiers, each set back a little, coiled wire along the top.
            void Run(Vector2 a, Vector2 b)
            {
                var d3 = new Vector3(b.x - a.x, 0, b.y - a.y); var len = d3.magnitude; d3 /= len; var outward = new Vector3(a.x + b.x, 0, a.y + b.y); outward -= d3 * Vector3.Dot(outward, d3); outward.Normalize(); var n = Mathf.RoundToInt(len / cell); var yaw = Mathf.Atan2(d3.x, d3.z) * Mathf.Rad2Deg - 90; var mid = (a + b) / 2;
                for (var i = 0; i < n; i += 4)
                {
                    var m = Mathf.Min(4, n - i); var s = new Vector3(a.x, 0, a.y) + d3 * (i * cell); var c = s + d3 * (m * cell / 2); var y = Height(c.x, c.z) - 0.12f + (float)r.NextDouble() * 0.06f;
                    for (var t = 0; t < 3; t++) Bastions(new Vector3(s.x, y + t * 1.36f, s.z) + outward * (t * 0.34f + (float)r.NextDouble() * 0.05f), d3, m, t == 2, t == 0 && m == 4 && i / 4 % 7 == 3 ? Vector3.Dot(new Vector3(-d3.z, 0, d3.x), outward) < 0 ? 1 : -1 : 0);
                    if (m == 4) Model(r.Next(3) == 0 ? "RazorWire_B" : "RazorWire_A", new Vector3(c.x, y + 3.72f, c.z) + outward * 0.55f, yaw + (r.Next(2) == 0 ? 0 : 180), null, 0.1f);
                }
                var foot = new List<(Vector2, Vector2)>(); var away = new Vector2(-outward.x, -outward.z); for (var q = 0.7f; q < len - 0.6f; q += 0.35f) foot.Add((a + (b - a) * (q / len) + away * 0.53f, away)); Drift(foot, false); _spills.Clear();
                k.Box("Backing", new Vector3(mid.x, 1.7f, mid.y) + outward * 0.42f, new Vector3(len + 0.4f, 3.5f, 0.5f), _burlap, 0, Yaw(yaw), false); // seen only through the joints between bastions
                Solid(new Vector3(mid.x, 1.6f, mid.y) + outward * 0.35f, new Vector3(len + 1.6f, 4.4f, 1.7f), SurfaceType.Sand, Yaw(yaw));
            }
            Run(new(-w - 0.5f, w), new(w + 0.5f, w)); Run(new(w, w - 0.6f), new(w, -w + 0.6f)); Run(new(-w, -w + 0.6f), new(-w, w - 0.6f)); Run(new(-w - 0.5f, -w), new(GateL - 1.7f, -w)); Run(new(GateR + 1.7f, -w), new(w + 0.5f, -w));
            foreach (var x in new[] { GateL - 0.85f, GateR + 0.85f }) { TWall(x, -Wall - 0.55f, 0); TWall(x + (x < -9 ? -0.6f : 0.6f), -Wall + 0.45f, 90); }
            Model("GateSteel", At(-9f, -Wall - 0.7f), 0); Solid(At(-9f, -Wall - 0.7f, 1.5f), new Vector3(6.6f, 3.2f, 0.15f), SurfaceType.Metal);
            foreach (var s in new[] { -1, 1 }) { k.Clip(new Vector3(s * (Wall + 0.45f), 9, 0), new Vector3(1, 24, 70)); k.Clip(new Vector3(0, 9, s * (Wall + 0.45f)), new Vector3(70, 24, 1)); }
        }

        // ---------------------------------------------------------------- open ground between the big pieces
        static void Yards()
        {
            Group("Screens"); // hesco lines that hide each spawn; the second set is the first mirrored
            Hesco(-20.2f, -17.8f, -14.8f, -17.8f, true, -1); Hesco(-14.4f, -27.8f, -14.4f, -21.4f, true); Hesco(-24.6f, -13.6f, -21.4f, -13.6f, true);
            Hesco(17.8f, 20.2f, 17.8f, 14.8f, true, 1); Hesco(27.8f, 14.4f, 21.4f, 14.4f, true, 1); Hesco(13.6f, 28.6f, 13.6f, 25.4f, true); Hesco(-13.9f, -16.4f, -11.8f, -16.4f, true); Hesco(16.4f, 13.9f, 16.4f, 11.8f, true);
            Group("WaterPoint"); Hesco(-20.3f, -8f, -14f, -8f, true, -1); Hesco(-13.9f, -7.4f, -13.9f, -2.1f, true); Stand("FuelTanks", -17.4f, -4.2f, 0, new Vector3(2.7f, 1.72f, 3.2f), SurfaceType.Metal); Stand("WaterTote", -19.3f, -6.1f, 4, new Vector3(1.05f, 1.7f, 1.25f), SurfaceType.Metal); Stand("WaterTote", -19.4f, -4.5f, -3, new Vector3(1.05f, 1.7f, 1.25f), SurfaceType.Metal); Crate(-15f, -5.9f, 8);
            Group("GeneratorYard"); for (var i = 0; i < 4; i++) TWall(2.6f + i * 1.52f, 13.6f, 0); for (var i = 0; i < 4; i++) TWall(8.4f, 14.4f + i * 1.52f, 90); Stand("GeneratorTrailer", 4.6f, 16.6f, 74, new Vector3(1.4f, 1.7f, 2.6f), SurfaceType.Metal); Stand("GeneratorOld", 7f, 19.6f, 200, new Vector3(0.95f, 1.35f, 1.4f), SurfaceType.Metal); Stand("LightTower", 2.4f, 19.8f, 30, new Vector3(1.3f, 1.3f, 2.2f), SurfaceType.Metal);
            Group("GateYard"); GuardShack(-3.6f, -26.6f); Container("ContainerOpen_Green", 0.2f, -14.9f, 0); Crate(4.0f, -15.2f, 5);
            for (var i = 0; i < 6; i++) { if (i == 1) continue; var a = i * 60f + 15; var q = Yaw(a); var p = At(0.6f, -20.9f, -0.04f); k.Prop("Bags_Arc", p + q * new Vector3(0, 0, 2.05f), q * Yaw(180)); Solid(p + q * new Vector3(0, 0.53f, 2.2f), new Vector3(2.55f, 1.06f, 0.75f), SurfaceType.Sand, q); }
            Model("Mortar", At(0.6f, -20.9f), 150);
            Group("NorthRoad"); for (var i = 0; i < 3; i++) Stand("PortaToilet", -24.4f + i * 1.75f, 30.4f, 180 + i * 7 - 7, new Vector3(1.2f, 2.3f, 1.2f), SurfaceType.Metal); k.Prop("AntennaMast", At(-10.4f, 30.2f, -0.1f)); Solid(At(-10.4f, 30.2f, 4), new Vector3(0.7f, 8, 0.7f), SurfaceType.Metal); Stand("SatDish", -8.4f, 30.2f, 200, new Vector3(1.6f, 1.6f, 1.5f), SurfaceType.Metal); Hesco(-13.4f, 26.8f, -10.2f, 26.8f, true); TWall(-1.4f, 21.6f, 78); TWall(-1.7f, 20.1f, 80); TruckBox(-3.4f, 27.6f, 96);
        }

        static void Cover()
        {
            Group("Cover");
            // Main road, gate to north road: staggered barriers, one every slide length.
            Jersey(-10.9f, -26.4f, 8); Jersey(-7.4f, -21.6f, -6); CarBurnt(-10.6f, -14.6f, 104); Jersey(-7.6f, -7.6f, 84); Jersey(-11.2f, -2.4f, 97); Hesco(-11.9f, 5.6f, -9.8f, 5.6f); Jersey(-7.3f, 11.6f, 4); Jersey(-10.8f, 21.4f, 92);
            Hide(-10.9f, -27.4f, 0); Hide(-10.9f, -25.4f, 180); Hide(-7.4f, -22.6f, 0); Hide(-7.4f, -20.7f, 180); Hide(-10.6f, -17.8f, 0); Hide(-10.2f, -11.4f, 180); Hide(-8.5f, -7.6f, 90); Hide(-12.1f, -2.4f, 90); Hide(-10.9f, 6.7f, 180); Hide(-10.9f, 4.5f, 0); Hide(-7.3f, 12.6f, 180); Hide(-7.3f, 10.6f, 0);
            // South lane, west to east past the tail.
            Hesco(-23.6f, -9.6f, -22.4f, -9.6f); Bags(-4.2f, -7.6f, 40, 3.6f); Bags(-2.3f, -9.3f, 5, 1.9f); Jersey(8.2f, -11.9f, 82); Crate(12.6f, -9.2f, 20); Crate(13.7f, -8.3f, 55, 0.9f);
            Hide(-24.4f, -10.4f, 60); Hide(-5.1f, -8.5f, 40); Hide(-2.3f, -10.2f, 5); Hide(7.1f, -11.9f, 90); Hide(9.6f, -11.8f, -90); Hide(12.3f, -10.3f, 0);
            // North side of the wreck.
            Bags(5.2f, 6.2f, 45, 3.8f); Bags(7f, 4.2f, 80, 1.9f); Hesco(-1.6f, 10.4f, 1.4f, 10.4f); Jersey(11.8f, 9.6f, 88); Jersey(10.9f, 1.4f, 80); Bags(-3.4f, 17.9f, 90, 3.6f); 
            Hide(6f, 7.1f, 225); Hide(8f, 4.3f, 260); Hide(-0.2f, 11.6f, 180); Hide(12.7f, 9.6f, 270); Hide(11.9f, 1.4f, 270); Hide(-2.6f, 17.9f, 270); Hide(-3f, 29.2f, 180);
            // West road and the alley behind the bunker.
            Hesco(-30.9f, 1.2f, -28.8f, 1.2f, true); Jersey(-26.6f, -0.8f, 12); Crate(-30.6f, 8.6f, 10); Crate(-31f, 21.6f, -8); Hesco(-25.4f, 24.6f, -23.2f, 24.6f); Hesco(-18.6f, 22.4f, -16.4f, 22.4f, true);
            Hide(-29.9f, 0.1f, 0); Hide(-29.9f, 2.3f, 180); Hide(-26.6f, -1.8f, 0); Hide(-30.6f, 9.7f, 180); Hide(-30.6f, 20.3f, 0); Hide(-24.3f, 25.7f, 150); Hide(-17.5f, 23.5f, 120);
            // Alley behind the motor pool, and the tents' yard.
            Crate(31f, 9.6f, 6); Crate(30f, -0.4f, -6); Crate(30.1f, -0.5f, 9, 1.2f, 1.2f); Crate(30.2f, -1.7f, 3, 1.05f); Ambulance(26.2f, -17.4f, 84); Crate(25.2f, -24.4f, -14);  Hide(30.9f, 10.8f, 180); Hide(24.6f, -17.3f, 90);  Hide(25.4f, -23.2f, 180);
        }

        // ---------------------------------------------------------------- gameplay
        static void Gameplay()
        {
            Group("Gameplay");
            (float x, float z, float yaw)[] alpha = { (-29f, -29f, 40), (-25.5f, -29.5f, 30), (-21.5f, -29f, 20), (-17.6f, -29.2f, 10), (-29.4f, -24.8f, 40), (-25.4f, -25f, 30), (-20.6f, -24.6f, 30), (-17.4f, -25f, 20), (-29.2f, -20.8f, 20), (-24.6f, -20.6f, 20) };
            foreach (var (x, z, yaw) in alpha)
            {
                k.Marker(MarkerType.SpawnAlpha, At(x, z), yaw); var (bx, bz, by) = (-z, -x, 270 - yaw); // the same places, mirrored; two of them would touch the rusty van
                if (x == -25.5f) (bx, bz, by) = (28f, 25.5f, 250f); else if (x == -21.5f) (bx, bz, by) = (28f, 21.5f, 280f); k.Marker(MarkerType.SpawnBravo, At(bx, bz), by);
            }
            (float x, float z, float yaw)[] any = { (-30f, 28.4f, 135), (-18.4f, 26f, 120), (-29.8f, 13f, 180), (-24.6f, 5f, 160), (-23.4f, 13.6f, 90), (-15.6f, 11.4f, 135), (-19.2f, -2.6f, 60), (-3.4f, 14f, 160), (0.4f, 28.8f, 180), (5.2f, 18.6f, 250), (24.4f, -26.3f, 340), (10.5f, -20f, 0), (19.5f, -23f, 0), (24.6f, -9f, 270), (27.4f, -20.6f, 340), (29.4f, 6.6f, 200), (15.8f, 9.6f, 200), (24.2f, 13.1f, 280), (-0.6f, -27.4f, 0), (-12.6f, -29.5f, 30), (29.4f, -17f, 180), (6f, -29.8f, 90) };
            foreach (var (x, z, yaw) in any) k.Marker(MarkerType.SpawnAny, Floor(x, z), yaw);
            k.Marker(MarkerType.Flag, Floor(-23.4f, 12f), 90, "A", radius: 3.2f); k.Marker(MarkerType.Flag, At(2.7f, -2.6f), 45, "B", radius: 4.2f); k.Marker(MarkerType.Flag, At(18.6f, -2.9f), 270, "C", radius: 3.6f);
            (Vector3 p, float yaw)[] perch =
            {
                (Deck(SwTower, 1.7f, 0.9f), 45), (Deck(SwTower, -0.4f, 0.9f), 20), (Deck(NTower, 1.7f, 0.9f), 225), (Deck(NTower, -0.4f, 0.9f), 250), (new(-14.3f, RoofY, 10.2f), 135), (new(-17.6f, RoofY, 9.75f), 180), (new(-14.3f, RoofY, 15.6f), 80), (new(16f, CarportY, 1.4f), 265), (new(2.2f, At(0.2f, -14.9f).y + 2.62f, -14.9f), 0),
                (At(-10.9f, -28f), 0), (At(-30.4f, 25.4f), 95), (At(10.6f, 27f), 185), (At(10.5f, -25.6f), 0), (Floor(-14.6f, 12f), 110), (At(-24.6f, -10.6f), 80)
            };
            foreach (var (p, yaw) in perch) k.Marker(MarkerType.Snipe, p, yaw);
            foreach (var (p, yaw) in _covers) k.Marker(MarkerType.Cover, p, yaw);
            void Lane(string id, params (float x, float z)[] pts) { for (var i = 0; i < pts.Length; i++) k.Marker(MarkerType.Lane, Floor(pts[i].x, pts[i].z), i + 1 < pts.Length ? Mathf.Atan2(pts[i + 1].x - pts[i].x, pts[i + 1].z - pts[i].z) * Mathf.Rad2Deg : 0, id); }
            Lane("bunker", (-26.8f, -15f), (-23.4f, -3f), (-23.6f, 6.4f), (-23.6f, 11.4f), (-24.5f, 16.7f), (-15.5f, 16.7f), (-9.2f, 17f), (-5f, 21.6f), (4f, 23.4f), (15.4f, 23.2f));
            Lane("crash", (-12.4f, -19.6f), (-11.2f, -9.6f), (-5.6f, -4.4f), (3.2f, -3.4f), (4.4f, 2.6f), (9.4f, 8f), (12f, 12.6f), (19.6f, 13f));
            Lane("tents", (-12f, -29.6f), (-5.4f, -24.4f), (5.4f, -24f), (10.5f, -21f), (10.5f, -13.6f), (15f, -11.6f), (22f, -9f), (29.2f, -6.4f));
            Lane("motor", (29.8f, 15.8f), (30f, 4f), (22f, -3.8f), (18f, 2.6f), (12.4f, 6f), (19.4f, 12.6f));
            Lane("trench", (-2.4f, -30f), (3f, -30f), (9f, -29.7f), (18f, -29.8f), (27f, -27.8f), (29.5f, -20f), (29.4f, -13f), (29.6f, -6.4f));
            // Climbs and drops for the bots; the player just jumps.
            var south = At(0.2f, -14.9f).y + 2.62f; var shop = At(24.8f, 10f).y + 2.62f;
            Link(At(5.4f, -14.9f), new Vector3(2.3f, south, -14.9f), true); Link(At(20.4f, 11.7f), new Vector3(22.7f, shop, 10f), true); Link(new Vector3(24.8f, shop, 9.6f), new Vector3(24.8f, CarportY, 7.4f), true); Link(new Vector3(15f, CarportY, 4f), At(12.6f, 4f), false);
            Link(At(-16.4f, 21.2f), new Vector3(-15f, RoofY, 17.6f), true); Link(new Vector3(-20.4f, RoofY, 9.2f), At(-20.4f, 6.6f), false); Link(new Vector3(-13.6f, RoofY, 13f), At(-11.2f, 13f), false);
            Link(new Vector3(-14.7f, RoofY, 11f), new Vector3(-16f, BunkerFloor, 11f), false);
            foreach (var x in new[] { 4.4f, 23.6f }) Link(At(x, -27.7f), At(x, -29.8f), true); // beside the tents: the edge in front of them is taken by sandbags
            for (var i = 0; i < 4; i++) { var a = (45 + i * 90) * Mathf.Deg2Rad; k.Marker(MarkerType.HeliPath, new Vector3(Mathf.Sin(a) * 34, 28, Mathf.Cos(a) * 34), 45 + i * 90 + 90, i.ToString()); }
            void Intro(string id, Vector3 eye, Vector3 look) { var m = k.Marker(MarkerType.IntroCamera, eye, 0, id); m.transform.rotation = Quaternion.LookRotation(look - eye); }
            Intro("1", new Vector3(-10.6f, 4.4f, -15.4f), new Vector3(1.5f, 1.8f, 2)); Intro("2", Deck(SwTower, 0.4f, -0.6f) + Vector3.up * 1.5f, new Vector3(4, 1, 3)); Intro("3", new Vector3(9.6f, 1.2f, 8.4f), new Vector3(-6, 1.9f, -2.5f)); Intro("4", new Vector3(28f, 6.4f, -14f), new Vector3(-6, 1.2f, 4));
            k.Indoor(new Vector3(-20, 2.1f, 13.5f), new Vector3(13.2f, 3.2f, 9.2f)); foreach (var t in TentPlan) k.Indoor(At(t.x, t.z, 1.5f), t.yaw == 0 ? new Vector3(5.8f, 3, 11.8f) : new Vector3(11.8f, 3, 5.8f));
        }
        static void Link(Vector3 from, Vector3 to, bool both) { var l = new GameObject("Link").AddComponent<NavMeshLink>(); l.transform.SetParent(k.Root, false); l.transform.position = from; l.startPoint = Vector3.zero; l.endPoint = to - from; l.width = 0.6f; l.bidirectional = both; l.costModifier = 6; l.area = 2; }
        /// <summary>The first floor below head height here (inside buildings, on slabs), or the ground.</summary>
        static Vector3 Floor(float x, float z) { Physics.SyncTransforms(); var g = At(x, z); return Physics.Raycast(g + Vector3.up * 1.6f, Vector3.down, out var h, 3.5f, Layers.MoveMask) ? h.point : g; }

        static void Lighting()
        {
            var sun = k.Sun(50, -38, new Color(1f, 0.95f, 0.86f), 4.2f); _tent.SetVector("_SunDir", -sun.transform.forward); _tent.SetVector("_SunLight", sun.color.linear * sun.intensity); EditorUtility.SetDirty(_tent); k.Look("Look_Outpost"); Sky(1.2f, 0); RenderSettings.ambientIntensity = 1.05f;
            Group("Reflections"); k.Reflection(new Vector3(0, 3, 0), new Vector3(70, 14, 70)); k.Reflection(new Vector3(-20, 2.2f, 16.6f), new Vector3(13.4f, 3.2f, 2.9f), 128); { var box = new Vector3(21.5f, 1.7f, 3.4f); var eye = new Vector3(21.5f, 2, -0.7f); var p = k.Reflection(eye, new Vector3(14.6f, 3.6f, 9.8f), 128); p.center = box - eye; } /* it looks from just outside the eave: from the middle of the carport it saw the inside of the armoured car and a dark roof, and the car lost the sky */ k.Reflection(new Vector3(-17, 2.2f, 12), new Vector3(7, 3.2f, 6.2f), 128); k.Reflection(new Vector3(-23.5f, 2.2f, 12), new Vector3(5.8f, 3.2f, 6.2f), 128);
        }
    }
}
