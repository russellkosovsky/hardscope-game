using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Where the light of every live lamp of a map of rooms falls, as balls, worked out by its builder. It brings ShadowSight to the map; nothing else uses the balls today.
    /// Tried on 24 December 2026 and taken out again: lamps whose light nobody can see at rest. On a quiet Mac it won 0.1 ms of 26, and lamps without a shadow shine through walls, so rooms grew brighter and darker as one passed a door. Commit 8cfafb47 has it.
    /// </summary>
    public class LampSight : MonoBehaviour
    {
        [Serializable] public class Lamp { public Light light; public Vector4[] balls; }
        public Lamp[] lamps = Array.Empty<Lamp>();
        void OnEnable() { if (!GetComponent<ShadowSight>()) gameObject.AddComponent<ShadowSight>(); }
    }
}
