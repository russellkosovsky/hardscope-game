using UnityEngine;

namespace Hardscope
{
    /// <summary>Optional, on a collider of glass or above it, for a pane that should not behave as glass of its kind does by itself.</summary>
    public class GlassHint : MonoBehaviour
    {
        public enum Kind { Auto, /// <summary>Holes, cracks, large sharp pieces.</summary>
            Window, /// <summary>One hit and all of it goes white, then rains down in small dice.</summary>
            Safety, Never }
        public Kind kind;
        [Tooltip("Rifle hits it takes. 0 = as usual for its size")] public int hits;
        [Tooltip("Once it is gone people may go through. Otherwise the opening stays shut for bodies")] public bool passable;
    }
}
