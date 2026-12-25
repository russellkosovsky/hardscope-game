using UnityEngine;

namespace Hardscope
{
    /// <summary>A plain stand-in gun for a weapon that has no viewmodel, so a missing asset never leaves empty hands.</summary>
    public static class BoxViewmodel
    {
        static Material _dark;

        public static ViewmodelRig Create(WeaponDef def, Transform parent)
        {
            var root = new GameObject("VM_" + def.id); root.transform.SetParent(parent, false); var rig = root.AddComponent<ViewmodelRig>(); rig.clips = System.Array.Empty<VmClip>();
            if (!_dark) { _dark = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.07f, 0.075f, 0.08f) }; _dark.SetFloat("_Smoothness", 0.45f); _dark.SetFloat("_Metallic", 0.6f); }
            var gun = new GameObject("Gun").transform; gun.SetParent(root.transform, false); rig.weaponRoot = gun; var pistol = def.weaponClass is WeaponClass.Pistol or WeaponClass.Melee; var length = pistol ? 0.17f : def.IsSniper ? 0.75f : 0.5f;
            Part(gun, new Vector3(0, 0, length * 0.25f), new Vector3(0.035f, 0.05f, length * 0.6f)); Part(gun, new Vector3(0, 0.008f, length * 0.75f), new Vector3(0.016f, 0.016f, length * 0.6f)); Part(gun, new Vector3(0, -0.075f, 0), new Vector3(0.028f, 0.11f, 0.045f));
            if (!pistol) { Part(gun, new Vector3(0, -0.09f, 0.13f), new Vector3(0.024f, 0.15f, 0.055f)); Part(gun, new Vector3(0, -0.02f, -0.16f), new Vector3(0.03f, 0.08f, 0.2f)); }
            var sight = 0.045f; if (def.IsSniper) { Part(gun, new Vector3(0, 0.07f, 0.1f), new Vector3(0.045f, 0.045f, 0.26f)); sight = 0.07f; } else { Part(gun, new Vector3(0, 0.037f, length), new Vector3(0.004f, 0.018f, 0.006f)); Part(gun, new Vector3(0.008f, 0.037f, 0.02f), new Vector3(0.006f, 0.016f, 0.006f)); Part(gun, new Vector3(-0.008f, 0.037f, 0.02f), new Vector3(0.006f, 0.016f, 0.006f)); }
            rig.muzzle = Point(gun, new Vector3(0, 0.008f, length * 1.06f)); rig.ejectPort = Point(gun, new Vector3(0.02f, 0.02f, 0.08f)); rig.sight = Point(gun, new Vector3(0, sight, 0.02f));
            rig.hipPosition = new Vector3(0.11f, -0.13f, pistol ? 0.34f : 0.28f); rig.adsPosition = new Vector3(0, -sight, pistol ? 0.36f : 0.24f);
            rig.weaponRenderers = root.GetComponentsInChildren<Renderer>(); return rig;
        }

        static Transform Point(Transform parent, Vector3 at) { var t = new GameObject("Point").transform; t.SetParent(parent, false); t.localPosition = at; return t; }
        static void Part(Transform parent, Vector3 at, Vector3 size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = _dark;
        }
    }
}
