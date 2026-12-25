using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Every weapon in the player's hands, checked and photographed: hip, aimed, firing, both reloads, swap, Forge finish.</summary>
    public class GunGallery : Scenario
    {
        public override string Scene => "Dev_Range";
        public override IEnumerator Run(ScenarioRunner t)
        {
            var p = ScriptedInput.Enter(out var h, new Vector3(-6, 0, 2), 0); WaitForSeconds W(float s) => new(s); void Shot(string n) => t.Shot(n, null, 1152, 720); yield return W(0.5f);
            foreach (var w in WeaponCatalog.Instance.weapons)
            {
                h.Rest(); p.Spawn(new Vector3(-6, 0, 2), 0, new Loadout { primary = w.id, secondary = w.id == "p9" ? "carbine" : "p9" }); yield return W(w.drawTime * 0.45f); Shot(w.id + "_0draw"); yield return W(w.drawTime + 0.5f); Shot(w.id + "_1hip");
                var s = p.Weapons.Current; var melee = w.weaponClass == WeaponClass.Melee; h.Ads = true; yield return W(0.8f); Shot(w.id + "_2ads"); if (!melee) t.Expect(p.Weapons.Spread() <= w.adsSpread + 0.001f, $"{w.id} aims");
                if (!w.scopeOverlay && p.GunView.Rig.sight) { var v = p.View.Gun.WorldToViewportPoint(p.GunView.Rig.sight.position); t.Expect(Mathf.Abs(v.x - 0.5f) < 0.006f && Mathf.Abs(v.y - 0.5f) < 0.006f || melee, $"{w.id} sight on the axis ({v.x - 0.5f:0.0000}, {v.y - 0.5f:0.0000})"); }
                h.Fire = true; yield return null; yield return null; Shot(w.id + "_3fire"); yield return W(0.1f); h.Rest(); if (!melee) t.Expect(s.Mag < s.MagSize, $"{w.id} fires"); if (melee) { yield return W(0.6f); continue; }
                yield return W(Mathf.Max(0.6f, w.rechamberTime)); h.Reload = true; var start = Time.time; yield return null; h.Reload = false; yield return W(w.shellReload ? w.shellStartTime + w.shellLoopTime * 0.5f : w.reloadTime * 0.3f); Shot(w.id + "_4reload"); while (p.Weapons.Reloading && Time.time < start + 12f) yield return null; t.Expect(s.Mag == s.MagSize, $"{w.id} reloads in {Time.time - start:0.00} s"); yield return W(0.3f);
                s.Mag = 0; h.Reload = true; start = Time.time; yield return null; h.Reload = false; yield return W(w.shellReload ? w.shellStartTime + w.shellLoopTime * 1.5f : w.reloadEmptyTime * 0.6f); Shot(w.id + "_5empty"); while (p.Weapons.Reloading && Time.time < start + 12f) yield return null; t.Expect(s.Mag == s.MagSize, $"{w.id} reloads from empty in {Time.time - start:0.00} s"); yield return W(0.3f);
                h.Swap = true; start = Time.time; yield return null; h.Rest(); while (!(p.CurrentWeapon != w && p.Weapons.State == PlayerWeapons.Hand.Ready) && Time.time < start + 4f) yield return null; t.Expect(p.CurrentWeapon != w, $"{w.id} swaps away in {Time.time - start:0.00} s");
                p.GiveWeapon(w, true); yield return W(w.drawTime + p.CurrentWeapon.holsterTime + 0.6f); t.Expect(p.CurrentWeapon == w && p.CurrentUpgraded, $"{w.id} forged"); Shot(w.id + "_6forge");
            }
        }
    }
}
