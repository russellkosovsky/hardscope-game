using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Buys everything on a Zombies map the way a person does: stands in front of it, looks at it, reads the prompt, holds the key, and checks what it cost and what it gave.
    /// Doors, power, perks, chalk guns and their ammunition, box, Forge, traps, windows. One picture of each.
    /// </summary>
    public partial class Matrix
    {
        Reach _reach; string _said; int _paid;

        IEnumerator Shop(string map)
        {
            yield return ToMainMenu(); yield return Nights(map); yield return Click("Start"); yield return Until(() => In(map) && ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 60, "night begins"); var z = ZombiesMode.Current; if (!z || z.Player == null) yield break;
            var me = (PlayerActor)z.Hero; me.DamageFilter = (_, _) => 0f; me.Source = _reach = new Reach(); z.Refund(100000); yield return new WaitForSeconds(1f); T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude); var forge = All<ZmForge>().FirstOrDefault(); var machines = All<ZmPerkMachine>().OrderBy(m => m.Perk.Name).ToArray(); var chalk = All<ZmWallBuy>().OrderBy(w => w.Cost).ToArray(); var n = 0;
            _t.Log($"on the map: {z.Gates.Count} doors, {machines.Length} perks, {chalk.Length} chalk guns, {z.Crates.Spots.Count} places for the box, {All<ZmTrap>().Length} traps, {z.Barriers.Count} windows"); Check(machines.Length == ZmPerks.All.Length && forge && z.Crates.Active, "every perk, the Forge and the box are there");
            foreach (var g in z.Gates.Where(g => g.Key != ZmGate.Lock.Power).OrderBy(g => g.Cost).ToArray()) { yield return Buy(z, g, "door " + g.Zones, "", () => g.IsOpen); Check(_paid == g.Cost || g.FreeBehind && _paid == 0 /* bought from behind */, $"door {g.Zones} costs {g.Cost} (paid {_paid})"); yield return new WaitForSeconds(2.5f); Look($"buy{n++:00}_door"); }
            if (!z.PowerOn)
            {
                foreach (var m in machines) { yield return Read(z, m, m.Perk.Name + " before the power"); if (_said == z.NeedsPower) { yield return Press(m); Check(_paid == 0 && !z.Perks.Has(m.Perk.Id), $"{m.Perk.Name} takes nothing without power"); } } yield return Read(z, forge, "Forge before the power"); Look($"buy{n++:00}_dark"); Check(_said == z.NeedsPower, $"the Forge asks for power (\"{_said}\")");
                var lever = All<ZmPowerSwitch>().FirstOrDefault(); if (!lever) Bad("no power switch"); else { yield return Buy(z, lever, "power", "power", () => z.PowerOn, 6f); yield return new WaitForSeconds(z.Numbers.power.first + 6f); Look($"buy{n++:00}_power"); Check(z.Gates.Where(g => g.Key == ZmGate.Lock.Power).All(g => g.IsOpen), "the doors that wait for power are open"); }
            }
            foreach (var m in machines) { yield return Read(z, m, m.Perk.Name); Look($"buy{n++:00}_{m.Perk.Id}"); var cost = m.Cost; /* the first Second Wind may be free, and costs something once it is sold */ yield return Buy(z, m, m.Perk.Name, m.Perk.Name, () => z.Perks.Has(m.Perk.Id), 8f); Check(_paid == cost, $"{m.Perk.Name} costs {cost} (paid {_paid})"); } yield return new WaitForSeconds(1.5f); Look($"buy{n++:00}_all_perks");
            foreach (var w in chalk)
            {
                var name = w.Gun ? w.Gun.displayName : "Frag"; var had = HudState.LethalCount; if (!w.Gun && had >= 4) { _t.Log("  four frags already, nothing to buy"); continue; } yield return Buy(z, w, name, name, () => w.Gun ? z.Player.HasWeapon(w.Gun.id) : HudState.LethalCount > had); Check(_paid == w.Cost, $"{name} costs {w.Cost} (paid {_paid})"); yield return new WaitForSeconds(1.2f); Look($"buy{n++:00}_{(w.Gun ? w.Gun.id : "frag")}"); if (!w.Gun) continue;
                _reach.At = me.EyePosition + me.transform.forward * 5f + Vector3.up; _reach.Fire = true; yield return new WaitForSeconds(0.6f); _reach.Fire = false; yield return new WaitForSeconds(0.3f); _reach.Reload = true; yield return new WaitForSeconds(0.2f); _reach.Reload = false; yield return new WaitForSeconds(6f); if (!z.Player.NeedsAmmo(w.Gun.id)) { Bad($"{name} does not take ammunition after firing and reloading ({HudState.Mag} of {HudState.MagSize}, {HudState.Reserve} in reserve)"); continue; } yield return Buy(z, w, name + " ammunition", "", () => !z.Player.NeedsAmmo(w.Gun.id)); Check(_paid == w.AmmoCost, $"{name} ammunition costs {w.AmmoCost} (paid {_paid})");
            }
            for (var i = 0; i < 3; i++) { var box = z.Crates.Active; yield return Buy(z, box, "box", "crate", () => box.Offer, 12f); Check(_paid == ZmCrates.Price || z.PowerUps.CrateSale, $"the box costs {ZmCrates.Price} (paid {_paid})"); var gun = box.Offer; if (!gun) break; Look($"buy{n++:00}_box"); yield return Buy(z, box, "gun from the box: " + gun.displayName, "", () => z.Player.HasWeapon(gun.id)); yield return new WaitForSeconds(5f); }
            Look($"buy{n++:00}_from_box"); if (forge) { yield return Read(z, forge, "Forge"); Look($"buy{n++:00}_forge"); yield return Buy(z, forge, "Forge", "Forge", () => forge.Ready, 9f); Look($"buy{n++:00}_forge_ready"); yield return Buy(z, forge, "forged gun", "", () => z.Player.CurrentUpgraded, 4f); yield return new WaitForSeconds(1.2f); Look($"buy{n++:00}_forged"); }
            foreach (var trap in All<ZmTrap>()) { yield return Buy(z, trap, "trap", "trap", () => trap.Running); yield return new WaitForSeconds(1f); Look($"buy{n++:00}_trap"); }
            var window = z.Barriers.OrderBy(b => Vector3.Distance(b.transform.position, me.transform.position)).First(); for (var i = 0; i < 4; i++) window.Tear(null); yield return Read(z, window, "window"); Look($"buy{n++:00}_window"); _reach.Use = true; yield return new WaitForSeconds(4f); _reach.Use = false; Check(window.PlanksLeft == ZmRules.Planks, $"the window is boarded up again ({window.PlanksLeft} of {ZmRules.Planks})"); Look($"buy{n++:00}_boarded");
            yield return Leave("shopping");
        }

        /// <summary>Places to stand for a use area: on its open side, or on both sides of a door.</summary>
        static IEnumerable<Vector3> Stands(ZmUsable u, BoxCollider b)
        {
            foreach (var side in new[] { 1f, -1f }) foreach (var far in new[] { 0.3f, 0.7f, 0f, 1f }) foreach (var across in new[] { 0f, 0.35f, -0.35f })
            {
                var p = u.transform.TransformPoint(new Vector3(across, b.center.y, u is ZmGate ? side * (0.75f + far * 0.5f) : b.center.z + side * far * b.size.z * 0.5f)); if (!NavMesh.SamplePosition(p, out var h, 2.2f, NavMesh.AllAreas) || new Vector2(h.position.x - p.x, h.position.z - p.z).magnitude > 0.35f) continue;
                if (!Physics.CheckCapsule(h.position + Vector3.up * 0.5f, h.position + Vector3.up * 1.5f, 0.3f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) yield return h.position;
            }
        }
        /// <summary>Goes to a thing and leaves its prompt in _said, null if it shows none from any side.</summary>
        IEnumerator Read(ZombiesMode z, ZmUsable u, string what)
        {
            _said = null; _reach.Use = false; var b = u.GetComponent<BoxCollider>(); _reach.At = u.transform.TransformPoint(new Vector3(0, u is ZmWallBuy or ZmTrap ? 0 : b.center.y, u is ZmGate ? 0 : b.center.z * 0.3f)); var tried = 0;
            foreach (var at in Stands(u, b)) { tried++; var to = _reach.At - at; z.Undead.ClearAll(); Local.Player.Teleport(at, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); yield return new WaitForSeconds(0.5f); if (string.IsNullOrEmpty(HudState.Prompt) || HudState.Prompt.StartsWith("Barred")) continue; _said = HudState.Prompt; break; }
            if (_said == null) Bad($"{what} at {u.transform.position:0.0}: no prompt from {tried} places in front of it");
        }
        IEnumerator Press(ZmUsable u) { var points = ZombiesMode.Current.Points; _reach.Use = true; yield return new WaitForSeconds(u.HoldSeconds + 0.2f); _reach.Use = false; _paid = points - ZombiesMode.Current.Points; }
        IEnumerator Buy(ZombiesMode z, ZmUsable u, string what, string word, Func<bool> done, float patience = 3f)
        {
            _paid = 0; yield return Read(z, u, what); if (_said == null) yield break; Check(_said.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0, $"{what} says \"{_said}\""); yield return Press(u); var end = Time.time + patience; while (!done() && Time.time < end) yield return null; Check(done(), $"{what} works");
        }
    }
}
