using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>The player's gun is drawn by a pass of its own (GunPass), so a light can be for the room only or for the gun only.</summary>
    public enum FxLightFor { Everything, Room, OwnGun }

    /// <summary>A handful of real lights shared by every flash, fire and explosion. When all are busy the weakest one gives way.</summary>
    public class FxLights
    {
        public readonly struct Handle { public readonly int Index, Stamp; public Handle(int i, int s) { Index = i; Stamp = s; } }
        struct Slot { public Light L; public Transform T, Follow; public Vector3 Offset; public float Start, Seconds, Intensity, Range; public int Stamp; public bool Busy, Steady; public FxLightFor For; }
        readonly Slot[] _s; int _stamp; bool _split;

        public FxLights(int count, Transform root)
        {
            _s = new Slot[count];
            for (var i = 0; i < count; i++)
            {
                var g = new GameObject("FxLight" + i); g.transform.SetParent(root, false); var l = g.AddComponent<Light>(); l.type = LightType.Point; l.shadows = LightShadows.None; l.enabled = false; l.renderMode = LightRenderMode.ForcePixel; l.GetUniversalAdditionalLightData(); _s[i] = new Slot { L = l, T = g.transform };
            }
        }
        public void Dispose() { GunPicture.Room.Clear(); GunPicture.Own.Clear(); }

        /// <summary>A light for the gun alone is no light of the scene: GunPass puts it into the gun's table of lights in place of one for the room. (URP's own way, light layers, would double every lit shader.)</summary>
        void Tell()
        {
            GunPicture.Room.Clear(); GunPicture.Own.Clear(); foreach (ref var s in _s.AsSpan()) if (s.Busy && s.For != FxLightFor.Everything) (s.For == FxLightFor.Room ? GunPicture.Room : GunPicture.Own).Add(s.L);
        }

        public Handle Add(Vector3 p, in FxLight d, float scale = 1f, Transform follow = null, FxLightFor only = FxLightFor.Everything)
        {
            var best = -1; var low = float.MaxValue; var want = d.intensity * d.range;
            for (var i = 0; i < _s.Length; i++) { if (!_s[i].Busy) { best = i; low = -1; break; } var v = _s[i].L.intensity * _s[i].Range + (_s[i].Steady ? 5f : 0f); if (v < low) { low = v; best = i; } }
            if (best < 0 || low > want) return default;
            ref var s = ref _s[best]; s.Busy = true; s.Stamp = ++_stamp; s.Start = Time.time + d.delay; s.Seconds = Mathf.Max(0.02f, d.seconds); s.Intensity = d.intensity; s.Range = d.range * scale; s.Steady = d.steady; s.Follow = follow; s.For = only; _split |= only != FxLightFor.Everything; s.Offset = d.offset * scale; s.L.color = d.color; s.L.range = s.Range; s.T.position = p + s.Offset; s.L.intensity = d.delay > 0 ? 0 : d.intensity; s.L.enabled = only != FxLightFor.OwnGun; if (_split) Tell();
            return new Handle(best, s.Stamp);
        }
        public void Release(Handle h) { if (h.Stamp == 0 || _s[h.Index].Stamp != h.Stamp) return; ref var s = ref _s[h.Index]; s.Steady = false; s.Start = Time.time; s.Seconds = 0.25f; s.Intensity = s.L.intensity; s.Follow = null; }

        public void Tick()
        {
            var split = _split; _split = false;
            for (var i = 0; i < _s.Length; i++)
            {
                ref var s = ref _s[i]; if (!s.Busy) continue; _split |= s.For != FxLightFor.Everything; var t = Time.time - s.Start; if (t < 0) continue;
                if (s.Follow) s.T.position = s.Follow.position + s.Follow.rotation * s.Offset;
                if (s.Steady) { s.L.intensity = s.Intensity * (0.72f + 0.42f * Mathf.PerlinNoise(Time.time * 8f, i * 7.7f)); continue; }
                var k = 1f - t / s.Seconds; if (k <= 0f) { s.Busy = false; s.L.enabled = false; s.Follow = null; continue; }
                s.L.intensity = s.Intensity * k * k;
            }
            if (split) Tell();
        }
    }
}
