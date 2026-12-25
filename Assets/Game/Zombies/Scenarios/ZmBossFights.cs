using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// The three bosses, in the yard of Blackridge or on the White House's own ground. First the rules, with a hero that does as it is told: no blow kills from full health or comes without warning, nothing that kills the others kills a boss, no way to get him stuck or shoot him from a place he cannot answer, down and up again, taken away, the round ends.
    /// Then real fights: the real player with hands of three skills (NightHands), against each of them. One FIGHT line each: seconds, blows, times down.
    /// -hsParts rules,tricks (what they learn for later rounds),look,fights,moves (pictures of every blow from 0.7 s before it)  -hsWho butler,gardener,general  -hsHands new,average,good  -hsFights butler,pistol,gardener,butler2,gardener2,both,general  -hsRuns 2  -hsVisit 3 (which tricks in moves)  -hsMap ZM_WhiteHouse (there each has his own ground)  -hsStrip 1 (two pictures every other second of the first fight)
    /// </summary>
    public class ZmBossFights : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        const string All = "rules,tricks,look,fights"; Vector3 Middle = new(0.5f, 0f, 10.5f); ScenarioRunner _t; ZombiesMode _m; readonly List<Transform> _standards = new(); Camera _beside; int _planted, _pulled, _side; float _valveAt;
        static bool Wants(string key, string what, string all) => ScenarioRunner.Arg(key, all).Split(',').Contains(what);
        static Vector3 Floor(Vector3 p, float far = 4f) => NavMesh.SamplePosition(p, out var h, far, NavMesh.AllAreas) ? h.position : p;

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 25, "mode running"); _m = ZombiesMode.Current; Random.InitState(5);
            // Only fights: just the doors that are open by then, or the test hands run through the whole house.
            var few = ZmKit.Map == ZmKit.WhiteHouse && !Wants("-hsParts", "rules", All); foreach (var g in _m.Gates.ToList()) if (!few || ZmZones.Split(g.Zones).All(z => z is "hall" or "east_room" or "lawn")) g.Open(_m.Hero.transform.position); _m.TurnPowerOn(); yield return Quiet(); var who = new[] { "butler", "gardener", "general" }.Where(w => Wants("-hsWho", w, "butler,gardener,general")).ToArray();
            if (Wants("-hsParts", "rules", All)) foreach (var w in who) yield return Rules(w);
            if (Wants("-hsParts", "tricks", All)) yield return Tricks();
            if (Wants("-hsParts", "look", All)) yield return Bar();
            if (Wants("-hsParts", "moves", All)) foreach (var w in who) yield return Moves(w);
            if (Wants("-hsParts", "fights", All)) yield return Fights();
        }

        IEnumerator Quiet() { if (ZmBosses.Here) ZmBosses.Here.Withdraw(); Empty(); foreach (var x in _m.PowerUps.Live) x.Expire(); yield return null; }
        /// <summary>Skipped in its first seconds a round still brings its whole horde: then once more.</summary>
        IEnumerator Reach(int round) { for (var tries = 0; tries < 4 && !(_m.Round == round && _m.Undead.Alive.Count > 0); tries++) { _m.SkipTo(round); for (var end = Time.time + 24f; Time.time < end && !(_m.Round == round && _m.Undead.Alive.Count > 0);) yield return null; } _t.Expect(_m.Round == round && _m.Undead.Alive.Count > 0, $"round {round} runs"); }
        void Empty() { _m.Undead.ClearAll(); _m.Undead.Pending = 0; }
        void Ground(string who) { if (ZmKit.Map == ZmKit.WhiteHouse) Middle = who == "butler" ? new Vector3(19f, 0f, 0f) : who == "gardener" ? new Vector3(0f, -1.2f, -23f) : new Vector3(0f, -1.2f, -34f); }
        void Put(Vector3 at, float yaw = 90f) => _m.Player.Teleport(Floor(at) + Vector3.up * 0.05f, yaw);

        // ---- Rules ----

        IEnumerator Rules(string who)
        {
            Ground(who); _t.Log("=== rules, " + who); var hero = _m.Hero; hero.Invulnerable = true; ZmGeneral.StandardsUp = 0; yield return Reach(who == "butler" ? 9 : 14); ZmBosses.Quiet = true; var at = Floor(Middle + Vector3.right * 7f); Put(Middle - Vector3.right * 5f); yield return null;
            var gone = 0; var parts = 0; var b = ZmBosses.Summon(who, at, Quaternion.Euler(0, -90, 0)); if (!b) { _t.Fail("nobody came"); yield break; } void Gone(ZmBoss _) => gone++; b.Gone += Gone; b.PartChanged += _ => parts++; _t.Expect(ZmBosses.Summon("butler", at, Quaternion.identity) == null, "never two at once"); Empty();      // only now: an empty round without a boss would be over
            DamageInfo Hit(float amount, DamageType type, ShotFlags f = 0, bool mine = true) => new() { Amount = amount, Type = type, Flags = f, Zone = HitZone.Chest, Point = b.BodyCenter, Direction = b.transform.forward, Normal = -b.transform.forward, Attacker = mine ? hero : null, ShotId = mine ? Ballistics.NextShotId() : 0 };
            bool Up() => b.State == ZmBoss.Mind.Fighting; void Wet(float s) { if (b is ZmGeneral g && g.CoatOn) g.Douse(s); }
            b.ApplyDamage(Hit(1e6f, DamageType.Bullet)); _t.Expect(b.Health == b.MaxHealth, "nothing hurts him while he comes"); yield return _t.Until(Up, 6, "he stands"); yield return null; _t.Expect(HudState.Boss.Name == b.DisplayName && HudState.Boss.MaxHealth == b.MaxHealth, $"the bar says {HudState.Boss.Name}");
            if (b is ZmGeneral first) { b.ApplyDamage(Hit(1e6f, DamageType.Bullet)); _t.Expect(b.Health == b.MaxHealth && first.CoatOn, "the coat takes bullets"); first.Douse(8f); _t.Expect(!first.CoatOn && b.Shield == 0f, "water opens him"); yield return new WaitForSeconds(8.6f); _t.Expect(first.CoatOn, "and after 8 s he burns again"); first.Douse(40f); }

            // Everything that kills the others in one blow.
            foreach (var (what, d) in new[] { ("a grenade of a million", Hit(1e6f, DamageType.Explosion)), ("the Nuke", Hit(1e7f, DamageType.Fire, ShotFlags.Ash, false)), ("Deathblow", Hit(1e6f, DamageType.Bullet, ShotFlags.Deathblow)), ("a trap", Hit(1e6f, DamageType.Electric, 0, false)), ("the wonder gun", Hit(1e6f, DamageType.Electric)) })
            {
                while (!Up()) yield return null; Wet(20f); var was = b.Health; var blow = d; blow.Direction = b.transform.forward; b.ApplyDamage(blow); var share = (was - b.Health) / b.MaxHealth; _t.Expect(b.IsAlive && share is > 0.002f and < 0.13f, $"{what} takes {share * 100:0.0} % of him"); yield return new WaitForSeconds(5f);
            }

            // The hero cannot be killed from full health by anything he does, and every blow is announced.
            hero.Invulnerable = false; var worst = 0f; var soonest = 9f; var blows = 0; var seen = new HashSet<int>(); var falls = b.FallsAt; var away = Time.time + 9f; void Hurt(Actor a, DamageInfo d) { if (d.Attacker != b) return; blows++; worst = Mathf.Max(worst, d.Amount); hero.Heal(1000f); } hero.Damaged += Hurt; var idle = new List<long>();
            using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 16))
                for (var end = Time.time + 34f; Time.time < end && ZmBosses.Here == b;) { Empty(); if (Time.time > away) { away += 6f; Put(b.transform.position.x > Middle.x ? Middle - Vector3.right * 6f : Middle + Vector3.right * 6f); } if (b.Doing != 0 && b.FallsAt != falls && b.FallsAt > Time.time) { falls = b.FallsAt; seen.Add(b.Doing); soonest = Mathf.Min(soonest, falls - Time.time + Time.deltaTime); } if (gc.Valid) idle.Add(gc.LastValue); yield return null; }
            hero.Damaged -= Hurt; hero.Invulnerable = true; hero.Heal(1000f); idle.Sort(); _t.Expect(blows > 0 && worst < 74f, $"{blows} blows at somebody who only stands there, the worst {worst:0}, round {_m.Round}"); if (_m.Round < 10) _t.Expect(worst <= BossRules.Hard * BossRules.Force(_m.Round) + 0.5f, "gentler before round 10"); _t.Expect(soonest >= 0.69f, $"{seen.Count} different moves, never less than {soonest:0.00} s before the blow"); if (idle.Count > 0) _t.Log($"garbage a frame meanwhile, all of the game: half of them under {idle[idle.Count / 2] / 1024f:0.0} KB");
            using (var own = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame")) { yield return null; yield return null; var without = own.LastValue; for (var k = 0; k < 200; k++) b.Tick(1e-5f, Time.time); yield return null; var each = (own.LastValue - without) / 200f; _t.Expect(each < 40f, $"garbage a tick {each:0} bytes"); }

            // Down: he lets go, and comes again after.
            if (_m.Perks.SecondWindsSold < ZmPerks.SecondWindLimit)
            {
                ZmPerks.TryFind(ZmPerks.SecondWind, out var wind); _m.Perks.Grant(wind); while (!Up()) yield return null; hero.Invulnerable = false; hero.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee }); yield return new WaitForSeconds(0.4f); _t.Expect(HudState.DownedLeft > 0f && b.State is ZmBoss.Mind.Waiting or ZmBoss.Mind.Changing, "he waits while the hero is down");
                var before = b.BlowsLanded; yield return _t.Until(() => _m.HeroUp && Up(), 12, "and fights on after"); _t.Expect(b.BlowsLanded == before, "nobody is hit on the ground"); hero.Invulnerable = true;
            }

            // Far away behind walls, up on furniture, on an island nothing leads to.
            var far = MapMarker.Find(MarkerType.ZmPerk).First(k => k.param == "hairtrigger").transform; Put(far.position + far.forward * 1.5f, 0f); yield return _t.Until(() => (b.transform.position - hero.transform.position).magnitude < 12f, 40, "he finds the hero upstairs"); _t.Log($"came up elsewhere {b.Moved} times"); Put(Middle, 0f); yield return _t.Until(() => (b.transform.position - hero.transform.position).magnitude < 12f && Mathf.Abs(b.transform.position.y - hero.transform.position.y) < 1.5f, 40, "and down again");
            var stage = new GameObject("Table") { layer = Layers.Default }; stage.transform.position = Floor(Middle); var top = stage.AddComponent<BoxCollider>(); top.center = new Vector3(0, 0.9f, 0); top.size = new Vector3(3.4f, 1.8f, 3.4f); var hole = stage.AddComponent<NavMeshObstacle>(); hole.shape = NavMeshObstacleShape.Box; hole.center = top.center; hole.size = top.size; hole.carving = true; Physics.SyncTransforms();
            hero.Invulnerable = false; blows = 0; hero.Damaged += Hurt; yield return new WaitForSeconds(0.3f); _m.Player.Teleport(stage.transform.position + Vector3.up * 1.85f, 0f); for (var stop = Time.time + 45f; Time.time < stop && blows == 0;) { Empty(); yield return null; } _t.Expect(blows > 0, $"nobody is safe on a stage of 1.8 m (perch {_m.HeroPerch:0.0}; he is {b.State}, doing {b.Doing}, {Vector3.Distance(b.transform.position, hero.transform.position):0.0} m away, came up elsewhere {b.Moved} times)"); hero.Damaged -= Hurt; hero.Invulnerable = true; hero.Heal(1000f); Object.Destroy(stage); Put(Middle, 0f);

            // Every part is fought, however hard he is hit; then he falls and the round goes on.
            var got = _m.PowerUps.Collected; for (var limit = Time.time + 400f; b.IsAlive && Time.time < limit;) { Empty(); Wet(9f); var blow = Hit(b.MaxHealth, DamageType.Bullet); if (!b.Proof) b.ApplyDamage(blow); yield return new WaitForSeconds(0.2f); }
            _t.Expect(!b.IsAlive && parts == b.Marks.Length && b.Part == b.Marks.Length + 1, $"{parts} changes on the way, all {b.Marks.Length + 1} parts fought"); _t.Expect(gone == 1 && b.Slain && ZmBosses.Here == null, $"told once that he is gone ({gone})"); _t.Expect(_m.PowerUps.Live.Count + _m.PowerUps.Collected == got, "nothing lies there while he is still on his knees"); yield return new WaitForSeconds(0.7f); _t.Expect(HudState.Boss.Name == null, "the bar is cleared"); yield return new WaitForSeconds(1.3f); var left = _m.PowerUps.Live.Count + _m.PowerUps.Collected - got; _t.Expect(left >= 2, $"{left} things left behind, two seconds after the last hit");
            var round = _m.Round; Empty(); yield return _t.Until(() => _m.Round > round, 30, "the next round begins"); yield return _t.Until(() => !b.gameObject.activeSelf, 12, "the body is cleared away");

            // Taken away in the middle and called again with the health he had.
            yield return Quiet(); b = ZmBosses.Summon(who, at, Quaternion.identity); gone = 0; b.Gone += Gone; yield return _t.Until(Up, 6, "he comes a second time"); b.Withdraw(); _t.Expect(gone == 1 && !b.Slain && ZmBosses.Here == null && !_m.Bosses.Holds, "taken away: told once, not slain"); yield return null;
            var had = b.MaxHealth * 0.4f; b = ZmBosses.Summon(who, at, Quaternion.identity, had); yield return null; _t.Expect(Mathf.Abs(b.Health - had) < 1f && b.Part == 2, $"called again with what he had, in part {b.Part}"); yield return Quiet();
        }

        // ---- What they learn for later rounds ----

        IEnumerator Tricks()
        {
            _t.Log("=== tricks"); var hero = _m.Hero; hero.Invulnerable = true; DamageInfo Hit(ZmBoss b, float share) => new() { Amount = b.MaxHealth * share, Type = DamageType.Explosion, Zone = HitZone.Chest, Point = b.BodyCenter, Direction = Vector3.up, Attacker = hero, ShotId = Ballistics.NextShotId() };
            Ground("butler"); yield return Quiet(); yield return Reach(9); Empty(); Put(Middle - Vector3.right * 3.5f); var butler = (ZmButler)ZmBosses.Summon("butler", Floor(Middle + Vector3.right * 3.5f), Quaternion.Euler(0, -90, 0), 0f, 3); while (butler.Part < 2) { if (!butler.Proof) butler.ApplyDamage(Hit(butler, 1f)); yield return null; }
            for (var end = Time.time + 60f; Time.time < end && !butler.Bearer;) { _m.Undead.Pending = 0; yield return null; } var waiter = butler.Bearer; _t.Expect(waiter, "a waiter comes with wine"); if (waiter)
            {
                var next = 0f; var shot = 0; for (var end = Time.time + 60f; Time.time < end && butler.Glasses == 0 && waiter.IsAlive;) { _m.Undead.Pending = 0; var gap = butler.transform.position - hero.transform.position; gap.y = 0f; if (gap.magnitude < 5f) Put(butler.transform.position - (gap.sqrMagnitude > 0.1f ? gap.normalized : Vector3.right) * 8f, 90f); if (Time.time > next && waiter.Inside && shot < 5) { next = Time.time + 1.5f; ZmKit.Watch(_t, "trick_wine_" + shot++, waiter.transform.position, 4f, 1f); } yield return null; }
                yield return new WaitForSeconds(0.2f); Watch("trick_drinks", butler, hero); _t.Expect(butler.Glasses > 0, $"he drinks: {butler.Health / butler.MaxHealth * 100:0} % of his health, never above the mark"); _t.Expect(butler.Health <= butler.MaxHealth * 0.5f + 1f, "never above the mark"); if (butler.Bearer) butler.Bearer.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.Bullet, Attacker = hero }); yield return null; yield return null;
            }
            yield return Quiet(); Ground("gardener"); Put(Middle - Vector3.right * 3f); var gardener = (ZmGardener)ZmBosses.Summon("gardener", Floor(Middle + Vector3.right * 4f), Quaternion.Euler(0, -90, 0), 0f, 2); for (var end = Time.time + 60f; Time.time < end && gardener.Doing != 4;) { Empty(); if (gardener.Doing == 0 && Vector3.Distance(gardener.transform.position, hero.transform.position) < 4f) Put(hero.transform.position - (gardener.transform.position - hero.transform.position).normalized * 5f); yield return null; }
            _t.Expect(gardener.Doing == 4, "he grows a hedge"); yield return new WaitForSeconds(gardener.FallsAt - Time.time + 1.4f); var most = gardener.Roots.Standing; _t.Expect(most >= 4, $"{most} pieces of it stand"); ZmKit.Watch(_t, "trick_hedge_a", hero.transform.position, 7f, 3.4f); Watch("trick_hedge", gardener, hero);
            var free = 0; for (var i = 0; i < 24; i++) { var d = Quaternion.Euler(0, i * 15f, 0) * Vector3.forward; if (!Physics.CapsuleCast(hero.transform.position + Vector3.up * 0.5f, hero.transform.position + Vector3.up * 1.4f, 0.3f, d, 6f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) free++; } _t.Expect(free is > 4 and < 24, $"{free} of 24 ways are open"); yield return new WaitForSeconds(7f); _t.Expect(gardener.Roots.Standing == 0, "and it sinks again"); yield return Quiet();
        }

        // ---- Every blow, seen from the side and by the one it is meant for ----

        IEnumerator Moves(string who)
        {
            Ground(who); yield return Quiet(); var hero = _m.Hero; hero.Invulnerable = true; Put(Middle - Vector3.right * 4.5f); ZmGeneral.StandardsUp = 0; void None(Vector3 _) { } ZmGeneral.Planting += None; var b = ZmBosses.Summon(who, Floor(Middle + Vector3.right * 4.5f), Quaternion.Euler(0, -90, 0)); if (!b) { _t.Fail("nobody came"); yield break; }
            if (int.TryParse(ScenarioRunner.Arg("-hsVisit"), out var visit)) { b.Withdraw(); b = ZmBosses.Summon(who, Floor(Middle + Vector3.right * 4.5f), Quaternion.Euler(0, -90, 0), 0f, visit); }
            foreach (var at in new[] { 0.3f, 1f, 1.9f }) { yield return new WaitForSeconds(at == 1f ? 0.7f : at < 1f ? 0.3f : 0.9f); Watch($"{who}_0_enters_{at * 10:00}", b, hero); }
            var seen = new HashSet<int>(); var parts = b.Marks.Length + 1;
            for (var part = 1; part <= parts && b.IsAlive; part++)
            {
                seen.Clear(); var far = true; var swap = Time.time + 9f; void Step(Vector3 to) { far = !far; swap = Time.time + 9f; var away = to.normalized; Put(b.transform.position - away * (far ? 7f : 2.4f), Quaternion.LookRotation(away).eulerAngles.y); }
                for (var end = Time.time + 40f; Time.time < end && seen.Count < 5;)
                {
                    if (b.Visit < 3) Empty(); else _m.Undead.Pending = 0; var d = b.transform.position - hero.transform.position; d.y = 0f; Look(d); if (Time.time > swap && b.Doing == 0) Step(d); if (b is ZmGeneral g && g.CoatOn && seen.Count >= 3) { g.Douse(6f); if (!g.CoatOn) { yield return new WaitForSeconds(0.25f); Watch($"{who}_{part}_doused", b, hero); } }
                    if (b.Doing == 0 || b.FallsAt < Time.time || !seen.Add(b.Doing)) { yield return null; continue; }
                    var move = b.Doing; var falls = b.FallsAt; foreach (var at in new[] { -0.65f, -0.3f, 0f, 0.2f, 0.7f, 1.3f }) { while (Time.time < falls + at) { d = b.transform.position - hero.transform.position; d.y = 0f; Look(d); yield return null; } Watch($"{who}_{part}_move{move}_{(at + 0.65f) * 100:000}", b, hero); }
                    Step(d); yield return null;
                }
                _t.Log($"{who}, part {part}: {seen.Count} moves"); while (b.IsAlive && b.Part == part) { if (b is ZmGeneral g && g.CoatOn) g.Douse(9f); if (!b.Proof) b.ApplyDamage(new DamageInfo { Amount = b.MaxHealth, Type = DamageType.Explosion, Direction = Vector3.up, Attacker = hero, ShotId = Ballistics.NextShotId() }); yield return new WaitForSeconds(0.1f); }
                yield return new WaitForSeconds(0.8f); Watch($"{who}_{part}_changes", b, hero);
            }
            ZmGeneral.Planting -= None; yield return new WaitForSeconds(1.5f); Watch($"{who}_9_down", b, hero); yield return Quiet();
            void Look(Vector3 to) { if (_m.Player is PlayerActor p && to.sqrMagnitude > 0.01f && Vector3.Angle(p.AimDirection, to) > 12f) _m.Player.Teleport(p.transform.position, Quaternion.LookRotation(to).eulerAngles.y); }
        }

        // ---- The bar at every size ----

        IEnumerator Bar()
        {
            _t.Log("=== the bar"); Ground("butler"); Put(Middle - Vector3.right * 6f); var hero = _m.Hero; hero.Invulnerable = true; yield return Quiet(); var b = ZmBosses.Summon("butler", Floor(Middle), Quaternion.Euler(0, -90, 0)); yield return new WaitForSeconds(0.45f); Sizes("a_comes", 1728); yield return new WaitForSeconds(2f); Sizes("b_whole", 1728);
            DamageInfo Blast() => new() { Amount = b.MaxHealth, Type = DamageType.Explosion, Direction = Vector3.up, Attacker = hero, ShotId = Ballistics.NextShotId() };
            foreach (var p in ZmPerks.All) _m.Perks.Grant(p); _m.PowerUps.Collect(ZmPowerUp.DoublePay, b.transform.position); yield return new WaitForSeconds(0.4f); while (b.Proof) yield return null; b.ApplyDamage(Blast()); yield return new WaitForSeconds(0.12f); foreach (var w in new[] { 1280, 1728, 3456 }) Sizes("c_hit", w);
            for (var i = 0; i < 60 && b.Shield > 0f; i++) { b.ApplyDamage(new DamageInfo { Amount = b.MaxHealth * 0.012f, Type = DamageType.Bullet, Direction = -b.transform.forward, Normal = b.transform.forward, Point = b.BodyCenter + b.transform.forward * 0.8f, Attacker = hero, ShotId = Ballistics.NextShotId() }); yield return new WaitForSeconds(0.1f); if (i == 3) Sizes("d_shield", 1728); } yield return new WaitForSeconds(0.1f); Sizes("e_open", 1728);
            var second = false; for (var end = Time.time + 200f; b.IsAlive && Time.time < end;) { Empty(); if (!b.Proof) b.ApplyDamage(Blast()); if (b.Part == 2 && !second) { second = true; yield return new WaitForSeconds(0.5f); Sizes("f_second", 1728); } yield return new WaitForSeconds(0.15f); }
            yield return new WaitForSeconds(0.35f); Sizes("g_fallen", 1728); yield return new WaitForSeconds(0.45f); Sizes("h_goes", 1728); yield return new WaitForSeconds(1.5f); Sizes("i_gone", 1728); yield return Quiet();
        }
        void Sizes(string name, int w) => _t.Shot($"bar_{name}_{w}", null, w == 1728 ? 1729 : w, w switch { 1280 => 720, 3456 => 2234, _ => 1117 });

        // ---- Real fights ----

        /// <summary>When they come and what a sensible player has by then; pistol: somebody who is not ready.</summary>
        static readonly (string who, int round, int visit, string guns, string[] tonics, float from, float to)[] Kits =
        {
            ("butler", 7, 1, "carbine,r357", new[] { ZmPerks.SecondWind, ZmPerks.Ironhide }, 55, 100), ("pistol", 7, 1, "p9,r357", new string[0], 0, 420),
            ("gardener", 12, 1, "carbine+,ak", new[] { ZmPerks.SecondWind, ZmPerks.Ironhide, ZmPerks.Quickhands }, 55, 100),
            ("butler2", 17, 2, "ak+,carbine+", new[] { ZmPerks.SecondWind, ZmPerks.Ironhide, ZmPerks.Quickhands, ZmPerks.HairTrigger }, 50, 110),
            ("gardener2", 22, 2, "ak+,lmg+", new[] { ZmPerks.SecondWind, ZmPerks.Ironhide, ZmPerks.Quickhands, ZmPerks.HairTrigger, ZmPerks.DeadEye }, 50, 120),
            ("both", 27, 3, "ak+,lmg+", new[] { ZmPerks.SecondWind, ZmPerks.Ironhide, ZmPerks.Quickhands, ZmPerks.HairTrigger, ZmPerks.DeadEye, ZmPerks.Fleetfoot }, 60, 200),
            ("general", 16, 1, "ak+,carbine+", new[] { ZmPerks.SecondWind, ZmPerks.Ironhide, ZmPerks.Quickhands, ZmPerks.HairTrigger }, 170, 250)
        };
        static string Kind(string who) => who == "pistol" || who == "both" ? "butler" : who.TrimEnd('2');

        IEnumerator Fights()
        {
            var runs = int.Parse(ScenarioRunner.Arg("-hsRuns", "2")); var strip = ScenarioRunner.Arg("-hsStrip", "0") != "0"; var table = new Dictionary<string, List<float>>(); ZmGeneral.Planting += Plant; ZmGeneral.Water = Floor(Middle); ZmGeneral.WaterRadius = 4.5f;
            _t.Log("FIGHT\twho\thands\tround\tseconds\tparts\tblows\ttaken\tdown\tmoved\tidle\tshots\trefills\tvalves\tpulled\trunning, target, aiming, firing, reloading, empty");
            foreach (var w in ScenarioRunner.Arg("-hsFights")?.Split(',') ?? Kits.Select(k => k.who).ToArray()) foreach (var hands in new[] { "new", "average", "good" }) if (Wants("-hsHands", hands, "new,average,good")) { var l = table[w + " " + hands] = new List<float>(); for (var r = 0; r < runs; r++) yield return One(w, hands, r, strip && r == 0, l); }
            ZmGeneral.Planting -= Plant; ZmGeneral.WaterRadius = 0f; foreach (var k in table) if (k.Value.Count > 0) _t.Log($"MEAN {k.Key}: {k.Value.Average():0} s");
            void Mean(string key, float from, float to) { if (table.TryGetValue(key, out var l) && l.Count > 0) _t.Expect(l.Average() >= from && l.Average() <= to, $"{key}: {l.Average():0} s, wanted {from:0} to {to:0}"); } foreach (var k in Kits) Mean(k.who + " average", k.from, k.to);
        }

        IEnumerator One(string who, string skill, int run, bool strip, List<float> times)
        {
            var kit = Kits.First(k => k.who == who); var me = _m.Hero as PlayerActor; if (!me) { _t.Fail("no real player"); yield break; } Ground(Kind(who)); ZmGeneral.Water = Floor(Middle); Random.InitState(100 + run * 31 + skill.Length); yield return Quiet(); Unplant(); _planted = _pulled = _side = 0; _valveAt = 0f; me.Invulnerable = true; me.Source = null; yield return Reach(kit.round);
            foreach (var p in _m.PowerUps.Live) p.Expire(); _m.Perks.LoseAll(); foreach (var p in kit.tonics) if (ZmPerks.TryFind(p, out var perk)) _m.Perks.Grant(perk); me.ResetHealth(kit.tonics.Contains(ZmPerks.Ironhide) ? _m.Numbers.ironhide : ZmRules.PlayerHealth); while (me.Weapons.Current != null) me.RemoveCurrentWeapon(); foreach (var g in kit.guns.Split(',').Reverse()) me.GiveWeapon(WeaponCatalog.Get(g.TrimEnd('+')), g.EndsWith("+")); Put(Middle - Vector3.right * (Kind(who) == "butler" ? 3.5f : 6f));
            var hands = new NightHands { Knife = false, Hold = kit.guns.Split(',')[0].TrimEnd('+') }; switch (skill) { case "new": hands.React = 0.5f; hands.Wobble = 2.3f; hands.Settle = 0.18f; hands.Heads = 0.2f; hands.Clicks = 3.8f; hands.Care = 0.5f; break; case "good": hands.React = 0.26f; hands.Wobble = 0.9f; hands.Settle = 0.09f; hands.Heads = 0.7f; hands.Clicks = 6.5f; hands.Care = 0.9f; break; }
            var boss = who == "both" ? ZmBosses.Beside("butler", Floor(Middle + Vector3.right * 3.5f), Quaternion.Euler(0, -90, 0)) : ZmBosses.Summon(Kind(who), Floor(Middle + Vector3.right * (Kind(who) == "butler" ? 3.5f : 6f)), Quaternion.Euler(0, -90, 0), 0f, kit.visit); var second = who == "both" ? ZmBosses.Beside("gardener", Floor(Middle + new Vector3(4f, 0f, 4f)), Quaternion.Euler(0, -90, 0)) : null; if (!boss) { _t.Fail("nobody came"); yield break; } me.Source = hands; me.Invulnerable = false; var start = Time.time; var parts = 1; boss.PartChanged += _ => { parts++; _t.Log($"   {Time.time - start:0} s: part {parts}"); }; var downs = 0; var taken = 0f; var shots = 0; var refills = 0; var valves = 0; var real = me.DamageFilter; var again = false;
            // A blow that would put them down is counted and healed, and goes on far from everybody, as in ZmNight.
            me.DamageFilter = (a, d) => { if (d.Type == DamageType.World) return 0f; if (d.Attacker is ZmBoss) taken += d.Amount; if (d.Amount < a.Health) return d.Amount; downs++; _t.Log($"   {Time.time - start:0} s: down by {(d.Attacker is ZmBoss by ? $"the {by.Kind}, move {by.Doing}" : "the others")}"); me.Heal(1000f); again = true; return 0f; };
            var valve = who == "general" ? GameObject.CreatePrimitive(PrimitiveType.Sphere).transform : null; if (valve) { Object.Destroy(valve.GetComponent<Collider>()); valve.localScale = Vector3.one * 0.35f; }
            void Shot(ShotEvent s)
            {
                if (s.Shooter != me) return; shots++; if (!valve || !hands.Mark.HasValue || Vector3.Cross(s.Direction, valve.position - s.Origin).magnitude > 0.3f) return;
                hands.Mark = null; valves++; _valveAt = Time.time + 12f;      // as GeneralPart: seven seconds of water, five until the next one gurgles
                 _side = (_side + 1) % 3; Services.Vfx.Dust(SurfaceType.Concrete, valve.position, Vector3.up, 2f); if ((boss.transform.position - ZmGeneral.Water).magnitude < ZmGeneral.WaterRadius + 1f) ((ZmGeneral)boss).Douse(8f);
            }
            GameEvents.ShotFired += Shot; var next = 0f; var shot = 0; var moved = 0;
            while (ZmBosses.Everybody.Count > 0 && Time.time - start < 420f)
            {
                if (me.Weapons.Current is { } gun && gun.Mag + gun.Reserve < 10 && (me.Weapons.Other == null || me.Weapons.Other.Mag + me.Weapons.Other.Reserve < 10)) { me.RefillAmmo(true); refills++; }
                if (boss.Moved != moved) { moved = boss.Moved; _t.Log($"   {Time.time - start:0} s: comes up elsewhere, {boss.WhyMoved}; he {boss.transform.position:0.0}, hero {me.transform.position:0.0} on {_m.HeroGround:0.0}"); }
                if (again) { again = false; Away(me, boss); hands.Forget(); foreach (var z in _m.Undead.Alive) z.Stun(1.5f); foreach (var x in ZmBosses.Everybody) x.Relent(2.5f); }
                if (boss is ZmGeneral g) Lure(g, me, hands, valve); if (strip && Time.time >= next) { next = Time.time + 2f; Watch($"{who}_{shot++:000}", boss, me); } yield return null;
            }
            GameEvents.ShotFired -= Shot; me.DamageFilter = real; me.Source = null; me.Invulnerable = true; if (valve) Object.Destroy(valve.gameObject); Unplant(); var seconds = Time.time - start; times.Add(seconds); var health = boss.Health / boss.MaxHealth;
            _t.Log($"FIGHT\t{who}\t{skill}\t{kit.round}\t{seconds:0}\t{parts}\t{boss.BlowsLanded}\t{taken:0}\t{downs}\t{boss.Moved}\t{boss.LongestIdle:0.0}\t{shots}\t{refills}\t{valves}\t{_pulled}/{_planted}\t{string.Join(", ", hands.Spent.Select(x => x.ToString("0")))}");
            if (second) _t.Expect(!second.IsAlive, "the second one too"); if (who != "pistol") _t.Expect(!boss.IsAlive && parts == boss.Marks.Length + 1, $"{who} against {skill} hands: {(boss.IsAlive ? $"{health * 100:0} % left" : "beaten")} after {parts} parts in {seconds:0} s, down {downs} times"); _t.Expect(boss.LongestIdle < 6f, $"never stuck (longest {boss.LongestIdle:0.0} s)"); if (strip) { yield return new WaitForSeconds(1.2f); Watch($"{who}_{shot:000}_end", boss, me); }
        }

        void Away(PlayerActor me, ZmBoss boss)
        {
            var best = me.transform.position; var top = 0f; for (var i = 0; i < 24; i++) { var p = Floor(Middle + Quaternion.Euler(0, i * 45f, 0) * Vector3.forward * (i < 8 ? 9f : i < 16 ? 7f : 5f), 1.5f); var room = (boss.transform.position - p).magnitude; foreach (var z in _m.Undead.Alive) room = Mathf.Min(room, (z.transform.position - p).magnitude * 1.3f); if (room > top) { top = room; best = p; } }
            Put(best, Quaternion.LookRotation(Middle - best + Vector3.forward * 0.01f).eulerAngles.y);
        }

        /// <summary>What somebody does who has understood him: stands so that he comes past the fountain, shoots the valve when he steams, pulls out the standards.</summary>
        void Lure(ZmGeneral g, PlayerActor me, NightHands hands, Transform valve)
        {
            var water = ZmGeneral.Water; var at = me.transform.position; valve.position = water + Quaternion.Euler(0, _side * 120f, 0) * Vector3.forward * 2.2f + Vector3.up * 0.6f; hands.Mark = null;
            for (var i = _standards.Count - 1; i >= 0; i--) { var s = _standards[i]; var d = s.position - at; d.y = 0f; if (d.magnitude > 1.4f) continue; s.localScale -= Vector3.one * (Time.deltaTime / 1.2f); if (s.localScale.x > 0.1f) continue; _pulled++; _standards.RemoveAt(i); Drop(s); ZmGeneral.StandardsUp = _standards.Count; }
            if (g.Part > 2 || !g.CoatOn) { hands.Errand = null; return; } var off = g.transform.position - water; off.y = 0f; var near = off.magnitude < ZmGeneral.WaterRadius;
            if (near && Time.time >= _valveAt && hands.Near > 2.2f && !g.Threatens(at)) { hands.Mark = valve.position; hands.Errand = null; return; }
            if (_standards.Count > 0 && hands.Near > 4f) { hands.Errand = Floor(_standards[0].position, 2f); hands.LookAt = _standards[0].position; return; }
            if (near) { hands.Errand = null; return; } hands.Errand = Floor(water - off.normalized * 4.5f); hands.LookAt = g.BodyCenter;
        }
        void Plant(Vector3 near) { _planted++; var s = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform; Object.Destroy(s.GetComponent<Collider>()); s.position = near + Vector3.up; _standards.Add(s); ZmGeneral.StandardsUp = _standards.Count; Services.Vfx.Play("fire/small", near + Vector3.up * 2f, Quaternion.identity, s); _t.StartCoroutine(Calls(s)); }
        IEnumerator Calls(Transform s) { while (s) { if (_m.Undead.Alive.Count < 7) _m.Undead.Call(UndeadKind.Walker, 1); yield return new WaitForSeconds(9f); } }
        /// <summary>The fire on it belongs to the effects service and must not be destroyed with it.</summary>
        static void Drop(Transform s) { while (s.childCount > 0) { var c = s.GetChild(0); c.SetParent(null); c.gameObject.SetActive(false); } Object.Destroy(s.gameObject); }
        void Unplant() { foreach (var s in _standards) if (s) Drop(s); _standards.Clear(); ZmGeneral.StandardsUp = 0; }

        /// <summary>From the side, both in the picture, and what the player sees.</summary>
        void Watch(string name, ZmBoss b, Actor me)
        {
            if (!_beside) { _beside = new GameObject("Beside").AddComponent<Camera>(); _beside.enabled = false; _beside.nearClipPlane = 0.05f; _beside.fieldOfView = 55; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(_beside).renderPostProcessing = true; }
            var mid = (b.BodyCenter + me.BodyCenter) * 0.5f; var along = b.BodyCenter - me.BodyCenter; along.y = 0f; var side = Vector3.Cross(Vector3.up, along.normalized); var far = Mathf.Max(5f, along.magnitude * 0.8f + 2.5f); if (Physics.SphereCast(mid, 0.2f, side, out _, far, 1 << Layers.Default)) side = -side; if (Physics.SphereCast(mid, 0.2f, side, out var h, far, 1 << Layers.Default)) far = Mathf.Max(1.5f, h.distance);
            _beside.transform.position = mid + side * far + Vector3.up * 1.4f; _beside.transform.rotation = Quaternion.LookRotation(mid - _beside.transform.position); _t.Shot(name + "_side", _beside, 640, 400); _t.Shot(name + "_eye", null, 640, 400);
        }
    }
}
