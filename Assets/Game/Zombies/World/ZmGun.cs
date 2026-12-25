using UnityEngine;

namespace Hardscope
{
    /// <summary>Weapon models as exhibits: on a wall, over the crate, in the Forge.</summary>
    public static class ZmGun
    {
        /// <summary>The gun side-on in the parent's XY plane, muzzle toward +X, centred on the parent.</summary>
        public static GameObject Show(WeaponDef def, Transform parent, bool forged, Temper temper = Temper.None)
        {
            GameObject g;
            if (def.worldPrefab) { g = Object.Instantiate(def.worldPrefab, parent, false); g.transform.localRotation = Quaternion.LookRotation(Vector3.right); if (g.TryGetComponent<WorldWeapon>(out var w)) { w.SetUpgraded(forged); Tempering.Paint(g, temper); } }
            else g = ZmArt.Spawn("Gun", parent, new Vector3(0.8f, 0.18f, 0.06f));
            foreach (var c in g.GetComponentsInChildren<Collider>()) c.enabled = false;
            var renderers = g.GetComponentsInChildren<Renderer>(); if (renderers.Length == 0) return g;
            var b = renderers[0].bounds; foreach (var r in renderers) if (r.enabled) b.Encapsulate(r.bounds);
            g.transform.position += parent.position - b.center; return g;
        }
    }
}
