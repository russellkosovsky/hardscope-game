using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// The maps' stairs are walked on as smooth ramps (MapKit: a collider named *_Ramp) that run through the middle of the steps one sees. Good for feet and wheels, but a body that lies on the ramp has the edges of the steps in it, up to 9 cm.
    /// So every ramp gets a second, invisible one along the edges. Only what lies about touches it: the dead, their pieces, and the question where a crawling body lies.
    /// </summary>
    static class StepEdges
    {
        public const int Layer = 16, Mask = Layers.SolidMask | 1 << Layer; const float Half = 0.09f; static Scene _done;

        /// <summary>Once per map, while it is loading: the first body that is built asks for it.</summary>
        public static void Ready()
        {
            var s = SceneManager.GetActiveScene(); if (s == _done) return; _done = s;
            foreach (var c in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude))
            {
                if (!c.sharedMesh || c.gameObject.layer is not (Layers.Default or Layers.Hull) || !c.sharedMesh.name.EndsWith("_Ramp", System.StringComparison.Ordinal)) continue;
                Add("Step_Edges", c.transform, c.sharedMesh, c.sharedMaterial).position += Shift(c);
            }
            // Outside Outpost's wall the ground is only drawn: a body blown over it, or filmed there, went through the sand head first.
            foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude)) if (f.sharedMesh && f.sharedMesh.bounds.size.x > 100f && f.sharedMesh.isReadable && f.name.StartsWith("Valley_", System.StringComparison.Ordinal) && f.sharedMesh.bounds.SqrDistance(Vector3.zero) < 45f * 45f) Add("Ground_Outside", f.transform, f.sharedMesh, null);
        }
        static Transform Add(string name, Transform on, Mesh mesh, PhysicsMaterial made)
        {
            var go = new GameObject(name) { layer = Layer }; go.transform.SetParent(on, false); var e = go.AddComponent<MeshCollider>(); e.sharedMesh = mesh; e.sharedMaterial = made; e.excludeLayers = ~(1 << Layers.Ragdoll | 1 << Layers.Debris); return go.transform;
        }

        /// <summary>Half a step towards the foot of the stairs, so that the top landing stays level. A curved flight has no one direction: that is lifted.</summary>
        static Vector3 Shift(MeshCollider c)
        {
            var b = c.bounds; if (c.sharedMesh.vertexCount > 8 || !c.Raycast(new Ray(new Vector3(b.center.x, b.max.y + 0.5f, b.center.z), Vector3.down), out var h, b.size.y + 1f) || h.normal.y > 0.985f) return Vector3.up * Half;
            var down = new Vector3(h.normal.x, 0, h.normal.z); return down.normalized * (Half * h.normal.y / down.magnitude);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => _done = default;
    }
}
