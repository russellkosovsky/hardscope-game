using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// The killstreak's bomb from the flash to the last smoke, on one clock. Sits on explosion/nuke, whose origin lies 900 m from the eye with +Z towards it.
    /// First the light: a sun of its own low over the ground, so everything throws a long shadow at the player, and a picture burnt white. Then the cloud, a simulation of ten seconds shown on one card (Tools/vfx/nuke,
    /// FxNuke.shader). The shock wave is a ball that grows until the eye is inside it, <see cref="Bomb.Arrives"/> seconds after the flash; it drives rings of dust before it and lifts dust from whatever it passes. After it the air stays brown.
    /// Everything is made once and costs nothing while no bomb falls.
    /// </summary>
    public class NukeBlast : MonoBehaviour
    {
        [Tooltip("Shared materials, copied on first use")] public Material cloud, front, shock;
        [Tooltip("Pictures of the cloud: first one in seconds of the simulation, seconds between two, how many")] public Vector3 film = new(0.75f, 0.25f, 40); public Vector2Int sheet = new(8, 5), frontSheet = new(2, 4);
        [Tooltip("Each picture's half width and height in metres")] public Vector2[] frames;
        [Tooltip("Dust that jumps up where the wave passes")] public ParticleSystem line;

        const float Away = 900f, K = 0.87f /* metres here for one of the simulation: as tall as the picture when the wave arrives */, Arrives = Bomb.Arrives; const int Spots = 56;
        static readonly int Foot = Id("_Foot"), RightId = Id("_Right"), AwayId = Id("_Away"), Size = Id("_Size"), Grid = Id("_Grid"), CellA = Id("_CellA"), CellB = Id("_CellB"), Step = Id("_Step"), Fire = Id("_Fire"), HaloAt = Id("_HaloAt"), HaloTint = Id("_HaloTint"), Halo = Id("_Halo"),
            SunFrom = Id("_SunFrom"), SunTint = Id("_SunTint"), Ring = Id("_Ring"), Play = Id("_Play"), Glow = Id("_Glow"), Wave = Id("_Wave");
        static int Id(string n) => Shader.PropertyToID(n);
        struct Spot { public Vector3 At; public float Due; }

        Material _cloud, _halo, _front, _shock; Renderer _cloudR, _haloR, _frontR, _shockR; Light _lamp, _sun; Volume _volume; ColorAdjustments _look; FogVolumeComponent _fog; readonly Spot[] _spots = new Spot[Spots];
        bool _begun, _mine; float _start, _sunPower; int _found; Vector3 _foot, _way, _right, _eye;

        // ---- once
        void Awake()
        {
            _cloud = new Material(cloud); _halo = new Material(cloud); _halo.SetFloat(Halo, 1); _front = new Material(front); _shock = new Material(shock);
            var card = new Mesh { name = "NukeCard" }; card.SetVertices(new Vector3[] { new(-1, 0, 0), new(1, 0, 0), new(-1, 1, 0), new(1, 1, 0) }); card.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            _haloR = Part("Halo", card, _halo, -31); _cloudR = Part("Cloud", card, _cloud, -30); _frontR = Part("Front", Rings(56, 3), _front, 5); _shockR = Part("Shock", Dome(96, 28), _shock, 6);
            var g = new GameObject("Light"); g.transform.SetParent(transform, false); _lamp = g.AddComponent<Light>(); _lamp.type = LightType.Directional; _lamp.shadows = LightShadows.Soft; _lamp.enabled = false;
            var v = new GameObject("Look"); v.transform.SetParent(transform, false); _volume = v.AddComponent<Volume>(); _volume.isGlobal = true; _volume.priority = 55; _volume.enabled = false; var p = ScriptableObject.CreateInstance<VolumeProfile>(); _volume.sharedProfile = p;
            _look = p.Add<ColorAdjustments>(); _look.postExposure.overrideState = _look.saturation.overrideState = _look.colorFilter.overrideState = true;
            _fog = p.Add<FogVolumeComponent>(); foreach (var o in new VolumeParameter[] { _fog.volumetricFogAlbedo, _fog.volumetricFogDensity, _fog.volumetricFogBaseHeight, _fog.volumetricFogMaximumHeight, _fog.analyticFogColor, _fog.analyticFogDensity }) o.overrideState = true;
        }
        Renderer Part(string n, Mesh mesh, Material m, int order)
        {
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 6000); var g = new GameObject(n); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.sortingOrder = order;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.enabled = false; return r;
        }
        static Mesh Rings(int across, int rings)
        {
            var v = new Vector3[(across + 1) * 2 * rings]; var t = new int[across * 6 * rings]; var n = 0; var q = 0;
            for (var k = rings - 1; k >= 0; k--) for (var i = 0; i <= across; i++) { if (i < across) { t[q++] = n; t[q++] = n + 1; t[q++] = n + 2; t[q++] = n + 2; t[q++] = n + 1; t[q++] = n + 3; } var x = i * 2f / across - 1; v[n++] = new Vector3(x, 0, k); v[n++] = new Vector3(x, 1, k); }
            var m = new Mesh { name = "NukeRings" }; m.SetVertices(v); m.SetTriangles(t, 0); return m;
        }
        static Mesh Dome(int round, int up)
        {
            var v = new Vector3[(round + 1) * (up + 1)]; var t = new int[round * up * 6]; var q = 0;
            for (var j = 0; j <= up; j++) for (var i = 0; i <= round; i++) { var a = i * Mathf.PI * 2 / round; var b = Mathf.Lerp(-0.18f, 1, (float)j / up) * Mathf.PI / 2; v[j * (round + 1) + i] = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b)); if (i == round || j == up) continue; var n = j * (round + 1) + i; t[q++] = n; t[q++] = n + 1; t[q++] = n + round + 1; t[q++] = n + 1; t[q++] = n + round + 2; t[q++] = n + round + 1; }
            var m = new Mesh { name = "NukeDome" }; m.SetVertices(v); m.SetTriangles(t, 0); return m;
        }
        void OnDestroy() { foreach (var o in new Object[] { _cloud, _halo, _front, _shock }) if (o) Destroy(o); if (_volume && _volume.sharedProfile) Destroy(_volume.sharedProfile); }

        // ---- each time
        void OnEnable() { _begun = false; SceneManager.sceneUnloaded += Gone; }
        void OnDisable() { SceneManager.sceneUnloaded -= Gone; Sun(false); _cloudR.enabled = _haloR.enabled = _frontR.enabled = _shockR.enabled = _volume.enabled = false; }
        void Gone(Scene _) => gameObject.SetActive(false);
        /// <summary>The streets of Highline lie far below the site, everywhere else the land is level with the map.</summary>
        static float Land() => SceneManager.GetActiveScene().name == "MP_Highline" ? -128f : 0f;
        void Begin()
        {
            _begun = true; _start = Time.time; _found = 0; var toYou = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized; _way = -toYou; _right = Vector3.Cross(Vector3.up, _way);
            _eye = Local.View ? Local.View.transform.position : transform.position + toYou * Away; _foot = new Vector3(_eye.x, Land(), _eye.z) + _way * Away; _sun = RenderSettings.sun; _sunPower = Mathf.Max(2.5f, _sun ? _sun.intensity : 0f);
            var from = _sun ? -_sun.transform.forward : Vector3.up; var tint = _sun ? (Vector4)(_sun.color.linear * _sun.intensity) : Vector4.zero; var seen = new Vector4(Vector3.Dot(from, _right), from.y, Vector3.Dot(from, toYou));
            foreach (var m in _all ??= new[] { _cloud, _halo, _front, _shock }) { m.SetVector(Foot, new Vector4(_foot.x, _foot.y, _foot.z, K)); m.SetVector(AwayId, _way); m.SetVector(RightId, _right); m.SetVector(SunTint, tint); m.SetVector(SunFrom, m == _cloud ? seen : from); }
            _cloud.SetVector(Grid, new Vector4(sheet.x, sheet.y, 1f / sheet.x, 1f / sheet.y)); _front.SetVector(Grid, new Vector4(frontSheet.x, frontSheet.y, 1f / frontSheet.x, 1f / frontSheet.y)); Sun(true); _volume.enabled = true;
        }
        Material[] _all;
        /// <summary>The bomb's light is the main light of the picture while it is stronger than the sun; the sun keeps its baked shadows meanwhile.</summary>
        void Sun(bool bomb) { if (_mine == bomb) return; _mine = bomb; _lamp.enabled = bomb; if (bomb) RenderSettings.sun = _lamp; else if (RenderSettings.sun == _lamp || !RenderSettings.sun) RenderSettings.sun = _sun; }

        // ---- the clock. t: seconds since the flash
        static float Rise(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        /// <summary>How far the wave still has to go: 150 m a second at the end, faster before.</summary>
        static float Left(float t) { var u = Arrives - t; return 150f * u + 36f * u * Mathf.Abs(u); }
        static float DueAt(float metres) => Arrives - (Mathf.Sqrt(22500f + 144f * metres) - 150f) / 72f;
        /// <summary>The cloud's own time. The flash hides its first second; after the wave it slows down, so that it still moves behind the result.</summary>
        static float Cloud(float t) => t < Arrives ? 0.9f + 1.22f * t : 0.9f + 1.22f * Arrives + 0.62f * (t - Arrives);
        static float Height(float s) => 186f + 470f * (1f - Mathf.Exp(-s / 6.5f));
        static float Power(float t) => 70f * Mathf.Exp(-t / 0.35f) + 14f * Mathf.Exp(-t / 0.8f) + 2.2f * Mathf.Exp(-t / 1.8f);
        static Color Heat(float t) => t < 1f ? Color.Lerp(new Color(1, 0.98f, 0.94f), new Color(1, 0.88f, 0.66f), t) : t < 2.2f ? Color.Lerp(new Color(1, 0.88f, 0.66f), new Color(1, 0.62f, 0.32f), (t - 1f) / 1.2f) : Color.Lerp(new Color(1, 0.62f, 0.32f), new Color(1, 0.42f, 0.16f), (t - 2.2f) / 2f);

        void LateUpdate()
        {
            if (!_begun) Begin(); var t = Time.time - _start; var s = Cloud(t); var after = t - Arrives; var warm = Heat(t); var glow = warm.linear * (_sunPower * Power(t));
            // light and look
            if (after > 0.06f) Sun(false); if (_mine) { var up = _foot.y + Height(s) * K - _eye.y; _lamp.transform.rotation = Quaternion.LookRotation(-(_way * Away + Vector3.up * up)); _lamp.color = warm; _lamp.intensity = _sunPower * Power(t); }
            var burnt = 5.5f * Mathf.Exp(-Mathf.Pow(t / 0.95f, 1.6f)); var brown = after < 0 ? 0 : Rise(0, 0.12f, after) * Mathf.Lerp(1, 0.55f, Rise(0.4f, 6, after));
            _look.postExposure.value = burnt - 0.35f * brown; _look.saturation.value = -13f * burnt - 22f * brown; _look.colorFilter.value = Color.Lerp(Color.Lerp(Color.white, new Color(1, 0.93f, 0.84f), Rise(1, 2.2f, t)), new Color(1, 0.90f, 0.77f), brown);
            var air = 0.02f + 0.98f * Rise(0, 0.1f, after) * Mathf.Lerp(1, 0.4f, Rise(0.5f, 5, after)); _fog.volumetricFogAlbedo.value = new Color(0.64f, 0.57f, 0.49f); _fog.volumetricFogDensity.value = 0.013f * air; _fog.volumetricFogBaseHeight.value = _eye.y - 1.6f; _fog.volumetricFogMaximumHeight.value = _eye.y + 50f; _fog.analyticFogColor.value = new Color(0.38f, 0.33f, 0.27f); _fog.analyticFogDensity.value = 0.010f * air;
            // the cloud
            var f = Mathf.Clamp((s - film.x) / film.y, 0, film.z - 1.001f); var a = (int)f; var fa = f - a; var ra = frames[a]; var rb = frames[a + 1]; var end = 1f - Rise(12, 16, t); _cloudR.enabled = _haloR.enabled = true;
            _cloud.SetVector(CellA, Cell(a, ra)); _cloud.SetVector(CellB, Cell(a + 1, rb)); _cloud.SetVector(Size, new Vector4(Mathf.Max(ra.x, rb.x), Mathf.Max(ra.y, rb.y))); _cloud.SetVector(Step, new Vector4(fa, 256f * fa * film.y, 256f * (1 - fa) * film.y, end));
            var cool = 1.18f - 0.18f * Rise(0.6f, 2f, t) - 0.14f * Rise(2.6f, 6f, t) - 0.22f * Rise(5, 11, t); _cloud.SetVector(Fire, new Vector4(1f + 30f * Mathf.Exp(-t / 0.45f), cool, 1.0f, 0.30f));
            var ball = Height(s); var halo = (Vector4)(warm.linear * (0.55f * _sunPower * (6f * Mathf.Exp(-t / 0.7f) + 0.5f * Mathf.Exp(-t / 2.4f)))); foreach (var m in _all) m.SetVector(HaloTint, halo); _halo.SetVector(HaloAt, new Vector4(0, ball)); _halo.SetVector(Size, new Vector4(900, 1500));
            // the wave
            var r = Away - Left(t); var near = after < 0.4f && r > 5; _shockR.enabled = near && r < Away; _frontR.enabled = near; glow *= 0.14f; _front.SetVector(Glow, glow); _shock.SetVector(Glow, glow);
            _shock.SetVector(Wave, new Vector4(r, 0.9f * Rise(0.7f, 1.2f, t) * (1 - Rise(1.7f, 2.9f, t)), 0.9f * Rise(0.6f, 1, t), Rise(1.2f, 2, t))); _front.SetVector(Ring, new Vector4(r, 26, Mathf.Lerp(30, 17, Rise(1, 3.4f, t)), 1.35f)); _front.SetVector(Play, new Vector4(Mathf.Clamp((t - 0.9f) * 2.4f, 0, frontSheet.x * frontSheet.y - 1.001f), 0, 110, Rise(0.9f, 1.6f, t)));
            if (t > 0.4f && _found < Spots) Find(); if (after < 0.1f) Jump(t);
            if (t > 16) gameObject.SetActive(false);
        }
        Vector4 Cell(int n, Vector2 size) => new((n % sheet.x) / (float)sheet.x, 1f - (n / sheet.x + 1) / (float)sheet.y, size.x, size.y);

        /// <summary>Finds places ahead where dust can jump up, a few a frame: every second one from high above (roofs, open ground), the others from eye level.</summary>
        void Find()
        {
            for (var n = 0; n < 4 && _found < Spots; n++, _found++)
            {
                var u = (_found + 0.5f) / Spots; var far = 6f + 74f * Mathf.Pow(u, 1.3f); var side = Mathf.Repeat(_found * 0.618f, 1) * 2 - 1; var p = _eye + Quaternion.AngleAxis(side * 50f, Vector3.up) * _way * far; p.y += _found % 2 == 0 ? 45f : 1.5f;
                _spots[_found] = Physics.Raycast(p, Vector3.down, out var h, 100f, 1 << Layers.Default, QueryTriggerInteraction.Ignore) ? new Spot { At = h.point, Due = DueAt(Vector3.Dot(h.point - _eye, _way)) } : default;
            }
        }
        void Jump(float t)
        {
            if (!line) return; for (var i = 0; i < _found; i++)
            {
                ref var s = ref _spots[i]; if (s.Due <= 0 || t < s.Due) continue; s.Due = 0; var far = Vector3.Distance(s.At, _eye);
                line.Emit(new ParticleSystem.EmitParams { position = s.At + Vector3.up * 0.4f, velocity = Vector3.up * Random.Range(2.5f, 6f) - _way * Random.Range(7f, 15f), startSize = Mathf.Lerp(1.6f, 6f, far / 70f) * Random.Range(0.8f, 1.3f), rotation = Random.Range(-30f, 30f) }, 1);
            }
        }
    }
}
