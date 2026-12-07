using UnityEngine;

namespace KinkedFury.Controller
{
    public enum PlayerAnimState { Idle, Run, Jump, Rise, Fall, Landing, Hurt, Dead }

    /// <summary>
    /// Chooses which animation the player should be playing from what the controller is doing. Plain C# with no
    /// scene dependencies so every transition is unit tested.
    ///
    /// Ground: idle or run by horizontal speed. Leaving the ground upward plays the one-shot jump frames, then the
    /// rise loop; leaving it any other way, or passing the top of the jump, plays the fall loop. Touching down plays
    /// the one-shot landing frames, which never delay movement: starting to move cuts them short.
    /// Being hurt or dead overrides all of that: dead wins over hurt, and both win over movement. The hurt pose
    /// lasts as long as the player is hurt; death stays until the player is alive again.
    /// </summary>
    public class PlayerAnimationLogic
    {
        private readonly float jumpDuration;
        private readonly float landingDuration;
        private readonly float moveThreshold;
        private readonly float verticalThreshold;

        public PlayerAnimState State { get; private set; } = PlayerAnimState.Idle;

        /// <summary>Seconds spent in the current state.</summary>
        public float TimeInState { get; private set; }

        /// <param name="jumpDuration">Length of the one-shot jump animation, in seconds.</param>
        /// <param name="landingDuration">Length of the one-shot landing animation, in seconds.</param>
        /// <param name="moveThreshold">Horizontal speed above which the player counts as running.</param>
        /// <param name="verticalThreshold">Vertical speed above which the player counts as rising, and below the
        /// negative of which as falling. Between the two (near the top of a jump) the current air state continues.</param>
        public PlayerAnimationLogic(float jumpDuration, float landingDuration, float moveThreshold = 0.1f, float verticalThreshold = 0.5f)
        {
            this.jumpDuration = Mathf.Max(jumpDuration, 0f);
            this.landingDuration = Mathf.Max(landingDuration, 0f);
            this.moveThreshold = moveThreshold;
            this.verticalThreshold = verticalThreshold;
        }

        public static bool IsAirState(PlayerAnimState state)
        {
            return state == PlayerAnimState.Jump || state == PlayerAnimState.Rise || state == PlayerAnimState.Fall;
        }

        /// <summary>Advances the clock and picks the state for this frame.</summary>
        public void Tick(float deltaTime, bool grounded, float velocityX, float velocityY, bool hurt = false, bool dead = false)
        {
            TimeInState += deltaTime;

            if (dead || hurt)
            {
                SetState(dead ? PlayerAnimState.Dead : PlayerAnimState.Hurt);
                return;
            }

            // Rising counts as airborne even while the ground check still reports contact on the launch frame.
            bool rising = velocityY > verticalThreshold;
            bool falling = velocityY < -verticalThreshold;
            bool airborne = !grounded || rising;
            bool moving = Mathf.Abs(velocityX) > moveThreshold;

            PlayerAnimState next = State;
            if (airborne)
            {
                if (!IsAirState(State))
                {
                    next = rising ? PlayerAnimState.Jump : PlayerAnimState.Fall; // just left the ground
                }
                else if (State == PlayerAnimState.Fall)
                {
                    if (rising) next = PlayerAnimState.Jump; // launched again while falling
                }
                else if (falling)
                {
                    next = PlayerAnimState.Fall; // passed the top of the jump
                }
                else if (State == PlayerAnimState.Jump && TimeInState >= jumpDuration)
                {
                    next = PlayerAnimState.Rise;
                }
            }
            else if (IsAirState(State))
            {
                next = PlayerAnimState.Landing;
            }
            else if (State == PlayerAnimState.Landing)
            {
                if (moving) next = PlayerAnimState.Run;
                else if (TimeInState >= landingDuration) next = PlayerAnimState.Idle;
            }
            else
            {
                next = moving ? PlayerAnimState.Run : PlayerAnimState.Idle;
            }

            SetState(next);
        }

        private void SetState(PlayerAnimState next)
        {
            if (next == State) return;
            State = next;
            TimeInState = 0f;
        }

        /// <summary>
        /// Index of the arm pose to show during a whip swing. The first <paramref name="extendFrames"/> frames play
        /// across the extension and the last of them is held while the whip stays out; the remaining frames play
        /// across the retraction.
        /// </summary>
        public static int WhipFrameIndex(SwingPhase phase, float progress, int frameCount, int extendFrames)
        {
            if (frameCount <= 0) return 0;
            extendFrames = Mathf.Clamp(extendFrames, 1, frameCount);
            int retractFrames = frameCount - extendFrames;
            progress = Mathf.Clamp01(progress);
            switch (phase)
            {
                case SwingPhase.Extending:
                    return Mathf.Min(Mathf.FloorToInt(progress * extendFrames), extendFrames - 1);
                case SwingPhase.Retracting:
                    if (retractFrames == 0) return extendFrames - 1;
                    return extendFrames + Mathf.Min(Mathf.FloorToInt(progress * retractFrames), retractFrames - 1);
                default: // holding, or no swing: the fully extended pose
                    return extendFrames - 1;
            }
        }

        /// <summary>
        /// Index of the frame to show <paramref name="time"/> seconds into an animation. Looping animations wrap;
        /// one-shot animations hold their last frame.
        /// </summary>
        public static int FrameIndex(float time, float framesPerSecond, int frameCount, bool loop)
        {
            if (frameCount <= 0) return 0;
            int frame = Mathf.FloorToInt(Mathf.Max(time, 0f) * Mathf.Max(framesPerSecond, 0f));
            return loop ? frame % frameCount : Mathf.Min(frame, frameCount - 1);
        }
    }
}
