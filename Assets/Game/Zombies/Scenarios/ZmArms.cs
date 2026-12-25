using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// The guns of a map (-hsMap ZM_WhiteHouse) with the real player: every gun on its wall and what it costs, whether each part of the house has better ones than the last, hits to kill by round and step of the Forge, what the crate gives, ammunition, the Forge twice, and the four effects on a crowd.
    /// -hsParts table,walls,crate,forge,look,effects,show,cost picks some of them.
    /// </summary>
    public class ZmArms : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        ScenarioRunner _t; ZombiesMode _m; PlayerActor _me; ZmShop Shop => _m.Numbers.shop;
        static T[] All<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);
        void Money(int n) => _m.Refund(n - _m.Points);
        static WaitForSeconds W(float s) => new(s);

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 20, "the night begins"); _m = ZombiesMode.Current; _me = _m ? _m.Hero as PlayerActor : null; if (!_me) { t.Fail("no real player"); yield break; }
            _me.Invulnerable = true; _m.Undead.Hold = true; Random.InitState(5); ZmKit.OpenEverything(_m); yield return W(7f); _m.Undead.ClearAll();
            foreach (var p in ScenarioRunner.Arg("-hsParts", "table,walls,crate,forge,look,effects,cost").Split(',')) switch (p) { case "table": Table(); break; case "walls": yield return Walls(); break; case "crate": Crate(); break; case "forge": yield return Forge(); break; case "look": yield return Look(); break; case "effects": yield return Effects(); break; case "show": yield return Show(); break; case "cost": yield return Cost(); break; }
        }

        /// <summary>On to this round. A boss who has come meanwhile is sent away: he would hold the round.</summary>
        IEnumerator To(int round) { _m.SkipTo(round); for (var end = Time.time + 40f; _m.Round != round && Time.time < end;) { if (ZmBosses.Here) ZmBosses.Here.Withdraw(); _m.Undead.ClearAll(); if (_m.Round < round) _m.Undead.Pending = 0; yield return null; } _t.Expect(_m.Round == round, "round " + round); yield return W(4f); if (ZmBosses.Here) ZmBosses.Here.Withdraw(); _m.Undead.ClearAll(); _m.Undead.Pending = 1; }

        // ---- what a gun is worth

        /// <summary>One trigger pull on a body, all pellets, and a head hit.</summary>
        float Body(WeaponDef g, int step) => (g.blastDamage > 0f ? g.blastDamage : g.DamageAt(4f) * Mathf.Max(1, g.pellets)) * _m.Numbers.Against(g) * _m.Numbers.shop.Forged(g, step) * (step == 0 ? 1f : g.forgeDamageMul * (step == 2 ? Tempering.Damage : 1f));
        /// <summary>Damage a second at eight metres, reloading included: to one of them, and to a crowd, where a bullet goes on through maxPierce others, of whom two are there on average.</summary>
        float Steady(WeaponDef g, bool crowd)
        {
            var reload = g.shellReload ? g.shellStartTime + g.magSize * g.shellLoopTime + g.shellEndTime : g.reloadEmptyTime; var through = 1f; if (crowd && g.pellets == 1) for (var i = 1; i <= Mathf.Min(2, g.maxPierce); i++) through += Mathf.Pow(0.9f, i);
            var one = (g.blastDamage > 0f ? g.blastDamage * (crowd ? 2.5f : 1f) : g.DamageAt(8f) * (g.pellets > 1 ? g.pellets * Mathf.Clamp01(0.42f / (8f * Mathf.Tan(g.pelletSpread * Mathf.Deg2Rad))) : 1f)) * _m.Numbers.Against(g); return one * through * g.magSize / (g.magSize * g.ShotInterval + reload);
        }

        void Table()
        {
            var guns = WeaponCatalog.Instance.weapons.Where(w => w.weaponClass != WeaponClass.Melee).ToArray(); int[] rounds = { 1, 3, 5, 8, 10, 12, 15, 18, 20, 22, 25, 28, 30, 35 };
            _t.Log("GUN\tgun\twall\tprice\tbody hit\tone/s\tcrowd/s\tto fill plain/1/2\t" + string.Join("\t", rounds.Select(r => "r" + r)) + "\t(body hits, plain/once/twice; with Hair Trigger half)"); var health = rounds.Select(_m.Numbers.Health).ToArray();
            foreach (var g in guns.OrderBy(g => Shop.Of(g.id)?.cost ?? 9000)) { var w = Shop.Of(g.id); _t.Log($"GUN\t{g.displayName}\t{w?.zone ?? (g.id == "p9" ? "start" : "crate")}\t{w?.cost ?? 0}\t{Body(g, 0):0}\t{Steady(g, false):0}\t{Steady(g, true):0}\t{Shop.Ammo(g, 0)}/{Shop.Ammo(g, 1)}/{Shop.Ammo(g, 2)}\t" + string.Join("\t", health.Select(h => $"{Mathf.CeilToInt(h / Body(g, 0))}/{Mathf.CeilToInt(h / Body(g, 1))}/{Mathf.CeilToInt(h / Body(g, 2))}"))); }
            if (Shop.walls.Length == 0) return; string[][] deeper = { new[] { "hall" }, new[] { "dining", "east_room" }, new[] { "rose", "lawn", "east_wing" }, new[] { "west_wing", "bunker" }, new[] { "upstairs", "situation" } }; var best = 0f; var dear = 0;
            foreach (var ring in deeper)
            {
                var here = Shop.walls.Where(w => ring.Contains(w.zone) && w.gun != "frag").Select(w => (w.gun, w.cost, worth: Steady(WeaponCatalog.Get(w.gun), false))).ToArray(); foreach (var h in here) _t.Expect(h.worth >= best, $"{h.gun} in {string.Join("/", ring)}: {h.worth:0} a second, better than anything on a wall before ({best:0})");
                best = here.Max(h => h.worth); _t.Expect(here.Max(h => h.cost) > dear, $"{string.Join("/", ring)} has something dearer than before"); dear = here.Max(h => h.cost);
            }
        }

        // ---- walls

        void Stand(Transform at, float back, float side = 0f) { var p = at.position + at.forward * back + at.right * side; if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var h, 6f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) p = h.point; _me.Teleport(p + Vector3.up * 0.02f, Quaternion.LookRotation(at.position - p).eulerAngles.y); }
        IEnumerator Eye(Vector3 at) { for (var i = 0; i < 3; i++) yield return null; var d = at - _me.EyePosition; _me.View.SetAim(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg); yield return null; }

        IEnumerator Walls()
        {
            while (_me.Weapons.Current != null) _me.RemoveCurrentWeapon(); _m.Forged.Clear(); _m.Tempered.Clear(); _me.GiveWeapon(WeaponCatalog.Get("p9")); _me.SetGrenades(LethalType.Frag, 1, TacticalType.None, 0); yield return W(0.6f); var walls = All<ZmWallBuy>().OrderBy(w => w.Cost).ToArray(); if (Shop.walls.Length > 0) _t.Expect(walls.Length == Shop.walls.Length, $"{walls.Length} of {Shop.walls.Length} wall guns stand");
            foreach (var w in walls)
            {
                var f = w.transform; var id = w.Gun ? w.Gun.id : "frag"; var want = Shop.Of(id); if (want != null) _t.Expect(w.Cost == want.cost, $"{id} costs {w.Cost}"); if (want?.look != "stand") { var behind = 0; foreach (var x in new[] { -0.45f, 0f, 0.45f }) if (Physics.Raycast(f.position + f.right * x + f.forward * 0.12f, -f.forward, 0.32f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) behind++; _t.Expect(behind == 3, $"{id}: wall behind all of it ({behind} of 3)"); }
                var free = !Physics.CheckBox(f.position + f.forward * 0.32f, new Vector3(0.45f, 0.18f, 0.12f), f.rotation, 1 << Layers.Default, QueryTriggerInteraction.Ignore); _t.Expect(free, $"{id}: nothing stands in front of it"); Stand(f, 1.35f); yield return Eye(f.position); yield return W(0.35f);
                _t.Expect(HudState.Prompt != null && HudState.Prompt.Contains($"{w.Cost} points"), $"{id}: \"{HudState.Prompt}\""); Stand(f, 2.3f, 0.5f); yield return Eye(f.position); yield return W(0.25f); _t.Shot("wall_" + id); if (!w.Gun) continue;
                Stand(f, 1.35f); yield return Eye(f.position); Money(w.Cost); w.Interact(_me); yield return W(1.2f); _t.Expect(_m.Points == 0 && _me.CurrentWeapon.id == id, $"{id} bought"); _me.Weapons.Current.Reserve = 1; Money(w.AmmoPrice); w.Interact(_me); _t.Expect(_m.Points == 0 && !_me.NeedsAmmo(id), $"{id} filled up for {w.AmmoPrice}"); if (want?.look is "cage" or "stand") { Stand(f, 2.3f, 0.5f); yield return Eye(f.position); yield return W(0.4f); _t.Shot("wall_" + id + "_bought"); }
            }
            var locker = All<ZmAmmoLocker>().FirstOrDefault(); if (!locker) { _t.Expect(Shop.locker == "", "the cabinet stands"); yield break; }
            var arc = WeaponCatalog.Get("arc"); _m.GivePlain(arc); yield return W(0.6f); _me.Weapons.Current.Reserve = 0; Stand(locker.transform, 1.3f); yield return Eye(locker.transform.position + Vector3.up); yield return W(0.4f); var cost = locker.PriceFor(arc); _t.Expect(HudState.Prompt != null && HudState.Prompt.Contains($"{cost} points"), $"cabinet: \"{HudState.Prompt}\""); Stand(locker.transform, 2.6f, 0.6f); yield return Eye(locker.transform.position + Vector3.up); yield return W(0.3f); _t.Shot("locker");
            Money(cost - 1); locker.Interact(_me); _t.Expect(_me.Weapons.Current.Reserve == 0, "cabinet: not without the money"); Money(cost); locker.Interact(_me); _t.Expect(_m.Points == 0 && !_me.NeedsAmmo("arc"), "cabinet fills a gun that no wall sells"); Money(5000); locker.Interact(_me); _t.Expect(_m.Points == 5000, "cabinet takes nothing for a full one");
        }

        // ---- crate

        void Crate()
        {
            var c = _m.Crates; var learns = Shop.crateLearns; float strong = 0f;
            foreach (var (name, round) in new[] { ("round 1", 1), ("round 10", 10), ("round 20", 20) })
            {
                _m.SkipTo(round + 1); var tiers = new int[4]; var got = new Dictionary<string, int>(); var row = 0; var worst = 0; const int n = 6000; for (var i = 0; i < n; i++) { var w = c.Roll(); var k = ZmRules.CrateTier(w.id); tiers[k]++; got[w.id] = got.TryGetValue(w.id, out var x) ? x + 1 : 1; row = k < 2 ? row + 1 : 0; worst = Mathf.Max(worst, row); c.Given(w); }
                _t.Log($"CRATE\t{name}, whole house open\tluck {c.Luck:0.00}\tduds {(tiers[0] + tiers[1]) * 100f / n:0} %\tstrong {tiers[2] * 100f / n:0} %\twonder {tiers[3] * 100f / n:0} %\tmost duds in a row {worst}\t" + string.Join(" ", got.OrderByDescending(g => g.Value).Select(g => $"{g.Key} {g.Value * 100f / n:0.0}"))); var now = (tiers[2] + tiers[3]) / (float)n;
                if (learns) { _t.Expect(worst <= ZmRules.MostDuds, $"{name}: never three duds in a row"); _t.Expect(now > strong, $"{name}: better than before ({now:0.00})"); strong = now; }
            }
        }

        // ---- the Forge

        IEnumerator Forge()
        {
            var f = All<ZmForge>().First(); yield return To(12); _m.GivePlain(WeaponCatalog.Get("ak")); yield return W(0.8f); Stand(f.transform, 2.1f); yield return Eye(f.transform.position + Vector3.up * 1.3f); yield return W(0.3f); _t.Expect(f.Price == 5000, $"first forging 5000: \"{HudState.Prompt}\"");
            Money(5000); f.Interact(_me); yield return _t.Until(() => f.Ready, 12, "forged once"); f.Interact(_me); yield return W(0.9f); _t.Expect(_me.CurrentUpgraded && _m.StepOf("ak") == 1, "the gun is forged once"); if (Shop.forgeAgainFrom == 0) { _t.Expect(f.Price == 0, "and no more on this map"); yield break; }
            _t.Expect(f.Price == 0 && f.Prompt(_me).Contains("round 15"), $"not before round 15: \"{f.Prompt(_me)}\""); Money(30000); f.Interact(_me); _t.Expect(_m.Points == 30000 && _me.HasWeapon("ak"), "it takes neither gun nor money"); yield return To(15);
            Money(14999); f.Interact(_me); _t.Expect(_me.HasWeapon("ak"), "not for 14,999"); Money(15000); f.Interact(_me); _t.Expect(_m.Points == 0 && !_me.HasWeapon("ak"), "15,000, and the gun is in the fire"); yield return W(3.4f); _t.Shot("forge_again"); for (var i = 0; i < 4; i++) { yield return W(0.5f); _t.Shot("forge_draw_" + i); } yield return _t.Until(() => f.Ready, 12, "forged twice"); yield return W(0.3f); _t.Shot("forge_ready"); f.Interact(_me); yield return W(0.9f);
            var g = _me.CurrentWeapon; _t.Expect(_m.StepOf("ak") == 2 && g.temper != Temper.None && g.temper == _m.Tempered["ak"] && g.forgeName == "Gremlin Overtime", $"{g.forgeName} with {g.temper}"); _t.Expect(Mathf.Approximately(g.forgeDamageMul, WeaponCatalog.Get("ak").forgeDamageMul * 2f), "twice the damage again"); yield return W(0.4f); _t.Shot("forge_in_hand"); var seen = new HashSet<Temper> { g.temper };
            for (var i = 0; i < 12 && seen.Count < 4; i++) { var had = _me.CurrentWeapon.temper; _t.Expect(f.Price == 2500, "another effect for 2500"); Money(2500); f.Interact(_me); yield return _t.Until(() => f.Ready, 6, "drawn"); f.Interact(_me); yield return W(0.8f); var now = _me.CurrentWeapon.temper; _t.Expect(now != had && _m.Points == 0 && _me.CurrentUpgraded, $"{had} became {now}"); seen.Add(now); } _t.Expect(seen.Count == 4, "all four come up");
            _me.Weapons.Current.Reserve = 0; var wall = All<ZmWallBuy>().First(w => w.Gun && w.Gun.id == "ak"); _t.Expect(wall.AmmoPrice == Shop.temperedAmmo, $"its ammunition {wall.AmmoPrice}: \"{wall.Prompt(_me)}\""); Money(wall.AmmoPrice); wall.Interact(_me); _t.Expect(!_me.NeedsAmmo("ak") && _me.CurrentWeapon.temper != Temper.None, "filled up, still what it was");
            _m.GivePlain(WeaponCatalog.Get("spx")); _t.Expect(_m.StepOf("spx") == 0, "a new gun is plain");
        }

        void Take(string id, Temper t) { while (_me.Weapons.Current != null) _me.RemoveCurrentWeapon(); var g = WeaponCatalog.Get(id); if (t == Temper.None) _me.GiveWeapon(g, true); else { _m.Forged.Add(id); _m.Tempered[id] = t; _me.GiveWeapon(Tempering.Forge(g, t), true); } }

        IEnumerator Look()
        {
            _me.Teleport(new Vector3(4.5f, 0.02f, 7f), 235f); foreach (var id in ScenarioRunner.Arg("-hsGuns", "ak,spx,lmg,r357").Split(',')) foreach (var t in new[] { Temper.None, Temper.Fire, Temper.Lightning, Temper.Frost, Temper.Burst }) { Take(id, t); yield return W(1.1f); _t.Shot($"look_{id}_{(int)t}{(t == Temper.None ? "Once" : t.ToString())}"); }
        }

        // ---- effects

        static readonly Vector3 Hall = new(19f, 0f, 1f);
        /// <summary>A crowd in front of the player, who stands in the south of the ball room and looks north.</summary>
        IEnumerator Crowded(int n, float health, float from, UndeadGait gait, float wide = 5f)
        {
            _m.Undead.ClearAll(); yield return null; _m.Undead.Pending = 1; NoLuck(); var r = new System.Random(3); for (var i = 0; i < n; i++) { var z = _m.Undead.Spawn(UndeadKind.Walker, health, gait); if (!z) continue; var p = _me.transform.position + new Vector3((float)(r.NextDouble() - 0.5) * wide, 0f, from + (float)r.NextDouble() * 3.5f); z.HuntFrom(UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 2f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : p); }
        }

        /// <summary>Nothing may drop: a Deathblow would do the work of the effect.</summary>
        void NoLuck() => typeof(ZmPowerUps).GetField("_dropsThisRound", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(_m.PowerUps, 99);

        IEnumerator Effects()
        {
            yield return To(20); var health = _m.Numbers.Health(20) * 2.5f; var pay = _m.Points;
            foreach (var t in new[] { Temper.None, Temper.Fire, Temper.Lightning, Temper.Frost, Temper.Burst })
            {
                _me.Teleport(new Vector3(Hall.x, 0.02f, -4.5f), 0f); Take("ak", t); yield return W(0.8f); yield return Crowded(10, health, 6f, UndeadGait.Jog); yield return null; var all = _m.Undead.Alive.ToArray(); var before = _m.Tempers.Struck.ToArray(); pay = _m.Points; var start = Time.time; var next = 0f; var shots = 0; var shot = 0; float[] when = { 0.5f, 1.1f, 1.8f, 2.8f }; var gun = _me.CurrentWeapon; _me.Invulnerable = true;
                // Two bullets a second at the chest of whoever is nearest: all the rest is the effect.
                while (Time.time - start < 6f)
                {
                    var z = _m.Undead.Alive.Where(a => a.IsAlive).OrderBy(a => (a.transform.position - _me.transform.position).sqrMagnitude).FirstOrDefault(); if (z) { var d = z.BodyCenter - Vector3.up * 0.1f - _me.EyePosition; _me.View.SetAim(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg); }
                    if (z && Time.time >= next) { next = Time.time + 0.25f; shots++; Physics.SyncTransforms(); var d = (z.BodyCenter - Vector3.up * 0.1f - _me.EyePosition).normalized; var s = new Shot { Shooter = _me, Weapon = gun, Origin = _me.EyePosition, Direction = d, VisualOrigin = _me.GunView.MuzzleWorld(), DamageMul = gun.forgeDamageMul, ShotId = Ballistics.NextShotId(), ShowTracer = true, Flags = ShotFlags.Upgraded }; Ballistics.Fire(s); }
                    if (shot < when.Length && Time.time - start >= when[shot]) _t.Shot($"effect_{(int)t}{t}_{shot++}"); yield return null;
                }
                var left = all.Where(z => z.IsAlive).ToArray(); var hurt = left.Sum(z => z.MaxHealth - z.Health) + (all.Length - left.Length) * health; var near = left.Length == 0 ? 0f : left.Average(z => (z.transform.position - _me.transform.position).magnitude); _t.Log($"EFFECT\t{t}\tbullets {shots}\tdead {all.Length - left.Length} of {all.Length}\tdamage {hurt:0}\tstrikes {_m.Tempers.Struck[(int)t] - before[(int)t]}\tpoints {_m.Points - pay}\tthose left {near:0.0} m away");
                if (t != Temper.None) _t.Expect(_m.Tempers.Struck[(int)t] > before[(int)t], $"{t} strikes"); _m.Undead.ClearAll(); yield return W(1.2f);
            }
        }

        /// <summary>For the eye: a slow crowd, and pictures at the moment an effect strikes and a little later.</summary>
        IEnumerator Show()
        {
            yield return To(20); foreach (var t in new[] { Temper.Fire, Temper.Lightning, Temper.Frost, Temper.Burst })
            {
                _me.Teleport(new Vector3(Hall.x, 0.02f, -5.5f), 0f); Take("ak", t); yield return W(0.8f); yield return Crowded(9, t is Temper.Fire or Temper.Lightning ? 9000f : 1500f, 5f, UndeadGait.Shamble, 4f); yield return null; var gun = _me.CurrentWeapon; var n = 0; var next = 0f; var due = new List<float>(); var seen = _m.Tempers.Struck[(int)t]; var end = Time.time + 6f; _me.View.SetAim(0f, -4f);
                while (Time.time < end && n < 8)
                {
                    var z = _m.Undead.Alive.Where(a => a.IsAlive).OrderBy(a => Mathf.Abs(a.transform.position.x - _me.transform.position.x)).FirstOrDefault(); if (z && Time.time >= next) { next = Time.time + 0.45f; Physics.SyncTransforms(); var d = (z.BodyCenter + Vector3.up * 0.1f - _me.EyePosition).normalized; Ballistics.Fire(new Shot { Shooter = _me, Weapon = gun, Origin = _me.EyePosition, Direction = d, VisualOrigin = _me.GunView.MuzzleWorld(), DamageMul = gun.forgeDamageMul, ShotId = Ballistics.NextShotId(), ShowTracer = true, Flags = ShotFlags.Upgraded }); }
                    if (_m.Tempers.Struck[(int)t] != seen) { seen = _m.Tempers.Struck[(int)t]; due.Add(Time.time + 0.04f); due.Add(Time.time + 0.22f); } if (due.Count > 0 && Time.time >= due[0]) { due.RemoveAt(0); _t.Shot($"show_{(int)t}{t}_{n++}"); } yield return null;
                }
                _m.Undead.ClearAll(); yield return W(1.2f);
            }
        }

        /// <summary>24 of them and an effect that strikes as fast as it can: what the pictures cost against the same without.</summary>
        IEnumerator Cost()
        {
            yield return To(20); var clock = new System.Diagnostics.Stopwatch(); var paper = new RenderTexture(1728, 1117, 24, RenderTextureFormat.DefaultHDR); var pixel = new Texture2D(1, 1, TextureFormat.RGBAHalf, false); var draw = new System.Diagnostics.Stopwatch(); var cam = _me.View.World;
            void Picture() { var was = cam.targetTexture; cam.targetTexture = paper; draw.Start(); cam.Render(); var on = RenderTexture.active; RenderTexture.active = paper; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = on; draw.Stop(); cam.targetTexture = was; }
            foreach (var t in new[] { Temper.None, Temper.Fire, Temper.Lightning, Temper.Frost, Temper.Burst })
            {
                _me.Teleport(new Vector3(Hall.x, 0.02f, -6f), 0f); Take("ak", t); yield return Crowded(24, 1e6f, 5f, UndeadGait.Shamble, 8f); yield return W(1f); var frames = 0; clock.Restart(); draw.Reset(); var gun = _me.CurrentWeapon; var k = 0; var next = 0f; var worst = 0f; var last = Time.realtimeSinceStartup;
                while (clock.Elapsed.TotalSeconds < 5) { if (Time.time >= next && _m.Undead.Alive.Count > 0) { next = Time.time + 0.09f; var z = _m.Undead.Alive[k++ % _m.Undead.Alive.Count]; var kill = t is Temper.Burst or Temper.Frost && k % 3 == 0; z.ApplyDamage(new DamageInfo { Amount = kill ? 1e7f : 1f, Type = DamageType.Bullet, Zone = HitZone.Chest, Point = z.BodyCenter, Direction = Vector3.forward, Normal = Vector3.back, Attacker = _me, Weapon = gun, ShotId = Ballistics.NextShotId() }); if (kill) { var n = _m.Undead.Spawn(UndeadKind.Walker, 1e6f, UndeadGait.Shamble); if (n) n.HuntFrom(_me.transform.position + new Vector3((k % 7 - 3) * 1.1f, 0f, 6f)); } } Picture(); yield return null; frames++; worst = Mathf.Max(worst, Time.realtimeSinceStartup - last); last = Time.realtimeSinceStartup; }
                _t.Log($"COST\t{t}\t{draw.Elapsed.TotalMilliseconds / frames:0.0} ms to draw a picture and wait for the graphics chip\t{5000f / frames:0.0} ms a frame\tworst {worst * 1000f:0} ms\talive {_m.Undead.Alive.Count}\tburning {_m.Tempers.Burning}"); _m.Undead.ClearAll(); yield return W(1.5f);
            }
        }
    }
}
