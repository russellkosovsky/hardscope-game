using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Every attachment once, with a scripted hand on the trigger: does the gun in the hands do what its numbers say? Also logs the table of docs/GEAR.md.</summary>
    public class GearPlay : Scenario
    {
        public override string Scene => "Dev_Range";
        ScenarioRunner _t; PlayerActor _p; ScriptedInput _h; readonly List<ShotEvent> _shots = new(); static readonly Vector3 Home = new(-6, 0, 0);
        static WaitForSeconds W(float s) => new(s);
        void OnShot(ShotEvent e) { if (e.Shooter == _p) _shots.Add(e); }

        IEnumerator Take(string gun, string sight = "", string muzzle = "", string magazine = "")
        {
            _h.Rest(); yield return null; _p.Modifiers.Clear(); _p.Spawn(Home, 0, new Loadout { primary = gun, secondary = "p9", primaryGear = new GunSetup { sight = sight, muzzle = muzzle, magazine = magazine }, secondaryGear = new GunSetup { muzzle = "suppressor" } }); yield return W(1.4f); _shots.Clear();
        }
        IEnumerator Aim(string gun, string sight, float zoom)
        {
            var plain = WeaponCatalog.Get(gun); yield return Take(gun, sight); _t.Shot($"{gun}_{sight}_hip"); _h.Ads = true; var time = 0f; while (_p.Weapons.Ads < 1f && time < 1f) { yield return null; time += Time.deltaTime; }
            var want = plain.adsInTime * Gear.Part(sight).AdsTime; _t.Expect(Mathf.Abs(time - want) < 0.02f && want > plain.adsInTime, $"{gun} with {sight}: sights up in {time:0.000} s, asked {want:0.000}, bare {plain.adsInTime:0.000}"); yield return W(0.4f);
            _t.Expect(Mathf.Abs(HudState.Zoom - zoom) < 0.02f, $"{gun} with {sight}: enlarges {HudState.Zoom:0.00} times"); _t.Shot($"{gun}_{sight}_aimed");
        }
        IEnumerator Burst(string gun, string muzzle, int rounds, System.Action<float> climb)
        {
            yield return Take(gun, "", muzzle); _h.Ads = true; yield return W(0.6f); var from = _p.View.Forward.y; _h.Fire = true; while (_shots.Count < rounds) yield return null; _h.Fire = false; yield return null; yield return null; climb(Mathf.Asin(_p.View.Forward.y) * Mathf.Rad2Deg - Mathf.Asin(from) * Mathf.Rad2Deg);
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; GameSettings.Data.autoSprint = false; _p = ScriptedInput.Enter(out _h, Home, 0); GameEvents.ShotFired += OnShot; yield return W(1f);
            yield return Aim("ak", "dot", 1.35f); yield return Aim("carbine", "holo", 1.6f); yield return Aim("smg9", "3x", 3f);

            // Suppressor: quiet for everybody who listens, weaker from afar, dry in the hand.
            var bare = WeaponCatalog.Get("carbine"); yield return Take("carbine", "", "suppressor"); var quiet = _p.CurrentWeapon; _p.Teleport(new Vector3(0, 0, -4), 0); var foe = Dummy.Place(new Vector3(0, 0, 40), 1000f); _h.Ads = true; yield return W(0.5f); var to = foe.transform.position + Vector3.up * 1.25f - _p.EyePosition; _p.View.SetAim(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Atan2(to.y, to.z) * Mathf.Rad2Deg); _h.Fire = true; yield return W(0.05f); _t.Shot("suppressor_fires"); _h.Fire = false; yield return W(0.3f);
            t.Expect(_shots.Count > 0 && _shots.All(s => (s.Flags & ShotFlags.Suppressed) != 0 && s.Weapon.id == "carbine"), $"{_shots.Count} quiet shots, no dot on the minimap"); t.Expect(quiet.loudness < bare.loudness * 0.4f, $"bots hear it at {quiet.loudness:0} m instead of {bare.loudness:0}");
            t.Expect(foe.Last.Amount > 0f && Mathf.Abs(foe.Last.Amount - quiet.DamageAt(foe.Last.Distance) * quiet.ZoneMul(foe.Last.Zone)) < 0.1f, $"hit at {foe.Last.Distance:0} m for {foe.Last.Amount:0.0}, bare {bare.DamageAt(foe.Last.Distance):0.0}"); t.Expect(quiet.Feel().Kick < bare.Feel().Kick && quiet.Feel().Tail < bare.Feel().Tail, $"in the hand {bare.Feel().Kick:0.00} / {bare.Feel().Tail:0.00} s becomes {quiet.Feel().Kick:0.00} / {quiet.Feel().Tail:0.00} s"); Object.Destroy(foe.gameObject);
            _h.Rest(); _h.Slot = 2; yield return W(1.2f); _h.Rest(); t.Expect(_p.CurrentWeapon.id == "p9" && _p.CurrentWeapon.quiet, "the pistol has its own suppressor"); _h.Slot = 1; yield return W(1.2f); _h.Rest(); t.Expect(_p.CurrentWeapon == quiet && HudState.Weapon == quiet, "back in the hand with its suppressor on");
            yield return Take("longbow", "", "suppressor", "extended"); _h.Ads = true; var wait = 0f; while (wait < 0.1f) { yield return null; wait += Time.deltaTime; } _h.Fire = true; while (_shots.Count == 0 && wait < 1f) { yield return null; wait += Time.deltaTime; } _h.Rest(); t.Expect(wait <= 0.2f + 0.02f && _shots.Count > 0 && (_shots[0].Flags & ShotFlags.QuickScope) != 0 && (_shots[0].Flags & ShotFlags.Suppressed) != 0, $"Longbow with everything on: quickscope after {wait:0.000} s"); t.Expect(HudState.MagSize == 8, $"and {HudState.MagSize} rounds");

            // Brake: the same burst climbs a quarter less.
            float a = 0f, b = 0f; for (var k = 0; k < 3; k++) { yield return Burst("ak", "", 10, x => a += x); yield return Burst("ak", "brake", 10, x => b += x); } t.Expect(b / a is > 0.68f and < 0.82f, $"KR-74, ten rounds: {a / 3f:0.00} degrees up, {b / 3f:0.00} with the brake"); t.Expect(_p.CurrentWeapon.hipSpread > WeaponCatalog.Get("ak").hipSpread * 1.2f, "wider from the hip");

            // Magazine: rounds, reserve, HUD, reload.
            yield return Take("carbine", "", "", "extended"); t.Expect(HudState.Mag == 45 && HudState.MagSize == 45 && HudState.Reserve == bare.reserveAmmo, $"HUD {HudState.Mag} of {HudState.MagSize}, {HudState.Reserve} in reserve"); _t.Shot("extended"); _h.Fire = true; while (HudState.Mag > 0) yield return null; _h.Fire = false; t.Expect(_shots.Count == 45, $"{_shots.Count} rounds in one go");
            while (!HudState.Reloading) yield return null; var clock = 0f; while (HudState.Reloading) { yield return null; clock += Time.deltaTime; } t.Expect(Mathf.Abs(clock - bare.reloadEmptyTime * 1.2f) < 0.04f, $"reloaded in {clock:0.00} s, bare {bare.reloadEmptyTime:0.00}"); t.Expect(HudState.Mag == 45 && HudState.Reserve == bare.reserveAmmo - 45, $"HUD {HudState.Mag}, {HudState.Reserve} in reserve");

            // The same gun given again with other parts, and as it comes.
            _p.GiveWeapon(Gear.Fit(bare, new GunSetup { sight = "holo" })); yield return W(0.8f); t.Expect(_p.CurrentWeapon.parts.sight == "holo" && HudState.MagSize == 30, "other parts, same slot"); _p.GiveWeapon(bare); yield return W(0.8f); t.Expect(_p.CurrentWeapon == bare && _p.Weapons.Other != null, "the gun as it comes");

            yield return Garbage(); Table(); GameEvents.ShotFired -= OnShot; GameSettings.Data.autoSprint = true;
        }

        IEnumerator Garbage()
        {
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); var sizes = new List<long>(256); var found = new double[2];
            for (var i = 0; i < 2; i++)
            {
                yield return Take("carbine", i == 0 ? "" : "holo", i == 0 ? "" : "suppressor", i == 0 ? "" : "extended"); GameEvents.ShotFired -= OnShot; _p.Modifiers.InfiniteAmmo = true; _h.Fire = true; yield return W(0.6f); sizes.Clear();
                for (var k = 0; k < 200; k++) { yield return null; sizes.Add(gc.LastValue); } _h.Fire = false; GameEvents.ShotFired += OnShot; sizes.Sort(); found[i] = sizes.Take(190).Average(); _t.Log($"firing {(i == 0 ? "bare" : "with three parts")}: {sizes[100]} bytes in a typical frame, {found[i]:0.0} on average");
            }
            _t.Expect(found[1] <= found[0] + 8, "parts make no garbage");
        }

        /// <summary>The table of docs/GEAR.md, from the numbers the game runs on. One row per gun; every part changes only the columns that name it.</summary>
        void Table()
        {
            string F(float v, string f) => v.ToString(f, System.Globalization.CultureInfo.InvariantCulture); string Kill(WeaponDef d) => string.Join(" / ", new[] { 5f, 15f, 30f, 50f }.Select(r => GunMath.Hits(d, r) == 1 ? "1 hit" : F(GunMath.TimeToKill(d, r) * 1000f, "0"))); string Far(WeaponDef d) => GunMath.FullPower(d) >= 150f ? "all" : F(GunMath.FullPower(d), "0");
            foreach (var g in WeaponCatalog.Instance.weapons.Where(g => Gear.Part("extended").Fits(g)))
            {
                WeaponDef On(string part) => Gear.Fit(g, new GunSetup { [Gear.Part(part).Slot] = part }); string Aim(string part) => Gear.Part(part).Fits(g) ? F(GunMath.TimeToAim(On(part)) * 1000f, "0") : "-"; WeaponDef q = On("suppressor"), b = On("brake"), m = On("extended"); var shots = g.rechamberTime > 0f ? 1 : 10;
                _t.Log($"TABLE | {g.displayName} | {Kill(g)} | {Kill(q)} | {Far(g)} > {Far(q)} | {F(GunMath.TimeToAim(g) * 1000f, "0")} | {Aim("dot")} | {Aim("holo")} | {Aim("3x")} | {F(GunMath.Climb(g, shots), "0.0")} > {F(GunMath.Climb(b, shots), "0.0")} | {F(g.hipSpread, "0.0")} > {F(b.hipSpread, "0.0")} | {g.magSize} > {m.magSize} | {F(g.reloadTime, "0.0")} > {F(m.reloadTime, "0.0")} |");
            }
        }
    }
}
