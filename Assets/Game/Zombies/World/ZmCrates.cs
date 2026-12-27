using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The mystery crate as a system: which spot has it, when it moves on, and what it hands out.</summary>
    public sealed class ZmCrates
    {
        public const int Price = 950, SalePrice = 10;
        readonly List<ZmCrate> _spots = new(); readonly List<WeaponDef> _pool = new(); int _active = -1, _pulls, _duds;
        public bool HasMoved { get; private set; }
        public IReadOnlyList<ZmCrate> Spots => _spots;
        public ZmCrate Active => _active >= 0 ? _spots[_active] : null;
        ZombiesMode Mode => ZombiesMode.Current;

        public ZmCrates(List<MapMarker> marks)
        {
            foreach (var m in marks) { ZmCrate c; try { c = ZmCrate.Create(m, this); } catch (System.Exception e) { Debug.LogException(e, m); continue; } _spots.Add(c); if (_active < 0 && (m.param ?? "").Trim().ToLowerInvariant() == "start") _active = _spots.Count - 1; }
            if (_active < 0 && _spots.Count > 0) _active = 0; Active?.Arrive(true);
        }

        public bool Open(ZmCrate c) => c == Active && c.Here || Mode.PowerUps.CrateSale;
        public int CostNow => Mode.PowerUps.CrateSale ? SalePrice : Price;

        /// <summary>At least three honest pulls, then ever more likely to pack up. Never during a Crate Sale or with nowhere to go.</summary>
        public bool WantsToMove()
        {
            if (_spots.Count < 2 || Mode.PowerUps.CrateSale) return false;
            return ++_pulls > 3 && Random.value < Mathf.Min(0.5f, 0.15f * (_pulls - 3));
        }

        public void MoveOn()
        {
            _pulls = 0; HasMoved = true; var old = _active; do _active = Random.Range(0, _spots.Count); while (_active == old); Active.Arrive(false);
        }
        /// <summary>Guest: the host says where it is now.</summary>
        internal void HearAt(ZmCrate c, bool atOnce) { var i = _spots.IndexOf(c); if (i < 0 || i == _active && c.Here) return; if (Active && Active.Here) Active.Vanish(); _active = i; HasMoved |= !atOnce; c.Arrive(atOnce); }

        /// <summary>A weapon the player does not own, neither in his hands nor in the Forge, by WeaponDef.boxWeight. A crate that learns (ZmShop) leans towards the better ones the later it is and the more of the house is open, and after two duds the next is none.</summary>
        public WeaponDef Roll(ZmPerson who = null)
        {
            _pool.Clear(); var sum = 0f; var all = WeaponCatalog.Instance ? WeaponCatalog.Instance.weapons : null; if (all == null) return null; var learns = Mode.Numbers.shop.crateLearns; var luck = learns ? Luck : 0f;
            for (var least = learns && _duds >= ZmRules.MostDuds ? 2 : 0; _pool.Count == 0 && least >= 0; least -= 2) foreach (var w in all) if (w && w.inCrate && w.boxWeight > 0f && w.weaponClass != WeaponClass.Melee && !(who ?? Mode.Me).Owns(w.id) && ZmRules.CrateTier(w.id) >= least) { _pool.Add(w); sum += Weight(w, luck); }
            if (_pool.Count == 0) return null;
            var r = Random.value * sum; foreach (var w in _pool) { r -= Weight(w, luck); if (r <= 0f) return w; }
            return _pool[^1];
        }
        static float Weight(WeaponDef w, float luck) => w.boxWeight * ZmRules.CrateWeight(ZmRules.CrateTier(w.id), luck);
        /// <summary>0 to 1, see ZmRules.CrateLuck.</summary>
        public float Luck { get { var areas = Mode.Numbers.areas; var open = 0; foreach (var a in areas) if (Mode.Zones.IsOpen(a.zone)) open++; return ZmRules.CrateLuck(Mode.Round, areas.Length == 0 ? 0f : (open - 1f) / Mathf.Max(1, areas.Length - 1)); } }
        /// <summary>This one was really shown, and not the crate's leaving: it counts.</summary>
        public void Given(WeaponDef w) => _duds = ZmRules.CrateTier(w.id) >= 2 ? 0 : _duds + 1;
        /// <summary>Anything from the last roll's pool, for the guns that flicker past.</summary>
        public WeaponDef Tease() => _pool.Count > 0 ? _pool[Random.Range(0, _pool.Count)] : null;
    }
}
