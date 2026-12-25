using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>A severed piece tumbling through the world. Pooled; wears the material of the body it came from.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Gib : MonoBehaviour
    {
        const float Life = 8f; const int Max = 40;
        static readonly Stack<Gib> Free = new(); static readonly List<Gib> Live = new(Max);      // oldest first; holds exactly the pieces in the world now
        Rigidbody _rb; MeshFilter _filter; MeshRenderer _renderer; CapsuleCollider _capsule; Material _material; float _until; int _bounces;

        static Gib Get()
        {
            while (Free.Count > 0) { var f = Free.Pop(); if (f) return f; }
            var go = new GameObject("Gib") { layer = Layers.Debris }; var g = go.AddComponent<Gib>(); g._rb = go.GetComponent<Rigidbody>(); g._filter = go.AddComponent<MeshFilter>(); g._renderer = go.AddComponent<MeshRenderer>(); g._capsule = go.AddComponent<CapsuleCollider>(); g._rb.interpolation = RigidbodyInterpolation.Interpolate; return g;
        }

        public static Gib Throw(Mesh mesh, Material look, Vector3 position, Quaternion rotation, Vector3 scale, Vector3 velocity, Vector3 spin, float mass)
        {
            while (Live.Count >= Max) { if (Live[0]) Live[0].Recycle(); else Live.RemoveAt(0); }
            var g = Get(); g.gameObject.SetActive(true); g.transform.SetPositionAndRotation(position, rotation); g.transform.localScale = scale; g._filter.sharedMesh = mesh;
            if (!g._material) g._material = new Material(look); else { g._material.shader = look.shader; g._material.CopyPropertiesFromMaterial(look); }
            g._material.SetFloat("_Gone", 0); g._material.SetColor("_BaseColor", Color.white); g._material.SetColor("_GlowColor", Color.black); g._renderer.sharedMaterial = g._material;
            var b = mesh.bounds; var e = b.size; var axis = e.x > e.y && e.x > e.z ? 0 : e.y > e.z ? 1 : 2; g._capsule.direction = axis; g._capsule.center = b.center; g._capsule.height = e[axis] * 0.92f; g._capsule.radius = Mathf.Min(e[(axis + 1) % 3], e[(axis + 2) % 3]) * 0.38f;
            g._rb.mass = mass; g._rb.linearVelocity = velocity; g._rb.angularVelocity = spin; g._until = Time.time + Life + Random.value * 2f; g._bounces = 0; Live.Add(g); return g;
        }

        void OnCollisionEnter(Collision c)
        {
            if (_bounces++ > 1 || c.relativeVelocity.sqrMagnitude < 4f) return; var p = c.GetContact(0); Services.Vfx.Blood(p.point, p.normal, -p.normal, HitZone.Arm, false); Services.Audio.PlayAt(Cues.BodyHit, p.point, 0.5f, 0.8f);
        }
        void Update()
        {
            var left = _until - Time.time; if (left < 1f) _material.SetColor("_BaseColor", new Color(1, 1, 1, Mathf.Clamp01(left))); if (left <= 0f) Recycle();
        }
        void Recycle() { if (!Live.Remove(this)) return; gameObject.SetActive(false); Free.Push(this); }
        void OnDestroy() { Live.Remove(this); if (_material) Destroy(_material); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Forget(default); SceneManager.sceneUnloaded -= Forget; SceneManager.sceneUnloaded += Forget; }
        /// <summary>Pieces that went with their scene still know the mesh and the skin they wore.</summary>
        static void Forget(Scene _) { if (Free.Count > 0 && !Free.Peek()) Free.Clear(); Live.RemoveAll(static g => !g); }
    }
}
