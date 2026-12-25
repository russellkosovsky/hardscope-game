using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Live smoke clouds. The effects module adds them; bots and aim assist ask Blocks before trusting a line of sight.</summary>
    public static class SmokeVolumes
    {
        public struct Volume { public Vector3 Center; public float Radius, Start, End; }

        /// <summary>Metres of thick smoke that hide a person.</summary>
        const float OpaqueDepth = 1.6f;
        const float GrowSeconds = 0.9f, ThinSeconds = 1.5f;
        static readonly List<Volume> Live = new();
        /// <summary>A new cloud, here. For tests that compare what several Macs have seen.</summary>
        public static event System.Action<Vector3> Added;

        public static void Add(Vector3 center, float radius, float seconds)
        {
            Live.RemoveAll(v => Time.time > v.End);
            Live.Add(new Volume { Center = center, Radius = radius, Start = Time.time, End = Time.time + seconds }); Added?.Invoke(center);
        }

        /// <summary>True when smoke hides b from a.</summary>
        public static bool Blocks(Vector3 a, Vector3 b)
        {
            if (Live.Count == 0) return false;
            var d = b - a; var length = d.magnitude; if (length < 0.01f) return false;
            d /= length; var depth = 0f;
            foreach (var v in Live)
            {
                var r = v.Radius * Mathf.Clamp01((Time.time - v.Start) / GrowSeconds) * Mathf.Clamp01((v.End - Time.time) / ThinSeconds);
                if (r <= 0.05f) continue;
                var along = Vector3.Dot(v.Center - a, d); var off = (v.Center - a - d * along).sqrMagnitude;
                if (off >= r * r) continue;
                var half = Mathf.Sqrt(r * r - off);
                depth += Mathf.Max(0f, Mathf.Min(length, along + half) - Mathf.Max(0f, along - half));
                if (depth >= OpaqueDepth) return true;
            }
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Live.Clear(); Added = null; UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= Gone; UnityEngine.SceneManagement.SceneManager.sceneUnloaded += Gone; }
        static void Gone(UnityEngine.SceneManagement.Scene s) => Live.Clear();   // the next match must not have invisible smoke in it
    }
}
