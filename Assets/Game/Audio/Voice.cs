using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Hardscope.Audio.Tests"), InternalsVisibleTo("Hardscope.Audio.EditorTests")]

namespace Hardscope
{
    /// <summary>One pooled sound source with its own low-pass filter. Levels are worked out here every frame instead of by Unity's roll-off, so distance, walls, ducking and muffling combine predictably.</summary>
    class Voice
    {
        public readonly AudioSource Src; public readonly Transform Tf; readonly AudioLowPassFilter _lpf;
        public SoundCue Cue; public int Serial; public float Start, Audible;
        public bool Free => Cue == null; public bool Dying => _fadeTo <= 0f;
        /// <summary>Crossfade between a near and a far recording of the same thing.</summary>
        public float BandFrom, BandTo; public bool IsFar, NoDuck;
        public float Occlusion, OcclusionTarget, NextCheck;
        Transform _follow; bool _following; float _gain, _pitch, _fade, _fadeTo, _fadeRate, _cut, _volume;

        public Voice(Transform root, int i)
        {
            // Built asleep: a source plays the moment it is added to something awake, and with no clip yet Unity complains about every single one.
            var go = new GameObject("Voice" + i); go.SetActive(false); Tf = go.transform; Tf.SetParent(root, false); Src = go.AddComponent<AudioSource>(); _lpf = go.AddComponent<AudioLowPassFilter>(); _lpf.lowpassResonanceQ = 1f; _lpf.cutoffFrequency = _cut = 22000f;
            Src.playOnAwake = false; Src.dopplerLevel = 0f; Src.rolloffMode = AudioRolloffMode.Custom; Src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AnimationCurve.Constant(0, 1, 1)); Src.maxDistance = 5000f; go.SetActive(true);
        }

        public void Play(SoundCue cue, AudioClip clip, Vector3 at, bool flat, float gain, float pitch, float pan, Transform follow, float delay, float fadeIn, bool loop)
        {
            Cue = cue; Serial++; Start = AudioService.Now + delay; _gain = gain; _pitch = pitch; _follow = follow; _following = follow; _fadeTo = 1f; _fade = fadeIn > 0f ? 0f : 1f; _fadeRate = fadeIn > 0f ? 1f / fadeIn : 0f; _volume = -1f; Occlusion = OcclusionTarget = 0f; NextCheck = 0f; BandTo = 0f; IsFar = NoDuck = false;
            Tf.position = at; Src.clip = clip; Src.loop = loop; Src.spatialBlend = flat ? 0f : 1f; Src.panStereo = pan; Src.priority = 128 - cue.priority * 12; Src.reverbZoneMix = cue.reverb; Src.bypassReverbZones = cue.reverb <= 0f; Src.ignoreListenerPause = cue.bus == AudioBus.Ui;
            if (loop && cue.loop) Src.timeSamples = Random.Range(0, clip.samples);
        }
        public void Begin(float delay) { if (delay > 0.001f) Src.PlayDelayed(delay); else Src.Play(); }
        public void Set(float gain, float pitch) { _gain = gain; _pitch = pitch; }
        public void FadeOut(float seconds) { if (Free) return; _fadeTo = 0f; _fadeRate = 1f / Mathf.Max(0.005f, seconds); }
        public void Cut() { Src.Stop(); Src.clip = null; Cue = null; _follow = null; }

        /// <summary>Returns false when the sound is over.</summary>
        public bool Tick(float dt, in Mix m)
        {
            if (_fadeRate > 0f) { _fade = Mathf.MoveTowards(_fade, _fadeTo, _fadeRate * dt); if (_fade <= 0f && _fadeTo <= 0f) return false; }
            if (!Src.isPlaying && !m.Paused && AudioService.Now > Start + 0.05f) return false;
            if (_following) { if (_follow) Tf.position = _follow.position; else { _following = false; if (Src.loop) FadeOut(0.2f); } }
            var bus = (int)Cue.bus; var g = _gain * _fade * m.Bus[bus]; if (!NoDuck && Cue.bus != AudioBus.Ui) g *= m.Duck; var cut = 22000f;
            if (Src.spatialBlend > 0f)
            {
                var to = Tf.position - m.Ear; var d = to.magnitude; g *= Falloff(d, Cue.near, Cue.far);
                if (BandTo > 0f) { var t = Mathf.InverseLerp(BandFrom, BandTo, d) * Mathf.PI * 0.5f; g *= IsFar ? Mathf.Sin(t) : Mathf.Cos(t); }
                if (!IsFar) cut = 22000f / (1f + Mathf.Pow(d / 30f, 1.6f));
                // The head shadows what is behind you: the only front/back cue two speakers can give.
                if (d > 1f) cut = Mathf.Min(cut, Mathf.Lerp(20000f, 6500f, -Vector3.Dot(to, m.Forward) / d));
                Occlusion = Mathf.MoveTowards(Occlusion, OcclusionTarget, dt * 6f); if (Occlusion > 0f) { cut = Mathf.Min(cut, Mathf.Lerp(9000f, 1100f, Occlusion)); g *= Mathf.Lerp(1f, 0.5f, Occlusion); }
                Src.spread = Mathf.Lerp(110f, 38f, d / 12f);
            }
            if (m.Muffle > 0.001f && Cue.bus != AudioBus.Ui) { cut = Mathf.Min(cut, 20000f * Mathf.Pow(0.025f, m.Muffle)); g *= 1f - 0.4f * m.Muffle; }
            Audible = g; g = Mathf.Min(1f, g); if (Mathf.Abs(g - _volume) > 0.001f || g == 0f) Src.volume = _volume = g;
            if (Mathf.Abs(cut - _cut) > _cut * 0.02f) _lpf.cutoffFrequency = _cut = cut;
            var p = Cue.bus == AudioBus.Ui ? _pitch : _pitch * m.TimePitch; if (Src.pitch != p) Src.pitch = p;
            return true;
        }

        /// <summary>Shallower than real life (3.9 dB per doubling, so a firefight across the map is still a firefight), fading to nothing over the last third.</summary>
        public static float Falloff(float d, float near, float far)
        {
            if (d <= near) return 1f; if (d >= far) return 0f;
            var t = Mathf.InverseLerp(far, far * 0.65f, d); return Mathf.Pow(near / d, 0.65f) * t * t * (3f - 2f * t);
        }
    }

    /// <summary>What every voice needs to know about this frame.</summary>
    struct Mix { public Vector3 Ear, Forward; public float[] Bus; public float Duck, Muffle, TimePitch; public bool Paused; }

    /// <summary>A voice that may have moved on to another sound since.</summary>
    struct VoiceRef
    {
        readonly Voice _v; readonly int _serial; public VoiceRef(Voice v) { _v = v; _serial = v?.Serial ?? 0; }
        public Voice Voice => _v != null && _v.Serial == _serial && !_v.Free ? _v : null;
    }
}
