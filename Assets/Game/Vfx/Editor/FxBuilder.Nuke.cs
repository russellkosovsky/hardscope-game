using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>The killstreak's bomb. The cloud, its light and the wave are NukeBlast; its sheets come from Tools/vfx/nuke (make_nuke.py), which also writes frames.json.</summary>
    public static partial class FxBuilder
    {
        [Serializable] class NukeFilm { public float first = 0, every = 0; public int columns = 0, rows = 0, count = 0, frontColumns = 0, frontRows = 0; public Vector2[] frames = null; }
        /// <summary>Numbers, not colours, in one large sheet: no smaller copies (the cloud is always about as large as its pictures), nothing bleeds in from the far side.</summary>
        static Texture2D Numbers(string n, TextureImporterFormat format)
        {
            var path = $"{Root}/Textures/{n}.png"; if (AssetImporter.GetAtPath(path) is not TextureImporter t) throw new Exception("missing texture " + n);
            var p = t.GetPlatformTextureSettings("Standalone"); if (t.sRGBTexture || t.mipmapEnabled || !p.overridden || p.format != format)
            {
                t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.alphaIsTransparency = false; t.mipmapEnabled = false; t.wrapMode = TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.None; t.maxTextureSize = 4096; p.overridden = true; p.maxTextureSize = 4096; p.format = format; p.compressionQuality = 100; t.SetPlatformTextureSettings(p); t.SaveAndReimport();
            }
            return Tex(n);
        }
        static void Nukes()
        {
            var film = JsonUtility.FromJson<NukeFilm>(File.ReadAllText("Tools/vfx/nuke/frames.json")); var bc7 = TextureImporterFormat.BC7; Color smoke = C(0.33f, 0.295f, 0.27f), dust = C(0.54f, 0.48f, 0.41f); var grain = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Rendering/Textures/T_WorldNoise.png");
            Mat("Nuke", "Hardscope/Fx/Nuke", m => { m.SetTexture("_LightMap", Numbers("T_FxNukeLight", bc7)); m.SetTexture("_HeatMap", Numbers("T_FxNukeHeat", bc7)); m.SetTexture("_MoveMap", Numbers("T_FxNukeMove", TextureImporterFormat.BC5)); m.SetColor("_Smoke", smoke); m.SetColor("_Dust", dust); });
            Mat("NukeFront", "Hardscope/Fx/NukeFront", m => { m.SetTexture("_BaseMap", Numbers("T_FxNukeFront", bc7)); m.SetTexture("_WorldNoise", grain); m.SetColor("_Dust", C(0.66f, 0.59f, 0.50f)); });
            Mat("NukeShock", "Hardscope/Fx/NukeShock", m => { m.SetTexture("_WorldNoise", grain); m.SetColor("_Dust", dust); });
            // The origin lies 900 m from the eye, +Z towards it.
            E("explosion/nuke", 17f, f =>
            {
                var b = f.E.gameObject.AddComponent<NukeBlast>(); b.cloud = M["Nuke"]; b.front = M["NukeFront"]; b.shock = M["NukeShock"]; b.film = new Vector3(film.first, film.every, film.count); b.sheet = new Vector2Int(film.columns, film.rows); b.frontSheet = new Vector2Int(film.frontColumns, film.frontRows); b.frames = film.frames;
                b.line = f.Add("Line", "Puff").Rate(0).Life(0.9f, 1.6f).Drag(1.6f).Grow(0.35f, 1.7f, 0.25f).Dust().Color(C(0.60f, 0.52f, 0.42f, 0.85f)).Alpha((0, 0), (0.06f, 1), (0.5f, 0.7f), (1, 0)).Max(80).Order(7).S;
            });
            // Its shock wave, around the eye when it arrives. +Z is the way it blows.
            var toYou = new Vector3(90, 0, 0); // what a shape sends along its local Y goes along +Z
            E("explosion/nuke_wave", 7f, f =>
            {
                f.Add("Front", "Cloud").Burst(7).Life(0.9f, 1.5f).Speed(44, 58).Size(6.5f, 9f).Wide(2.2f).Grow(0.7f, 1.6f).Edge(34).Drag(0.7f).Rot(-14, 14).Loop(8, 8).Color(C(0.60f, 0.50f, 0.39f, 0.75f), C(0.72f, 0.60f, 0.47f, 0.85f)).Alpha((0, 0), (0.08f, 1), (0.5f, 0.8f), (1, 0)).At(new Vector3(0, 1.5f, -24), toYou).Order(10);
                f.Add("Rush", "Cloud").Burst(5, 5, 0.12f).Life(1.0f, 1.9f).Speed(30, 46).Size(5, 9).Grow(0.7f, 1.7f).Edge(18).Drag(0.8f).Rot().Loop(8, 8).Color(C(0.56f, 0.47f, 0.36f, 0.6f), C(0.70f, 0.58f, 0.45f, 0.75f)).Alpha((0, 0), (0.12f, 1), (0.5f, 0.7f), (1, 0)).At(new Vector3(0, 2.5f, -30), toYou).Order(9);
                f.Add("Grit", "Chip").Burst(150, 150, 0.02f).Life(0.35f, 0.9f).Speed(44, 85).Size(0.012f, 0.05f).Box(new Vector3(15, 7, 14)).Stretch(0.014f).Still(4, 4).Color(C(0.20f, 0.16f, 0.12f), C(0.45f, 0.37f, 0.28f)).At(new Vector3(0, 0.6f, -26)).Order(12);
                f.Add("Scrap", "Chip").Burst(26, 26, 0.05f).Life(0.7f, 1.4f).Speed(24, 46).Size(0.10f, 0.34f).Box(new Vector3(13, 5, 14)).Rot().Spin(-900, 900).Gravity(0.35f).Still(4, 4).Color(C(0.16f, 0.13f, 0.10f), C(0.38f, 0.31f, 0.24f)).At(new Vector3(0, 0.8f, -26)).Order(13);
                f.Add("Embers", "Spark").Burst(50, 50, 0.1f).Life(0.8f, 2.2f).Speed(12, 30).Size(0.01f, 0.03f).Box(new Vector3(18, 8, 10)).Noise(2.5f, 0.5f).Drag(0.6f).Still(4, 4, 9).Fade(0.5f).At(new Vector3(0, 1, -18)).Order(14);
                f.Add("Veil", "Mist").Burst(4, 4, 0.3f).Life(3.5f, 6).Speed(2, 6).Size(12, 18).Grow(0.7f, 1.3f).Box(new Vector3(16, 5, 10)).Rot().Drag(0.4f).Loop(8, 8).Color(C(0.70f, 0.60f, 0.47f, 0.40f)).Alpha((0, 0), (0.15f, 1), (0.6f, 0.8f), (1, 0)).At(new Vector3(0, 1.2f, -8)).Order(11);
                f.Add("Ash", "Chip").Burst(60, 60, 0.8f).Life(3, 5.5f).Speed(0.5f, 2.5f).Size(0.012f, 0.035f).Box(new Vector3(18, 8, 18)).Gravity(0.03f).Noise(0.8f, 0.5f).Rot().Spin(-200, 200).Still(4, 4).Color(C(0.10f, 0.09f, 0.08f), C(0.28f, 0.25f, 0.22f)).Alpha((0, 0), (0.1f, 1), (0.8f, 1), (1, 0)).At(new Vector3(0, 2, -5)).Order(12);
            });
        }

        /// <summary>The flash of the Nuke of Zombies (the rest is NukeRing), and what it leaves of each of the dead (zm/ash, on the trunk of a body that burns away; +Z is the way the wave goes).</summary>
        static void SmallNuke()
        {
            var grain = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Rendering/Textures/T_WorldNoise.png"); Mat("NukeRing", "Hardscope/Fx/NukeRing", m => { m.SetTexture("_WorldNoise", grain); m.SetColor("_Dust", C(0.50f, 0.46f, 0.41f)); });
            E("zm/nuke_breath", 0.8f, f => f.Add("Draw", "Mote").Burst(110).Life(0.22f, 0.32f).Speed(-15, -8).Size(0.003f, 0.007f).Sphere(4.5f).Stretch(0.03f).Still(4, 4, 9).Color(C(0.8f, 0.84f, 0.9f, 0.6f)).Alpha((0, 0), (0.4f, 1), (1, 1)).At(Vector3.up * 1.2f).Order(6)); // what hangs in the air is drawn in
            E("zm/nuke", 7f, f =>
            {
                f.E.lights = new[] { Light(C(1f, 0.93f, 0.80f), 95, 42, 0.45f, 0, Vector3.up * 1.3f), Light(C(1f, 0.62f, 0.30f), 6, 16, 1f, 0.05f, Vector3.up * 0.9f) }; f.E.shake = 1.4f; f.E.shakeRadius = 80;
                var w = new GameObject("Wave"); w.transform.SetParent(f.E.transform, false); var look = w.AddComponent<MeshRenderer>(); look.sharedMaterial = M["NukeRing"]; look.enabled = false; // only carries the material for NukeRing.cs
                // Around the feet, and after the ring what is still in the air.
                f.Add("Skirt", "Skirt").Burst(11, 11, 0.02f).Life(0.7f, 1.2f).Speed(12, 20).Size(0.8f, 1.4f).Grow(0.5f, 1.8f).Circle(0.6f).Drag(2.6f).Rot().Dust().Color(C(0.55f, 0.51f, 0.46f, 0.42f)).Fade(0.1f).At(Vector3.up * 0.4f, Up);
                f.Add("Ash", "Chip").Burst(120, 120, 0.7f).Life(3.5f, 6.5f).Speed(0.1f, 0.6f).Size(0.008f, 0.024f).Box(new Vector3(18, 5, 18)).Gravity(0.035f).Noise(0.5f, 0.4f).Rot().Spin(-220, 220).Still(4, 4).Color(C(0.07f, 0.065f, 0.06f), C(0.26f, 0.24f, 0.22f)).Alpha((0, 0), (0.12f, 1), (0.75f, 1), (1, 0)).At(Vector3.up * 3.2f).Order(5);
                f.Add("Glimmer", "Spark").Burst(46, 46, 0.55f).Life(1.4f, 4f).Speed(0.1f, 0.7f).Size(0.005f, 0.011f).Box(new Vector3(16, 3, 16)).Gravity(-0.012f).Noise(0.9f, 0.5f).Still(4, 4, 9).Alpha((0, 0), (0.1f, 1), (0.6f, 0.7f), (1, 0)).At(Vector3.up * 1.6f).Order(6);
            });
            E("zm/ash", 3.4f, f =>
            {
                var body = new Vector3(0.45f, 0.45f, 1.3f); // lies along the spine
                f.Add("Fire", "FireWisp").Rate(13, 0.7f).Life(0.2f, 0.42f).Speed(0.3f, 1.2f).Size(0.26f, 0.55f).Box(body).Gravity(-0.12f).Rot().Loop(8, 8).Color(C(0.75f, 0.75f, 0.75f)).Alpha((0, 0), (0.2f, 1), (1, 0)).Max(24);
                f.Add("Cloud", "Smoke").Rate(5, 0.9f).Life(0.6f, 1.2f).Speed(0.2f, 0.9f).Size(0.3f, 0.55f).Grow(0.5f, 1.7f).Box(body).Gravity(-0.02f).Drag(1.2f).Rot().Loop(8, 8).Color(C(0.11f, 0.10f, 0.095f, 0.55f)).Alpha((0, 0), (0.15f, 1), (0.5f, 0.6f), (1, 0)).Max(18);
                f.Add("Flakes", "Chip").Rate(95, 1.1f).Life(0.9f, 2.3f).Speed(0.3f, 1.6f).Size(0.010f, 0.040f).Box(body).Gravity(0.03f).Drag(1.2f).Noise(1.5f, 0.8f).Rot().Spin(-420, 420).Still(4, 4).Color(C(0.025f, 0.022f, 0.02f), C(0.13f, 0.12f, 0.11f)).Alpha((0, 0), (0.06f, 1), (0.7f, 1), (1, 0)).Max(110);
                f.Add("Embers", "Spark").Rate(85, 1.05f).Life(0.45f, 1.7f).Speed(0.5f, 2.4f).Size(0.005f, 0.014f).Box(body).Gravity(-0.05f).Drag(1.2f).Noise(2.2f, 0.9f).Still(4, 4, 9).Fade(0.35f).Max(100);
            });
        }
    }
}
