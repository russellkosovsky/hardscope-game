using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The real player prefab on the map (-hsMap, else Blackridge): its own prompt finds every machine, and guns, perks, the Forge, Second Wind and death work on it.</summary>
    public class ZmRealPlayer : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        ScenarioRunner _t; ZombiesMode _m; IPlayer _p;

        void Stand(Transform at, float back)
        {
            var p = at.position + at.forward * back; if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 5f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) p = h.point;
            _p.Teleport(p + Vector3.up * 0.02f, Quaternion.LookRotation(-at.forward).eulerAngles.y);
        }
        IEnumerator Prompted(ZmUsable u, float back, string what, bool shot = true)
        {
            Stand(u.transform, back); yield return new WaitForSeconds(0.6f); var want = u.Prompt(_p.Actor); _t.Expect(!string.IsNullOrEmpty(want) && HudState.Prompt != null && HudState.Prompt.Contains(want.Split('[')[0].Trim()), $"{what}: HUD says \"{HudState.Prompt}\", machine says \"{want}\""); if (shot) _t.Shot("real_" + what);
        }
        static T[] All<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 8, "mode running"); _m = ZombiesMode.Current; if (!_m || _m.Player == null) { t.Fail("no player"); yield break; }
            _p = _m.Player; var a = _p.Actor; a.Invulnerable = true; yield return new WaitForSeconds(1.5f); t.Expect(a.MaxHealth == 150 && a.Health == 150, $"150 health ({a.Health}/{a.MaxHealth})"); t.Expect(_p.HasWeapon("p9") && _p.CurrentWeapon && _p.CurrentWeapon.id == "p9", "starts with the P9 in hand"); t.Expect(HudState.LethalCount == 2, $"two frags ({HudState.LethalCount})"); t.Shot("real_start");
            _m.Refund(100000); foreach (var w in All<ZmWallBuy>().OrderBy(w => w.name)) yield return Prompted(w, 1.3f, w.name.Replace(" ", "_"));
            var buy = All<ZmWallBuy>().First(w => w.Gun && w.Gun.id == "carbine"); Stand(buy.transform, 1.3f); yield return null; buy.Interact(a); yield return new WaitForSeconds(1.2f); t.Expect(_p.CurrentWeapon.id == "carbine", "carbine in hand"); t.Shot("real_bought");
            foreach (var g in _m.Gates.Where(g => g.Key == ZmGate.Lock.Money)) { yield return Prompted(g, 1.6f, g.name.Replace(" ", "_")); g.Open(a.transform.position); yield return new WaitForSeconds(0.4f); }
            yield return Prompted(All<ZmPowerSwitch>()[0], 1.4f, "power"); _m.TurnPowerOn(); yield return new WaitForSeconds(2.5f); yield return Prompted(All<ZmForge>()[0], 1.9f, "forge");
            foreach (var m in All<ZmPerkMachine>()) { yield return Prompted(m, 1.7f, "perk_" + m.Perk.Id); m.Interact(a); yield return new WaitForSeconds(1.8f); t.Expect(_m.Perks.Has(m.Perk.Id), m.Perk.Name + " bought"); }
            t.Expect(a.MaxHealth == _m.Numbers.ironhide && a.Health > a.MaxHealth - 1, $"Ironhide health: {_m.Numbers.ironhide} ({a.Health:0}/{a.MaxHealth:0})"); var forge = All<ZmForge>()[0]; Stand(forge.transform, 1.9f); yield return null; forge.Interact(a); yield return new WaitForSeconds(1.6f); t.Shot("real_forge_working"); yield return t.Until(() => forge.Ready, 5, "forged"); yield return new WaitForSeconds(0.3f); t.Shot("real_forge_ready"); forge.Interact(a); yield return new WaitForSeconds(1.2f); t.Expect(_p.CurrentUpgraded && _p.CurrentWeapon.id == "carbine", "upgraded carbine in hand"); t.Shot("real_forged");
            var crate = _m.Crates.Active; yield return Prompted(crate, 1.6f, "crate"); crate.Interact(a); yield return new WaitForSeconds(1.5f); t.Shot("real_crate_spin"); yield return new WaitForSeconds(2.2f); if (crate.Offer) { t.Shot("real_crate_offer"); var id = crate.Offer.id; crate.Interact(a); yield return new WaitForSeconds(1.2f); t.Expect(_p.HasWeapon(id), "crate weapon in hand: " + id); }
            t.Expect(GunPicture.Dim.Count == 0 && All<Drink>().Length == 0, $"after six tonics no bottle, no shard and no dimmed lamp is left ({All<Drink>().Length}, {GunPicture.Dim.Count})");
            var b = _m.Barriers[0]; for (var i = 0; i < 4; i++) b.Tear(null); yield return new WaitForSeconds(1f); yield return Prompted(b, 1.3f, "window"); _m.PowerUps.Collect(ZmPowerUp.Deathblow, a.transform.position); yield return null; yield return null; t.Expect(_p.Modifiers.Deathblow, "Deathblow reaches the player");
            _m.SkipTo(8); var had = _m.Perks.Count; a.Invulnerable = false; a.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee }); yield return new WaitForSeconds(1.2f); t.Expect(a.IsAlive && HudState.DownedLeft > 0, "down, not dead"); t.Shot("real_down"); yield return new WaitForSeconds(6f); var kept = Mathf.Max(0, had - 1 - _m.Numbers.windTakes); t.Expect(a.IsAlive && a.Health > 100 && _m.Perks.Count == kept && !_m.Perks.Has(ZmPerks.SecondWind), $"back up: Second Wind is used up and {had - 1 - kept} other tonics are gone, {_m.Perks.Count} left");
            a.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee }); yield return new WaitForSeconds(3f); t.Expect(_m.Phase == MatchPhase.Ended, "game over"); t.Shot("real_over");
        }
    }
}
