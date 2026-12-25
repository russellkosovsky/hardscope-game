using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>
    /// More parts of ZmOdds. deals: walls, Forge, crate, cabinet and tonics used in the wrong moment (a point too few, hands busy, the same gun twice, down on one's knees, left lying), and the books agree with the guns every time.
    /// siege: after the breaker, from many places of the house, are the windows of a Siege ones by which the dead can get here. other: from the middle of a mess on this map to another one, what is left of it there.
    /// </summary>
    public partial class ZmOdds
    {
        static T[] All<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);
        void Money(int n) => _m.Refund(n - _m.Points);

        /// <summary>Hands that hold down what the test says, and press what it says once.</summary>
        sealed class Told : ICommandSource
        {
            public string Held = "", Once = "";
            Button B(string what) { var once = Once.Contains(what); return new Button { Held = once || Held.Contains(what), Down = once }; }
            public void Read(ref PlayerCommand c, float dt) { c = default; c.Fire = B("fire"); c.Ads = B("aim"); c.Reload = B("load"); c.Swap = B("swap"); c.Lethal = B("throw"); c.Melee = B("knife"); Once = ""; }
        }

        // ---- deals

        ZmForge _forge; ZmWallBuy[] _walls; Told _told;

        /// <summary>The guns in hand, the books of the mode and the prices on the walls say the same.</summary>
        void Books(string when)
        {
            var wrong = new List<string>(); var ids = new HashSet<string>(); var n = 0; foreach (var s in Slots())
            {
                n++; var has = !s.Upgraded ? 0 : s.Def.temper == Temper.None ? 1 : 2; if (_m.StepOf(s.Def.id) != has) wrong.Add($"{s.Def.id} was in the Forge {has} times, the books say {_m.StepOf(s.Def.id)}"); if (!ids.Add(s.Def.id)) wrong.Add("two of " + s.Def.id);
                foreach (var w in _walls) if (w.Gun.id == s.Def.id && w.AmmoPrice != _m.Numbers.shop.Ammo(s.Def, has, w.Cost)) wrong.Add($"the wall asks {w.AmmoPrice} for {s.Def.id}, it should be {_m.Numbers.shop.Ammo(s.Def, has, w.Cost)}");
            }
            if (n > 2) wrong.Add(n + " guns"); if (_m.Points < 0 || HudState.Points != _m.Points) wrong.Add($"{_m.Points} points, the HUD shows {HudState.Points}"); if (HudState.Weapon != (_me.Weapons.Current?.Def)) wrong.Add("the HUD shows another gun");
            _t.Expect(wrong.Count == 0, $"{when}: {string.Join(" + ", Slots().Select(s => s.Def.id + " " + _m.StepOf(s.Def.id)))} {string.Join("; ", wrong)}");
        }
        /// <summary>Not for a point less, and for exactly that much.</summary>
        void Exactly(ZmUsable at, int price, Func<bool> done, string what)
        {
            Money(price - 1); at.Interact(_me); if (price > 0) _t.Expect(!done() && _m.Points == price - 1, $"{what}: nothing for a point less than {price}"); Money(price); at.Interact(_me); _t.Expect(done() && _m.Points == 0, $"{what} for {price}, {_m.Points} left");
        }
        IEnumerator In(string when) { var gun = _me.CurrentWeapon; Exactly(_forge, _forge.Price, () => _forge.Inside != null && _forge.Inside.id == gun.id && !_me.HasWeapon(gun.id), $"{gun.id} into the Forge {when}"); yield return null; }
        IEnumerator Out(string when) { yield return _t.Until(() => _forge.Ready, 14, "the Forge has done its work"); _forge.Interact(_me); yield return W(1.6f); yield return Fires(when); Books(when); }
        /// <summary>The gun in hand works: it fires within three seconds.</summary>
        IEnumerator Fires(string when)
        {
            var shots = 0; void Shot(ShotEvent e) { if (e.Shooter == _me) shots++; } GameEvents.ShotFired += Shot; _told.Held = ""; for (var end = Time.time + 3f; Time.time < end && shots == 0;) { _told.Once = "fire"; yield return W(0.12f); } GameEvents.ShotFired -= Shot;
            _t.Expect(shots > 0, $"{when}: {(_me.CurrentWeapon ? _me.CurrentWeapon.id : "no gun")} fires (hands {_me.Weapons.State})");
        }
        IEnumerator Down() { _m.Perks.Grant(ZmPerks.All.First(p => p.Id == ZmPerks.SecondWind)); _me.Invulnerable = false; _me.ApplyDamage(Hit(_me, 1e6f, DamageType.Melee, HitZone.Chest)); yield return null; _t.Expect(_me.Downed && _me.IsAlive, "down"); }
        IEnumerator Up() { yield return _t.Until(() => !_me.Downed && _m.HeroUp, 9, "up again"); _me.Invulnerable = true; }

        IEnumerator Deals()
        {
            var old = _m; GameSession.Restart(); yield return Begins(old); Quiet(); ZmKit.OpenEverything(_m); yield return W(8f); _m.Undead.ClearAll(); var shop = _m.Numbers.shop; var twice = shop.forgeAgainFrom > 0;
            if (twice) { _m.SkipTo(shop.forgeAgainFrom); yield return _t.Until(() => _m.Round == shop.forgeAgainFrom && _m.Undead.Pending > 0, 40, "a round in which the Forge takes a gun twice"); }
            _forge = All<ZmForge>().First(); _walls = All<ZmWallBuy>().Where(w => w.Gun).OrderBy(w => w.Cost).ToArray(); _told = new Told(); var hands = _me.Source; _me.Source = _told; var a = _walls[^1]; var b = _walls.First(w => w.Gun.fireMode == FireMode.Auto && w != a);
            void Bare() { while (_me.Weapons.Current != null) _me.RemoveCurrentWeapon(); }

            Bare(); yield return null; foreach (var u in All<ZmUsable>()) u.Prompt(_me); Books("without a gun"); var locker = All<ZmAmmoLocker>().FirstOrDefault(); if (locker) { Money(9000); locker.Interact(_me); _t.Expect(_m.Points == 9000, "the cabinet takes nothing for no gun"); } Money(9000); _forge.Interact(_me); _t.Expect(_m.Points == 9000, "nor does the Forge"); _told.Once = "knife"; yield return W(1f);
            Exactly(a, a.Cost, () => _me.HasWeapon(a.Gun.id), "from the wall: " + a.Gun.id); Exactly(b, b.Cost, () => _me.HasWeapon(b.Gun.id), "from the wall: " + b.Gun.id); yield return W(2f); Books("two guns from the wall"); yield return Fires("bought");

            // The same gun again from the wall while the first one lies in the Forge: one gun in the end, and the good one.
            yield return In("for the first time"); Money(b.Cost); b.Interact(_me); yield return W(0.5f); Books("the same gun bought meanwhile"); yield return Out("and taken out over it");
            for (var step = 0; step < 3; step++)
            {
                // Ammunition for what he has: not for less, and full afterwards.
                var s = _me.Weapons.Current; s.Reserve = 0; var price = shop.Ammo(s.Def, step == 0 ? 1 : twice ? 2 : 1, b.Cost); var from = step == 1 && locker ? (ZmUsable)locker : b; Exactly(from, price, () => s.Reserve == s.MaxReserve, $"ammunition for {s.Def.id}, {(step == 0 ? "forged once" : "as it is now")}, {(from == b ? "from the wall" : "from the cabinet")}");
                if (!twice) break; if (step == 2) break; var before = s.Def.temper; yield return In(step == 0 ? "for the second time" : "for another effect"); if (step == 0) { yield return Down(); yield return Up(); } yield return Out(step == 0 ? "after one was down meanwhile" : "with another effect"); _t.Expect(_me.CurrentWeapon.id == b.Gun.id && _me.CurrentWeapon.temper != before && _me.CurrentWeapon.temper != Temper.None, $"the effect was {before} and is {_me.CurrentWeapon.temper}");
            }
            // The key pressed twice to take it: it is out and stays out.
            if (twice) { yield return In("once more"); yield return _t.Until(() => _forge.Ready, 14, "ready"); Money(40000); _forge.Interact(_me); yield return W(0.15f); _forge.Interact(_me); yield return W(0.15f); _forge.Interact(_me); yield return W(1f); _t.Expect(_m.Points == 40000 && _me.CurrentWeapon && _me.CurrentWeapon.id == b.Gun.id && _forge.Inside == null, $"taken with a double press: {40000 - _m.Points} points paid, in the hand {(_me.CurrentWeapon ? _me.CurrentWeapon.id : "nothing")}, in the Forge {(_forge.Inside ? _forge.Inside.id : "nothing")}"); if (_forge.Inside) yield return Out("out at last"); }
            // Hands that are busy just now.
            foreach (var busy in new[] { "load", "swap", "aim", "fire", "throw", "knife" })
            {
                Bare(); _m.GivePlain(a.Gun); _m.GivePlain(b.Gun); yield return W(2.2f); var frags = _me.Weapons.LethalCount; if (busy == "load") _me.Weapons.Current.Mag = 1; _told.Once = _told.Held = busy; if (busy is "load" or "swap" or "knife") _told.Held = ""; yield return W(busy == "swap" ? 0.08f : 0.3f); var doing = _me.Weapons.State;
                var gun = _me.CurrentWeapon; yield return In($"with the hands at \"{busy}\" ({doing})"); _t.Expect(_me.Weapons.LethalCount == frags, $"{frags} grenades, now {_me.Weapons.LethalCount}"); _told.Held = ""; yield return Fires("the other gun meanwhile"); yield return Out("out again"); _t.Expect(_me.CurrentWeapon == gun, "it is in the hand");
            }
            // The only gun; and one that is left lying.
            Bare(); _m.GivePlain(b.Gun); yield return W(1.5f); yield return In("as the only one"); _t.Expect(!_me.CurrentWeapon, "empty hands"); foreach (var u in All<ZmUsable>()) u.Prompt(_me); _m.PowerUps.Collect(ZmPowerUp.Resupply, _me.transform.position); _told.Once = "fire"; yield return W(0.3f); yield return Down(); yield return Up(); yield return Out("the only gun out again");
            Bare(); _m.GivePlain(b.Gun); _m.GivePlain(a.Gun); yield return W(1.5f); yield return In("and forgotten"); yield return _t.Until(() => _forge.Ready, 14, "ready"); yield return W(shop.forgeWaits + 1f); _t.Expect(!_forge.Ready && !_forge.Inside, $"after {shop.forgeWaits:0} s the Forge keeps it"); Money(a.Cost); a.Interact(_me); yield return W(1.5f); Books("bought anew"); yield return Fires("bought anew");

            // The crate offers what lies in the Forge; and an offer that waits while one is down.
            var crate = _m.Crates.Active; var offer = typeof(ZmCrate).GetField("_offer", Own); yield return In("while the crate is open"); for (var tries = 0; tries < 4 && crate.Offer == null; tries++) { crate = _m.Crates.Active; Money(ZmCrates.Price); crate.Interact(_me); for (var end = Time.time + 16f; Time.time < end && crate.Offer == null && crate.Busy;) yield return null; yield return W(0.2f); }
            _t.Expect(crate.Offer != null, "the crate offers " + (crate.Offer ? crate.Offer.id : "nothing")); if (crate.Offer != null) { offer.SetValue(crate, a.Gun); yield return Down(); yield return Up(); if (crate.Offer != null) { crate.Interact(_me); yield return W(1.2f); Books("taken after one was down"); } else _t.Log("the offer was over when one was up again"); } yield return Out("the same gun from the crate and from the Forge");

            // Paid for a tonic, and down with the bottle in the hand.
            var bottle = All<ZmPerkMachine>().First(p => p.Perk.Id == ZmPerks.Quickhands); _m.Perks.LoseAll(); Exactly(bottle, bottle.Cost, () => _m.Points == 0, "a tonic"); yield return W(0.4f); yield return Down(); yield return Up(); yield return _t.Until(() => _m.Perks.Has(ZmPerks.Quickhands), 5, "what was paid for works after one was down"); _t.Expect(_me.Modifiers.Reload == 2f && HudState.Perks.Count == _m.Perks.Count, "and does what it says"); yield return Fires("after the bottle");
            _me.Source = hands; _me.Invulnerable = true;
        }

        // ---- a siege at windows from which nobody can come

        IEnumerator Sieges()
        {
            if (!_m.Numbers.HasRhythm) yield break;
            var old = _m; GameSession.Restart(); yield return Begins(old); Quiet(); yield return W(1f); var from = _me.transform.position;
            // What somebody has bought who has thrown the breaker, and the garden besides. The current opens its own doors; the way to the west and to the lawn is shut.
            foreach (var id in new[] { "hall_east", "east_colonnade", "east_bunker", "hall_dining", "dining_rose" }) _m.Gates.First(g => g.name == "Gate " + id).Open(from); _m.TurnPowerOn(); yield return W(12f);
            var siege = (Siege)_m.Events.Find("siege"); var way = new NavMeshPath(); bool Leads(ZmBarrier w) => NavMesh.SamplePosition(w.JustInside, out var h, 1.5f, NavMesh.AllAreas) && NavMesh.CalculatePath(h.position, _m.HeroGround, NavMesh.AllAreas, way) && way.status == NavMeshPathStatus.PathComplete;
            var places = new List<Vector3>(); foreach (var w in _m.Barriers) if (NavMesh.SamplePosition(w.JustInside + w.transform.forward * 3f, out var h, 1.5f, NavMesh.AllAreas) && NavMesh.CalculatePath(from, h.position, NavMesh.AllAreas, way) && way.status == NavMeshPathStatus.PathComplete) places.Add(h.position);
            for (var i = 0; i < 24; i++) { var p = new Vector3(Mathf.Lerp(-39f, -25f, i % 6 / 5f), -1.2f, Mathf.Lerp(-9.5f, 5.5f, i / 6 / 3f)); if (NavMesh.SamplePosition(p, out var h, 1.2f, NavMesh.AllAreas) && NavMesh.CalculatePath(from, h.position, NavMesh.AllAreas, way) && way.status == NavMeshPathStatus.PathComplete) places.Add(h.position); }
            var worst = from; var most = 0; var bad = 0; foreach (var p in places)
            {
                _me.Teleport(p + Vector3.up * 0.05f, 0f); yield return W(2.4f); var fits = siege.Fits; var lost = siege.Windows.Where(w => !Leads(w)).ToList(); if (lost.Count == 0 || !fits) continue; bad++; if (lost.Count > most) { most = lost.Count; worst = p; }
                _t.Log($"at {p:0}: {siege.Windows.Count} windows, but no way here from {string.Join(", ", lost.Select(w => w.name + " in " + w.Zone))}");
            }
            _t.Expect(bad == 0, $"a Siege only counts windows from which they get to the player: {bad} of {places.Count} places are wrong"); 
            // And played there.
            _me.Teleport(worst + Vector3.up * 0.05f, 0f); yield return W(2.4f); _m.Undead.Hold = false; _m.Events.Next = "siege"; _m.SkipTo(9); yield return _t.Until(() => _m.Events.Now is Siege && _m.Undead.Alive.Count > 0, 40, "the Siege begins"); var seen = new HashSet<(ZombieActor, float)>(); var gone = 0; var pulled = 0; _m.Undead.Lost = z => pulled++;
            for (var end = Time.time + 45f; Time.time < end;) { foreach (var z in _m.Undead.Alive) if (z.Window && seen.Add((z, z.BornAt)) && !Leads(z.Window)) gone++; yield return null; }
            _t.Expect(gone == 0, $"at {worst:0}: {seen.Count} came in 45 s, {gone} of them by windows from which there is no way here; {pulled} were pulled back"); _m.Undead.Lost = null; Quiet();
        }

        // ---- what it throws away every frame

        /// <summary>Garbage a frame: an empty night first, then one thing after another on top of it. The profiler's own counter says 0 in a finished game, so it is what the heap has grown by from one collection to the next; the first line shows that this sees a kilobyte a frame. What seventeen bodies leave (about 1 KB together on 24 December, all of it from the bodies, not from the logic) is only written down.</summary>
        IEnumerator Waste()
        {
            var old = _m; GameSession.Restart(); yield return Begins(old); Quiet(); ZmKit.OpenEverything(_m); yield return W(12f); _m.Undead.ClearAll(); _m.Refund(90000); var empty = 0f; var waste = 0; byte[] kept = null;
            IEnumerator Look(string what, float seconds)
            {
                GC.Collect(); yield return null; var n = 0; var times = GC.CollectionCount(0); var from = GC.GetTotalMemory(false); for (var end = Time.time + seconds; Time.time < end; n++) { if (waste > 0) kept = new byte[waste]; yield return null; }
                var each = (GC.GetTotalMemory(false) - from) / (float)n; var clean = GC.CollectionCount(0) == times; if (what == "nothing") empty = each; _t.Log($"garbage, {what}: {each:0} bytes a frame over {n} frames{(clean ? "" : ", but it was swept meanwhile")}"); if (waste == 0 && clean && !what.StartsWith("seventeen")) _t.Expect(each - empty < 300f, $"{what}: hardly any garbage ({each - empty:0} bytes a frame more than without)");
            }
            waste = 1000; yield return Look("a kilobyte thrown away on purpose", 4f); waste = 0; if (kept == null) yield break;
            yield return Look("nothing", 4f); var forge = All<ZmForge>().First(); var here = All<ZmUsable>().First(u => !string.IsNullOrEmpty(u.Prompt(_me)) && u is ZmWallBuy); _me.Teleport(here.transform.position + here.transform.forward * 0.9f + Vector3.down * 0.9f, here.transform.eulerAngles.y + 180f); yield return W(0.5f); yield return Look("in front of a wall gun", 2f);
            _m.Crates.Active.Interact(_me); yield return Look("the crate", 7f); _m.GivePlain(WeaponCatalog.Get("ak")); yield return W(2f); forge.Interact(_me); yield return Look("the Forge", 7f); forge.Interact(_me); foreach (var trap in All<ZmTrap>()) trap.Interact(_me); yield return W(4f); yield return Look("two traps", 6f);
            foreach (var p in new[] { ZmPowerUp.Deathblow, ZmPowerUp.DoublePay, ZmPowerUp.CrateSale }) _m.PowerUps.Collect(p, _me.transform.position); _m.PowerUps.Drop(ZmPowerUp.Nuke, _me.transform.position + _me.transform.forward * 6f); yield return W(1f); yield return Look("three power-ups run, one lies there", 5f); if (_m.Numbers.HasRhythm) { _m.House(true); yield return W(2f); yield return Look("the house is dark", 4f); _m.House(false); yield return W(4f); }
            if (_m.Numbers.HasRhythm) { ZmBosses.SummonAtMarker("butler"); yield return W(2f); yield return Look("a boss", 8f); foreach (var b in ZmBosses.Everybody.ToArray()) b.Withdraw(); }
            for (var i = 0; i < 17; i++) _m.Undead.Spawn(UndeadKind.Walker, 1e5f, UndeadGait.Walk); yield return W(6f); yield return Look("seventeen of them", 8f); foreach (var z in _m.Undead.Alive) z.Visual.gameObject.SetActive(false); yield return Look("the same without their bodies", 6f); foreach (var z in _m.Undead.Alive) z.Visual.gameObject.SetActive(true); _m.Undead.ClearAll();
        }

        // ---- to another map

        /// <summary>What stays when a map goes: every component of ours on objects that outlive a scene, and what shaders share.</summary>
        static SortedDictionary<string, string> Stays()
        {
            var probe = new GameObject("probe"); Object.DontDestroyOnLoad(probe); var d = new SortedDictionary<string, string>(StringComparer.Ordinal); var now = Time.time; var seen = new HashSet<object>();
            foreach (var root in probe.scene.GetRootGameObjects()) foreach (var b in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (!b || b.GetType().Namespace != nameof(Hardscope) || b is ScenarioRunner || b.name.Contains("(Clone)")) continue;
                    for (var t = b.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType) foreach (var f in t.GetFields(Own)) Say(d, $"{root.name}/{b.name}:{b.GetType().Name}.{Name(f.Name)}", f.GetValue(b), now, 1, seen, null);
                }
            Object.Destroy(probe); foreach (var v in new[] { "_HsRain", "_HsRainWind", "_HsRoofRect", "_HsRoofHeight", "_HsSnowMix", "_HsSnowOff", "_HsSnowRect", "_HsSnowHeight", "_HsSnowWind", "_HsLantern", "_StormFlash" }) d["shader " + v] = Shader.GetGlobalVector(v).ToString("0.00"); foreach (var v in new[] { "_HsStorm", "_HsNoOpaque", "_HsGrainOff" }) d["shader " + v] = Shader.GetGlobalFloat(v).ToString("0.00");
            d["time"] = $"{Time.timeScale} {Time.fixedDeltaTime:0.0000} {AudioListener.volume} {AudioListener.pause}"; return d;
        }

        IEnumerator Other()
        {
            var home = ZmKit.Map; var there = home == ZmKit.WhiteHouse ? ZmKit.Blackridge : ZmKit.WhiteHouse; static MatchConfig On(string map) => new() { mode = GameMode.Zombies, scene = map };
            var old = _m; for (var i = 0; i < 2; i++) { old = _m; GameSession.Start(On(there)); yield return Begins(old); yield return W(3f); }      // twice: what is made once is there
            var first = Statics(); var stays = Stays(); _t.Log($"a fresh night on {there}: {Running()}"); old = _m; GameSession.Start(On(home)); yield return Begins(old); yield return Mess(); old = _m; GameSession.Start(On(there)); yield return Begins(old); yield return W(3f); var now = Statics(); var stay = Stays();
            var left = Differ(first, now, k => k.Contains("Log") || k.Contains("_rng")); _t.Log($"{left.Count} static things differ: " + string.Join(" | ", left.Take(60))); left = Differ(stays, stay, k => k.EndsWith("_near.n")); _t.Log($"{left.Count} things that stay differ: " + string.Join(" | ", left.Take(90)));
            var gone = now.Concat(stay).Where(x => x.Value.Contains("DESTROYED") && !x.Key.EndsWith("_near.n") && !first.GetValueOrDefault(x.Key, "").Contains("DESTROYED") && !stays.GetValueOrDefault(x.Key, "").Contains("DESTROYED")).Select(x => x.Key + " " + x.Value).ToList(); _t.Expect(gone.Count == 0, $"nothing points at what went with the other map {string.Join("; ", gone.Take(20))}"); _t.Log("there again: " + Running());
            var sheet = new SortedDictionary<string, string>(StringComparer.Ordinal); var own = new SortedDictionary<string, string>(StringComparer.Ordinal); Say(sheet, "", _m.Numbers, 0f, 4, new HashSet<object>(), null); Say(own, "", ZmSheet.For(there), 0f, 4, new HashSet<object>(), null); left = Differ(own, sheet); _t.Expect(left.Count == 0, $"{there} plays by its own numbers {string.Join("; ", left.Take(20))}");
            // And into a match against bots: the same as one without a night before it.
            string fresh = null; foreach (var after in new[] { "nothing", "a night" })
            {
                if (after != "nothing") { old = _m; GameSession.Start(On(home)); yield return Begins(old); yield return Mess(); }
                GameSession.Start(new MatchConfig { scene = "MP_Outpost", friendlyBots = 3, enemyBots = 3 }); yield return _t.Until(() => !ZombiesMode.Current && Match.Current != null && Match.Current.Phase == MatchPhase.Playing && Local.Player?.Actor && Local.Player.Actor.IsAlive, 60, "a match against bots begins"); yield return W(3f); var me = (PlayerActor)Local.Player.Actor; var m = me.Modifiers;
                var facts = $"zombies {HudState.Zombies}, quiet {HudState.QuietRound}, tonics {HudState.Perks.Count}, power-ups {HudState.PowerUps.Count}, boss {HudState.Boss.Name}, down {HudState.DownedLeft} {me.Downed}, event {HouseEvent.Now}, health {me.MaxHealth}, moves {m.Move} {m.Sprint}, fires {m.FireRate}, loads {m.Reload}, hurts {m.Damage} {m.HeadshotDamage}, deathblow {m.Deathblow}, time {Time.timeScale}, bosses {ZmBosses.Everybody.Count}, points {HudState.Points}, round {HudState.Round}, left {HudState.ZombiesLeft}";
                _t.Log($"a match after {after}: {facts}; {Running()}"); if (fresh == null) fresh = facts; else _t.Expect(facts == fresh, "a match after a night is one like any other");
            }
            old = null; GameSession.Start(On(home)); yield return Begins(old);
        }
    }
}
