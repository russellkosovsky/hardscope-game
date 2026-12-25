using UnityEngine;

namespace Hardscope
{
    /// <summary>A bone collider on Layers.Hitbox. Bullets strike these; Owner takes the damage.</summary>
    public class Hitbox : MonoBehaviour
    {
        public Actor Owner;
        public HitZone Zone;
        void Awake() { if (!Owner) Owner = GetComponentInParent<Actor>(); }
    }
}
