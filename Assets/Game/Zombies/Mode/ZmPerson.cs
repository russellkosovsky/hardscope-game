using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// One of the one to four people of a night: the body, the purse, the tonics, the forged guns, whether they are down, and where the dead find them.
    /// ZombiesMode.Me is the one whose screen this is; ZombiesMode.People are all of them. Alone they are the same one person.
    /// </summary>
    public sealed class ZmPerson
    {
        readonly ZombiesMode _mode;
        public ZmPerson(ZombiesMode mode, bool mine) { _mode = mode; Mine = mine; Perks = new ZmPerks(mode, this); }

        /// <summary>This Mac's own player: the only one whose money, tonics and news are on this screen.</summary>
        public readonly bool Mine;
        public Actor Actor;
        /// <summary>The hands. For a friend on another Mac: a stand-in of the wire's that passes on what is put into them and knows what they hold. Null where nobody can say.</summary>
        public IPlayer Player;
        /// <summary>The seat, 1 to 4, as Actor.NetId; 0 alone.</summary>
        public ushort Id => Actor ? Actor.NetId : (ushort)0;

        /// <summary>What hurts them is worked out on this Mac: its own player, and everybody as long as there is no wire (tests).</summary>
        public bool Here => Mine || _mode.Wire == null;
        /// <summary>News for their eyes only.</summary>
        public void Tell(string title, string line, AnnounceKind kind) { if (Mine) GameEvents.Announce(title, line, kind); else _mode.Wire?.Tell(this, title, line, kind); }
        /// <summary>The sound of "no".</summary>
        public void Deny() { if (Mine) Services.Audio.Play2D(Cues.UiDeny); else _mode.Wire?.Denied(this); }

        // ---- the purse ----
        public int Points;
        public int Score => Actor ? Actor.Stats.Score : 0;
        /// <summary>Earned with boards this round.</summary>
        public int RepairPaid;

        // ---- guns and tonics ----
        public readonly ZmPerks Perks;
        /// <summary>Weapon ids they have had forged, for ammo prices.</summary>
        public readonly HashSet<string> Forged = new();
        /// <summary>The effect of those that were in it twice.</summary>
        public readonly Dictionary<string, Temper> Tempered = new();
        /// <summary>How often their gun of this kind has been in the Forge: 0, 1, 2.</summary>
        public int StepOf(string gun) => Tempered.ContainsKey(gun) ? 2 : Forged.Contains(gun) ? 1 : 0;

        /// <summary>They carry it, or it lies in the Forge and waits for them.</summary>
        public bool Owns(string gun) { if (Has(gun)) return true; foreach (var f in _mode.Forges) if (f.Owner == this && f.Inside && f.Inside.id == gun) return true; return false; }
        public bool Has(string gun) => Player != null && Player.HasWeapon(gun);
        /// <summary>A gun fresh from a wall or the crate.</summary>
        public void GivePlain(WeaponDef gun) { Forged.Remove(gun.id); Tempered.Remove(gun.id); Player?.GiveWeapon(gun); }
        /// <summary>Grenades in the pocket. For a friend on another Mac the wire keeps count.</summary>
        public int Frags { get => Mine ? HudState.LethalCount : _frags; set => _frags = value; } int _frags = 2;

        // ---- life ----
        /// <summary>On the floor: still looking and shooting, but the dead leave them alone.</summary>
        public bool Down;
        /// <summary>Down, but Second Wind will get them up: nobody has to help.</summary>
        public bool Wind;
        /// <summary>Who kneels beside them and helps them up right now, or null. Lifted climbs meanwhile on every Mac.</summary>
        public ZmPerson Lifter;
        /// <summary>Not picked up in time: gone until the next round. Never alone.</summary>
        public bool Out;
        /// <summary>Time.time at which somebody who is down is out, and how far a friend has got them up, 0 to 1. Never alone.</summary>
        public float OutAt, Lifted;
        /// <summary>Alive, on their feet and worth hunting.</summary>
        public bool Up => _mode.Phase == MatchPhase.Playing && Actor && Actor.IsAlive && !Down && !Out;

        // ---- where they are ----
        /// <summary>Where their feet are on the NavMesh; the last good place while they are in the air or on furniture.</summary>
        public Vector3 Ground;
        /// <summary>How far they stand from the nearest floor the undead can walk on, on top of a table for example. They reach that much further, so no furniture is a safe place.</summary>
        public float Perch;
        /// <summary>The part of the map they are in, "" where the map has not said (ZmSheet.areas).</summary>
        public string Zone = "";
        /// <summary>How fast they still walk: 1, less in gas or roots. Until when.</summary>
        public float Slow = 1f, SlowUntil;
    }
}
