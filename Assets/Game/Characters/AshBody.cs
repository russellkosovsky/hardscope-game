using UnityEngine;

namespace Hardscope
{
    /// <summary>A body that the wave of the Nuke has caught: holes with burning rims eat it up while physics throws it, flakes and embers stream off it (zm/ash), and before it comes to rest nothing is left.</summary>
    sealed class AshBody
    {
        const float Seconds = 1.25f;
        static readonly int Ash = Shader.PropertyToID("_Ash"), Burn = Shader.PropertyToID("_Burn");
        BodyRig _rig; float _at = -1f;
        public bool On => _at >= 0f;

        /// <param name="along">The long axis of the body.</param>
        public void Light(BodyRig rig, Transform trunk, Vector3 along, float size = 1f) { if (On) return; _rig = rig; _at = Time.time; if (rig.IsVisible) Services.Vfx.Play("zm/ash", trunk.position, Quaternion.LookRotation(along), trunk, size); }
        /// <returns>True once nothing is left.</returns>
        public bool Tick()
        {
            var t = (Time.time - _at) / Seconds; _rig.Material.SetFloat(Burn, Mathf.Clamp01(t * 7f)); _rig.Material.SetFloat(Ash, Mathf.Clamp(0.03f + 0.99f * Mathf.Pow(t, 1.35f), 0f, 1.02f)); return t >= 1f;
        }
        public void Reset() { if (!On) return; _at = -1f; _rig.Material.SetFloat(Ash, 0f); _rig.Material.SetFloat(Burn, 0f); }
    }
}
