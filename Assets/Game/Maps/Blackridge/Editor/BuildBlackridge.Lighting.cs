using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Moonlight from the north over the fence, sodium lamps in the yard behind the ward, fire in the boilers; everything else is dark until the power comes on.
    /// Before the power only a handful of lamps work. Power lamps carry a ZmPowerLight marker with their glowing parts as children, so the mode switches light and bulb together.
    /// </summary>
    public static partial class BuildBlackridge
    {
        const float MoonPitch = 26, MoonYaw = 163;

        static void Lighting()
        {
            var moon = k.Sun(MoonPitch, MoonYaw, Moon, 3.2f); moon.shadowStrength = 1; var storm = moon.gameObject.AddComponent<BlackridgeStorm>(); storm.moon = moon; Sky(moon); k.Look("Look_Blackridge"); Fog();
            WorkingLamps(); PowerLamps(); Front(k.Root); Probes(); Weather();
        }

        static void Sky(Light moon)
        {
            var m = PropBuilder.Load(Dir("Materials"), "M_StormSky", "Hardscope/Blackridge/StormSky"); m.SetTexture("_Noise", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Rendering/Textures/T_WorldNoise.png")); m.SetTexture("_Masks", Masks()); m.SetVector("_MoonDir", -moon.transform.forward); m.SetFloat("_Exposure", 1.6f); m.SetColor("_Zenith", new Color(0.012f, 0.017f, 0.026f)); m.SetColor("_Horizon", new Color(0.046f, 0.052f, 0.060f)); m.SetColor("_CloudLit", new Color(0.34f, 0.38f, 0.42f)); EditorUtility.SetDirty(m);
            RenderSettings.skybox = m; RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = 1; RenderSettings.fog = false;
        }

        /// <summary>
        /// One density field for the whole map instead of one number: ground fog pools in the courtyard and on the hill, broken up by noise; rooms hold only enough haze for shafts of light; the boiler room steams near the floor.
        /// The texture covers 96 m and repeats, one voxel per metre.
        /// </summary>
        static void Fog()
        {
            const int n = 96; const float dense = 0.055f; var px = new byte[n * n * n]; float Noise(float x, float y, float z, float f) => (Mathf.PerlinNoise(x * f + 40, z * f + y * f * 0.7f + 40) + Mathf.PerlinNoise(z * f + 90, y * f * 1.3f + x * f + 13)) * 0.5f;
            bool In(Vector3 p, float x0, float x1, float y0, float y1, float z0, float z1) => p.x > x0 && p.x < x1 && p.y > y0 && p.y < y1 && p.z > z0 && p.z < z1;
            for (var z = 0; z < n; z++) for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
                    {
                        float W(int i) => i + 0.5f >= n / 2f ? i + 0.5f - n : i + 0.5f; var p = new Vector3(W(x), W(y), W(z)); float d;
                        if (In(p, -30.5f, -11.8f, -3, 2.4f, -0.8f, 10)) d = 0.16f + 0.22f * Mathf.Exp(-(p.y - Low) / 0.8f); else if ((new Vector2(p.x, p.z) - new Vector2(Drum.x, Drum.z)).magnitude < 8 && p.y < 12) d = 0.26f; else if (In(p, -20.6f, 19.4f, -0.5f, 8, -13.2f, 0) || In(p, -16, -12, -0.5f, 4, -0.5f, 12.4f) || In(p, -24.8f, -12, -0.5f, 4, 12.2f, 21)) d = p.y > 3.9f ? 0.12f : 0.15f;
                        else { var ground = Mathf.Max(0, p.y - Mathf.Min(0, HeightAt(p.x, p.z))); if (p.y < -4) ground = 0; var open = p.z > 20 || p.x < -31 || p.z < -14 ? 1.35f : 1f; d = open * (0.75f * Mathf.Exp(-ground / 1.5f) * Mathf.Lerp(0.25f, 1.5f, Mathf.SmoothStep(0.3f, 0.72f, Noise(p.x, p.y, p.z, 0.13f))) + 0.20f * Mathf.Exp(-ground / 9f)); }
                        px[x + n * (y + n * z)] = (byte)Mathf.Clamp(Mathf.RoundToInt(d * 170), 0, 255);
                    }
            var path = Art + "Textures/T_BlackridgeFog.asset"; var tex = AssetDatabase.LoadAssetAtPath<Texture3D>(path); if (!tex) { tex = new Texture3D(n, n, n, TextureFormat.R8, false); AssetDatabase.CreateAsset(tex, path); } tex.wrapMode = TextureWrapMode.Repeat; tex.filterMode = FilterMode.Trilinear; tex.SetPixelData(px, 0); tex.Apply(false); EditorUtility.SetDirty(tex);
            var pp = Art + "Materials/Fog_Blackridge.asset"; AssetDatabase.DeleteAsset(pp); var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, pp); var f = prof.Add<FogVolumeComponent>(); f.name = nameof(FogVolumeComponent); AssetDatabase.AddObjectToAsset(f, prof);
            f.volumetricFogDensityMode.Override(VolumetricFogDensityMode.Texture); f.volumetricFogDensityTexture.Override(tex); f.volumetricFogDensityTextureTiling.Override(1f / n); f.volumetricFogDensity.Override(dense * 1.5f); f.anisotropy.Override(0.42f); var pvo = prof.Add<ProbeVolumesOptions>(); pvo.name = nameof(ProbeVolumesOptions); AssetDatabase.AddObjectToAsset(pvo, prof); pvo.normalBias.Override(0.38f); pvo.viewBias.Override(0.12f); pvo.leakReductionMode.Override(APVLeakReductionMode.Quality); EditorUtility.SetDirty(prof);
            var v = new GameObject("Fog").AddComponent<Volume>(); v.transform.SetParent(k.Root, false); v.isGlobal = true; v.priority = 5; v.sharedProfile = prof;
        }

        // ---- fixtures. Each returns nothing: position, look and light are all here.
        static void Glow(Transform parent, Vector3 at, float size, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = "Bulb"; g.transform.SetParent(parent, false); g.transform.position = at; g.transform.localScale = Vector3.one * size; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(g, 0); }
        static Light Fixture(string prop, Vector3 at, Vector3 euler, float scale, Vector3 bulb, float bulbSize, Color c, float intensity, float range, LightmapBakeType mode, bool power, bool shadows, bool cold = false, float spot = 0, LampFlicker.Kind? flicker = null, float amount = 1)
        {
            Light l;
            var p = power ? k.Marker(MarkerType.ZmPowerLight, bulb, 0).transform : new GameObject("Lamp").transform; if (!power) { k.Adopt(p.gameObject); p.position = bulb; } k.Under(p); if (prop != null) { var g = k.Prop(prop, at, Quaternion.Euler(euler), scale, false); if (g) foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off; } l = k.Lamp("Light", bulb, c, intensity, range, mode, spot > 0 ? LightType.Spot : LightType.Point, spot > 0 ? Vector3.down : null, spot > 0 ? spot : 90, shadows); if (bulbSize > 0) Glow(p, bulb, bulbSize, cold ? mGlowCold : mGlow); k.Under(p.parent);
            if (flicker is { } f) { var x = p.gameObject.AddComponent<LampFlicker>(); x.kind = f; x.amount = amount; x.glow = p.GetComponentsInChildren<Renderer>(); } return l;
        }
        /// <summary>
        /// Baked: nearly all of the light is baked with true shadows, a small live share gives glints on wet floors and shape to bodies close by.
        /// Mixed is for the few lamps whose live shadows matter: the shadow mask holds four overlapping lights and the moon is one of them. A fifth loses its light in some bakes and not in others (the checker looks for that).
        /// </summary>
        static void Pendant(float x, float y, float z, Color c, float i, float r, bool power, bool shadows = false, LightmapBakeType mode = LightmapBakeType.Baked, LampFlicker.Kind? flicker = null, float amount = 1)
        {
            var bulb = new Vector3(x, y - 1.36f * 0.8f + 0.02f, z); var baked = !power && mode == LightmapBakeType.Baked; if (baked) k.Lamp("Baked", bulb, c, i * 0.85f, r, LightmapBakeType.Baked);
            Fixture("PendantLamp", new Vector3(x, y - 1.36f * 0.8f, z), Vector3.zero, 0.8f, bulb, 0.13f, c, baked ? i * 0.25f : i, baked ? Mathf.Min(r, 6) : r, power || baked ? LightmapBakeType.Realtime : mode, power, shadows && !baked, false, 0, flicker, amount);
        }

        /// <summary>A hurricane lantern somebody left burning. Its light is baked, so it throws true shadows for nothing; a small live light close round it breathes with the flame.</summary>
        static void Lantern(float x, float y, float z, float yaw, float i)
        {
            var flame = new Vector3(x, y + 0.19f, z); var c = new Color(1f, 0.66f, 0.34f); k.Lamp("Lantern", flame, c, i, 11, LightmapBakeType.Baked);
            var l = Fixture("Lantern", new Vector3(x, y, z), new Vector3(0, yaw, 0), 1.2f, flame, 0.02f, c, i * 0.25f, 3, LightmapBakeType.Realtime, false, false, false, 0, LampFlicker.Kind.Fire, 0.5f); l.transform.parent.Find("Bulb").localScale = new Vector3(0.018f, 0.045f, 0.018f);
        }

        /// <summary>Somebody is in there: light through the crack under a shut door.</summary>
        static void UnderDoor(Vector3 foot, Vector3 face, float i)
        {
            var l = k.Lamp("UnderDoor", foot + face * 0.07f + Vector3.up * 0.035f, new Color(1f, 0.70f, 0.40f), i, 7, LightmapBakeType.Baked, LightType.Rectangle, (face + Vector3.down * 0.2f).normalized); l.areaSize = new Vector2(0.95f, 0.05f);
            var g = k.Box("Crack", foot + face * 0.045f + Vector3.up * 0.01f, new Vector3(Mathf.Abs(face.z) > 0.5f ? 0.96f : 0.02f, 0.014f, Mathf.Abs(face.z) > 0.5f ? 0.02f : 0.96f), mGlow, 0, null, false); g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void WorkingLamps()
        {
            k.Group("Lamps_Working"); var bake = LightmapBakeType.Baked; var mixed = LightmapBakeType.Mixed; var live = LightmapBakeType.Realtime;
            Pendant(-8.3f, CeilG, -8.2f, Tungsten, 14, 12, false, true, mixed, LampFlicker.Kind.SodiumHum, 0.8f); Pendant(-14f, CeilG, -1.9f, Tungsten, 9, 10, false, false, live, LampFlicker.Kind.Dying, 0.9f); Pendant(-4.6f, CeilG, -2f, Tungsten, 7, 9, false);
            // Sodium lamps in the back yard light the boarded windows from outside, with the undead in front of them.
            foreach (var x in new[] { -6f, 7.4f }) Fixture(null, default, default, 1, new Vector3(x, 3.42f, -16.4f), 0.15f, Sodium, 42, 19, mixed, false, true); Fixture(null, default, default, 1, new Vector3(-19.6f, 3.1f, -1.2f), 0.14f, Sodium, 12, 11, bake, false, true); Fixture("WallSconce", new Vector3(17.4f, 2.7f, -12.8f), Vector3.zero, 1, new Vector3(17.4f, 2.6f, -12.5f), 0.08f, Sodium, 9, 10, bake, false, true);
            // Porch lantern and the lamp post that never went out.
            Fixture("WallSconce", new Vector3(3.55f, 2.35f, 0.02f), Vector3.zero, 1.2f, new Vector3(3.55f, 2.36f, 0.24f), 0.09f, Tungsten, 8, 9, bake, false, true); Fixture(null, default, default, 1, new Vector3(7.9f, 3.42f, 4.2f), 0.15f, Sodium, 6, 7, live, false, false, false, 0, LampFlicker.Kind.SodiumHum, 0.7f); k.Lamp("Baked", new Vector3(7.9f, 3.42f, 4.2f), Sodium, 24, 16, bake);
            // Fire in the boilers; a work light by the tunnel; the closed wing and the space under the stands.
            foreach (var x in new[] { -25.5f, -22f }) Fixture(null, default, default, 1, new Vector3(x, Low + 1.1f, 7.7f), 0, new Color(1f, 0.50f, 0.17f), x < -23 ? 15 : 11, 8.5f, x < -23 ? mixed : live, false, x < -23, false, 0, LampFlicker.Kind.Fire); k.Lamp("Fire", new Vector3(-22f, Low + 1.1f, 7.7f), new Color(1f, 0.50f, 0.17f), 5, 8.5f, bake); Fixture("CagedLight", new Vector3(-14f, -1.05f, 7.4f), new Vector3(0, 90, 0), 0.8f, new Vector3(-14f, -0.95f, 7.4f), 0, Sodium, 9, 11, bake, false, true); Fixture(null, default, default, 1, new Vector3(-28.8f, 1.1f, 2.2f), 0, Sodium, 9, 9, bake, false, true); Fixture(null, default, default, 1, new Vector3(-34.6f, 0.6f, 6.6f), 0.16f, Sodium, 22, 13, bake, false, true);
            Fixture(null, default, default, 1, new Vector3(13.4f, Up + 2.4f, -9f), 0, Moon, 6, 9, bake, false, true); Fixture(null, default, default, 1, new Vector3(25.2f, 1.9f, 10f), 0.1f, Sodium, 6, 8, bake, false, true);
            Pendant(-14.2f, CeilU, -7.6f, Tungsten, 4, 8, false, false, live, LampFlicker.Kind.Dying, 0.95f); Pendant(5f, CeilU, -2f, Tungsten, 11, 10, false); Pendant(12.6f, CeilG, -4.6f + 1.4f, Tungsten, 12, 10, false); Pendant(4.6f, CeilU, -11.2f, Tungsten, 10, 10, false);
            Pendant(-18.1f, CeilU, -7.4f, Tungsten, 10, 10, false); Pendant(-18.1f, CeilG, -4.8f, Tungsten, 14, 11, false);
            // Lanterns: beside the bed nobody came back to, on the table under the hole, on the sister's hatch. A lamp still burns in the kitchen, so the serving hatch is a bright frame for whatever climbs through it.
            Lantern(-4.72f, 0.63f, -12.3f, 30, 6); Lantern(1.05f, 0.957f, -8.1f, 200, 8); Lantern(-9.75f, Up + 1.02f, -3.74f, 110, 6); Lantern(-2.1f, Up, -6.95f, 70, 9); Pendant(17.3f, CeilG, -7.4f, Tungsten, 14, 11, false);
            // The way out of the boiler house, a light in the office nobody opens, and the one tube in the mortuary that will not die: from corridor B it frames whatever stands in the passage.
            Fixture("CagedLight", new Vector3(-18.6f, CeilB - 0.95f, 1.6f), new Vector3(0, 90, 0), 0.9f, new Vector3(-18.6f, CeilB - 0.95f, 1.6f), 0.1f, Sodium, 14, 11, bake, false, true); UnderDoor(new Vector3(16.4f, Up, -3.6f), Vector3.forward, 60);
            Tube(-13.9f, CeilG, 14f, 0, 4, false, false); k.Lamp("Tube", new Vector3(-13.9f, CeilG - 0.3f, 14f), Cold, 2.5f, 10, bake);
            // Night sky through the lantern: the shaft you see in the haze.
            Fixture(null, default, default, 1, Drum + Vector3.up * 11.9f, 0, Moon, 95, 16, live, false, false, true, 46); k.Lamp("Shaft", Drum + Vector3.up * 11.9f, Moon, 50, 16, bake, LightType.Spot, Vector3.down, 46); Windows();
        }

        /// <summary>The sky's own light, coming in where it really does: one baked area light in every window. Soft near the glass, dark at the back of the room, never black.</summary>
        static void Windows()
        {
            k.Group("Window_Light"); void In(Vector3 at, Vector3 into, float w, float h, Color c, float i) { var l = k.Lamp("Window", at + into * 0.08f, c, i, 14, LightmapBakeType.Baked, LightType.Rectangle, into); l.areaSize = new Vector2(w, h); }
            const float t = 0.2f; Vector3 S = Vector3.back, N = Vector3.forward, E = Vector3.right, W = Vector3.left; void NorthG(float x, float i) => In(new Vector3(x, 2f, ZNorth - t), S, 1.2f, 2.1f, Moon, i); void NorthU(float x, float i, float w = 1.1f, float h = 1.9f, float y = 1.9f) => In(new Vector3(x, Up + y, ZNorth - t), S, w, h, Moon, i);
            foreach (var x in new[] { -10.2f, -7.4f, -4.6f }) NorthG(x, 2.2f); foreach (var x in new[] { 5.6f, 8.4f, 11.2f }) NorthG(x, 6f); foreach (var z in new[] { 2.4f, 5.2f, 8f }) In(new Vector3(XCourt - t, 2, z), W, 1.2f, 2.1f, Moon, 6f);
            foreach (var x in new[] { -14f, -10.2f, -7.4f, -4.6f, 8.4f, 11.4f, 14.4f }) NorthU(x, 4f); foreach (var x in new[] { 0.2f, 3.8f }) NorthU(x, 2.8f, 1.4f, 2.5f, 1.3f); In(new Vector3(XWest + t, Up + 1.9f, -2), E, 1.1f, 1.9f, Moon, 2.6f); In(new Vector3(XKitchen - t, Up + 1.9f, -2), W, 1.1f, 1.9f, Moon, 2.6f);
            foreach (var x in new[] { 1.6f, 5.4f }) In(new Vector3(x, Up + 1.9f, ZSouth + t), N, 1.1f, 1.9f, Moon, 6f); foreach (var x in new[] { 9.6f, 13f }) In(new Vector3(x, Up + 1.9f, ZSouth + t), N, 1.1f, 1.9f, Moon, 2.6f); foreach (var x in new[] { -14.2f, -11.35f, -8.45f, -5.55f, -2.55f }) In(new Vector3(x, Up + 2.35f, ZSouth + t), N, 0.7f, 0.6f, Color.Lerp(Sodium, Moon, 0.6f), 22f); In(new Vector3(-18.1f, 4.3f, ZSouth + t), N, 1.3f, 2.7f, Moon, 2.4f);
            foreach (var x in new[] { -13f, -8.3f, -3.6f, 3.4f, 11.4f }) In(new Vector3(x, 1.55f, ZSouth + t), N, 1.3f, 1.4f, Color.Lerp(Sodium, Moon, 0.35f), x > 0 ? 3.6f : 2.8f); In(new Vector3(XWest + t, 1.55f, -2), E, 1.3f, 1.4f, Color.Lerp(Sodium, Moon, 0.5f), 1f);
            In(new Vector3(-20.4f, 1.55f, ZMorgueN - t), S, 1.3f, 1.4f, Moon, 11f); In(new Vector3(-15.4f, 2.75f, ZMorgueN - t), S, 1.5f, 0.6f, Moon, 11f); In(new Vector3(XMorgueW + t, 2.75f, 16.6f), E, 1.5f, 0.6f, Moon, 12f); foreach (var z in new[] { 1.4f, 8f }) In(new Vector3(XBoilerW + t, Low + 3.6f, z), E, 1.7f, 0.7f, Moon, 15f); In(new Vector3(XBoilerW + t, Low + 1.5f, 5), E, 1.4f, 1.3f, Color.Lerp(Sodium, Moon, 0.4f), 2f);
            for (var i = 0; i < Faces; i += 2) if (i != 12) { var a = i * 360f / Faces; var into = (Drum - Polar(1, a)).normalized; In(Polar(DrumIn, a, 6.4f), into, 1.1f, 2.3f, Moon, i is 2 or 4 or 6 ? 9f : 6f); } In(Drum + Vector3.up * 11.4f, Vector3.down, 2, 2, Moon, 12);
            k.Lamp("Nurses", new Vector3(-9.4f, Up + 1.5f, -5.1f), Moon, 1.4f, 6, LightmapBakeType.Baked);
        }

        static void PowerLamps()
        {
            k.Group("Lamps_Power"); foreach (var x in new[] { -12.6f, -3.6f }) Pendant(x, CeilG, -8.2f, Tungsten, 16, 11, true); foreach (var x in new[] { -9.4f, -1.8f }) Pendant(x, CeilG, -2f, Tungsten, 10, 9, true, x < -5); foreach (var z in new[] { 1.8f, 6.2f }) Pendant(-14f, CeilG, z, Tungsten, 10, 9, true);
            // Dining chandeliers.
            foreach (var (x, z) in new[] { (10.6f, -7.8f), (1.4f, -4.4f), (11.6f, -3.2f) }) Fixture("Chandelier", new Vector3(x, CeilG - 0.85f * 1.5f, z), new Vector3(0, x * 30, 0), 1.5f, new Vector3(x, CeilG - 1f, z), 0, Tungsten, x > 10 && z < -5 ? 22 : 14, 11, LightmapBakeType.Realtime, true, x > 10 && z < -5);
            foreach (var x in new[] { -10f, -2f, 11.4f, 16.4f }) Pendant(x, CeilU, -2f, Tungsten, 9, 9, true); Pendant(-8.8f, CeilU, -5.1f, Tungsten, 5, 7, true); Pendant(-7.4f, CeilU, -7.9f, Tungsten, 6, 8, true); Pendant(1.6f, CeilU, -5.4f, Tungsten, 11, 9, true);
            foreach (var (x, z) in new[] { (-19.2f, 14.1f), (-19.2f, 19f), (-14.6f, 16.2f) }) Tube(x, CeilG, z, x > -16 ? 90 : 0, 12, true, x > -16);
            foreach (var (x, z) in new[] { (-27.8f, 7.8f), (-20f, 5f), (-23.7f, 0.9f) }) Fixture("CagedLight", new Vector3(x, CeilB - 0.95f, z), new Vector3(0, 90, 0), 0.9f, new Vector3(x, CeilB - 0.95f, z), 0.1f, Tungsten, 8, 9, LightmapBakeType.Realtime, true, false);
            // The theatre lamp: one hard white cone on the pit, spill on the stands.
            Fixture(null, default, default, 1, Drum + LampAt + Vector3.down * 0.02f, 0, Cold, 30, 12, LightmapBakeType.Realtime, true, true, true, 96, LampFlicker.Kind.FluorescentStutter, 0.25f); Fixture(null, default, default, 1, Drum + new Vector3(0, 6.9f, 0), 0, Cold, 24, 13, LightmapBakeType.Realtime, true, false, true);
            var lens = k.Marker(MarkerType.ZmPowerLight, Drum + LampAt, 0).transform; for (var i = 0; i < 9; i++) if (i != 3) { var a = i / 8f * Mathf.PI * 2; Glow(lens, lens.position + Quaternion.Euler(9, 30, 5) * (i == 8 ? new Vector3(0, 0.13f, 0) : new Vector3(Mathf.Cos(a) * 0.62f, 0.10f, Mathf.Sin(a) * 0.62f)), 0.24f, mGlowCold); } k.Under(lens.parent);
            // Yard lamps and the tunnel.
            Fixture(null, default, default, 1, new Vector3(-9f, 3.42f, 16.9f), 0.15f, Sodium, 26, 15, LightmapBakeType.Realtime, true, true, false, 0, LampFlicker.Kind.SodiumHum); Fixture("WallSconce", new Vector3(-11.98f, 2.7f, 15.4f), new Vector3(0, 90, 0), 1.2f, new Vector3(-11.75f, 2.7f, 15.4f), 0.09f, Tungsten, 7, 8, LightmapBakeType.Realtime, true, false); foreach (var a in new[] { 191f, 169f }) { var p = Polar(8.24f, a, 2.6f); var q = Polar(8.5f, a, 2.6f); Fixture("WallSconce", p, new Vector3(0, YawOut(a), 0), 1.2f, q, 0.09f, Tungsten, 5, 7, LightmapBakeType.Realtime, true, false); }
        }
        static void Tube(float x, float y, float z, float yaw, float i, bool power, bool shadows)
        {
            var p = power ? k.Marker(MarkerType.ZmPowerLight, new Vector3(x, y - 0.2f, z), yaw).transform : new GameObject("Lamp").transform; if (!power) { k.Adopt(p.gameObject); p.SetPositionAndRotation(new Vector3(x, y - 0.2f, z), Quaternion.Euler(0, yaw, 0)); } k.Under(p); var body = k.Box("Tray", new Vector3(x, y - 0.1f, z), new Vector3(1.3f, 0.07f, 0.16f), mEnamel, 0.01f, Quaternion.Euler(0, yaw, 0), false); GameObjectUtility.SetStaticEditorFlags(body, StaticEditorFlags.BatchingStatic); body.transform.SetParent(p.parent, true);
            for (var s = -1; s <= 1; s += 2) { var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(c.GetComponent<Collider>()); c.name = "Tube"; c.transform.SetParent(p, false); c.transform.localPosition = new Vector3(0, 0.045f, s * 0.045f); c.transform.localRotation = Quaternion.Euler(0, 0, 90); c.transform.localScale = new Vector3(0.03f, 0.6f, 0.03f); var r = c.GetComponent<MeshRenderer>(); r.sharedMaterial = mGlowCold; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; }
            k.Lamp("Light", p.position - Vector3.up * 0.06f, Cold, i, 9, LightmapBakeType.Realtime, LightType.Point, null, 90, shadows); var f = p.gameObject.AddComponent<LampFlicker>(); f.kind = LampFlicker.Kind.FluorescentStutter; f.amount = !power ? 0.9f : x < -18 && z < 15 ? 0.8f : 0.15f; f.glow = p.GetComponentsInChildren<Renderer>(); k.Under(p.parent);
        }

        static void Weather()
        {
            k.Group("Weather"); var rain = k.Adopt((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Vfx/Prefabs/P_Rain.prefab"))).GetComponent<RainWeather>(); rain.amount = 0.75f; rain.wind = new Vector2(1.8f, -1.4f); rain.lightning = Vector2.zero;
            void Fx(string id, float x, float y, float z, Vector3 dir, float scale = 1, float range = 40) { var g = k.Adopt(new GameObject(id.Replace('/', '_'))); g.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up)); var f = g.AddComponent<FxAmbient>(); f.id = id; f.scale = scale; f.range = range; }
            Fx("env/groundfog", -5.5f, 0, 7f, Vector3.forward); Fx("env/groundfog", 5f, 0, 13f, Vector3.forward); Fx("env/groundfog", -3f, 0, 24.5f, Vector3.forward, 1.3f); Fx("env/steam", -18.6f, Low + 0.35f, 9.25f, new Vector3(0.3f, 0.3f, -1), 0.8f, 22); Fx("env/steam", -23.75f, Low + 1.3f, 6.4f, Vector3.up, 1, 22); Fx("env/sparks", -29.7f, Low + 2.1f, 8.3f, Vector3.right, 0.8f, 20);
            Fx("env/dust", -8.3f, 1.6f, -8.3f, Vector3.forward, 1, 18); Fx("env/dust", 8f, 1.6f, -6.5f, Vector3.forward, 1, 18); P("Barrel", -10.7f, 0, -15.3f, 40); Fx("fire/barrel", -10.7f, 0.88f, -15.3f, Vector3.forward); Fixture(null, default, default, 1, new Vector3(-10.7f, 1.5f, -15.3f), 0, new Color(1f, 0.5f, 0.17f), 12, 9, LightmapBakeType.Realtime, false, false, false, 0, LampFlicker.Kind.Fire);
        }

        static void Probes()
        {
            k.Group("Reflections"); void R(float x0, float x1, float y0, float y1, float z0, float z1, int res = 256) => k.Reflection(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), res, 0.6f); void In(float x0, float x1, float y0, float y1, float z0, float z1) => k.Indoor(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0));
            R(-15.6f, -1, 0, CeilG, -12.84f, -3.84f); R(-15.6f, -1, 0, CeilG, -3.6f, -0.4f); R(-15.6f, -12.4f, 0, CeilG, -0.4f, 12.4f); R(-0.6f, 15.4f, 0, CeilG, -12.84f, -0.4f); R(-15.6f, 1.7f, Up, CeilU, -3.6f, -0.4f); R(1.7f, 19, Up, CeilU, -3.6f, -0.4f); R(-15.6f, -1, Up, CeilU, -9.2f, -3.84f); R(-0.6f, 7.4f, Up, CeilU, -12.84f, -3.84f); R(-24.4f, -12.4f, 0, CeilG, 12.6f, 20.6f); R(-30, -16, Low, CeilB, -0.4f, 9.6f); R(-20.2f, -16, 0, CeilU, -12.84f, -3.84f, 128); R(9.7f, 25.3f, 0, 11, 2.2f, 17.8f); R(-12, 13, 0, 14, 0, 26);
            In(-20.4f, 19.2f, -0.2f, 8, -13, -0.2f); In(-15.8f, -12.2f, -0.2f, 4, -0.2f, 12.4f); In(-24.6f, -12.2f, -0.2f, 4, 12.4f, 20.8f); In(-30.2f, -11.9f, -2.9f, 2.4f, -0.6f, 9.8f); In(9.9f, 25.1f, -0.2f, 12, 2.6f, 17.4f);
        }
    }
}
