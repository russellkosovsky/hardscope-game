using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Somebody who wants to break a night of the White House: thinks better of it with the lantern in his hand, drinks and throws with it, turns the Ember on a boss, plugs in a fifth line, meets two bosses and hounds at once, and leaves for the menu in the middle of everything.
    /// Every part is something that was wrong once. -hsMap ZM_WhiteHouse -hsParts poses (pictures only),hands,stuck,hearth,line,ember,deathblow,lamp,waiters,hounds,two,patience,pair,orders,steam,leave,music (all of them without it).
    /// </summary>
    public class ZmQuestBreaks : SecretRun
    {
        /// <summary>One key at a time, pressed when the test says so.</summary>
        sealed class Keys : ICommandSource
        {
            public bool Swap, Lethal, Cooks, Fire, Reload, Melee, Ads, Sprint, Crouch; public int Slot; public Vector2 Move;
            public void Read(ref PlayerCommand c, float dt)
            {
                var was = c; c = default; c.Swap.Set(Swap, Swap); c.Lethal = was.Lethal; c.Lethal.Set(Cooks, Lethal); c.Fire.Set(Fire, Fire); c.Reload.Set(Reload, Reload); c.Melee.Set(Melee, Melee); c.Crouch.Set(Crouch, Crouch); c.Ads.Set(Ads, Ads && !was.Ads.Held); c.Sprint.Set(Sprint, Sprint && !was.Sprint.Held); c.Move = Move; c.Slot = Slot; Swap = Lethal = Fire = Reload = Melee = Crouch = false; Slot = 0;
            }
        }
        readonly Keys _keys = new(); static readonly Vector3 Lawn = new(0f, -1.2f, -23f);
        static bool Wants(string part) => ScenarioRunner.Arg("-hsParts", "") is var p && (p == "" || p.Split(',').Contains(part));

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t); if (!Me) yield break; Open(); yield return Wait(0.5f);
            if (ScenarioRunner.Arg("-hsParts", "").Contains("poses")) yield return Poses(); if (Wants("hands")) yield return Hand(); if (Wants("stuck")) yield return Stuck(); if (Wants("hearth")) { yield return Hearth(false); yield return Again(); yield return Hearth(true); yield return Again(); Me.Source = Hands; } if (Wants("line")) yield return Line();
            if (Wants("ember")) yield return Ember(); if (Wants("deathblow")) yield return Deathblow(); if (Wants("lamp")) yield return Lamp(); if (Wants("waiters")) yield return Waiters();
            if (Wants("hounds")) yield return Hounds(); if (Wants("two")) yield return Two(); if (Wants("patience")) yield return Patience(); if (Wants("pair")) yield return Pair(); if (Wants("orders")) yield return Orders(); if (Wants("steam")) yield return Steam(); if (Wants("leave")) yield return Leave(); if (Wants("music")) yield return Music();
        }
        void Open() { foreach (var g in M.Gates.ToList()) if (g.Key == ZmGate.Lock.Money) g.Open(Me.transform.position); }

        // ---- The lantern and the guns ----

        IEnumerator Lantern(string what) { yield return Until(() => S.Lantern.At is QuestLantern.Place.Niche or QuestLantern.Place.Floor, 14f, $"{what}: the lantern is there"); yield return Wait(0.3f); S.Lantern.Take(); T.Expect(S.Lantern.At == QuestLantern.Place.Hand, $"{what}: it is in his hand"); }
        void Whole(string after)
        {
            var g = Me.GunView; var hidden = g.Rig ? g.Rig.GetComponentsInChildren<Renderer>().Count(r => r.forceRenderingOff) : -1; T.Shot("hands_" + after.Replace(' ', '_'));
            T.Expect(!g.Throwing && g.Rig && hidden == 0 && g.Lowered < 0.05f && Me.Weapons.State == PlayerWeapons.Hand.Ready, $"after {after} he has his gun in both hands again (another arm {(bool)g.Throwing}, parts of the gun not drawn {hidden}, lowered {g.Lowered:0.00}, {Me.Weapons.State}, {Me.CurrentWeapon.id})");
        }
        IEnumerator Hand()
        {
            var w = Me.Weapons; S.Part<ClocksPart>().Solve(); M.Player.GiveWeapon(WeaponCatalog.Get("carbine")); Me.Source = _keys; yield return Wait(1.5f); T.Expect(w.Def.id == "carbine" && w.Other.Def.id == "p9", $"a rifle and a pistol ({w.Def.id}, {w.Other?.Def.id})");
            // The rifle is still going down for the pistol when he wants it back.
            yield return Lantern("a change of mind"); for (var i = 0; i < 3; i++) yield return null; var state = w.State; _keys.Swap = true; yield return Wait(1.6f); T.Expect(S.Lantern.At == QuestLantern.Place.Floor && w.Def.id == "carbine", $"he has the rifle, the lantern stands on the floor ({state}, {S.Lantern.At}, {w.Def.id})");
            for (var i = 0; i < 2; i++) { var from = w.Def.id; _keys.Swap = true; yield return Wait(1.6f); T.Expect(w.Def.id != from, $"and the swap key goes on working ({from} to {w.Def.id})"); }
            // Reaching for the rifle while the hands are busy.
            if (w.Def.id != "p9") { _keys.Swap = true; yield return Wait(1.6f); } yield return Lantern("in the middle of a drink"); yield return Wait(1f); M.Player.PlayGesture("", 1.5f); yield return Wait(0.4f); _keys.Swap = true; yield return Wait(3f); T.Expect(S.Lantern.At == QuestLantern.Place.Hand || w.Def.id == "carbine", $"he does not let go of it for nothing ({S.Lantern.At}, {w.Def.id})"); S.Lantern.PutDown(); yield return Wait(1.2f);
            // Two rifles: with the lantern in his hand none of them fits, and the flame dies while he drinks or holds a grenade.
            if (w.Def.id != "p9") { _keys.Swap = true; yield return Wait(1.6f); } M.Player.GiveWeapon(WeaponCatalog.Get("ak")); yield return Wait(1.5f); T.Expect(w.Def.id == "ak" && w.Other.Def.id == "carbine", $"two rifles ({w.Def.id}, {w.Other?.Def.id})");
            yield return Lantern("two rifles"); yield return Wait(0.8f); T.Expect(w.Stowed, "the rifle is on his back"); var machine = Object.FindObjectsByType<ZmPerkMachine>(FindObjectsInactive.Exclude).First(p => p.Perk.Id == ZmPerks.SecondWind); machine.Interact(Me); yield return Wait(0.8f); S.Lantern.Lose(2f); yield return Wait(3f); Whole("a drink");
            yield return Lantern("a grenade"); yield return Wait(0.8f); _keys.Lethal = _keys.Cooks = true; yield return Wait(0.6f); state = w.State; S.Lantern.Lose(2f); yield return Wait(0.3f); _keys.Cooks = false; yield return Wait(2f); T.Log($"when the flame died: {state}"); Whole("a grenade");
            yield return Lantern("a fall"); yield return Wait(0.8f); _keys.Lethal = _keys.Cooks = true; yield return Wait(0.6f); Me.Invulnerable = false; if (!M.Perks.Has(ZmPerks.SecondWind) && ZmPerks.TryFind(ZmPerks.SecondWind, out var wind)) M.Perks.Grant(wind); Me.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee }); yield return Wait(0.3f); _keys.Cooks = false; yield return Wait(7f); Me.Invulnerable = true; Whole("a fall"); T.Expect(S.Lantern.At == QuestLantern.Place.Floor, $"the lantern stands where he fell ({S.Lantern.At})"); Me.Source = Hands;
        }

        /// <summary>The lantern beside every gun that fits the other hand, in everything one does with it: to look at.</summary>
        IEnumerator Poses()
        {
            S.Part<ClocksPart>().Solve(); Me.Source = _keys; var hall = QuestBoss.Reachable(M, new Vector3(0f, 0f, 9f)); foreach (var gun in new[] { "p9", "r357", "carbine" })
            {
                void Home() => Me.Teleport(hall + Vector3.up * 0.02f, 180f); void Shot(string what) => T.Shot($"pose_{gun}_{what}"); Home(); while (Me.Weapons.Current != null) Me.RemoveCurrentWeapon(); M.Player.GiveWeapon(WeaponCatalog.Get(gun)); yield return Wait(1f); yield return Lantern(gun); yield return Wait(1.2f); Shot("a_still"); _keys.Ads = true; yield return Wait(0.6f); Shot("b_aims"); _keys.Ads = false; yield return Wait(0.6f);
                _keys.Move = Vector2.up; _keys.Sprint = true; yield return Wait(0.8f); Shot("c_sprints"); _keys.Move = Vector2.zero; _keys.Sprint = false; Home(); yield return Wait(0.6f); for (var i = 0; i < 4; i++) { _keys.Fire = true; yield return Wait(0.35f); if (i == 1) Shot("d_fired"); } _keys.Reload = true; yield return Wait(0.5f); Shot("e_loads"); yield return Wait(0.8f); Shot("f_loads"); yield return Wait(3f); Shot("g_loaded");
                _keys.Melee = true; yield return Wait(0.16f); Shot("h_strikes"); yield return Wait(1f); _keys.Lethal = _keys.Cooks = true; yield return Wait(0.6f); Shot("i_grenade"); _keys.Cooks = false; yield return Wait(0.2f); Shot("j_throws"); yield return Wait(3f); _keys.Crouch = true; yield return Wait(0.8f); Shot("k_crouches"); _keys.Crouch = true; yield return Wait(0.5f); if (S.Lantern.At == QuestLantern.Place.Hand) S.Lantern.PutDown(); yield return Wait(0.8f); Shot("l_put_down");
            }
            while (Me.Weapons.Current != null) Me.RemoveCurrentWeapon(); M.Player.GiveWeapon(WeaponCatalog.Get("p9")); Me.Source = Hands; yield return Wait(1f);
        }

        // ---- Somebody who does not know what the flame wants ----

        /// <summary>Every round he takes the lantern, carries it about, and it goes out, and he listens to the telephone once more. That is no progress: he is the one whom the house must help.</summary>
        IEnumerator Stuck()
        {
            if (!S.State.Done(SecretStep.Clocks)) S.Part<ClocksPart>().Solve(); if (S.State.Done(SecretStep.Hearths)) yield break; Me.Source = _keys; yield return Lantern("a first try"); T.Expect(S.State.Stuck == 0, "to have found it is progress"); S.Lantern.Lose(2f); M.TurnPowerOn(); yield return Wait(0.5f); var phone = S.Part<CallPart>().PhoneSpot; phone.Interact(Me); T.Expect(S.Part<CallPart>().Heard, "to have heard the call, too"); yield return Wait(0.5f);
            for (var i = 0; i < 2; i++) { yield return To(M.Round + 1); yield return Lantern($"round {M.Round}"); yield return Wait(0.5f); phone.Interact(Me); T.Expect(S.Part<CallPart>().Listening, "he listens again"); yield return Wait(0.5f); S.Lantern.Lose(2f); } T.Expect(S.State.Stuck == 2 && S.State.Lamps && S.State.Portrait, $"to carry it about for two rounds is none ({S.State.Stuck} rounds without)"); S.State.Progress(); Me.Source = Hands; yield return Wait(3f);
        }

        // ---- The last hearth ----

        /// <summary>He has just lit it and stands before it, and out of it steps somebody 2.4 m tall. back: he has read what the house says and makes room for him.</summary>
        IEnumerator Hearth(bool back)
        {
            if (!S.State.Done(SecretStep.Clocks)) S.Part<ClocksPart>().Solve(); var p = S.Part<HearthsPart>(); if (p.Done) yield break; Me.Source = Hands; yield return Lantern("four hearths"); T.Log($"tonight's last one is {p.All[S.Plan.Hearths[3]].At.Id}");
            for (var i = 0; i < 4; i++) { var h = p.All[S.Plan.Hearths[i]]; if (Stand(h.Spot) is not { } at) { T.Fail($"nobody can stand before {h.At.Id}"); yield break; } var to = h.At.Point(0, 0.75f, 0.25f) - at; Me.Teleport(at + Vector3.up * 0.02f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); yield return Wait(0.3f); h.Spot.Interact(Me); T.Expect(h.Lit, $"{h.At.Id} burns"); yield return Wait(0.3f); }
            var fire = p.All[S.Plan.Hearths[3]].At; Hands.Errand = back ? QuestBoss.Reachable(M, fire.Point(0, 0, 5.2f)) : Me.transform.position; Hands.LookAt = fire.Point(0, 1.2f, 0); Hands.Calm = true; for (var end = Time.time + 8f; Time.time < end && !ZmBosses.Here;) { Sweep(); yield return null; } var b = ZmBosses.Here; if (!b) { T.Fail("nobody steps out"); yield break; } float Gap() { var d = b.transform.position - Me.transform.position; d.y = 0f; return d.magnitude; } var least = Gap(); T.Log($"he steps out {least:0.00} m from who has lit it"); foreach (var after in new[] { 0.1f, 0.5f, 1f, 2f }) { var till = Time.time + after; while (Time.time < till) { least = Mathf.Min(least, Gap()); yield return null; } T.Shot($"hearth_{(back ? "back" : "stays")}_{after * 10f:00}"); }
            var off = Vector3.Distance(b.transform.position, fire.Point(0, 0, 1.4f)); if (back) T.Expect(off < 1.5f, $"he comes out of the fire ({off:0.0} m from it)"); T.Expect(least > 1.2f, $"nobody comes up in his face ({least:0.00} m)"); b.Withdraw(); Hands.Calm = false; Hands.Errand = null; yield return Wait(1f);
        }

        // ---- The switchboard ----

        IEnumerator Line()
        {
            M.TurnPowerOn(); yield return Wait(0.6f); var p = S.Part<CallPart>(); p.PhoneSpot.Interact(Me); T.Expect(p.Heard, "he has heard the call"); yield return Wait(0.3f); foreach (var i in S.Plan.Call) { p.Sockets[i].Spot.Interact(Me); yield return Wait(0.05f); } T.Expect(p.Right == 4, $"four lines stand ({p.Right})");
            // His finger is faster than the exchange.
            var fifth = p.Sockets.First(s => !s.In); try { fifth.Spot.Interact(Me); T.Log("a fifth line: nothing breaks"); } catch (Exception e) { T.Fail("a fifth line: " + e.Message); } yield return Until(() => S.State.Done(SecretStep.Call), 2f, "the line is open"); yield return Wait(1.5f); T.Expect(!fifth.Plug.gameObject.activeSelf, "and no fifth cord hangs in the board");
        }

        // ---- Bosses ----

        ZmBoss _boss;
        IEnumerator Boss(string id, int visit, Vector3 at, Vector3 me)
        {
            if (ZmBosses.Here) ZmBosses.Here.Withdraw(); Quiet(true); yield return null; me = QuestBoss.Reachable(M, me); at = QuestBoss.Reachable(M, at); var to = at - me; Me.Teleport(me + Vector3.up * 0.02f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); yield return null; _boss = ZmBosses.Summon(id, at, Quaternion.LookRotation(Vector3.ProjectOnPlane(-to, Vector3.up)), 0f, visit); if (!_boss) { T.Fail(id + " did not come"); yield break; }
            Me.Source = _keys; yield return Until(() => _boss.State == ZmBoss.Mind.Fighting, 8f, id + " stands");
        }
        /// <summary>As the Nuke does it: a twelfth and more at once, whatever protects him.</summary>
        IEnumerator Wound(ZmBoss b, Func<bool> until) { for (var end = Time.time + 60f; Time.time < end && b.IsAlive && !until();) { if (!b.Proof) b.ApplyDamage(new DamageInfo { Amount = 1f, Type = DamageType.Fire, Flags = ShotFlags.Ash, Zone = HitZone.Chest, Point = b.BodyCenter, Direction = Vector3.forward, Normal = Vector3.back }); yield return new WaitForSeconds(0.1f); } }

        IEnumerator Ember()
        {
            yield return Boss("butler", 1, Lawn + Vector3.forward * 3f, Lawn - Vector3.forward * 3f); if (!_boss) yield break; S.Ember.Give(); var guard = M.Undead.Spawn(UndeadKind.Detail, 5000f, UndeadGait.Walk); if (guard) { Wanted.Add(guard); guard.HuntFrom(QuestBoss.Reachable(M, Me.transform.position + Quaternion.Euler(0, 25f, 0) * Me.transform.forward * 5f)); } yield return null;
            var was = _boss.Health; Local.RaiseSpareKey(); yield return Wait(1.2f); var lost = (was - _boss.Health) / _boss.MaxHealth; T.Expect(lost is > 0.05f and < 0.15f, $"one wave of the Ember takes {lost * 100f:0} % of a boss"); if (guard) T.Expect(guard.IsAlive && guard.Health is < 4500f and > 3700f, $"and a fifth of somebody strong ({5000f - guard.Health:0} of 5000)"); if (guard && guard.IsAlive) Kill(guard); _boss.Withdraw(); Me.Source = Hands;
        }

        /// <summary>Real shots, as the guns fire them. Deathblow makes a good hit of a weak one and takes nothing from a strong one, but it does not make a cannon of every pistol.</summary>
        IEnumerator Deathblow()
        {
            yield return Boss("gardener", 1, Lawn + Vector3.forward * 5f, Lawn - Vector3.forward * 5f); if (!_boss) yield break; var took = new Dictionary<string, float>(); var good = BossRules.Share(new DamageInfo { Type = DamageType.Bullet }, true) * _boss.MaxHealth; var guns = new[] { "p9", "r357", "carbine", "longbow", "arc", "inferno" };
            foreach (var id in guns) foreach (var gift in new[] { false, true }) for (var i = 0; i < 3; i++)
            {
                // What he bears at once must have come back before each.
                yield return new WaitForSeconds(5f); _boss.Heal(1e6f); while (_boss.Proof && _boss.IsAlive) yield return null; if (!_boss.IsAlive) { T.Fail("he has fallen meanwhile"); yield break; } var gun = WeaponCatalog.Get(id); var way = -_boss.transform.forward; var from = _boss.BodyCenter - way * 2.5f; var was = _boss.Health; var shot = new Shot { Shooter = Me, Weapon = gun, Origin = from, VisualOrigin = from, Direction = way, DamageMul = 1f, Flags = gift ? ShotFlags.Deathblow : 0, ShotId = Ballistics.NextShotId() };
                if (id == "arc") SpecialFire.Arc(shot); else if (gun.fireMode == FireMode.Stream) SpecialFire.Flame(shot, Me); else Ballistics.Fire(shot); took.TryGetValue(id + gift, out var best); took[id + gift] = Mathf.Max(best, was - _boss.Health);
            }
            foreach (var id in guns) { var without = took[id + "False"]; var with = took[id + "True"]; var due = id == "inferno" ? without : Mathf.Max(without, good); T.Expect(without > 0f && with > due * 0.88f - 0.5f && with < due * 1.12f + 0.5f, $"{id}: {without:0.0} without Deathblow, {with:0.0} with it (a good hit is {good:0.0}, he has {_boss.MaxHealth:0})"); } _boss.Withdraw(); Me.Source = Hands;
        }

        /// <summary>The great lamp comes down on him.</summary>
        IEnumerator Lamp()
        {
            M.TurnPowerOn(); var trap = Object.FindObjectsByType<ZmTrap>(FindObjectsInactive.Exclude).FirstOrDefault(x => x.name.EndsWith("chandelier")); if (!trap) { T.Log("no lamp to fall on this map"); yield break; }
            yield return Boss("butler", 1, trap.Centre - Vector3.right * 4f, trap.Centre + Vector3.right * 1.6f); if (!_boss) yield break; yield return new WaitForSeconds(2.5f); while (_boss.Proof) yield return null; M.Refund(5000); var was = _boss.Health; trap.Interact(Me); for (var end = Time.time + 3f; Time.time < end && !trap.Running;) yield return null; var first = 0f; for (var end = Time.time + 1.1f; Time.time < end;) { if (first <= 0f) first = was - _boss.Health; yield return null; }
            var off = _boss.transform.position - trap.Centre; T.Log($"he stood {off.x:0.0}, {off.z:0.0} from its middle"); T.Expect(first > _boss.MaxHealth * 0.02f, $"it hits him, too ({first:0} of {_boss.MaxHealth:0} at once, {was - _boss.Health:0} after a moment in the fire)"); _boss.Withdraw(); Me.Source = Hands;
        }

        /// <summary>Whoever was on his way with wine when the Butler fell: he hunts like the others now, or the round never ends.</summary>
        IEnumerator Waiters()
        {
            yield return Boss("butler", 3, Lawn + Vector3.forward * 5f, Lawn - Vector3.forward * 5f); var b = _boss as ZmButler; if (!b) yield break; Quiet(false); yield return Wound(b, () => b.Part > 1 && !b.Proof); for (var end = Time.time + 60f; Time.time < end && !b.Bearer;) yield return null; T.Expect(b.Bearer, "a waiter comes with wine"); if (!b.Bearer) yield break;
            var his = M.Undead.Alive.Where(z => z.Lure == b.transform).ToList(); yield return Wound(b, () => false); T.Expect(!b.IsAlive, "the Butler has fallen"); yield return new WaitForSeconds(1f); T.Expect(his.Where(z => z.IsAlive).All(z => !z.Lure), $"nobody serves a dead man: {his.Count(z => z.IsAlive && z.Lure)} of {his.Count(z => z.IsAlive)} waiters still go to him"); Quiet(true); Me.Source = Hands;
        }

        // ---- What comes at the same time ----

        IEnumerator Hounds()
        {
            yield return To(6); T.Expect(M.HoundRound, $"round {M.Round} is one of hounds"); if (!M.HoundRound) yield break; var at = QuestBoss.Reachable(M, Lawn); Me.Teleport(at + Vector3.up * 0.02f, 0f); Me.Source = _keys; var b = QuestBoss.Call("butler", QuestBoss.Reachable(M, Lawn + Vector3.forward * 6f), Quaternion.LookRotation(Vector3.back)); Quiet(false); var most = 0; for (var end = Time.time + 34f; Time.time < end;) { most = Mathf.Max(most, M.Undead.Alive.Count(z => z.Kind == UndeadKind.Hound)); yield return null; } T.Expect(b != null && most is > 0 and <= BossRules.Others, $"the Butler of the secret in a round of hounds: at most {most} of them at once beside him");
            // The last hound pays with a Resupply. Whoever is called after that is no hound.
            b?.Withdraw(); int Found() => M.PowerUps.Live.Count(x => x.Kind == ZmPowerUp.Resupply) + M.PowerUps.Collected; var before = Found(); for (var end = Time.time + 60f; Time.time < end && (M.Undead.Pending > 0 || M.Undead.Alive.Count > 0);) { M.Undead.Pending = Mathf.Min(M.Undead.Pending, 1); foreach (var z in M.Undead.Alive.ToList()) Kill(z); yield return new WaitForSeconds(0.3f); } yield return null; var paid = Found() - before; T.Expect(paid == 1, $"the last hound leaves one Resupply ({paid})");
            for (var i = 0; i < 2 && M.HoundRound; i++) { M.Undead.Call(UndeadKind.Walker, 1); for (var end = Time.time + 5f; Time.time < end && M.Undead.Alive.Count == 0;) yield return null; var n = M.Undead.Alive.Count; foreach (var z in M.Undead.Alive.ToList()) Kill(z); yield return null; T.Expect(Found() - before == 1, $"somebody called afterwards leaves none ({n} killed, {Found() - before} in all, still the round of hounds: {M.HoundRound})"); }
            Quiet(true); Me.Source = Hands;
        }

        /// <summary>The last hearth is lit at the beginning of a round that brings a boss of its own.</summary>
        IEnumerator Two()
        {
            ZmBosses.Quiet = false; yield return To(12); Quiet(false); var at = QuestBoss.Reachable(M, Lawn); Me.Teleport(at + Vector3.up * 0.02f, 0f); Me.Source = _keys; T.Expect(M.Bosses.Holds, $"round {M.Round} brings somebody"); var b = QuestBoss.Call("butler", QuestBoss.Reachable(M, Lawn + Vector3.forward * 6f), Quaternion.LookRotation(Vector3.back)); var most = 0; for (var end = Time.time + 30f; Time.time < end;) { most = Mathf.Max(most, ZmBosses.Everybody.Count); yield return null; }
            T.Expect(b != null && most == 1, $"two whole bosses never come together before round {BossRules.Both} (at once: {most}: {string.Join(", ", ZmBosses.Everybody.Select(x => $"{x.Kind} {x.MaxHealth:0}"))})"); if (ZmBosses.Here) yield return Wound(ZmBosses.Here, () => false); foreach (var x in ZmBosses.Everybody.ToList()) if (x.Kind == UndeadKind.Butler) x.Withdraw();
            for (var end = Time.time + 40f; Time.time < end && !ZmBosses.Everybody.Any(x => x.Kind == UndeadKind.Gardener);) yield return null; T.Expect(ZmBosses.Everybody.Any(x => x.Kind == UndeadKind.Gardener) && M.Round == 12, $"the other one comes when the first is gone (round {M.Round})"); foreach (var x in ZmBosses.Everybody.ToList()) x.Withdraw(); Quiet(true); Me.Source = Hands;
        }

        /// <summary>Somebody who cannot beat him and holds out until he has had enough.</summary>
        IEnumerator Patience()
        {
            ZmBosses.Quiet = false; yield return To(17); Quiet(false); Me.Teleport(QuestBoss.Reachable(M, Lawn) + Vector3.up * 0.02f, 0f); Me.Source = _keys; for (var end = Time.time + 40f; Time.time < end && !ZmBosses.Here;) yield return null; var b = ZmBosses.Here; T.Expect(b, $"round {M.Round} brings its boss"); if (!b) yield break; var from = Time.time; var live = b.MaxHealth; while (ZmBosses.Here == b && Time.time < from + 300f) yield return null; var took = Time.time - from;
            T.Expect(took is > BossRules.Patience - 5f and < BossRules.Patience + 30f && !b.Slain, $"after {took:0} s he goes by himself (at most {BossRules.Patience:0} and what he has begun; had {live:0}, came up elsewhere {b.Moved} times)"); T.Expect(!M.Bosses.Holds && HudState.Boss.Name == null, "the bar goes with him"); var round = M.Round; for (var end = Time.time + 90f; Time.time < end && M.Round == round;) { M.Undead.Pending = Mathf.Min(M.Undead.Pending, 2); foreach (var z in M.Undead.Alive.ToList()) Kill(z); yield return new WaitForSeconds(0.3f); } T.Expect(M.Round > round, "and the round can end"); Quiet(true); Me.Source = Hands;
        }

        /// <summary>From round 27 on they come together, each with a bar.</summary>
        IEnumerator Pair()
        {
            ZmBosses.Quiet = false; yield return To(BossRules.Both); Quiet(false); Me.Teleport(QuestBoss.Reachable(M, Lawn) + Vector3.up * 0.02f, 0f); Me.Source = _keys; for (var end = Time.time + 45f; Time.time < end && ZmBosses.Everybody.Count < 2;) yield return null; T.Expect(ZmBosses.Everybody.Count == 2, $"round {M.Round}: both are here ({string.Join(", ", ZmBosses.Everybody.Select(x => $"{x.Kind} {x.Health:0}"))})"); if (ZmBosses.Everybody.Count < 2) yield break; yield return new WaitForSeconds(4f); T.Shot("pair_a"); var one = ZmBosses.Everybody[0]; var other = ZmBosses.Everybody[1]; T.Expect(HudState.Boss.Name == one.DisplayName && HudState.BossBeside.Name == other.DisplayName, "two bars");
            yield return Wound(one, () => false); yield return new WaitForSeconds(0.1f); T.Expect(HudState.Boss.Name == one.DisplayName && HudState.Boss.Health == 0f && HudState.BossBeside.Name == other.DisplayName, $"the bar of the fallen one empties in its place ({HudState.Boss.Name} {HudState.Boss.Health:0}, {HudState.BossBeside.Name})"); T.Shot("pair_b"); yield return new WaitForSeconds(0.55f); T.Shot("pair_b2"); yield return new WaitForSeconds(1f); T.Shot("pair_c"); T.Expect(ZmBosses.Everybody.Count == 1 && HudState.Boss.Name == other.DisplayName && HudState.BossBeside.Name == null, $"one has fallen, the other keeps his bar ({HudState.Boss.Name}, {HudState.BossBeside.Name})"); yield return Wound(other, () => false); yield return new WaitForSeconds(1.5f); T.Expect(ZmBosses.Everybody.Count == 0 && HudState.Boss.Name == null && M.Undead.Limit == int.MaxValue, "both have fallen, the bars are gone, the others come again"); T.Shot("pair_d"); Quiet(true); Me.Source = Hands;
        }

        // ---- The end of the secret ----

        IEnumerator Solve(int steps) { M.TurnPowerOn(); for (var i = 0; i < steps; i++) if (!S.Parts[i].Done) { S.Parts[i].Solve(); yield return Wait(0.7f); } }

        /// <summary>Somebody was called to a fire and sets out only after the oath is broken.</summary>
        IEnumerator Orders()
        {
            yield return Solve(5); yield return Until(() => S.Wall.IsOpen, 4f, "the wall is open"); yield return Wait(1f); var p = S.Part<OathPart>(); yield return Use(p.Spot, "sworn", () => p.Running); if (!p.Running) yield break; Quiet(false); for (var i = 0; i < 3; i++) M.Undead.Call(UndeadKind.Walker, 1, "oath", p.Fires[i].transform); yield return null; foreach (var f in p.Fires) while (f.Burns) f.Struck(); yield return new WaitForSeconds(0.2f); T.Expect(!p.Running, "the oath is broken"); yield return new WaitForSeconds(3f);
            T.Expect(M.Undead.Alive.All(z => !z.Lure), $"nobody goes on beating at cold fires ({M.Undead.Alive.Count(z => z.Lure)} of {M.Undead.Alive.Count})"); Quiet(true);
        }

        /// <summary>Effects that run until somebody stops them belong to nobody's scene.</summary>
        static List<string> Running()
        {
            var loops = new[] { "boss_brand_ground", "boss/brand_ground", "boss_coat", "boss/coat", "boss_wine", "boss/wine", "env_", "env/", "fire_", "fire/", "weapon_flame", "weapon/flame", "zm_box_light", "zm/box_light", "zm_eyes", "zm/eyes", "zm_fire", "zm/fire", "zm_trap", "zm/trap" }; var all = GameObject.Find("Vfx"); var l = new List<string>(); if (!all) return l;
            foreach (Transform c in all.transform) if (c.gameObject.activeInHierarchy && loops.Any(c.name.Contains)) l.Add($"{c.name} at {c.position:0}"); return l;
        }

        IEnumerator Steam()
        {
            yield return Solve(6); yield return Wait(8f); var p = S.Part<GeneralPart>(); T.Expect(ZmEra.At == ZmEra.Era.Then, "it is 1814"); int Steams() { var n = 0; foreach (Transform c in GameObject.Find("Vfx").transform) if (c.gameObject.activeInHierarchy && c.name.Contains("env_steam") && Vector3.Distance(c.position, p.Fountain.At) < 6f) n++; return n; } /* the basin's own: two pipes under the house steam, too */ var before = Steams(); Me.Teleport(QuestBoss.Reachable(M, p.Fountain.Point(0, 0, -(p.Fountain.Radius + 3f))) + Vector3.up * 0.02f, 0f);
            for (var i = 0; i < 2; i++) { yield return Until(() => p.Valves.Any(v => v.Works), 30f, "a valve has pressure"); var v = p.Valves.FirstOrDefault(x => x.Works); if (!v) yield break; v.ApplyDamage(new DamageInfo { Amount = 20, Attacker = Me, ShotId = Ballistics.NextShotId(), Type = DamageType.Bullet }); T.Expect(p.WaterUp, "the basin shoots up"); yield return new WaitForSeconds(1f); T.Expect(Steams() == before + 1, "and steams"); yield return Until(() => !p.WaterUp, 12f, "the water sinks"); yield return new WaitForSeconds(4f); }
            T.Expect(Steams() == before, $"without water there is no steam ({Steams()} against {before}; the basin stands at {p.Fountain.At:0}, he at {Me.transform.position:0}; all steam: {string.Join("; ", Running().Where(x => x.Contains("env_steam")))}; water {(p.WaterUp ? "up" : "down")})");
        }

        // ---- The music after the end ----

        static string Hears() { var m = Services.Audio.GetType().GetProperty("Music")?.GetValue(Services.Audio); return m?.GetType().GetProperty("Current")?.GetValue(m) as string ?? "nothing"; }
        IEnumerator Music()
        {
            if (ZombiesMode.Current && M.Phase == MatchPhase.Playing && ZmEra.At != ZmEra.Era.Now || !ZombiesMode.Current) yield return Again(); yield return Boss("butler", 1, Lawn + Vector3.forward * 5f, Lawn - Vector3.forward * 5f); yield return new WaitForSeconds(3f); T.Expect(Hears() == WhCues.MusicButler, $"the Butler has his music ({Hears()})"); yield return Dies("before the Butler");
            yield return Again(); yield return Solve(6); yield return Wait(10f); T.Expect(Hears() == WhCues.MusicFinale, $"1814 has its music ({Hears()})"); yield return Dies("in 1814");
        }
        IEnumerator Dies(string where) { Me.Invulnerable = false; M.Perks.LoseAll(); Me.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee, Direction = Vector3.forward }); yield return new WaitForSeconds(7f); T.Expect(M.Phase == MatchPhase.Ended && Hears() is "music/menu" or "nothing", $"dead {where}: the fight is over for the ears, too ({Hears()})"); T.Expect(HudState.Boss.Name == null, "and the bar is gone"); T.Shot("dead_" + where.Replace(' ', '_')); }

        // ---- Leaving ----

        IEnumerator Away(string from, string shot = null)
        {
            var old = M; GameSession.ToMenu(); yield return T.Until(() => !ZombiesMode.Current, 60f, $"off to the menu, {from}"); yield return new WaitForSeconds(2.5f); var left = Running(); T.Expect(left.Count == 0, $"{from}: no fire of the night burns in the menu ({string.Join("; ", left)})");
            var lantern = Shader.GetGlobalVector("_HsLantern"); T.Expect(!ZmBosses.Of && ZmBosses.Everybody.Count == 0 && ZmGeneral.StandardsUp == 0 && ZmGeneral.WaterRadius == 0f && !ZmSecret.Current && !ZmBlastDoor.Current && lantern == Vector4.zero, $"{from}: nobody of the house is left (bosses {ZmBosses.Everybody.Count}, standards {ZmGeneral.StandardsUp}, fountain {ZmGeneral.WaterRadius:0.0}, lantern {lantern})");
            T.Expect(ZmEra.At == ZmEra.Era.Now && HouseMood.Now == HouseMood.Kind.Gala && HouseMood.Happening == HouseMood.Event.None && Shader.GetGlobalFloat("_HsStorm") == 0f, $"{from}: it is no longer {ZmEra.At}, {HouseMood.Now}, {HouseMood.Happening}"); T.Expect(HudState.Boss.Name == null && HudState.BossBeside.Name == null && HudState.Ember < 0f && HudState.DownedLeft <= 0f && !HudState.Zombies && Time.timeScale == 1f && Actor.All.Count(a => a && a.IsUndead) == 0, $"{from}: nothing on the screen"); if (shot != null) T.Shot(shot);
        }
        IEnumerator Again()
        {
            // The old night goes on until the new one has loaded: it must not be taken for it.
            var old = ZombiesMode.Current; ZmSecret.Seed = Seed; GameSession.Start(GameSession.Config); yield return T.Until(() => ZombiesMode.Current && ZombiesMode.Current != old && ZombiesMode.Current.Phase == MatchPhase.Playing && ZmSecret.Current && ZmSecret.Current.Parts.Count == 7 && ZmSecret.Current.Parts[0].Begun, 60f, "a new night"); M = ZombiesMode.Current; S = ZmSecret.Current; Me = (PlayerActor)M.Hero; Hands = new NightHands(); Me.Source = _keys; Me.Invulnerable = true; Wanted.Clear(); M.Refund(20000); Quiet(true); yield return null; Open(); yield return Wait(0.5f);
        }

        IEnumerator Leave()
        {
            if (ZmBosses.Here) ZmBosses.Here.Withdraw(); yield return Away("a quiet night", "menu_0"); yield return Again();
            // The tray is in the air, he is on the ground, the Nuke is under way.
            yield return Boss("butler", 2, Lawn + Vector3.forward * 5f, Lawn - Vector3.forward * 5f); var b = _boss as ZmButler; for (var end = Time.time + 30f; b && Time.time < end && !(b.Tray && b.Tray.Out);) yield return null; T.Expect(b && b.Tray.Out, "the tray flies"); if (ZmPerks.TryFind(ZmPerks.SecondWind, out var wind)) M.Perks.Grant(wind); Me.Invulnerable = false; Me.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee }); M.Detonate(Me.transform.position); yield return new WaitForSeconds(0.5f); T.Expect(HudState.DownedLeft > 0f, "and he is down"); yield return Away("down before the Butler"); yield return Again();
            yield return Boss("gardener", 2, Lawn + Vector3.forward * 5f, Lawn - Vector3.forward * 5f); var g = _boss as ZmGardener; for (var end = Time.time + 40f; g && Time.time < end && g.Roots.Standing == 0;) yield return null; T.Expect(g && g.Roots.Standing > 0, "a hedge stands"); yield return Away("behind the Gardener's hedge"); yield return Again();
            // 1814 with everything the General has.
            yield return Solve(6); yield return Wait(8f); var p = S.Part<GeneralPart>(); Me.Teleport(QuestBoss.Reachable(M, p.Fountain.Point(0, 0, -(p.Fountain.Radius + 3f))) + Vector3.up * 0.02f, 0f); yield return Until(() => p.General != null, 14f, "the General comes"); p.Plant(Me.transform.position + Vector3.right * 3f); var general = ZmBosses.Here; for (var end = Time.time + 40f; general && Time.time < end && !Running().Any(x => x.Contains("brand_ground"));) { if (p.Valves.FirstOrDefault(x => x.Works) is { } v && !p.WaterUp) v.ApplyDamage(new DamageInfo { Amount = 20, Attacker = Me, ShotId = Ballistics.NextShotId(), Type = DamageType.Bullet }); yield return null; } T.Log($"burning now: {string.Join("; ", Running())}"); T.Shot("then"); void Burst() { if (p.Valves.FirstOrDefault(x => x.Works) is { } v) v.ApplyDamage(new DamageInfo { Amount = 20, Attacker = Me, ShotId = Ballistics.NextShotId(), Type = DamageType.Bullet }); } for (var end = Time.time + 45f; Time.time < end && !p.WaterUp;) { Burst(); yield return null; } T.Expect(p.WaterUp, "the water is up"); while (p.WaterUp) yield return null; yield return new WaitForSeconds(0.3f); yield return Away("1814 and the General", "menu_1"); yield return Again();
            // The first minute of the morning.
            yield return Solve(7); yield return Wait(9f); T.Expect(ZmEra.At == ZmEra.Era.Dawn, "it is morning"); T.Shot("dawn"); yield return Away("the morning after", "menu_2"); yield return Again(); T.Expect(ZmEra.At == ZmEra.Era.Now && !S.Ember.Has && M.Perks.Count == 0 && !M.Perks.Kept, "and the next night begins as always"); T.Shot("again");
        }
    }
}
