using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>Reel Z: the dead, the hounds, the machines and the power-ups of Blackridge, Z01 to Z58. First everything in the dark, then the power comes on (Z27, Z28, Z34 and Z35 are the same moment from four places), then the rest. How reels work: docs/REVIEW_REEL.md</summary>
    public class ReelZ : ReelStage
    {
        public override MatchConfig Config => On(Blackridge);
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance; ZombiesMode _m;
        static T[] All<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude).OrderBy(x => x.name, StringComparer.Ordinal).ThenBy(x => x.transform.position.x).ToArray();

        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; yield return Enter(Blackridge); _m = ZombiesMode.Current; Me.GiveWeapon(WeaponCatalog.Get("carbine")); var perks = All<ZmPerkMachine>(); var forge = All<ZmForge>()[0]; var trap = All<ZmTrap>()[0]; var breaker = All<ZmPowerSwitch>()[0]; var crate = _m.Crates.Active;
            // The same light in every shoot: no lightning, no flicker.
            foreach (var x in All<MonoBehaviour>()) if (x.GetType().Name == "BlackridgeStorm") x.enabled = false; foreach (var x in All<ZmMachine>()) x.flicker = 0;

            yield return Try("Z01", Ward());
            yield return Try("Z08", Window());
            foreach (var g in _m.Gates.ToList()) if (g.Key != ZmGate.Lock.Power) g.Open(Me.transform.position); yield return W(3);
            // Second Wind runs without it.
            for (var i = 0; i < perks.Length; i++) if (perks[i].Perk.Id != ZmPerks.SecondWind) yield return Machine(i == 0 ? "Z02" : "Z4" + (i - 1), $"{perks[i].Perk.Name} without power", perks[i].transform, 2.6f, 1.6f, 1.15f, "Would you find it in the dark? Would you want to?");
            yield return Machine("Z45", "The Forge without power", forge.transform, 3, 1.6f, 1.15f); yield return Machine("Z46", "The trap's switch without power", trap.transform, 1.3f, 0.2f, 0); yield return Machine("Z47", "The breaker, not thrown yet", breaker.transform, 1.9f, 1.6f, 1.15f, "Do you see that this is the thing to pull?");
            if (Power4.FirstOrDefault(T.Wants) is { } first) { yield return Try(first, Power(breaker)); if (!_m.PowerOn) _m.TurnPowerOn(); } else _m.TurnPowerOn(); yield return W(6);
            for (var i = 0; i < perks.Length; i++) yield return Machine("Z5" + i, $"{perks[i].Perk.Name} with power", perks[i].transform, 2.6f, 1.6f, 1.15f, "Does it look like a drink you would pay for?");
            yield return Machine("Z56", "The Forge with power", forge.transform, 3, 1.6f, 1.15f); yield return Machine("Z57", "The trap's switch with power", trap.transform, 1.3f, 0.2f, 0); yield return Machine("Z58", "The crate, waiting", crate.transform, 2.4f, 1.6f, 0.5f);

            Stage(0.2f, 0, -2, 120);
            yield return Try("Z03", Gait("Z03", "Walk: three bodies, from the side and coming at you", UndeadGait.Walk, 11, 3.6f, "Heavy and dead? Do the feet stay where they step?"));
            yield return Try("Z04", Gait("Z04", "Jog: the same", UndeadGait.Jog, 21, 2.4f, "Does it scare you more than the walk?"));
            yield return Try("Z06", Gait("Z06", "Crawl: legs gone, still coming", UndeadGait.Crawl, 31, 3.6f, "Do the arms really pull the body?"));
            yield return Try("Z11", Limb("Z11", "Loses an arm and keeps coming", HitZone.Arm, 41, 4, "Wound, stump and blood?")); yield return Try("Z12", Limb("Z12", "Loses the legs, falls, crawls on", HitZone.Leg, 51, 5, "Does the fall look real?")); yield return Try("Z13", Limb("Z13", "Loses the head", HitZone.Head, 61, 3.5f, "Satisfying?"));
            yield return Try("Z14", Death("Z14", "Dies walking: three rounds in the chest", UndeadGait.Walk, 71, "carbine", 3, 45, 5)); yield return Try("Z15", Death("Z15", "Dies close: a shotgun at three metres", UndeadGait.Walk, 81, "spx", 1, 400, 3)); yield return Try("Z16", Death("Z16", "Dies running: shot in the sprint", UndeadGait.Sprint, 91, "ak", 2, 70, 6.5f)); yield return Try("Z17", Blast());
            yield return Try("Z18", Burning());
            yield return Try("Z09", Struck());

            Stage(4.4f, 0, 7.6f, 0);
            yield return Try("Z05", Risen());
            yield return Try("Z07", Horde());
            yield return Try("Z10", Brute());
            yield return Try("Z19", Arrive());
            yield return Try("Z20", Gait("Z20", "Hounds running, from the side and coming at you", UndeadGait.Sprint, 24, 2.2f, "Does it run like a dog?", UndeadKind.Hound));
            yield return Try("Z21", Bite());
            yield return Try("Z22", HoundDies());
            yield return Try("Z30", Tokens());
            yield return Try("Z31", Nuke()); yield return Try("Z39", NukeInside());
            Stage(4.4f, 0, 7.6f, 0);
            yield return Try("Z29", Trap(trap));
            yield return Try("Z23", Drink("Z23", perks[0], 1.7f, 0.25f, "")); yield return Try("Z37", Drink("Z37", perks[0], 1.35f, 1.25f, ", from the side of the machine")); yield return Try("Z38", Drink("Z38", perks[4], 1.7f, 0.25f, ""));
            yield return Try("Z26", Forged(forge));
            yield return Try("Z24", Pull(crate)); yield return Try("Z25", Leaves(crate));
            yield return Try("Z33", LastStand());
            yield return Try("Z32", Round());
            // The same moment again, in a fresh night, through the eyes of the one who throws it.
            yield return Try("Z36", Thrower());
        }

        // ---- calling the dead
        void Seed(int s) { Random.InitState(s); typeof(UndeadDirector).GetField("_seed", Hidden).SetValue(_m.Undead, s); }
        /// <summary>Nobody left, alive or dead, and nothing lying about.</summary>
        void Clear() { _m.Undead.ClearAll(); _m.Undead.Pending = 0; foreach (var z in Object.FindObjectsByType<ZombieActor>(FindObjectsInactive.Exclude)) if (!z.IsAlive) z.ClearAt = 0; foreach (var x in _m.PowerUps.Live) x.Expire(); typeof(ZmPowerUps).GetField("_dropsThisRound", Hidden).SetValue(_m.PowerUps, 99); }
        void Money(int points) { if (_m.Points != points) _m.Refund(points - _m.Points); }
        /// <summary>One of the dead, on its feet here and coming for the player. The same seed is the same body.</summary>
        ZombieActor Dead(Vector3 at, UndeadGait gait, int seed, float health = 1e5f, UndeadKind kind = UndeadKind.Walker)
        {
            if (NavMesh.SamplePosition(at, out var floor, 2, NavMesh.AllAreas)) at = floor.position; Seed(seed); var z = _m.Undead.Spawn(kind, health, gait); if (!z) { T.Fail("nobody came"); return null; } z.HuntFrom(at); z.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Me.transform.position - at, Vector3.up)); return z;
        }
        /// <summary>The same through a window, out of the ground or with the lightning: as they really arrive.</summary>
        ZombieActor Arrives(ZmSpawnPoint p, UndeadGait gait, int seed, UndeadKind kind = UndeadKind.Walker) { Seed(seed); var z = _m.Undead.Spawn(kind, 1e5f, gait); if (!z) { T.Fail("nobody came"); return null; } z.Leave(); Seed(seed); z.Begin(p, 1e5f, gait, seed); return z; }
        static Vector3 Middle(IEnumerable<ZombieActor> l) { var s = Vector3.zero; var n = 0; foreach (var z in l) { s += z.transform.position; n++; } return s / Mathf.Max(1, n); }

        // ---- moving
        /// <summary>Three bodies on their way to the player: a camera walks beside them, cut, then backs away in front of them.</summary>
        IEnumerator Gait(string n, string title, UndeadGait gait, int seed, float half, string look, UndeadKind kind = UndeadKind.Walker)
        {
            if (!T.Wants(n)) yield break;
            var low = gait == UndeadGait.Crawl || kind == UndeadKind.Hound; var far = gait == UndeadGait.Sprint ? 1.4f : 1; Eye(G(3, 4, 1.2f), G(3, 0, 1), 46, false); Me.Teleport(G(half * (gait == UndeadGait.Sprint ? 6 : 3) + 8), 0); var film = T.Film(n, title, look: look); film.Hold = true;
            for (var part = 0; part < 2; part++)
            {
                Clear(); var l = new List<ZombieActor>(); for (var i = 0; i < 3; i++) if (Dead(G(i == 1 ? 1.1f : 0.2f, (i - 1) * 1.05f), gait, seed + i, 1e5f, kind) is { } z) { l.Add(z); if (gait == UndeadGait.Crawl) for (var k = 0; k < 2; k++) Wound(z, HitZone.Leg, 0.4f); }
                if (l.Count < 3) break; if (gait == UndeadGait.Crawl) yield return W(2.8f); else yield return W(0.45f); var mid = Middle(l); film.Hold = false;
                for (var end = Time.time + half; Time.time < end;) { mid = Vector3.Lerp(mid, Middle(l), Time.deltaTime * 9); if (part == 0) Cam.Aim(mid + Right * ((low ? 2.8f : 3.3f) * far) + Ahead * 0.5f + Vector3.up * (low ? 0.7f : 1.15f), mid + Vector3.up * (low ? 0.35f : 0.95f)); else Cam.Aim(mid + Ahead * ((low ? 2.7f : 3.1f) * far) + Vector3.up * (low ? 0.9f : 1.55f), mid + Vector3.up * (low ? 0.3f : 1.15f)); yield return null; }
                film.Hold = true;
            }
            film.Cut(); Clear();
        }

        /// <summary>Three at once out of the yard, each in its own way, up, a stumble, and they run. Cut: the same three in full sprint from the side.</summary>
        IEnumerator Risen()
        {
            Clear(); Me.Teleport(G(17), 0); var mid = G(4.2f); Eye(G(8.4f, 1.5f, 1.45f), mid + Vector3.up * 0.55f, 46, false); var spots = new[] { G(4.6f, 0.2f), G(3.4f, -1.5f), G(3f, 1.7f) }; var seeds = new[] { 14, 15, 16 }; var l = new List<ZombieActor>(); var points = new List<ZmSpawnPoint>(); foreach (var s in spots) { var t = new GameObject("Riser").transform; t.position = s; points.Add(new ZmSpawnPoint { Zone = "courtyard", At = t, Breach = ZmBreach.Create(s, _m.WorldRoot) }); } yield return W(0.5f);
            var film = T.Film("Z05", "Out of the ground and into a sprint: three bodies", look: "Do they work their way out? Do you want to run?"); yield return W(0.25f); for (var i = 0; i < 3; i++) { if (Arrives(points[i], UndeadGait.Sprint, seeds[i]) is { } z) l.Add(z); yield return W(0.22f); }
            for (var end = Time.time + 3.7f; Time.time < end;) { Cam.Aim(Cam.transform.position, Vector3.Lerp(Cam.transform.position + Cam.transform.forward * 4f, Middle(l) + Vector3.up * 0.7f, Time.deltaTime * 4f)); yield return null; }
            film.Hold = true; Clear(); l.Clear(); for (var i = 0; i < 3; i++) if (Dead(G(i == 1 ? 1.1f : 0.2f, (i - 1) * 1.05f), UndeadGait.Sprint, seeds[i]) is { } z) l.Add(z); yield return W(0.6f); mid = Middle(l); film.Hold = false;
            for (var end = Time.time + 2.2f; Time.time < end;) { mid = Vector3.Lerp(mid, Middle(l), Time.deltaTime * 9); Cam.Aim(mid + Right * 4.6f + Ahead * 0.5f + Vector3.up * 1.15f, mid + Vector3.up * 0.95f); yield return null; }
            film.Cut(); Clear(); foreach (var p in points) { if (p.Breach) Object.Destroy(p.Breach.gameObject); Object.Destroy(p.At.gameObject); }
        }

        IEnumerator Ward()
        {
            var at = Me.transform.position; NavMesh.SamplePosition(at, out var here, 2, NavMesh.AllAreas); var free = 0f; var yaw = 0; for (var a = 0; a < 360; a += 10) { NavMesh.Raycast(here.position, here.position + Quaternion.Euler(0, a, 0) * Vector3.forward * 25, out var end, NavMesh.AllAreas); if (end.distance > free) { free = end.distance; yaw = a; } }
            Stage(at.x, at.y, at.z, yaw); yield return Stand(Spot, G(6, 0, 1.2f)); var l = new List<ZombieActor>(); for (var i = 0; i < 3; i++) if (Dead(G(Mathf.Min(free, 11) - 0.7f - i * 0.7f, (i % 2 - 0.5f) * 1.1f), UndeadGait.Walk, 1 + i) is { } z) l.Add(z); yield return W(0.4f); var film = T.Film("Z01", "Walkers in the start ward, coming for you", 7, look: "Do they feel heavy and dead? How do the arms strike?");
            while (!film.Done) { Look(Vector3.Lerp(Me.EyePosition + Me.View.Forward * 3, l[^1].EyePosition + Vector3.down * 0.15f, 0.08f)); yield return null; } Clear();
        }

        IEnumerator Window()
        {
            var here = Me.transform.position; var b = _m.Barriers.Where(x => _m.Zones.IsOpen(x.Zone)).OrderBy(x => Vector3.Distance(x.transform.position, here)).First(); var w = b.transform; Me.Teleport(Ground(w.position + w.forward * 4.5f + w.right * -1.5f), 0); var z = Arrives(_m.SpawnPoints.First(p => p.Window == b), UndeadGait.Walk, 5); Eye(w.TransformPoint(1.5f, 0.75f, 2.5f), w.TransformPoint(-0.1f, 0.5f, 0), 52, false);
            yield return T.Until(() => z.State == ZombieActor.Mind.AtWindow, 30, "it reaches the window"); while (b.PlanksLeft > 3) b.Tear(z); yield return W(0.6f); var film = T.Film("Z08", "Tears the last boards off and climbs in", 0, Cam, look: "Does it touch what it climbs over? Is the tearing brutal enough?"); var end = Time.time + 9.5f; while (Time.time < end && !z.Inside) yield return null; yield return W(1.2f); film.Cut(); Clear(); b.NailAll();
        }

        IEnumerator Horde() { yield return Stand(Spot, G(12, 0, 1.2f)); Clear(); for (var i = 0; i < 24; i++) Dead(G(11 + i / 6 * 2.2f, (i % 6 - 2.5f) * 1.5f + i / 6 % 2 * 0.7f), i / 6 == 3 ? UndeadGait.Jog : UndeadGait.Walk, 100 + i); yield return W(0.4f); var film = T.Film("Z07", "A horde of 24 across the yard", 8, look: "Does it feel like a crowd, or like copies?"); yield return film; Clear(); }

        IEnumerator Brute()
        {
            var p = _m.SpawnPoints.Where(x => x.At && !x.Hounds).OrderBy(x => Vector3.Distance(x.Position, G(8))).First(); var to = Vector3.ProjectOnPlane(Spot - p.Position, Vector3.up).normalized; Me.Teleport(Ground(p.Position + to * 7), 0); var z = Arrives(p, UndeadGait.Walk, 7, UndeadKind.Brute); if (!z) yield break; var at = p.Position; Eye(at + to * 4.6f + Vector3.Cross(Vector3.up, to) * 1.6f + Vector3.up * 1.7f, at + Vector3.up * 1.2f, 42, false); var film = T.Film("Z10", "The Brute: out of the ground, walks, swings", 9, Cam, look: "Big enough, slow enough, worth running from?");
            while (!film.Done) { var c = z.transform.position; Cam.Aim(Vector3.Lerp(Cam.transform.position, c + to * 4.2f + Vector3.Cross(Vector3.up, to) * 2 + Vector3.up * 1.7f, Time.deltaTime * 2), c + Vector3.up * 1.25f); yield return null; } Clear();
        }

        // ---- hurting and dying
        void Wound(ZombieActor z, HitZone zone, float share, float force = 40) { var d = Vector3.ProjectOnPlane(z.transform.position - (Local.View ? Local.View.transform.position : Me.EyePosition), Vector3.up).normalized; var at = z.transform.position + (zone == HitZone.Arm ? Vector3.up * 1.2f + z.transform.right * 0.28f : zone == HitZone.Leg ? Vector3.up * 0.5f + z.transform.right * 0.1f : Vector3.up * 1.2f) - d * 0.12f; Services.Vfx.Blood(at, -d, d, zone, false, z.transform); z.ApplyDamage(new DamageInfo { Amount = z.MaxHealth * share, Type = DamageType.Bullet, Zone = zone, Point = at, Direction = d, Normal = -d, Attacker = Me, Weapon = null, Force = force }); }

        IEnumerator Limb(string n, string title, HitZone zone, int seed, float seconds, string look)
        {
            if (!T.Wants(n)) yield break;
            Clear(); Me.Teleport(G(12), 0); var z = Dead(G(3), UndeadGait.Walk, seed, zone == HitZone.Head ? 100 : 1e5f); if (!z) yield break; yield return W(0.5f); Vector3 Beside() { var c = z.transform.position; return new Vector3(c.x, Spot.y, c.z) + Ahead * 3 + Right * 1.3f + Vector3.up * 1.35f; }
            Eye(Beside(), z.transform.position + Vector3.up, 42, false); var film = T.Film(n, title, seconds, Cam, look: look); var t0 = Time.time; var done = 0; var up = 1.05f;
            while (!film.Done)
            {
                var hits = zone == HitZone.Arm ? 2 : zone == HitZone.Leg ? 3 : 1; if (done < hits && Time.time > t0 + 0.5f + done * 0.13f) { done++; if (zone == HitZone.Head) Bullet(Cam.transform.position, z.EyePosition, 400); else Wound(z, zone, done == 3 ? 0.4f : 0.2f); }
                up = Mathf.Lerp(up, z.Crawling || !z.IsAlive ? 0.45f : 1.05f, Time.deltaTime * 4); if (z.IsAlive) Cam.Aim(Vector3.Lerp(Cam.transform.position, Beside(), Time.deltaTime * 3), z.transform.position + Vector3.up * up); else Cam.Aim(Cam.transform.position, z.transform.position + Vector3.up * up); yield return null;
            }
            Clear(); yield return null;
        }

        IEnumerator Death(string n, string title, UndeadGait gait, int seed, string gun, int hits, float each, float start)
        {
            if (!T.Wants(n)) yield break;
            Clear(); Me.Teleport(G(gait == UndeadGait.Sprint ? 15 : 9), 0); var z = Dead(G(gait == UndeadGait.Sprint ? 2 : 4.4f), gait, seed, 100); if (!z) yield break; var near = G(gait == UndeadGait.Sprint ? 9.5f : 9, 0, 1.5f); Eye(near + Right * 1.7f, G(4.8f, 0, 0.9f), gait == UndeadGait.Sprint ? 46 : 40, false); yield return W(gait == UndeadGait.Sprint ? 0.35f : 0.6f); var film = T.Film(n, title, 3.6f, Cam, look: "Does the body answer to the shot? Does it lie well?"); yield return W(0.4f);
            for (var i = 0; i < hits && z.IsAlive; i++) { for (var k = 0; k < (gun == "spx" ? 8 : 1) && z.IsAlive; k++) Bullet(near, z.BodyCenter + new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(-0.05f, 0.25f), 0), gun == "spx" ? each / 8 : each, gun); yield return W(0.12f); } if (z.IsAlive) z.ApplyDamage(new DamageInfo { Amount = 1e4f, Type = DamageType.Bullet, Zone = HitZone.Chest, Point = z.BodyCenter, Direction = -Ahead, Normal = Ahead, Attacker = Me, Force = gun == "spx" ? 220 : 90 });
            var to = z.transform.position; while (!film.Done) { var h = z.Visual.Head ? z.Visual.Head.position : to; Cam.Aim(Cam.transform.position, Vector3.Lerp(Cam.transform.position + Cam.transform.forward * 3, Vector3.Lerp(h, to + Vector3.up * 0.4f, 0.5f), 0.9f)); yield return null; } Clear();
        }

        IEnumerator Blast()
        {
            if (!T.Wants("Z17")) yield break;
            Clear(); Me.Teleport(G(13), 0); for (var i = 0; i < 3; i++) Dead(G(4 + i * 0.6f, (i - 1) * 1.2f), UndeadGait.Walk, 131 + i, 100); Eye(G(10.5f, 1.2f, 1.6f), G(5, 0, 0.8f), 44, false); yield return W(0.6f); var film = T.Film("Z17", "Dies by a grenade: three at once", 4, Cam, look: "Are they thrown the right way, and far enough?"); yield return W(0.4f); Ballistics.Explode(G(6.1f, 0.2f, 0.1f), 5, 600, Me, WeaponCatalog.Get("frag")); yield return film; Clear();
        }

        IEnumerator Burning()
        {
            Clear(); Me.Teleport(G(13), 0); var l = Enumerable.Range(0, 2).Select(i => Dead(G(2.5f + i * 0.8f, i * 1.3f - 0.6f), UndeadGait.Walk, 141 + i, 100)).Where(z => z).ToList(); Eye(G(7, 1.3f, 1.5f), G(3, 0, 1), 52, false); yield return W(0.5f); var film = T.Film("Z18", "Burning: walks on in flames, then falls", 6.5f, Cam, look: "Fire on the body or beside it?"); var t0 = Time.time; var next = t0 + 0.2f;
            while (!film.Done) { if (Time.time >= next && Time.time < t0 + 5) { next = Time.time + 0.4f; foreach (var z in l) if (z.IsAlive) z.ApplyDamage(new DamageInfo { Amount = Time.time < t0 + 3.4f ? 2 : 1000, Type = DamageType.Fire, Zone = HitZone.Chest, Point = z.BodyCenter, Direction = -Ahead, Normal = Ahead, Attacker = Me }); } var c = Middle(l); Cam.Aim(Vector3.Lerp(Cam.transform.position, c + Ahead * 3.6f + Right * 1.2f + Vector3.up * 1.4f, Time.deltaTime * 2), c + Vector3.up * 0.85f); yield return null; } Clear();
        }

        /// <summary>Through the player's eyes: each blow is healed a little, so that it goes on.</summary>
        IEnumerator Struck() { Clear(); yield return Stand(G(9), G(3, 0, 1.4f)); Me.Invulnerable = false; var l = new[] { Dead(G(5.4f, 0.3f), UndeadGait.Jog, 151), Dead(G(3.6f, -0.7f), UndeadGait.Jog, 152) }; var film = T.Film("Z09", "Two of them reach you and strike", 6, hud: true, look: "Do you feel the blow, and where it came from?"); while (!film.Done) { if (Me.Health < Me.MaxHealth * 0.45f) Me.Heal(Me.MaxHealth * 0.4f); if (l[0]) Look(Vector3.Lerp(Me.EyePosition + Me.View.Forward, l[0].EyePosition + Vector3.down * 0.15f, 0.3f)); yield return null; } Me.Invulnerable = true; Me.Heal(1e4f); Clear(); }

        // ---- hounds
        IEnumerator Arrive() { Clear(); var p = _m.SpawnPoints.Where(x => x.Hounds).OrderBy(x => { var way = Vector3.ProjectOnPlane(Spot - x.Position, Vector3.up).normalized; return (Physics.SphereCast(x.Position + Vector3.up * 0.8f, 0.4f, way, out var h, 9, 1 << Layers.Default, QueryTriggerInteraction.Ignore) ? 9 - h.distance : 0) * 10 + Vector3.Distance(x.Position, Spot) * 0.1f; }).First(); var c = p.Position; var to = Vector3.ProjectOnPlane(Spot - c, Vector3.up).normalized; Me.Teleport(Ground(c + to * 9), 0); Eye(Ground(c + to * 6.5f) + Vector3.up * 1.6f, c + Vector3.up * 0.9f, 44, false); yield return W(1.5f); var film = T.Film("Z19", "Hounds arrive with the lightning", 5, Cam, look: "Do you jump? Do you see where it comes from?"); yield return W(0.2f); for (var i = 0; i < 3; i++) { Arrives(p, UndeadGait.Sprint, 160 + i, UndeadKind.Hound); yield return W(1.1f); } yield return film; Clear(); }
        IEnumerator Bite() { Clear(); yield return Stand(Spot, G(5, 0, 0.8f)); Me.Invulnerable = false; var dog = Dead(G(7, 0.5f), UndeadGait.Sprint, 171, 1e5f, UndeadKind.Hound); Dead(G(9, -1), UndeadGait.Sprint, 172, 1e5f, UndeadKind.Hound); var film = T.Film("Z21", "Hounds jump and bite", 5, hud: true, look: "Do the jaws reach you?"); while (!film.Done) { if (Me.Health < Me.MaxHealth * 0.5f) Me.Heal(Me.MaxHealth * 0.4f); Look(Vector3.Lerp(Me.EyePosition + Me.View.Forward * 2, dog.EyePosition, 0.15f)); yield return null; } Me.Invulnerable = true; Me.Heal(1e4f); Clear(); }
        IEnumerator HoundDies() { Clear(); Me.Teleport(G(18), 0); var a = Dead(G(3, 0), UndeadGait.Sprint, 181, 100, UndeadKind.Hound); Eye(G(8.5f, 2.6f, 1.1f), G(6, 0, 0.4f), 38, false); yield return W(0.3f); var film = T.Film("Z22", "A hound shot in its run", 3.5f, Cam, look: "Does its weight carry on?"); yield return W(0.35f); for (var i = 0; i < 3 && a.IsAlive; i++) { Bullet(G(12, 0, 1.5f), a.BodyCenter, 60, "ak"); yield return W(0.1f); } if (a.IsAlive) a.ApplyDamage(new DamageInfo { Amount = 1e4f, Type = DamageType.Bullet, Zone = HitZone.Chest, Point = a.BodyCenter, Direction = -Ahead, Attacker = Me, Force = 80 }); while (!film.Done) { Cam.Aim(Cam.transform.position, a.transform.position + Vector3.up * 0.35f); yield return null; } Clear(); }

        // ---- machines
        IEnumerator Machine(string n, string title, Transform m, float back, float eye, float at, string look = "Clear what it is, and worth a look?") { if (!T.Wants(n)) yield break; Clear(); Eye(m.position + m.forward * back + m.right * 0.5f + Vector3.up * eye, m.position + Vector3.up * at, 55); yield return W(1.2f); yield return T.Still(n, title, Cam, look: look); }

        static readonly string[] Power4 = { "Z27", "Z28", "Z34", "Z35" };
        /// <summary>One moment, four films: at the breaker, twice in the yard, and upstairs in the long hall.</summary>
        IEnumerator Power(ZmPowerSwitch b)
        {
            var m = b.transform; Eye(m.position + m.forward * 2.1f + m.right * 0.9f + Vector3.up * 1.6f, m.position + Vector3.up * 1.25f, 55); var others = new List<Camera>();
            Camera Other(Vector3 from, Vector3 at, float fov) { var c = new GameObject("Far").AddComponent<Camera>(); c.CopyFrom(Cam); c.targetTexture = null; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true; c.Aim(from, at, fov); others.Add(c); return c; }
            var yard = Other(new Vector3(-5.6f, 1.7f, 17.6f), new Vector3(1.8f, 3.3f, 11), 62); var front = Other(new Vector3(7.5f, 1.7f, 16.5f), new Vector3(-1.5f, 3.4f, 0), 60); var hall = Other(new Vector3(-14.9f, 5.65f, -1.9f), new Vector3(15, 5.3f, -2), 50); yield return W(1.5f);
            var films = new[] { T.Film("Z27", "The breaker is thrown", 7.5f, Cam, look: "Is it the best moment of the night?"), T.Film("Z28", "The lights come on, seen from the yard", 11, yard, look: "Does the house wake up?"), T.Film("Z34", "The lights come on, the front of the house", 11, front, look: "Does one window after the other light up?"), T.Film("Z35", "The lights come on in the long hall upstairs", 7.5f, hall, look: "Do you feel it running through the house?") };
            yield return W(0.7f); b.Interact(Me); foreach (var f in films) yield return f; yield return null; foreach (var c in others) Object.Destroy(c.gameObject);
        }
        IEnumerator Thrower()
        {
            yield return Enter(Blackridge); _m = ZombiesMode.Current; foreach (var x in All<MonoBehaviour>()) if (x.GetType().Name == "BlackridgeStorm") x.enabled = false; Me.GiveWeapon(WeaponCatalog.Get("carbine")); yield return W(2); var b = All<ZmPowerSwitch>()[0]; var m = b.transform;
            yield return Stand(Ground(m.position + m.forward * 1.45f + m.right * 0.1f), m.position + Vector3.up * 1.3f, 1.2f); var film = T.Film("Z36", "Throwing the breaker, through your own eyes", 7.5f, hud: true, look: "Is it worth the way down?"); yield return W(0.7f); b.Interact(Me); yield return W(1.3f);
            // Turns round to the room, over the left shoulder and level, not across the floor.
            var from = Quaternion.LookRotation(Me.View.Forward).eulerAngles; var to = Quaternion.LookRotation(new Vector3(-16, -0.9f, 8) - Me.EyePosition).eulerAngles; for (var u = 0f; u < 1; u += Time.deltaTime / 0.75f) { var k = Mathf.SmoothStep(0, 1, u); Look(Me.EyePosition + Quaternion.Euler(Mathf.LerpAngle(from.x, to.x, k), Mathf.LerpAngle(from.y, to.y, k), 0) * Vector3.forward); yield return null; } yield return film;
        }

        IEnumerator Drink(string n, ZmPerkMachine p, float back, float side, string from) { _m.Perks.LoseAll(); Money(p.Cost + 1000); var m = p.transform; yield return Stand(Ground(m.position + m.forward * back + m.right * side), m.position + Vector3.up * 1.15f, 1); var film = T.Film(n, $"Buying and drinking {p.Perk.Name}{from}", 4, hud: true, look: "Does the hand really take it? Do you taste it?"); yield return W(0.4f); p.Interact(Me); yield return film; }
        IEnumerator Forged(ZmForge f) { Money(5480); var m = f.transform; yield return Stand(Ground(m.position + m.forward * 2.1f + m.right * 0.2f), m.position + Vector3.up * 1.2f, 0.2f); yield return Hold("carbine"); Look(m.position + Vector3.up * 1.2f); var film = T.Film("Z26", "The Forge takes the carbine and gives it back", look: "Do you feel that it becomes something better?"); yield return W(0.4f); f.Interact(Me); yield return T.Until(() => f.Ready, 8, "forged"); yield return W(0.9f); f.Interact(Me); yield return W(2.4f); film.Cut(); }

        IEnumerator Pull(ZmCrate c)
        {
            Money(1210); var m = c.transform; yield return Stand(Ground(m.position + m.forward * 1.9f + m.right * 0.2f), m.position + Vector3.up * 0.9f, 1); if (!Me.HasWeapon("carbine")) yield return Hold("carbine"); var k = 0; for (; k < 500; k++) { Random.InitState(k); if (_m.Crates.Roll()?.id == "reaper") break; } var film = T.Film("Z24", "The crate opens: a Reaper", look: "Do you hold your breath?"); yield return W(0.3f); Random.InitState(k); c.Interact(Me); yield return T.Until(() => c.Offer, 8, "an offer"); T.Expect(c.Offer && c.Offer.id == "reaper", "it is the Reaper"); yield return W(1.5f); c.Interact(Me); yield return W(2); film.Cut(); yield return W(1);
        }
        IEnumerator Leaves(ZmCrate c)
        {
            Money(1210); var m = c.transform; yield return Stand(Ground(m.position + m.forward * 2.6f + m.right * 0.3f), m.position + Vector3.up, 1.5f); c.Interact(Me); yield return W(1.6f); var film = T.Film("Z25", "The crate has had enough and leaves", 5, look: "Do you understand what happened?"); yield return W(1); c.StopAllCoroutines(); typeof(ZmCrate).GetMethod("Display", Hidden).Invoke(c, new object[] { null }); c.StartCoroutine("Pack", 0); while (!film.Done) { Look(m.position + Vector3.up * 1.4f); yield return null; } yield return W(5);
        }

        IEnumerator Trap(ZmTrap trap)
        {
            Money(1530); var mark = MapMarker.Find(MarkerType.ZmTrap)[0].transform; var way = mark.forward; Clear(); Me.Teleport(Ground(mark.position + way * 7), 0); Eye(mark.position + way * 3.8f + mark.right * 0.4f + Vector3.up * 1.6f, mark.position + Vector3.up * 1.1f, 60, false); yield return W(1); var film = T.Film("Z29", "The trap: four walk into the lightning", 7, Cam, look: "Would you pay for that?"); trap.Interact(Me); for (var i = 0; i < 4; i++) Dead(Ground(mark.position - way * (3 + i * 0.9f) + mark.right * (i % 2 - 0.5f) * 0.7f), UndeadGait.Walk, 191 + i, 150); yield return film; Clear();
        }

        // ---- power-ups, rounds, the end
        /// <summary>Close, one beside the other. Then as one meets them: across the yard, with a dozen of the dead between.</summary>
        IEnumerator Tokens()
        {
            Clear(); Me.Teleport(G(-6), 0); var l = Enumerable.Range(0, 6).Select(i => _m.PowerUps.Drop((ZmPowerUp)i, G(3.7f, (i - 2.5f) * 0.62f))).ToList(); Eye(G(0, 0, 1.5f), G(3.7f, 0, 1), 36, false); yield return W(1); var film = T.Film("Z30", "The six power-ups: Resupply, Deathblow, Double Pay, Nuke, Barricade, Crate Sale", look: "Which one do you not recognise at once? Do you find them behind the crowd?"); yield return W(5); film.Hold = true;
            foreach (var x in l) x.Expire(); yield return W(0.3f); for (var i = 0; i < 6; i++) l[i] = _m.PowerUps.Drop((ZmPowerUp)i, G(13 + i % 2 * 2.5f, (i - 2.5f) * 2)); for (var i = 0; i < 12; i++) Dead(G(9.5f + i % 3 * 0.8f, (i - 5.5f) * 0.95f), UndeadGait.Walk, 220 + i); Me.Teleport(G(-6), 0); Eye(G(0, 0, 1.65f), G(13, 0, 1.4f), 60, false); yield return W(0.6f); film.Hold = false; yield return W(3.5f); film.Cut(); foreach (var x in l) x.Expire(); Clear(); yield return W(0.3f);
        }
        IEnumerator Nuke() { Clear(); yield return Stand(Spot, G(9, 0, 1)); for (var i = 0; i < 10; i++) Dead(G(5.5f + i / 4 * 2, (i % 4 - 1.5f) * 1.7f), UndeadGait.Walk, 201 + i, 100); yield return W(0.6f); var film = T.Film("Z31", "Taking the Nuke with ten of them around", 4.5f, hud: true, look: "Does it clear the yard, or just the picture?"); yield return W(0.3f); _m.PowerUps.Collect(ZmPowerUp.Nuke, Me.transform.position); yield return film; Clear(); }
        /// <summary>The same in the house: down the longest line of sight from the first ward, with a hound and a Brute among them.</summary>
        IEnumerator NukeInside()
        {
            Clear(); var home = MapMarker.Find(MarkerType.ZmPlayerSpawn)[0].transform.position; var best = 0f; var yaw = 0f; var stand = home;
            foreach (var m in MapMarker.Find(MarkerType.ZmPlayerSpawn)) for (var a = 0; a < 360; a += 10)
            {
                var way = Quaternion.Euler(0, a, 0) * Vector3.forward; var p = m.transform.position; if (!Physics.Raycast(p + Vector3.up * 2f, Vector3.up, 6f, 1 << Layers.Default)) continue;
                var free = NavMesh.Raycast(p, p + way * 16f, out var edge, NavMesh.AllAreas) ? edge.distance : 16f; if (free > best) { best = free; yaw = a; stand = p; }
            }
            Stage(stand.x, stand.y, stand.z, yaw); yield return Stand(Spot, G(9, 0, 1)); for (var i = 0; i < 8; i++) Dead(G(Mathf.Min(best - 1f, 4.5f + i / 2 * 1.8f), (i % 2 - 0.5f) * 1.7f), UndeadGait.Walk, 231 + i, 100); Dead(G(Mathf.Min(best - 1f, 6f)), UndeadGait.Walk, 241, 100, UndeadKind.Hound); Dead(G(Mathf.Min(best - 0.5f, 11.5f)), UndeadGait.Walk, 242, 1000, UndeadKind.Brute);
            yield return W(0.7f); var film = T.Film("Z39", "Taking the Nuke inside the house", 4.5f, hud: true, look: "Does the wave run through the rooms?"); yield return W(0.3f); _m.PowerUps.Collect(ZmPowerUp.Nuke, Me.transform.position); yield return film; Clear();
        }
        IEnumerator Round() { Clear(); Money(3260); yield return Stand(Spot, G(12, 0, 1.4f)); yield return Hold("carbine"); typeof(ZombiesMode).GetProperty("Round").SetValue(_m, 6); HudState.QuietRound = true; HudState.Round = 6; typeof(ZombiesMode).GetField("_nextHounds", Hidden).SetValue(_m, 99); var last = Dead(G(11f, 0.4f), UndeadGait.Walk, 231, 100); yield return W(2.2f); Look(last.BodyCenter); var all = _m.SpawnPoints.ToList(); _m.SpawnPoints.RemoveAll(p => p.Hounds || p.Window || p.Position.z < 13f);
            // The last one falls, the quiet (cut short here), the number, and the first ones far away.
            var film = T.Film("Z32", "The last one falls, a new round begins", hud: true, look: "Does it give you goose bumps?"); yield return W(0.5f); Bullet(Me.EyePosition, last.EyePosition, 400); if (last.IsAlive) last.ApplyDamage(new DamageInfo { Amount = 1e4f, Type = DamageType.Bullet, Zone = HitZone.Chest, Point = last.BodyCenter, Direction = Ahead, Attacker = Me, Force = 90 }); yield return W(0.35f); typeof(ZombiesMode).GetMethod("RoundOver", Hidden).Invoke(_m, null); yield return W(2.6f); film.Hold = true; Look(G(12, 0, 1.4f)); yield return W(3.4f); film.Hold = false; yield return W(0.5f); Seed(5); _m.StartCoroutine("PlayRound"); yield return W(9.5f); film.Cut(); _m.StopAllCoroutines(); Clear(); _m.SpawnPoints.Clear(); _m.SpawnPoints.AddRange(all); }
        IEnumerator LastStand()
        {
            Clear(); Money(2140); yield return Stand(Spot, G(6, 0, 1.2f)); yield return Hold("carbine"); ZmPerks.TryFind(ZmPerks.SecondWind, out var wind); _m.Perks.Grant(wind); for (var i = 0; i < 4; i++) Dead(G(2.4f + i * 0.8f, (i % 2 - 0.5f) * 1.6f), UndeadGait.Walk, 211 + i, 1e5f); yield return W(0.3f); Me.Invulnerable = false; var film = T.Film("Z33", "Second Wind: down, and up again", 8, hud: true, look: "Panic, and then relief?"); yield return W(0.5f); Me.ApplyDamage(new DamageInfo { Amount = 1e4f, Type = DamageType.Melee, Point = Me.BodyCenter, Direction = -Ahead, Force = 60 }); yield return film; Me.Invulnerable = true; Clear();
        }
    }
}
