using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// The other two nights of the secret (ZmEra). 1814: the same house, but the sky is red with the burning city, fire stands in the windows of the south front and on the roof and lights lawn and snow. Dawn: a pale morning.
    /// The lightmaps stay those of the gala, so all of this is real light, only on while its night lasts. The city's glow comes from where the moon was: its baked shadows stay true.
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        static void Era(Light moon)
        {
            var e = new GameObject("Era").AddComponent<ZmEra>(); e.transform.SetParent(k.Root, false); e.sunLight = moon; var at = moon.transform.eulerAngles; e.now = new ZmEra.Look { skybox = RenderSettings.skybox, sunIntensity = moon.intensity, sun = moon.color, sunEuler = at };
            var flame = new Color(1f, 0.44f, 0.14f);
            Material SkyOf(string n, Color zenith, Color horizon, Color dark, Color lit, Color moonDisc, float cover, float wind, float exposure) { var m = PropBuilder.Load(Dir("Materials"), n, "Hardscope/Blackridge/StormSky"); m.CopyPropertiesFromMaterial(RenderSettings.skybox); m.SetColor("_Zenith", zenith); m.SetColor("_Horizon", horizon); m.SetColor("_CloudDark", dark); m.SetColor("_CloudLit", lit); m.SetColor("_MoonColor", moonDisc); m.SetFloat("_Cover", cover); m.SetVector("_Wind", new Vector4(wind, wind * 0.3f, 0, 0)); m.SetFloat("_Exposure", exposure); EditorUtility.SetDirty(m); return m; }
            var burning = SkyOf("M_Sky1814", new Color(0.045f, 0.012f, 0.008f), new Color(0.62f, 0.17f, 0.045f), new Color(0.085f, 0.022f, 0.012f), new Color(0.95f, 0.30f, 0.09f), new Color(0.5f, 0.16f, 0.06f), 0.74f, 0.05f, 1.5f); var morning = SkyOf("M_SkyDawn", new Color(0.16f, 0.27f, 0.46f), new Color(0.95f, 0.66f, 0.46f), new Color(0.34f, 0.34f, 0.42f), new Color(1.0f, 0.78f, 0.62f), new Color(0.3f, 0.3f, 0.3f), 0.40f, 0.004f, 1.25f);
            Volume Mood(string n) { var v = new GameObject(n).AddComponent<Volume>(); v.transform.SetParent(e.transform, false); v.isGlobal = true; v.priority = 10; v.weight = 0; v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"Assets/Game/Rendering/Looks/{n}.asset"); return v; }

            var root = new GameObject("Fire_1814").transform; root.SetParent(e.transform, false); k.Under(root); GameObject Fx(string n, Vector3 p, float s) { var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Vfx/Prefabs/{n}.prefab"), root); g.transform.position = p; g.transform.localScale = Vector3.one * s; foreach (var l in g.GetComponentsInChildren<Light>()) l.enabled = false; return g; }
            // Every window of the south front glows; in some of them stands the fire itself
            var glow = new Shape(); var hot = Lit("H_Fire1814", flame * 5.5f); var i = 0; foreach (var (f, c, plus, minus, wall, oval) in Openings()) { if (c.Kind is not (Gap.Glass or Gap.Broken) || f.O.z > -10 || Mathf.Abs(f.O.x) > XH || f.O.y < -0.5f) continue; var into = plus == mOut ? -f.N : f.N; var p = f.O + into * (f.H + 0.12f); var r = f.R * (c.W / 2 - 0.02f); float y0 = c.Kind == Gap.Broken ? c.Sill + Sash + Bar : c.Sill, y1 = c.Top; glow.Flat(hot, p - r + Vector3.up * y0, p + r + Vector3.up * y0, p + r + Vector3.up * y1, p - r + Vector3.up * y1, -into); if (i++ % 3 == 1) Fx("P_fire_large", f.O - into * 0.1f + Vector3.up * (c.Sill + 0.1f), 0.8f); }
            OldWall(flame, glow, hot, Fx); var pane = glow.Emit("Fire_Windows", null, 0); if (pane) { GameObjectUtility.SetStaticEditorFlags(pane, 0); pane.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
            foreach (var x in new[] { -19f, -10.5f, -3f, 6f, 13f, 21f }) Fx("P_fire_large", new Vector3(x, Roof + 1.1f, -9.4f), 2.6f);
            void Fire(float x, float y, float z, float i0, float r, float amount = 0.55f, bool shadow = false) { var t = new GameObject("Fire").transform; k.Adopt(t.gameObject); t.position = new Vector3(x, y, z); var back = root; k.Under(t); k.Lamp("Light", t.position, flame, i0, r, Live, LightType.Point, null, 90, shadow); k.Under(back); Flame(t, amount); }
            foreach (var x in new[] { -20f, -11.6f, 11.6f, 20f }) Fire(x, 2.2f, -15.8f, 16, 17); Fire(0, 3.4f, -19.4f, 16, 18); foreach (var x in new[] { -15f, 0f, 15f }) Fire(x, Roof + 3.4f, -17.4f, 60, 36, 0.4f); // the roof, far over the lawn
            // What burns at the edges of the lawn: the fight needs light from below as well
            foreach (var (x, z) in new[] { (-23f, -22f), (23.4f, -26f), (-22.6f, -45f), (22.6f, -46.4f), (0f, -48.6f) }) { Fx("P_fire_large", new Vector3(x, Low, z), 1.1f); Fire(x, Low + 1.5f, z, 34, 17); }
            e.then = new ZmEra.Look { show = new[] { root.gameObject }, skybox = burning, sunIntensity = 1.7f, sun = new Color(1f, 0.46f, 0.20f), sunEuler = at, sky = new Color(0.30f, 0.10f, 0.05f), horizon = new Color(0.42f, 0.15f, 0.06f), ground = new Color(0.16f, 0.06f, 0.04f), volume = Mood("Look_WhiteHouse1814") };
            e.dawn = new ZmEra.Look { skybox = morning, sunIntensity = 2.6f, sun = new Color(1f, 0.80f, 0.60f), sunEuler = at, sky = new Color(0.42f, 0.48f, 0.60f), horizon = new Color(0.62f, 0.52f, 0.46f), ground = new Color(0.30f, 0.30f, 0.32f), volume = Mood("Look_WhiteHouseDawn") }; root.gameObject.SetActive(false); Nights(e);
        }
        /// <summary>In 1814 no shell has struck yet: over the hole in the south front lies a piece of whole wall with a window like its neighbours, and fire stands in it.</summary>
        static void OldWall(Color flame, Shape glow, Material hot, System.Func<string, Vector3, float, GameObject> fx)
        {
            var all = Openings().Where(o => !o.oval && o.f.O.z < -10 && Mathf.Abs(o.f.O.x) < XH && o.f.O.y > -0.5f).ToArray(); foreach (var (f, c, plus, _, _, _) in all.Where(o => o.c.Kind == Gap.Breach))
            {
                var near = all.Where(o => o.c.Kind is Gap.Glass or Gap.Broken && Mathf.Abs(o.f.O.y - f.O.y) < 0.1f).OrderBy(o => Mathf.Abs(o.f.O.x - f.O.x)).Select(o => o.c).ToArray(); if (near.Length == 0) continue; var like = near[0]; var n = plus == mOut ? f.N : -f.N; var face = f.O + n * (f.H + 0.025f); float w = like.W / 2, y0 = like.Sill, y1 = like.Top, W = c.W / 2 + 0.75f, lo = Mathf.Max(0.05f, c.Sill - 0.7f), hi = c.Top + 0.7f; var s = new Shape(); Vector3 V(float x, float y, float d = 0) => face + f.R * x + Vector3.up * y + n * d;
                foreach (var (a, b, l, h) in new[] { (-W, -w, lo, hi), (w, W, lo, hi), (-w, w, lo, y0), (-w, w, y1, hi) }) if (h > l) s.Flat(mOut, V(a, l), V(b, l), V(b, h), V(a, h), n); foreach (var (a, b, l, h, away) in new[] { (-W, -W, lo, hi, -f.R), (W, W, lo, hi, f.R) }) s.Flat(mOut, V(a, l), V(b, l, -0.03f), V(b, h, -0.03f), V(a, h), away); s.Emit("OldWall_1814", null, 0);
                glow.Flat(hot, V(-w, y0, -0.02f), V(w, y0, -0.02f), V(w, y1, -0.02f), V(-w, y1, -0.02f), n); var q = Quaternion.LookRotation(n); var bar = Own("WoodBurnt", SurfaceType.Wood); void Bar(float x, float y, float bw, float bh, float d, Material m) => Part(m, V(x, y, d / 2 - 0.01f), new Vector3(bw, bh, d), q); foreach (var e in new[] { -1, 1 }) { Bar(e * w, (y0 + y1) / 2, 0.14f, y1 - y0 + 0.2f, 0.07f, mOut); Bar(e * w * 0.34f, (y0 + y1) / 2, 0.03f, y1 - y0, 0.03f, bar); } Bar(0, y0 - 0.06f, w * 2 + 0.4f, 0.12f, 0.16f, mOut); Bar(0, y1 + 0.09f, w * 2 + 0.34f, 0.18f, 0.12f, mOut); for (var i = 1; i < 4; i++) Bar(0, Mathf.Lerp(y0, y1, i / 4f), w * 2, i == 2 ? 0.05f : 0.03f, 0.03f, bar); Flush("OldWall_Window_1814", false, 0.004f);
                fx("P_fire_large", V(0, y0 + 0.1f, 0.05f), 0.8f);
            }
        }
        /// <summary>For pictures without a running game: puts the scene into one of the nights.</summary>
        public static void Preview(ZmEra.Era to)
        {
            var e = Object_<ZmEra>(); if (!e) return; var l = to == ZmEra.Era.Then ? e.then : to == ZmEra.Era.Dawn ? e.dawn : e.now; foreach (var o in new[] { e.now, e.then, e.dawn }) { foreach (var g in o.show) if (g) g.SetActive(System.Array.IndexOf(l.show, g) >= 0); /* much stands there tonight and in the morning: by list it went out again, and the check after pictures of 1814 ran without wreck and sandbags */ if (o.volume) o.volume.weight = o == l ? 1 : 0; } if (l.skybox) RenderSettings.skybox = l.skybox; e.sunLight.intensity = l.sunIntensity; e.sunLight.color = l.sun; foreach (var p in e.GetComponentsInChildren<ParticleSystem>()) p.Simulate(3, false, true);
        }
        static T Object_<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include).FirstOrDefault();
    }
}
