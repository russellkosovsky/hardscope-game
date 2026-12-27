using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>On the host: the hands of a friend on another Mac. What a machine puts into them goes over the wire, and they know what they hold because that Mac tells it, at the latest right before it uses something.</summary>
    public sealed class FarHands : IPlayer
    {
        enum Do_ : byte { Give, Drop, Refill, Ammo, Slots, Grenades }
        [Flags] enum Bit { Forged = 1, Wants = 2, Switch = 4 }
        readonly NetZombies _wire; readonly NetActor _body; readonly HashSet<string> _guns = new() { "p9" }, _full = new();
        public FarHands(NetZombies wire, NetActor body) { _wire = wire; _body = body; }

        public Actor Actor => _body; public Camera Camera => null; public PlayerModifiers Modifiers { get; } = new();
        public WeaponDef CurrentWeapon { get; private set; } public bool CurrentUpgraded { get; private set; }
        public bool HasWeapon(string id) => _guns.Contains(id);
        public bool NeedsAmmo(string id) => !_full.Contains(id);

        public void GiveWeapon(WeaponDef w, bool upgraded = false, bool switchTo = true) { if (!w) return; _guns.Add(w.id); _full.Add(w.id); _wire.ToHands(_body, m => m.Byte((int)Do_.Give).Text(w.id).Byte((int)w.temper).Byte((int)((upgraded ? Bit.Forged : 0) | (switchTo ? Bit.Switch : 0)))); }
        public void RemoveCurrentWeapon() { if (CurrentWeapon) _guns.Remove(CurrentWeapon.id); var id = CurrentWeapon ? CurrentWeapon.id : ""; CurrentWeapon = null; CurrentUpgraded = false; _wire.ToHands(_body, m => m.Byte((int)Do_.Drop).Text(id)); }
        public void RefillAmmo(bool magazines) => _wire.ToHands(_body, m => m.Byte((int)Do_.Refill).Bool(magazines));
        public void AddAmmo(string id, int rounds) { _full.Add(id); _wire.ToHands(_body, m => m.Byte((int)Do_.Ammo).Text(id).UShort(Mathf.Clamp(rounds, 0, 65535))); }
        public void SetWeaponSlots(int slots) => _wire.ToHands(_body, m => m.Byte((int)Do_.Slots).Byte(slots));
        public void SetGrenades(LethalType lethal, int n, TacticalType tactical, int m) => _wire.ToHands(_body, w => w.Byte((int)Do_.Grenades).Byte((int)lethal).Byte(n).Byte((int)tactical).Byte(m));
        /// <summary>Their own Mac makes the bottle and drinks it: it hears that the machine has served them.</summary>
        public void PlayDrink(Drink bottle) { if (bottle) UnityEngine.Object.Destroy(bottle.gameObject); }
        // Where they stand, whether they are down, what blinds them: their own Mac does that by itself.
        public void Spawn(Vector3 position, float yaw, Loadout loadout) { } public void Teleport(Vector3 position, float yaw) { } public void SetFrozen(bool frozen, bool allowLook = false) { } public void PlayGesture(string id, float seconds) { } public void Flash(float strength, float seconds) { }

        // ---------------------------------------------------------------- their Mac
        internal static void Do(NetReader r, ZombiesMode mode)
        {
            var hands = mode.Player; if (hands == null) return; var me = mode.Me; switch ((Do_)r.Byte())
            {
                case Do_.Give:
                {
                    var gun = WeaponCatalog.Get(r.Text()); var temper = (Temper)r.Byte(); var bits = (Bit)r.Byte(); if (r.Bad || !gun) return; var forged = (bits & Bit.Forged) != 0; if (forged) me.Forged.Add(gun.id); else me.Forged.Remove(gun.id); if (temper != Temper.None) me.Tempered[gun.id] = temper; else me.Tempered.Remove(gun.id);
                    hands.GiveWeapon(Tempering.Forge(gun, temper), forged, (bits & Bit.Switch) != 0); break;
                }
                case Do_.Drop: { var id = r.Text(); if (!r.Bad && hands.CurrentWeapon && hands.CurrentWeapon.id == id) hands.RemoveCurrentWeapon(); break; }
                case Do_.Refill: { var all = r.Bool(); if (!r.Bad) hands.RefillAmmo(all); break; }
                case Do_.Ammo: { var id = r.Text(); var n = r.UShort(); if (!r.Bad) hands.AddAmmo(id, n); break; }
                case Do_.Slots: { var n = r.Byte(); if (!r.Bad) hands.SetWeaponSlots(Mathf.Clamp(n, 1, 3)); break; }
                case Do_.Grenades: { var a = r.Byte(); var n = r.Byte(); var b = r.Byte(); var m = r.Byte(); if (!r.Bad) hands.SetGrenades((LethalType)a, n, (TacticalType)b, m); break; }
            }
        }
        internal static void Write(NetWriter w, IPlayer hands, out NetWriter done)
        {
            var now = hands.CurrentWeapon; w.Byte(HudState.LethalCount).Text(now ? now.id : "").Byte(now ? (int)now.temper : 0).Bool(hands.CurrentUpgraded); var all = WeaponCatalog.Instance.weapons; var n = 0; foreach (var g in all) if (g && hands.HasWeapon(g.id)) n++;
            w.Byte(n); foreach (var g in all) if (g && hands.HasWeapon(g.id)) w.Text(g.id).Bool(hands.NeedsAmmo(g.id)); done = w;
        }
        internal void Read(NetReader r)
        {
            var frags = r.Byte(); var id = r.Text(); var temper = (Temper)r.Byte(); var forged = r.Bool(); int n = r.Byte(); if (r.Bad) return; _guns.Clear(); _full.Clear(); for (var i = 0; i < n; i++) { var g = r.Text(); var wants = r.Bool(); if (r.Bad) return; _guns.Add(g); if (!wants) _full.Add(g); }
            var gun = id == "" ? null : WeaponCatalog.Get(id); CurrentWeapon = gun ? Tempering.Forge(gun, temper) : null; CurrentUpgraded = forged; if (_wire.PersonOf(_body) is { } p) p.Frags = frags;
        }
    }
}
