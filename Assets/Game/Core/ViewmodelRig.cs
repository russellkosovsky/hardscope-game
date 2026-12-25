using UnityEngine;

namespace Hardscope
{
    /// <summary>On the root of every first-person weapon prefab. The prefab's origin is the camera; +Z is forward. Built by the armoury, played by the player.</summary>
    public class ViewmodelRig : MonoBehaviour
    {
        public Animator animator;
        public VmClip[] clips;
        [Header("Bones / sockets (children of the animated gun)")]
        public Transform weaponRoot;
        public Transform muzzle, ejectPort;
        [Tooltip("Centre of the rear sight or optic. Its +Z looks down the sights in the idle pose")] public Transform sight;
        [Header("Pose, relative to the camera")]
        public Vector3 hipPosition;
        public Vector3 hipEuler;
        [Tooltip("Root pose that puts 'sight' on the camera axis in the idle pose. Baked by the armoury")] public Vector3 adsPosition;
        public Vector3 adsEuler;
        [Tooltip("Added to the hip pose while sprinting: a shift, and a turn about the right hand")] public Vector3 sprintPosition = new(-0.02f, -0.03f, -0.02f);
        public Vector3 sprintEuler = new(8, -28, 12);
        [Tooltip("Vertical FOV the model was authored for")] public float modelFov = 54f;
        public Renderer[] armRenderers;
        public Renderer[] weaponRenderers;
        [Tooltip("Hidden while the scope overlay is up")] public GameObject[] hideWhenScoped;
        [Tooltip("Optional. Materials before and after The Forge")] public ForgeSkin[] forgeSkins;

        /// <summary>Puts on (or takes off) the Forge finish. Safe to call on a weapon that has none.</summary>
        public void SetUpgraded(bool upgraded) => ForgeSkin.Apply(forgeSkins, upgraded);

        public bool TryGet(VmAction a, out VmClip clip)
        {
            foreach (var c in clips) if (c.action == a && c.clip) { clip = c; return true; }
            clip = default; return false;
        }
    }
}
