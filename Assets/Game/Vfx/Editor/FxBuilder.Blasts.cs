using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Explosions and thrown grenades. The body of a blast is one card with pictures of simulated gas (Tools/vfx/make_blasts.py, Hardscope/Fx/Burst); round it fly things with depth of their own.
    /// Tinted parts take the colour of the ground they stand on. "explosion/x_ground" is what x tears out of a floor, in the direction of the floor's normal.
    /// </summary>
    public static partial class FxBuilder
    {
        /// <summary>Numbers, not colours, packed so that the picture stays clean (BC7).</summary>
        static void Numbers(string n)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath($"{Root}/Textures/{n}.png"); var mac = t.GetPlatformTextureSettings("Standalone"); if (mac.overridden && !t.sRGBTexture) return;
            t.sRGBTexture = false; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.streamingMipmaps = false; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp; t.anisoLevel = 1; t.maxTextureSize = 4096; mac.overridden = true; mac.maxTextureSize = 4096; mac.format = TextureImporterFormat.BC7; mac.compressionQuality = 100; t.SetPlatformTextureSettings(mac); t.SaveAndReimport();
        }
        /// <summary>sheet: name in make_blasts.py. dense: opacity, eat: how much of it is torn away at the end, rough and fine: strength and number per metre of the grain that is laid over it.</summary>
        static Material Gas(string n, string sheet, Color tint, Color soot, float heat, float dense = 1, float eat = 0.6f, float rough = 0.6f, float fine = 0.5f, float sun = 1.2f, float sky = 1, float through = 1, float soft = 0.6f, float near = 0.8f)
        {
            foreach (var c in new[] { "L", "D", "M" }) Numbers($"T_Fx{sheet}_{c}");
            return Mat(n, "Hardscope/Fx/Burst", m =>
            {
                m.SetTexture("_Light", Tex($"T_Fx{sheet}_L")); m.SetTexture("_Body", Tex($"T_Fx{sheet}_D")); m.SetTexture("_Move", Tex($"T_Fx{sheet}_M")); m.SetTexture("_Grain", Tex("T_FxNoise")); m.SetVector("_Grid", new Vector4(Films[sheet].Columns, Films[sheet].Rows, 0.06f, Films[sheet].Wide)); m.SetColor("_Tint", tint); m.SetColor("_Soot", soot); m.SetFloat("_Heat", heat);
                m.SetFloat("_Dense", dense); m.SetFloat("_Eat", eat); m.SetFloat("_Rough", rough); m.SetFloat("_Fine", fine); m.SetFloat("_Sun", sun); m.SetFloat("_Sky", sky); m.SetFloat("_Through", through); m.SetFloat("_Soft", soft); m.SetFloat("_Near", near);
            });
        }

        static void Blasts()
        {
            var warm = C(1f, 0.62f, 0.30f);
            // A gunship full of fuel.
            void Blast(string id, float s, float smoke, float seconds, float shake, string ball, bool dirt) => E(id, seconds, f =>
            {
                f.E.shake = shake; f.E.shakeRadius = 26 * s; f.E.lights = new[] { Light(warm, 60 * s, 17 * s, 0.34f, 0, Vector3.up * 0.9f) };
                f.Add("Flash", "Blaze").Burst(1).Life(0.06f).Size(6.5f * s).Still(4, 4, 2).Color(C(1f, 0.86f, 0.62f)).At(Vector3.up * 0.5f * s).Order(5);
                f.Add("Ball", ball).Burst(1).Life(0.75f, 0.85f).Speed(0.4f).Size(4.3f * s).Grow(0.55f, 1.12f, 0.12f).SheetFast(5, 5).Rot(-30, 30).Fade(0.72f).At(Vector3.up * 0.9f * s, new Vector3(-90, 0, 0)).Order(2);
                f.Add("Lobes", "BlastB").Burst(5, 7).Life(0.8f, 1.35f).Speed(3.5f * s, 7.5f * s).Size(1.5f * s, 2.5f * s).Grow(0.5f, 1.35f, 0.2f).Hemi(0.35f * s).Drag(5).SheetFast(5, 5).Rot().Fade(0.6f).At(Vector3.up * 0.25f, new Vector3(-90, 0, 0)).Order(1);
                f.Add("Column", "Smoke").Burst(5 * smoke, 7 * smoke, 0.05f).Life(2.2f, 4.2f * smoke).Speed(0.8f * s, 2.6f * s).Size(1.3f * s, 2.3f * s).Grow(0.55f, 2.2f, 0.3f).Cone(24, 0.6f * s).Drag(1.1f).Gravity(-0.045f).Rot().Spin(-12, 12).Loop(8, 8).Color(C(0.34f, 0.31f, 0.28f, 0.5f), C(0.52f, 0.48f, 0.43f, 0.75f)).Alpha((0, 0), (0.10f, 1), (0.4f, 0.7f), (1, 0)).Wind(new Vector3(0.35f, 0, 0.15f)).At(Vector3.up * 0.5f, new Vector3(-90, 0, 0));
                f.Add("Skirt", "Skirt").Burst(16, 20).Life(0.7f, 1.5f).Speed(7 * s, 13 * s).Size(1.0f * s, 1.7f * s).Grow(0.5f, 2.2f, 0.25f).Circle(0.3f * s).Drag(5.5f).Rot().Dust().Color(C(0.62f, 0.57f, 0.50f, 0.30f), C(0.70f, 0.66f, 0.60f, 0.48f)).Alpha((0, 0.6f), (0.1f, 1), (1, 0)).At(Vector3.up * 0.2f, new Vector3(-90, 0, 0));
                f.Add("Ring", "ShockRing").Burst(1).Life(0.22f).Size(11 * s).Grow(0.1f, 1f, 0.6f).Flat().Still(4, 4, 6).Alpha((0, 0.8f), (1, 0)).At(Vector3.up * 0.12f);
                f.Add("Sparks", "Spark").Burst(34, 46).Life(0.25f, 0.95f).Speed(9 * s, 27 * s).Size(0.010f, 0.022f).Hemi(0.2f).Gravity(1f).Drag(1.6f).Stretch(0.018f).Still(4, 4, 1).Color(C(1, 1, 1), C(1f, 0.7f, 0.5f)).Fade(0.5f).At(Vector3.up * 0.2f, new Vector3(-90, 0, 0)).Order(4);
                f.Add("Debris", "Chip").Burst(dirt ? 40 : 24, dirt ? 55 : 34).Life(1.2f, 2.2f).Speed(5 * s, 15 * s).Size(0.02f, 0.09f * s).Hemi(0.3f).Gravity(1.1f).Rot().Spin(-700, 700).Still(4, 4).Color(C(0.22f, 0.20f, 0.18f), C(0.42f, 0.38f, 0.33f)).Alpha((0, 1), (0.9f, 1), (1, 0)).Collide(0.3f, 0.35f).At(Vector3.up * 0.2f, new Vector3(-90, 0, 0));
                f.Add("Embers", "Spark").Burst(10, 16).Life(1f, 2.4f).Speed(1.5f, 5f).Size(0.008f, 0.016f).Hemi(0.6f).Gravity(0.12f).Drag(1.4f).Noise(0.8f, 0.7f).Still(4, 4, 9).Color(C(0.35f, 0.3f, 0.25f)).Alpha((0, 1), (0.6f, 0.6f), (1, 0)).At(Vector3.up * 0.6f, new Vector3(-90, 0, 0));
            });
            Color dirt = C(0.036f, 0.031f, 0.027f), black = C(0.022f, 0.020f, 0.019f);
            Gas("GasFrag", "Frag", C(0.92f, 0.92f, 0.92f), dirt, 22, dense: 1.35f); Gas("GasCrack", "Frag", C(0.9f, 0.9f, 0.9f), C(0.030f, 0.028f, 0.027f), 24, dense: 1.7f, eat: 0.8f); Gas("GasSticky", "Sticky", C(0.55f, 0.55f, 0.55f), black, 20, dense: 1.3f); Gas("GasMortar", "Mortar", C(0.74f, 0.74f, 0.74f), dirt, 20, dense: 1.35f, fine: 0.35f, soft: 1); Gas("GasRoll", "Roll", C(1, 1, 1), dirt, 0, fine: 0.8f, soft: 0.35f, near: 1.8f);
            // Sizes are for a blast radius of 6 m; Explosion() scales the whole by the real one.
            Pb Cloud(Fx f, string sheet, float tall, float slower, Color c, string look = null) => f.Add("Gas", "Gas" + (look ?? sheet)).Burst(1).Gas(Films[sheet], tall, slower).Color(c).Alpha((0, 1), (0.22f, 1), (1, 0)).Wind(new Vector3(0.35f, 0, 0.15f));
            void Flash(Fx f, float size, Color c, float light, float range) { f.E.lights = new[] { Light(warm, light, range, 0.14f, 0, Vector3.up * 0.9f) }; f.Add("Flash", "Blaze").Burst(1).Life(0.034f).Size(size).Still(4, 4, 2).Color(c).At(Vector3.up * 0.3f).Nearer(3); }
            void Sparks(Fx f, float n, float slow, float fast, bool all = false) { var p = f.Add("Sparks", "Spark").Burst(n * 0.8f, n * 1.2f).Life(0.10f, 0.55f).Speed(slow, fast).Size(0.010f, 0.020f).Gravity(1).Drag(3).Stretch(0.016f).Still(4, 4, 1).Color(C(1, 1, 1), C(1f, 0.7f, 0.5f)).Fade(0.5f).At(Vector3.up * 0.1f, Up).Nearer(2); if (all) p.Sphere(0.15f); else p.Hemi(0.15f); }
            void Debris(Fx f, float n, float speed, float size, float cone) => f.Add("Debris", "Chip").Burst(n * 0.8f, n * 1.2f).Life(1.1f, 2.4f).Speed(speed * 0.3f, speed).Size(0.012f, size).Cone(cone, 0.25f).Gravity(1.1f).Rot().Spin(-700, 700).Still(4, 4).Color(C(0.24f, 0.21f, 0.18f), C(0.46f, 0.41f, 0.35f)).Alpha((0, 1), (0.9f, 1), (1, 0)).Collide(0.3f, 0.35f).At(Vector3.up * 0.15f, Up);
            // What races along the floor, away from it on all sides, and what hangs over it afterwards.
            void Floor(string id, float rolls, float tall, float speed, float haze) => B(id + "_ground", f =>
            {
                Pb Ring(string n, float share, float size, float slow, float fast) => f.Add(n, "GasRoll").Burst(rolls * share).Gas(Films["Roll"], tall * size, 0.8f + 0.4f * size).Speed(speed * slow, speed * fast).Circle(0.5f).Drag(4.6f).Color(C(0.8f, 0.8f, 0.8f, 0.75f), C(1, 1, 1)).Alpha((0, 0.5f), (0.06f, 1), (0.3f, 0.9f), (1, 0)).Max(60).Nearer(-0.6f);
                var r = Ring("Ring", 0.55f, 1, 0.65f, 1); var q = Ring("Wake", 0.45f, 1.5f, 0.35f, 0.75f);
                var h = f.Add("Haze", "Mist").Burst(1).Life(4, 5.5f).Speed(0.3f, 0.8f).Size(3.6f * haze, 4.4f * haze).Grow(0.6f, 1.5f, 0.3f).Cone(30, 0.3f).Drag(1.2f).Rot().Spin(-5, 5).Loop(8, 8).Color(C(1, 1, 1, 0.24f), C(1, 1, 1, 0.34f)).Alpha((0, 0), (0.18f, 1), (0.45f, 0.6f), (1, 0)).At(Vector3.forward * 0.9f).Max(24); Tint(f, r, q, h);
            });
            E("explosion/frag", 6f, f => { f.E.shake = 1; f.E.shakeRadius = 26; Flash(f, 5.6f, C(1f, 0.92f, 0.78f), 60, 17); var c = Cloud(f, "Frag", 5.7f, 1, C(0.94f, 0.94f, 0.94f)); Sparks(f, 40, 14, 42); Debris(f, 28, 15, 0.055f, 62); Tint(f, c); }); Floor("explosion/frag", 9, 1.15f, 15, 1);
            // Sharp, black, dense: the same in all directions, because it sticks to walls as well.
            E("explosion/sticky", 6f, f => { f.E.shake = 0.9f; f.E.shakeRadius = 23.4f; Flash(f, 4.4f, C(1f, 0.95f, 0.85f), 54, 15); Cloud(f, "Sticky", 5.4f, 1, C(0.6f, 0.58f, 0.56f)); Sparks(f, 60, 18, 52, true); Debris(f, 20, 17, 0.04f, 80); }); Floor("explosion/sticky", 8, 0.8f, 13, 0.8f);
            // A dry crack: the frag's burst, quicker, darker and denser, over a broad skirt of dust.
            E("explosion/launcher", 5f, f => { f.E.shake = 0.85f; f.E.shakeRadius = 22.1f; Flash(f, 5f, C(1f, 0.95f, 0.85f), 51, 14.5f); var c = Cloud(f, "Frag", 6f, 0.7f, C(0.9f, 0.9f, 0.9f), "Crack"); Sparks(f, 30, 16, 46); Debris(f, 18, 13, 0.04f, 66); Tint(f, c); }); Floor("explosion/launcher", 10, 1.3f, 19, 0.8f);
            // A tall column of earth that rains down again.
            E("explosion/mortar", 9f, f => { f.E.shake = 1.5f; f.E.shakeRadius = 37.7f; Flash(f, 8f, C(1f, 0.90f, 0.74f), 87, 24.6f); var c = Cloud(f, "Mortar", 9f, 1, C(0.9f, 0.9f, 0.9f)); Sparks(f, 50, 18, 50); Debris(f, 60, 19, 0.11f, 26); Tint(f, c); }); Floor("explosion/mortar", 12, 1.7f, 20, 1.5f);
            Blast("explosion/heli", 1.9f, 2.2f, 11f, 1.6f, "BlastA", true);
            B("explosion/ground", f => { var h = f.Add("Haze", "Mist").Burst(4).Life(4, 6.5f).Speed(0.4f, 1.6f).Size(2.6f, 4f).Grow(0.5f, 1.7f, 0.3f).Cone(60, 1.2f).Drag(1.2f).Rot().Spin(-5, 5).Loop(8, 8).Color(C(1, 1, 1, 0.30f), C(1, 1, 1, 0.46f)).Alpha((0, 0), (0.14f, 1), (0.45f, 0.6f), (1, 0)).At(Vector3.forward * 0.5f).Max(40); var p = f.Add("Plume", "Skirt").Burst(9, 12).Life(0.9f, 1.9f).Speed(2, 9).Size(0.7f, 1.3f).Grow(0.5f, 2.2f, 0.3f).Cone(26, 0.3f).Drag(3).Gravity(0.35f).Rot().Dust().Color(C(0.9f, 0.9f, 0.9f, 0.5f), C(1, 1, 1, 0.75f)).Alpha((0, 0.8f), (0.15f, 1), (1, 0)).Max(120); var c = f.Add("Clods", "Chip").Burst(14, 22).Life(0.9f, 1.7f).Speed(4, 11).Size(0.02f, 0.07f).Cone(40, 0.3f).Gravity(1.1f).Rot().Spin(-600, 600).Still(4, 4).Color(C(0.7f, 0.7f, 0.7f), C(1, 1, 1)).Alpha((0, 1), (0.9f, 1), (1, 0)).Collide(0.2f, 0.4f).Max(160); Tint(f, p, c, h); });
            E("grenade/flash", 2.4f, f => { f.E.shake = 0.5f; f.E.shakeRadius = 14; f.E.lights = new[] { Light(C(1f, 0.97f, 0.9f), 120, 22, 0.16f, 0, Vector3.up * 0.4f) }; f.Add("Flash", "Blaze").Burst(1).Life(0.09f).Size(8).Still(4, 4, 2).Color(C(4, 4, 3.8f)).Order(4); f.Add("Star", "White").Burst(1).Life(0.07f).Size(5).Still(4, 4, 3).Color(C(3, 3, 3)).Rot().Order(5); f.Add("Sparks", "White").Burst(26, 34).Life(0.15f, 0.55f).Speed(6, 18).Size(0.01f, 0.02f).Sphere(0.05f).Gravity(1).Drag(2).Stretch(0.02f).Still(4, 4, 1).Fade(0.4f); f.Add("Smoke", "Puff").Burst(7, 9).Life(1f, 2.2f).Speed(1.5f, 5f).Size(0.6f, 1f).Grow(0.5f, 2.2f).Sphere(0.1f).Drag(4).Rot().Dust().Color(C(0.85f, 0.85f, 0.85f, 0.6f)).Alpha((0, 0.6f), (0.1f, 1), (1, 0)); });
            // Thick enough to stop a sight line: overlapping cloud cards from the ground to above head height.
            E("grenade/smoke", 13f, f =>
            {
                f.Add("Jet", "ScreenCurl").Rate(16, 1.4f).Life(0.7f, 1.2f).Speed(2, 4).Size(0.35f, 0.6f).Grow(0.5f, 3).Cone(28, 0.04f).Drag(2.5f).Rot().Loop(8, 8).Color(C(0.86f, 0.87f, 0.87f, 0.6f)).Fade().At(Vector3.up * 0.1f, new Vector3(-90, 0, 0));
                f.Add("Body", "Screen").Rate(13, 1.4f).Life(8.6f, 10.4f).Speed(1.0f, 4.0f).Size(3.9f, 5.2f).Grow(0.35f, 1.2f, 0.14f).Hemi(0.35f).Drag(1.9f).Gravity(-0.0035f).Rot().Spin(-7, 7).Loop(8, 8).Color(C(0.74f, 0.75f, 0.76f, 0.92f), C(0.90f, 0.91f, 0.91f, 1f)).Alpha((0, 0), (0.05f, 0.9f), (0.12f, 1), (0.84f, 1), (1, 0)).Noise(0.22f, 0.25f).At(Vector3.up * 0.4f, new Vector3(-90, 0, 0)).Max(80);
                f.Add("Edge", "ScreenCurl").Rate(3, 3f).Life(7, 9f).Speed(1.5f, 3.4f).Size(3f, 4.2f).Grow(0.4f, 1.5f).Hemi(0.8f).Drag(1.2f).Rot().Spin(-9, 9).Loop(8, 8).Color(C(0.85f, 0.86f, 0.86f, 0.5f)).Alpha((0, 0), (0.12f, 1), (0.75f, 1), (1, 0)).At(Vector3.up * 0.7f, new Vector3(-90, 0, 0)).Max(40);
            });
        }
    }
}
