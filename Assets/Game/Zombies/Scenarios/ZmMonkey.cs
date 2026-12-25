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
    /// A monkey plays the White House: it presses every key, takes and drops the lantern, drinks, throws, falls and gets up, calls bosses, traps, Nukes, events and hounds, and does the steps of the secret whenever it likes, all at the same time. Nobody looks whether it plays well.
    /// Watched are the things that must hold whatever somebody does: nothing throws, the gun comes back into the hand, the lantern is somewhere, bosses come one at a time and go again, nobody serves the dead, effects end, the rounds go on. A breach is told with what the monkey did last.
    /// -hsMap ZM_WhiteHouse -hsSeed 1814 -hsMinutes 20 (of the game, for each night) -hsNights 2
    /// </summary>
    public class ZmMonkey : SecretRun
    {
        sealed class Keys : ICommandSource
        {
            public Vector2 Move, Look; public bool Fire, Ads, Sprint, Lethal, Use; public readonly HashSet<string> Down = new(); public int Slot, Wheel;
            public void Read(ref PlayerCommand c, float dt)
            {
                var w = c; c = default; bool D(string k) => Down.Contains(k); c.Move = Move; c.Look = Look * dt; c.Fire = w.Fire; c.Fire.Set(Fire || D("fire"), D("fire") || Fire && !w.Fire.Held); c.Ads = w.Ads; c.Ads.Set(Ads, Ads && !w.Ads.Held); c.Sprint = w.Sprint; c.Sprint.Set(Sprint, Sprint && !w.Sprint.Held); c.Lethal = w.Lethal; c.Lethal.Set(Lethal, Lethal && !w.Lethal.Held); c.Use = w.Use; c.Use.Set(Use, Use && !w.Use.Held);
                c.Jump.Set(D("jump"), D("jump")); c.Crouch.Set(D("crouch"), D("crouch")); c.Reload.Set(D("reload"), D("reload")); c.Melee.Set(D("melee"), D("melee")); c.Swap.Set(D("swap"), D("swap")); c.Tactical.Set(D("tactical"), D("tactical")); c.Inspect.Set(D("inspect"), D("inspect")); c.Slot = Slot; c.Wheel = Wheel; Slot = Wheel = 0; Down.Clear();
            }
        }
        readonly Keys _k = new(); readonly Queue<string> _did = new(); readonly Dictionary<string, int> _broken = new(); readonly Dictionary<string, float> _since = new(); readonly List<(int weight, string name, Action act)> _acts = new(); int _acted; bool _soon; float _roundAt; int _round, _baseline = -1, _most; Vector3[] _spots;
        static readonly string[] Loops = { "boss_brand", "boss_coat", "boss_wine", "env_steam", "fire_body", "weapon_flame", "zm_trap", "fire_large" };

        /// <summary>Unity says so in every picture in which something is to look towards nowhere: a line in the log each time, thousands in a minute.</summary>
        void Heard(string what, string _, LogType kind) { if (!what.StartsWith("Look rotation") || _nowhere++ > 0) return; _who = string.Join(" < ", new System.Diagnostics.StackTrace(1).ToString().Split('\n').Select(l => l.Trim()).Where(l => l.Contains("Hardscope.") && !l.Contains("Heard")).Take(4)); _then = string.Join("; ", _did); }
        int _nowhere; string _who, _then;

        void Did(string what) { _did.Enqueue($"{Time.time - _t0:0.0} {what}"); if (_did.Count > 14) _did.Dequeue(); } float _t0;
        /// <summary>Must be so. for_: it may be otherwise for so many seconds.</summary>
        void Holds(bool ok, string what, float for_ = 0f, Func<string> more = null)
        {
            if (ok) { _since.Remove(what); return; } if (!_since.TryGetValue(what, out var from)) { _since[what] = from = Time.time; } if (Time.time - from < for_ || from < 0f) return; _since[what] = -1f; _broken.TryGetValue(what, out var n); _broken[what] = n + 1; if (n < 3) { T.Fail($"{what}{(more != null ? ": " + more() : "")}"); T.Log("   before that: " + string.Join("; ", _did)); }
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            var minutes = float.Parse(ScenarioRunner.Arg("-hsMinutes", "20"), System.Globalization.CultureInfo.InvariantCulture); var nights = int.Parse(ScenarioRunner.Arg("-hsNights", "2")); yield return Begin(t); if (!Me) yield break; Application.logMessageReceived += Heard;
            for (var night = 0; night < nights; night++)
            {
                if (night > 0) { ZmSecret.Seed = Seed + night; Random.InitState(Seed + night); GameSession.Restart(); var old = M; yield return T.Until(() => ZombiesMode.Current && ZombiesMode.Current != old && ZombiesMode.Current.Phase == MatchPhase.Playing && ZmSecret.Current && ZmSecret.Current.Parts.Count == 7 && ZmSecret.Current.Parts[0].Begun, 60f, $"night {night + 1}"); M = ZombiesMode.Current; S = ZmSecret.Current; Me = (PlayerActor)M.Hero; }
                yield return Night(minutes * 60f);
            }
            Application.logMessageReceived -= Heard; T.Expect(_nowhere == 0, $"nobody turns towards nowhere ({_nowhere} times{(_nowhere == 0 ? "" : $", first {_who} after {_then}")})");
            T.Log($"{_acted} things done; broken: {(_broken.Count == 0 ? "nothing" : string.Join(", ", _broken.Select(b => $"{b.Key} x{b.Value}")))}");
        }

        IEnumerator Night(float seconds)
        {
            _t0 = Time.time; Me.Invulnerable = false; Me.Source = _k; M.Refund(1000000); Quiet(false); foreach (var g in M.Gates.ToList()) if (g.Key == ZmGate.Lock.Money) g.Open(Me.transform.position); _spots = MapMarker.Find(MarkerType.ZmBox).Concat(MapMarker.Find(MarkerType.ZmWallBuy)).Concat(MapMarker.Find(MarkerType.ZmPerk)).Concat(MapMarker.Find(MarkerType.ZmBoss)).Select(m => m.transform.position + m.transform.forward * 1.4f).ToArray(); _since.Clear(); _did.Clear(); _round = M.Round; _roundAt = Time.time; _baseline = -1; _most = 0;
            // Whoever dies is not dead: the monkey has a job.
            var real = Me.DamageFilter; Me.DamageFilter = (a, d) => { var take = real(a, d); if (take < a.Health) return take; Did("would have died"); a.Heal(999f); return 0f; }; Learn(); var next = Time.time; var nextStep = Time.time + 60f; var step = 0; var end = Time.time + seconds; var sum = _acts.Sum(a => a.weight); var calm = Time.time + 50f;
            while (Time.time < end && M.Phase == MatchPhase.Playing)
            {
                if (Time.time >= next)
                {
                    next = Time.time + Random.Range(0.05f, 1.6f); var r = Random.Range(0, sum); foreach (var (w, name, act) in _acts) { if ((r -= w) >= 0) continue; _acted++; Did(name); try { act(); } catch (Exception e) { Debug.LogException(e); Holds(false, name + " throws", 0f, () => e.Message); } break; }
                }
                if (Time.time >= nextStep) { nextStep = Time.time + Random.Range(10f, 60f); try { _soon = false; Step(ref step); if (_soon) nextStep = Time.time + Random.Range(2f, 14f); } catch (Exception e) { Debug.LogException(e); Holds(false, "a step throws", 0f, () => e.Message); } }
                Watch(); if (Time.time >= calm) { calm = Time.time + 50f; yield return Calm(); } yield return null;
            }
            T.Log($"night over: round {M.Round}, steps {S.State.DoneCount}, bosses {_most} at once, {M.Undead.BodyCount} bodies made"); Me.DamageFilter = real;
        }

        // ---- What it does ----

        void Learn()
        {
            _acts.Clear(); void A(int weight, string name, Action act) => _acts.Add((weight, name, act)); Vector3 Somewhere(float far) { var p = Me.transform.position + Quaternion.Euler(0, Random.value * 360f, 0) * Vector3.forward * far; return QuestBoss.Reachable(M, p); }
            A(30, "walks", () => { _k.Move = Random.insideUnitCircle.normalized; _k.Sprint = Random.value < 0.4f; _k.Look = new Vector2(Random.Range(-200f, 200f), Random.Range(-20f, 20f)); }); A(8, "stands", () => { _k.Move = Vector2.zero; _k.Look = Vector2.zero; }); A(14, "fires", () => _k.Fire = !_k.Fire); A(6, "aims", () => _k.Ads = !_k.Ads); foreach (var k in new[] { "jump", "crouch", "reload", "melee", "tactical", "inspect" }) A(4, k, () => _k.Down.Add(k)); A(22, "swaps", () => _k.Down.Add("swap")); A(5, "slot", () => _k.Slot = Random.Range(1, 3)); A(4, "wheel", () => _k.Wheel = Random.value < 0.5f ? 1 : -1); A(12, "grenade", () => { _k.Lethal = !_k.Lethal; if (_k.Lethal && Me.Weapons.LethalCount == 0) M.Player.SetGrenades(LethalType.Frag, 4, TacticalType.None, 0); }); A(6, "use", () => _k.Use = !_k.Use);
            A(16, "takes the lantern", () => { if (M.HeroUp) S.Lantern.Take(); }); A(5, "puts it down", () => S.Lantern.PutDown()); A(5, "loses flame", () => { if (S.Lantern.Hungry) S.Lantern.Lose(0.6f); });
            A(6, "falls", () => { if (!M.HeroUp) return; if (ZmPerks.TryFind(ZmPerks.SecondWind, out var wind)) M.Perks.Grant(wind); Me.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee }); });
            A(8, "drinks", () => { var all = Object.FindObjectsByType<ZmPerkMachine>(FindObjectsInactive.Exclude); if (M.Perks.Count > 4) M.Perks.LoseAll(); all[Random.Range(0, all.Length)].Interact(Me); });
            A(8, "takes a gun", () => { var guns = WeaponCatalog.Instance.weapons.Where(g => g.weaponClass != WeaponClass.Melee && g.magSize > 0).ToArray(); M.GivePlain(guns[Random.Range(0, guns.Length)]); }); A(3, "forges", () => { var f = Object.FindAnyObjectByType<ZmForge>(); if (f) f.Interact(Me); });
            A(5, "power-up", () => M.PowerUps.Collect((ZmPowerUp)Random.Range(0, 6), Me.transform.position)); A(3, "trap", () => { var all = Object.FindObjectsByType<ZmTrap>(FindObjectsInactive.Exclude); if (all.Length > 0) all[Random.Range(0, all.Length)].Interact(Me); });
            A(4, "calls the Butler", () => QuestBoss.Call("butler", Somewhere(7f), Quaternion.identity)); A(4, "calls the Gardener", () => QuestBoss.Call("gardener", Somewhere(7f), Quaternion.identity)); A(3, "a Butler of the late rounds", () => ZmBosses.Summon("butler", Somewhere(7f), Quaternion.identity, 0f, 3)); A(3, "sends the boss away", () => { if (ZmBosses.Here) ZmBosses.Here.Withdraw(); });
            A(30, "wounds the boss", () => { foreach (var b in ZmBosses.Everybody.ToArray()) b.ApplyDamage(new DamageInfo { Amount = 1f, Type = DamageType.Fire, Flags = ShotFlags.Ash, Zone = HitZone.Chest, Point = b.BodyCenter, Direction = Vector3.forward, Normal = Vector3.back, Attacker = Random.value < 0.5f ? Me : null }); });
            A(26, "kills some", () => { foreach (var z in M.Undead.Alive.ToArray()) if (Random.value < 0.6f) Kill(z); }); A(8, "next round", () => { if (M.Undead.Alive.Count == 0) return; var back = M.Round >= 33; if (back) foreach (var b in ZmBosses.Everybody.ToArray()) b.Withdraw(); /* no real night goes back: the pair of a late round must not stand in an early one */ M.SkipTo(back ? 6 : M.Round + Random.Range(1, 4)); }); A(3, "an event", () => M.Events.Next = new[] { "blackout", "siege", "whiteout", "dinnerbell" }[Random.Range(0, 4)]);
            A(4, "the Ember", () => { S.Ember.Give(); Local.RaiseSpareKey(); }); A(5, "is somewhere else", () => Me.Teleport(QuestBoss.Reachable(M, _spots[Random.Range(0, _spots.Length)]) + Vector3.up * 0.05f, Random.value * 360f)); A(2, "a small secret", () => { var l = S.Small.Where(x => !x.Found).ToArray(); if (l.Length > 0) l[Random.Range(0, l.Length)].Solve(); }); A(2, "pays the dog a visit", () => { if (S.Little<GoodBoySecret>() is { Found: true } g) g.KennelSpot.Interact(Me); });
        }

        /// <summary>The large secret, one thing after the other but at any moment: also in the middle of a fight, on the ground, in a breather.</summary>
        void Step(ref int step)
        {
            if (step == 2) M.TurnPowerOn(); if (S.Part<OathPart>() is { Begun: true, Done: false } o) { if (!o.Running) { Did("swears"); if (M.HeroUp) { Me.Teleport(QuestBoss.Reachable(M, o.Stone.Point(0, 0, 2f)) + Vector3.up * 0.05f, 180f); o.Spot.Interact(Me); } _soon = o.Running; } else if (Random.value < 0.6f) { Did("a fire goes out"); foreach (var f in o.Fires) while (f.Burns) f.Struck(); } else { Did("keeps the oath"); o.Solve(); step++; } return; }
            if (S.Part<GeneralPart>() is { Begun: true, Done: false } g) { Did("goes to the lawn"); _soon = Random.value < 0.7f; Me.Teleport(QuestBoss.Reachable(M, g.Fountain.Point(0, 0, -(g.Fountain.Radius + 3f))) + Vector3.up * 0.05f, 0f); if (g.Valves.FirstOrDefault(v => v.Works) is { } v) v.ApplyDamage(new DamageInfo { Amount = 20, Attacker = Me, ShotId = Ballistics.NextShotId(), Type = DamageType.Bullet }); if (g.General != null && Random.value < 0.4f) { Did("the General falls"); g.Solve(); } return; }
            foreach (var p in S.Parts) if (p.Begun && !p.Done && p is not (OathPart or GeneralPart)) { if (p is HearthsPart && Random.value < 0.6f) return; Did("solves " + p.Step); step++; p.Solve(); return; }
        }

        // ---- What must hold ----

        static readonly List<string> Now_ = new();
        static int Running() { Now_.Clear(); var all = GameObject.Find("Vfx"); if (!all) return 0; foreach (Transform c in all.transform) if (c.gameObject.activeInHierarchy && Loops.Any(c.name.Contains)) Now_.Add($"{c.name} at {c.position:0}"); return Now_.Count; }
        int _tick;
        void Watch()
        {
            var w = Me.Weapons; var g = Me.GunView; var up = M.HeroUp && Me.IsAlive; Holds(Time.timeScale == 1f, "time runs"); Holds(M.Phase == MatchPhase.Playing, "the night goes on");
            // Hands. What a swap, a throw or a drink needs is far under two seconds.
            var idle = w.State == PlayerWeapons.Hand.Ready; Holds(!idle || !g.Throwing, "no strange arm in the picture", 0.6f, () => $"{Me.CurrentWeapon?.id}, lantern {S.Lantern.At}"); Holds(!idle || w.Stowed || !g.Rig || g.Lowered < 0.05f, "the gun is up", 1f, () => $"lowered {g.Lowered:0.00}, {Me.CurrentWeapon?.id}, lantern {S.Lantern.At}"); Holds(!idle || w.Scoped || !g.Rig || !g.Rig.GetComponentInChildren<Renderer>().forceRenderingOff, "the gun is seen", 0.6f, () => $"{Me.CurrentWeapon?.id}, lantern {S.Lantern.At}"); Holds(w.State != PlayerWeapons.Hand.Gesture && w.State != PlayerWeapons.Hand.Holster, "no gesture without end", 4f, () => w.State.ToString()); Holds(w.Current != null, "a gun in the hand", 8f);
            var l = S.Lantern; Holds(l.At != QuestLantern.Place.Hidden || !S.State.Done(SecretStep.Clocks), "the lantern is somewhere", 7f); Holds(l.At == QuestLantern.Place.Hand == (g.Carried != null), "what the hand holds is the lantern", 0.1f, () => $"{l.At}, in the hand {(g.Carried ? g.Carried.name : "nothing")}"); Holds(!w.Stowed || l.At == QuestLantern.Place.Hand, "a gun is on the back only for the lantern", 0.1f); Holds(!w.HandWanted, "nobody waits for a free hand", 0.2f);
            // Bosses.
            var n = ZmBosses.Everybody.Count; _most = Mathf.Max(_most, n); Holds(n <= (M.Round >= BossRules.Both ? 2 : 1), "one boss at a time", 0f, () => string.Join(", ", ZmBosses.Everybody.Select(b => b.Kind.ToString()))); Holds(n > 0 == (HudState.Boss.Name != null), "the bar shows who is here", 0.7f, () => $"{n}, {HudState.Boss.Name}"); Holds(n < 2 || HudState.BossBeside.Name != null, "and the second one", 0.3f); Holds(n > 0 == (M.Undead.Limit == BossRules.Others), "others make room only while a boss is here"); if (n == 0) foreach (var k in new[] { "Butler", "Gardener", "General" }) _since.Remove($"the {k} gets going"); foreach (var b in ZmBosses.Everybody) { Holds(b.gameObject.activeInHierarchy && b.IsAlive, $"the {b.Kind} is here", 0.1f); Holds(b.State is ZmBoss.Mind.Fighting or ZmBoss.Mind.Waiting, $"the {b.Kind} gets going", 9f, () => b.State.ToString()); Holds(b.Health <= b.MaxHealth + 0.1f, $"no more than the whole {b.Kind}"); }
            if (++_tick % 15 != 0) return;
            var oath = S.Part<OathPart>(); Holds(oath.Running || ZmBosses.Everybody.Any(b => b.Kind == UndeadKind.Butler) || M.Undead.Alive.All(z => !z.Lure), "nobody serves the dead", 0.6f, () => $"{M.Undead.Alive.Count(z => z.Lure)} lured to {M.Undead.Alive.First(z => z.Lure).Lure.name}"); Holds(up || HudState.DownedLeft > 0f || !Me.Downed, "whoever is down gets up", 3f); Holds(M.HeroSlow >= 1f || M.Gas.Clouds > 0, "feet are free again", 3f, () => M.HeroSlow.ToString("0.00"));
            Holds(HudState.Perks.Count == M.Perks.Count && HudState.Perks.Distinct().Count() == HudState.Perks.Count, "the bar shows the tonics he has", 0.3f, () => $"{string.Join(",", HudState.Perks)} against {M.Perks.Count}"); Holds(M.PowerUps.Live.Count < 40, "gifts go away again", 0f, () => M.PowerUps.Live.Count.ToString());
            var loops = Running(); if (_baseline < 0) _baseline = loops; Holds(loops <= _baseline + 9, "effects end", 6f, () => $"{loops}: " + string.Join("; ", Now_.GroupBy(x => x.Split('(')[0]).Select(x => $"{x.Count()} {x.Key}"))); Holds(M.Undead.Alive.Count <= M.Numbers.maxAlive + 6, "not more dead than the house holds", 1f, () => M.Undead.Alive.Count.ToString());
            if (M.Round != _round) { _round = M.Round; _roundAt = Time.time; } Holds(Time.time - _roundAt < 420f, "rounds go on", 0f, () => $"round {M.Round}: pending {M.Undead.Pending}, alive {M.Undead.Alive.Count}, called {M.Undead.Called}, bosses hold {M.Bosses.Holds}, here {n}");
        }

        /// <summary>Everybody lets go for a moment. Now the guns must do what they are told.</summary>
        IEnumerator Calm()
        {
            _k.Move = _k.Look = Vector2.zero; _k.Fire = _k.Ads = _k.Sprint = _k.Lethal = _k.Use = false; Did("stops"); S.Lantern.PutDown(); for (var end = Time.time + 9f; Time.time < end && (!M.HeroUp || Time.time < end - 5f);) { Watch(); foreach (var z in M.Undead.Alive.ToArray()) Kill(z); yield return null; } if (!M.HeroUp || Me.Weapons.Other == null) yield break;
            for (var i = 0; i < 2; i++) { var from = Me.CurrentWeapon; _k.Down.Add("swap"); yield return new WaitForSeconds(2.2f); Holds(Me.CurrentWeapon != from, "the swap key works", 0f, () => $"{from.id}, {Me.Weapons.State}, lantern {S.Lantern.At}"); _since.Remove("the swap key works"); }
        }
    }
}
