using System;
using UnityEngine;

namespace Hardscope
{
    public struct DamageEvent { public Actor Victim; public DamageInfo Info; public bool Killed; }
    public struct ShotEvent { public Actor Shooter; public WeaponDef Weapon; public Vector3 Origin, Direction; public ShotFlags Flags; }
    public struct NoiseEvent { public Vector3 Position; public float Radius; public Actor Source; }
    public struct ScoreEvent { public Actor Actor; public int Points; public string Reason; }
    public struct MedalEvent { public Actor Actor; public string Id, Title; public int Points; }
    public struct AnnounceEvent { public string Title, Subtitle; public AnnounceKind Kind; /// <summary>How long it stays, for lines that have to be read; 0: as long as others of its kind.</summary>
        public float Seconds; }
    /// <summary>Something blew up. Ballistics.Explode raises it, just before the damage.</summary>
    public struct ExplosionEvent { public Vector3 Position; public float Radius; public Actor Source; public WeaponDef Weapon; }
    /// <summary>Things a place does that can be felt nearby. Whoever makes them happen raises them; TrapStart is answered by a TrapEnd at the same position. Strength is 0-1.</summary>
    public enum WorldMoment { PowerOn, TrapStart, TrapEnd, CrateOpen, CrateTick, CrateReady, CrateLeave, ForgeReady, PowerUp, HoundStrike, Nuke, NukeCountdown, PowerBank, RoundStroke }
    public struct MomentEvent { public WorldMoment Kind; public Vector3 Position; public float Strength; }
    public enum AnnounceKind { Info, Good, Bad, Round, Victory, Defeat, Streak }

    /// <summary>The game's nervous system. Raise from gameplay, listen from UI, audio, AI and modes. Unsubscribe in OnDisable.</summary>
    public static class GameEvents
    {
        public static event Action<DamageEvent> ActorDamaged;
        public static event Action<KillInfo> ActorKilled;
        public static event Action<ShotEvent> ShotFired;
        public static event Action<NoiseEvent> Noise;
        public static event Action<ScoreEvent> ScoreAwarded;
        public static event Action<MedalEvent> MedalEarned;
        public static event Action<AnnounceEvent> Announced;
        public static event Action<MatchPhase> PhaseChanged;
        public static event Action<ExplosionEvent> Exploded;
        public static event Action<MomentEvent> MomentHappened;
        public static event Action<ActEvent> Acted;

        public static void RaiseDamaged(in DamageEvent e) => ActorDamaged?.Invoke(e);
        public static void RaiseKilled(in KillInfo e) => ActorKilled?.Invoke(e);
        public static void RaiseShot(in ShotEvent e) => ShotFired?.Invoke(e);
        public static void RaiseNoise(in NoiseEvent e) => Noise?.Invoke(e);
        public static void RaiseScore(Actor a, int points, string reason) => ScoreAwarded?.Invoke(new ScoreEvent { Actor = a, Points = points, Reason = reason });
        public static void RaiseMedal(Actor a, string id, string title, int points) => MedalEarned?.Invoke(new MedalEvent { Actor = a, Id = id, Title = title, Points = points });
        public static void Announce(string title, string subtitle = "", AnnounceKind kind = AnnounceKind.Info, float seconds = 0f) => Announced?.Invoke(new AnnounceEvent { Title = title, Subtitle = subtitle, Kind = kind, Seconds = seconds });
        public static void RaisePhase(MatchPhase p) => PhaseChanged?.Invoke(p);
        public static void RaiseExploded(in ExplosionEvent e) => Exploded?.Invoke(e);
        public static void RaiseMoment(WorldMoment kind, Vector3 position, float strength = 1f) => MomentHappened?.Invoke(new MomentEvent { Kind = kind, Position = position, Strength = strength });

        public static void RaiseAct(in ActEvent e) => Acted?.Invoke(e);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { ActorDamaged = null; ActorKilled = null; ShotFired = null; Noise = null; ScoreAwarded = null; MedalEarned = null; Announced = null; PhaseChanged = null; Exploded = null; MomentHappened = null; Acted = null; }
    }
}
