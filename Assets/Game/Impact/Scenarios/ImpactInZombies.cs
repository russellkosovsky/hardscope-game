using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A night in Blackridge through the hand: claws, the machines, a brute, hounds, going down, getting up, dying. Writes zombies_timeline.txt.</summary>
    public class ImpactInZombies : Scenario
    {
        public override MatchConfig Config { get { ZombiesMode.HeroFactory = null; return new MatchConfig { mode = GameMode.Zombies, scene = "ZM_Blackridge" }; } }
        static T[] All<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);
        static void Stand(Transform at, float back)
        {
            var p = at.position + at.forward * back; if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 5f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) p = h.point; Local.Player.Teleport(p + Vector3.up * 0.02f, Quaternion.LookRotation(-at.forward).eulerAngles.y);
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            var profile = JsonUtility.ToJson(GameSettings.Data); var hand = new FeltRecorder(); hand.Begin(); yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 10f, "mode running"); var m = ZombiesMode.Current; if (!m || m.Player == null) { t.Fail("no player"); yield break; }
            var me = m.Player.Actor; hand.Note("-- round one: two of them find a player who stands still"); hand.Shooting = false; yield return t.Until(() => m.Undead.Alive.Count >= 2, 30f, "somebody came"); for (var i = 0; i < 2 && i < m.Undead.Alive.Count; i++) m.Undead.Alive[i].HuntFrom(me.transform.position + Quaternion.Euler(0f, 120f * i, 0f) * me.transform.forward * 3.5f);
            var end = Time.time + 25f; while (Time.time < end) { if (me.Health < 60f) me.Heal(200f); yield return null; } hand.Note("-- and then shoots back"); hand.Shooting = true; end = Time.time + 25f; while (Time.time < end) { if (me.Health < 60f) me.Heal(200f); yield return null; }
            me.Invulnerable = true; hand.Shooting = false; m.Refund(100000); m.SkipTo(4); foreach (var g in m.Gates.Where(g => g.Key == ZmGate.Lock.Money)) g.Open(me.transform.position); yield return new WaitForSeconds(3f);

            hand.Note("-- power"); Stand(All<ZmPowerSwitch>()[0].transform, 1.4f); yield return null; All<ZmPowerSwitch>()[0].Interact(me); yield return new WaitForSeconds(6f);
            var second = All<ZmPerkMachine>().First(p => p.Perk.Id == ZmPerks.SecondWind); hand.Note("-- perk"); Stand(second.transform, 1.7f); yield return null; second.Interact(me); yield return new WaitForSeconds(3f);
            hand.Note("-- crate"); var crate = m.Crates.Active; Stand(crate.transform, 1.6f); yield return null; crate.Interact(me); yield return new WaitForSeconds(5f);
            hand.Note("-- forge"); m.Player.GiveWeapon(WeaponCatalog.Get("carbine")); var forge = All<ZmForge>()[0]; Stand(forge.transform, 1.9f); yield return new WaitForSeconds(1f); forge.Interact(me); yield return new WaitForSeconds(5.5f); forge.Interact(me);
            var trap = All<ZmTrap>().FirstOrDefault(); if (trap) { hand.Note("-- trap"); Stand(trap.transform, 1f); yield return null; trap.Interact(me); yield return new WaitForSeconds(8f); }
            hand.Note("-- power-up and nuke"); m.PowerUps.Collect(ZmPowerUp.Deathblow, me.transform.position); yield return new WaitForSeconds(2f); m.PowerUps.Collect(ZmPowerUp.Nuke, me.transform.position); yield return new WaitForSeconds(5f);
            hand.Note("-- brute"); m.Undead.Spawn(UndeadKind.Brute, 1e6f, UndeadGait.Walk); yield return new WaitForSeconds(20f); m.Undead.ClearAll(); hand.Note("-- hounds"); for (var i = 0; i < 3; i++) { m.Undead.Spawn(UndeadKind.Hound, 100f, UndeadGait.Sprint); yield return new WaitForSeconds(1.4f); }
            yield return new WaitForSeconds(3f); m.Undead.ClearAll(); hand.Note("-- down"); me.Invulnerable = false; me.ApplyDamage(new DamageInfo { Amount = 9999f, Type = DamageType.Melee }); yield return new WaitForSeconds(1f); t.Expect(me.IsAlive && HudState.DownedLeft > 0f, "down, not dead"); yield return t.Until(() => HudState.DownedLeft <= 0f, 12f, "up again"); yield return new WaitForSeconds(3f);
            hand.Note("-- death"); me.ApplyDamage(new DamageInfo { Amount = 9999f, Type = DamageType.Melee }); yield return new WaitForSeconds(3f); t.Expect(m.Phase == MatchPhase.Ended, "game over"); JsonUtility.FromJsonOverwrite(profile, GameSettings.Data); GameSettings.Save(); hand.End(); hand.Report(t, "zombies");
            foreach (var w in new[] { "round", "claw", "claw second", "power", "relay", "perk", "crate opens", "crate tick", "crate ready", "forge ready", "power-up", "zm nuke", "world shake", "hound", "thunder", "down", "up", "death" }) t.Expect(hand.Felt(w), "felt: " + w); if (trap) t.Expect(hand.Felt("trap") && hand.Felt("trap crackle"), "felt: trap");
        }
    }
}
