using System;
using UnityEngine;

namespace Hardscope
{
    public struct Shot
    {
        public Actor Shooter;
        public WeaponDef Weapon;
        /// <summary>Where the bullet is traced from (eye) and where it appears to come from (muzzle).</summary>
        public Vector3 Origin, Direction, VisualOrigin;
        public ShotFlags Flags;
        public float DamageMul;
        /// <summary>Extra multiplier for head hits (perks). 0 or 1 = none.</summary>
        public float HeadMul;
        public bool ShowTracer;
        public int ShotId;
        /// <summary>Dust and chips where it strikes the world, for guns larger than a man carries. 0 = as usual.</summary>
        public float Dust;
        /// <summary>A shot that was fired on another Mac, shown here once more: holes, blood and tracer, but it hurts no actor.</summary>
        public bool Echo;
    }

    public struct ShotResult
    {
        public int Hits, Kills;
        public HitZone BestZone;
        public Vector3 End;
    }

    /// <summary>One hitscan path for the player and bots: walls, wallbangs, collaterals, falloff, impacts.</summary>
    public static class Ballistics
    {
        static readonly RaycastHit[] Buf = new RaycastHit[256]; // what does not fit is left out at random, near or far
        static readonly HitOrder Order = new();
        static int _shotId;
        public static int NextShotId() => ++_shotId;
        /// <summary>Every bullet and pellet fired on this Mac, before it flies, for the other Macs. Not raised for an echo. Null when nobody else is playing.</summary>
        public static Action<Shot> Traced;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Traced = null; _shotId = 0; }

        /// <summary>Uniform cone around a direction.</summary>
        public static Vector3 Spread(Vector3 dir, float halfAngleDeg)
        {
            if (halfAngleDeg <= 0.0001f) return dir;
            var r = UnityEngine.Random.insideUnitCircle * Mathf.Tan(halfAngleDeg * Mathf.Deg2Rad);
            var q = Quaternion.LookRotation(dir);
            return (q * new Vector3(r.x, r.y, 1f)).normalized;
        }

