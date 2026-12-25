using UnityEngine;

namespace Hardscope
{
    /// <summary>One gun on the rack. Use it to take it; it stays on the rack for the next time.</summary>
    public class WeaponRack : MonoBehaviour, IInteractable
    {
        public string weaponId; WeaponDef _def; WeaponDef Def => _def ? _def : _def = WeaponCatalog.Get(weaponId);
        public string Prompt(Actor user) => !Def || Local.Player == null || Local.Player.CurrentWeapon == Def ? null : "Take the " + Def.displayName;
        public float HoldSeconds => 0; public bool RepeatWhileHeld => false;
        public void Interact(Actor user) { var p = Local.Player; if (p == null || !Def) return; p.GiveWeapon(Def); p.RefillAmmo(true); }
    }
}
