using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>How a kind of weapon is carried. Positions are for the grip; angles are pitch (down +), yaw (right +), roll.</summary>
    [Serializable]
    public struct HoldStyle
    {
        [Tooltip("Grip from the right eye, along the aim")] public Vector3 aimed;
        [Tooltip("Grip from the upper chest, along the body")] public Vector3 ready, readyEuler;
        public Vector3 sprint, sprintEuler;
        [Tooltip("The same while he changes the magazine")] public Vector3 load, loadEuler;
        [Tooltip("How far the chest turns side-on")] public float blade;
        [Tooltip("Head tilt onto the stock")] public float cheek;
        [Tooltip("Middle of the butt plate, from the grip. Zero: no stock, nothing to put into the shoulder")] public Vector3 butt;

        static readonly HoldStyle Long = new() { aimed = new(0.02f, -0.135f, 0.19f), ready = new(0.15f, -0.13f, 0.27f), readyEuler = new(9, -9, 0), sprint = new(0.13f, -0.20f, 0.23f), sprintEuler = new(-22, -52, 14), load = new(0.13f, -0.11f, 0.21f), loadEuler = new(-20, -13, 0), blade = 30, cheek = 14 };
        static readonly HoldStyle Short = new() { aimed = new(0.015f, -0.125f, 0.22f), ready = new(0.14f, -0.12f, 0.28f), readyEuler = new(9, -8, 0), sprint = new(0.13f, -0.19f, 0.24f), sprintEuler = new(-26, -46, 14), load = new(0.12f, -0.10f, 0.22f), loadEuler = new(-20, -13, 0), blade = 24, cheek = 12 };
        static readonly HoldStyle Heavy = new() { aimed = new(0.02f, -0.15f, 0.185f), ready = new(0.17f, -0.21f, 0.23f), readyEuler = new(6, -10, 0), sprint = new(0.15f, -0.24f, 0.22f), sprintEuler = new(-14, -50, 10), load = new(0.14f, -0.17f, 0.20f), loadEuler = new(-14, -14, 0), blade = 32, cheek = 14 };
        static readonly HoldStyle Hand = new() { aimed = new(-0.02f, -0.075f, 0.42f), ready = new(0.05f, -0.12f, 0.38f), readyEuler = new(22, -4, 0), sprint = new(0.14f, -0.18f, 0.28f), sprintEuler = new(-38, -18, 0), load = new(0.09f, -0.02f, 0.27f), loadEuler = new(-16, -14, 0), blade = 6, cheek = 3 };

        static readonly HoldStyle Blade = new() { aimed = new(0.10f, -0.30f, 0.38f), ready = new(0.24f, -0.20f, 0.30f), readyEuler = new(-28, -24, 0), sprint = new(0.26f, -0.26f, 0.18f), sprintEuler = new(10, -20, 0), blade = 28, cheek = 0 };

        /// <summary>The style for one particular gun: what matters is how it is built, so the pistol-shaped lightning gun is held like a pistol and a scope is brought up to the eye.</summary>
        public static HoldStyle For(WeaponDef def, WorldWeapon gun)
        {
            var h = For(def.weaponClass); if (!gun || def.weaponClass == WeaponClass.Melee) return h;
            if (gun.leftHandGrip && gun.transform.InverseTransformPoint(gun.leftHandGrip.position).z < 0.06f) h = Hand;
            var top = 0f; var back = 0f; var m = gun.transform.worldToLocalMatrix; foreach (var f in gun.GetComponentsInChildren<MeshFilter>(true)) { if (!f.sharedMesh) continue; var b = f.sharedMesh.bounds; var t = m * f.transform.localToWorldMatrix; for (var i = 0; i < 8; i++) { var c = t.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1))); top = Mathf.Max(top, c.y); back = Mathf.Min(back, c.z); } }
            // Nothing behind the grip to put into the shoulder: held closer, or the front hand does not get to its place.
            if (back < -0.2f) h.butt = new Vector3(0f, def.id switch { "ak" => 0.032f, "longbow" => 0.022f, "warden" => -0.005f, _ => 0.052f }, back);
            else if (h.aimed.z < 0.4f) { var far = gun.leftHandGrip ? Mathf.InverseLerp(0.15f, 0.27f, gun.transform.InverseTransformPoint(gun.leftHandGrip.position).z) : 1f; h.aimed.z -= 0.08f * far; h.ready.z -= 0.06f; h.blade += 6f; }
            // A long way from the butt to the front hand: more side-on, or his left arm is too short.
            if (h.butt.z < 0f && gun.leftHandGrip) { var more = Mathf.Clamp((gun.transform.InverseTransformPoint(gun.leftHandGrip.position).z - back - 0.50f) * 120f, 0f, 12f); h.blade += more; h.readyEuler.y -= more * 0.5f; }
            if (top > 0.02f) h.aimed.y = -Mathf.Clamp(top - 0.024f, 0.045f, 0.185f); return h;
        }
        public static HoldStyle For(WeaponClass c) => c switch
        {
            WeaponClass.Pistol => Hand, WeaponClass.Melee => Blade, WeaponClass.Smg => Short, WeaponClass.Lmg or WeaponClass.Launcher or WeaponClass.Special => Heavy, _ => Long
        };
    }
}
