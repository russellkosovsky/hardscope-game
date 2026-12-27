using UnityEngine;

namespace Hardscope
{
    /// <summary>What one of the dead begins to do; the bodies on the other Macs play the same.</summary>
    public enum ZmDeed : byte { Tear, Climb, Swing, Stagger, Swell, BreatheIn, Scream, Choke, Flare }

    /// <summary>What has happened to a thing that serves one person at a time or has steps: a machine, the crate, the Forge, a trap.</summary>
    public enum ZmStep : byte { Opened, Offers, Taken, Shut, Leaves, Arrives, Served, Working, Running }

    /// <summary>
    /// The friends of a night on their own Macs. ZombiesMode.Wire is null alone, and then nothing of this is ever called.
    /// The host decides everything in a night but whether a blow has landed: that is up to the Mac of whoever is struck. A guest's own mode only shows, and asks (Use, Lift).
    /// Shots, hits and deaths travel as in every match (NetCombat); this is what matches do not have. Things and ways in are named by ZombiesMode.NumberOf, which is the same on every Mac.
    /// </summary>
    public interface IZmWire
    {
        // ---- the host tells: the dead ----
        void Born(ZombieActor z, ZmSpawnPoint at);
        /// <summary>at: whom he swings at.</summary>
        void Did(ZombieActor z, ZmDeed what, ZmPerson at = null);
        void Lost(ZombieActor z, HitZone limb, in DamageInfo by);
        /// <summary>Taken out of the world without dying.</summary>
        void Gone(ZombieActor z);
        /// <summary>His hand comes down on somebody whose Mac is another one. That Mac looks whether it has landed.</summary>
        void Strikes(ZombieActor z, ZmPerson who, in DamageInfo blow);

        // ---- the host tells: the house ----
        void Board(ZmBarrier window, int board, bool nailed, float delay = 0f);
        void Opened(ZmGate gate, Vector3 from);
        /// <summary>detail: the gun, or whatever else the step is about.</summary>
        void Thing(ZmUsable thing, ZmStep step, ZmPerson who, string detail = null, int number = 0);
        void Dropped(ZmPowerUpToken what);
        void Collected(ZmPowerUpToken what, ZmPerson by);

        // ---- the host tells: the night ----
        void Round(int round, bool hounds);
        /// <summary>The last one of the round is down.</summary>
        void Calm();
        void Left(int zombies);
        /// <summary>Their purse has changed by so many points.</summary>
        void Purse(ZmPerson who, int by, string reason);
        /// <summary>Down, being lifted (Lifter), out, back or on their feet: as the person says now.</summary>
        void Life(ZmPerson who);
        void Over(int round);
        /// <summary>News, and the sound of "no", for one of them alone.</summary>
        void Tell(ZmPerson who, string title, string line, AnnounceKind kind);
        void Denied(ZmPerson who);

        // ---- a guest asks ----
        void Use(ZmUsable thing);
        /// <summary>My own player would have died of this blow (Actor.NetId of whoever struck, 0: nobody). They lie on the floor here already; the host answers with Life.</summary>
        void Fell(int by);
        /// <summary>Begins to hold the key beside a friend who is down (true), or lets go (false). The host counts the seconds.</summary>
        void Lift(ZmPerson friend, bool on);
    }
}
