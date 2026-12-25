using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Three weeks after the end, a winter night: the moon low and grey in the south-west behind cloud, orange at the horizon where the city burns. Inside darkness with pools of light: barrels, embers, a flare, shafts through broken ceilings. The power brings back a few lamps, half of them with a bad contact, and never comfort.
    /// Candles, moon through the windows and the red lamps of the bunker are baked; each has a small live share for glints. Everything that wakes with the power is live and hangs under a ZmPowerLight marker.
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        static readonly Color MoonC = new(0.70f, 0.82f, 1f), Candle = new(1f, 0.74f, 0.45f), Bulb = new(1f, 0.79f, 0.52f), Office = new(1f, 0.94f, 0.84f), TubeC = new(0.86f, 0.97f, 1f), RedC = new(1f, 0.10f, 0.05f), Exit = new(0.35f, 1f, 0.55f), EmberC = new(1f, 0.42f, 0.14f);
        const LightmapBakeType Baked = LightmapBakeType.Baked, Live = LightmapBakeType.Realtime;

        static void Lighting()
        {
            var moon = k.Sun(33, 32, MoonC, 0.62f); moon.shadowStrength = 1; Sky(moon); k.Look("Look_WhiteHouse"); Fog();
            WindowLight(); Candles(); GunLamps(); PowerLamps(); Emergency(); Asked(); Era(moon); Reflections();
        }

        static void Sky(Light moon)
        {
            var m = PropBuilder.Load(Dir("Materials"), "M_NightSky", "Hardscope/Blackridge/StormSky"); m.SetTexture("_Noise", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Rendering/Textures/T_WorldNoise.png")); m.SetTexture("_Masks", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Maps/Blackridge/Shaders/T_AsylumMasks.png")); m.SetVector("_MoonDir", -moon.transform.forward); m.SetFloat("_Exposure", 1.5f); m.SetFloat("_Cover", 0.66f); m.SetVector("_Wind", new Vector4(0.006f, 0.002f, 0, 0));
            m.SetColor("_Zenith", new Color(0.012f, 0.016f, 0.026f)); m.SetColor("_Horizon", new Color(0.150f, 0.072f, 0.036f)); m.SetColor("_CloudDark", new Color(0.026f, 0.026f, 0.031f)); m.SetColor("_CloudLit", new Color(0.22f, 0.24f, 0.28f)); EditorUtility.SetDirty(m); RenderSettings.skybox = m; RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = 1; RenderSettings.fog = false;
        }

        /// <summary>Density field for the haze, one voxel a metre, repeats after 128 m: mist on the lawn, hardly anything in the rooms, damp in the tunnel.</summary>
        static void Fog()
        {
            const int n = 128; var px = new byte[n * n * n]; float Noise(float x, float y, float z, float f) => (Mathf.PerlinNoise(x * f + 40, z * f + y * f * 0.7f + 40) + Mathf.PerlinNoise(z * f + 90, y * f * 1.3f + x * f + 13)) * 0.5f;
            bool In(Vector3 p, float x0, float x1, float y0, float y1, float z0, float z1) => p.x > x0 && p.x < x1 && p.y > y0 && p.y < y1 && p.z > z0 && p.z < z1;
            for (var z = 0; z < n; z++) for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
                    {
                        float W(int i) => i + 0.5f >= n / 2f ? i + 0.5f - n : i + 0.5f; var p = new Vector3(W(x), W(y), W(z)); float d;
                        if (p.y < -1.6f && p.y > -7) d = 0.30f + 0.30f * Mathf.Exp(-(p.y - Deep) / 0.7f) * Mathf.Lerp(0.5f, 1.4f, Noise(p.x, p.y, p.z, 0.2f)); else if (In(p, -24, 24, -1, 9.6f, -11, 11) || In(p, -63, -40, -2, 3, -13, 9) || In(p, 24, 58, -2, 3, -8, 13)) d = 0.13f;
                        else { var ground = Mathf.Max(0, p.y - Low); if (p.y < -4) ground = 0; d = 0.75f * Mathf.Exp(-ground / 1.1f) * Mathf.Lerp(0.2f, 1.5f, Mathf.SmoothStep(0.3f, 0.72f, Noise(p.x, p.y, p.z, 0.11f))) + 0.22f * Mathf.Exp(-ground / 10f); }
                        px[x + n * (y + n * z)] = (byte)Mathf.Clamp(Mathf.RoundToInt(d * 170), 0, 255);
                    }
            var path = Dir("Textures") + "/T_WhiteHouseFog.asset"; var tex = AssetDatabase.LoadAssetAtPath<Texture3D>(path); if (!tex) { tex = new Texture3D(n, n, n, TextureFormat.R8, false); AssetDatabase.CreateAsset(tex, path); } tex.wrapMode = TextureWrapMode.Repeat; tex.filterMode = FilterMode.Trilinear; tex.SetPixelData(px, 0); tex.Apply(false); EditorUtility.SetDirty(tex);
            var pp = Art + "Materials/Fog_WhiteHouse.asset"; AssetDatabase.DeleteAsset(pp); var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, pp); var f = prof.Add<FogVolumeComponent>(); f.name = nameof(FogVolumeComponent); AssetDatabase.AddObjectToAsset(f, prof);
            f.volumetricFogDensityMode.Override(VolumetricFogDensityMode.Texture); f.volumetricFogDensityTexture.Override(tex); f.volumetricFogDensityTextureTiling.Override(1f / n); f.volumetricFogDensity.Override(0.055f); f.anisotropy.Override(0.45f); var pvo = prof.Add<ProbeVolumesOptions>(); pvo.name = nameof(ProbeVolumesOptions); AssetDatabase.AddObjectToAsset(pvo, prof); pvo.normalBias.Override(0.38f); pvo.viewBias.Override(0.12f); pvo.leakReductionMode.Override(APVLeakReductionMode.Quality); EditorUtility.SetDirty(prof);
            var v = new GameObject("Fog").AddComponent<Volume>(); v.transform.SetParent(k.Root, false); v.isGlobal = true; v.priority = 5; v.sharedProfile = prof;
        }

        /// <summary>The night sky's own light, one baked area light in every window that leads outside; more of it where the moon and the snow are.</summary>
        static void WindowLight()
        {
            k.Group("Window_Light"); foreach (var (f, c, plus, minus, _, _) in Openings()) { if (c.Kind is not (Gap.Glass or Gap.Broken or Gap.Breach) || plus == mOut == (minus == mOut)) continue; var into = plus == mOut ? -f.N : f.N; var south = into.z > 0.5f || into.x > 0.5f; var l = k.Lamp("Window", f.O + Vector3.up * (c.Sill + c.H / 2) + into * (f.H + 0.05f), MoonC, (south ? 3.4f : 2f) * (c.Kind == Gap.Breach ? 1.6f : 1), 15, Baked, LightType.Rectangle, into); l.areaSize = new Vector2(c.W * 0.92f, c.H * 0.95f); }
            // and through the holes in the roofs
            foreach (var (r, y) in new[] { (HoleRoof, WingRoof), (HoleColonnade, WingRoof), (HolePantry, StateCeil) }) { var l = k.Lamp("Window", new Vector3(r.center.x, y - 0.1f, r.center.y), MoonC, 7, 15, Baked, LightType.Rectangle, Vector3.down); l.areaSize = r.size; }
        }

        // ================================================================ fixtures
        static void Shine(Transform under, Vector3 at, float size, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = "Bulb"; g.transform.SetParent(under, false); g.transform.position = at; g.transform.localScale = Vector3.one * size; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(g, 0); }
        /// <summary>Set it while a lamp of the power is built: its marker then says when it comes on (ZmPowerGrid.Tell), and lamps with the same line share a relay.</summary>
        static (string line, string when) _told;
        static Transform LampHome(bool power) { var n = power ? "Lamps_Power" : "Lamps"; var h = k.Root.Find(n); return k.Under(h ? h : k.Group(n)); }
        /// <summary>Everything built inside belongs to one lamp: power = it sleeps until the breaker is thrown.</summary>
        static void Unit(string n, Vector3 at, bool power, System.Action<Transform> build)
        {
            var home = LampHome(power); var t = power ? k.Marker(MarkerType.ZmPowerLight, at, 0, _told.line ?? "", "", _told.when ?? "").transform : new GameObject(n).transform; if (!power) { k.Adopt(t.gameObject); t.position = at; } k.Under(t); build(t); foreach (var r in t.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; if (r is MeshRenderer m) m.receiveGI = ReceiveGI.LightProbes; } foreach (var g in t.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(g.gameObject, 0); k.Under(home);
        }
        static void Flame(Transform t, float amount = 0.5f) { var x = t.gameObject.AddComponent<LampFlicker>(); x.kind = LampFlicker.Kind.Fire; x.amount = amount; x.glow = System.Array.Empty<Renderer>(); }

        /// <summary>The same thing with its bulbs or candles out.</summary>
        static void Out(GameObject g) { var off = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/M_BulbOff.mat"); foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m && (m.name.StartsWith("M_Glow") || m.name.StartsWith("M_H_Glow")) ? off : m).ToArray(); }
        static float Luck(float x, float y, float z) { var v = Mathf.Sin(x * 12.99f + y * 37.7f + z * 78.23f) * 43758.55f; return v - Mathf.Floor(v); }
        /// <summary>Two candles on the wall, 1.95 m above y. Baked with true shadows; live = also a small breathing light.</summary>
        static void Sconce(float x, float y, float z, float yaw, bool live, float i = 2.6f)
        {
            var q = Quaternion.Euler(0, yaw, 0); var at = new Vector3(x, y + 1.95f, z); var flame = at + q * new Vector3(0, 0.22f, 0.2f); LampHome(false); k.Lamp("Candle_Baked", flame + q * new Vector3(0, 0.05f, 0.1f), Candle, i, 9, Baked);
            Unit("Sconce", at, false, t =>
            {
                k.Prop("SconceState", at, yaw, 1, false);
                if (live) { k.Lamp("Light", flame, Candle, i * 0.35f, 4.5f, Live, LightType.Point, null, 90, false); Flame(t); }
            });
        }
        /// <summary>Something that hangs from the ceiling at y, with its lamp. One in three hangs dead and askew, one in three has a bad contact. fate 0 to 1 settles it: under 0.34 dead, under 0.62 unsteady.</summary>
        static void Hanging(string prop, float x, float y, float z, float i, float r, float down, bool power = true, bool shadows = false, float fate = -1)
        {
            if (fate < 0) fate = Luck(x, y, z); if (fate < 0.34f) { Unit(prop + "_Dead", new Vector3(x, y, z), false, _ => { var g = Hung(prop, x, y, z); g.transform.RotateAround(new Vector3(x, y, z), Quaternion.Euler(0, x * 50, 0) * Vector3.right, Mathf.Lerp(7, 17, Luck(y, x, z))); Out(g); }); return; }
            Unit(prop, new Vector3(x, y - down, z), power, t => { Hung(prop, x, y, z); k.Lamp("Light", new Vector3(x, y - down, z), Bulb, i * 0.8f, r, Live, LightType.Point, null, 90, shadows); if (fate < 0.62f) t.GetChild(0).RotateAround(new Vector3(x, y, z), Quaternion.Euler(0, x * 50, 0) * Vector3.right, 6); if (fate < 0.62f) Bad(t, fate < 0.48f ? LampFlicker.Kind.FluorescentStutter : LampFlicker.Kind.SodiumHum); });
        }
        /// <summary>A sconce without light; some hang askew, some have been torn off.</summary>
        static void DeadSconce(float x, float y, float z, float yaw) { var a = Luck(z, x, y); if (a < 0.8f) Unit("Sconce_Dead", new Vector3(x, y + 1.95f, z), false, _ => Out(k.Prop("SconceState", new Vector3(x, y + 1.95f, z), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, a < 0.4f ? 38 * (a < 0.2f ? 1 : -1) : 0), 1, false))); }
        /// <summary>Its highest point at the ceiling, whatever its origin is.</summary>
        static GameObject Hung(string prop, float x, float y, float z) { var g = k.Prop(prop, new Vector3(x, y, z), 0, 1, false); var top = g.GetComponentsInChildren<Renderer>().Max(o => o.bounds.max.y); g.transform.position += Vector3.up * (y + 0.01f - top); return g; }
        static void Bad(Transform t, LampFlicker.Kind kind) { var f = t.gameObject.AddComponent<LampFlicker>(); f.kind = kind; f.amount = kind == LampFlicker.Kind.Dying ? 0.9f : 0.7f; f.glow = t.GetComponentsInChildren<Renderer>().Where(o => o.sharedMaterials.Any(m => m && m.name.Contains("Glow"))).ToArray(); }
        /// <summary>big = the crystal ones of the state rooms.</summary>
        static void Chandelier(float x, float y, float z, bool big, float i, float r, bool shadows = false, float fate = -1) => Hanging(big ? "ChandelierState" : "ChandelierSmall", x, y, z, i * 0.6f, r, big ? 1.35f : 0.85f, true, shadows, fate);
        /// <summary>The light of the chandelier that can fall (marker "chandelier" in .Gameplay): only the light, in the middle of its arms. The chandelier itself is hung by ZmTrap, which finds this lamp above its floor and takes it down and up with it; with one of ours here as well two of them hung in each other.</summary>
        static void TrapLamp(float x, float ceiling, float z) { var at = new Vector3(x, ceiling - 1.95f, z); Unit("Chandelier_Light", at, true, t => k.Lamp("Light", at, Bulb, 19.2f, 13, Live, LightType.Point, null, 90, true)); }
        /// <summary>A flat lamp in an office ceiling, or a tube below ground.</summary>
        static void Panel(float x, float y, float z, float i, float r, bool power, Color c, bool tube = false, float yaw = 0, float fate = -1)
        {
            var at = new Vector3(x, y, z); if (!power) fate = 1; else if (fate < 0) fate = Luck(x, y, z); if (!power) { LampHome(false); k.Lamp("Baked", at + Vector3.down * 0.25f, c, i * 0.8f, r, Baked); }
            if (fate < 0.3f) { Unit("Lamp_Dead", at, false, t => { var q0 = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, 24); if (tube) Out(k.Prop("TubeCaged", at + Vector3.down * 0.28f, q0, 1, false)); else Part(mSteel, at + Vector3.down * 0.26f, new Vector3(1.2f, 0.05f, 0.6f), q0); Flush("Panel", false, 0.002f); }); return; }
            Unit(tube ? "Tube" : "Panel", at, power, t =>
            {
                var q = Quaternion.Euler(0, yaw, 0); if (tube) k.Prop("TubeCaged", at, yaw, 1, false);
                else { var s = new Vector3(1.15f, 0.02f, 0.55f); Part(mSteel, at + Vector3.down * 0.02f, new Vector3(s.x + 0.06f, 0.04f, s.z + 0.06f), q); Part(mGlowOffice, at + Vector3.down * 0.045f, s, q); Flush("Panel", false, 0.002f); }
                k.Lamp("Light", at + Vector3.down * 0.3f, c, power ? i * 0.7f : i * 0.25f, power ? r : Mathf.Min(r, 5), Live, LightType.Spot, Vector3.down, 170, false) /* a point lamp here lit the storey above through its floor */; if (fate < 0.55f) Bad(t, fate < 0.42f ? LampFlicker.Kind.FluorescentStutter : LampFlicker.Kind.Dying);
            });
        }
        /// <summary>Lamps on batteries: red in the bunker, green over the ways out.</summary>
        static void Battery(float x, float y, float z, float yaw, Color c, Material glow, float i, float r, LampFlicker.Kind? habit = null)
        {
            var q = Quaternion.Euler(0, yaw, 0); var at = new Vector3(x, y, z); LampHome(false); if (habit == null) k.Lamp("Battery_Baked", at + q * new Vector3(0, -0.05f, 0.25f), c, i, r, Baked);
            Unit("Battery", at, false, t =>
            {
                Part(mSteel, at + q * new Vector3(0, 0, 0.03f), new Vector3(0.34f, 0.18f, 0.06f), q); Part(glow, at + q * new Vector3(0, 0, 0.065f), new Vector3(0.28f, 0.12f, 0.02f), q); Flush("Battery", false, 0.002f); k.Lamp("Light", at + q * new Vector3(0, -0.05f, 0.3f), c, habit == null ? i * 0.3f : i, habit == null ? 4 : r, Live, LightType.Point, null, 90, false);
                if (habit is { } h) { var f = t.gameObject.AddComponent<LampFlicker>(); f.kind = h; f.amount = 0.8f; f.glow = t.GetComponentsInChildren<Renderer>().Where(o => o.sharedMaterial == glow).ToArray(); }
            });
        }

        // ================================================================ where they are
        /// <summary>A light that burns all night: a baked share with true shadows, and a live one that breathes.</summary>
        static void Glow(float x, float y, float z, Color c, float baked, float br, float live, float lr, LampFlicker.Kind? habit = LampFlicker.Kind.Fire, bool shadows = false)
        {
            var p = new Vector3(x, y, z); LampHome(false); if (baked > 0) k.Lamp("Night_Baked", p, c, baked, br, Baked); if (live <= 0) return; Unit("Night", p, false, t => { k.Lamp("Light", p, c, live, lr, Live, LightType.Point, null, 90, shadows); if (habit == LampFlicker.Kind.Fire) Flame(t, 0.75f); else if (habit is { } h) Bad(t, h); });
        }
        /// <summary>A shaft of moon through a hole overhead, seen in the haze.</summary>
        static void Shaft(float x, float y, float z, float baked, float live, float angle, float range, Vector3? dir = null)
        {
            var p = new Vector3(x, y, z); var d = dir ?? Vector3.down; LampHome(false); k.Lamp("Shaft_Baked", p, MoonC, baked, range, Baked, LightType.Spot, d, angle); if (dir == null && HasDread("MoonShaft") && y > 8) live *= 0.35f; /* whscare's MoonShaft brings its own */ if (live <= 0) return; Unit("Shaft", p, false, _ => k.Lamp("Light", p, MoonC, live, range, Live, LightType.Spot, d, dir == null && y > 8 ? Mathf.Min(angle, 26) : angle, false));
        }
        /// <summary>
        /// What burns before the power comes, room by room after S/briefs/WH_LOOK.md: one key light from one side, neighbours never in the same colour, a third of the walls near black. Barrels bring their own fire (Ruin), here only what they throw into the room for good.
        /// </summary>
        static void Candles()
        {
            var fire = new Color(1f, 0.55f, 0.24f); var red = new Color(1f, 0.13f, 0.07f); var amber = new Color(1f, 0.58f, 0.2f); foreach (var (x, y, z, i) in Barrels) { LampHome(false); k.Lamp("Barrel_Baked", new Vector3(x, y + 1.25f, z), fire, HasDread("BarrelFire") ? i * 0.35f : i, 12, Baked); if (!HasDread("BarrelFire")) StandInFire(x, y, z, fire); }
            // Cross Hall: a flood lamp on its stand behind the sandbags (dhouse: FloodStand at 9.1, -0.35), hard and white, on a battery. Blue Room: six candles between the beds
            var flood = new Vector3(8.9f, 1.86f, -0.35f); var down = new Vector3(-1, -0.085f, 0.045f).normalized; LampHome(false); k.Lamp("Flood_Baked", flood, Office, 130, 34, Baked, LightType.Spot, down, 62); Unit("Flood", flood, false, t => { foreach (var e in new[] { -0.2f, 0.2f }) Shine(t, flood + new Vector3(0.05f, 0, e), 0.15f, mGlowOffice); k.Lamp("Light", flood, Office, 95, 30, Live, LightType.Spot, down, 52, true); });
            // Red Room: embers in the hearth. Pantry: a cold shaft. East Room: the moon through the broken ceiling. Green Room: chemical sticks on the floor
            Glow(-13.6f, 0.2f, -7.6f, new Color(1f, 0.38f, 0.13f), 3, 6, 1.2f, 4); Glow(-12f, 0.32f, -7.6f, new Color(1f, 0.38f, 0.13f), 10, 12, 2.2f, 7); Glow(-10, 1.7f, -9.7f, MoonC, 2.4f, 9, 0, 0); Shaft(-20.4f, 8.9f, 7.2f, 150, 110, 30, 13); Shaft(20.1f, 9f, -3.7f, 100, 110, 36, 13); Glow(7.7f, 0.25f, -2.8f, new Color(0.62f, 1f, 0.66f), 2f, 6, 0, 0) /* pale and weak, or the dead who stand here are green all over */; Glow(9.8f, 1.7f, -9.6f, MoonC, 5f, 11, 0, 0); Glow(-3.85f, 0.45f, -5.9f, Candle, 5, 8, 1.6f, 5);
            // One weak cold fill low at the far side of the dark rooms, so that a dark suit stands out against floor and wall at 10 to 20 m (measure: S/whlook/lum.py, mean of 30 to 60 in the band where the dead stand)
            LampHome(false); foreach (var (x, y, z, i, r) in new[] {
                // Entrance Hall, east side. Cross Hall. East Room: its south and east side, between shaft and barrel
                (5.4f, 1.2f, 5.4f, 3f, 8f), (-10f, 1.2f, 0.5f, 3.2f, 8f), (-2f, 1.2f, 0.5f, 2.4f, 8f), (22.6f, 1.3f, -8.6f, 3.6f, 9f), (22.4f, 1.3f, 3.4f, 3f, 9f), (16f, 1.3f, -8.8f, 2f, 8f),
                // Blue Room. State Dining Room, the wall with the numbers. Pantry
                (3.4f, 1.2f, -9.4f, 5.4f, 9f), (-3f, 1.2f, -3.8f, 3f, 8f), (-21.6f, 1.2f, -1.4f, 1.8f, 7f), (-16.4f, 1.2f, 3.2f, 2.5f, 7f),
                // Grand Staircase, below, landing, above
                (8.8f, 1.5f, 7f, 5.4f, 9f), (12.2f, 4f, 6.4f, 4.4f, 9f), (8.8f, 4.2f, 9.8f, 4f, 8f), (12.2f, Up + 1.5f, 3.3f, 4.2f, 7f),
                // Centre Hall from west to east, stronger in its middle and at the stairs
                (-9f, Up + 1.3f, -0.9f, 3.8f, 7f), (0f, Up + 1.3f, 0.3f, 4.2f, 7.5f), (5f, Up + 1.3f, 1f, 2.4f, 7f), (9f, Up + 1.3f, -0.9f, 4.4f, 7f), (17f, Up + 1.3f, -0.9f, 4f, 7f),
                // Yellow Oval Room, nursery, bedroom, dressing room
                (3.2f, Up + 1.2f, -9.4f, 4.4f, 9f), (-3f, Up + 1.2f, -4f, 3.4f, 8f), (-10.4f, Up + 1.2f, -9.4f, 1.8f, 8f), (13.6f, Up + 1.2f, -3.2f, 2.8f, 8f), (10.4f, Up + 1.2f, -9.4f, 1.6f, 6f),
                // Roosevelt Room. Theatre. Switchboard
                (-60.2f, Low + 1.2f, -1.4f, 1.8f, 7f), (31f, Low + 1.2f, 10.4f, 3.8f, 8f), (37f, Low + 1.2f, 11.2f, 3f, 8f), (52.6f, Low + 1.2f, 6.4f, 3.2f, 8f), (44.6f, Low + 1.2f, 7.8f, 2.8f, 7f) /* cloakroom: the floor behind the coats */,
                // Situation room. Tunnel, its corners and the north-west run most. Vault. Bunker
                (-59.6f, Deep + 1.2f, -8f, 5.5f, 9f), (-50.6f, Deep + 1.2f, -5f, 2.6f, 8f), (9f, Deep + 1.2f, 5f, 3.4f, 9f), (-3f, Deep + 1.2f, 5f, 3.8f, 9f), (14f, Deep + 1.2f, -1.6f, 3.4f, 8f), (-14f, Deep + 1.2f, -0.4f, 4.4f, 8f), (-11.6f, Deep + 1.2f, 5f, 4.4f, 8f), (0f, Deep + 1.2f, 1.4f, 2.8f, 8f), (0f, Deep + 1.2f, -7.4f, 4f, 9f), (56f, Deep + 2.2f, 3.4f, 3.6f, 8f), (53f, Deep + 1.2f, -5f, 2.8f, 8f) }) k.Lamp("Fill_Baked", new Vector3(x, y, z), new Color(0.56f, 0.70f, 0.92f), i, r, Baked, LightType.Point, null, 90, false);
            // Dark clothes before dark wood cannot be seen (HouseSight, seventh bake): light on what is BEHIND the dead, not on them. Blue Room: down the door to the lawn and the floor before it. Situation room: the far walls
            var pale = new Color(0.56f, 0.70f, 0.92f); k.Lamp("Behind_Baked", new Vector3(0, 3f, -10.2f), pale, 9, 6.5f, Baked, LightType.Spot, new Vector3(0, -1, -0.92f).normalized, 70); /* below the pediment */ k.Lamp("Behind_Baked", new Vector3(-16.2f, 4.2f, -0.35f), pale, 8, 6.5f, Baked, LightType.Spot, new Vector3(0, -1, 0.375f).normalized, 60); /* State Dining Room, north wall between the doors; the wall round the shell hole, whose bricks and laths were black from inside */ k.Lamp("Behind_Baked", new Vector3(-20.9f, 3.1f, -7.3f), pale, 6, 6.5f, Baked, LightType.Spot, new Vector3(-2.9f, -1.3f, -1.6f).normalized, 78); foreach (var (x, z) in new[] { (-61.25f, -6.9f), (-61.25f, -3.1f), (-60.3f, -12.2f) }) { var on = new Vector3(x, DeepCeil - 0.03f, z); k.Lamp("Behind_Baked", on, new Color(0.62f, 0.76f, 1f), 7, 5.5f, Baked, LightType.Spot, new Vector3(z < -12 ? 0 : -0.26f, -1, z < -12 ? -0.26f : 0).normalized, 78); Unit("Downlight", on, false, t => Shine(t, on, 0.075f, mGlowOffice)); } /* small lamps in the ceiling that wash the wall, each one can be seen. The south wall has the work lamp on the floor, see WSecondRow */
            // State Dining Room: the candles between the plates light the one who lies there. Without them the blood on his sheet was black
            foreach (var (x, z) in new[] { (-19.3f, -2.4f), (-18.65f, -4.45f), (-18.65f, -6.3f) }) k.Lamp("Candle_Baked", new Vector3(x, 1.95f, z), Candle, 1.1f, 5, Baked);
            // Stairs: moon in the landing window, red lamp over the gate
            Shaft(9.4f, 8.2f, 12.6f, 80, 0, 60, 14, new Vector3(0.05f, -0.62f, -0.78f)); Battery(8.8f, 3.15f, CrossN - 0.15f, S, RedC, mGlowRed, 1.6f, 6);
            // Upstairs: the barrel at the west end does the hall. Bedroom: moon through the shell hole, and orange from below. (The lamp in the nursery and the flare in the Yellow Oval Room are in Upper.)
            Glow(20.1f, 4.6f, -3.7f, fire, 3.4f, 7, 0, 0); 
            Battery(19.85f, Up + 2.7f, 0.5f, W, new Color(0.74f, 0.86f, 1f), mGlowOffice, 4.5f, 10); // the goal at the dark end of the Centre Hall
            // West Wing: the red lamp at the far end of the corridor. Roosevelt Room: snow light through the roof. Oval Office and Cabinet Room have the moon and nothing else
            Battery(-53.85f, Low + 2.95f, -2, E, RedC, mGlowRed, 3.2f, 9); Shaft(-58.2f, 7.5f, 5.7f, 110, 50, 42, 13); Battery(-50.15f, Low + 3.05f, 7.9f, W, RedC, mGlowRed, 2, 7);
            Glow(-45, Low + 2.3f, -12.2f, MoonC, 6, 9, 0, 0); Glow(-53.4f, Low + 1.7f, -9, MoonC, 3.4f, 8, 0, 0); Glow(-54.6f, Low + 1.7f, -2, MoonC, 4, 9, 0, 0); // moon that falls out of the side rooms into the corridor
            // East: snow light through the roof of the colonnade, one bulb among the coats, amber lamps of the switchboard, red low behind the cinema's screen
            Shaft(34, 6.2f, 4.7f, 70, 30, 40, 11); Glow(44.1f, Low + 2.05f, 4.55f, Bulb, 6, 9, HasDread("LampSwing") ? 0 : 3, 6, LampFlicker.Kind.SodiumHum, true); Glow(51.4f, Low + 1.5f, 9.1f, amber, 4.5f, 7, 1.2f, 4, LampFlicker.Kind.SodiumHum); Glow(39.4f, Low + 0.5f, 7.2f, red, 8, 10, 2, 5, null); Glow(39.4f, Low + 0.5f, 12.4f, red, 8, 10, 0, 0); Glow(28.5f, Low + 0.8f, 12.4f, red, 8, 10, 0, 0);
            // Outside: the burning helicopter, one lantern on the balcony side of the portico that never went out, one in the north behind whoever stands at the windows, two plain ones in the colonnade
            Glow(20.4f, Low + 1.4f, -27.6f, new Color(1f, 0.52f, 0.22f), 52, 28, 9, 14) /* its live share has no shadow and shines through the hull: little of it, or every rib glows */; foreach (var (p, i, on) in new[] { (new Vector3(0, Up - 0.3f, -14.4f), 0f, false), (new Vector3(0, 7.4f, 14), 26f, true) }) { LampHome(false); if (on) k.Lamp("Lantern_Baked", p + Vector3.down, Bulb, i, 15, Baked); Unit("Lantern", p, false, t => { var g = k.Prop("LanternPortico", p, 0, 1, false); if (!on) Out(g); else k.Lamp("Light", p + Vector3.down, Bulb, i * 0.25f, 8, Live, LightType.Point, null, 90, false); }); }
            Glow(-37.4f, LowCeil - 0.5f, 4.75f, Bulb, 3.4f, 8, 1.2f, 5, LampFlicker.Kind.SodiumHum); foreach (var (x, i) in new[] { (-30.6f, 0f), (-37.4f, 1f) }) { var p = new Vector3(x, LowCeil - 0.5f, 4.75f); Unit("Colonnade_Lamp", p, false, t => { Part(mIron, p + Vector3.up * 0.3f, new Vector3(0.02f, 0.4f, 0.02f)); Part(mIron, p + Vector3.up * 0.1f, new Vector3(0.2f, 0.03f, 0.2f)); Flush("Colonnade_Lamp", false, 0); if (i > 0) Shine(t, p, 0.12f, mGlow); }); }
            // Sconces stay on the walls, dead; the few that wake with the power are in PowerLamps
            foreach (var (x, y, z, yaw) in new[] { (-6.85f, 0f, 10f, E), (6.85f, 0, 10, W), (-6.85f, 0, 6.5f, E), (6.85f, 0, 3.4f, W), (-7.6f, 0, CrossS + 0.15f, N), (-2.6f, 0, CrossS + 0.15f, N), (7.6f, 0, CrossS + 0.15f, N), (12.9f, 0, CrossN - 0.15f, S), (-14.15f, 0, -6.2f, W), (-23.8f, 0, -7.2f, E), (-6.12f, 0, -4.2f, W), (-12.6f, 0, CrossS - 0.15f, S), (14.15f, 0, -2.6f, E), (14.15f, 0, 3.4f, E), (14.15f, 0, 8.4f, E), (23.8f, 0, -7.2f, W), (23.8f, 0, 7, W), (6.12f, 0, -9.6f, E), (12.6f, 0, CrossS - 0.15f, S), (13.85f, 3.4f, 9.9f, W), (-5.4f, Up, CrossS + 0.15f, N), (12.15f, Up, -8.4f, E), (40.2f, Low, 2, E), (48.2f, Low, 0.85f, S), (57.8f, Low, 0, W) }) DeadSconce(x, y, z, yaw);
        }
        /// <summary>The first one stands four metres from the Second Wind and shines along its wall: right before it, the machine was a white blot in which nobody could read a word.</summary>
        static readonly (float x, float y, float z, float i)[] Barrels = { (-4.5f, 0, 4.4f, 15), (-15.4f, 0, -9.8f, 12), (15.4f, 0, 9.8f, 15), (-41.2f, Low, 1.2f, 13), (56.6f, Low, -0.4f, 13), (-25.4f, Low, 1.4f, 11), (8.6f, Low, -21.6f, 12), (-19.5f, Low, -44, 12), (-18.9f, Up, 1.9f, 12) };
        static bool HasDread(string n) => System.IO.File.Exists($"{Art}Dread/P_Dread_{n}.prefab");
        /// <summary>Until whscare's burning barrel is there.</summary>
        static void StandInFire(float x, float y, float z, Color c)
        {
            var drum = P("Barrel", x, y, z, x * 40); if (drum) { var skin = Luck(x, y, z) < 0.5f ? Tint("DrumRust", "RustyIron", new Color(0.30f, 0.22f, 0.17f), SurfaceType.Metal) : Tint("DrumPaint", "RustPaint", new Color(0.24f, 0.24f, 0.22f), SurfaceType.Metal); foreach (var o in drum.GetComponentsInChildren<Renderer>()) o.sharedMaterials = o.sharedMaterials.Select(_ => skin).ToArray(); } var fx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Vfx/Prefabs/P_fire_barrel.prefab"); LampHome(false); if (fx) { var g = (GameObject)PrefabUtility.InstantiatePrefab(fx); k.Adopt(g); g.transform.position = new Vector3(x, y + 0.86f, z); foreach (var l in g.GetComponentsInChildren<Light>()) l.enabled = false; } var at = new Vector3(x, y + 1.35f, z); Unit("Barrel_Light", at, false, t => { k.Lamp("Light", at, c, 6, 9, Live, LightType.Point, null, 90, y > -1 && y < 1 || x > 50); Flame(t, 0.8f); });
        }

        /// <summary>What the power brings back: little. One lamp here, a tube there, half of them with a bad contact. Numbers after the room = fate, see Hanging.</summary>
        static void PowerLamps()
        {
            const float c = StateCeil; const float ok = 0.9f, bad = 0.4f, hum = 0.55f, dead = 0.1f; var sick = new Color(0.78f, 1f, 0.72f); void Wake(float x, float y, float z, float yaw, bool flicker) { var q = Quaternion.Euler(0, yaw, 0); var at = new Vector3(x, y + 1.95f, z); Unit("Sconce_Power", at, true, t => { k.Prop("SconceState", at, yaw, 1, false); k.Lamp("Light", at + q * new Vector3(0, 0.25f, 0.28f), Bulb, 4.5f, 8, Live, LightType.Point, null, 90, false); if (flicker) Bad(t, LampFlicker.Kind.FluorescentStutter); }); }
            // State floor
            Chandelier(0, c, 6.8f, true, 15, 13, true, hum); foreach (var (x, f) in new[] { (-9.8f, dead), (0f, dead), (9.8f, bad) }) Hanging("LanternHall", x, c, 0.5f, 7, 10, 0.8f, true, false, f); Wake(2.2f, 0, CrossS + 0.15f, N, true); Wake(-12.9f, 0, CrossN - 0.15f, S, false); Chandelier(0, c, -7, true, 30, 11, false, dead); var w = OnOval(Blue, BlueRx, BlueRz, 114); Wake(w.x, 0, w.z, YawOf(-OvalOut(BlueRx, BlueRz, 114)), false);
            Chandelier(-19, c, -5, true, 30, 13, false, dead); Panel(-19, c, -2, 20, 12, true, TubeC, true, 0, ok); Chandelier(-10, c, -6.2f, false, 24, 11, false, dead); Panel(-17, c, 4.4f, 18, 11, true, sick, true, 0, bad); Chandelier(10, c, -6.2f, false, 24, 11, false, dead); Wake(6.12f, 0, -4.2f, E, false); Chandelier(19, c, 7.1f, true, 38, 13, false, dead); TrapLamp(19, c, -7.1f);
            // Upstairs
            Chandelier(10.5f, UpCeil, 7.4f, true, 28, 13, false, dead); foreach (var (x, f) in new[] { (-14.5f, dead), (-5f, dead), (5f, dead), (14.5f, dead) }) Chandelier(x, UpCeil, 0.5f, false, 13, 10, false, f); foreach (var (x, fl) in new[] { (-13.2f, false), (5.4f, true), (13.4f, false) }) Wake(x, Up, CrossS + 0.15f, N, fl); Chandelier(0, UpCeil, -7, false, 14, 10, false, hum); Chandelier(15.6f, UpCeil, -7.4f, false, 18, 11, false, dead); Chandelier(9, UpCeil, -6.2f, false, 13, 9, false, bad);
            // West Wing: one tube in three
            Panel(-47.4f, LowCeil, 4.5f, 15, 10, true, Office, false, 90, dead); Panel(-42.6f, LowCeil, 4.5f, 12, 10, true, Office, false, 90, bad); Panel(-51.8f, LowCeil, -2, 13, 9, true, Office, false, 0, dead); Panel(-46.2f, LowCeil, -2, 14, 10, true, TubeC, false, 0, bad); Panel(-43.2f, LowCeil, -2, 13, 9, true, Office, false, 0, dead); Panel(-52.4f, LowCeil, -9, 11, 9, true, TubeC, false, 90, hum); Panel(-52, LowCeil, 4.4f, 16, 10, true, TubeC, false, 0, ok); Chandelier(-58, LowCeil, -8.5f, false, 20, 11, false, dead); Panel(-58, LowCeil, 0, 12, 10, true, Office, false, 0, dead);
            var desk = new Vector3(-44.35f, Low + 1.2f, -11.4f); Unit("Desk_Lamp", desk, true, t => { k.Lamp("Light", desk, Bulb, 22, 5, Live, LightType.Spot, new Vector3(0.1f, -1, 0.12f).normalized, 104, true); k.Lamp("Light", desk, Bulb, 1.3f, 6, Live, LightType.Point, null, 90, false); });
            // East Wing
            Hanging("LanternHall", 30, LowCeil, 4.75f, 9, 10, 0.8f, true, false, bad); Chandelier(51.2f, LowCeil, 5.4f, false, 18, 10, false, dead); Panel(51.4f, LowCeil, 3.2f, 13, 10, true, TubeC, true, 0, hum); Chandelier(45, LowCeil, -3.5f, false, 20, 11, false, dead); Chandelier(53, LowCeil, -3.5f, false, 20, 11, false, dead); Panel(56, LowCeil, 5, 12, 11, true, TubeC, true, 90, ok); Panel(44, LowCeil, 8.4f, 10, 9, true, TubeC, true, 0, bad);
            var screen = new Vector3(38.2f, Low + 1.8f, 9.75f); var beam = new Vector3(28.9f, Low + 2.1f, 9.75f); var pale = new Color(0.80f, 0.88f, 1); Unit("Projector", screen, true, t => { k.Lamp("Light", screen, pale, 9, 10, Live, LightType.Point, null, 90, false); Bad(t, LampFlicker.Kind.FluorescentStutter); }); Unit("Projector", beam, true, t => { k.Lamp("Light", beam, pale, 60, 13, Live, LightType.Spot, new Vector3(1, -0.02f, 0), 26, true); Bad(t, LampFlicker.Kind.SodiumHum); });
            // Below: cold, half of it dead
            // The generator hall answers first, tube after tube from the breaker to the foot of the stairs and into the quarters; the fourth gets more than it can take. Seconds after the throw: the engine catches at 1.62 (ZmGenerator), the house follows from 5.2 on (Rules_ZM_WhiteHouse.json, power.first)
            Panel(44.5f, DeepCeil, -4f, 19, 12, true, TubeC, true, 0, dead); foreach (var (x, z, yaw, i, r, f, when) in new[] { (51.2f, -5.9f, 0f, 19f, 9f, ok, "1.75 tube"), (53.6f, -4.6f, 0f, 19f, 11f, ok, "2.40 tube"), (56.6f, -2.6f, 90f, 17f, 9f, hum, "3.00 tube"), (56.2f, 2.2f, 90f, 17f, 8f, ok, "3.60 tube burst"), (51.8f, 3f, 0f, 15f, 8f, bad, "4.20 tube"), (45f, 3.2f, 0f, 19f, 12f, bad, "4.80 tube") }) { _told = ("bunker_" + when[..4], "start " + when); Panel(x, DeepCeil, z, i, r, true, TubeC, true, yaw, f); } _told = default; foreach (var (x, f) in new[] { (29f, bad), (17.4f, ok) }) Panel(x, DeepCeil, -4, 12, 10, true, TubeC, true, 0, f); Panel(9, DeepCeil, 5, 11, 9, true, TubeC, true, 0, ok); Panel(-9.4f, DeepCeil, 5, 11, 9, true, TubeC, true, 0, bad); Panel(-14, DeepCeil, -1, 11, 9, true, TubeC, true, 90, ok); foreach (var (x, f) in new[] { (-26f, hum), (-38f, bad) }) Panel(x, DeepCeil, -6, 12, 10, true, TubeC, true, 0, f); foreach (var x in new[] { -58f, -51.6f }) Panel(x, DeepCeil, -7, 14, 10, true, new Color(0.62f, 0.80f, 1f), false, 0, x < -55 ? dead : hum);
            // Portico: two floodlights in the snow, one dead. Lawn: a searchlight that stands still
            foreach (var (x, z, aim, on) in new[] { (-4.6f, -18.4f, -1.6f, true) }) { var at = new Vector3(x, Low + 0.25f, z); Unit("Flood", at, on, t => { Part(mIron, at + Vector3.down * 0.1f, new Vector3(0.3f, 0.2f, 0.26f)); if (on) Part(mGlowOffice, at + Vector3.up * 0.01f, new Vector3(0.22f, 0.02f, 0.18f)); Flush("Flood", false, 0); if (on) k.Lamp("Light", at + Vector3.up * 0.1f, Office, 46, 17, Live, LightType.Spot, new Vector3(aim - x, 6.4f, -11.4f - z).normalized, 74, false); }); }
            var search = new Vector3(-24.6f, 3.4f, -24); Unit("Searchlight", search, true, t => { Part(mSteel, search, new Vector3(0.5f, 0.5f, 0.5f), Quaternion.Euler(20, 125, 0)); Shine(t, search + new Vector3(0.24f, -0.09f, -0.2f), 0.34f, mGlowOffice); Flush("Searchlight", false, 0); k.Lamp("Light", search, new Color(0.9f, 0.96f, 1f), 190, 40, Live, LightType.Spot, new Vector3(20, -4.2f, -15).normalized, 24, true); }); Block("Search_Pole", -24.68f, -24.52f, Low, 3.2f, -24.08f, -23.92f, mSteel);
        }
        /// <summary>Hangs below the breaker's marker, where ZmGenerator looks for it.</summary>
        static void BreakerLamp()
        {
            var at = new Vector3(50.62f, Deep + 2.24f, -7.78f); LampHome(false); var t = new GameObject("Breaker_Lamp").transform; t.SetParent(_breaker, false); t.position = at; var g = k.Prop("AlarmLampRed", at, N, 1.15f, false); g.transform.SetParent(t, true); foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; }
            var l = k.Lamp("Light", at + new Vector3(0.15f, -0.1f, 0.8f), RedC, 4.5f, 6, Live, LightType.Point, null, 90, false); l.transform.SetParent(t, true); foreach (var c in t.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(c.gameObject, 0);
        }
        /// <summary>Somebody has put a candle on a nailed-up shelf over every gun drawn on a wall, so that the next one finds it: its light lies on the chalk and says from across the room that something is there. The places are the map's data (Rules_ZM_WhiteHouse.json, shop.walls).</summary>
        static void GunLamps()
        {
            foreach (var w in ZmSheet.Read(System.IO.File.ReadAllText("Assets/Game/Zombies/Resources/Zm/Rules_ZM_WhiteHouse.json")).shop.walls)
            {
                if (!string.IsNullOrEmpty(w.look)) continue; var (gun, yaw) = ZmShop.Place(w.at); var q = Quaternion.Euler(0, yaw, 0); var turn = (Luck(gun.x, gun.y, gun.z) - 0.5f) * 0.24f; var at = gun + q * new Vector3(turn, 0.66f, 0); var flame = at + q * new Vector3(0, 0.235f, 0.085f); var pale = w.zone is "rose" or "upstairs" or "west_wing" or "east_room" ? 0.6f : 1f; // their walls are light
                LampHome(false); k.Lamp("Gun_Baked", flame + q * new Vector3(0, 0.05f, 0.26f), Candle, 2.1f * pale, 4f, Baked); // a hand further out than the flame, or the wall beside it burns white
                Unit("Gun_Lamp", at, false, t =>
                {
                    var plank = Own("PlankRaw", SurfaceType.Wood); Part(plank, at + q * new Vector3(0, 0, 0.075f), new Vector3(0.27f, 0.018f, 0.15f), q * Quaternion.Euler(0, 0, turn * 22)); foreach (var s in new[] { -1, 1 }) Part(mIron, at + q * new Vector3(s * 0.09f, -0.045f, 0.012f), new Vector3(0.012f, 0.09f, 0.012f), q); Flush("Gun_Shelf", false, 0.002f);
                    k.Prop("CandleSingle", at + q * new Vector3(0, 0.009f, 0.085f), yaw + turn * 400, 0.62f, false); k.Lamp("Light", flame + q * new Vector3(0, 0.04f, 0.24f), Candle, 0.7f * pale, 2.8f, Live, LightType.Point, null, 90, false); Flame(t, 0.45f);
                });
            }
        }
        static void Emergency()
        {
            // Bunker: red from two lamps until the tubes come on. Over the breaker a red one that blinks and goes out with the throw (ZmGenerator): one sees from the stairs where to go. No white lamp here: with it the throw changed nothing one could see
            Battery(49.2f, Deep + 2.6f, -1, W, RedC, mGlowRed, 13, 13); Battery(49.6f, Deep + 2.6f, -1, E, RedC, mGlowRed, 11, 12); BreakerLamp(); Battery(56.2f, LowCeil - 0.5f, 9.8f, S, RedC, mGlowRed, 6, 10); Battery(40.2f, Deep + 2.75f, -4, E, RedC, mGlowRed, 3, 7);
            Glow(42.2f, Deep + 2.5f, 5.2f, new Color(1f, 0.86f, 0.66f), 2.6f, 5, 1.2f, 4, LampFlicker.Kind.SodiumHum); // over cell 3
            // Situation room: one red lamp
            Battery(-52, Deep + 2.75f, -1.16f, S, RedC, mGlowRed, 6, 12); Battery(-48.2f, Deep + 2.75f, -6, W, RedC, mGlowRed, 1.4f, 6); Glow(-60.6f, Deep + 0.4f, -10.6f, RedC, 8, 10, 1.6f, 6, LampFlicker.Kind.SodiumHum); // low behind the table: the chairs stand black before it
            // Tunnel: a lamp every 12 m, orange, black between
            foreach (var (x, z, yaw) in new[] { (35f, -4f, 0f), (22.6f, -4f, 0f), (14f, 3.4f, 90f), (1.5f, 5f, 0f), (-13.9f, 4.4f, 90f), (-20f, -6f, 0f), (-32f, -6f, 0f), (-44f, -6f, 0f) }) Panel(x, DeepCeil, z, 8, 9, false, new Color(1f, 0.58f, 0.26f), true, yaw);
            // Vault and the walled-in room: embers low down
            foreach (var (x, z, i) in new[] { (-7f, -8f, 26f), (7f, 2f, 24f), (4.4f, -7.6f, 10f), (-7f, 2f, 12f), (-5f, -19.4f, 15.5f), (5f, -10.4f, 15.5f), (-5.2f, -10.6f, 10f), (0f, -20f, 6f), (5f, -19.8f, 10f) }) { var at = new Vector3(x, Deep + 0.35f, z); LampHome(false); k.Lamp("Ember_Baked", at + Vector3.up * 0.3f, Color.Lerp(EmberC, Candle, 0.35f), i, 11, Baked); if (i > 15) Unit("Ember", at, false, t => { k.Lamp("Light", at, EmberC, i * 0.16f, 6, Live, LightType.Point, null, 90, false); Flame(t, 0.8f); }); }
            // Signs over the ways out glow, but light next to nothing
            foreach (var (x, y, z, yaw) in new[] { (-40.2f, Low + 3, 4.75f, W), (-40.2f, Low + 3, -2, W), (37.6f, Low + 3, 6.73f, N) }) Battery(x, y, z, yaw, Exit, mGlowGreen, 0.12f, 4);
        }

        /// <summary>What the dressers asked for: embers, lamps in the garden and in front of the screens.</summary>
        static void Asked()
        {
            LampHome(false); var ember = new Vector3(Oval.x, Low + 0.35f, -4.95f); k.Lamp("Ember_Baked", ember + Vector3.down * 0.12f, EmberC, 1.2f, 6, Baked); Unit("Ember", ember, false, t => { k.Lamp("Light", ember, EmberC, 1.4f, 4, Live, LightType.Point, null, 90, false); Flame(t, 0.8f); });
            void Lamp(Vector3 p, Color c, float i, float r, LampFlicker.Kind? bad = null) => Unit("Lamp", p, true, t => { k.Lamp("Light", p, c, i, r, Live, LightType.Point, null, 90, false); if (bad is { } b) Bad(t, b); });
            Lamp(new Vector3(-37.75f, Low + 2.6f, -6.7f), Bulb, 8, 9); Lamp(new Vector3(-26.35f, Low + 2.6f, -2.3f), Bulb, 8, 9, LampFlicker.Kind.FluorescentStutter); Lamp(new Vector3(-57.7f, Deep + 1.6f, -2.2f), new Color(0.55f, 0.75f, 1f), 7, 9, LampFlicker.Kind.SodiumHum);
            var studio = new Vector3(-43.9f, Low + 0.35f, 7); Unit("Studio", studio, true, t => { k.Lamp("Light", studio, Office, 34, 11, Live, LightType.Spot, new Vector3(-48.7f, Low + 0.9f, 4.2f) - studio, 62, true); Bad(t, LampFlicker.Kind.FluorescentStutter); });
        }

        /// <summary>
        /// One mirror a room. URP fades a probe out over its blend distance INSIDE its box and fills the rest with the sky: a box that ends at the wall leaves floor, ceiling and walls, doors and mouldings on them, with the night sky as their mirror.
        /// That was the blue on dark marble and the white dashes along every thin edge (thin sides are seen at a glancing angle, where even dull paint mirrors). So the box reaches past the faces: 12.5 cm sideways (walls are 30 cm thick, their middle is where the numbers below are; two neighbours together make 1 in a doorway), 25 cm up and down (the storeys are 60 cm apart).
        /// </summary>
        static void Reflections()
        {
            const float fade = 0.25f; k.Group("Reflections"); void R(float x0, float x1, float y0, float y1, float z0, float z1, int res = 128) => k.Reflection(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0 + fade, y1 - y0 + 2 * fade, z1 - z0 + fade), res, fade); const float c = StateCeil;
            R(-7, 7, 0, c, CrossN, ZH, 256); R(-14, 0, 0, c, CrossS, CrossN); R(0, 14, 0, c, CrossS, CrossN); R(-5.65f, 5.65f, 0, c, -12.35f, -1.65f, 256); R(-24, -14, 0, c, -11, 1, 256); R(-14, -6, 0, c, -11, -1.5f); R(6, 14, 0, c, -11, -1.5f); R(14, 24, 0, c, -11, 0, 256); R(14, 24, 0, c, 0, 11, 256); R(-24, -14, 0, c, 1, 11); R(7, 14, 0, UpCeil, 2.5f, 11); R(-20, 0, Up, UpCeil, -1.5f, 2.5f); R(0, 20, Up, UpCeil, -1.5f, 2.5f); R(-5.65f, 5.65f, Up, UpCeil, -12.35f, -1.65f); R(12, 22, Up, UpCeil, -11, -1.5f); R(-12, -6, Up, UpCeil, -11, -1.5f); R(6, 12, Up, UpCeil, -11, -1.5f);
            R(-50, -40, Low, LowCeil, 0, 9); R(-54, -40, Low, LowCeil, -4, 0); R(-62, -54, Low, LowCeil, -13, -4); R(-62, -54, Low, LowCeil, -4, 9); R(-50.55f, -39.45f, Low, LowCeil, -13.75f, -4.25f, 256); R(40, 48, Low, LowCeil, 1, 10); R(48, 54.4f, Low, LowCeil, 1, 10); R(40, 58, Low, LowCeil, -8, 1, 256); R(28, 40, Low, LowCeil, 6.5f, 13); R(24, 40, Low, LowCeil, 3, 6.5f); R(-54, -50, Deep, LowCeil, -1, 9);
            R(40, 49.4f, Deep, DeepCeil, -8, 6); R(49.4f, 58, Deep, DeepCeil, -8, 6); R(-62, -48, Deep, DeepCeil, -13, -1); R(12, 40, Deep, DeepCeil, -5.6f, -2.4f); R(-15.5f, 15.5f, Deep, DeepCeil, 3.5f, 6.5f); R(-48, -12, Deep, DeepCeil, -7.6f, -4.4f); R(-8, 8, Deep, DeepCeil, -9, 3); R(-6, 6, Deep, DeepCeil, -20.6f, -9.4f); R(-XLawn, XLawn, Low, 16, ZLawn, -12, 256); R(-40, -24, Low, 12, -11, 6.5f, 256);
        }

        /// <summary>The lightmaps go where people look: rooms first, less for the lawn, hardly any for roofs and the ground beyond.</summary>
        static partial void Texels(bool final)
        {
            var less = new (string name, float s)[] { ("Far_Ground", 0.06f), ("Forecourt", 0.12f), ("Lawn_Ground", 0.45f), ("Rose_Ground", 0.6f), ("Roof", 0.12f), ("Hip_Roof", 0.1f), ("West_Roof", 0.4f), ("East_Roof", 0.4f), ("Theatre_Roof", 0.4f), ("Upper_Floor", 0.7f), ("Terrace", 0.3f), ("Hedge", 0.3f), ("Chimney", 0.1f), ("Colonnade_Roof", 0.5f), ("Upper_N", 0.4f), ("State_N", 0.7f), ("Porch", 0.2f), ("Plinth", 0.3f), ("Pump_Room", 0.3f), ("Shaft", 0.3f), ("Server_Room", 0.3f), ("Cable_Room", 0.3f), ("Cellar", 0.4f), ("Floor_Middle", 0.05f), ("Floor_Usher", 0.3f), ("Bunker_Landing", 0.3f), ("Situation_Landing", 0.3f), ("Landing", 0.6f), ("Under_", 0.3f), ("Entablature", 0.5f), ("North_", 0.2f) };
            foreach (var r in k.Root.GetComponentsInChildren<MeshRenderer>()) if (r.receiveGI == ReceiveGI.Lightmaps) { var s = less.FirstOrDefault(x => r.name.StartsWith(x.name)).s; r.scaleInLightmap *= (final ? 8f / 16 : 7f / 6) * (s > 0 ? s : 1); }
        }
    }
}
