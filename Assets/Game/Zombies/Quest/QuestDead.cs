using UnityEngine;

namespace Hardscope
{
    /// <summary>What the secret asks of the horde. One place, so that the steps read as what they mean.</summary>
    public static class QuestDead
    {
        static UndeadDirector Dead => ZombiesMode.Current.Undead;
        /// <summary>So many extra ones for one part of the house; with a lure they go for that instead of the hero, unless he stands in their way.</summary>
        public static void Call(int count, string zone, Transform lure = null) => Dead.Call(UndeadKind.Walker, count, zone, lure);

        /// <summary>A wave of fire from a point: ordinary ones burn to ash, stronger ones lose a share. front 0 = all round, else half the angle in degrees round the direction. had: whom this wave has reached already, for one that grows from picture to picture; nobody burns twice in it.</summary>
        public static int Burn(Vector3 from, float reach, float share, Actor by, Vector3 way = default, float front = 0f, System.Collections.Generic.HashSet<Actor> had = null)
        {
            var n = 0; foreach (var a in Actor.All.ToArray())
            {
                if (!a || !a.IsUndead || !a.IsAlive) continue; var to = a.BodyCenter - from; if (to.magnitude > reach || Mathf.Abs(to.y) > 3f) continue; if (front > 0f && Vector3.Angle(Vector3.ProjectOnPlane(to, Vector3.up), Vector3.ProjectOnPlane(way, Vector3.up)) > front && to.magnitude > 1.5f) continue; if (Physics.Linecast(from, a.BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore) || had != null && !had.Add(a)) continue;
                var plain = a is ZombieActor { Kind: UndeadKind.Walker or UndeadKind.Hound }; a.ApplyDamage(new DamageInfo { Amount = plain ? 1e7f : a.MaxHealth * share, Type = DamageType.Fire, Flags = ShotFlags.Ash, Zone = HitZone.Chest, Point = a.BodyCenter, Direction = to.normalized, Normal = -to.normalized, Force = 120f, Attacker = by }); n++;
            }
            return n;
        }
    }
}
