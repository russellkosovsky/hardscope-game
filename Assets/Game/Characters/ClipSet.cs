using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Clips plus what the code must know about them. Made by CharacterBuild.</summary>
    [PreferBinarySerialization]
    public class ClipSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string name; public AnimationClip clip;
            [Tooltip("Ground velocity at normal playback (x right, z forward)")] public Vector2 velocity;
            [Tooltip("Seconds until the blow lands; in a soldier's gait the share of a stride each foot stands")] public float hit;
            public float Speed => velocity.magnitude;
        }
        public Entry[] entries = Array.Empty<Entry>();
        public AvatarMask upperBody;

        public int IndexOf(string n) { for (var i = 0; i < entries.Length; i++) if (entries[i].name == n) return i; Debug.LogError($"{name} has no clip {n}"); return 0; }
        /// <summary>The same, but -1 if there is none.</summary>
        public int Find(string n) { for (var i = 0; i < entries.Length; i++) if (entries[i].name == n) return i; return -1; }
        public int CountOf(string prefix) { var c = 0; foreach (var e in entries) if (e.name.StartsWith(prefix, StringComparison.Ordinal)) c++; return c; }
    }
}
