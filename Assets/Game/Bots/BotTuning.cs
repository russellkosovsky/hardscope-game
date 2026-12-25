using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>How well one difficulty sees, aims and fights. Seconds, metres, degrees. Chances are 0-1.</summary>
    [Serializable]
    public class BotSkill
    {
        [Header("Eyes and ears")]
        [Tooltip("From seeing a clear target straight ahead to starting to act on it")] public float reaction = 0.42f;
        public float reactionSpread = 0.2f;
        [Tooltip("No bullet leaves for an enemy sooner than this after it comes into view, whatever the weapon")] public float firstDamage = 0.35f;
        public float sightRange = 95f;
        public float fieldOfView = 130f;
        [Tooltip("Scales how far weapons and footsteps carry")] public float hearing = 1f;
        [Tooltip("How long a lost enemy is remembered")] public float memory = 7f;
        [Tooltip("How old the picture of a moving target is. Direction changes fool the bot for this long")] public float latency = 0.18f;

        [Header("Hands")]
        [Tooltip("Speed of the aim spring in Hz")] public float aimFrequency = 2.6f;
        [Tooltip("Below 1 the crosshair overshoots and settles")] public float aimDamping = 0.65f;
        public float maxTurnRate = 460f;
        [Tooltip("Wander of the crosshair around a still target")] public float aimError = 1f;
        [Tooltip("Extra wander per degree per second the target moves across the view")] public float trackingError = 0.05f;
        [Tooltip("Share of the recoil pulled back down")] public float recoilControl = 0.5f;
        [Tooltip("Chance to go for the head when the target is close or still")] public float headshots = 0.1f;

        [Header("Discipline")]
        [Tooltip("Wait between bursts")] public Vector2 burstPause = new(0.2f, 0.45f);
        [Tooltip("Wait between a sniper's shots on top of the bolt")] public Vector2 sniperPause = new(0.3f, 0.8f);
        [Tooltip("Chance to scope in, fire and scope out rather than hold the scope")] public float quickscope = 0.4f;
        public float aggression = 0.5f;

        [Header("Moves")]
        [Tooltip("Chance to keep moving in a gunfight instead of standing to shoot")] public float strafe = 0.7f;
        [Tooltip("Share of full strafe speed used in a gunfight. Low is easier to track")] public float strafeSpeed = 0.8f;
        [Tooltip("Seconds between changes of direction. Long is readable, short is a jittery veteran")] public Vector2 strafeTime = new(0.6f, 1.2f);
        public float jumpShot = 0.1f, dropShot = 0.05f, slide = 0.25f;
        [Tooltip("Average seconds between grenades when there is something to throw at")] public float grenadeEvery = 14f;
    }

    /// <summary>All four difficulties. One asset at Resources/BotTuning; the defaults here are the shipped numbers.</summary>
    [CreateAssetMenu(menuName = "Hardscope/Bot Tuning")]
    public class BotTuning : ScriptableObject
    {
        // Written for a player on a trackpad, measured with PadDuel (scripted fingers with the owner's first-evening numbers, one bot, sniper and rifle): a first-timer beats Recruit two to one,
        // average hands are even with Regular, practised ones with Hardened, and Veteran beats those.
        // They stand up, cross lanes and hold a peek a beat too long, so there is always a shot to take.
        public BotSkill recruit = new()
        {
            reaction = 0.95f, firstDamage = 0.35f, sightRange = 75, fieldOfView = 84f, hearing = 0.65f, memory = 4.5f, latency = 0.26f, aimFrequency = 1.6f, aimDamping = 0.55f, maxTurnRate = 280, aimError = 2.0f, trackingError = 0.06f, recoilControl = 0.2f, headshots = 0f,
            burstPause = new(0.7f, 1.4f), sniperPause = new(1f, 2f), quickscope = 0.1f, aggression = 0.35f, strafe = 0.22f, strafeSpeed = 0.5f, strafeTime = new(0.9f, 1.8f), jumpShot = 0f, dropShot = 0f, slide = 0.05f, grenadeEvery = 26
        };
        public BotSkill regular = new()
        {
            reaction = 0.54f, firstDamage = 0.35f, sightRange = 90, fieldOfView = 88f, hearing = 0.75f, memory = 6.5f, latency = 0.16f, aimFrequency = 2.0f, aimDamping = 0.6f, maxTurnRate = 400, aimError = 0.85f, trackingError = 0.035f, recoilControl = 0.5f, headshots = 0.06f,
            burstPause = new(0.36f, 0.78f), sniperPause = new(0.7f, 1.4f), quickscope = 0.4f, aggression = 0.5f, strafe = 0.55f, strafeSpeed = 0.72f, strafeTime = new(0.65f, 1.3f), jumpShot = 0.04f, dropShot = 0.01f, slide = 0.2f, grenadeEvery = 19
        };
        public BotSkill hardened = new()
        {
            reaction = 0.28f, firstDamage = 0.25f, sightRange = 105, fieldOfView = 96f, hearing = 0.9f, memory = 8.5f, latency = 0.11f, aimFrequency = 3.0f, aimDamping = 0.66f, maxTurnRate = 580, aimError = 0.4f, trackingError = 0.016f, recoilControl = 0.7f, headshots = 0.16f,
            burstPause = new(0.16f, 0.37f), sniperPause = new(0.4f, 0.95f), quickscope = 0.65f, aggression = 0.62f, strafe = 0.8f, strafeSpeed = 0.9f, strafeTime = new(0.38f, 0.86f), jumpShot = 0.12f, dropShot = 0.06f, slide = 0.4f, grenadeEvery = 14
        };
        public BotSkill veteran = new()
        {
            reaction = 0.19f, firstDamage = 0.25f, sightRange = 120, fieldOfView = 115f, hearing = 1.1f, memory = 10f, latency = 0.085f, aimFrequency = 4.2f, aimDamping = 0.74f, maxTurnRate = 820, aimError = 0.3f, trackingError = 0.01f, recoilControl = 0.85f, headshots = 0.3f,
            burstPause = new(0.09f, 0.22f), sniperPause = new(0.1f, 0.4f), quickscope = 0.85f, aggression = 0.72f, strafe = 0.95f, strafeSpeed = 1f, strafeTime = new(0.3f, 0.75f), jumpShot = 0.26f, dropShot = 0.18f, slide = 0.55f, grenadeEvery = 10
        };

        public BotSkill For(BotDifficulty d) => d switch { BotDifficulty.Recruit => recruit, BotDifficulty.Hardened => hardened, BotDifficulty.Veteran => veteran, _ => regular };

        static BotTuning _i;
        /// <summary>-hsFreshTuning takes the numbers above instead of the asset: the finished game that Tools/app.py uses still holds an old asset.</summary>
        static bool Fresh => Array.IndexOf(Environment.GetCommandLineArgs(), "-hsFreshTuning") >= 0;
        public static BotTuning Instance => _i ? _i : !Fresh && (_i = Resources.Load<BotTuning>("BotTuning")) ? _i : _i = CreateInstance<BotTuning>();
    }
}
