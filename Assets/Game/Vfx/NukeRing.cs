using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// The Nuke of Zombies, the little brother of <see cref="NukeBlast"/>: it goes off in the player's hand. Lives beside the effects service, hears WorldMoment.Nuke when it is taken, and keeps the clock of <see cref="SmallBomb"/>, as the dead do.
    /// First a breath: the rain hangs still and the picture dims. Then the flash (the mode plays zm/nuke with it), and a ring that runs over the floor until it has left the map: a wall of light and dust if zm/nuke brings one (its part "Wave", FxNukeRing.shader).
    /// What it passes answers: dust jumps, puddles splash, lamps sink twice, panes break. Costs nothing while no bomb goes off.
    /// </summary>
    public class NukeRing : MonoBehaviour
    {
        const float Chest = 1.15f, Step = 1.7f /* metres from one circle of dust to the next */, Reach = 24f, Far = 42f, Flicker = 0.7f, PaneReach = 16f, Over = 3f; const int MaxLamps = 96, MaxPanes = 14;
        static readonly int Centre = Shader.PropertyToID("_Centre"), Ring = Shader.PropertyToID("_Ring"), Air = Shader.PropertyToID("_Air");
        struct Lamp { public Light L; public float Full, Due, Wrote; }

        Material _wave; Mesh _mesh; Renderer _ball; Volume _volume; ColorAdjustments _look; readonly Lamp[] _lamps = new Lamp[MaxLamps]; readonly List<Light> _found = new(), _some = new(); int _lampCount; ulong _scene = ulong.MaxValue; bool _on, _flashed, _open; float _start, _reached, _turn, _exposure, _colour; Vector3 _at;

        /// <param name="wave">The material of the wall of light and dust, or null.</param>
        public void Install(Material wave)
        {
            var o = new GameObject("NukeLook"); o.transform.SetParent(transform, false); _volume = o.AddComponent<Volume>(); _volume.isGlobal = true; _volume.priority = 55; _volume.enabled = false; var p = ScriptableObject.CreateInstance<VolumeProfile>(); _volume.sharedProfile = p; _look = p.Add<ColorAdjustments>(); _look.postExposure.overrideState = _look.saturation.overrideState = true;
            GameEvents.MomentHappened += Happened; SceneManager.sceneUnloaded += Gone; if (!wave) return;
            _wave = new Material(wave); _mesh = new Mesh { name = "NukeRing" }; const float r = 1.2f; var v = new Vector3[8]; for (var i = 0; i < 8; i++) v[i] = new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1) * r;
            _mesh.SetVertices(v); _mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 }, 0); _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            var g = new GameObject("NukeWave"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = _mesh; _ball = g.AddComponent<MeshRenderer>(); _ball.sharedMaterial = _wave; _ball.sortingOrder = 4; _ball.shadowCastingMode = ShadowCastingMode.Off; _ball.receiveShadows = false; _ball.lightProbeUsage = LightProbeUsage.Off; _ball.reflectionProbeUsage = ReflectionProbeUsage.Off; _ball.enabled = false;
        }
        void OnDestroy() { GameEvents.MomentHappened -= Happened; SceneManager.sceneUnloaded -= Gone; End(); if (_wave) Destroy(_wave); if (_mesh) Destroy(_mesh); if (_volume && _volume.sharedProfile) Destroy(_volume.sharedProfile); }
        void Gone(Scene _) => End();
        void End() { if (_ball) _ball.enabled = false; if (_volume) _volume.enabled = false; if (!_on) return; _on = false; RainWeather.Hold = RainWeather.Swept = 0f; for (var i = 0; i < _lampCount; i++) Restore(_lamps[i]); _lampCount = 0; _panes.Clear(); }

        void Happened(MomentEvent e)
        {
            if (e.Kind != WorldMoment.Nuke) return; var again = _on; End(); Ready(); _on = true; _flashed = false; _start = Time.time; _reached = 0f; _at = e.Position; _turn = Random.Range(0f, 360f); _open = !Physics.Raycast(_at + Vector3.up, Vector3.up, 25f, 1 << Layers.Default, QueryTriggerInteraction.Ignore); if (_wave) _wave.SetVector(Centre, new Vector4(_at.x, _at.y + Chest, _at.z, _at.y)); 
            // An override replaces what the map's own look says, so it starts from there.
            if (!again) { var map = VolumeManager.instance.stack?.GetComponent<ColorAdjustments>(); _exposure = map ? map.postExposure.value : 0f; _colour = map ? map.saturation.value : 0f; } _volume.enabled = true;
        }

        static float Rise(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

        void LateUpdate()
        {
            if (!_on) return; var t = Time.time - _start; var u = t - SmallBomb.Breath; var r = SmallBomb.Radius(t);
            // One white moment, over in a fifth of a second; before it the light draws back.
            var white = u < 0f ? 0f : 5.2f * Mathf.Exp(-Mathf.Pow(u / 0.14f, 2f)) + 0.5f * Mathf.Exp(-u / 0.25f); var breath = Rise(0.02f, 0.16f, t) * (u < 0f ? 1f : 0f);
            _look.postExposure.value = _exposure + white - 0.75f * breath; _look.saturation.value = _colour - 40f * breath - 6f * white; if (u > Over) { End(); return; } RainWeather.Hold = breath; RainWeather.Swept = u < 0f ? 0f : Rise(0f, 0.08f, u) * (1f - Rise(0.9f, 2.6f, u));
            if (u < 0f) return; if (!_flashed) { _flashed = true; Lamps(); Windows(); }
            if (_ball && (_ball.enabled = r < Far))
            {
                var fade = 1f - Rise(12f, Far, r); _wave.SetVector(Ring, new Vector4(r, 5.5f * fade * Rise(0f, 0.05f, u), 0.9f * fade * Rise(0.03f, 0.2f, u), t)); _wave.SetVector(Air, new Vector4(_open ? RainWeather.Falling * 0.45f : 0f, 0f));
            }
            Raise(_reached, Mathf.Min(r, Reach)); Stutter(r, u); Shatter(r); _reached = r;
        }

        /// <summary>Circle after circle, wherever there is a floor near the height of the player's: dust jumps away from the player, water where it rains.</summary>
        void Raise(float from, float to)
        {
            var view = Local.View ? Local.View.transform : null;
            for (var c = Mathf.Floor(from / Step) + 1f; c * Step < to; c++)
            {
                var r = c * Step; var n = Mathf.Clamp(Mathf.RoundToInt(5f + r * 0.8f), 6, 16); _turn += 47f;
                for (var i = 0; i < n; i++)
                {
                    var way = Quaternion.Euler(0f, _turn + (i + Random.value * 0.7f) * 360f / n, 0f) * Vector3.forward; var p = _at + way * (r + Random.Range(-0.5f, 0.5f)); if (view && r > 3f && Vector3.Dot(view.forward, (p - view.position).normalized) < 0.15f) continue;
                    if (!Physics.Raycast(p + Vector3.up * 1.7f, Vector3.down, out var h, 4.6f, 1 << Layers.Default, QueryTriggerInteraction.Ignore) || h.normal.y < 0.5f) continue;
                    var wet = RainWeather.Falling > 0.05f && (i + (int)c) % 2 == 0 && !Physics.Raycast(h.point + Vector3.up * 0.1f, Vector3.up, 25f, 1 << Layers.Default, QueryTriggerInteraction.Ignore);
                    Services.Vfx.Dust(wet ? SurfaceType.Water : Surface.Of(h.collider), h.point + Vector3.up * 0.04f, (way + Vector3.up * 0.9f).normalized, wet ? Random.Range(1.6f, 2.4f) : Mathf.Lerp(2f, 3.6f, r / Reach) * Random.Range(0.8f, 1.2f));
                }
            }
        }

        // ---- windows
        readonly Collider[] _near = new Collider[256]; readonly List<(float far, Collider pane)> _panes = new(MaxPanes);
        /// <summary>The nearest panes on its way. They go one a picture at most, so that no picture pays for two.</summary>
        void Windows()
        {
            _panes.Clear(); if (Glass.Current == null) return; var c = _at + Vector3.up * Chest; var n = Physics.OverlapSphereNonAlloc(c, PaneReach, _near, 1 << Layers.BulletClip, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++) if (Glass.Current.Clear(_near[i])) _panes.Add((Vector3.Distance(_near[i].bounds.center, c), _near[i])); _panes.Sort((a, b) => b.far.CompareTo(a.far)); if (_panes.Count > MaxPanes) _panes.RemoveRange(0, _panes.Count - MaxPanes);
        }
        void Shatter(float r)
        {
            if (_panes.Count == 0 || Glass.Current == null || _panes[^1].far > r) return; var p = _panes[^1].pane; _panes.RemoveAt(_panes.Count - 1); if (!p || !Glass.Current.Clear(p)) return;
            var at = p.bounds.center; Glass.Current.Strike(p, at, (at - _at - Vector3.up * Chest).normalized * 9f, 4f, Local.Actor);
        }

        // ---- lamps
        /// <summary>Once a map, while it loads (Prepare): looks up its lights.</summary>
        public void Ready()
        {
            var scene = SceneManager.GetActiveScene(); var id = scene.handle.GetRawData(); if (id == _scene) return; _scene = id; _found.Clear();
            foreach (var root in scene.GetRootGameObjects()) { root.GetComponentsInChildren(true, _some); foreach (var l in _some) if (l.type != LightType.Directional && !l.GetComponentInParent<Actor>(true)) _found.Add(l); }
            // Drawn once with a ring of nothing while the map loads, so that the first flash does not wait for the GPU's program.
            if (!_wave) return; _wave.SetVector(Ring, Vector4.zero); Graphics.RenderMesh(new RenderParams(_wave) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 4000f) }, _mesh, 0, Matrix4x4.identity);
        }
        static float Dip(float t, float from, float to) => t <= from || t >= to ? 0f : Mathf.Sin(Mathf.PI * Mathf.Sqrt((t - from) / (to - from)));
        void Lamps()
        {
            _lampCount = 0; foreach (var l in _found) { if (_lampCount == MaxLamps) break; if (l && l.isActiveAndEnabled && l.intensity > 0.01f) _lamps[_lampCount++] = new Lamp { L = l, Full = l.intensity, Wrote = l.intensity, Due = Vector3.Distance(l.transform.position, _at + Vector3.up * Chest) }; }
        }
        /// <summary>Back to what it was, unless somebody else has set it meanwhile.</summary>
        static void Restore(in Lamp l) { if (l.L && Mathf.Abs(l.L.intensity - l.Wrote) < 0.001f) l.L.intensity = l.Full; }
        /// <summary>As the ring goes by, a lamp goes out, comes back, sinks once more and burns as before: two dips, never a flicker that hurts the eyes.</summary>
        void Stutter(float r, float now)
        {
            for (var i = _lampCount - 1; i >= 0; i--)
            {
                ref var l = ref _lamps[i]; if (l.Due > 0f) { if (r < l.Due) continue; l.Due = -now; } var age = now + l.Due;
                if (!l.L || age > Flicker || Mathf.Abs(l.L.intensity - l.Wrote) > 0.001f) { Restore(l); _lamps[i] = _lamps[--_lampCount]; continue; }
                l.L.intensity = l.Full * (1f - 0.94f * Dip(age, 0f, 0.16f) - 0.55f * Dip(age, 0.24f, Flicker)); l.Wrote = l.L.intensity;
            }
        }
    }
}
