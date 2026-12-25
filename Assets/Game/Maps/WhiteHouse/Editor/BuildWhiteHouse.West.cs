using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// What stands and lies in the west: Oval Office, Press Room, Cabinet Room, Roosevelt Room, corridor, colonnade and Rose Garden, situation room.
    /// The story: three weeks ago the armoured guards fell back from the garden through the corridor. They held the Cabinet Room behind the great table. Then came fire, looters and winter. Each room has one story and its own kind of mess (briefs of whlook): graves, paper, the last broadcast, the table, snow, emptiness, the ones who stayed seated.
    /// Walls, windows, holes and the snow and splinters below windows are whshell's (.Ruin); what moves, burns and frightens comes from D (.Dread).
    /// Big things have colliders and leave 1.5 m to pass; chairs, bodies and small things have none. Screens wake with the power.
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        static Material mWStain, mWOld, mWHole, mWPaper, mWRubber, mWPlastic, mWGrey, mWoodRed, mWLeaf, mWVoid, mWPaperDark; static Transform _west;

        static partial void West()
        {
            mWStain = Ready("Decals", SurfaceType.Dirt); mWPaper = Tint("Paper", "WhitePaint", new Color(0.62f, 0.62f, 0.60f), SurfaceType.Dirt, 0.08f); mWRubber = Ready("Rubber", SurfaceType.Dirt); mWPlastic = Ready("PlasticBlack", SurfaceType.Dirt); mWGrey = Ready("PlasticGrey", SurfaceType.Dirt); mWoodRed = Own("Mahogany", SurfaceType.Wood);
            mWHole = PropBuilder.Load(Dir("Materials"), "M_BulletHoles", "Shader Graphs/Decal"); mWHole.SetTexture("Base_Map", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Vfx/Textures/T_DecalImpact_BC.png")); mWHole.SetFloat("Normal_Blend", 0); mWHole.enableInstancing = true; EditorUtility.SetDirty(mWHole);
            mWOld = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Maps/Blackridge/Materials/M_Decals.mat"); mWLeaf = Ready("Bark", SurfaceType.Dirt); mWVoid = Ready("Charcoal", SurfaceType.Dirt); mWPaperDark = Tint("PaperDark", "WhitePaint", new Color(0.30f, 0.30f, 0.29f), SurfaceType.Dirt, 0.05f);
            WOvalOffice(); WPressRoom(); WCorridor(); WCabinetRoom(); WRoosevelt(); WGarden(); WSituation(); WRuin();
            { var (p, yaw) = WRound(196, 0.03f, 1.55f); Read("oval_office", "Host", p.x, p.y, p.z, yaw); } Read("oval_office"); Read("west_wing", "Press", -43.65f, Low + 1.6f, 0.15f, N); Read("west_wing", "HeadNotVest", -45.55f, Low + 1.75f, -3.8f, N); Read("west_wing"); Read("rose"); Read("situation", "Heat", -53.2f, Deep + 1.55f, -12.8f, N); /* out of the glare of the lamp on the floor */ Read("situation");
        }

        // ================================================================ tools
        static void WGroup(string n) => _west = k.Group(n);
        static Vector3 WV(float x, float y, float z) => new(x, y, z);
        /// <summary>A prop that has not landed yet is left out without a complaint.</summary>
        static GameObject WMaybe(string name, float x, float y, float z, float yaw = 0, float scale = 1, bool collide = false) => k.HasProp(name) ? P(name, x, y, z, yaw, scale, collide) : null;
        /// <summary>Turned over by the three angles and laid on height y.</summary>
        static GameObject WLay(string name, float x, float y, float z, Vector3 euler, float scale = 1, bool collide = false)
        {
            if (!k.HasProp(name)) return null; var g = k.Prop(name, WV(x, y, z), Quaternion.Euler(euler), scale, collide); if (!g) return null; var r = g.GetComponentsInChildren<Renderer>(); var b = r[0].bounds; foreach (var o in r) b.Encapsulate(o.bounds); g.transform.position += Vector3.up * (y - b.min.y - 0.006f); return g;
        }
        /// <summary>Wider or lower than it was made: curtains.</summary>
        static void WStretch(string name, Vector3 at, float yaw, float sx, float sy, float roll = 0) { var g = k.Prop(name, at, Quaternion.Euler(0, yaw, roll), 1, false); if (g) g.transform.localScale = new Vector3(sx, sy, 1); }
        /// <summary>A screen or a rack: dark until the breaker is thrown.</summary>
        static void WLive(string prop, float x, float y, float z, float yaw, bool collide = true) { Unit("Screen", WV(x, y + 0.4f, z) + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.4f, true, _ => k.Prop(prop, WV(x, y, z), yaw, 1, collide)); k.Under(_west); }
        /// <summary>A solid box one does not see, for things made of small parts.</summary>
        static void WSolid(Vector3 c, Vector3 size, Quaternion q, SurfaceType s) { var g = new GameObject("Solid"); k.Adopt(g); g.transform.SetPositionAndRotation(c, q); var b = g.AddComponent<BoxCollider>(); b.size = size; b.sharedMaterial = CalibrationScene.Phys("S_" + s); GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.NavigationStatic); }

        // Cells of M_Decals
        const int WsSoot = 2, WsHand = 4, WsSmear = 5, WsPool = 6, WsSpray = 7, WsAsh = 8, WsPrints = 10;
        static void WStain(int cell, Vector3 at, Vector3 into, float roll, float w, float h, float fade = 1, float depth = 0.25f) { var p = k.Decal(mWStain, at, into, roll, w, h, depth); p.uvScale = Vector2.one / 4; p.uvBias = new Vector2(cell % 4 / 4f, 0.75f - cell / 4 / 4f); p.fadeFactor = fade; p.drawDistance = 28; }
        static void WFloor(int cell, float x, float y, float z, float roll, float w, float h, float fade = 1) => WStain(cell, WV(x, y, z), Vector3.down, roll, w, h, fade);
        /// <summary>Blood of somebody who was dragged. roll = the way he went.</summary>
        static void WDrag(float x, float y, float z, float roll, float w, float h, float fade = 1) { if (AssetDatabase.LoadAssetAtPath<Material>($"{Art}Materials/M_RuinDecals.mat")) WLate("RuinDecals", 2 + (Mathf.RoundToInt(Mathf.Abs(x * 7 + z * 3)) & 1), WV(x, y, z), Vector3.down, roll, w * 1.3f, h, fade); else WFloor(WsSmear, x, y, z, roll, w, h, fade); }
        enum WHit { Plaster, Wood, Glass }
        /// <summary>Bullet holes around a point of a wall. into = the way the bullets went.</summary>
        static void WHoles(Vector3 c, Vector3 into, float w, float h, int n, WHit kind, int seed)
        {
            var r = new Random(seed); var side = Vector3.Cross(Vector3.up, into).normalized; var (row, col) = kind switch { WHit.Plaster => (3, 4), WHit.Wood => (1, 0), _ => (4, 0) };
            for (var i = 0; i < n; i++) { var size = kind == WHit.Glass ? Rnd(r, 0.3f, 0.5f) : Rnd(r, 0.13f, 0.2f); float a = Rnd(r, -1, 1), b = Rnd(r, -1, 1); var p = k.Decal(mWHole, c + side * (a * Mathf.Abs(a) * w / 2) + Vector3.up * (b * Mathf.Abs(b) * h / 2), into, kind == WHit.Wood ? 0 : Rnd(r, 0, 360), size, size, 0.2f); var u = col + r.Next(4); p.uvScale = Vector2.one / 8; p.uvBias = new Vector2(u / 8f, 1 - (row + 1) / 8f); p.drawDistance = 18; }
        }
        /// <summary>Sheets of paper, each a hair above the last so that none flickers.</summary>
        static void WPapers(float x, float y, float z, float rx, float rz, int n, int seed) { var r = new Random(seed); for (var i = 0; i < n; i++) { float a = Rnd(r, 0, 6.28f), q = Mathf.Sqrt((float)r.NextDouble()); Part(mWPaper, WV(x + Mathf.Cos(a) * q * rx, y + 0.004f + i * 0.0006f, z + Mathf.Sin(a) * q * rz), WV(0.18f, 0.0008f, 0.255f), Quaternion.Euler(0, Rnd(r, 0, 360), 0)); } }
        static void WShells(float x, float y, float z, float rad, int n, int seed) { var r = new Random(seed); for (var i = 0; i < n; i++) { float a = Rnd(r, 0, 6.28f), q = rad * Mathf.Sqrt((float)r.NextDouble()); Part(mBrass, WV(x + Mathf.Cos(a) * q, y + 0.006f, z + Mathf.Sin(a) * q), WV(0.010f, 0.010f, 0.034f), Quaternion.Euler(0, Rnd(r, 0, 360), 0)); } }
        static void WCable(string n, float y, params (float x, float z)[] p) { var pts = new Vector3[p.Length]; for (var i = 0; i < p.Length; i++) pts[i] = WV(p[i].x, y + 0.011f, p[i].z); k.Pipe(n, 0.011f, mWRubber, false, pts); }
        /// <summary>Our eagle and key as a round plate on a wall.</summary>
        static void WSeal(Vector3 c, Vector3 n, float r)
        {
            const int m = 40; var right = Vector3.Cross(Vector3.up, -n).normalized; var p = new Vector3[m]; var nn = new Vector3[m]; var uv = new Vector2[m]; for (var i = 0; i < m; i++) { var a = i * Mathf.PI * 2 / m; p[i] = c + (right * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * r; nn[i] = n; uv[i] = new Vector2(0.5f + Mathf.Cos(a) * 0.49f, 0.5f + Mathf.Sin(a) * 0.49f); }
            var s = new Shape(); s.Quad(Ready("Seal", SurfaceType.Metal), p, nn, uv); s.Emit("Seal", null, 0);
        }
        /// <summary>A place on the wall of the Oval Office and the way it looks into the room.</summary>
        static (Vector3 at, float yaw) WRound(float deg, float inset, float up = 0) { var o = OvalOut(OvalRx, OvalRz, deg); return (OnOval(Oval, OvalRx, OvalRz, deg, up) - o * inset, YawOf(-o)); }
        static GameObject WOnRound(string prop, float deg, float inset, float up = 0, float turn = 0, bool collide = true) { var (p, yaw) = WRound(deg, inset, up); return k.HasProp(prop) ? k.Prop(prop, p, yaw + turn, 1, collide) : null; }
        /// <summary>A picture in the Oval Office that hangs crooked by some degrees.</summary>
        static void WTilted(string prop, float deg, float up, float roll) { var (p, yaw) = WRound(deg, 0.06f, up); if (k.HasProp(prop)) k.Prop(prop, p, Quaternion.Euler(0, yaw, roll), 1, false); }
        static void WPrinter(float x, float y, float z, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 At(float a, float b, float c) => WV(x, y, z) + q * WV(a, b, c); Part(mWGrey, At(0, 0.15f, 0), WV(0.5f, 0.3f, 0.42f), q); Part(mWPlastic, At(0, 0.315f, -0.02f), WV(0.46f, 0.03f, 0.36f), q); Part(mWPlastic, At(0, 0.12f, 0.215f), WV(0.36f, 0.06f, 0.012f), q); Part(mWGrey, At(0, 0.075f, 0.29f), WV(0.34f, 0.012f, 0.2f), q * Quaternion.Euler(-9, 0, 0)); Part(mWPaper, At(0.01f, 0.092f, 0.31f), WV(0.21f, 0.004f, 0.26f), q * Quaternion.Euler(-9, 5, 0));
        }


        // ---------------------------------------------------------------- what three weeks did
        // Cells of Blackridge's stains
        const int WsLeakA = 0, WsLeakB = 1, WsLeakC = 2, WsCrack = 9, WsMildew = 10, WsTally = 12;
        static void WAge(int cell, Vector3 at, Vector3 into, float roll, float w, float h, float fade = 1) { var p = k.Decal(mWOld, at, into, roll, w, h, 0.25f); p.uvScale = Vector2.one / 4; p.uvBias = new Vector2(cell % 4 / 4f, 0.75f - cell / 4 / 4f); p.fadeFactor = fade; p.drawDistance = 28; }
        // Cells of the two late atlases; until they have landed nothing is drawn
        const int WsClaws = 11, WsBullets = 8, WsBoots = 15, WsSlide = 5, WsArrow = 4, WsDeadInside = 10, WsWeWaited = 11, WsBurn = 7;
        static void WLate(string mat, int cell, Vector3 at, Vector3 into, float roll, float w, float h, float fade) { var m = AssetDatabase.LoadAssetAtPath<Material>($"{Art}Materials/M_{mat}.mat"); if (!m) return; var p = k.Decal(m, at, into, roll, w, h, 0.25f); p.uvScale = Vector2.one / 4; p.uvBias = new Vector2(cell % 4 / 4f, 0.75f - cell / 4 / 4f); p.fadeFactor = fade; p.drawDistance = 30; }
        static void WMark(int cell, Vector3 at, Vector3 into, float roll, float w, float h, float fade = 1) => WLate("RuinDecals", cell, at, into, roll, w, h, fade);
        static void WScrawl(int cell, Vector3 at, Vector3 into, float roll, float size) => WLate("Scrawls", cell, at, into, roll, size, size, 1);
        /// <summary>Crumbs of plaster and brick, large ones rare.</summary>
        static void WGrit(float x, float y, float z, float rx, float rz, int n, int seed) { var r = new Random(seed); for (var i = 0; i < n; i++) { var e = Mathf.Lerp(0.02f, 0.15f, Mathf.Pow((float)r.NextDouble(), 3)); Part(r.Next(4) == 0 ? mOldBrick : mCeilingLow, WV(x + Rnd(r, -rx, rx), y + e * 0.2f, z + Rnd(r, -rz, rz)), WV(e * Rnd(r, 0.7f, 1.5f), e * 0.5f, e), Quaternion.Euler(Rnd(r, -20, 20), Rnd(r, 0, 360), Rnd(r, -20, 20))); } }
        static void WLeaves(float x, float y, float z, float rx, float rz, int n, int seed) { var r = new Random(seed); for (var i = 0; i < n; i++) Part(mWLeaf, WV(x + Rnd(r, -rx, rx), y + 0.008f, z + Rnd(r, -rz, rz)), WV(Rnd(r, 0.03f, 0.07f), 0.002f, Rnd(r, 0.03f, 0.05f)), Quaternion.Euler(Rnd(r, -14, 14), Rnd(r, 0, 360), Rnd(r, -14, 14))); }
        /// <summary>A piece of ceiling that came down where one walks: hole, wires, flat slabs one steps over. y = ceiling.</summary>
        static void WFallen(float x, float z, float size, float y, float floor, float turn, int seed, bool wires = true)
        {
            WMaybe("CeilingHole", x, y, z, turn, size); if (wires) WMaybe("CablesHanging", x + 0.3f * size, y, z - 0.2f * size, turn + 70); WMaybe("PlasterSlabs", x, floor, z, turn + 25); WMaybe("RubbleS", x - 0.4f * size, floor, z + 0.3f * size, turn); WGrit(x, floor, z, size * 1.3f, size * 1.2f, 70, seed);
        }
        /// <summary>Paper in a drift against a wall: from a at the wall to b, d deep, h high. out_ = away from the wall.</summary>
        static void WPaperDrift(Vector3 a, Vector3 b, Vector3 out_, float d, float h, int seed)
        {
            var r = new Random(seed); var len = Vector3.Distance(a, b); var u = (b - a) / len; var m = Mathf.Max(4, Mathf.RoundToInt(len / 0.2f)); const int q = 5; var s = new Shape(); float ph = Rnd(r, 0, 6);
            Vector3 At(int i, int j) { float x = i / (float)m, y = j / (float)q; var hill = Mathf.Sin(Mathf.PI * x) * (0.75f + 0.25f * Mathf.Sin(x * 11 + ph)); return a + u * (x * len) + out_ * (y * d * (0.55f + 0.45f * hill)) + Vector3.up * (0.003f + h * hill * Mathf.Pow(1 - y, 1.5f)); }
            // A dark core, and on it nothing but single sheets
            for (var i = 0; i < m; i++) for (var j = 0; j < q - 1; j++) { Vector3 p0 = At(i, j), p1 = At(i + 1, j), p2 = At(i + 1, j + 1), p3 = At(i, j + 1); var n = Vector3.Cross(p1 - p0, p3 - p0).normalized; if (n.y < 0) n = -n; s.Flat(mWPaperDark, p0, p1, p2, p3, n); } s.Emit("West_Paper", null, 0);
            var c = Mathf.RoundToInt(len * d * 330); for (var i = 0; i < c; i++) { float x = Rnd(r, 0.02f, 0.98f) * m, y = Mathf.Pow((float)r.NextDouble(), 0.8f) * q * 0.99f; int xi = (int)x, yi = (int)y; Vector3 p0 = At(xi, yi), p1 = At(xi + 1, yi), p3 = At(xi, yi + 1); var n = Vector3.Cross(p1 - p0, p3 - p0).normalized; if (n.y < 0) n = -n; var at = p0 + (p1 - p0) * (x - xi) + (p3 - p0) * (y - yi) + n * Rnd(r, 0.004f, 0.045f); Part(mWPaper, at, WV(0.18f, 0.0008f, 0.255f), Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(Rnd(r, -38, 38), Rnd(r, 0, 360), Rnd(r, -38, 38))); }
        }
        /// <summary>A grave: mound of frozen earth 1.9 m long with a cross of chair legs at its head. yaw = where the head lies. open: earth thrown out, nobody in it. sunk: the middle has fallen in.</summary>
        static void WGrave(float x, float z, float yaw, int seed, bool open = false, bool sunk = false)
        {
            var r = new Random(seed); var q = Quaternion.Euler(0, yaw, 0); const int nu = 10, nv = 20; const float w = 0.78f, l = 1.85f; float ph = Rnd(r, 0, 6); var o = WV(x, Low, z); var soil = Tint("GraveSoil", "FrozenSoil", new Color(1.9f, 1.6f, 1.3f), SurfaceType.Dirt); var pts = new Vector3[nu + 1, nv + 1];
            for (var i = 0; i <= nu; i++) for (var j = 0; j <= nv; j++) { float a = i / (float)nu * 2 - 1, b = j / (float)nv * 2 - 1, d = Mathf.Sqrt(Mathf.Min(1, a * a * a * a + b * b * b * b)); var h = 0.25f * Mathf.Pow(1 - d, 0.6f); if (open) { var rim = Mathf.Exp(-Mathf.Pow((d - 0.72f) / 0.16f, 2)); h = 0.17f * rim * (1 - Mathf.Clamp01((d - 0.9f) * 10)) + 0.012f; } else if (sunk) h -= 0.2f * Mathf.Exp(-(a * a * 3 + (b - 0.1f) * (b - 0.1f) * 5)); h = Mathf.Max(d > 0.99f ? -0.01f : 0.01f, h + (d < 0.95f ? 0.022f * Mathf.Sin(a * 9 + ph) * Mathf.Sin(b * 17 + ph) : 0)); pts[i, j] = o + q * WV(a * w / 2, h, b * l / 2); }
            Vector3 Nor(int i, int j) { var n = Vector3.Cross(pts[i, Mathf.Min(j + 1, nv)] - pts[i, Mathf.Max(j - 1, 0)], pts[Mathf.Min(i + 1, nu), j] - pts[Mathf.Max(i - 1, 0), j]).normalized; return n.y < 0 ? -n : n; }
            Vector2 U(Vector3 v) => new(v.x, v.z); var s = new Shape(); for (var i = 0; i < nu; i++) for (var j = 0; j < nv; j++) { var mid = open && Mathf.Abs(i + 0.5f - nu / 2f) < nu * 0.26f && Mathf.Abs(j + 0.5f - nv / 2f) < nv * 0.33f; s.Quad(mid ? mWVoid : soil, new[] { pts[i, j], pts[i + 1, j], pts[i + 1, j + 1], pts[i, j + 1] }, new[] { Nor(i, j), Nor(i + 1, j), Nor(i + 1, j + 1), Nor(i, j + 1) }, new[] { U(pts[i, j]), U(pts[i + 1, j]), U(pts[i + 1, j + 1]), U(pts[i, j + 1]) }); } s.Emit("West_Grave", null, 0); WStain(11, o + q * WV(-0.1f, 0.2f, 0.2f), Vector3.down, yaw + 90, 1.5f, 0.75f, open ? 0.3f : 0.9f, 0.5f);
            if (open) { for (var i = 0; i < 46; i++) { var e = Rnd(r, 0.04f, 0.16f); Part(soil, o + q * WV(-0.75f - Mathf.Abs(Rnd(r, -0.5f, 0.5f)), e * 0.3f, Rnd(r, -0.8f, 0.8f)), WV(e, e * 0.7f, e), Quaternion.Euler(Rnd(r, 0, 90), Rnd(r, 0, 360), 0)); } return; }
            var lean = q * Quaternion.Euler(Rnd(r, -7, 9), Rnd(r, -8, 8), Rnd(r, -9, 9)); var foot = o + q * WV(0, 0, l / 2 + 0.04f); Part(mWoodRed, foot + lean * WV(0, 0.4f, 0), WV(0.045f, 0.9f, 0.045f), lean); Part(mWoodRed, foot + lean * WV(0, 0.6f, 0.03f), WV(0.44f, 0.04f, 0.04f), lean * Quaternion.Euler(0, 0, Rnd(r, -6, 6))); if (seed % 3 != 0) { Part(k.Surface("LinenWhite"), foot + lean * WV(0.02f, 0.6f, 0.012f), WV(0.09f, 0.07f, 0.09f), lean); Part(k.Surface("LinenWhite"), foot + lean * WV(0.05f, 0.47f, -0.03f), WV(0.07f, 0.24f, 0.008f), lean * Quaternion.Euler(5, 10, 9)); }
        }
        /// <summary>Another material on everything of a prop but its gold and brass.</summary>
        static void WWear(GameObject g, Material m) { if (!g) return; foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, o => o && (o.name.Contains("Gold") && !o.name.Contains("Silk") && !o.name.Contains("Velvet") || o.name.Contains("Brass")) ? o : m); }
        /// <summary>The oval carpet, dirty, one edge folded over. It lies like P_CarpetOval: eagle upright for whoever comes from the north.</summary>
        static void WCarpet(Vector3 c)
        {
            var from = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/M_CarpetOvalPic.mat"); var m = PropBuilder.Load(Dir("Materials"), "M_H_CarpetWorn"); m.shader = from.shader; m.CopyPropertiesFromMaterial(from); m.SetColor("_BaseColor", new Color(0.56f, 0.50f, 0.42f)); EditorUtility.SetDirty(m); k.SetPhysics(m, SurfaceType.Wood); var back = k.Surface("LinenGrey");
            const float rx = 3.2f, rz = 2.6f, cutAt = 2.35f; var o = new Vector3(-0.72f, 0, 0.69f).normalized; var main = new System.Collections.Generic.List<Vector3>(); var flap = new System.Collections.Generic.List<Vector3>(); const int n = 120; Vector3 E1(int i) { var a = i * Mathf.PI * 2 / n; return WV(rx * Mathf.Cos(a), 0, rz * Mathf.Sin(a)); }
            for (var i = 0; i < n; i++) { Vector3 p = E1(i), q = E1(i + 1); float dp = Vector3.Dot(p, o) - cutAt, dq = Vector3.Dot(q, o) - cutAt; if (dp <= 0) main.Add(p); else flap.Add(p); if (dp <= 0 != dq <= 0) { var x = Vector3.Lerp(p, q, dp / (dp - dq)); main.Add(x); flap.Add(x); } }
            var s = new Shape(); void Poly(Material mat, System.Collections.Generic.List<Vector3> l, System.Func<Vector3, Vector3> put) { var mid = Vector3.zero; foreach (var v in l) mid += v; mid /= l.Count; l.Sort((a, b) => Mathf.Atan2(a.z - mid.z, a.x - mid.x).CompareTo(Mathf.Atan2(b.z - mid.z, b.x - mid.x))); s.Quad(mat, l.ConvertAll(v => c + put(v)).ToArray(), l.ConvertAll(_ => Vector3.up).ToArray(), l.ConvertAll(v => new Vector2(0.5f - v.x / (2 * rx), 0.5f - v.z / (2 * rz))).ToArray()); }
            Poly(m, main, v => v + Vector3.up * 0.008f); Poly(back, flap, v => { var d = Vector3.Dot(v, o) - cutAt; return v - o * (2 * d) + Vector3.up * (0.035f - 0.02f * Mathf.Clamp01(d / 0.4f)); }); s.Emit("West_Carpet", null, 0.8f); var side = Vector3.Cross(o, Vector3.up); var w = 0f; foreach (var v in flap) w = Mathf.Max(w, Mathf.Abs(Vector3.Dot(v, side))); k.Pipe("West_Carpet_Fold", 0.018f, back, false, c + o * cutAt + side * (w * 0.93f) + Vector3.up * 0.02f, c + o * cutAt - side * (w * 0.85f) + Vector3.up * 0.02f);
        }
        /// <summary>What is left of a glass wall: a steel frame with teeth of glass. at = one end on the floor, along = to the other.</summary>
        static void WGlassWall(Vector3 at, Vector3 along, Vector3 up, float w, float h, int seed)
        {
            var r = new Random(seed); var clear = Ready("Crystal", SurfaceType.Glass); var glass = PropBuilder.Load(Dir("Materials"), "M_H_GlassStanding"); glass.shader = clear.shader; glass.CopyPropertiesFromMaterial(clear); glass.SetColor("_BaseColor", new Color(0.42f, 0.50f, 0.54f, 0.17f)); EditorUtility.SetDirty(glass); var n = Vector3.Cross(along, up).normalized; var q = Quaternion.LookRotation(n, up); Vector3 At(float a, float b) => at + along * a + up * b; foreach (var a in new[] { 0f, w / 2, w }) Part(mSteel, At(a, h / 2), WV(0.05f, h, 0.05f), q); foreach (var b in new[] { 0.03f, h }) Part(mSteel, At(w / 2, b), WV(w, 0.05f, 0.045f), q);
            // Large pieces that still stick in the frame: one from below, one in an upper corner, a sliver at the side
            var s = new Shape(); void Piece(params (float a, float b)[] l) { foreach (var d in new[] { 1, -1 }) for (var t = 1; t + 1 < l.Length; t++) s.Tri(glass, At(l[0].a, l[0].b) + n * (0.003f * d), At(l[t].a, l[t].b) + n * (0.003f * d), At(l[t + 1].a, l[t + 1].b) + n * (0.003f * d), n * d); }
            for (var pane = 0; pane < 2; pane++) { float x0 = pane * w / 2 + 0.025f, x1 = x0 + w / 2 - 0.05f, m = x1 - x0; bool turn = r.Next(2) == 0; float X(float t) => turn ? Mathf.Lerp(x1, x0, t) : Mathf.Lerp(x0, x1, t); Piece((X(0), 0.05f), (X(0.93f), 0.05f), (X(0.71f), 0.2f + Rnd(r, 0, 0.15f)), (X(0.38f), 0.34f + Rnd(r, 0, 0.2f)), (X(0.17f), 0.95f + Rnd(r, 0, 0.5f)), (X(0), 1.2f + Rnd(r, 0, 0.5f))); Piece((X(1), h - 0.03f), (X(0.36f + Rnd(r, -0.1f, 0.1f)), h - 0.03f), (X(0.7f), h - 0.42f - Rnd(r, 0, 0.2f)), (X(1), h - 0.8f - Rnd(r, 0, 0.4f))); if (pane == 1) Piece((X(1), 0.5f), (X(0.9f), 0.8f), (X(1), 1.12f)); }
            s.Emit("West_Glass", null, 0);
        }
        static void WCup(float x, float y, float z) => Lathe("Cup", WV(x, y, z), k.Surface("WhitePaint"), null, 10, (0.026f, 0), (0.038f, 0.012f), (0.041f, 0.085f), (0.036f, 0.085f), (0.033f, 0.02f), (0, 0.02f));
        /// <summary>Somebody under a sheet. yaw = where the head lies.</summary>
        static void WShroud(float x, float y, float z, float yaw, int seed)
        {
            var name = seed % 2 == 0 ? "BodySheetA" : "BodySheetB"; if (k.HasProp(name)) { P(name, x, y, z, yaw - 90, 1, false); return; }
            const int nu = 14, nv = 34; const float w = 1.02f, l = 2.06f; var r = new Random(seed); var q = Quaternion.Euler(0, yaw, 0); float turn = Rnd(r, -0.05f, 0.05f), ph = Rnd(r, 0, 6);
            float Bump(float a, float b, float ca, float cb, float ra, float rb, float h) { var d = (a - ca) * (a - ca) / (ra * ra) + (b - cb) * (b - cb) / (rb * rb); return d >= 1 ? 0 : h * Mathf.Sqrt(1 - d); }
            float H(float a, float b) { var h = Mathf.Max(Bump(a, b, turn, 0.8f, 0.13f, 0.17f, 0.2f), Mathf.Max(Bump(a, b, 0, 0.36f, 0.28f, 0.42f, 0.23f), Bump(a, b, 0, -0.08f, 0.22f, 0.34f, 0.19f))); foreach (var t in new[] { -1, 1 }) h = Mathf.Max(h, Mathf.Max(Bump(a, b, t * 0.1f, -0.48f, 0.12f, 0.5f, 0.14f), Bump(a, b, t * 0.12f, -0.9f, 0.08f, 0.1f, 0.21f))); return h; }
            var pts = new Vector3[nu + 1, nv + 1]; for (var i = 0; i <= nu; i++) for (var j = 0; j <= nv; j++)
                {
                    float a = (i / (float)nu - 0.5f) * w, b = (j / (float)nv - 0.5f) * l, h = 0, sum = 0; for (var u = -2; u <= 2; u++) for (var v = -2; v <= 2; v++) { var g = 1f / (1 + u * u + v * v); h += g * H(a + u * 0.045f, b + v * 0.045f); sum += g; } h /= sum; var rim = i == 0 || j == 0 || i == nu || j == nv; h = rim ? 0.003f : h + 0.022f + 0.012f * Mathf.Sin(a * 31 + b * 9 + ph) + 0.008f * Mathf.Sin(b * 23 + a * 13 + ph);
                    pts[i, j] = WV(x, y, z) + q * WV(a + 0.03f * Mathf.Sin(b * 7 + ph), h, b + 0.03f * Mathf.Sin(a * 9 + ph));
                }
            Vector3 Nor(int i, int j) { var n = Vector3.Cross(pts[i, Mathf.Min(j + 1, nv)] - pts[i, Mathf.Max(j - 1, 0)], pts[Mathf.Min(i + 1, nu), j] - pts[Mathf.Max(i - 1, 0), j]).normalized; return n.y < 0 ? -n : n; }
            Vector2 U(int i, int j) => new(i * w / nu, j * l / nv); var s = new Shape(); var m = k.Surface(seed % 2 == 0 ? "LinenWhite" : "LinenGrey"); for (var i = 0; i < nu; i++) for (var j = 0; j < nv; j++) s.Quad(m, new[] { pts[i, j], pts[i + 1, j], pts[i + 1, j + 1], pts[i, j + 1] }, new[] { Nor(i, j), Nor(i + 1, j), Nor(i + 1, j + 1), Nor(i, j + 1) }, new[] { U(i, j), U(i + 1, j), U(i + 1, j + 1), U(i, j + 1) });
            s.Emit("West_Shroud", null, 0); WStain(WsPool, WV(x, y + 0.16f, z) + q * WV(0.04f, 0, Rnd(r, 0.1f, 0.7f)), Vector3.down, Rnd(r, 0, 360), 0.45f, 0.4f, 0.9f, 0.4f);
        }

        // ================================================================ Oval Office
        /// <summary>The emptiest room on purpose: the desk before the moonlit windows, the chair turned away, two sofas, one line of blood.</summary>
        static void WOvalOffice()
        {
            WGroup("West_Oval"); const float f = Low + 0.004f; WCarpet(WV(-45, f, -8.55f));
            // Three tall windows with gold curtains behind the desk, and the fourth to the garden
            // One is torn down over the sill, one hangs by one end of its rail, the rest are rags
            foreach (var d in new[] { 250f, 290f }) { var (q, turn) = WRound(d, 0.2f); D("CurtainTornLow", q.x, q.y, q.z, turn); } { var (p, yaw) = WRound(290, 0.10f); WStretch("CurtainGold", p + Vector3.up * -0.16f, yaw, 0.80f, 0.92f, -7); var (q, turn) = WRound(270, 0.05f); if (WMaybe("CurtainFallen", q.x, q.y, q.z, turn) is { } fell && fell) HWood(fell); /* its gilding stood white in the moonlight */ else WLay("CurtainGold", q.x + 0.5f, f, q.z + 0.75f, new Vector3(90, 8, 0), 0.5f); }
            { var (p, yaw) = WRound(0, 0.18f); WStretch("CurtainGold", p, yaw, 1, 0.92f); }
            P("BannerStand", -45.94f, f, -12.98f, 8, 1, false); WLay("BannerStand", -43.0f, f, -11.3f, new Vector3(0, 58, 87)); if (!D("ChairTurns", -44.92f, f, -12.6f, 172)) P("ChairExecutive", -44.92f, f, -12.6f, 172, 1, false);
            // Two sofas faced each other over the eagle: one was thrown on its back against the west door, one is slashed
            WLay("SofaCream", -47.45f, f, -7.7f, new Vector3(-90, E - 16, 0), 1, true); if (k.HasProp("SofaTorn")) P("SofaTorn", -43.1f, f, -8.35f, W - 9); else P("SofaCream", -43.1f, f, -8.35f, W - 9);
            WOnRound("FireplaceGreen", 90, 0.12f); WTilted("PaintingBurning", 90, 2.35f, -7); { var (p, yaw) = WRound(90, 0.36f, 1.35f); P("CandelabraTable", p.x - 0.72f, p.y, p.z, yaw, 1, false); P("HorseRearing", p.x + 0.7f, p.y, p.z, yaw - 24, 1, false); }
            // Along the wall: what nobody wanted
            WOnRound("Bookshelf", 151, 0.36f); WOnRound("Commode", 207, 0.32f); WTilted(k.HasProp("PaintingSlashed1") ? "PaintingSlashed1" : "PaintingJudge", 207, 2.2f, 5);
            WOnRound("ConsoleCarved", 28, 0.36f); WLay("MirrorTall", -41.35f, f, -6.35f, new Vector3(-66, 242, 0)); { var (p, yaw) = WRound(28, 0.36f, 0.92f); P("BustHorse", p.x + 0.16f, p.y, p.z - 0.42f, yaw + 20, 0.9f, false); }
            WOnRound("Pedestal", 224, 0.36f); WOnRound("BustMarble", 224, 0.36f, 1.12f, 0, false);
            { var (p, _) = WRound(309, 0.55f); WLay("Pedestal", p.x, f, p.z, new Vector3(0, 28, 90)); WLay(k.HasProp("BustHeadless") ? "BustHeadless" : "BustMarble", p.x + 0.35f, f, p.z + 0.75f, new Vector3(72, 140, 20)); }
            // The green lamp on the desk, the only light the power brings back (its lamp is whshell's)
            { var at = WV(-44.35f, Low + 0.78f, -11.5f); var green = Ready("EnamelGreen", SurfaceType.Metal); Lathe("Desk_Lamp", at, mBrass, null, 16, (0.085f, 0), (0.085f, 0.012f), (0.02f, 0.025f), (0.011f, 0.05f), (0.011f, 0.34f), (0, 0.35f)); k.Pipes("Desk_Lamp_Shade", 0.043f, green, false, 14, new[] { new[] { at + WV(-0.115f, 0.365f, 0), at + WV(0.115f, 0.365f, 0) } }); foreach (var e in new[] { -1, 1 }) Part(mBrass, at + WV(e * 0.118f, 0.365f, 0), WV(0.008f, 0.03f, 0.03f)); Unit("Desk_Lamp", at + WV(0, 0.33f, 0.1f), true, _ => { Part(mGlowOffice, at + WV(0, 0.327f, 0), WV(0.2f, 0.016f, 0.05f)); Flush("Desk_Lamp_Glow", false, 0.002f); }); k.Under(_west); }
            WHoles(WV(-50.3f, Low + 1.7f, -7.95f), Vector3.left, 0.5f, 1.4f, 3, WHit.Plaster, 5);
            // Books in one corner, a few sheets, and the line from the desk to the west door
            P("BookSpill", -48.95f, f, -7.0f, 40, 0.6f, false); P("BookSpill", -49.1f, f, -6.75f, 170, 0.45f, false); foreach (var (x, z, a) in new[] { (-48.95f, -10.6f, 34f), (-48.6f, -11.35f, 80f) }) { var q = Quaternion.Euler(4, a, 0); Part(mWoodRed, WV(x, f + 0.03f, z), WV(0.42f, 0.012f, 0.36f), q); foreach (var e in new[] { -1, 1 }) { Part(mWoodRed, WV(x, f + 0.075f, z) + q * WV(e * 0.21f, 0, 0), WV(0.012f, 0.11f, 0.36f), q); Part(mWoodRed, WV(x, f + 0.075f, z) + q * WV(0, 0, e * 0.18f), WV(0.42f, 0.11f, 0.012f), q); } } WPapers(-44.6f, f, -10.4f, 1.5f, 0.8f, 16, 11); foreach (var (x, z, a) in new[] { (-46.6f, -11.0f, 296f), (-48.2f, -10.3f, 292f), (-49.7f, -9.5f, 300f) }) WDrag(x, f, z, a, 0.45f, 2.0f, 0.85f);
            Flush("West_Oval_Small", false, 0);
        }

        // ================================================================ Press Room
        static void WPressRoom()
        {
            WGroup("West_Press"); const float f = Low, st = Low + 0.14f; Block("Press_Stage", -49.84f, -47.85f, Low, st, 2.3f, 6.2f, mSituation, 0.02f); Part(mWoodRed, -47.85f, -47.815f, Low + 0.002f, st + 0.006f, 2.3f, 6.2f);
            // The wall behind the lectern
            Part(mSituation, -49.845f, -49.79f, Low + 0.75f, Low + 3.0f, 2.95f, 5.55f); foreach (var z in new[] { 2.95f, 5.55f }) Part(mWoodRed, -49.845f, -49.74f, st, Low + 3.1f, z - 0.06f, z + 0.06f); Part(mWoodRed, -49.845f, -49.74f, Low + 3.0f, Low + 3.1f, 2.89f, 5.61f); Part(mWoodRed, -49.845f, -49.74f, st, Low + 0.75f, 3.01f, 5.49f); WSeal(WV(-49.782f, Low + 1.95f, 4.25f), Vector3.right, 0.62f);
            P("Lectern", -48.75f, st, 4.25f, E - 9); P("BannerStand", -49.35f, st, 2.68f, E, 1, false); WLay("BannerStand", -48.7f, st, 5.75f, new Vector3(0, 8, -87));
            // Rows of seats, left at a run
            var r = new Random(41); for (var row = 0; row < 3; row++) for (var i = 0; i < 5; i++) { float x = -46.55f + row * 1.02f, z = 2.98f + i * 0.565f; if ((row, i) is (0, 3) or (1, 0) or (2, 4) or (2, 1)) continue; if ((row * 5 + i) % 2 == 1) WLay("ChairPress", x + 0.42f + Rnd(r, 0, 0.25f), f, z, new Vector3(-90, W + Rnd(r, -22, 22), 0)); else P("ChairPress", x + Rnd(r, -0.04f, 0.04f), f, z, W + Rnd(r, -9, 9) + ((row, i) is (0, 4) ? 24 : 0)); }
            WLay("ChairPress", -47.2f, f, 5.95f, new Vector3(-90, 70, 0)); WLay("ChairPress", -45.4f, f, 2.35f, new Vector3(4, 200, 90)); WLay("ChairPress", -43.55f, f, 4.35f, new Vector3(88, 250, 0)); WLay("ChairPress", -44.1f, f, 6.35f, new Vector3(0, 130, 90));
            // Cameras, lamps, cables
            P("TvCamera", -43.05f, f, 3.15f, W + 14); P("TvCamera", -46.6f, f, 6.55f, 232, 1, false); P("TvCamera", -42.9f, f, 5.95f, 256); P("StudioLight", -47.15f, f, 1.95f, 326); WLay("StudioLight", -47.9f, f, 7.0f, new Vector3(86, 115, 0)); WLay("StudioLight", -43.9f, f, 7.05f, new Vector3(-87, 205, 0));
            WCable("Press_Cable", f, (-43, 3.3f), (-43.3f, 2.6f), (-44.2f, 2.2f), (-46.1f, 2.3f), (-47.1f, 1.8f), (-47.5f, 2.2f), (-47.72f, 2.24f), (-49.8f, 2.22f)); WCable("Press_Cable", f, (-46.3f, 7.05f), (-45.2f, 7.4f), (-44.3f, 6.9f), (-43.4f, 7.1f), (-42.5f, 6.4f), (-41.6f, 6.7f), (-40.25f, 6.6f)); WCable("Press_Cable", f, (-46.4f, 7.2f), (-47f, 6.6f), (-47.75f, 6.5f), (-48.6f, 6.33f), (-49.8f, 6.3f)); WCable("Press_Cable", f, (-43.95f, 7.1f), (-43.2f, 6.2f), (-42.1f, 5.9f), (-41.2f, 6.35f), (-40.25f, 6.5f));
            WLay("Microphone", -47.6f, f, 3.4f, new Vector3(90, 40, 0)); WLay("Microphone", -47.5f, f, 5.1f, new Vector3(88, 210, 0)); WLay("Microphone", -45f, f, 6.3f, new Vector3(90, 300, 0));
            // The desk where the broadcast was watched
            P("OfficeDesk", -45.95f, f, 8.3f, S); WLive("MonitorNoise", -46.4f, f + 0.79f, 8.4f, S + 10, false); WLive("MonitorOn", -45.65f, f + 0.79f, 8.4f, S - 8, false); P("DeskSet", -46, f + 0.79f, 8.05f, S, 1, false); WLay("ChairOffice", -45.2f, f, 7.4f, new Vector3(-84, 20, 0));
            foreach (var x in new[] { -48.4f, -41.2f }) P("Blinds", x, Low + 3.03f, 8.755f, S, 1, false); WLay("Blinds", -44.6f, f, 7.85f, new Vector3(84, 200, 0));
            for (var i = 0; i < 2; i++) k.Prop($"NewspaperFramed{i + 1}", WV(-46.75f + i * 0.7f, Low + 1.8f, 0.155f), Quaternion.Euler(0, N, i * -11), 1, false); WPic("PaintingHarbour", -40.205f, Low + 2.0f, 7.2f, W); P("SignSituation", -49.845f, Low + 1.75f, 6.72f, E, 1, false);
            // What happened here was quick
            WStain(WsHand, WV(-49.85f, Low + 1.25f, 6.68f), Vector3.left, -14, 0.24f, 0.24f); WStain(WsSmear, WV(-49.0f, st, 4.95f), Vector3.down, 60, 0.7f, 1.3f, 0.8f); WFloor(WsPool, -44.05f, f, 5.6f, 80, 1, 0.9f, 0.85f); WStain(WsSpray, WV(-49.79f, Low + 1.5f, 3.45f), Vector3.left, 10, 1, 1, 0.9f); WHoles(WV(-49.79f, Low + 1.7f, 4.6f), Vector3.left, 1.8f, 1.5f, 6, WHit.Wood, 21); WHoles(WV(-46.6f, Low + 2.1f, 0.15f), Vector3.back, 1.8f, 1, 5, WHit.Plaster, 22);
            WPapers(-46.3f, f, 4.2f, 2.0f, 2.2f, 36, 24); WPapers(-42f, f, 5f, 1.2f, 1.6f, 14, 25); WPapers(-49, st, 3.6f, 0.6f, 0.8f, 10, 26); WShells(-42.3f, f, 1.0f, 0.6f, 18, 27); Flush("West_Press_Small", false, 0);
        }
        /// <summary>Paintings come later than this file.</summary>
        static void WPic(string n, float x, float y, float z, float yaw) => WMaybe(n, x, y, z, yaw);

        // ================================================================ corridor
        static void WCorridor()
        {
            WGroup("West_Corridor"); const float f = Low;
            // A barricade against the garden. It leaves a way on one side; the second was never finished
            WLay("OfficeDesk", -44.3f, f, -1.01f, new Vector3(90, 32, 0), 1, true); P("FilingCabinet", -44.95f, f, -0.55f, 192); WLay("ChairOffice", -43.85f, f, -0.5f, new Vector3(176, 40, 0)); WLay("ChairOffice", -45.6f, f, -0.75f, new Vector3(-86, 100, 0));
            WLay("FilingCabinet", -47.0f, f, -3.42f, new Vector3(90, 82, 0), 1, true); P("CardboardBox", -47.0f, f + 0.375f, -3.45f, 24, 1, false); WLay("ChairLeather", -46.1f, f, -3.35f, new Vector3(-90, 210, 0));
            WMaybe("GuardSpill", -47.95f, f, -2.7f, 200); WMaybe("GuardSpill", -45.5f, f, -1.35f, 70); WLay("ShieldGuard", -46.75f, f, -2.98f, new Vector3(-22, 4, 0)); WLay("HelmetGuard", -48.2f, f, -3.3f, new Vector3(164, 10, 0)); WLay("VestGuard", -45.75f, f, -2.0f, new Vector3(0, 130, 0)); WShells(-47.8f, f, -2.6f, 0.8f, 44, 31); WShells(-45.5f, f, -1.1f, 0.7f, 32, 32);
            WHoles(WV(-43.9f, Low + 0.55f, -0.95f), Vector3.left, 1.6f, 0.6f, 6, WHit.Wood, 33); WHoles(WV(-45.2f, Low + 1.7f, -3.8f), Vector3.back, 2.6f, 1.4f, 7, WHit.Plaster, 35); WHoles(WV(-46f, Low + 1.8f, -0.15f), Vector3.forward, 1.8f, 1.2f, 6, WHit.Plaster, 36);
            WDrag(-49.3f, f, -2.7f, 92, 0.9f, 2.1f, 0.85f); WFloor(WsPool, -47.75f, f, -2.35f, 200, 1.1f, 1, 0.9f); WStain(WsHand, WV(-49.5f, Low + 1.05f, -3.8f), Vector3.back, 20, 0.24f, 0.24f); WStain(WsSmear, WV(-49.9f, Low + 0.75f, -3.8f), Vector3.back, 10, 0.4f, 0.7f); WFloor(WsPrints, -50.6f, f, -2.4f, 100, 1.3f, 1.3f, 0.6f);
            // The copying machine and what it printed until it had no more paper
            P("ConsoleCarved", -51.36f, f, -5.4f, W); WPrinter(-51.38f, f + 0.92f, -5.15f, W); P("MonitorOff", -51.36f, f + 0.92f, -5.75f, W + 10, 1, false); WPapers(-52f, f, -5.3f, 0.6f, 1.1f, 28, 37); P("FilingCabinet", -51.42f, f, -12.25f, W); P("FilingCabinet", -51.42f, f, -11.82f, W - 6); P("CoatStand", -53.5f, f, -12.4f, 30, 1, false); P("TrashCan", -53.6f, f, -3.95f, 0, 1, false);
            P("Blinds", -52.4f, Low + 3.03f, -12.755f, N, 1, false); WMaybe(k.HasProp("PaintingSlashed2") ? "PaintingSlashed2" : "PaintingCaptain", -46.35f, Low + 1.95f, -0.155f, S); k.Prop("PaintingWinter", WV(-49.35f, Low + 1.9f, -3.79f), Quaternion.Euler(0, N, 14), 1, false);
            // One is gone and left its pale square; it lies below, torn out of its frame
            Part(Tint("Pale", "WhitePaint", new Color(0.36f, 0.36f, 0.33f), SurfaceType.Plaster), WV(-47.7f, Low + 1.95f, -3.7985f), WV(0.86f, 1.06f, 0.003f)); if (!WMaybe("PaintingFallen", -48.2f, f, -3.45f, N)) WLay("PaintingEnvoy", -48.2f, f, -3.5f, new Vector3(-72, N, 0), 0.8f);
            P("SignPressRoom", -48.2f, Low + 2.86f, -0.155f, S, 1, false); P("SignOvalOffice", -42.3f, Low + 2.96f, -3.795f, N, 1, false); P("SignCabinetRoom", -53.845f, Low + 2.86f, -9, E, 1, false); P("FireExtinguisher", -50.2f, f, -3.6f, 0, 1, false);
            // Tiles that came down
            var r = new Random(38); foreach (var (x, z, a) in new[] { (-49.6f, -0.9f, 12f), (-48.9f, -1.5f, 70f), (-43.2f, -2.9f, 31f), (-52.6f, -2.9f, 5f) }) Part(mCeilingLow, WV(x, f + 0.012f + Rnd(r, 0, 0.004f), z), WV(0.56f, 0.018f, 0.56f), Quaternion.Euler(0, a, 0)); WPapers(-47f, f, -2f, 6.4f, 1.5f, 126, 39); WPaperDrift(WV(-50.7f, f, -0.16f), WV(-49.4f, f, -0.16f), Vector3.back, 0.6f, 0.42f, 301); WPaperDrift(WV(-47.05f, f, -0.16f), WV(-45.2f, f, -0.16f), Vector3.back, 0.75f, 0.5f, 302); WPaperDrift(WV(-50.7f, f, -3.79f), WV(-47.4f, f, -3.79f), Vector3.forward, 0.8f, 0.5f, 303); WPaperDrift(WV(-46.4f, f, -3.79f), WV(-43.9f, f, -3.79f), Vector3.forward, 0.65f, 0.42f, 304); WPaperDrift(WV(-51.03f, f, -10.9f), WV(-51.03f, f, -10.25f), Vector3.left, 0.5f, 0.3f, 305); WPaperDrift(WV(-53.84f, f, -8.0f), WV(-53.84f, f, -6.4f), Vector3.right, 0.5f, 0.34f, 306); WPaperDrift(WV(-51.03f, f, -6.9f), WV(-51.03f, f, -4.2f), Vector3.left, 0.6f, 0.4f, 307); Flush("West_Corridor_Small", false, 0);
        }

        // ================================================================ Cabinet Room
        /// <summary>The great table on its long side against the door, shot through; behind it chairs, coats, empty magazines, and nobody.</summary>
        static void WCabinetRoom()
        {
            WGroup("West_Cabinet"); const float f = Low; WLay("TableCabinet", -56.75f, f, -8.5f, new Vector3(90, 90, 0), 1, true); var into = Vector3.left; WHoles(WV(-56.35f, Low + 0.95f, -8.6f), into, 4.4f, 1.2f, 16, WHit.Wood, 50);
            // They were pulled behind it, for want of anything better
            foreach (var (x, z, a) in new[] { (-57.7f, -10.4f, 20f), (-57.9f, -9.3f, 160f), (-57.75f, -7.2f, 300f), (-58.6f, -6.6f, 45f) }) WLay("ChairLeather", x, f, z, new Vector3(a < 100 ? -90 : 88, a, 0)); foreach (var (x, z, a) in new[] { (-58.9f, -10.9f, 70f), (-59.9f, -6.1f, 130f), (-60.6f, -9.0f, 95f) }) P("ChairLeather", x, f, z, a, 1, false); WLay("ChairExecutive", -55.2f, f, -6.7f, new Vector3(-86, 40, 0));
            WMaybe("CoatHeap", -58.35f, f, -8.3f, 30); WMaybe("CoatHeapA", -58.35f, f, -8.3f, 30); WLay("CoatStand", -59.4f, f, -9.9f, new Vector3(0, 70, 88)); WLay("ShieldGuard", -57.15f, f, -6.25f, new Vector3(-14, 92, 0)); WLay("ShieldGuard", -58.8f, f, -7.6f, new Vector3(-88, 35, 0)); WLay("HelmetGuard", -57.75f, f, -8.55f, new Vector3(160, 70, 0)); WLay("HelmetGuard", -57.6f, f, -10.95f, new Vector3(8, 200, 0)); WMaybe("VestGuard", -58.2f, f, -9.8f, 60); WMaybe("GuardSpill", -57.75f, f, -8.05f, 0); WMaybe("GuardSpill", -57.9f, f, -9.9f, 130);
            // One man knelt here until he had nothing left
            WShells(-57.65f, f, -7.75f, 0.42f, 150, 61); WShells(-57.8f, f, -8.8f, 1.3f, 60, 62); P("FirstAidTin", -58.5f, f, -10.2f, 214, 0.8f, false);
            // Broken blinds make stripes of the moon
            P("Blinds", -55.2f, Low + 3.03f, -12.755f, N, 1, false); P("Blinds", -61.755f, Low + 3.03f, -11, E, 1, false); foreach (var (at, yaw, roll) in new[] { (WV(-57.75f, Low + 3.0f, -12.68f), N, 17f), (WV(-61.68f, Low + 3.0f, -7.85f), E, -21f) }) k.Prop("Blinds", at, Quaternion.Euler(0, yaw, roll), 1, false);
            P("Bookshelf", -55.55f, f, -4.56f, S); P("BookRow", -55.7f, f + 1.02f, -4.5f, S, 1, false); P("BookSpill", -55.6f, f, -5.35f, 20, 0.35f, false); P("ConsoleCarved", -60.55f, f, -4.56f, S); P("BustMarble", -60.55f, f + 0.92f, -4.56f, S + 12, 0.85f, false); k.Prop("PaintingRiver", WV(-54.155f, Low + 2.55f, -6.6f), Quaternion.Euler(0, W, -6), 1, false); WPic("PaintingSenator", -60.55f, Low + 2.35f, -4.255f, S); P("BannerStand", -61.3f, f, -4.75f, 135, 1, false);
            WHoles(WV(-54.15f, Low + 1.6f, -7.2f), Vector3.right, 1.2f, 1.6f, 7, WHit.Plaster, 63); WHoles(WV(-61.8f, Low + 1.9f, -9.3f), Vector3.left, 1.5f, 1.8f, 7, WHit.Plaster, 64); WFloor(WsPool, -57.9f, f, -8.4f, 77, 1.2f, 1.1f, 0.9f); WDrag(-58.4f, f, -6.9f, 160, 0.9f, 2.1f, 0.85f); WDrag(-58.1f, f, -5.0f, 178, 0.9f, 2.1f, 0.8f); WFloor(WsPrints, -59.6f, f, -11f, 25, 1.4f, 1.4f, 0.6f); WPapers(-59.4f, f, -8.6f, 1.6f, 2.6f, 21, 55); Flush("West_Cabinet_Small", false, 0);
        }

        // ================================================================ Roosevelt Room
        /// <summary>White and still: snow falls through the roof on a table set for a meeting. The hole (-59.6..-56.8, 4.6..6.8) and its heap are whshell's.</summary>
        static void WRoosevelt()
        {
            WGroup("West_Roosevelt"); const float f = Low, t = Low + 0.76f, cx = -57.9f, cz = 1.2f; P("TableCabinet", cx, f, cz, E); var r = new Random(71); for (var i = 0; i < 5; i++) foreach (var e in new[] { -1, 1 }) { var z = cz - 1.9f + i * 0.95f; P("ChairLeather", cx + e * (1.02f + Rnd(r, 0, 0.06f)), f, z, (e < 0 ? E : W) + Rnd(r, -4, 4), 1, false); Part(mWPaper, WV(cx + e * 0.5f, t + 0.003f, z), WV(0.297f, 0.004f, 0.21f), Quaternion.Euler(0, Rnd(r, -5, 5), 0)); if ((i + e) % 2 != 0) WCup(cx + e * 0.42f, t, z + 0.24f); } foreach (var o in P("CandelabraTable", cx, t, cz - 1.1f, 12, 1, false).GetComponentsInChildren<MeshRenderer>()) o.sharedMaterials = Array.ConvertAll(o.sharedMaterials, m => m && m.name.Contains("Gold") ? k.Surface("Bronze") : m); P("VaseBrass", cx, t, cz + 0.4f, 0, 0.6f, false);
            var dirty = Tint("SnowDirty", "Snow", new Color(0.44f, 0.45f, 0.48f), SurfaceType.Dirt);
            // Snow on the end of the table that lies under the sky, a branch through the hole
            WStain(11, WV(cx, t, cz + 1.3f), Vector3.down, 180, 1.6f, 2.6f, 0.95f); WStain(11, WV(cx + 0.1f, t, cz + 1.0f), Vector3.down, 180, 1.5f, 3.2f, 0.6f); WWear(P("SnowDriftA", cx + 0.05f, t - 0.03f, cz + 1.85f, 84, 0.42f, false), dirty); foreach (var (a, d, sc, n) in new[] { (20f, 0.4f, 0.72f, "SnowFloorB"), (110f, 0.5f, 0.95f, "SnowFloorA"), (200f, 0.3f, 0.75f, "SnowFloorB"), (290f, 0.5f, 0.95f, "SnowFloorA") }) { var o = Quaternion.Euler(0, a, 0) * Vector3.forward; WWear(WMaybe(n, -58.2f + o.x * d, f, 5.7f + o.z * d, a, sc), dirty); WFloor(11, -58.2f + o.x * 1.7f, f, 5.7f + o.z * 1.7f, a, 3.2f, 3.0f, 0.75f); WFloor(9, -58.2f + o.x * 1.5f, f + 0.02f, 5.7f + o.z * 1.5f, a + 40, 1.8f, 1.8f, 0.5f); } var chips = new Random(74); for (var i = 0; i < 70; i++) { float a = Rnd(chips, 0, 6.28f), q = Rnd(chips, 0.9f, 2.7f); Part(i % 4 == 0 ? mCeilingLow : mBoards, WV(-58.2f + Mathf.Cos(a) * q, f + Mathf.Lerp(0.2f, 0.02f, (q - 0.9f) / 1.2f), 5.7f + Mathf.Sin(a) * q), i % 4 == 0 ? WV(Rnd(chips, 0.05f, 0.16f), 0.02f, Rnd(chips, 0.05f, 0.14f)) : WV(0.025f, 0.012f, Rnd(chips, 0.15f, 0.7f)), Quaternion.Euler(Rnd(chips, -12, 12), Rnd(chips, 0, 360), Rnd(chips, -12, 12))); }
            k.Prop("DeadTreeC", WV(-58.6f, 3.75f, 6.95f), Quaternion.Euler(126, 178, 14), 0.62f, false); foreach (var (x, z, a) in new[] { (cx - 1.05f, cz + 1.9f, 20f), (cx + 1.05f, cz + 1.9f, 200f), (cx + 1.05f, cz + 0.95f, 80f) }) WWear(P("SnowDriftA", x, f + 0.46f, z, a, 0.17f, false), dirty);
            // One trail to the heap; none comes back
            foreach (var (x, z, a) in new[] { (-55.0f, -1.9f, 330f), (-55.5f, -0.7f, 345f), (-55.75f, 0.7f, 352f), (-56.0f, 2.1f, 345f), (-56.5f, 3.4f, 330f) }) WFloor(WsPrints, x, f, z, a, 1.3f, 1.4f, 0.85f);
            P("SofaLeather", -54.62f, f, 5.4f, W); P("Bookshelf", -61.49f, f, 0.35f, E); P("BookRow", -61.45f, f + 1.02f, 0.2f, E, 1, false); P("ConsoleCarved", -61.48f, f, 4.6f, E); P("BustHorse", -61.48f, f + 0.92f, 4.6f, E + 15, 1, false); k.Prop("PaintingFalls", WV(-61.79f, Low + 2.25f, 4.6f), Quaternion.Euler(0, E, -9), 1, false); WPic("PaintingWinter", -54.155f, Low + 2.2f, 5.4f, W); WMaybe("PaintingSlashed3", -54.155f, Low + 2.0f, 1.4f, W); WPic("PaintingDoctor", -60.4f, Low + 2.1f, -3.945f, N); P("CabinetGlass", -55.4f, f, -3.58f, N); P("ArmchairRed", -61.1f, f, -3.2f, 45);
            D("CurtainTornLow", -61.7f, f, -1.6f, E); D("CurtainTornLow", -61.7f, f, 6.6f, E); D("CurtainTornLow", -61.62f, f, 2.6f, E); D("CurtainTornLow", -59.8f, f, 8.7f, S); Flush("West_Roosevelt_Small", false, 0);
        }

        // ================================================================ colonnade and Rose Garden
        static void WGarden()
        {
            WGroup("West_Rose"); const float f = Low; const float w = 90;
            // Three rows of three. The last one is open, and empty; another has fallen in
            for (var i = 0; i < 3; i++) for (var j = 0; j < 3; j++) WGrave(-29.0f + j * 1.28f, -0.45f - i * 2.5f, (i * 3 + j) * 47 % 11 - 5, 401 + i * 3 + j, i == 2 && j == 2, i == 0 && j == 1); WLay("Bucket", -25.4f, f, -6.2f, new Vector3(0, 30, 86));
            // Black roses with ice, between the graves and along the walls
            var r = new Random(73); void Roses(float x0, float z0, float x1, float z1, int n) { for (var i = 0; i < n; i++) { var t = (i + 0.5f) / n; WMaybe("RoseBush", Mathf.Lerp(x0, x1, t) + Rnd(r, -0.12f, 0.12f), f, Mathf.Lerp(z0, z1, t) + Rnd(r, -0.1f, 0.1f), Rnd(r, 0, 360), Rnd(r, 0.8f, 1.2f)); } } Block("Bed", -38.7f, -34.7f, Low - 0.05f, Low + 0.1f, 1.5f, 2.5f, Own("FrozenSoil", SurfaceType.Dirt), 0.03f); Roses(-38.5f, 1.85f, -34.9f, 1.85f, 5); Roses(-38.3f, 2.3f, -35.1f, 2.3f, 4); Roses(-24.5f, -8.4f, -24.5f, -3.6f, 6); Roses(-30.6f, 2.5f, -28.4f, 2.5f, 3); Roses(-39.5f, -6.6f, -39.35f, -3.4f, 4); Roses(-34.6f, -10.55f, -29.4f, -10.55f, 5);
            // Behind the eagle, so that it stands against dark green
            foreach (var x in new[] { -33.06f, -30.94f }) P("HedgeStraight", x, f, -10.33f, 0); /* against the tall one: in the strip behind them nobody got at one */ foreach (var (x, z) in new[] { (-34.75f, -10.25f), (-29.25f, -10.25f), (-38.9f, -7.3f) }) P("HedgeBall", x, f, z, x * 50, 0.92f); P("DeadTreeC", -24.95f, f - 0.05f, -10.25f, 40, 0.85f); P("DeadTreeC", -38.7f, f - 0.05f, -10.25f, 200, 0.75f);
            P("StatueTorso", -24.85f, f, -0.95f, W); WLay("BenchGarden", -36.9f, f, -8.6f, new Vector3(-88, 215, 0)); P("BenchGarden", -39.35f, f, 0.35f, E); WLive("GardenLamp", -37.75f, f, -6.7f, 90); P("GardenLamp", -26.35f, f, -2.3f, 0);
            foreach (var (n, x, z, a, sc) in new[] { ("SnowDriftB", -32f, -10.75f, 0f, 1f), ("SnowDriftA", -39.1f, -8.5f, 80f, 0.9f), ("SnowDriftA", -25.2f, -9.4f, 95f, 0.9f), ("SnowDriftB", -26.6f, 2.75f, 4f, 0.8f), ("SnowDriftA", -33.0f, 3.05f, 182f, 0.9f), ("SnowDriftWall", -39.65f, -0.95f, 90f, 0.7f) }) P(n, x, f - 0.03f, z, a, sc, false);
            // Trodden brown ways: door, eagle, graves
            foreach (var (x, z, a, d) in new[] { (-38.2f, -2f, 90f, 2.6f), (-36f, -2.3f, 96f, 2.6f), (-33.8f, -3.2f, 120f, 2.6f), (-32f, -4.9f, 170f, 2.4f), (-34.6f, -0.6f, 20f, 2.4f), (-29.6f, -1.6f, 70f, 2.6f), (-27.6f, -3.9f, 150f, 2.6f), (-27.2f, -6.2f, 176f, 2.6f), (-32f, 0.9f, 0f, 2.4f) }) WFloor(9, x, f, z, a, d, d, 0.55f); foreach (var (x, z, a) in new[] { (-36.6f, -1.9f, 82f), (-33.2f, -4f, 130f), (-29.9f, -1.9f, 250f), (-27.3f, -5.3f, 175f), (-27.1f, -7.3f, 4f) }) WFloor(WsPrints, x, f, z, a, 1.5f, 1.5f, 0.75f);
            // Colonnade: the guests' way to the gala, later a camp
            P("BenchGarden", -29.0f, f + 0.004f, 5.9f, 196); D("BarrelFire", -30.55f, f + 0.004f, 5.5f); P("UrnStone", -28.55f, f + 0.004f, 3.55f, 0); WLay("TopiaryCone", -38.75f, f + 0.004f, 5.6f, new Vector3(0, 20, 84), 0.8f); foreach (var x in new[] { -34f, -38f }) { WWear(P("RunnerRed", x, f + 0.006f, 4.75f, 90 + (x > -36 ? 3 : -2), 1, false), k.Surface("CarpetRedFilthy")); WFloor(9, x + 0.6f, f + 0.012f, 4.7f, x * 30, 2.6f, 2.2f, 0.8f); } D("LampSwing", -33.9f, LowCeil, 4.75f);
            // Hands along the wall, one after the other, always the left
            for (var i = 0; i < 12; i++) { var x = -38.7f + i * 0.66f; WStain(i % 5 == 3 ? WsSmear : WsHand, WV(x, Low + 1.32f + 0.06f * Mathf.Sin(i * 2.3f), 6.35f), Vector3.forward, 8 + 9 * Mathf.Sin(i * 1.7f), 0.3f, i % 5 == 3 ? 0.5f : 0.3f); } WScrawl(WsDeadInside, WV(-39.8f, Low + 1.7f, 2.9f), Vector3.left, 4, 1.2f);
            WHoles(WV(-39.8f, Low + 1.7f, -3.6f), Vector3.left, 1.2f, 1.6f, 6, WHit.Plaster, 76); Flush("West_Rose_Small", false, 0);
        }

        // ================================================================ situation room
        /// <summary>Twelve chairs before the wall of screens, six still taken. They did not fight.</summary>
        static void WSituation()
        {
            WGroup("West_Situation"); const float f = Deep, t = Deep + 0.76f, cx = -56.8f, cz = -7f; P("TableSituation", cx, f, cz, 0); var r = new Random(81); var taken = 0;
            // chair i of the near side (-1, back to the map) or the far side (1): both turned to the screens in the north
            for (var i = 0; i < 6; i++) foreach (var e in new[] { -1, 1 })
                {
                    var x = cx - 2.25f + i * 0.9f; var z = cz + e * 1.12f; var yaw = e < 0 ? Rnd(r, -8, 8) : (i < 3 ? 30 : -30) + Rnd(r, -10, 10); if ((i, e) is (4, 1)) { WLay("ChairExecutive", x + 0.3f, f, z + 1.0f, new Vector3(-86, 40, 0)); continue; }
                    P("ChairExecutive", x, f, z, yaw, 1, false); var here = (i, e) is (0, -1) or (1, -1) or (3, -1) or (5, -1) or (1, 1) or (3, 1); if (here) { var n = e > 0 || taken++ % 2 == 0 ? "BodyChairA" : "BodyChairB"; WMaybe(n, x, f, z, yaw); }
                }
            for (var i = 0; i < 6; i++) foreach (var e in new[] { -1, 1 }) { var x = cx - 2.25f + i * 0.9f; if ((i, e) is (4, 1)) { WLay("Microphone", x, t, cz + 0.3f, new Vector3(90, 30, 0)); continue; } WCup(x + 0.27f, t, cz + e * 0.5f); Part(mWPaper, WV(x, t + 0.003f, cz + e * 0.48f), WV(0.21f, 0.004f, 0.297f), Quaternion.Euler(0, Rnd(r, -8, 8), 0)); }
            // The wall of screens, and the map across. The secret lights its pictures on the map
            WLive("ScreensWall", -57.7f, f, -1.155f, S); WLive("MapBoard", -57.4f, f + 1.7f, -12.835f, N, false); foreach (var z in new[] { -7.45f, -6.8f, -6.15f }) WLive("ServerRack", -61.3f, f, z, E);
            // What is left of the glass wall before the racks
            WGlassWall(WV(-60.35f, f, -8.6f), Vector3.forward, Vector3.up, 3.2f, 2.45f, 91); WMaybe("GlassShards", -60.0f, f, -7.6f, 40); WMaybe("GlassShards", -60.6f, f, -6.2f, 130);
            foreach (var x in new[] { -54.75f, -54.32f }) P("FilingCabinet", x, f, -1.56f, S + (x < -54.5f ? 0 : 4)); /* beside the stairs: the south wall behind the second row stays bare, it is what the man there stands out from */ P("CoatStand", -61.3f, f, -8.6f, 0, 1, false); P("BannerStand", -59.75f, f, -12.45f, 20, 1, false); P("SignTunnel", -48.155f, f + 1.9f, -7.75f, W, 1, false); P("SignSilence", -54.4f, f + 2.2f, -1.155f, S, 1, false);
            WCable("Situation_Cable", f, (-60.8f, -6.8f), (-60.5f, -5f), (-59.9f, -4.0f), (-60f, -2.6f), (-59.6f, -1.3f)); WCable("Situation_Cable", f, (-60.8f, -6.2f), (-60.2f, -4.6f), (-59.4f, -3.6f), (-59.3f, -2.4f), (-59.2f, -1.3f)); Flush("West_Situation_Small", false, 0); WSecondRow();
        }

        /// <summary>
        /// The half between stairs, table and tunnel. The operators sat in a second row behind the long table; one of them still does and looks at whoever comes down. Behind him a work lamp lies on the floor and lights the back wall: desks, screens and the man stand black before it.
        /// To the end somebody pulled new cable to the screens. Free: from the stairs to the tunnel all of it, east of the row 3.5 m, on its other sides 1.5 m; what has a collider is the row, the two drums and nothing else.
        /// </summary>
        static void WSecondRow()
        {
            WGroup("West_Situation_Row"); const float f = Deep, top = Deep + 0.79f, turn = 14; var c = WV(-53.75f, f, -10.25f); var q = Quaternion.Euler(0, turn, 0); Vector3 At(float a, float b, float y = 0) => c + q * WV(a, y, b); // a = along the row to the east, b = to the north
            void Stand(string n, float a, float b, float y, float yaw, bool collide = false) { var p = At(a, b); P(n, p.x, y, p.z, turn + yaw, 1, collide); } void Wakes(string n, float a, float b, float yaw) { var p = At(a, b); WLive(n, p.x, top, p.z, turn + yaw, false); var before = At(a, b - 0.45f, 1.1f); Unit("Screen_Light", before, true, _ => k.Lamp("Light", before, new Color(0.62f, 0.78f, 1f), 1.3f, 2.4f, Live, LightType.Point, null, 90, false)); k.Under(_west); }
            Stand("OfficeDesk", -1.01f, 0, f, S, true); Stand("OfficeDesk", 1.01f, 0, f, S, true); Stand("MonitorOff", -1.55f, 0.16f, top, S + 14); Wakes("MonitorNoise", -0.80f, 0.18f, S - 6); Stand("MonitorOff", 0.56f, 0.14f, top, S + 9); Wakes("MonitorOn", 1.42f, 0.17f, S - 12); Stand("DeskSet", -0.78f, -0.2f, top, S); Stand("DeskSet", 1.2f, -0.17f, top, S + 8); foreach (var (a, b) in new[] { (-1.72f, -0.2f), (0.3f, -0.25f), (0.62f, 0.3f) }) { var p = At(a, b); WCup(p.x, top, p.z); }
            Stand("ChairExecutive", -0.14f, -0.92f, f, 3); { var p = At(-0.14f, -0.92f); WMaybe("BodyChairA", p.x, f, p.z, turn + 3); var e = At(1.35f, -1.25f); D("ChairTurns", e.x, f, e.z, turn + 40); } WLay("ChairOffice", -52.75f, f, -7.2f, new Vector3(88, 205, 0)); WLay("MonitorOff", -51.05f, f, -9.35f, new Vector3(-88, 40, 0)); WMaybe("GlassShards", -51.2f, f, -9.2f, 70);
            // Paper: a drift against the desks, one in the corner behind the hatch, single sheets on the way, some of them stir
            WPaperDrift(At(-2.0f, 0.5f), At(1.1f, 0.5f), q * Vector3.forward, 0.8f, 0.26f, 86); WPaperDrift(WV(-48.25f, f, -12.78f), WV(-50.1f, f, -12.78f), Vector3.forward, 0.9f, 0.3f, 87); WPapers(-52.2f, f, -4.4f, 2.1f, 2.3f, 44, 84); WPapers(-51.6f, f, -8.4f, 1.8f, 0.9f, 26, 85); D("Papers", -51.4f, f, -5.4f);
            // Two drums of cable. One was being rolled, its cable runs to the screens and to the row; the other served as a table
            WDrum(WV(-53.8f, f + 0.42f, -3.5f), Quaternion.Euler(0, 58, 0) * Quaternion.Euler(0, 0, 90), 0.42f, 0.5f); WDrum(WV(-48.72f, f + 0.17f, -8.35f), Quaternion.Euler(0, 20, 0), 0.4f, 0.34f); WCup(-48.8f, f + 0.345f, -8.5f); P("Binder", -48.62f, f + 0.345f, -8.22f, 70, 1, false); WCable("Situation_Cable", f, (-54.0f, -3.3f), (-54.8f, -2.5f), (-55.9f, -2.2f), (-56.6f, -1.35f)); WCable("Situation_Cable", f, (-53.6f, -3.8f), (-53.3f, -5.4f), (-53.7f, -7.4f), (-53.2f, -8.7f), (-53.5f, -9.7f)); WCable("Situation_Cable", f, (-48.9f, -8.6f), (-50.2f, -9.0f), (-51.3f, -10.4f), (-51.9f, -11.9f));
            // Stretchers: one with somebody on it on the way to the tunnel, one that is waiting before the screens
            WMaybe("StretcherBlood", -48.6f, f, -10.35f, 88); WMaybe("BodyBag", -48.6f, f + 0.1f, -10.3f, 90); WMaybe("StretcherBlood", -57.3f, f, -2.3f, 4); WDrag(-49.3f, f, -8.0f, 16, 0.8f, 2.4f, 0.8f); WFloor(WsPool, -48.9f, f, -10.4f, 30, 1.0f, 0.9f);
            // Water came through the ceiling
            WFallen(-50.5f, -8.5f, 0.9f, DeepCeil - 0.012f, f, 25, 88); WMaybe("CablesHanging", -53.4f, DeepCeil - 0.012f, -9.9f, 200); D("CableSparks", -54.9f, DeepCeil - 0.02f, -10.2f); D("Drip", -50.6f, f, -8.4f, 0, 1, DeepCeil - Deep);
            // The lamp: it fell on its back, still on, its head at the foot of the wall, and shines up it
            var at = WV(-54.6f, f + 0.2f, -12.0f); if (k.HasProp("FloodStand")) { var g = k.Prop("FloodStand", WV(-52.75f, f + 0.4f, -11.65f), Quaternion.Euler(0, 80, 0) * Quaternion.Euler(-101, 0, 0), 1, false); var b = g.GetComponentsInChildren<Renderer>(); var box = b[0].bounds; foreach (var o in b) box.Encapsulate(o.bounds); g.transform.position += Vector3.up * (f - box.min.y); foreach (var o in b) for (var i = 0; i < o.sharedMaterials.Length; i++) if (o.sharedMaterials[i] && o.sharedMaterials[i].name.Contains("Glow")) { var mesh = o.GetComponent<MeshFilter>().sharedMesh; var bounds = mesh.GetSubMesh(i).bounds; at = o.transform.TransformPoint(bounds.center); break; } }
            var to = WV(-0.05f, 1, -0.6f).normalized; var warm = new Color(1f, 0.80f, 0.55f); at += to * 0.12f; LampHome(false); k.Lamp("Work_Baked", at, warm, 15, 8, Baked, LightType.Spot, to, 150); Unit("Work_Lamp", at, false, t => { k.Lamp("Light", at, warm, 6, 7, Live, LightType.Spot, to, 150, false); Bad(t, LampFlicker.Kind.SodiumHum); }); k.Under(_west); Flush("West_Row_Small", false, 0);
        }
        /// <summary>A wooden drum with cable on it. at = its middle, q turns its axis, which stands upright without it.</summary>
        static void WDrum(Vector3 at, Quaternion q, float r, float w)
        {
            var s = new Shape(); var wood = Own("PlankRaw", SurfaceType.Wood); foreach (var e in new[] { -1, 1 }) HTurn(s, wood, at + q * WV(0, e > 0 ? w / 2 - 0.035f : -w / 2, 0), q, 28, (0, 0), (r, 0), (r, 0.035f), (0, 0.035f)); const float cable = 0.026f; var n = Mathf.FloorToInt((w - 0.07f) / cable); var p = new (float r, float y)[n * 3 + 1]; for (var i = 0; i < n; i++) { p[i * 3] = (r * 0.70f, i * cable); p[i * 3 + 1] = (r * 0.70f + 0.009f, (i + 0.25f) * cable); p[i * 3 + 2] = (r * 0.70f + 0.009f, (i + 0.75f) * cable); } p[n * 3] = (r * 0.70f, n * cable); HTurn(s, mWRubber, at + q * WV(0, -w / 2 + 0.035f, 0), q, 28, p);
            foreach (var e in new[] { -1, 1 }) HTurn(s, mWVoid, at + q * WV(0, e > 0 ? w / 2 + 0.0005f : -w / 2 - 0.0015f, 0), q, 14, (0, 0), (r * 0.13f, 0), (r * 0.13f, 0.001f), (0, 0.001f)); s.Emit("Cable_Drum", null, 0); WSolid(at, WV(r * 1.7f, w, r * 1.7f), q, SurfaceType.Wood);
        }

        // ================================================================ the ruin
        static void WRuin()
        {
            Vector3 No = Vector3.forward, So = Vector3.back, Ea = Vector3.right, We = Vector3.left; const float f = Low, c = LowCeil - 0.004f, up = Low + 2.9f;
            // ---- Oval Office: almost nothing. The chimney smoked, water came down the gold
            WGroup("West_Oval_Ruin"); foreach (var (d, w) in new[] { (76f, 1.5f), (103f, 1.4f) }) WStain(0, WRound(d, 0.05f, 2.4f).at, OvalOut(OvalRx, OvalRz, d), 0, w, 2.4f, 0.7f, 0.6f); foreach (var (d, cell, h) in new[] { (225f, WsLeakA, 2.8f), (330f, WsLeakB, 2.7f), (160f, WsLeakC, 2.8f), (40f, WsLeakA, 2.9f), (12f, WsLeakB, 2.8f) }) WAge(cell, WRound(d, 0.05f, h).at, OvalOut(OvalRx, OvalRz, d), 0, 1.6f, 2.2f); D("MoonBeam", -45, f + 2.0f, -13.45f, N); foreach (var (x, z, r, w) in new[] { (-46.1f, -7.2f, 30f, 2.4f), (-44.2f, -9.4f, 140f, 2.8f), (-43.8f, -7.0f, 250f, 2.2f) }) WFloor(9, x, f + 0.012f, z, r, w, w, 0.9f); foreach (var (x, z, a) in new[] { (-44.4f, -8.2f, 200f), (-45.6f, -9.6f, 250f), (-43.9f, -6.6f, 190f) }) WFloor(WsPrints, x, f + 0.012f, z, a, 1.4f, 1.4f, 0.8f); { var hole = new Shape(); var edge = new Random(77); foreach (var (mat, size, y) in new[] { (mWVoid, 0.82f, 0.0125f), (mParquet, 0.58f, 0.0145f) }) { var pts = new Vector3[30]; var nn = new Vector3[30]; var uv = new Vector2[30]; for (var i = 0; i < 30; i++) { var a = i * Mathf.PI / 15; var l = size * (0.85f + 0.16f * Mathf.Sin(a * 3 + 1) + Rnd(edge, -0.07f, 0.07f)); pts[i] = WV(-45.9f + Mathf.Cos(a) * l, f + y, -6.75f + Mathf.Sin(a) * l * 0.8f); nn[i] = Vector3.up; uv[i] = new Vector2(pts[i].x, pts[i].z); } hole.Quad(mat, pts, nn, uv); } hole.Emit("West_Burnt", null, 0); WFloor(WsSoot, -45.9f, f + 0.014f, -6.75f, 30, 2.4f, 2.0f, 0.9f); } WAge(WsMildew, WV(-46.4f, f + 0.012f, -8.9f), Vector3.down, 40, 1.8f, 1.6f, 0.7f); WLeaves(-45, f + 0.006f, -12.2f, 2.6f, 0.9f, 60, 103); WGrit(-45, f + 0.004f, -5.6f, 1.6f, 0.7f, 26, 104); WFloor(WsAsh, -45, f + 0.01f, -5.4f, 0, 1.9f, 1.2f, 0.8f); Flush("West_Oval_Ruin_Small", false, 0);
            // ---- Press Room: the last broadcast
            WGroup("West_Press_Ruin"); WFallen(-45.7f, 5.6f, 1.05f, c - 0.012f, f, 80, 111); WMaybe("PipesTorn", -48.6f, c, 1.2f, 10); foreach (var (x, z, n, cell) in new[] { (-49.85f, 6.6f, We, WsLeakA), (-40.2f, 6.4f, Ea, WsLeakB), (-49.2f, 8.8f, No, WsLeakC), (-42.4f, 8.8f, No, WsLeakC), (-43.3f, 0.15f, So, WsLeakA) }) WAge(cell, WV(x, up, z), n, 0, 1.6f, 2.4f); WStain(1, WV(-41.8f, Low + 3.2f, 0.15f), So, 0, 2.2f, 1.6f, 0.95f);
            D("Papers", -46.6f, f, 4.3f); D("LampDying", -47.4f, c - 0.06f, 2.6f, 90); D("CurtainTornLow", -43.6f, f, 8.72f, S); WMaybe("RubbleM", -49.2f, f, 8.15f, 40, 0.8f); WLay("TrashCan", -41f, f, 6.9f, new Vector3(88, 40, 0)); WMaybe("SuitcaseOpen", -49.3f, f, 1.6f, 80); WMaybe("CoatHeapA", -46.6f, f, 1.75f, 20); WMaybe("CoatHeapB", -42.1f, f, 7.0f, 100); WStain(WsSpray, WV(-49.79f, Low + 1.4f, 4.9f), We, 200, 1.5f, 1.5f); WStain(WsHand, WV(-49.79f, Low + 1.05f, 3.6f), We, 12, 0.28f, 0.28f); WMaybe("ShoesPile", -44.0f, f, 6.9f, 20); WMaybe("ShoesPile", -43.6f, f, 2.1f, 140); WLeaves(-43.8f, f, 7.6f, 1.6f, 0.9f, 60, 120); WGrit(-45, f, 4.4f, 4.6f, 3.8f, 100, 121); WScrawl(WsWeWaited, WV(-45.1f, Low + 2.45f, 0.15f), So, -4, 1.7f); WMark(WsClaws, WV(-40.2f, Low + 1.6f, 3.2f), Ea, 5, 1.1f, 1.1f); WMark(WsBullets, WV(-42.4f, Low + 1.5f, 8.8f), No, 0, 1.4f, 1.4f); Flush("West_Press_Ruin_Small", false, 0);
            // ---- corridor: soot over the doors, wires from the ceiling, drag marks to the west
            WGroup("West_Corridor_Ruin"); D("CableSparks", -50.1f, c - 0.02f, -1.1f); WMaybe("CablesHanging", -48.0f, c - 0.012f, -2.9f, 20); WMaybe("CablesHanging", -52.9f, c - 0.012f, -7.6f, 110); WMaybe("CablesHanging", -43.4f, c - 0.012f, -0.8f, 200); { var t = new Random(139); foreach (var (x, z) in new[] { (-49.0f, -1.2f), (-46.6f, -2.6f), (-44.9f, -3.2f), (-42.9f, -2.4f), (-52.3f, -5.6f), (-51.8f, -8.6f) }) { Part(mWVoid, WV(x, c - 0.016f, z), WV(0.58f, 0.004f, 0.58f)); Part(mCeilingLow, WV(x + 0.27f, c - 0.27f, z), WV(0.018f, 0.55f, 0.55f), Quaternion.Euler(0, Rnd(t, -4, 4), Rnd(t, -14, 14))); } } D("LampSwing", -45.8f, c - 0.012f, -2.0f); D("LampDying", -52.4f, c - 0.05f, -4.6f, 90); D("ShadowPane", -52.0f, f, -0.155f, S); D("SmokeThin", -44.6f, f + 0.7f, -1.0f); WMaybe("BodySeatedB", -45.95f, f, -0.16f, S);
            WStain(1, WV(-48.2f, Low + 3.3f, -0.15f), No, 0, 2.2f, 1.4f, 0.95f); WStain(0, WV(-42.3f, Low + 3.35f, -3.8f), So, 0, 2.6f, 1.3f, 0.95f); WStain(1, WV(-53.85f, Low + 3.2f, -2), We, 0, 2.3f, 1.5f, 0.9f); foreach (var x in new[] { -50.4f, -43.8f }) WAge(WsLeakB, WV(x, up, -3.8f), So, 0, 1.5f, 2.2f); WAge(WsLeakA, WV(-53.85f, up, -7.1f), We, 0, 1.5f, 2.2f); WAge(WsCrack, WV(-45.6f, Low + 1.2f, -0.15f), No, 15, 1.4f, 1.4f);
            foreach (var (x, z, a) in new[] { (-51.6f, -2.3f, 80f), (-52.6f, -3.6f, 20f), (-52.7f, -5.4f, 4f), (-52.8f, -7.2f, 356f) }) WDrag(x, f, z, a, 0.8f, 2, 0.75f); WShroud(-51.75f, f, -10.6f, 172, 138); D("SheetBody", -53.2f, f, -11.2f, 176); WMaybe("BodyGuardB", -48.4f, f, -3.05f, 14); WGrit(-47, f, -2, 6.5f, 1.7f, 130, 140); WLeaves(-41.5f, f, -2, 1.1f, 1.4f, 40, 141); WPapers(-52.4f, f, -8.4f, 1.1f, 3.6f, 32, 142); WMark(WsBoots, WV(-50.9f, f, -1.6f), Vector3.down, 265, 1.5f, 1.5f); WMark(WsBoots, WV(-48.9f, f, -2.9f), Vector3.down, 280, 1.5f, 1.5f); WMark(WsClaws, WV(-53.85f, Low + 1.5f, -3.4f), We, 0, 0.9f, 1.1f); WMark(WsBullets, WV(-44.6f, Low + 1.4f, -3.8f), So, 0, 1.6f, 1.6f); WMark(WsSlide, WV(-51.02f, Low + 1.0f, -4.4f), Ea, 0, 0.5f, 0.8f); Flush("West_Corridor_Ruin_Small", false, 0);
            // ---- Cabinet Room
            WGroup("West_Cabinet_Ruin"); foreach (var (x, z, n, cell) in new[] { (-61.8f, -12.3f, We, WsLeakA), (-61.8f, -5.6f, We, WsLeakC), (-54.15f, -7.6f, Ea, WsLeakB), (-60.2f, -12.8f, So, WsLeakB), (-56.4f, -4.25f, No, WsLeakC) }) WAge(cell, WV(x, up, z), n, 0, 1.6f, 2.4f); WAge(WsMildew, WV(-61.8f, Low + 1.1f, -12.4f), We, 0, 1.7f, 1.6f); WStain(0, WV(-58, Low + 3.25f, -4.25f), No, 0, 2.6f, 1.4f, 0.95f); D("MoonBeam", -55.2f, f + 1.9f, -12.75f, N); D("MoonBeam", -58, f + 1.9f, -12.75f, N); WMaybe("RubbleM", -54.9f, f, -12.1f, 0, 0.6f); WLeaves(-58.6f, f, -11.5f, 2.4f, 0.9f, 60, 158);
            var splint = new Random(152); for (var i = 0; i < 60; i++) Part(mWoodRed, WV(Rnd(splint, -56.2f, -54.7f), f + 0.01f, Rnd(splint, -11.2f, -6f)), WV(Rnd(splint, 0.008f, 0.025f), 0.01f, Rnd(splint, 0.06f, 0.3f)), Quaternion.Euler(Rnd(splint, -6, 6), Rnd(splint, 0, 360), 0)); WGrit(-58, f, -8.4f, 3.6f, 4, 70, 160); WMark(WsClaws, WV(-54.15f, Low + 1.4f, -5.6f), Ea, 8, 1.2f, 1.2f); Flush("West_Cabinet_Ruin_Small", false, 0);
            // ---- Roosevelt Room: no blood, no fire
            WGroup("West_Roosevelt_Ruin"); foreach (var (x, z, n, cell) in new[] { (-61.8f, 7.8f, We, WsLeakA), (-54.15f, 0.2f, Ea, WsLeakC), (-61.8f, -3, We, WsLeakB), (-58.2f, 8.8f, No, WsLeakA) }) WAge(cell, WV(x, up, z), n, 0, 1.6f, 2.4f); WLeaves(-58.2f, f, 4.2f, 2.8f, 2.6f, 70, 181); Flush("West_Roosevelt_Ruin_Small", false, 0);
            // ---- Rose Garden and colonnade
            WGroup("West_Rose_Ruin"); WAge(WsLeakA, WV(-37.6f, Low + 2.8f, 6.35f), No, 0, 1.7f, 2.6f); WAge(WsLeakB, WV(-31.9f, Low + 2.8f, 6.35f), No, 0, 1.7f, 2.6f); WStain(0, WV(-30.55f, Low + 2.0f, 6.35f), No, 0, 1.6f, 2.4f, 0.85f); WStain(0, WV(-39.8f, Low + 3.2f, -2), We, 0, 2.4f, 1.4f, 0.95f); WStain(0, WV(-39.8f, Low + 3.3f, 4.75f), We, 0, 2.8f, 1.2f, 0.95f);
            WMaybe("SuitcaseShut", -35.0f, f + 0.004f, 5.95f, 14); WMaybe("SuitcaseOpen", -28.2f, f + 0.004f, 4.4f, 50); WMaybe("SuitcaseShut", -37.9f, f + 0.004f, 5.9f, 190); WMaybe("ClothesPile", -31.6f, f + 0.004f, 5.8f, 0); WMaybe("TinsScatter", -30.2f, f + 0.004f, 4.4f, 0); WShroud(-32.4f, f + 0.004f, 5.75f, 92, 190); WMaybe("BodySeatedC", -28.35f, f + 0.004f, 6.34f, S); WLeaves(-33, f + 0.004f, 5, 6, 1.3f, 110, 193); WLeaves(-32, f, -4, 7, 6, 130, 194); WPapers(-37, f + 0.02f, 4.8f, 2.4f, 1.2f, 21, 195); WGrit(-33, f + 0.004f, 5.9f, 6, 0.4f, 50, 196); Flush("West_Rose_Ruin_Small", false, 0);
            // ---- situation room: water from above, nothing else happened
            WGroup("West_Situation_Ruin"); const float g = Deep; foreach (var (x, z, n, cell) in new[] { (-61.8f, -8.4f, We, WsLeakA), (-61.8f, -3.8f, We, WsLeakC), (-48.15f, -4.3f, Ea, WsLeakB), (-52.8f, -12.8f, So, WsLeakA), (-55.3f, -1.15f, No, WsLeakB) }) WAge(cell, WV(x, g + 2.1f, z), n, 0, 1.6f, 2.1f); WAge(WsMildew, WV(-48.15f, g + 0.8f, -11.8f), Ea, 0, 1.8f, 1.6f); D("Flies", -55.8f, g + 0.7f, -7.8f);  Flush("West_Situation_Ruin_Small", false, 0);
        }
    }
}
