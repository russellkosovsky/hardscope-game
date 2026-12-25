using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Weapons as one byte: their place in the catalogue, which is the same on every Mac of one version. 0 = none or unknown.</summary>
    public static class NetGuns
    {
        const int Grenades = 200, Streak = 240; static readonly string[] Called = { "mortar", "gunship", "nuke" };
        static readonly Dictionary<string, byte> Known = new(); static WeaponCatalog _of;
        public static byte Number(WeaponDef w)
        {
            if (!w) return 0; var c = WeaponCatalog.Instance;
            if (_of != c || Known.Count == 0)
            {
                _of = c; Known.Clear(); for (var i = 0; i < Called.Length; i++) Known[Called[i]] = (byte)(Streak + i); if (!c) return 0;
                for (var i = 0; i < c.weapons.Length && i < Grenades - 1; i++) if (c.weapons[i]) Known.TryAdd(c.weapons[i].id, (byte)(1 + i)); for (var i = 0; i < c.grenades.Length && i < Streak - Grenades; i++) if (c.grenades[i]) Known.TryAdd(c.grenades[i].id, (byte)(Grenades + i));
            }
            return Known.TryGetValue(w.id ?? "", out var n) ? n : (byte)0;
        }
        /// <summary>With the parts and paint it has in this actor's hands, if it is there.</summary>
        public static WeaponDef Find(byte n, Actor holder = null)
        {
            if (n == 0) return null; if (n >= Streak) return n - Streak < Called.Length ? Streaks.Find(Called[n - Streak]) : null; var c = WeaponCatalog.Instance; if (!c) return null;
            var list = n >= Grenades ? c.grenades : c.weapons; var i = n >= Grenades ? n - Grenades : n - 1; var w = i < list.Length ? list[i] : null; if (!w) return null;
            var held = holder ? holder.CurrentWeapon : null; return held && held.id == w.id ? held : w;
        }
    }

    /// <summary>One hit as it travels: in a claim, in the host's word on it, and as the killing blow of a death. 30 bytes.</summary>
    public struct NetHit
    {
        public ushort Victim, Attacker; public float Amount, Distance; public DamageType Type; public HitZone Zone; public Vector3 Point, Direction; public byte Weapon; public ShotFlags Flags; public int Shot;

        public static NetHit Of(Actor victim, in DamageInfo i) => new()
        {
            Victim = victim.NetId, Attacker = i.Attacker ? i.Attacker.NetId : (ushort)0, Amount = i.Amount, Distance = i.Distance, Type = i.Type, Zone = i.Zone, Point = i.Point, Direction = i.Direction, Weapon = NetGuns.Number(i.Weapon), Flags = i.Flags & ~ShotFlags.FirstPerson, Shot = i.ShotId
        };
        public void Write(NetWriter w) => w.UShort(Victim).UShort(Attacker).Float(Amount).Range(Distance, 0f, 655.35f).Byte((int)Type | (int)Zone << 4).Place(Point).Direction(Direction).Byte(Weapon).UShort((int)Flags).Int(Shot);
        /// <summary>False: not a hit, drop it.</summary>
        public static bool Read(NetReader r, out NetHit h)
        {
            h = new NetHit { Victim = r.UShort(), Attacker = r.UShort(), Amount = r.Float(), Distance = r.Range(0f, 655.35f) }; var kind = r.Byte(); h.Type = (DamageType)(kind & 15); h.Zone = (HitZone)(kind >> 4); h.Point = r.Place(); h.Direction = r.Direction(); h.Weapon = r.Byte(); h.Flags = (ShotFlags)r.UShort() & ~ShotFlags.FirstPerson; h.Shot = r.Int();
            return !r.Bad && h.Amount >= 0f && h.Type <= DamageType.World && h.Zone <= HitZone.Leg;
        }
        public DamageInfo Info(Actor attacker, Actor victim)
        {
            var w = NetGuns.Find(Weapon, attacker); var mine = attacker && attacker.IsLocalPlayer && Type is DamageType.Bullet or DamageType.Melee && !Streaks.Owns(w);
            var at = victim is AirTarget && Mathf.Max(Mathf.Abs(Point.x), Mathf.Abs(Point.y), Mathf.Abs(Point.z)) > 63.9f ? victim.BodyCenter : Point;   // held at the edge of what a Place can say
            return new DamageInfo { Amount = Amount, Type = Type, Zone = Zone, Point = at, Direction = Direction, Normal = -Direction, Attacker = attacker, Weapon = w, Flags = mine ? Flags | ShotFlags.FirstPerson : Flags, Distance = Distance, ShotId = Shot, Collider = Struck(victim, at), Force = Push(Type, w) };
        }
        /// <summary>As Ballistics, the knife and the blasts have it.</summary>
        static float Push(DamageType t, WeaponDef w) => t switch { DamageType.Bullet => 25f + (w ? w.DamageAt(0f) * 0.8f : 24f), DamageType.Melee => 90f, DamageType.Explosion => 200f, _ => 45f };
        static readonly List<Hitbox> Boxes = new();
        /// <summary>The part of this body that is nearest to the place.</summary>
        public static Collider Struck(Actor a, Vector3 at)
        {
            if (!a) return null; a.GetComponentsInChildren(false, Boxes); Collider best = null; var far = float.MaxValue;
            foreach (var b in Boxes) { if (b.Owner != a || !b.TryGetComponent<Collider>(out var c) || !c.enabled) continue; var d = (c.bounds.center - at).sqrMagnitude; if (d < far) { far = d; best = c; } }
            Boxes.Clear(); return best;
        }
    }

    /// <summary>What the host says to a claim. Late: the victim was dead already, which is nobody's fault.</summary>
    public enum Verdict : byte { Good, Late, Sender, Dead, Victim, Friend, Weapon, Amount, Place, Rate }

    /// <summary>The host's look at a claim: is it possible? Against mistakes and lag, not against cheats, so in doubt it is true.</summary>
    public static class ClaimCheck
    {
        /// <summary>Whoever is hit in the moment of their own death still gets their shot, so two people can kill each other.</summary>
        public const float LastShot = 0.4f, LastGrenade = 10f;
        /// <summary>The most this weapon can take from somebody with one bullet, blow or blast, armour left aside.</summary>
        public static float Most(WeaponDef w, DamageType type, HitZone zone, float distance)
        {
            var d = type switch
            {
                DamageType.Melee => Mathf.Max(135f, w ? w.DamageAt(0f) : 0f),
                DamageType.Explosion => w && w.blastDamage > 0f ? w.blastDamage : 165f,
                DamageType.Bullet when w => Mathf.Max(w.DamageAt(Mathf.Max(0f, distance - 3f)), w.DamageAt(distance)) * w.ZoneMul(zone),
                DamageType.Fire or DamageType.Electric when w => w.DamageAt(0f), _ => 0f
            };
            return d * 1.02f + 0.5f;
        }
        /// <summary>Is this point on a body whose feet were there? wide: metres more for a blast, a blade, a poor memory.</summary>
        public static bool On(Vector3 point, Vector3 feet, float speed, float wide)
        {
            var d = point - feet; var side = 0.95f + Mathf.Min(speed, 14f) * 0.08f + wide; return d.x * d.x + d.z * d.z <= side * side && d.y > -0.5f - wide && d.y < 2.4f + wide;
        }
        /// <summary>Seconds between two shots at best.</summary>
        public static float Pace(WeaponDef w, DamageType type) => type == DamageType.Melee ? 0.4f : type == DamageType.Explosion || !w ? 0.3f : w.fireMode is FireMode.Bolt or FireMode.Pump ? Mathf.Max(w.rechamberTime, w.ShotInterval) : w.ShotInterval;
        /// <summary>Bodies one bullet can pass, times pellets; everybody near a blast.</summary>
        public static int Hits(WeaponDef w, DamageType type) => type switch { DamageType.Bullet when w => Mathf.Max(1, w.pellets) * (w.maxPierce + 1), DamageType.Melee => 1, _ => 24 };
    }

    /// <summary>Counts the shots of one person: not faster than the gun, with room for a late packet that brings several at once.</summary>
    public sealed class ShotPace
    {
        sealed class Gun { public double At; public float Left; } struct Seen { public int Shot, Hits; }
        readonly Dictionary<int, Gun> _guns = new(); readonly Seen[] _seen = new Seen[16]; int _head;
        /// <summary>May this shot hit once more?</summary>
        public bool Allow(int gun, int shot, float pace, int hits, double now)
        {
            for (var i = 0; i < _seen.Length; i++) if (_seen[i].Hits > 0 && _seen[i].Shot == shot) return _seen[i].Hits++ < hits;
            pace = Mathf.Max(0.02f, pace); var room = 3f + 0.6f / pace; if (!_guns.TryGetValue(gun, out var g)) _guns[gun] = g = new Gun { Left = room }; else g.Left = Mathf.Min(room, g.Left + (float)(now - g.At) * 1.2f / pace); g.At = now;
            if (g.Left < 1f) return false; g.Left -= 1f; _seen[_head] = new Seen { Shot = shot, Hits = 1 }; _head = (_head + 1) % _seen.Length; return true;
        }
    }
}