        public static ShotResult Fire(in Shot s)
        {
            if (!s.Echo) Traced?.Invoke(s);
            var w = s.Weapon;
            var res = new ShotResult { End = s.Origin + s.Direction * w.maxRange };
            var n = Physics.RaycastNonAlloc(s.Origin, s.Direction, Buf, w.maxRange, Layers.BulletMask, QueryTriggerInteraction.Ignore);
            Array.Sort(Buf, 0, n, Order);
            var power = w.penetrationCm; var mul = s.DamageMul <= 0 ? 1f : s.DamageMul; var bodies = 0; var walls = 0;
            var skipUntil = -1f;
            for (var i = 0; i < n; i++)
            {
                var h = Buf[i];
                if (h.distance < skipUntil) { Buf[i].distance = -1f; n = Again(s, h.collider, skipUntil, i, n); continue; } // a limb inside the wall was not hit, see AlreadyHit
                var box = h.collider.GetComponent<Hitbox>();
                if (box && box.Owner)
                {
                    var victim = box.Owner;
                    if (victim == s.Shooter || !victim.IsAlive || AlreadyHit(i, victim)) continue;
                    if (s.Shooter && !s.Shooter.IsHostileTo(victim)) continue;
                    // The bullet may clip an arm on its way to the chest: score the best zone it passes through.
                    var best = h; var zone = box.Zone;
                    for (var j = i + 1; j < n && Buf[j].distance < h.distance + 0.8f; j++)
                    {
                        var b = Buf[j].collider.GetComponent<Hitbox>();
                        if (b && b.Owner == victim && w.ZoneMul(b.Zone) > w.ZoneMul(zone)) { best = Buf[j]; zone = b.Zone; }
                    }
                    var flags = s.Flags | (walls > 0 ? ShotFlags.Wallbang : 0) | (bodies > 0 ? ShotFlags.Collateral : 0);
                    var info = new DamageInfo
                    {
                        Amount = w.DamageAt(h.distance) * w.ZoneMul(zone) * mul * (zone == HitZone.Head && s.HeadMul > 0f ? s.HeadMul : 1f),      // also with Deathblow: that is a flag, and whoever is hit knows what it does to him
                        Type = DamageType.Bullet, Zone = zone, Point = best.point, Direction = s.Direction, Normal = best.normal, Attacker = s.Shooter,
                        Weapon = w, Flags = flags, Distance = h.distance, ShotId = s.ShotId, Collider = best.collider, Force = 25f + w.DamageAt(0) * 0.8f
                    };
                    if (!s.Echo) victim.ApplyDamage(info);
                    res.Hits++; if (!victim.IsAlive) res.Kills++;
                    if (zone == HitZone.Head) res.BestZone = HitZone.Head;
                    if (victim.Skin == SurfaceType.Flesh) Services.Vfx.Blood(best.point, best.normal, s.Direction, zone, !victim.IsAlive, best.collider.transform);
                    else { Services.Vfx.Impact(victim.Skin, best.point, best.normal, s.Direction, 1f, best.collider.transform); Services.Audio.PlayImpact(victim.Skin, best.point); }
                    res.End = best.point;
                    if (++bodies > w.maxPierce) break;
                    mul *= 0.9f;
                    continue;
                }
                if (box) continue;

                var surface = Surface.Of(h.collider);
                var target = h.collider.GetComponentInParent<IDamageable>();
                if (target is { IsAlive: true } and not Actor)
                    target.ApplyDamage(new DamageInfo { Amount = w.DamageAt(h.distance) * mul, Type = DamageType.Bullet, Point = h.point, Direction = s.Direction, Normal = h.normal, Attacker = s.Shooter, Weapon = w, Flags = s.Echo ? s.Flags | ShotFlags.Echo : s.Flags, Distance = h.distance, ShotId = s.ShotId, Collider = h.collider, Force = 40f });
                Services.Vfx.Impact(surface, h.point, h.normal, s.Direction, s.Dust > 0f ? s.Dust : w.pellets > 1 ? 0.6f : 1f, h.collider.transform); Services.Audio.PlayImpact(surface, h.point);
                res.End = h.point;
                // A pane is thin, and by now it may be gone: the bullet goes on, a little weaker, and takes splinters along.
                if (surface == SurfaceType.Glass && target != null) { power -= 0.6f; mul *= 0.87f; Services.Vfx.Dust(surface, h.point + s.Direction * 0.04f, s.Direction, 0.7f); continue; }
                var cost = Surface.Resistance(h.collider, surface);
                if (float.IsInfinity(cost)) break;
                var reach = power / cost * 0.01f;
                if (reach < 0.01f) break;
                if (!Through(h, s.Direction, reach, cost, out var exit, out var thick))
                {
                    if (surface != SurfaceType.Metal || power < Tin || !Hollow(h, s.Direction, out exit, out thick)) break; power -= Tin; mul *= 0.5f;
                }
                else { power -= Mathf.Max(thick, 0.003f) * 100f * cost; mul *= Mathf.Lerp(0.85f, 0.5f, thick / Mathf.Max(0.01f, reach)); }
                walls++; Services.Vfx.Dust(surface, exit.point + s.Direction * 0.04f, s.Direction, 0.7f);
                skipUntil = h.distance + Mathf.Max(0.001f, thick - 0.005f); n = Again(s, h.collider, h.distance + thick + 0.003f, i, n);
                Services.Vfx.Impact(surface, exit.point, exit.normal, s.Direction, 0.7f, h.collider.transform);
            }
            if (s.ShowTracer) Services.Vfx.Tracer(s.VisualOrigin, res.End, w);
            return res;
        }

        /// <summary>
        /// Where the bullet leaves what it struck. A mesh can be many plates with air between them (a stair, a crate): the first way out counts, not the last.
        /// A sheet with no back at all (cloth, tin drawn from one side) is as good as nothing.
        /// </summary>
        static bool Through(in RaycastHit h, Vector3 way, float reach, float cost, out RaycastHit exit, out float thick)
        {
            var c = h.collider; var far = reach + 0.01f; RaycastHit next = default; var more = c is MeshCollider { convex: false } && c.Raycast(new Ray(h.point + way * 0.002f, way), out next, far); if (more) far = Mathf.Max(0.002f, next.distance + 0.001f);
            if (c.Raycast(new Ray(h.point + way * far, -way), out exit, far + 0.001f)) { thick = Mathf.Max(0f, far - exit.distance); return true; }
            exit = h; exit.normal = -h.normal; thick = 0.003f; return c is MeshCollider { convex: false } && cost <= 6f && (more || !c.Raycast(new Ray(h.point + way * 4f, -way), out _, 4f));
        }

