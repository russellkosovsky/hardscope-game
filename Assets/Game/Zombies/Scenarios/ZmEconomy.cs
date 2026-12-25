using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Uses every machine, door, window and power-up once: it must refuse when it should, take the right money and do its job. Ends with Second Wind, death and the saved record.</summary>
    public class ZmEconomy : Scenario
    {
        protected virtual string Map => "Dev_Zombies";
        public override MatchConfig Config => ZmKit.Match(Map);
        ScenarioRunner _t; ZombiesMode _m; ZmTestHero _h;

        void Money(int points) { _m.Refund(points - _m.Points); }
        static Vector3 OnFloor(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 4f, 1 << Layers.Default, QueryTriggerInteraction.Ignore) ? h.point : p;
        void Face(Component c, float back = 1.6f) { var p = c.transform.position; var floor = OnFloor(p + c.transform.forward * back); _h.Teleport(floor, 0); _h.LookAt(new Vector3(p.x, floor.y + 1.1f, p.z)); }
        T Find<T>(System.Func<T, bool> ok = null) where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude).FirstOrDefault(x => ok == null || ok(x));
        /// <summary>The use area must be found the way the player finds it, and cost what it says.</summary>
        void Use(ZmUsable u, int cost, string what)
        {
            Physics.SyncTransforms(); var before = _m.Points; _t.Expect(Physics.OverlapSphere(_h.EyePosition, 1.2f, Layers.InteractMask, QueryTriggerInteraction.Collide).Any(c => c.GetComponent<IInteractable>() == (IInteractable)u), what + ": within reach");
            _t.Expect(!string.IsNullOrEmpty(u.Prompt(_h)), $"{what}: prompt \"{u.Prompt(_h)}\""); u.Interact(_h); _t.Expect(before - _m.Points == cost, $"{what}: cost {cost} (paid {before - _m.Points})");
        }
        void Refuse(ZmUsable u, string what) { var before = _m.Points; u.Interact(_h); _t.Expect(before == _m.Points, what + ": refused"); }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZmKit.Mode && ZmKit.Mode.Phase == MatchPhase.Playing, 5, "mode running"); _m = ZmKit.Mode; _h = ZmKit.Hero; _h.Invulnerable = true; GameSettings.Data.zmBestRound = 0; GameSettings.Data.zmRecords.Clear(); var moments = new System.Collections.Generic.HashSet<WorldMoment>(); void Felt(MomentEvent e) => moments.Add(e.Kind); GameEvents.MomentHappened += Felt;
            yield return Windows(); yield return Doors(); yield return Guns(); yield return Power(); yield return Machines(); yield return Crate(); yield return InTheForge(); yield return Trap(); yield return Drops(); yield return LastStand();
            GameEvents.MomentHappened -= Felt; foreach (WorldMoment k in System.Enum.GetValues(typeof(WorldMoment))) if (k is not (WorldMoment.NukeCountdown or WorldMoment.HoundStrike or WorldMoment.RoundStroke)) t.Expect(moments.Contains(k), "moment raised: " + k);
        }

        IEnumerator Windows()
        {
            var b = _m.Barriers.First(x => _m.Zones.IsOpen(x.Zone)); Face(b, 2.2f); _t.Expect(b.Prompt(_h) == null, "whole window offers nothing"); yield return new WaitForSeconds(0.5f); _t.Shot("window_whole");
            yield return _t.Until(() => _m.Barriers.Any(x => x.PlanksLeft <= 3), 60, "the undead tear planks off"); b = _m.Barriers.First(x => x.PlanksLeft <= 3); Face(b, 2.6f); yield return new WaitForSeconds(0.4f); _t.Shot("window_torn");
            yield return _t.Until(() => _m.Undead.Alive.Any(z => z.State == ZombieActor.Mind.Climbing), 40, "one climbs in"); yield return new WaitForSeconds(0.45f); var c = _m.Undead.Alive.FirstOrDefault(z => z.State == ZombieActor.Mind.Climbing); if (c) { Face(c.Window, 3f); yield return null; _t.Shot("window_climb"); }
            yield return _t.Until(() => _m.Undead.Alive.Any(z => z.State == ZombieActor.Mind.Hunting), 20, "and hunts"); _m.Undead.ClearAll(); _m.Undead.Pending = 1; yield return new WaitForSeconds(0.2f);
            b = _m.Barriers.OrderBy(x => x.PlanksLeft).First(); var missing = 6 - b.PlanksLeft; var had = _m.Points; Face(b, 1.2f); for (var i = 0; i < missing; i++) { b.Interact(_h); yield return new WaitForSeconds(0.3f); }
            _t.Expect(b.PlanksLeft == 6, $"rebuilt {missing} planks"); _t.Expect(_m.Points - had == Mathf.Min(missing * 10, 50 * _m.Round), $"paid {_m.Points - had} for them"); b.Interact(_h); _t.Expect(b.PlanksLeft == 6, "a whole window takes no more"); _h.LookAt(b.transform.position + Vector3.up * 0.6f); yield return null; Face(b, 2.2f); yield return null; _t.Shot("window_fixed");
        }

        IEnumerator Doors()
        {
            foreach (var g in _m.Gates.Where(g => g.Key == ZmGate.Lock.Money).ToList())
            {
                Money(g.Cost - 10); Face(g, g.FreeBehind ? -1.5f : 1.5f); yield return null; Refuse(g, g.name + " without the money"); Money(g.Cost); Use(g, g.Cost, g.name); _t.Expect(g.IsOpen, g.name + " open"); yield return new WaitForSeconds(0.5f); _t.Shot("gate_" + g.name.Replace(" ", "_")); yield return new WaitForSeconds(2.2f);
                var path = new UnityEngine.AI.NavMeshPath(); var a = g.transform.position + g.transform.forward * 1.5f; var b = g.transform.position - g.transform.forward * 1.5f; _t.Expect(UnityEngine.AI.NavMesh.CalculatePath(a, b, -1, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete, g.name + " can be walked through");
                foreach (var z in ZmZones.Split(g.Zones)) _t.Expect(_m.Zones.IsOpen(z), "zone open: " + z);
            }
        }

        IEnumerator Guns()
        {
            foreach (var w in Object.FindObjectsByType<ZmWallBuy>(FindObjectsInactive.Exclude))
            {
                Face(w); if (!w.Gun) { _h.SetGrenades(LethalType.Frag, 1, 0, 0); Money(w.Cost); Use(w, w.Cost, "wall frags"); _t.Expect(HudState.LethalCount == 4, "four frags"); continue; }
                Money(w.Cost - 1); Refuse(w, "wall " + w.Gun.id + " without the money"); Money(w.Cost + w.AmmoCost); yield return null; _t.Shot("wall_" + w.Gun.id + "_chalk"); Use(w, w.Cost, "wall " + w.Gun.id); _t.Expect(_h.HasWeapon(w.Gun.id), "got the " + w.Gun.displayName); _h.Slots[_h.Current].Reserve = 3; Use(w, w.AmmoCost, "ammo for " + w.Gun.id); _t.Expect(_h.Slots[_h.Current].Reserve == w.Gun.reserveAmmo, "reserve full"); Money(5000); Refuse(w, "ammo for a full " + w.Gun.id);
                yield return new WaitForSeconds(0.6f); _t.Shot("wall_" + w.Gun.id + "_hung");
            }
            _t.Expect(_h.Slots.Count == 2, "two slots only");
        }

        IEnumerator Power()
        {
            var perk = Find<ZmPerkMachine>(p => p.Perk.Id == ZmPerks.Ironhide); Money(20000); Face(perk, 2.3f); yield return null; Refuse(perk, "Ironhide without power"); _t.Shot("perk_dark"); var forge = Find<ZmForge>(); Refuse(forge, "Forge without power"); var trap = Find<ZmTrap>(); if (trap) Refuse(trap, "trap without power");
            var s = Find<ZmPowerSwitch>(); Face(s, 1.9f); yield return null; _t.Shot("power_off"); Use(s, 0, "power switch"); yield return _t.Until(() => _m.PowerOn, 3, "power on"); yield return new WaitForSeconds(1.5f); _t.Shot("power_on"); Refuse(s, "switch twice"); yield return new WaitForSeconds(1.2f);
            foreach (var g in _m.Gates.Where(g => g.Key == ZmGate.Lock.Power)) yield return _t.Until(() => g.IsOpen, 6, g.name + " opened with the power");
        }

        IEnumerator Machines()
        {
            foreach (var p in Object.FindObjectsByType<ZmPerkMachine>(FindObjectsInactive.Exclude))
            {
                Money(p.Cost - 1); Face(p, 2.3f); Refuse(p, p.Perk.Name + " without the money"); Money(p.Cost); yield return new WaitForSeconds(1f); _t.Shot("perk_" + p.Perk.Id); Face(p, 1.5f); Use(p, p.Cost, p.Perk.Name); yield return new WaitForSeconds(1.6f); _t.Expect(_m.Perks.Has(p.Perk.Id) && HudState.Perks.Contains(p.Perk.Id), p.Perk.Name + " owned"); _t.Expect(p.Prompt(_h) == null, p.Perk.Name + " only once");
            }
            var m = _h.Modifiers; _t.Expect(_h.MaxHealth == ZombiesMode.Current.Numbers.ironhide && _h.Health == _h.MaxHealth, $"Ironhide: {ZombiesMode.Current.Numbers.ironhide} health"); _t.Expect(m.Reload == 2f && m.FireRate > 1.2f && m.Damage == 2f && m.Sprint > 1.1f && m.AdsSpeed > 1.3f, "all modifiers in place");
            var f = Find<ZmForge>(); Money(4999); Face(f, 2.4f); Refuse(f, "Forge without the money"); Money(5000); yield return new WaitForSeconds(0.5f); _t.Shot("forge_idle"); var gun = _h.CurrentWeapon; Face(f, 1.7f); Use(f, 5000, "Forge"); _t.Expect(!_h.HasWeapon(gun.id), "the gun is in the machine"); yield return new WaitForSeconds(1.35f); Face(f, 2.4f); yield return null; _t.Shot("forge_working"); yield return _t.Until(() => f.Ready, 6, "forged in four seconds"); yield return new WaitForSeconds(0.4f); _t.Shot("forge_ready");
            Face(f, 1.7f); Use(f, 0, "take it"); _t.Expect(_h.HasWeapon(gun.id) && _h.CurrentUpgraded, $"{gun.id} came back forged"); Money(5000); Refuse(f, "forging twice");
        }

        /// <summary>What lies in the Forge is his as much as what he carries: the crate must not sell it to him a second time.</summary>
        IEnumerator InTheForge()
        {
            const int draws = 600; Dictionary<string, int> Draw() { var was = UnityEngine.Random.state; var n = new Dictionary<string, int>(); for (var i = 0; i < draws; i++) if (_m.Crates.Roll() is { } w && w) { n.TryGetValue(w.id, out var k); n[w.id] = k + 1; } UnityEngine.Random.state = was; return n; }
            var f = Find<ZmForge>(); var often = Draw().OrderByDescending(x => x.Value).First(); var id = often.Key; _m.GivePlain(WeaponCatalog.Get(id)); yield return null; Money(5000); Face(f, 1.7f); yield return null; f.Interact(_h); _t.Expect(!_h.HasWeapon(id) && f.Inside && f.Inside.id == id, id + " lies in the Forge");
            var now = Draw(); now.TryGetValue(id, out var again); _t.Expect(now.Count > 0 && again == 0, $"the crate does not offer what lies in the Forge ({id}: {often.Value} of {draws} draws before, {again} now, {now.Count} others)"); yield return _t.Until(() => f.Ready, 8, "it is forged"); Draw().TryGetValue(id, out again); _t.Expect(again == 0, "nor while it waits there");
            f.Interact(_h); yield return new WaitForSeconds(1f); _t.Expect(_h.HasWeapon(id) && _h.CurrentUpgraded && !f.Inside, "and he has it back, forged"); Draw().TryGetValue(id, out again); _t.Expect(again == 0, "what he carries is not offered either");
        }

        IEnumerator Crate()
        {
            var c = _m.Crates.Active; Money(949); Face(c, 2f); Refuse(c, "crate without the money"); yield return new WaitForSeconds(0.3f); _t.Shot("crate_shut"); var pulls = 0; var got = 0;
            for (var i = 0; i < 40 && !_m.Crates.HasMoved; i++)
            {
                c = _m.Crates.Active; Money(950); Face(c, 1.7f); yield return null; if (i == 0) Use(c, 950, "crate"); else c.Interact(_h); pulls++; if (i == 0) { yield return new WaitForSeconds(1.2f); _t.Shot("crate_spinning"); }
                yield return new WaitForSeconds(i == 0 ? 2.2f : 3.4f); if (!c.Offer) { yield return new WaitForSeconds(0.6f); _t.Shot("crate_leaving"); yield return new WaitForSeconds(8f); continue; }
                if (i == 0) _t.Shot("crate_offer"); var w = c.Offer; c.Interact(_h); _t.Expect(_h.HasWeapon(w.id), "crate gave " + w.id); got++; yield return new WaitForSeconds(1.5f);
            }
            _t.Expect(_m.Crates.HasMoved, $"crate moved after {pulls} pulls"); _t.Expect(got >= 3, "at least three guns first"); _t.Expect(_m.Points == 950, "money back when it moves"); c = _m.Crates.Active; Face(c, 2f); yield return new WaitForSeconds(1.5f); _t.Shot("crate_moved"); Money(950); c.Interact(_h); yield return new WaitForSeconds(3.5f); _t.Expect(c.Offer, "works at the new place"); yield return new WaitForSeconds(12f); _t.Expect(!c.Busy, "offer times out");
        }

        IEnumerator Trap()
        {
            foreach (var trap in Object.FindObjectsByType<ZmTrap>(FindObjectsInactive.Exclude)) yield return Trap(trap);
        }
        IEnumerator Trap(ZmTrap trap)
        {
            Money(1000); Face(trap, 1.2f); Use(trap, 1000, trap.name); _t.Expect(trap.Running, "trap runs"); yield return new WaitForSeconds(0.3f); _h.Teleport(OnFloor(trap.transform.position + trap.transform.forward * 3.5f), 0); _h.LookAt(trap.Centre + Vector3.up * 1.2f); yield return null; _t.Shot("trap_on_" + trap.name.Replace(" ", "_")); Refuse(trap, trap.name + " while running");
            var z = _m.Undead.Spawn(UndeadKind.Walker, 150, UndeadGait.Walk); if (z) { z.HuntFrom(trap.Centre); yield return new WaitForSeconds(1.2f); _t.Expect(!z.IsAlive, trap.name + " kills"); }
        }

        IEnumerator Fill(int n) { _m.Undead.ClearAll(); for (var i = 0; i < n; i++) { _m.Undead.Spawn(UndeadKind.Walker, 5000, UndeadGait.Walk); yield return null; } }

        IEnumerator Drops()
        {
            _h.Teleport(MapMarker.Find(MarkerType.ZmPlayerSpawn)[0].transform.position, 90); _h.LookFree(); var at = _h.transform.position; _m.Undead.Pending = 0; yield return Fill(6);
            for (var i = 0; i < 6; i++) _m.PowerUps.Drop((ZmPowerUp)i, at + new Vector3(3.5f, 0, -2.5f + i)); _h.LookAt(at + new Vector3(3.5f, 0.9f, 0)); yield return new WaitForSeconds(0.8f); _t.Shot("powerups"); var live = _m.PowerUps.Live.Count; _t.Expect(live == 6, "six tokens lie there");
            var pts = _m.Points; _m.PowerUps.Collect(ZmPowerUp.DoublePay, at); _m.Earn(10, "Test"); _t.Expect(_m.Points == pts + 20, "Double Pay doubles");
            var ammo = _h.RefillCalls; _m.PowerUps.Drop(ZmPowerUp.Resupply, at); yield return null; yield return null; _t.Expect(_h.RefillCalls == ammo + 1, "Resupply picked up by walking over it");
            _m.PowerUps.Collect(ZmPowerUp.Deathblow, at); yield return null; _t.Expect(_h.Modifiers.Deathblow && HudState.PowerUps.Count == 2, "Deathblow on, two timers on the HUD"); var v = _m.Undead.Alive[0]; v.ApplyDamage(new DamageInfo { Amount = 1, Attacker = _h, Type = DamageType.Bullet, Zone = HitZone.Leg }); _t.Expect(!v.IsAlive, "one point of damage kills a 5000 health zombie");
            foreach (var b in _m.Barriers) { b.Tear(null); b.Tear(null); } pts = _m.Points; _m.PowerUps.Collect(ZmPowerUp.Barricade, at); yield return new WaitForSeconds(0.8f); _t.Expect(_m.BrokenWindows == 0, "Barricade mends all"); _t.Expect(_m.Points == pts + 400, "Barricade pays 200, doubled");
            _m.PowerUps.Collect(ZmPowerUp.CrateSale, at); yield return null; yield return null; var other = _m.Crates.Spots.First(s => s != _m.Crates.Active); Money(10); Face(other, 1.6f); yield return null; Use(other, 10, "Crate Sale at an extra crate"); yield return new WaitForSeconds(3.4f); _t.Expect(other.Offer, "the extra crate works");
            pts = _m.Points; _m.PowerUps.Collect(ZmPowerUp.Nuke, _h.transform.position); yield return new WaitForSeconds(0.4f); _t.Shot("nuke"); yield return new WaitForSeconds(4f); _t.Expect(_m.Undead.Alive.Count == 0, "Nuke clears everyone"); _t.Expect(_m.Points == pts + 800, $"Nuke pays once (got {_m.Points - pts})");
            yield return new WaitForSeconds(32f); _t.Expect(!_h.Modifiers.Deathblow && _m.PowerUps.Live.Count == 0, "effects and tokens run out"); _t.Expect(!other.Prompt(_h)?.Contains("crate") ?? true, "extra crates close after the sale");
        }

        IEnumerator LastStand()
        {
            _h.Teleport(MapMarker.Find(MarkerType.ZmPlayerSpawn)[0].transform.position, 90); _t.Expect(_m.Perks.Count == 6, "still six perks"); _h.Invulnerable = false; _h.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee }); _t.Expect(_h.IsAlive && _h.Downed, "Second Wind: down, not dead"); yield return new WaitForSeconds(1f); _t.Expect(HudState.DownedLeft > 3f, "countdown on the HUD");
            yield return new WaitForSeconds(6f); var kept = Mathf.Max(0, 5 - _m.Numbers.windTakes); _t.Expect(!_h.Downed && _h.Health == (_m.Perks.Has(ZmPerks.Ironhide) ? _m.Numbers.ironhide : 150) && _m.Perks.Count == kept && !_m.Perks.Has(ZmPerks.SecondWind), $"up again, {kept} tonics left ({_m.Perks.Count})"); _m.SkipTo(7); yield return _t.Until(() => _m.Round == 7, 30, "round 7"); _h.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee });
            _t.Expect(!_h.IsAlive && _m.Phase == MatchPhase.Ended, "dead for good"); _t.Expect(GameSettings.Data.Record(Map).round == 7, "best round saved"); _t.Expect(_m.ResultTitle.Contains("7"), _m.ResultTitle); yield return new WaitForSeconds(2f); _t.Shot("game_over");
        }
    }
}
