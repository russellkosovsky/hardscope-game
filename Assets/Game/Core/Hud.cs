using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Everything the HUD draws about the player. Player code writes each frame, the HUD reads. No logic here.</summary>
    public static class HudState
    {
        // Player
        public static bool Visible, Alive; public static float Health, MaxHealth; public static Stance Stance; public static bool Sliding;
        public static WeaponDef Weapon, OtherWeapon; public static bool Upgraded; public static int Mag, MagSize, Reserve; public static bool Reloading; public static float ReloadProgress;
        /// <summary>Current cone half-angle in degrees; the crosshair opens to match the real spread.</summary>
        public static float SpreadDegrees; public static float AdsProgress; public static bool ScopeOverlay; public static Vector2 ScopeSway; public static float BreathLeft = 1f; public static float Zoom = 1f;
        public static LethalType Lethal; public static int LethalCount; public static TacticalType Tactical; public static int TacticalCount;
        public static float TacSprintLeft = 1f; public static bool TargetIsEnemy; public static string TargetName;
        // Interaction
        public static string Prompt; public static float PromptHold;
        public static float FlashAmount;
        // Zombies
        /// <summary>Above 0 while the player is knocked down: seconds until Second Wind gets them up. Never set for a real death.</summary>
        public static float DownedLeft;
        /// <summary>What brought the player down, in one short line, from the deadly blow until they are on their feet again. Null: nobody knows.</summary>
        public static string Fate;
        /// <summary>The boss who is here, with a bar of its own under the top edge; BossBeside: the second one, when two come together. Name null: none. Shield 0 to 1: how much of what protects it is left (0 = open). Marks: shares of its health where it changes.</summary>
        public static BossBar Boss, BossBeside; public struct BossBar { public string Name; public float Health, MaxHealth, Shield; public float[] Marks; }
        /// <summary>The Ember, the lantern as a weapon (key "tactical" in Zombies): below 0 the player has none, up to 1 it is gathering heat, 1 it is ready.</summary>
        public static float Ember = -1f;
        public static bool Zombies; /// <summary>This round's number does not come up in the middle: the hounds announce themselves.</summary>
        public static bool QuietRound; public static int Round, Points, ZombiesLeft; public static readonly List<string> Perks = new(); public static readonly List<ActivePowerUp> PowerUps = new();
        /// <summary>The friends in this night, without the player; empty alone. WithFriends stays true when the last of them has gone home: such a night has records of its own.</summary>
        public static readonly List<Mate> Mates = new(); public static bool WithFriends;
        /// <summary>The player lies there and only a friend can help. Lifted: how far one has got, 0 to 1, and who it is. Out: not helped in time, back when the next round begins; Watched: through whose eyes one sees until then.</summary>
        public static bool NeedsHelp, Out; public static float Lifted; public static string Helper, Watched;
        // Multiplayer
        public static int StreakKills; public static readonly List<StreakSlot> Streaks = new(); public static bool Recon; public static float RespawnIn; public static KillInfo? LastDeath; /// <summary>The player's own death is being shown again.</summary>
        public static bool KillCam; /// <summary>This shot belongs to the replay. While a kill cam runs, the shots of the match that goes on are neither seen nor heard (Quiet).</summary>
        public static bool Replaying; public static bool Quiet => KillCam && !Replaying; /// <summary>When the dead player last pressed fire, jump or use: they want to play on.</summary>
        public static float SkipAt = -9f;

        /// <summary>A friend in Zombies. Left: seconds until somebody who is down is out, Full: how many there were. Alone: they lie there and get up by themselves (Second Wind).</summary>
        public struct Mate { public Actor Body; public string Name; public int Points; public bool Down, Out, Alone; public float Left, Full, Lifted; }
        public struct ActivePowerUp { public string Id, Title; public float Left, Duration; }
        public struct StreakSlot { public string Id, Title; public int Needed; public bool Ready; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Visible = Alive = Sliding = Upgraded = Reloading = ScopeOverlay = TargetIsEnemy = Zombies = Recon = false; Health = MaxHealth = 100; Weapon = OtherWeapon = null;
            Mag = MagSize = Reserve = LethalCount = TacticalCount = Round = Points = ZombiesLeft = StreakKills = 0; SpreadDegrees = AdsProgress = ReloadProgress = FlashAmount = PromptHold = RespawnIn = DownedLeft = 0; Zoom = BreathLeft = TacSprintLeft = 1;
            Prompt = TargetName = Fate = null; Boss = BossBeside = default; Ember = -1f; Perks.Clear(); PowerUps.Clear(); Mates.Clear(); WithFriends = NeedsHelp = Out = false; Lifted = 0; Helper = Watched = null; Streaks.Clear(); LastDeath = null; KillCam = false; SkipAt = -9f;
        }
    }

    /// <summary>The running match as the HUD, scoreboard and bots see it. The active mode sets Match.Current.</summary>
    public interface IMatch
    {
        GameMode Mode { get; }
        MatchPhase Phase { get; }
        string ModeName { get; }
        float TimeLeft { get; }
        int ScoreLimit { get; }
        int ScoreOf(Team team);
        IReadOnlyList<Actor> Players { get; }
        IReadOnlyList<IObjective> Objectives { get; }
        string ResultTitle { get; }
        /// <summary>The player picked a class or asked to respawn now.</summary>
        void RequestSpawn(Loadout loadout);
    }
    public interface IObjective { string Label { get; } Vector3 Position { get; } Team Owner { get; } Team Capturing { get; } float Progress { get; } }
    public static class Match
    {
        public static IMatch Current;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Current = null;
    }
}
