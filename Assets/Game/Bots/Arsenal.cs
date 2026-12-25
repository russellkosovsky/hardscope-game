using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Weapon lookup that never fails: the asked-for gun, else one of the same class, else a plain rifle, so a missing asset cannot stop a match.</summary>
    public static class Arsenal
    {
        static readonly Dictionary<string, WeaponClass> Classes = new() { ["carbine"] = WeaponClass.AssaultRifle, ["ak"] = WeaponClass.AssaultRifle, ["smg45"] = WeaponClass.Smg, ["smg9"] = WeaponClass.Smg, ["longbow"] = WeaponClass.Sniper, ["warden"] = WeaponClass.Sniper, ["reaper"] = WeaponClass.Sniper, ["spx"] = WeaponClass.Shotgun, ["sawnoff"] = WeaponClass.Shotgun, ["lmg"] = WeaponClass.Lmg, ["p9"] = WeaponClass.Pistol, ["r357"] = WeaponClass.Pistol };
        static readonly Dictionary<string, WeaponDef> Made = new();

        public static WeaponDef Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var w = WeaponCatalog.Get(id); if (w) return w;
            var known = Classes.TryGetValue(id, out var cls); var cat = WeaponCatalog.Instance;
            if (known && cat) foreach (var x in cat.weapons) if (x && x.weaponClass == cls) return x;
            if (Made.TryGetValue(id, out w) && w) return w;
            w = ScriptableObject.CreateInstance<WeaponDef>(); w.name = w.id = w.displayName = w.audioId = id; w.weaponClass = known ? cls : WeaponClass.AssaultRifle; w.hideFlags = HideFlags.DontSave;
            switch (w.weaponClass)
            {
                case WeaponClass.Sniper: w.fireMode = FireMode.Bolt; w.rpm = 60; w.rechamberTime = 0.85f; w.magSize = 5; w.damageByRange = new[] { new DamagePoint(0, 110) }; w.adsInTime = 0.24f; w.adsZoom = 5; w.scopeOverlay = true; w.hipSpread = 5; w.hipSpreadMax = 9; w.recoilPattern = new[] { new Vector2(0.4f, 4f) }; w.botRange = new Vector2(12, 90); w.botBurst = Vector2Int.one; w.loudness = 80; w.maxPierce = 3; break;
                case WeaponClass.Smg: w.rpm = 900; w.damageByRange = new[] { new DamagePoint(0, 28), new DamagePoint(12, 28), new DamagePoint(28, 17) }; w.adsInTime = 0.18f; w.botRange = new Vector2(2, 20); w.botBurst = new Vector2Int(5, 12); w.moveScale = 1.05f; break;
                case WeaponClass.Shotgun: w.fireMode = FireMode.Pump; w.rpm = 75; w.rechamberTime = 0.7f; w.pellets = 8; w.magSize = 7; w.damageByRange = new[] { new DamagePoint(0, 20), new DamagePoint(8, 18), new DamagePoint(18, 5) }; w.botRange = new Vector2(1, 9); w.botBurst = Vector2Int.one; break;
                case WeaponClass.Lmg: w.rpm = 680; w.magSize = 100; w.reloadTime = 5; w.reloadEmptyTime = 5.5f; w.moveScale = 0.88f; w.adsInTime = 0.34f; w.botRange = new Vector2(8, 55); w.botBurst = new Vector2Int(6, 16); break;
                case WeaponClass.Pistol: w.fireMode = FireMode.Semi; w.rpm = 420; w.magSize = 15; w.damageByRange = new[] { new DamagePoint(0, 30), new DamagePoint(15, 28), new DamagePoint(35, 18) }; w.adsInTime = 0.14f; w.reloadTime = 1.4f; w.reloadEmptyTime = 1.7f; w.drawTime = 0.3f; w.isSecondary = true; w.botRange = new Vector2(1, 16); w.botBurst = new Vector2Int(2, 5); break;
            }
            return Made[id] = w;
        }
        /// <summary>A gun of this game, not just a name somebody has sent.</summary>
        public static bool Known(string id) => !string.IsNullOrEmpty(id) && (Classes.ContainsKey(id) || WeaponCatalog.Get(id));
        public static bool IsSniper(string id) { var w = Get(id); return w && w.IsSniper; }
    }
}
