using UnityEngine;

namespace Hardscope
{
    /// <summary>Every number that shapes how the player moves. Metres and seconds. One asset: Assets/Game/Player/MovementTuning.asset.</summary>
    [CreateAssetMenu(menuName = "Hardscope/Movement Tuning")]
    public class MovementTuning : ScriptableObject
    {
        [Header("Speed")]
        public float run = 5.3f;
        public float strafe = 4.9f, backpedal = 4.6f, sprint = 7.4f, tacSprint = 8.8f, crouch = 2.9f, prone = 1.1f, downed = 0.8f;
        [Header("Ground")]
        [Tooltip("Seconds from standing to full speed, and from full speed to a stop")] public float accelTime = 0.09f;
        public float stopTime = 0.07f;
        [Tooltip("How fast speed above the current limit bleeds off, so slides and sprints carry into what follows")] public float overspeedDecel = 18f;
        public float maxSlope = 50f;
        public float stepHeight = 0.42f;
        [Header("Tactical sprint")]
        public float tacTime = 2.5f;
        public float tacRecharge = 4f, doubleTap = 0.3f;
        [Header("Jump")]
        public float jumpHeight = 1.05f;
        public float gravity = 21f, coyote = 0.09f, jumpBuffer = 0.11f, airAccel = 30f;
        [Tooltip("Ledges this far above the feet are stepped onto at the top of a jump")] public float airStep = 0.42f;
        [Header("Slide")]
        public float slideSpeed = 10f;
        public float slideEndSpeed = 4.5f, slideTime = 0.7f, slideCooldown = 0.35f, slideJumpCap = 9.5f;
        [Tooltip("1 = even braking, higher = holds its speed longer, then brakes harder")] public float slideEase = 1.5f;
        [Tooltip("Degrees per second")] public float slideSteer = 115f;
        [Header("Mantle and vault")]
        public float mantleMin = 0.43f;
        public float mantleMax = 1.9f, vaultMax = 1.1f, mantleFast = 0.35f, mantleSlow = 0.55f;
        [Header("Body")]
        public float radius = 0.3f;
        public float standHeight = 1.8f, crouchHeight = 1.15f, slideHeight = 0.95f, proneHeight = 0.66f;
        public float standEye = 1.64f, crouchEye = 1.02f, slideEye = 0.78f, proneEye = 0.36f;
        [Header("Falling")]
        [Tooltip("No damage below this drop, death at the second")] public float safeFall = 4f;
        public float deadlyFall = 11f;

        public float JumpVelocity => Mathf.Sqrt(2f * gravity * jumpHeight);
        public float Height(Stance s, bool sliding) => sliding ? slideHeight : s switch { Stance.Crouch => crouchHeight, Stance.Prone => proneHeight, _ => standHeight };
        public float Eye(Stance s, bool sliding) => sliding ? slideEye : s switch { Stance.Crouch => crouchEye, Stance.Prone => proneEye, _ => standEye };
    }
}
