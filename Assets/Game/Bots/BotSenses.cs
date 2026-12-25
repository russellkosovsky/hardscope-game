using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What one bot believes about one enemy. Often wrong, always a little late.</summary>
    public class Contact
    {
        public Actor Actor; public Track Track;
        /// <summary>In plain sight at the last look. The bot may not have noticed yet: see Aware.</summary>
        public bool Visible;
        public bool Head, Chest;
        public float VisibleSince = -99f, AwareAt = float.MaxValue, LastSeen = -99f, LastInfo = -99f, LastHurtMe = -99f;
        /// <summary>For the player as a sniper's target: how long they could see the glint of the scope, and when a bullet last went past them.</summary>
        public float GlintSeen, Missed = -99f;
        /// <summary>Believed feet position and velocity at LastInfo, and how many metres off it may be.</summary>
        public Vector3 Position, Heading; public float Blur;
        public bool Aware(float now) => Visible && now >= AwareAt;
        public bool Known(float now, float memory) => Actor && Actor.IsAlive && now - LastInfo < memory;
        public void Forget() { Visible = Head = Chest = false; VisibleSince = LastSeen = LastInfo = LastHurtMe = Missed = -99f; AwareAt = float.MaxValue; Blur = GlintSeen = 0; }
    }

    /// <summary>Eyes, ears and short-term memory. Sight is a cone with ray checks, blocked by walls and smoke, and every sighting costs reaction time.</summary>
    public class BotSenses
    {
        public const float LookInterval = 0.1f;
        const float FootstepRange = 13f;
        readonly BotActor _b; public readonly List<Contact> Contacts = new(16); float _nextLook;
        public Contact Focus { get; private set; }
        /// <summary>0-1. Near misses and hits raise it, calm lowers it. Spoils aim, provokes dodging.</summary>
        public float Stress; public float BlindUntil = -1f; public float LastNearMiss = -99f;

        public BotSenses(BotActor b, float phase) { _b = b; _nextLook = phase; }

        public void Reset() { foreach (var c in Contacts) c.Forget(); Focus = null; Stress = 0; BlindUntil = -1; LastNearMiss = -99f; }
        public Contact Get(Actor a)
        {
            foreach (var c in Contacts) if (c.Actor == a) return c;
            var n = new Contact { Actor = a, Track = BotWorld.Instance.TrackOf(a) }; Contacts.Add(n); return n;
        }

        public void Tick(float now, float dt)
        {
            Stress = Mathf.MoveTowards(Stress, 0f, dt * 0.45f); if (Focus != null && !Focus.Actor) Focus = null; // a gunship that has gone
            if (now < _nextLook) return;
            _nextLook = Mathf.Max(_nextLook + LookInterval, now + LookInterval * 0.5f);
            Look(now); Focus = Choose(now);
        }

        void Look(float now)
        {
            var eye = _b.EyePosition; var dir = _b.Aim.Direction; var s = _b.Skill; var all = Actor.All;
            for (var i = Contacts.Count - 1; i >= 0; i--) if (!Contacts[i].Actor) Contacts.RemoveAt(i); else if (!Contacts[i].Actor.IsAlive) Contacts[i].Forget();
            for (var i = 0; i < all.Count; i++)
            {
                var a = all[i]; if (!a.IsAlive || !_b.IsHostileTo(a)) continue;
                var c = Get(a);
                if (now >= BlindUntil && Sees(eye, dir, a, c, s, out var angle, out var dist))
                {
                    if (!c.Visible && now - c.LastSeen > 0.35f) { c.VisibleSince = now; c.AwareAt = now + Reaction(a, c, angle, dist, now); }
                    c.Visible = true; c.LastSeen = now;
                    if (now < c.AwareAt) continue;
                    if ((now - c.LastInfo > 1.5f || c.Blur > 0f) && a is not AirTarget) BotWorld.Instance.CallOut(_b, a);
                    Note(c, now, 0f);
                }
                else
                {
                    c.Visible = false; if (a is AirTarget) continue;
                    // A glimpse that ended before the bot could react still tells it that somebody is there.
                    if (c.LastSeen > c.LastInfo && now >= c.AwareAt) { Note(c, c.LastSeen, 1f); continue; }
                    var to = a.transform.position - _b.transform.position; var v = a.Velocity; v.y = 0;
                    if (v.sqrMagnitude > 12f && a.Stance == Stance.Stand && to.sqrMagnitude < Sq(FootstepRange * s.hearing)) Hear(a, a.transform.position, 1.5f, now);
                }
            }
        }
        void Note(Contact c, float at, float blur) { var t = at - _b.Skill.latency; c.Position = c.Track.Feet(t); c.Heading = c.Track.Velocity(t); c.Blur = blur; c.LastInfo = at; }

        bool Sees(Vector3 eye, Vector3 dir, Actor a, Contact c, BotSkill s, out float angle, out float dist)
        {
            var body = a.BodyCenter; var to = body - eye; dist = to.magnitude; angle = Vector3.Angle(dir, to); c.Head = c.Chest = false;
            var range = a.Stance == Stance.Prone && a.Velocity.sqrMagnitude < 1f ? s.sightRange * 0.55f : s.sightRange;
            if (_b.Gun.Def && _b.Gun.Def.IsSniper) range *= 1.4f;
            if (dist > range || dist > 2.5f && angle > s.fieldOfView * 0.5f + (c.Visible ? 15f : 0f)) return false;
            var head = a.EyePosition; if (SmokeVolumes.Blocks(eye, head)) return false;
            c.Head = Clear(eye, head); c.Chest = Clear(eye, body);
            return c.Head || c.Chest || Clear(eye, Vector3.Lerp(a.transform.position, body, 0.4f));
        }
        /// <summary>Nothing between the two but air and clean window panes, which bots look through as the player does.</summary>
        public static bool Clear(Vector3 a, Vector3 b) { var way = b - a; var far = way.magnitude; return far < 1e-3f || !Glass.Look(a, way / far, far, Layers.SightMask, out _); }

        float Reaction(Actor a, Contact c, float angle, float dist, float now)
        {
            var s = _b.Skill; var t = s.reaction * (1f + Random.Range(-s.reactionSpread, s.reactionSpread));
            t *= Mathf.Lerp(1f, 1.7f, Mathf.InverseLerp(25f, 75f, angle)) * Mathf.Lerp(1f, 1.5f, Mathf.InverseLerp(35f, 100f, dist));
            if (!c.Chest) t *= 1.2f;
            if (a.Stance != Stance.Stand && a.Velocity.sqrMagnitude < 1f) t *= 1.2f;
            if (now - c.LastInfo < 2.5f) t *= 0.7f; // it was expecting this one
            return Mathf.Max(0.12f, t - LookInterval * 0.5f);
        }

        // ---------------------------------------------------------------- ears
        /// <summary>A loud gun carries far and leaves its dot on the minimap (Radar, the same rule as on the player's screen). A quiet one is heard only close by; from further off a bullet that whips past tells no more than the way it came.</summary>
        public void OnShot(in ShotEvent e, float now)
        {
            var from = e.Origin - _b.EyePosition; var dist = from.magnitude; var loud = (e.Weapon ? e.Weapon.loudness : 60f) * _b.Skill.hearing;
            var along = Vector3.Dot(-from, e.Direction); var dot = Radar.LeavesDot(e);
            if (along > 2f && (-from - e.Direction * along).sqrMagnitude < 2.2f * 2.2f) { Stress = Mathf.Min(1f, Stress + 0.22f); LastNearMiss = now; if (dot) loud = Mathf.Max(loud, 70f); else if (dist >= loud && Clear(e.Origin, e.Origin + e.Direction * (along - 0.5f))) Suspect(e.Shooter, e.Direction, 7f, now); }
            if (dist < loud || dot && dist < Radar.Reach) Hear(e.Shooter, e.Shooter.transform.position, Mathf.Clamp(dist * 0.1f, 0.5f, 7f), now);
        }
        /// <summary>A bullet from a gun it cannot hear: somebody is there, along the line it came, anywhere before the first wall.</summary>
        void Suspect(Actor a, Vector3 flight, float blur, float now)
        {
            const float far = 50f; var free = Physics.Raycast(_b.EyePosition, -flight, out var h, far, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.distance : far; if (free < 3f) return;
            Hear(a, _b.transform.position - flight * (free * Random.Range(0.35f, 1f)), blur, now);
        }
        public void Hear(Actor a, Vector3 feet, float blur, float now)
        {
            if (a is AirTarget) return; var c = Get(a); if (c.Aware(now) || now - c.LastInfo < 0.6f && c.Blur <= blur) return;
            var r = Random.insideUnitCircle * blur; c.Position = feet + new Vector3(r.x, 0, r.y); c.Heading = Vector3.zero; c.Blur = blur; c.LastInfo = now;
        }
        /// <summary>Pain tells where it came from only when the attacker was at the other end of it: a blade, or a bullet fired from where they stand. A grenade, a mortar shell or a gunship says nothing about who sent it.</summary>
        public void Hurt(in DamageInfo info, float now)
        {
            Stress = Mathf.Min(1f, Stress + 0.35f); var a = info.Attacker; if (!a || !_b.IsHostileTo(a)) return;
            var direct = info.Type == DamageType.Melee || info.Type == DamageType.Bullet && (info.Point - info.Direction * info.Distance - a.EyePosition).sqrMagnitude < 9f; if (!direct) return;
            Get(a).LastHurtMe = now; if (info.Weapon && info.Weapon.quiet && info.Distance > info.Weapon.loudness * _b.Skill.hearing) { Suspect(a, info.Direction, 3.5f, now); return; } Hear(a, a.transform.position, Mathf.Clamp(Vector3.Distance(a.transform.position, _b.transform.position) * 0.07f, 0.3f, 4f), now);
        }

        // ---------------------------------------------------------------- attention
        Contact Choose(float now)
        {
            Contact best = null; var top = 0f; var me = _b.transform.position;
            foreach (var c in Contacts)
            {
                if (!c.Known(now, _b.Skill.memory)) continue;
                if (c.Actor is AirTarget) { if (c.Aware(now) && top < 3f) { top = 3f; best = c; } continue; }
                var aware = c.Aware(now); var near = 1f - Mathf.Clamp01(Vector3.Distance(me, c.Position) / 70f);
                var score = (aware ? 10f : 4f * (1f - (now - c.LastInfo) / _b.Skill.memory)) + near * 6f + (now - c.LastHurtMe < 2f ? 3.5f : 0f) - c.Blur * 0.25f;
                if (aware && Vector3.Dot(c.Actor.AimDirection, (me - c.Actor.transform.position).normalized) > 0.96f) score += 2f;
                if (c == Focus) score += 2.5f;
                if (score > top) { top = score; best = c; }
            }
            return best;
        }
        static float Sq(float v) => v * v;
    }
}