        /// <summary>Containers, cabinets and tanks are tin with air in it, however thick they look: both skins together cost this much, as centimetres of wood. Enough for rifles, too much for pistols.</summary>
        const float Tin = 24f;
        static bool Hollow(in RaycastHit h, Vector3 way, out RaycastHit exit, out float thick) { thick = h.collider.Raycast(new Ray(h.point + way * 3.2f, -way), out exit, 3.2f) ? 3.2f - exit.distance : 0f; return thick > 0.6f; }

        /// <summary>A ray meets every mesh only once. After the first plate it is asked again, and the answer takes its place in the list.</summary>
        static int Again(in Shot s, Collider c, float from, int i, int n)
        {
            if (n >= Buf.Length || c is not MeshCollider { convex: false } || !c.Raycast(new Ray(s.Origin + s.Direction * from, s.Direction), out var h, s.Weapon.maxRange - from)) return n;
            h.distance += from; var at = n; while (at > i + 1 && Buf[at - 1].distance > h.distance) { Buf[at] = Buf[at - 1]; at--; } Buf[at] = h; return n + 1;
        }

        static bool AlreadyHit(int i, Actor a)
        {
            for (var k = 0; k < i; k++) { if (Buf[k].distance < 0f) continue; var b = Buf[k].collider.GetComponent<Hitbox>(); if (b && b.Owner == a) return true; }
            return false;
        }

        class HitOrder : System.Collections.Generic.IComparer<RaycastHit> { public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance); }

        static readonly Collider[] Near = new Collider[1024]; // a full horde around one grenade is 450: every walker has 18
        static readonly System.Collections.Generic.HashSet<object> Seen = new();

        /// <summary>Radial damage with line-of-sight. Self-damage applies at half.</summary>
        public static int Explode(Vector3 point, float radius, float damage, Actor attacker, WeaponDef weapon, ShotFlags flags = 0, string fx = "explosion/frag")
        {
            Services.Vfx.Explosion(point, radius, fx);
            GameEvents.RaiseNoise(new NoiseEvent { Position = point, Radius = 80f, Source = attacker });
            GameEvents.RaiseExploded(new ExplosionEvent { Position = point, Radius = radius, Source = attacker, Weapon = weapon });
            var kills = 0; Seen.Clear(); var id = NextShotId();
            var n = Physics.OverlapSphereNonAlloc(point, radius, Near, 1 << Layers.Hitbox | Layers.SolidMask | 1 << Layers.Ragdoll | 1 << Layers.Debris, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++)
            {
                var c = Near[i];
                if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic) c.attachedRigidbody.AddExplosionForce(damage * 6f, point, radius, 0.4f);
                var box = c.GetComponent<Hitbox>();
                var target = box ? box.Owner : c.GetComponentInParent<IDamageable>();
                if (target is not { IsAlive: true } || !Seen.Add(target)) continue;
                var actor = target as Actor;
                var at = actor ? actor.BodyCenter : c.ClosestPoint(point);
                if (actor && attacker && actor != attacker && !attacker.IsHostileTo(actor)) continue;
                var dist = Vector3.Distance(at, point);
                if (dist > radius + 0.5f || actor && Physics.Linecast(point + Vector3.up * 0.15f, at, Layers.SightMask, QueryTriggerInteraction.Ignore) && Physics.Linecast(point + Vector3.up * 0.15f, actor.EyePosition, Layers.SightMask, QueryTriggerInteraction.Ignore)) continue;
                var amount = damage * Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(dist / radius)) * (actor && actor == attacker ? 0.5f : 1f);
                var dir = (at - point).normalized;
                target.ApplyDamage(new DamageInfo { Amount = amount, Type = DamageType.Explosion, Zone = HitZone.Chest, Point = at, Direction = dir, Normal = -dir, Attacker = attacker, Weapon = weapon, Flags = flags, Distance = attacker ? Vector3.Distance(attacker.transform.position, at) : dist, ShotId = id, Collider = c, Force = 200f });
                if (!target.IsAlive) kills++;
            }
            Seen.Clear(); return kills;   // whoever stays in a list like this one keeps the whole finished match in memory
        }
    }
}
