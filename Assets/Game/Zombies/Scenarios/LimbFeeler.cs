using UnityEngine;

namespace Hardscope
{
    /// <summary>For ZmDeaths: says what a limb of a falling body touches, how hard and how deep. Sits beside its rigidbody.</summary>
    class LimbFeeler : MonoBehaviour
    {
        /// <summary>This shape, the other one, impulse upwards, metres inside each other.</summary>
        public static System.Action<string, string, float, float> Told;
        void OnCollisionEnter(Collision c) => Tell(c);
        void OnCollisionStay(Collision c) => Tell(c);
        static void Tell(Collision c) { if (Told == null || c.contactCount == 0) return; var p = c.GetContact(0); Told(p.thisCollider.name.Replace("Doll_", ""), c.collider.name.Replace("Doll_", ""), c.impulse.y, -p.separation); }
    }
}
