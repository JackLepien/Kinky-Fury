using UnityEngine;

namespace KinkedFury.Controller
{
    /// <summary>
    /// Plain-C# jump rules (no scene dependencies, so they are unit testable): launch speed from a desired
    /// height, plus the forgiveness timers (coyote time and jump buffer) and the variable-height cut.
    /// </summary>
    public class JumpLogic
    {
        private readonly float coyoteTime;
        private readonly float bufferTime;
        private float timeSinceGrounded = float.MaxValue;
        private float timeSinceJumpPressed = float.MaxValue;
        private bool jumpedSinceGrounded;

        /// <param name="coyoteTime">Seconds after leaving a ledge during which a jump still works.</param>
        /// <param name="bufferTime">Seconds a jump press is remembered before landing.</param>
        public JumpLogic(float coyoteTime, float bufferTime)
        {
            this.coyoteTime = coyoteTime;
            this.bufferTime = bufferTime;
        }

        /// <summary>Launch speed (units/s) that reaches <paramref name="height"/> under constant gravity.</summary>
        public static float LaunchSpeed(float height, float gravity)
        {
            return Mathf.Sqrt(2f * Mathf.Max(0f, height) * Mathf.Abs(gravity));
        }

        /// <summary>
        /// Advances the timers by one step. Returns true on the step the character should launch.
        /// </summary>
        public bool Step(float deltaTime, bool grounded, bool jumpPressedThisStep)
        {
            if (grounded)
            {
                timeSinceGrounded = 0f;
                jumpedSinceGrounded = false;
            }
            else
            {
                timeSinceGrounded += deltaTime;
            }

            if (jumpPressedThisStep) timeSinceJumpPressed = 0f;
            else timeSinceJumpPressed += deltaTime;

            bool jumpWanted = timeSinceJumpPressed <= bufferTime;
            bool canJump = timeSinceGrounded <= coyoteTime && !jumpedSinceGrounded;
            if (!jumpWanted || !canJump) return false;

            // Consume both so one press cannot fire twice.
            timeSinceJumpPressed = float.MaxValue;
            jumpedSinceGrounded = true;
            return true;
        }

        /// <summary>
        /// Variable jump height: when the jump key is released while still rising, keep only
        /// <paramref name="cutFactor"/> of the upward speed. Falling speed is never changed.
        /// </summary>
        public static float CutRisingSpeed(float verticalSpeed, float cutFactor)
        {
            return verticalSpeed > 0f ? verticalSpeed * Mathf.Clamp01(cutFactor) : verticalSpeed;
        }
    }
}
