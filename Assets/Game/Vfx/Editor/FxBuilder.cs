using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Writes every effect: materials, prefabs, casing meshes and Resources/VfxLibrary. Re-run after changing a recipe: Hardscope/Effects/Build.
    /// "-- -hsOnly muzzle,impact/metal" writes only the prefabs whose names begin like that and leaves the files of all others alone.
    /// B(...) = shared burst (impacts, muzzle flashes). E(...) = pooled effect. +Z is the way an effect points; for ground effects it is unused and Y is up.
    /// </summary>
    public static partial class FxBuilder
    {
        const string Root = "Assets/Game/Vfx", Mats = Root + "/Materials", Prefabs = Root + "/Prefabs";
        static readonly Dictionary<string, Material> M = new(); static List<FxEffect> _bursts, _effects;
        static Color C(float r, float g, float b, float a = 1) => new(r, g, b, a);

        [MenuItem("Hardscope/Effects/Build")]
        public static void Build()
        {
            foreach (var d in new[] { Mats, Prefabs, Root + "/Resources", Root + "/Meshes" }) Directory.CreateDirectory(d);
            _bursts = new(); _effects = new(); Materials(); Guns(); Hits(); Blasts(); Nukes(); Fires(); Tempers(); Named(); Bosses(); Weather();
            var path = Root + "/Resources/VfxLibrary.asset"; var lib = AssetDatabase.LoadAssetAtPath<VfxLibrary>(path); if (!lib) { lib = ScriptableObject.CreateInstance<VfxLibrary>(); AssetDatabase.CreateAsset(lib, path); }
            lib.bursts = _bursts.ToArray(); lib.effects = _effects.ToArray(); lib.surfaces = Surfaces(); lib.shells = Shells(); lib.rain = _rain;
            lib.tracer = Mat("Tracer", "Hardscope/Fx/Streak", m => { }); lib.flash = M["Flash"]; lib.flashes = Flashes(); lib.trail = Mat("Trail", "Hardscope/Fx/Streak", m => { m.SetFloat("_Trail", 1); m.EnableKeyword("_TRAIL"); m.SetTexture("_Noise", Tex("T_FxNoise")); });
            lib.impactMarks = Marks("ImpactMarks", "Impact", "Hardscope/Fx/Decal"); lib.splatMarks = Marks("SplatMarks", "Splat", "Hardscope/Fx/Decal"); lib.glassMarks = Marks("GlassMarks", "Impact", "Hardscope/Fx/GlassMark");
            EditorUtility.SetDirty(lib); AssetDatabase.SaveAssets(); Debug.Log($"[HS] effects built: {lib.bursts.Length} bursts, {lib.effects.Length} pooled, {M.Count} materials");
        }

        // ---------------------------------------------------------------- materials
        static Texture2D Tex(string n) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/{n}.png"); if (!t) throw new Exception("missing texture " + n); return t; }
        static Material Mat(string n, string shader, Action<Material> set) { var p = $"{Mats}/M_{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); } m.shader = Shader.Find(shader); m.shaderKeywords = Array.Empty<string>(); set(m); EditorUtility.SetDirty(m); return M[n] = m; }
        static Material Marks(string n, string atlas, string shader) => Mat(n, shader, m => { foreach (var c in new[] { "BC", "N", "MAS" }) m.SetTexture("_" + c, Tex($"T_Decal{atlas}_{c}")); });
        /// <summary>One channel of numbers, not colours. Nothing may bleed in from the far side.</summary>
        static void Heat(string n)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath($"{Root}/Textures/{n}.png"); if (t.textureType == TextureImporterType.SingleChannel) return;
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.textureType = TextureImporterType.SingleChannel; s.singleChannelComponent = TextureImporterSingleChannelComponent.Red; s.sRGBTexture = false; s.mipmapEnabled = true; s.wrapMode = TextureWrapMode.Clamp; t.SetTextureSettings(s); t.SaveAndReimport();
        }
        enum Pack { Mask, Heat, Normal }
        static Material P(string n, string tex, Pack pack, float lit = 1, float additive = 0, float heat = 0, Color? tint = null, float soft = 0.35f, float through = 0.5f, float gloss = 0, float erode = 0, float bump = 1, float thin = 1, float near = 0.3f, float heatFade = 2, Color? hot = null, Color? warm = null, Color? cool = null) => Mat(n, "Hardscope/Fx/Particle", m =>
        {
            m.SetTexture("_BaseMap", Tex(tex)); m.SetFloat("_Pack", (int)pack); m.EnableKeyword("_PACK_" + pack.ToString().ToUpperInvariant()); m.SetColor("_Tint", tint ?? Color.white); m.SetFloat("_Lit", lit); m.SetFloat("_Additive", additive); m.SetFloat("_Heat", heat); m.SetFloat("_HeatFade", heatFade); m.SetFloat("_Through", through); m.SetFloat("_Gloss", gloss); m.SetFloat("_Erode", erode); m.SetFloat("_Bump", bump); m.SetFloat("_Thin", thin); m.SetFloat("_Near", near); m.SetFloat("_Soft", Mathf.Max(0.01f, soft)); m.SetFloat("_SoftOn", soft > 0 ? 1 : 0); if (soft > 0) m.EnableKeyword("_SOFT");
            if (hot is { } a) m.SetColor("_Hot", a); if (warm is { } b) m.SetColor("_Warm", b); if (cool is { } c) m.SetColor("_Cool", c);
        });
        static void Materials()
        {
            M.Clear(); Color fire = C(1f, 0.52f, 0.20f), blue1 = C(0.85f, 0.95f, 1.2f), blue2 = C(0.25f, 0.55f, 1.3f), blue3 = C(0.05f, 0.12f, 0.6f);
            P("BlastA", "T_FxExplosionA", Pack.Heat, heat: 16, soft: 1.4f, heatFade: 1.1f, tint: C(0.25f, 0.23f, 0.21f)); P("BlastB", "T_FxExplosionB", Pack.Heat, heat: 15, soft: 1.1f, heatFade: 1.0f, tint: C(0.34f, 0.31f, 0.28f));
            P("Puff", "T_FxPuff", Pack.Normal, through: 0.7f, bump: 0.7f, thin: 1.25f, tint: C(1.3f, 1.27f, 1.2f)); P("Skirt", "T_FxPuff", Pack.Normal, through: 1f, soft: 1.3f, bump: 0.7f, thin: 1.3f, near: 1, tint: C(1.4f, 1.36f, 1.3f)); P("Smoke", "T_FxSmoke", Pack.Normal, through: 0.8f, soft: 0.5f); P("SandDust", "T_FxSmoke", Pack.Normal, through: 0.4f, soft: 0.1f, near: 0.2f, tint: C(1.4f, 1.4f, 1.4f)); P("Wisp", "T_FxWisp", Pack.Normal, through: 1f, soft: 0.25f, erode: 0.25f); P("WispGun", "T_FxWisp", Pack.Normal, through: 1f, soft: 0, near: 0.05f, erode: 0.3f); P("Cloud", "T_FxCloud", Pack.Normal, through: 0.9f, soft: 0.9f, near: 0.9f); P("Screen", "T_FxMist", Pack.Normal, through: 1.4f, soft: 1.2f, near: 0.12f, bump: 0.7f, thin: 0.45f, tint: C(1.45f, 1.43f, 1.4f)); P("ScreenCurl", "T_FxSmoke", Pack.Normal, through: 1.4f, soft: 0.9f, near: 0.3f, bump: 0.6f, tint: C(1.4f, 1.38f, 1.35f)); P("Mist", "T_FxMist", Pack.Normal, through: 1.2f, soft: 1.2f, near: 1f, bump: 0.6f); P("Steam", "T_FxSteam", Pack.Normal, through: 1.2f, soft: 0.4f);
            P("Fireball", "T_FxFireball", Pack.Heat, lit: 0, additive: 0.55f, heat: 12, tint: C(0.05f, 0.04f, 0.035f)); P("FireWisp", "T_FxFireWisp", Pack.Heat, lit: 0, additive: 0.85f, heat: 9, tint: Color.black); P("Flame", "T_FxFlame", Pack.Heat, lit: 0, additive: 0.8f, heat: 9, tint: C(0.02f, 0.015f, 0.01f)); P("FlameLick", "T_FxFlameLick", Pack.Heat, lit: 0, additive: 0.9f, heat: 9, tint: Color.black); P("FlameJet", "T_FxFireball", Pack.Heat, lit: 0, additive: 0.7f, heat: 3.6f, near: 0.05f, soft: 0.3f, tint: C(0.02f, 0.015f, 0.01f));
            Heat("T_FxFlash"); Mat("Flash", "Hardscope/Fx/Flash", m => { m.SetTexture("_Heat", Tex("T_FxFlash")); m.SetColor("_Core", C(12, 9.6f, 6)); m.SetColor("_Gas", C(1f, 0.215f, 0.016f)); });
            P("Glow", "T_FxShapes", Pack.Mask, lit: 0, additive: 1, tint: fire * 3, soft: 0.3f, near: 0.05f); P("White", "T_FxShapes", Pack.Mask, lit: 0, additive: 1, tint: C(6, 6, 6), soft: 0.2f, near: 0.05f); P("Blaze", "T_FxShapes", Pack.Mask, lit: 0, additive: 1, tint: C(7, 6.6f, 6), soft: 4f, near: 0.05f); P("Spark", "T_FxShapes", Pack.Mask, lit: 0, additive: 1, tint: C(1f, 0.44f, 0.12f) * 8, soft: 0, near: 0.05f); P("ArcSpark", "T_FxShapes", Pack.Mask, lit: 0, additive: 1, tint: C(0.45f, 0.75f, 1.2f) * 10, soft: 0, near: 0.05f); P("Mote", "T_FxShapes", Pack.Mask, lit: 1, tint: C(0.9f, 0.9f, 0.9f), soft: 0, near: 0.4f); P("ShockRing", "T_FxShapes", Pack.Mask, lit: 1, soft: 0.3f, tint: C(0.8f, 0.8f, 0.8f, 0.4f));
            P("Chip", "T_FxDebris", Pack.Normal, soft: 0, through: 0, near: 0.05f); P("Grain", "T_FxDebris", Pack.Normal, soft: 0, through: 0.3f, near: 0.05f, tint: C(1.6f, 1.6f, 1.6f)); P("Drop", "T_FxDrops", Pack.Normal, soft: 0, through: 0.2f, gloss: 1.1f, near: 0.05f);
            P("BloodBurst", "T_FxSplashBurst", Pack.Normal, soft: 0.05f, gloss: 0.3f, through: 0.15f, near: 0.1f, tint: C(0.12f, 0.005f, 0.004f)); P("BloodMist", "T_FxPuff", Pack.Normal, soft: 0.15f, through: 0.6f, near: 0.25f, tint: C(0.22f, 0.014f, 0.012f)); P("BloodHaze", "T_FxSmoke", Pack.Normal, soft: 0.04f, through: 0.2f, near: 0.25f, tint: C(0.095f, 0.0045f, 0.004f)); P("BloodSpeck", "T_FxDrops", Pack.Normal, soft: 0, gloss: 0.06f, through: 0.1f, near: 0.05f, tint: C(0.11f, 0.005f, 0.004f)); P("BloodDrop", "T_FxDrops", Pack.Normal, soft: 0, gloss: 0.5f, through: 0.1f, near: 0.05f, tint: C(0.12f, 0.005f, 0.004f));
            P("WaterBurst", "T_FxSplashBurst", Pack.Normal, soft: 0.05f, gloss: 1.6f, through: 1f, tint: C(0.62f, 0.68f, 0.70f, 0.55f)); P("WaterStreak", "T_FxSplashStreak", Pack.Normal, soft: 0.05f, gloss: 1.6f, through: 1f, tint: C(0.62f, 0.68f, 0.70f, 0.6f)); P("Ripple", "T_FxShapes", Pack.Mask, lit: 1, soft: 0, tint: C(0.75f, 0.8f, 0.82f, 0.45f)); P("Shard", "T_FxDebris", Pack.Normal, soft: 0, gloss: 2f, through: 1.2f, near: 0.05f, tint: C(0.55f, 0.62f, 0.64f, 0.6f));
            P("ArcCloud", "T_FxFireWisp", Pack.Heat, lit: 0, additive: 1, heat: 9, tint: Color.black, hot: blue1, warm: blue2, cool: blue3); P("ArcCloudGun", "T_FxFireWisp", Pack.Heat, lit: 0, additive: 1, heat: 8, tint: Color.black, hot: blue1, warm: blue2, cool: blue3, soft: 0, near: 0.02f); P("ArcGlowGun", "T_FxShapes", Pack.Mask, lit: 0, additive: 1, tint: C(0.35f, 0.62f, 1.2f) * 3, soft: 0, near: 0.02f); P("ArcGlow", "T_FxShapes", Pack.Mask, lit: 0, additive: 1, tint: C(0.35f, 0.62f, 1.2f) * 3); P("Amber", "T_FxShapes", Pack.Mask, lit: 0, additive: 1, tint: C(1f, 0.56f, 0.16f) * 2.6f, soft: 0.15f, near: 0.05f); P("Pale", "T_FxShapes", Pack.Mask, lit: 0, additive: 1, tint: C(0.75f, 0.95f, 0.85f) * 2.2f, soft: 0.3f); P("Marker", "T_FxSmoke", Pack.Normal, through: 0.9f, tint: C(0.85f, 0.16f, 0.10f));
            Mat("Bolt", "Hardscope/Fx/Bolt", m => m.SetColor("_Color", C(0.22f, 0.50f, 1.4f) * 4.5f)); Mat("Shaft", "Hardscope/Fx/Shaft", m => { m.SetColor("_Color", C(1f, 0.70f, 0.34f) * 0.22f); m.SetTexture("_Noise", Tex("T_FxNoise")); }); Mat("ShaftGold", "Hardscope/Fx/Shaft", m => { m.SetColor("_Color", C(1f, 0.66f, 0.26f) * 0.23f); m.SetTexture("_Noise", Tex("T_FxNoise")); }); Mat("ShaftCool", "Hardscope/Fx/Shaft", m => { m.SetColor("_Color", C(0.55f, 0.85f, 1f) * 0.28f); m.SetTexture("_Noise", Tex("T_FxNoise")); });
        }

        // ---------------------------------------------------------------- prefabs
        class Fx { public Transform T; public FxEffect E; public Pb Add(string n, string mat) => new(T, n, M[mat]); }
        static readonly string[] Only = ScenarioRunner.Arg("-hsOnly") is { Length: > 0 } o ? o.Split(',') : null;
        static FxEffect Save(string id, Action<Fx> make, int layer = 0)
        {
            var path = $"{Prefabs}/P_{id.Replace('/', '_')}.prefab"; if (Only != null && !Array.Exists(Only, id.StartsWith) && AssetDatabase.LoadAssetAtPath<FxEffect>(path) is { } old && old) return old;
            var g = new GameObject(id.Replace('/', '_')) { layer = layer }; var e = g.AddComponent<FxEffect>(); e.id = id; make(new Fx { T = g.transform, E = e }); var p = PrefabUtility.SaveAsPrefabAsset(g, path); UnityEngine.Object.DestroyImmediate(g); return p.GetComponent<FxEffect>();
        }
        static void B(string id, Action<Fx> make, int layer = 0) => _bursts.Add(Save(id, make, layer));
        static void E(string id, float seconds, Action<Fx> make) => _effects.Add(Save(id, f => { f.E.seconds = seconds; f.E.loop = seconds <= 0; make(f); }));
        static FxLight Light(Color c, float intensity, float range, float seconds, float delay = 0, Vector3 offset = default, bool steady = false) => new() { color = c, intensity = intensity, range = range, seconds = seconds, delay = delay, offset = offset, steady = steady };
        static void Tint(Fx f, params Pb[] p) => f.E.tinted = Array.ConvertAll(p, x => x.S);

        // ---------------------------------------------------------------- guns
        /// <summary>What each class of gun spits out. Stars in T_FxFlash: 0-3 flash hider, 4-7 bare barrel, 8-9 muzzle brake, which stays level, 10-11 shotgun. Metres as bystanders see them; in the player's own hands everything is about 0.6 of that.</summary>
        static VfxLibrary.FlashKind[] Flashes()
        {
            VfxLibrary.FlashKind K(string id, int cell, int cells, float star, float roll, int tongues, float tongue, float spread, float light, bool dust = false) => new() { id = "muzzle/" + id, cell = cell, cells = cells, star = star, roll = roll, tongues = tongues, tongue = tongue, spread = spread, heat = 1f, light = light, color = C(1f, 0.68f, 0.36f), dust = dust };
            var arc = K("arc", 0, 1, 0, 0, 0, 0, 0, 0.9f); arc.color = C(0.45f, 0.70f, 1f);   // its star is a spark, made of particles
            return new[] { K("rifle", 0, 4, 0.36f, 35, 1, 0.30f, 5, 1f), K("smg", 4, 4, 0.32f, 180, 1, 0.22f, 5, 0.75f), K("lmg", 0, 4, 0.46f, 180, 2, 0.40f, 10, 1.15f), K("pistol", 4, 4, 0.21f, 180, 1, 0.15f, 5, 0.7f), K("sniper", 8, 2, 0.66f, 6, 2, 0.50f, 8, 1.5f, true), K("shotgun", 10, 2, 0.60f, 180, 3, 0.44f, 14, 1.35f, true), K("launcher", 4, 4, 0.22f, 180, 0, 0, 0, 0.5f), arc };
        }
        static void Guns()
        {
            // Star and tongues are FlashBatch's work, see Flashes: these add the sparks and a thread of smoke. First person gets less of both, so that the target stays in sight.
            foreach (var gun in new[] { false, true })
            {
                var pre = gun ? "muzzle/fp_" : "muzzle/"; var layer = gun ? Layers.Viewmodel : 0; var s = gun ? 0.62f : 1f;
                void Flash(string id, float puff, float smoke, float sparks) => B(pre + id, f =>
                {
                    f.Add("Smoke", gun ? "WispGun" : "Wisp").Burst(gun ? 0 : 1, gun ? 1.4f : 2).Life(gun ? 0.30f : 0.6f, gun ? 0.55f : 1.1f).Speed(0.6f, 1.8f).Size(puff * 0.7f * s, puff * s).Grow(0.6f, 3.2f).Cone(12, 0.01f).Drag(4).Gravity(-0.03f).Rot().Sheet(8, 8).Color(C(0.72f, 0.72f, 0.72f, smoke * 0.5f), C(0.60f, 0.60f, 0.60f, smoke)).Alpha((0, 0), (0.2f, 1), (1, 0)).Max(60);
                    if (sparks > 0) { var hot = f.Add("Sparks", "Spark").Burst(0, sparks).Life(0.05f, 0.16f).Speed(8, 24).Size(0.004f, 0.009f).Cone(16, 0.005f).Gravity(0.6f).Stretch(0.022f, 1).Still(4, 4, 1).Color(C(0.8f, 0.8f, 0.8f), C(0.5f, 0.4f, 0.31f)).Fade(0.3f).Max(80); Tint(f, hot); }
                }, layer);
                Flash("rifle", 0.09f, 0.10f, 3); Flash("smg", 0.07f, 0.08f, 2); Flash("lmg", 0.11f, 0.13f, 4); Flash("pistol", 0.055f, 0.08f, 1); Flash("sniper", 0.16f, 0.20f, 6); Flash("shotgun", 0.17f, 0.22f, 9); Flash("launcher", 0.08f, 0.45f, 0);
                B(pre + "arc", f => { Pb L(Pb x) { if (gun) x.Stick(); return x; } L(f.Add("Core", "ArcGlowGun").Burst(1).Life(0.05f, 0.07f).Size(0.42f * s).Still(4, 4, 2).Rot().Fade(0.2f)); L(f.Add("Star", "ArcGlowGun").Burst(1).Life(0.04f).Size(0.5f * s).Still(4, 4, 3).Rot()); L(f.Add("Cloud", "ArcCloudGun").Burst(2, 3).Life(0.08f, 0.16f).Speed(0.5f, 1.2f).Size(0.12f * s, 0.24f * s).Cone(20).Rot().Loop(8, 8).Fade(0.2f)); f.Add("Sparks", "ArcSpark").Burst(3, 7).Life(0.08f, 0.25f).Speed(3, 10).Size(0.004f, 0.008f).Cone(28, 0.01f).Gravity(0.7f).Stretch(0.02f).Still(4, 4, 1).Fade(0.3f).Max(60); }, layer);
            }
            B("muzzle/ground_dust", f => { var d = f.Add("Dust", "Puff").Burst(7, 10).Life(0.8f, 1.7f).Speed(1.2f, 4.2f).Size(0.18f, 0.38f).Grow(0.7f, 2.6f).Cone(48, 0.12f).Drag(4.5f).Gravity(-0.02f).Rot().Dust().Color(C(1, 1, 1, 0.20f), C(0.85f, 0.85f, 0.85f, 0.34f)).Alpha((0, 0.4f), (0.1f, 1), (1, 0)).Max(120); Tint(f, d); });
        }

        // ---------------------------------------------------------------- bullet hits
        static VfxLibrary.SurfaceFx[] Surfaces()
        {
            VfxLibrary.SurfaceFx S(SurfaceType t, string fx, Color c, int marks, float a, float b, bool up = false) => new() { surface = t, burst = "impact/" + fx, tint = c, marks = marks, size = new Vector2(a, b), upright = up };
            return new[]
            {
                S(SurfaceType.Concrete, "mineral", C(0.68f, 0.63f, 0.56f), 0, 0.13f, 0.19f), S(SurfaceType.Metal, "metal", C(0.45f, 0.44f, 0.42f), 1, 0.10f, 0.135f), S(SurfaceType.Wood, "wood", C(0.60f, 0.47f, 0.33f), 2, 0.15f, 0.21f, true), S(SurfaceType.Dirt, "soil", C(0.38f, 0.30f, 0.22f), 3, 0.18f, 0.26f), S(SurfaceType.Sand, "sand", C(0.68f, 0.57f, 0.42f), 4, 0.20f, 0.30f), S(SurfaceType.Gravel, "soil", C(0.52f, 0.49f, 0.45f), 10, 0.18f, 0.26f), S(SurfaceType.Grass, "soil", C(0.33f, 0.29f, 0.19f), 11, 0.18f, 0.26f),
                S(SurfaceType.Plaster, "plaster", C(0.84f, 0.82f, 0.77f), 5, 0.16f, 0.24f), S(SurfaceType.Brick, "mineral", C(0.56f, 0.36f, 0.28f), 6, 0.13f, 0.19f), S(SurfaceType.Tile, "mineral", C(0.78f, 0.75f, 0.70f), 7, 0.17f, 0.25f), S(SurfaceType.Glass, "glass", C(0.9f, 0.95f, 0.95f), 8, 0.26f, 0.40f), S(SurfaceType.Water, "water", C(1, 1, 1), -1, 0, 0), S(SurfaceType.Fabric, "cloth", C(0.55f, 0.52f, 0.45f), 9, 0.09f, 0.13f, true), S(SurfaceType.Flesh, "flesh", C(1, 1, 1), -1, 0, 0)
            };
        }
        static void Hits()
        {
            Color dim = C(1, 1, 1, 0.45f), full = C(1, 1, 1, 0.75f);
            Pb Dust(Fx f, float size, float n, float life, float alpha, float speed = 3.2f) => f.Add("Dust", "Puff").Burst(n + 2, n + 4).Life(life * 0.6f, life).Speed(speed * 0.35f, speed).Size(size * 0.7f, size).Grow(0.55f, 2.3f, 0.25f).Cone(16, 0.02f).Drag(6).Gravity(0.03f).Rot().Dust().Color(C(1, 1, 1, alpha * 0.7f), C(0.88f, 0.88f, 0.88f, alpha)).Alpha((0, 0.7f), (0.08f, 1), (0.4f, 0.5f), (1, 0)).Max(260);
            Pb Chips(Fx f, float n0, float n1, float s0, float s1, float speed, string mat = "Chip") => f.Add("Chips", mat).Burst(n0, n1).Life(0.5f, 1.1f).Speed(speed * 0.35f, speed).Size(s0, s1).Cone(42, 0.015f).Gravity(1f).Rot().Spin(-900, 900).Still(4, 4).Color(C(0.75f, 0.75f, 0.75f), C(1, 1, 1)).Alpha((0, 1), (0.85f, 1), (1, 0)).Collide(0.28f, 0.4f).Max(300);
            B("impact/mineral", f => { var d = Dust(f, 0.20f, 2, 0.95f, 0.62f); var j = f.Add("Jet", "Puff").Burst(1, 2).Life(0.25f, 0.45f).Speed(4, 8).Size(0.05f, 0.09f).Grow(0.8f, 3.2f, 0.2f).Cone(7, 0.01f).Drag(8).Rot().Dust().Color(full).Alpha((0, 1), (0.3f, 0.8f), (1, 0)).Max(160); var c = Chips(f, 5, 9, 0.008f, 0.024f, 6.5f); f.Add("Spark", "Spark").Burst(0, 3, 0, 0.45f).Life(0.06f, 0.18f).Speed(5, 13).Size(0.004f, 0.007f).Cone(50).Gravity(1).Stretch(0.02f).Still(4, 4, 1).Color(C(0.7f, 0.7f, 0.7f)).Fade(0.3f).Max(80); Tint(f, d, j, c); });
            B("impact/plaster", f => { var d = Dust(f, 0.27f, 3, 1.5f, 0.75f, 2.6f); var c = Chips(f, 6, 12, 0.010f, 0.032f, 4.5f); var j = f.Add("Jet", "Puff").Burst(2).Life(0.4f, 0.7f).Speed(3, 6).Size(0.08f, 0.13f).Grow(0.7f, 3f, 0.2f).Cone(10, 0.01f).Drag(6).Rot().Dust().Color(full).Alpha((0, 1), (0.3f, 0.8f), (1, 0)).Max(160); Tint(f, d, c, j); });
            B("impact/metal", f =>
            {
                f.Add("Sparks", "Spark").Burst(9, 18).Life(0.10f, 0.45f).Speed(4, 17).Size(0.004f, 0.010f).Cone(46, 0.004f).Gravity(1.1f).Drag(1.2f).Stretch(0.020f).Still(4, 4, 1).Color(C(1, 1, 1), C(1f, 0.7f, 0.5f)).Fade(0.45f).Collide(0.45f, 0.3f, 0.3f).Max(500);
                f.Add("Flash", "Glow").Burst(1).Life(0.035f, 0.05f).Size(0.13f, 0.22f).Still(4, 4, 2).Color(C(1, 1, 1)).Rot().Max(40); f.Add("Pop", "Glow").Burst(1).Life(0.03f, 0.04f).Size(0.10f, 0.17f).Still(4, 4, 3).Rot().Max(40); var d = Dust(f, 0.12f, 1, 0.6f, 0.30f, 1.8f); Tint(f, d);
            });
            B("impact/wood", f => { var d = Dust(f, 0.17f, 2, 0.8f, 0.48f, 2.6f); var c = Chips(f, 4, 8, 0.008f, 0.02f, 5); var s = f.Add("Splinters", "Chip").Burst(5, 10).Life(0.5f, 1f).Speed(1.8f, 6.5f).Size(0.006f, 0.012f).Cone(36, 0.015f).Gravity(1f).Stretch(0.004f, 4.5f).Still(4, 4).Color(C(0.8f, 0.8f, 0.8f), C(1.25f, 1.2f, 1.1f)).Alpha((0, 1), (0.85f, 1), (1, 0)).Collide(0.2f, 0.5f).Max(300); Tint(f, d, c, s); });
            // A bullet in loose ground: a narrow spout of grains that rises and falls back, a few clods, and a thin dust that drifts away.
            void Ground(string id, Color own, string dust, float grains) => B(id, f =>
            {
                Color K(float k, float a = 1) => C(own.r * k, own.g * k, own.b * k, a);
                var j = f.Add("Spout", dust).Burst(5, 7).Life(0.18f, 0.40f).Speed(0.6f, 9f).Size(0.055f, 0.10f).Grow(0.7f, 2.1f, 0.4f).Cone(6, 0.012f).Drag(9).Gravity(0.8f).Stretch(0.016f, 1.25f).Loop(8, 8).Color(K(0.88f, 0.5f), K(1, 0.75f)).Alpha((0, 0.9f), (0.35f, 0.8f), (1, 0)).Max(200);
                var g = f.Add("Grains", "Grain").Burst(34 * grains, 50 * grains).Life(0.45f, 1.0f).Speed(0.8f, 6f).Size(0.003f, 0.010f).Cone(12, 0.012f).Gravity(1f).Drag(0.7f).Stretch(0.005f, 1f).Still(4, 4).Color(K(0.8f), K(1)).Alpha((0, 1), (0.8f, 1), (1, 0)).Max(900);
                var c = f.Add("Clods", "Grain").Burst(3, 6).Life(0.5f, 1f).Speed(1.2f, 4.5f).Size(0.010f, 0.024f).Cone(30, 0.03f).Gravity(1f).Rot().Spin(-700, 700).Still(4, 4).Color(K(0.65f), K(0.9f)).Alpha((0, 1), (0.85f, 1), (1, 0)).Collide(0.2f, 0.5f).Max(160);
                var d = f.Add("Drift", dust).Burst(2).Life(0.9f, 1.8f).Speed(0.5f, 1.6f).Size(0.12f, 0.20f).Grow(0.6f, 3f, 0.3f).Cone(18, 0.03f).Drag(2.5f).Rot().Spin(-15, 15).Loop(8, 8).Color(K(0.95f, 0.14f), K(1, 0.24f)).Alpha((0, 0), (0.12f, 1), (0.4f, 0.6f), (1, 0)).Wind(new Vector3(0.45f, 0.05f, 0.2f)).Max(120); Tint(f, j, g, c, d);
            });
            Ground("impact/soil", C(1, 1, 1), "Smoke", 1); Ground("impact/sand", C(0.80f, 0.84f, 0.93f), "SandDust", 1);
            B("impact/glass", f => { f.Add("Shards", "Shard").Burst(10, 20).Life(0.6f, 1.2f).Speed(1.2f, 6f).Size(0.006f, 0.026f).Cone(50, 0.03f).Gravity(1f).Rot().Spin(-900, 900).Still(4, 4).Alpha((0, 1), (0.85f, 1), (1, 0)).Collide(0.3f, 0.3f).Max(300); f.Add("Powder", "Puff").Burst(2).Life(0.3f, 0.6f).Speed(0.6f, 2.4f).Size(0.07f, 0.13f).Grow(0.6f, 2.2f).Cone(24).Drag(5).Rot().Dust().Color(C(0.85f, 0.9f, 0.9f, 0.30f)).Fade().Max(80); f.Add("Glint", "White").Burst(2, 4).Life(0.05f, 0.25f).Speed(1, 4).Size(0.01f, 0.03f).Cone(60).Still(4, 4, 3).Color(C(0.5f, 0.55f, 0.6f)).Rot().Max(80); });
            B("impact/water", f => { f.Add("Column", "WaterStreak").Burst(1, 2).Life(0.35f, 0.55f).Speed(1.6f, 2.8f).Size(0.28f, 0.45f).Cone(5).Gravity(0.6f).Sheet(6, 5).Rot(-12, 12).Fade(0.6f).Max(80); f.Add("Burst", "WaterBurst").Burst(1).Life(0.35f, 0.5f).Speed(0.8f, 1.4f).Size(0.3f, 0.45f).Sheet(6, 5).Rot().Fade(0.6f).Max(60); f.Add("Drops", "WaterBurst").Burst(1, 2).Life(0.4f, 0.7f).Speed(2, 4).Size(0.12f, 0.22f).Cone(30).Gravity(1).Sheet(6, 5).Rot().Fade(0.5f).Max(80); f.Add("Rings", "Ripple").Burst(2).Life(0.8f, 1.3f).Size(0.5f, 0.9f).Grow(0.15f, 1.5f, 0.5f).Flat().Still(4, 4, 10).Rot().Fade(0.05f).Max(60); });
            B("impact/cloth", f => { var d = Dust(f, 0.15f, 2, 0.8f, 0.42f, 1.8f); var t = f.Add("Threads", "Chip").Burst(2, 5).Life(0.5f, 1f).Speed(0.8f, 2.6f).Size(0.004f, 0.009f).Cone(40).Gravity(0.35f).Drag(2).Still(4, 4).Stretch(0.01f, 3).Color(C(1, 1, 1)).Max(100); Tint(f, d, t); });
            B("impact/flesh", f => { f.Add("Mist", "BloodMist").Burst(1, 2).Life(0.25f, 0.5f).Speed(0.8f, 2).Size(0.06f, 0.11f).Grow(0.6f, 2.4f).Cone(20).Drag(5).Rot().Dust().Color(C(1, 1, 1, 0.7f)).Fade().Max(80); });

            // Blood comes out where the bullet does (VfxService.Exit), with the bullet: a jet, a dark mist that is gone in a blink, fine specks. The heavy drops fall one by one, see VfxService.Drops. A small puff marks where it went in: that one the shooter sees.
            void Gore(string id, float n, float k) => B(id, f =>
            {
                var j = f.Add("Jet", "BloodHaze").Burst(2 * n).Life(0.08f, 0.15f).Speed(4, 9).Size(0.09f * k, 0.13f * k).Grow(0.8f, 1.9f).Cone(6, 0.02f).Drag(8).Stretch(0.018f, 1.25f).Loop(8, 8).Color(C(0.9f, 0.9f, 0.9f, 0.8f), C(1, 1, 1, 0.95f)).Alpha((0, 1), (0.4f, 0.8f), (1, 0)).At(Vector3.forward * 0.17f).Max(80);
                var m = f.Add("Mist", "BloodHaze").Burst(2 + 2 * n, 3 + 2 * n).Life(0.22f, 0.50f).Speed(1f, 6f).Size(0.13f * k, 0.20f * k).Grow(0.7f, 2.5f, 0.25f).Cone(15, 0.03f).Drag(7).Gravity(0.2f).Rot().Loop(8, 8).Color(C(0.8f, 0.8f, 0.8f, 0.5f), C(1, 1, 1, 0.8f)).Alpha((0, 0.9f), (0.1f, 1), (0.45f, 0.45f), (1, 0)).At(Vector3.forward * 0.04f).Max(200);
                var s = f.Add("Specks", "BloodSpeck").Burst(10 * n, 18 * n).Life(0.12f, 0.32f).Speed(2, 8).Size(0.004f, 0.009f).Cone(19, 0.02f).Drag(4).Gravity(1f).Stretch(0.004f, 1).Still(4, 4).Color(C(0.7f, 0.7f, 0.7f), C(1, 1, 1)).Fade(0.6f).Max(400); Tint(f, j, m, s);
            });
            Gore("blood/hit", 1, 1); Gore("blood/head", 1.5f, 1.25f);
            B("blood/entry", f => { var m = f.Add("Puff", "BloodHaze").Burst(2).Life(0.12f, 0.26f).Speed(0.2f, 1.1f).Size(0.12f, 0.17f).Grow(0.6f, 2f, 0.2f).Cone(20).Drag(6).Rot().Loop(8, 8).Color(C(0.9f, 0.9f, 0.9f, 0.85f), C(1, 1, 1, 1f)).Alpha((0, 1), (0.35f, 0.75f), (1, 0)).Max(80); var d = f.Add("Specks", "BloodSpeck").Burst(3, 6).Life(0.12f, 0.28f).Speed(0.8f, 3).Size(0.004f, 0.008f).Cone(35).Drag(3).Gravity(1).Stretch(0.004f, 1).Still(4, 4).Fade(0.6f).Max(120); Tint(f, m, d); });
            B("blood/drops", f => f.Add("Drops", "BloodSpeck").Burst(1).Life(1).Size(0.012f).Gravity(1f).Stretch(0.006f, 1.2f).Still(4, 4).Max(300)); // VfxService gives each its path
        }

        // ---------------------------------------------------------------- casings
        static VfxLibrary.ShellKind[] Shells()
        {
            Material Metal(string n, Color c, float smooth, float metal = 1) => Mat(n, "Universal Render Pipeline/Lit", m => { m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); });
            var brass = Metal("Brass", C(0.78f, 0.56f, 0.26f), 0.68f); var red = Metal("ShellRed", C(0.42f, 0.045f, 0.035f), 0.42f, 0);
            Vector2[] Bottleneck(float r, float len) => new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(r, 0.04f * len), new Vector2(r * 0.86f, 0.06f * len), new Vector2(r * 0.86f, 0.09f * len), new Vector2(r, 0.11f * len), new Vector2(r * 0.96f, 0.74f * len), new Vector2(r * 0.66f, 0.86f * len), new Vector2(r * 0.64f, len), new Vector2(r * 0.56f, len), new Vector2(r * 0.5f, 0.3f * len) };
            Vector2[] Straight(float r, float len) => new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(r, 0.05f * len), new Vector2(r * 0.88f, 0.08f * len), new Vector2(r * 0.97f, 0.12f * len), new Vector2(r * 0.95f, len), new Vector2(r * 0.86f, len), new Vector2(r * 0.8f, 0.2f * len) };
            return new[] { new VfxLibrary.ShellKind { id = "shell/rifle", mesh = Lathe("rifle", Bottleneck(0.0050f, 0.045f)), material = brass }, new VfxLibrary.ShellKind { id = "shell/pistol", mesh = Lathe("pistol", Straight(0.0050f, 0.020f)), material = brass }, new VfxLibrary.ShellKind { id = "shell/sniper", mesh = Lathe("sniper", Bottleneck(0.0075f, 0.070f)), material = brass }, new VfxLibrary.ShellKind { id = "shell/shotgun", mesh = Lathe("shotgun", Straight(0.0102f, 0.068f)), material = red, shotgun = true } };
        }
        static Mesh Lathe(string n, Vector2[] prof, int sides = 12)
        {
            var v = new List<Vector3>(); var t = new List<int>(); foreach (var q in prof) for (var i = 0; i < sides; i++) { var a = i * Mathf.PI * 2 / sides; v.Add(new Vector3(Mathf.Cos(a) * q.x, Mathf.Sin(a) * q.x, q.y - prof[^2].y * 0.5f)); }
            for (var r = 0; r + 1 < prof.Length; r++) for (var i = 0; i < sides; i++) { int a = r * sides + i, b = r * sides + (i + 1) % sides, c = a + sides, d = b + sides; t.AddRange(new[] { a, b, c, b, d, c }); }
            var p = $"{Root}/Meshes/SM_Shell_{n}.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(p); var fresh = !m; if (fresh) m = new Mesh(); m.Clear(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); if (fresh) AssetDatabase.CreateAsset(m, p); else EditorUtility.SetDirty(m); return m;
        }
    }
}
