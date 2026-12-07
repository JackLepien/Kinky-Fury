using UnityEngine;
using UnityEngine.InputSystem;

namespace KinkedFury.Controller
{
    /// <summary>
    /// Rigidbody2D platformer controller: A/D move, W jumps (hold for a higher jump, tap for a hop).
    /// S is reserved for future use. Horizontal speed is set directly (instant response, full air control)
    /// and gravity/jump height are tuned in the Inspector in world units.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour, IPlayerMotion
    {
        [Header("Movement")]
        [Tooltip("Horizontal speed in world units per second.")]
        [SerializeField] private float moveSpeed = 7f;

        [Header("Jump")]
        [Tooltip("Height in world units reached when W is held for the whole jump.")]
        [SerializeField] private float jumpHeight = 2.75f;
        [Tooltip("Fraction of upward speed kept when W is released early. Lower = shorter tap hops.")]
        [Range(0f, 1f)]
        [SerializeField] private float releaseCutFactor = 0.4f;
        [Tooltip("Gravity multiplier while rising. Above 1 makes the rise snappier (reaches the apex sooner); " +
                 "the launch speed is raised to match, so Jump Height stays the same. 1 = floaty baseline.")]
        [Min(0.1f)]
        [SerializeField] private float riseGravityMultiplier = 1.4f;
        [Tooltip("Gravity multiplier while falling. Above 1 makes the fall snappier than the rise.")]
        [SerializeField] private float fallGravityMultiplier = 1.6f;
        [Tooltip("Seconds after walking off a ledge during which a jump still works.")]
        [SerializeField] private float coyoteTime = 0.08f;
        [Tooltip("Seconds a jump press is remembered if pressed just before landing.")]
        [SerializeField] private float jumpBufferTime = 0.1f;

        [Header("Ground check")]
        [Tooltip("How far below the feet to look for ground, in world units.")]
        [SerializeField] private float groundCheckDistance = 0.05f;
        [Tooltip("Surfaces whose normal points up at least this much count as ground (1 = flat only).")]
        [Range(0f, 1f)]
        [SerializeField] private float minGroundNormalY = 0.7f;

        /// <summary>1 = facing right, -1 = facing left. Keeps its last value while standing still.</summary>
        public int Facing { get; private set; } = 1;
        public bool IsGrounded { get; private set; }

        /// <summary>True while a knockback is taking away control (see <see cref="Knockback"/>).</summary>
        public bool IsKnockedBack => knockbackTimer > 0f;

        /// <summary>Current velocity of the physics body, in world units per second.</summary>
        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;

        private Rigidbody2D body;
        private BoxCollider2D box;
        private JumpLogic jump;
        private float baseGravityScale;
        private float moveInput;
        private float knockbackTimer;
        private float knockbackVelocityX;
        private bool jumpPressedSinceLastStep;
        private bool jumpReleasedSinceLastStep;
        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
        private ContactFilter2D groundFilter;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            baseGravityScale = body.gravityScale;

            // Zero friction so holding a direction against a wall does not make the player stick to it.
            if (box.sharedMaterial == null)
            {
                box.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
            }

            groundFilter = new ContactFilter2D { useTriggers = false };
            groundFilter.SetLayerMask(Physics2D.AllLayers);
            jump = new JumpLogic(coyoteTime, jumpBufferTime);
        }

        // Input is read every frame; the physics step consumes it (a press must not be lost between steps).
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            moveInput = 0f;
            if (keyboard.dKey.isPressed) moveInput += 1f;
            if (keyboard.aKey.isPressed) moveInput -= 1f;
            if (moveInput != 0f) Facing = moveInput > 0f ? 1 : -1;

            if (keyboard.wKey.wasPressedThisFrame) jumpPressedSinceLastStep = true;
            if (keyboard.wKey.wasReleasedThisFrame) jumpReleasedSinceLastStep = true;
        }

        /// <summary>
        /// Flings the player: sets the sideways speed and gives the vertical speed a lift, then takes away walking
        /// and jumping for <paramref name="controlLockSeconds"/> so the push is felt before control returns.
        /// </summary>
        public void Knockback(Vector2 velocity, float controlLockSeconds)
        {
            knockbackVelocityX = velocity.x;
            knockbackTimer = Mathf.Max(controlLockSeconds, 0f);
            body.linearVelocity = new Vector2(velocity.x, Mathf.Max(velocity.y, body.linearVelocity.y));
        }

        private void FixedUpdate()
        {
            IsGrounded = CheckGrounded();

            Vector2 velocity = body.linearVelocity;
            velocity.x = moveInput * moveSpeed;
            if (knockbackTimer > 0f)
            {
                velocity.x = knockbackVelocityX;
                knockbackTimer -= Time.fixedDeltaTime;
                jumpPressedSinceLastStep = false; // no jumping out of a knockback
            }

            if (jump.Step(Time.fixedDeltaTime, IsGrounded, jumpPressedSinceLastStep))
            {
                // Must use the same gravity the rise will actually experience, or the height would drift.
                float gravity = Mathf.Abs(Physics2D.gravity.y) * baseGravityScale * riseGravityMultiplier;
                velocity.y = JumpLogic.LaunchSpeed(jumpHeight, gravity);
            }
            jumpPressedSinceLastStep = false;

            // Cut once, on the release edge (cutting every step while not held would compound).
            if (jumpReleasedSinceLastStep) velocity.y = JumpLogic.CutRisingSpeed(velocity.y, releaseCutFactor);
            jumpReleasedSinceLastStep = false;

            body.gravityScale = baseGravityScale * (velocity.y < 0f ? fallGravityMultiplier : riseGravityMultiplier);
            body.linearVelocity = velocity;
        }

        // Collider2D.Cast excludes the caster itself, so no layer setup is needed.
        private bool CheckGrounded()
        {
            int count = box.Cast(Vector2.down, groundFilter, groundHits, groundCheckDistance);
            for (int i = 0; i < count; i++)
            {
                if (groundHits[i].normal.y >= minGroundNormalY) return true;
            }
            return false;
        }
    }
}
