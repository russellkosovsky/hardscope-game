using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The camo patterns as small opaque pictures (in the pattern itself alpha is depth). Made when first asked for, let go with the page that shows them.</summary>
    public static class Swatches
    {
        static readonly Dictionary<string, RenderTexture> Made = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Made.Clear();
        /// <summary>Null when there is no such pattern.</summary>
        public static Texture Of(string id)
        {
            if (string.IsNullOrEmpty(id)) return null; if (Made.TryGetValue(id, out var t) && t) return t; var pattern = Resources.Load<Texture2D>("Camos/" + id); if (!pattern) return null;
            t = new RenderTexture(256, 192, 0, RenderTextureFormat.RGB111110Float) { name = "Swatch " + id }; Graphics.Blit(pattern, t, new Vector2(0.62f, 0.465f), new Vector2(0.1f, 0.2f)); return Made[id] = t;
        }
        public static void Release() { foreach (var t in Made.Values) if (t) { t.Release(); Object.Destroy(t); } Made.Clear(); }
    }
}
