using UnityEngine;

namespace Hardscope
{
    /// <summary>Optional override. Without one, the surface is read from the collider's PhysicsMaterial name ("S_Metal", "S_Wood"...), then from the parents, then Concrete.</summary>
    public class SurfaceTag : MonoBehaviour { public SurfaceType type; }
}
