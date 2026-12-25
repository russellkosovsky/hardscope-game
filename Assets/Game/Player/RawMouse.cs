using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Mouse counts straight from the hardware through a small GameController plugin (Tools/native/mouse), because macOS accelerates ordinary mouse deltas.
    /// Falls back to the ordinary deltas whenever the plugin is missing or silent.
    /// </summary>
    public static class RawMouse
    {
        /// <summary>Hands over the counts since the last call, y up, and returns how many events they came from.</summary>
        public delegate int Counter(out float x, out float y);
        const float Quiet = 0.25f;
        static Counter _take; static bool _tried; static float _seen = -99f, _read = -99f;

        /// <summary>True while real mouse counts are arriving.</summary>
        public static bool Live => _take != null && Time.realtimeSinceStartup - _seen < Quiet;

        /// <summary>This frame's movement in counts, y up. The fallback is used only when the raw path has been quiet, so nothing is counted twice.</summary>
        public static Vector2 Read(Vector2 fallback)
        {
            if (!_tried) Start();
            if (_take == null) return fallback;
            var now = Time.realtimeSinceStartup; var away = now - _read > Quiet; _read = now;
            if (_take(out var x, out var y) > 0)
            {
                _seen = now;
                // Nobody asked for a while (menus, loading): what the mouse did there is not a turn of the head.
                return away ? Vector2.zero : new Vector2(x, y);
            }
            return Live ? Vector2.zero : fallback;
        }

        /// <summary>Reads from somewhere else: for tests.</summary>
        public static void Connect(Counter counter) { _tried = true; _take = counter; _seen = _read = -99f; }

        static void Start()
        {
            _tried = true;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            try { if (HsMouse_Start() == 1) _take = HsMouse_Take; } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { Debug.Log("Raw mouse plugin not found, using system mouse deltas"); }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { _tried = false; _take = null; _seen = _read = -99f; }

        [DllImport("HsMouse")] static extern int HsMouse_Start();
        [DllImport("HsMouse")] static extern int HsMouse_Take(out float x, out float y);
    }
}
