using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>Regressions found by reading the zombies mode.</summary>
    public class ReviewZombies : Scenario
    {
        public override MatchConfig Config => new() { mode = GameMode.Zombies, scene = "ZM_Blackridge" };
        static WaitForSeconds W(float s) => new(s);
        public override IEnumerator Run(ScenarioRunner t)
        {
            var kept = JsonUtility.ToJson(GameSettings.Data); yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 10f, "mode runs"); var m = ZombiesMode.Current; var p = (PlayerActor)m.Player; p.Source = new ScriptedInput(); p.Command = default; p.Invulnerable = true; yield return W(1f); m.Refund(100000);
            ReviewMatch.Census(t);

            // Money.
            var buy = Object.FindObjectsByType<ZmWallBuy>(FindObjectsInactive.Exclude).First(w => w.Gun); buy.Interact(p); yield return W(0.5f); p.RefillAmmo(true); var before = m.Points; buy.Interact(p); t.Expect(m.Points == before, $"full of ammunition: buying more costs nothing (paid {before - m.Points})");

            // The knife looks at 16 colliders at most. The player's own unseen body is around the eye, and one walker has 18.
            yield return t.Until(() => m.Undead.Alive.Count > 0, 25f, "somebody to stab"); var prey = m.Undead.Alive[0]; prey.HuntFrom(m.HeroGround + p.transform.forward * 2.5f); yield return W(0.3f); var few = new RaycastHit[16]; var many = new RaycastHit[512]; var full = 0; var lost = 0; var stabs = 0; var biggest = 0;
            bool Finds(RaycastHit[] hits, int n) { for (var i = 0; i < n; i++) if (hits[i].collider.TryGetComponent<Hitbox>(out var b) && b.Owner && b.Owner.IsAlive && p.IsHostileTo(b.Owner)) return true; return false; }
            for (var i = 0; i < 60 && prey.IsAlive; i++)
            {
                var away = Quaternion.Euler(0, i * 6f, 0) * Vector3.forward * (0.8f + i % 4 * 0.2f); if (!NavMesh.SamplePosition(prey.transform.position + away, out var spot, 0.3f, NavMesh.AllAreas)) continue; p.Teleport(spot.position, Quaternion.LookRotation(-away).eulerAngles.y); yield return null; Physics.SyncTransforms(); var eye = p.EyePosition; var dir = (prey.BodyCenter - eye).normalized;
                var a = Physics.SphereCastNonAlloc(eye - dir * 0.2f, 0.32f, dir, few, 1.9f, Layers.BulletMask, QueryTriggerInteraction.Ignore); var all = Physics.SphereCastNonAlloc(eye - dir * 0.2f, 0.32f, dir, many, 1.9f, Layers.BulletMask, QueryTriggerInteraction.Ignore); if (!Finds(many, all)) continue; stabs++; biggest = Mathf.Max(biggest, all); if (all > 16) full++; if (!Finds(few, a)) lost++;
            }
            t.Expect(lost == 0 && stabs > 0, $"the knife finds the walker in front of it ({lost} of {stabs} stabs miss it; more than 16 colliders in {full}, at most {biggest})");

            // A burning zombie that is pulled out of the world must not die in the pool.
            yield return t.Until(() => m.Undead.Alive.Count > 0, 25f, "a zombie is about"); yield return W(3f); var burning = m.Undead.Alive[0]; burning.ResetHealth(60f);
            typeof(SpecialFire).GetMethod("Ignite", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { burning, p, WeaponCatalog.Get("inferno"), 30f }); m.Undead.Requeue(burning); burning.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.Fire, Zone = HitZone.Chest, Attacker = p }); t.Expect(burning.IsAlive, "a burning zombie that was pulled out of the world does not die in the pool"); yield return W(12f);
            var pools = (Stack<ZombieActor>[])typeof(UndeadDirector).GetField("_free", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(m.Undead); var twice = pools.Sum(s => s.Count - s.Distinct().Count()); t.Expect(twice == 0 && m.Undead.Alive.Distinct().Count() == m.Undead.Alive.Count, $"nobody is in the pool twice ({twice})");

            // A blast in the middle of a full horde reaches everybody who stands in the open.
            var verts = NavMesh.CalculateTriangulation().vertices; var ring = new List<Vector3>(); var centre = Vector3.zero;
            for (var i = 0; i < verts.Length; i += Mathf.Max(1, verts.Length / 400))
            {
                if (!NavMesh.SamplePosition(verts[i], out var mid, 0.5f, NavMesh.AllAreas)) continue; var spots = new List<Vector3>();
                for (var k = 0; k < 30; k++) { var to = mid.position + Quaternion.Euler(0, k * 67f, 0) * Vector3.forward * (1.2f + k * 0.12f); if (NavMesh.SamplePosition(to, out var s, 0.25f, NavMesh.AllAreas) && Mathf.Abs(s.position.y - mid.position.y) < 0.4f && !Physics.Linecast(mid.position + Vector3.up * 0.15f, s.position + Vector3.up * 1.05f, Layers.SightMask, QueryTriggerInteraction.Ignore)) spots.Add(s.position); }
                if (spots.Count > ring.Count) { ring = spots; centre = mid.position; }
            }
            for (var i = 0; i < 1500 && m.Undead.Alive.Count < 24; i++) { m.Undead.Spawn(UndeadKind.Walker, 5000f, UndeadGait.Walk); yield return null; }
            var horde = new List<ZombieActor>(); for (var i = 0; i < m.Undead.Alive.Count && i < ring.Count; i++) { var z = m.Undead.Alive[i]; z.ResetHealth(5000f); z.HuntFrom(ring[i]); horde.Add(z); }
            yield return null; yield return null; Physics.SyncTransforms(); var near = Physics.OverlapSphere(centre + Vector3.up * 0.1f, 6.5f, 1 << Layers.Hitbox | 1 << Layers.Default | 1 << Layers.Ragdoll | 1 << Layers.Debris, QueryTriggerInteraction.Ignore).Length;
            Ballistics.Explode(centre + Vector3.up * 0.1f, 6.5f, 50f, p, WeaponCatalog.Get("frag")); var spared = horde.Count(z => z.IsAlive && z.Health >= z.MaxHealth); t.Expect(horde.Count >= 16 && spared == 0, $"a frag among {horde.Count} walkers hurts all of them ({spared} untouched, {near} colliders in reach)");

            // The knife again, now with the horde around the player: the walker in front must not get lost among the others' colliders.
            stabs = lost = full = biggest = 0; for (var i = 0; i < horde.Count && i < ring.Count; i++) if (horde[i].IsAlive) horde[i].HuntFrom(ring[i]); p.Teleport(centre, 0);
            for (var i = 0; i < 120; i++)
            {
                yield return null; Physics.SyncTransforms(); var eye = p.EyePosition; var dir = Quaternion.Euler(12f, i * 27f, 0) * Vector3.forward;
                var a = Physics.SphereCastNonAlloc(eye - dir * 0.2f, 0.32f, dir, few, 1.9f, Layers.BulletMask, QueryTriggerInteraction.Ignore); var all = Physics.SphereCastNonAlloc(eye - dir * 0.2f, 0.32f, dir, many, 1.9f, Layers.BulletMask, QueryTriggerInteraction.Ignore); if (!Finds(many, all)) continue; stabs++; biggest = Mathf.Max(biggest, all); if (all > 16) full++; if (!Finds(few, a)) lost++;
            }
            t.Expect(lost == 0 && stabs > 10, $"nor in a crowd ({lost} of {stabs} stabs miss everybody; more than 16 colliders in {full}, at most {biggest})"); m.Undead.ClearAll();

            // Falling out of the world.
            p.Invulnerable = false; p.Teleport(new Vector3(p.transform.position.x, MapInfo.Current.killY - 2f, p.transform.position.z), 0); yield return null; yield return null; yield return null; t.Expect(p.IsAlive && p.transform.position.y > MapInfo.Current.killY, $"falling out of the world puts you back (alive {p.IsAlive}, height {p.transform.position.y:0.0})");
            if (!p.IsAlive) { yield return ReviewAll.Load(GameSession.Restart); yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current != m && ZombiesMode.Current.Phase == MatchPhase.Playing, 10f, "again"); m = ZombiesMode.Current; p = (PlayerActor)m.Player; yield return W(0.5f); m.Refund(100000); }

            // Leaving while the trap runs.
            p.Invulnerable = true; m.TurnPowerOn(); yield return W(0.5f); var trap = Object.FindAnyObjectByType<ZmTrap>(); if (trap) { trap.Interact(p); yield return W(1f); }
            int Loops() { var n = 0; foreach (var e in Object.FindObjectsByType<FxEffect>(FindObjectsInactive.Exclude)) if (e.id == "zm/trap") n++; return n; } t.Log($"trap effects while it runs: {Loops()}");
            ScorePops.Earned.Add(("headshot", "HEADSHOT", 3)); yield return ReviewAll.Load(GameSession.Restart); t.Expect(Loops() == 0, $"the trap's lightning does not follow into the next match ({Loops()} still running)");
            yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 10f, "third night"); yield return W(0.3f); t.Expect(ScorePops.Earned.Count == 0, $"medals of the match before are not shown again ({ScorePops.Earned.Count})");
            JsonUtility.FromJsonOverwrite(kept, GameSettings.Data);
        }
    }
}
