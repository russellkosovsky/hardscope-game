using UnityEngine;

namespace Hardscope
{
    /// <summary>One per map scene, on the root.</summary>
    public class MapInfo : MonoBehaviour
    {
        public string displayName;
        public string ambienceCue;
        [Tooltip("Playable area; outside it players take damage and nukes fall")] public Bounds playArea = new(Vector3.zero, new Vector3(80, 40, 80));
        [Tooltip("Top-down picture of the map covering minimapRect, north (+Z) up")] public Texture2D minimap;
        [Tooltip("World XZ rectangle the minimap covers")] public Rect minimapRect = new(-40, -40, 80, 80);
        public float killY = -15f;
        [Tooltip("Indoor volumes switch reverb and gun tails")] public Collider[] indoorVolumes;
        public static MapInfo Current { get; private set; }
        void Awake() { Current = this; HouseMood.Clear(); }
        void OnDestroy() { if (Current == this) Current = null; }
        public bool IsIndoor(Vector3 p) { if (indoorVolumes != null) foreach (var c in indoorVolumes) if (c && c.bounds.Contains(p) && (c.ClosestPoint(p) - p).sqrMagnitude < 1e-4f) return true; return false; }
    }
}
