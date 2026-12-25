using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>All weapons. One asset at Resources/WeaponCatalog, owned by the armoury.</summary>
    [CreateAssetMenu(menuName = "Hardscope/Weapon Catalog")]
    public class WeaponCatalog : ScriptableObject
    {
        public WeaponDef[] weapons = Array.Empty<WeaponDef>();
        [Tooltip("frag, sticky, flash, smoke. worldPrefab is the grenade, viewmodelPrefab the throwing arms (put the grenade under ViewmodelRig.weaponRoot until the 'release' moment), blastRadius/blastDamage the bang")]
        public WeaponDef[] grenades = Array.Empty<WeaponDef>();
        static WeaponCatalog _i;
        public static WeaponCatalog Instance => _i ? _i : _i = Resources.Load<WeaponCatalog>("WeaponCatalog");
        public static WeaponDef Get(string id) { var c = Instance; return !c ? null : Find(c.weapons, id) ?? Find(c.grenades, id); }
        public static WeaponDef Get(LethalType t) => t switch { LethalType.Frag => Get("frag"), LethalType.Sticky => Get("sticky"), _ => null };
        public static WeaponDef Get(TacticalType t) => t switch { TacticalType.Flash => Get("flash"), TacticalType.Smoke => Get("smoke"), _ => null };
        static WeaponDef Find(WeaponDef[] list, string id) { foreach (var w in list) if (w && w.id == id) return w; return null; }
    }
}
