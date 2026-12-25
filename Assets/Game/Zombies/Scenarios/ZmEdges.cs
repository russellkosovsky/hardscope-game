using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>The rare moments a review found: a burning zombie pulled out of the world, falling through the floor, a knock-down in mid-swallow, a crate landing on the player, starting again and leaving in the middle of a night. Real player, real map.</summary>
    public class ZmEdges : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        static ZombiesMode Mode => ZombiesMode.Current;
        static bool Playing => Mode && Mode.Phase == MatchPhase.Playing && Mode.Hero;

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => Playing, 10, "mode running"); var m = Mode; var hero = m.Hero; var player = m.Player; hero.Invulnerable = true; GameSettings.Data.zmBestRound = 0; GameSettings.Data.zmRecords.Clear(); int Best() => GameSettings.Data.Record(ZmKit.Map).round; m.Undead.ClearAll(); m.Undead.Pending = 0;

            // A fire keeps hurting a zombie that was pulled out of the world.
            yield return t.Until(() => m.Round >= 1 && m.Undead.Alive.Count > 0, 20, "the first of them are here"); var z = m.Undead.Alive[0]; var pending = m.Undead.Pending; m.Undead.Requeue(z); z.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.Fire, Zone = HitZone.Chest, Attacker = hero }); t.Expect(z.IsAlive && m.Undead.Pending == pending + 1, "a pulled-back zombie cannot die in the pool");
            m.Undead.ClearAll(); m.Undead.Pending = 0; yield return new WaitForSeconds(9.5f); for (var i = 0; i < 12; i++) m.Undead.Spawn(UndeadKind.Walker, 500, UndeadGait.Walk); t.Expect(m.Undead.Alive.Count > 6 && m.Undead.Alive.Distinct().Count() == m.Undead.Alive.Count, $"{m.Undead.Alive.Count} spawned, all different bodies"); t.Expect(m.Undead.Alive.All(x => !x.Invulnerable), "and all of them can be hurt");
            m.Undead.ClearAll(); m.Undead.Pending = 0;

            yield return Wave(t, m, hero);

            // Falling out of the world is the map's fault, not the player's.
            ZmPerks.TryFind(ZmPerks.SecondWind, out var wind); m.Perks.Grant(wind); hero.Invulnerable = false; yield return new WaitForSeconds(0.5f); var home = m.HeroGround; player.Teleport(new Vector3(home.x, MapInfo.Current.killY - 4f, home.z), 0); yield return new WaitForSeconds(0.5f);
            t.Expect(hero.IsAlive && Vector3.Distance(hero.transform.position, home) < 2.5f && m.Perks.Has(ZmPerks.SecondWind) && HudState.DownedLeft <= 0f, $"put back on the floor, Second Wind unspent (at {hero.transform.position}, home {home})");

            // Knocked down while the tonic is still going down.
            m.TurnPowerOn(); var machine = Object.FindObjectsByType<ZmPerkMachine>(FindObjectsInactive.Exclude).First(p => p.Perk.Id == ZmPerks.Quickhands); m.Refund(20000); machine.Interact(hero); yield return new WaitForSeconds(0.3f); hero.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee }); yield return new WaitForSeconds(2f);
            t.Expect(hero.IsAlive && HudState.DownedLeft > 0f && !m.Perks.Has(ZmPerks.Quickhands), "down, and the new tonic waits"); yield return new WaitForSeconds(5.5f); t.Expect(m.Perks.Has(ZmPerks.Quickhands) && !m.Perks.Has(ZmPerks.SecondWind), "back up: the tonic just paid for works, the old perk is gone"); t.Expect(player.Modifiers.Reload == 2f, "and does what it says");

            // A Crate Sale puts a crate on the very spot the player stands on.
            hero.Invulnerable = true; var spot = m.Crates.Spots.First(s => s != m.Crates.Active); player.Teleport(spot.transform.position + Vector3.up * 0.15f, 0); yield return new WaitForSeconds(0.3f); m.PowerUps.Collect(ZmPowerUp.CrateSale, hero.transform.position); yield return new WaitForSeconds(0.3f);
            var inside = Physics.CheckCapsule(hero.transform.position + Vector3.up * 0.4f, hero.transform.position + Vector3.up * 1.4f, 0.2f, 1 << Layers.Default, QueryTriggerInteraction.Ignore); t.Expect(!inside, "the crate does not close around the player"); player.Teleport(spot.transform.position + spot.transform.forward * 2f + Vector3.up * 0.1f, 180); yield return new WaitForSeconds(0.4f);
            t.Expect(Physics.CheckBox(spot.transform.position + Vector3.up * 0.4f, new Vector3(0.3f, 0.1f, 0.2f), spot.transform.rotation, 1 << Layers.Default, QueryTriggerInteraction.Ignore), "and is solid again once they step off");

            // Standing on the furniture is not safe: a table so wide that nobody at its edge could touch the middle, in the open and with a storey above it.
            foreach (var (floor, where) in new[] { (m.HeroGround, "a table"), (UnderAStorey(), "a table with a storey above it") })
            {
                var table = new GameObject("Table") { layer = Layers.Default }; table.transform.position = floor; var top = table.AddComponent<BoxCollider>(); top.center = new Vector3(0, 0.45f, 0); top.size = new Vector3(2.6f, 0.9f, 2.6f);
                var hole = table.AddComponent<NavMeshObstacle>(); hole.shape = NavMeshObstacleShape.Box; hole.center = top.center; hole.size = top.size; hole.carving = true; m.Undead.ClearAll(); m.Undead.Pending = 0; Physics.SyncTransforms(); player.Teleport(floor + Vector3.up * 0.95f, 0); yield return new WaitForSeconds(1f);
                for (var i = 0; i < 6; i++) if (NavMesh.SamplePosition(floor + Quaternion.Euler(0, i * 60f, 0) * Vector3.forward * 3.2f, out var at, 0.6f, NavMesh.AllAreas) && m.Undead.Spawn(UndeadKind.Walker, 1e5f, UndeadGait.Jog) is { } w) w.HuntFrom(at.position);
                hero.Invulnerable = false; var hurt = false; void Hit(Actor a, DamageInfo d) { if (d.Type == DamageType.Melee) hurt = true; } hero.Damaged += Hit; yield return t.Until(() => hurt, 15, $"nobody is safe on {where} (they come to {m.HeroGround} for {hero.transform.position}, perch {m.HeroPerch:0.0} m)"); hero.Damaged -= Hit; hero.Invulnerable = true; ZmKit.Watch(t, where.Replace(' ', '_'), hero.transform.position, 5f, 1.6f);
                Object.Destroy(table); m.Undead.ClearAll(); m.Undead.Pending = 0; player.Teleport(floor + Vector3.up * 0.05f, 0); yield return new WaitForSeconds(0.5f);
            }

            // Through the hole in the floor after the player.
            foreach (var g in m.Gates.ToList()) g.Open(hero.transform.position); yield return ComesOut(t, m); var below = MapMarker.Find(MarkerType.ZmDoor).First(k => k.param == "drop").transform.position; var ledge = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(x => x.name == "Drop").OrderBy(x => (x.position - below).sqrMagnitude).FirstOrDefault(); t.Expect(ledge, "the map has a drop"); if (ledge)
            {
                var up = ledge.position; var foot = new Vector3(below.x + 3.4f, 0.1f, below.z);
                if (ZmKit.Map != ZmKit.Blackridge && ledge.TryGetComponent<Unity.AI.Navigation.NavMeshLink>(out var jump)) { foot = ledge.TransformPoint(jump.endPoint); var on = Vector3.ProjectOnPlane(foot - up, Vector3.up).normalized; if (NavMesh.SamplePosition(foot + on * 3f, out var free, 2f, NavMesh.AllAreas)) foot = free.position + Vector3.up * 0.1f; }
                player.Teleport(foot, 270); yield return new WaitForSeconds(0.6f); var j = m.Undead.Spawn(UndeadKind.Walker, 1e5f, UndeadGait.Jog); j.HuntFrom(up); var fell = false; var end = Time.time + 12f; var high = 0f;
                while (Time.time < end && !(fell && j.State == ZombieActor.Mind.Hunting)) { if (j.State == ZombieActor.Mind.Dropping) { if (!fell) { fell = true; high = j.transform.position.y; } else if (high - j.transform.position.y > 1.2f && high < 90f) { high = 99f; ZmKit.Watch(t, "drop", j.transform.position, 5f, 0.6f); } } yield return null; }
                t.Expect(fell && j.transform.position.y < up.y - 2f, $"it jumps down after the player (from {up.y:0.0} to {j.transform.position.y:0.0})"); m.Undead.ClearAll(); m.Undead.Pending = 0;
            }

            // Start again while the trap runs.
            // Skipped in the lead-in, a round would still bring its whole horde: wait until the first of them are here.
            yield return t.Until(() => m.Undead.Alive.Count > 0, 45, "the next round runs"); var reached = m.Round; m.SkipTo(reached + 2); yield return t.Until(() => m.Round == reached + 2 && Best() >= reached, 30, $"round {reached} was kept as a record without dying"); var trap = Object.FindAnyObjectByType<ZmTrap>(); m.Refund(1000); trap.Interact(hero); yield return new WaitForSeconds(1.2f); var bolt = trap.Lightning; var struck = bolt ? bolt.transform.position : Vector3.zero; t.Expect(trap.Running && bolt && bolt.activeInHierarchy, "the trap is running");
            GameSession.Restart(); yield return t.Until(() => Playing && Mode != m, 40, "started again"); yield return new WaitForSeconds(0.5f); t.Expect(!bolt || !bolt.activeInHierarchy || (bolt.transform.position - struck).sqrMagnitude > 1f, $"the old lightning is gone{(bolt && bolt.activeInHierarchy ? $" (its effect serves the new night {Vector3.Distance(bolt.transform.position, struck):0.0} m away)" : "")}");
            t.Expect(Mode.Points == ZmRules.StartPoints && !Mode.PowerOn && Mode.Perks.Count == 0 && HudState.Perks.Count == 0 && HudState.PowerUps.Count == 0 && Mode.Hero.Health == 150f && Mode.Player.HasWeapon("p9") && !Mode.Player.HasWeapon("carbine"), "a fresh night"); yield return t.Until(() => Mode.Round == 1 && Mode.Undead.Alive.Count > 0, 15, "and the dead come again"); t.Shot("again");

            // Leave for the menu.
            GameSession.ToMenu(); yield return t.Until(() => !Mode, 40, "left for the menu"); yield return new WaitForSeconds(1f); t.Expect(!HudState.Zombies && HudState.Round == 0 && Match.Current == null, "nothing of the night is left on the HUD"); t.Expect(Best() >= reached, "the record is still there");
        }

        /// <summary>The Nuke's wave takes everybody, whatever they are just doing, each when it gets there and nobody before. A Brute loses half his health and lives.</summary>
        static IEnumerator Wave(ScenarioRunner t, ZombiesMode m, Actor hero)
        {
            // How each lamp burns by itself, two seconds long: candles are never still.
            var lamps = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type != LightType.Directional && l.enabled && !l.GetComponentInParent<Actor>() && l.transform.root.name != "Vfx" && l.GetComponentsInParent<MonoBehaviour>().All(x => x.GetType().Name is not ("LampFlicker" or "ZmMachine"))).ToArray(); var low = lamps.Select(l => l.intensity).ToArray(); var high = (float[])low.Clone();
            for (var end = Time.time + 2f; Time.time < end;) { for (var i = 0; i < lamps.Length; i++) if (lamps[i]) { low[i] = Mathf.Min(low[i], lamps[i].intensity); high[i] = Mathf.Max(high[i], lamps[i].intensity); } yield return null; }
            m.Undead.ClearAll(); m.Undead.Pending = 0; var all = new System.Collections.Generic.List<ZombieActor>(); var from = hero.transform.position;
            for (var i = 0; i < 9; i++) if (m.Undead.Spawn(UndeadKind.Walker, 5000, UndeadGait.Walk) is { } w) { all.Add(w); if (i < 4 && NavMesh.SamplePosition(from + Quaternion.Euler(0, i * 90f + 20f, 0) * Vector3.forward * (3f + i * 3f), out var at, 3f, NavMesh.AllAreas)) w.HuntFrom(at.position); if (i % 3 == 2) yield return new WaitForSeconds(0.7f); }
            foreach (var kind in new[] { UndeadKind.Hound, UndeadKind.Brute }) if (m.Undead.Spawn(kind, 5000, UndeadGait.Walk) is { } b) { all.Add(b); if (NavMesh.SamplePosition(from + Vector3.forward * (kind == UndeadKind.Brute ? -7f : 6f), out var at, 4f, NavMesh.AllAreas)) b.HuntFrom(at.position); }
            yield return new WaitForSeconds(0.4f); var doing = string.Join(", ", all.Select(z => $"{z.Kind} {z.State}")); var points = m.Points; var start = Time.time; var middle = from + Vector3.up * 1.1f; var hit = new System.Collections.Generic.Dictionary<Actor, float>(); float early = 0f, late = 0f;
            void Hurt(DamageEvent e)
            {
                if ((e.Info.Flags & ShotFlags.Ash) == 0 || hit.ContainsKey(e.Victim)) return; var d = Vector3.Distance(e.Info.Point, middle); hit[e.Victim] = Time.time - start; early = Mathf.Max(early, d - SmallBomb.Radius(Time.time - start)); late = Mathf.Max(late, SmallBomb.Radius(Time.time - start - Time.deltaTime) - d);
            }
            GameEvents.ActorDamaged += Hurt; m.PowerUps.Collect(ZmPowerUp.Nuke, from); yield return new WaitForSeconds(SmallBomb.Breath * 0.8f); t.Expect(hit.Count == 0 && all.All(z => z.IsAlive), "nobody falls before the flash"); yield return new WaitForSeconds(2.6f); GameEvents.ActorDamaged -= Hurt;
            t.Expect(all.All(hit.ContainsKey), $"the wave finds everybody: {hit.Count} of {all.Count} ({doing})"); t.Expect(early < 0.01f && late < 1.5f, $"each when it gets there (at most {early:0.00} m too early, {late:0.00} m too late; the last after {(hit.Count > 0 ? hit.Values.Max() : 0f):0.00} s)");
            t.Expect(all.All(z => z.IsAlive == (z.Kind == UndeadKind.Brute)) && all.Where(z => z.Kind == UndeadKind.Brute).All(z => Mathf.Abs(z.Health - 2500f) < 1f), "only the Brute is left, with half his health"); t.Expect(m.Points == points + ZmRules.NukePoints, $"and it pays once ({m.Points - points})"); yield return new WaitForSeconds(1f); var dim = Enumerable.Range(0, lamps.Length).Where(i => lamps[i] && (lamps[i].intensity < low[i] * 0.85f || lamps[i].intensity > high[i] * 1.15f + 0.05f)).ToArray(); t.Expect(lamps.Length > 0 && dim.Length == 0, $"{lamps.Length} lamps burn as before ({string.Join(", ", dim.Take(4).Select(i => $"{lamps[i].transform.parent?.name}/{lamps[i].name} at {lamps[i].transform.position:0.0} {low[i]:0.0} to {high[i]:0.0}, now {lamps[i].intensity:0.0}"))})"); m.Undead.ClearAll(); m.Undead.Pending = 0;
        }

        /// <summary>The roomiest piece of floor that has another floor above it.</summary>
        static Vector3 UnderAStorey()
        {
            var best = Vector3.zero; var room = 1.7f;
            for (var y = -4f; y < 8f; y++) for (var x = -50f; x < 50f; x++) for (var z = -50f; z < 50f; z++)
                if (NavMesh.SamplePosition(new Vector3(x, y, z), out var at, 0.5f, NavMesh.AllAreas) && NavMesh.SamplePosition(at.position + Vector3.up * 4f, out _, 0.4f, NavMesh.AllAreas))
                    while (room < 3f && !Physics.CheckBox(at.position + Vector3.up * 1.3f, new Vector3(room, 1.1f, room), Quaternion.identity, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) { best = at.position; room += 0.1f; }
            return best;
        }

        /// <summary>One at every kind of ground: he starts under it, works on it for two seconds at least, and stands on it afterwards.</summary>
        static IEnumerator ComesOut(ScenarioRunner t, ZombiesMode m)
        {
            foreach (var ground in m.SpawnPoints.Where(p => p.At && !p.Hounds && p.Breach).GroupBy(p => p.Breach.Through))
            {
                m.Undead.ClearAll(); m.Undead.Pending = 0; var point = ground.First(); yield return new WaitForSeconds(0.2f); var z = m.Undead.Spawn(UndeadKind.Walker, 1e5f, UndeadGait.Walk); if (!z) { t.Fail("nobody came"); yield break; } z.Leave(); z.Begin(point, 1e5f, UndeadGait.Walk, 7); var start = Time.time; var under = false; float High() => z.Visual.Head.position.y - point.At.position.y;
                yield return null; yield return null; under = z.State == ZombieActor.Mind.Rising && High() < 0f; while (z.State == ZombieActor.Mind.Rising && Time.time < start + 6f) yield return null; var took = Time.time - start; yield return new WaitForSeconds(0.4f);
                t.Expect(under && took > 2f && took < 3.5f && High() > 1f, $"through {ground.Key}: starts under it ({under}), works its way out ({took:0.0} s), stands on it (head at {High():0.0} m)");
            }
            m.Undead.ClearAll();
        }
    }
}
