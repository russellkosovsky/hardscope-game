using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    public enum AudioBus { Sfx, Ui, Voice, Music, Ambience }

    /// <summary>One row of Cues.txt plus the clips found in its folder.</summary>
    [Serializable]
    public class SoundCue
    {
        public string id;
        public AudioBus bus;
        [Tooltip("Decibels, on top of clips that are already loudness-matched")] public float volume;
        [Tooltip("Random spread: decibels, semitones")] public float volumeJitter, pitchJitter;
        [Tooltip("Metres: full level up to near, silent at far. far 0 = not in the world (2D)")] public float near, far;
        [Tooltip("0-9. When voices run out the lowest and quietest go first")] public int priority;
        [Tooltip("At most this many at once")] public int max = 4;
        [Tooltip("Seconds in which a repeat is ignored. Two modules playing the same event do not double up")] public float gap;
        [Tooltip("Send to the room reverb, 0-1")] public float reverb;
        [Tooltip("Decibels everything else drops while this plays")] public float duck;
        public bool loop;
        [Tooltip("Clips play in order (open, then close) and start over after this many seconds of rest. 0 = random")] public float inOrder;
        [Tooltip("Never dulled by walls or a roof: the clip already sounds as far away as it should")] public bool clear;
        [Tooltip("Sound takes time to arrive from far away")] public bool delay;
        [Tooltip("Played instead of this one far away, cross-faded between these metres")] public string farCue; public float farFrom, farTo;
        public AudioClip[] clips = Array.Empty<AudioClip>();
    }

    /// <summary>Every sound in the game. Built by Hardscope/Audio/Build Sound Bank from Audio/Clips and Audio/Cues.txt. Never edit by hand.</summary>
    public class SoundBank : ScriptableObject
    {
        public SoundCue[] cues = Array.Empty<SoundCue>();
        Dictionary<string, SoundCue> _byId;
        static SoundBank _i;
        public static SoundBank Instance => _i ? _i : _i = Resources.Load<SoundBank>("SoundBank");

        /// <summary>Null when unknown. weapon/x/y falls back to weapon/any/y, foot/x/y to foot/concrete/y, impact/x to impact/concrete.</summary>
        public SoundCue Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_byId == null) { _byId = new Dictionary<string, SoundCue>(cues.Length * 2); foreach (var c in cues) _byId[c.id] = c; }
            if (_byId.TryGetValue(id, out var cue)) return cue;
            var i = id.LastIndexOf('/'); var last = i < 0 ? "" : id.Substring(i);
            if (id.StartsWith("weapon/")) _byId.TryGetValue("weapon/any" + last, out cue);
            else if (id.StartsWith("foot/")) _byId.TryGetValue("foot/concrete" + last, out cue);
            else if (id.StartsWith("impact/")) _byId.TryGetValue("impact/concrete", out cue);
            else if (id.StartsWith("shell/")) _byId.TryGetValue("shell/rifle", out cue);
            if (cue == null) Debug.LogWarning("No sound for cue " + id);
            return _byId[id] = cue;
        }
        public bool Has(string id) { foreach (var c in cues) if (c.id == id) return c.clips.Length > 0; return false; }
    }
}
