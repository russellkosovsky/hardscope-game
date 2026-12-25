using UnityEngine;

namespace Hardscope
{
    /// <summary>The guards' ammunition cabinet: fills up whatever gun one holds, also those that hang on no wall. So a gun out of the crate that has been in the Forge need not be given up when it runs dry.</summary>
    public class ZmAmmoLocker : ZmUsable
    {
        ZmShop _shop; string _said; WeaponDef _for; int _step = -1;
        public static ZmAmmoLocker Create(ZmShop shop, Transform root)
        {
            var (at, yaw) = ZmShop.Place(shop.locker); var g = new GameObject("AmmoLocker"); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); var l = g.AddComponent<ZmAmmoLocker>(); l._shop = shop;
            var body = ZmArt.Spawn("AmmoLocker", g.transform, new Vector3(1.1f, 1.7f, 0.45f), new Color(0.16f, 0.18f, 0.12f)); if (!ZmArt.Find("AmmoLocker")) body.transform.localPosition = new Vector3(0, 0, 0.225f);
            Solid(g.transform, new Vector3(0, 0.85f, 0.225f), new Vector3(1.1f, 1.7f, 0.45f)); l.UseArea(new Vector3(0, 1f, 0.95f), new Vector3(1.6f, 1.8f, 1.2f)); return l;
        }

        WeaponDef Held => Mode.Player.CurrentWeapon is { } w && w && w.weaponClass != WeaponClass.Melee ? w : null;
        /// <summary>Points for filling up this gun as it is now; 0: nothing to fill.</summary>
        public int PriceFor(WeaponDef gun) => gun && gun.weaponClass != WeaponClass.Melee && Mode.Player.NeedsAmmo(gun.id) ? _shop.Ammo(gun, Mode.StepOf(gun.id)) : 0;

        public override string Prompt(Actor user)
        {
            var w = Held; if (!w) return null; if (!Mode.Player.NeedsAmmo(w.id)) return "Ammunition is full"; var step = Mode.StepOf(w.id);
            if (w != _for || step != _step) { _for = w; _step = step; _said = Priced((step > 0 && !string.IsNullOrEmpty(w.forgeName) ? w.forgeName : w.displayName) + " ammo", PriceFor(w)); }
            return _said;
        }
        public override void Interact(Actor user)
        {
            var w = Held; var cost = PriceFor(w); if (cost == 0) { Services.Audio.Play2D(Cues.UiDeny); return; }
            if (Mode.Pay(cost, "Ammo")) Mode.Player.AddAmmo(w.id, 9999);
        }
    }
}
