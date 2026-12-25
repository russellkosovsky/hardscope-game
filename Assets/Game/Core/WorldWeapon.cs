using UnityEngine;

namespace Hardscope
{
    /// <summary>On the root of every third-person weapon prefab. Origin at the right-hand grip, +Z toward the muzzle.</summary>
    public class WorldWeapon : MonoBehaviour
    {
        public Transform muzzle, leftHandGrip, ejectPort;
        [Tooltip("Optional. Where the right wrist sits. Both hand transforms are wrist frames: +Z from wrist to knuckles, +Y out of the back of the hand")] public Transform rightHandGrip;
        public Renderer[] renderers;
        [Tooltip("Optional. Materials before and after The Forge")] public ForgeSkin[] forgeSkins;

        /// <summary>Puts on (or takes off) the Forge finish. Safe to call on a weapon that has none.</summary>
        public void SetUpgraded(bool upgraded) => ForgeSkin.Apply(forgeSkins, upgraded);
    }
}
