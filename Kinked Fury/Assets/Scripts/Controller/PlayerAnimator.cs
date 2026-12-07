using UnityEngine;

namespace KinkedFury.Controller
{
    /// <summary>
    /// Plays the hunter's sprite frames on the SpriteRenderer, choosing the animation from the player's motion
    /// (any IPlayerMotion on a parent, normally the PlayerController; see PlayerAnimationLogic) and flipping the
    /// sprite to match its facing.
    /// Frames are plain Sprite arrays and frame rates are Inspector values; there are no Animator assets.
    /// Put this on the visual child of the player, not on the physics root. Time-based, so it freezes while
    /// the game is paused (for example by the whip drawing menu).
    ///
    /// Whip swings: when an ISwingPose on a parent (WhipAttack) is swinging and the player is on the ground
    /// (idle or running), the arm-throw frames play in step with the whip's phases, and the Hand transform (where
    /// the whip starts) follows the fist. In the air the usual jump/rise/fall frames keep playing.
    /// </summary>
    public class PlayerAnimator : MonoBehaviour
    {
        [Header("References (found automatically if left empty)")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Frames")]
        [SerializeField] private Sprite[] idle;
        [SerializeField] private Sprite[] run;
        [Tooltip("One-shot. Plays after takeoff, so it never delays the jump itself.")]
        [SerializeField] private Sprite[] jump;
        [SerializeField] private Sprite[] rise;
        [SerializeField] private Sprite[] fall;
        [Tooltip("One-shot. Plays on touchdown and is cut short as soon as the player starts moving.")]
        [SerializeField] private Sprite[] landing;
        [Tooltip("Whip throw, in order. The first Whip Extend Frames play while the whip extends, the rest while it retracts.")]
        [SerializeField] private Sprite[] whip;
        [Tooltip("One-shot. The first frame is a white flash. Plays while the player is hurt (see PlayerHealth).")]
        [SerializeField] private Sprite[] hurt;
        [Tooltip("One-shot. Falls backwards and lies down; holds the last frame while the player is dead.")]
        [SerializeField] private Sprite[] death;

        [Header("Frame rates (frames per second)")]
        [SerializeField, Min(0.1f)] private float idleFps = 8f;
        [SerializeField, Min(0.1f)] private float runFps = 12f;
        [SerializeField, Min(0.1f)] private float jumpFps = 16f;
        [SerializeField, Min(0.1f)] private float riseFps = 10f;
        [SerializeField, Min(0.1f)] private float fallFps = 10f;
        [SerializeField, Min(0.1f)] private float landingFps = 16f;
        [Tooltip("The hurt animation should last about as long as Hurt Duration on PlayerHealth (frames / fps).")]
        [SerializeField, Min(0.1f)] private float hurtFps = 5.33f; // 4 frames over 0.75 s
        [SerializeField, Min(0.1f)] private float deathFps = 10f;

        [Header("Whip throw")]
        [Tooltip("How many of the whip frames play while the whip extends; the last of them is held while it stays out.")]
        [SerializeField, Min(1)] private int whipExtendFrames = 4;
        [Tooltip("Moved to the fist for each whip frame, so the whip starts from the hand. Offsets from the player root, facing right (WhipAttack mirrors them).")]
        [SerializeField] private Transform hand;
        [SerializeField] private Vector2[] whipHandOffsets;

        [Header("Thresholds (world units per second)")]
        [Tooltip("Horizontal speed above which the run animation plays.")]
        [SerializeField] private float moveThreshold = 0.1f;
        [Tooltip("Vertical speed beyond which the player counts as rising or falling.")]
        [SerializeField] private float verticalThreshold = 0.5f;

        private PlayerAnimationLogic logic;
        private IPlayerMotion motion;
        private ISwingPose swingPose;
        private IPlayerStatus status;
        private Vector3 restHandPosition;

        /// <summary>First idle frame: a neutral pose to show where the player is drawn statically (the drawing menu).</summary>
        public Sprite IdleSprite => idle != null && idle.Length > 0 ? idle[0] : null;

        public PlayerAnimState State => logic != null ? logic.State : PlayerAnimState.Idle;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            motion = GetComponentInParent<IPlayerMotion>();
            swingPose = GetComponentInParent<ISwingPose>(); // optional: without it there is no whip pose
            status = GetComponentInParent<IPlayerStatus>(); // optional: without it there is no hurt or death
            if (hand != null) restHandPosition = hand.localPosition;

            if (spriteRenderer == null || motion == null)
            {
                Debug.LogError("PlayerAnimator needs a SpriteRenderer on this object and an IPlayerMotion (such as PlayerController) on a parent.", this);
                enabled = false;
                return;
            }

            logic = new PlayerAnimationLogic(
                Duration(jump, jumpFps), Duration(landing, landingFps), moveThreshold, verticalThreshold);
            Show();
        }

        private void Update()
        {
            Vector2 velocity = motion.Velocity;
            logic.Tick(Time.deltaTime, motion.IsGrounded, velocity.x, velocity.y,
                status != null && status.IsHurt, status != null && status.IsDead);
            Show();
        }

        private void Show()
        {
            if (!ShowWhipPose())
            {
                Sprite[] frames = FramesFor(logic.State, out float fps, out bool loop);
                if (frames != null && frames.Length > 0)
                {
                    spriteRenderer.sprite = frames[PlayerAnimationLogic.FrameIndex(logic.TimeInState, fps, frames.Length, loop)];
                }
                if (hand != null) hand.localPosition = restHandPosition;
            }
            spriteRenderer.flipX = motion.Facing < 0;
        }

        /// <summary>Shows the arm-throw frame for the current swing phase. False if there is no swing to show.</summary>
        private bool ShowWhipPose()
        {
            bool onGround = logic.State == PlayerAnimState.Idle || logic.State == PlayerAnimState.Run;
            if (swingPose == null || swingPose.Phase == SwingPhase.None || !onGround || whip == null || whip.Length == 0)
            {
                return false;
            }

            int frame = PlayerAnimationLogic.WhipFrameIndex(swingPose.Phase, swingPose.PhaseProgress, whip.Length, whipExtendFrames);
            spriteRenderer.sprite = whip[frame];
            if (hand != null && whipHandOffsets != null && frame < whipHandOffsets.Length)
            {
                hand.localPosition = new Vector3(whipHandOffsets[frame].x, whipHandOffsets[frame].y, restHandPosition.z);
            }
            return true;
        }

        private Sprite[] FramesFor(PlayerAnimState state, out float fps, out bool loop)
        {
            switch (state)
            {
                case PlayerAnimState.Run: fps = runFps; loop = true; return run;
                case PlayerAnimState.Jump: fps = jumpFps; loop = false; return jump;
                case PlayerAnimState.Rise: fps = riseFps; loop = true; return rise;
                case PlayerAnimState.Fall: fps = fallFps; loop = true; return fall;
                case PlayerAnimState.Landing: fps = landingFps; loop = false; return landing;
                case PlayerAnimState.Hurt: fps = hurtFps; loop = false; return hurt;
                case PlayerAnimState.Dead: fps = deathFps; loop = false; return death;
                default: fps = idleFps; loop = true; return idle;
            }
        }

        private static float Duration(Sprite[] frames, float fps)
        {
            return frames == null || frames.Length == 0 ? 0f : frames.Length / Mathf.Max(fps, 0.1f);
        }
    }
}
