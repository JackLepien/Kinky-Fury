using System;
using System.Collections.Generic;
using KinkedFury.Animation;
using KinkedFury.Controller;
using UnityEngine;

namespace KinkedFury.Enemies
{
    /// <summary>
    /// Walks (or flies) left and right, turning around when it meets a wall or another solid object, and
    /// optionally at the edge of a platform. It collides with the level but passes straight through the player
    /// and through other patrolling enemies: this is done by telling the physics engine to ignore those pairs,
    /// so no physics layers (a project setting) are needed.
    ///
    /// The Rigidbody2D decides the kind of mover: with gravity (a slime) it stays on the ground; with a gravity
    /// scale of 0 (a flying eye) it holds its height.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class EnemyPatrol : MonoBehaviour
    {
        [Tooltip("Horizontal speed in world units per second.")]
        [SerializeField, Min(0f)] private float moveSpeed = 2f;
        [SerializeField] private bool startFacingRight = true;
        [Tooltip("Turn around at the edge of a platform instead of walking off it. Leave off for fliers.")]
        [SerializeField] private bool turnAtLedges = true;
        [Tooltip("How far ahead, in world units, a wall counts as blocking.")]
        [SerializeField, Min(0.01f)] private float wallCheckDistance = 0.05f;
        [Tooltip("How far below the feet to look for ground ahead when turning at ledges.")]
        [SerializeField, Min(0.05f)] private float ledgeCheckDepth = 0.4f;
        [Tooltip("The animation clip to play while moving, from the object's SpriteClipSet.")]
        [SerializeField] private string moveClip = "walk";
        [Tooltip("The clip to play during a pause (after hitting the player). Leave empty to keep the move clip, " +
                 "for example a flier that keeps hovering.")]
        [SerializeField] private string idleClip = "";

        /// <summary>1 = moving right, -1 = moving left.</summary>
        public int Direction { get; private set; } = 1;

        /// <summary>
        /// Turn off to hold the enemy still and leave the animation alone (EnemyHealth does this while the enemy
        /// is hurt or dying).
        /// </summary>
        public bool CanMove { get; set; } = true;

        /// <summary>True during a timed pause, set by <see cref="Pause"/>.</summary>
        public bool IsPaused => Time.time < pausedUntil;

        /// <summary>
        /// Holds the enemy still for a moment, then lets it carry on exactly as before (same direction, same
        /// pattern). A pause already running is lengthened, never shortened.
        /// </summary>
        public void Pause(float seconds)
        {
            pausedUntil = Mathf.Max(pausedUntil, Time.time + seconds);
        }

        private static readonly List<EnemyPatrol> Active = new List<EnemyPatrol>();

        private float pausedUntil;
        private Rigidbody2D body;
        private Collider2D[] colliders;
        private SpriteClipPlayer clipPlayer;
        private ContactFilter2D filter;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            // Only solid colliders take part in blocking and in ignoring the player; trigger hitboxes do neither.
            colliders = Array.FindAll(GetComponentsInChildren<Collider2D>(), c => !c.isTrigger);
            clipPlayer = GetComponent<SpriteClipPlayer>();
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            // Zero friction so pressing against a wall does not make the enemy stick to it.
            if (colliders[0].sharedMaterial == null)
            {
                colliders[0].sharedMaterial = new PhysicsMaterial2D("EnemyNoFriction") { friction = 0f, bounciness = 0f };
            }

            filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(Physics2D.AllLayers);
            Direction = startFacingRight ? 1 : -1;
        }

        private void OnEnable()
        {
            foreach (EnemyPatrol other in Active) IgnoreEachOther(other.colliders);
            Active.Add(this);
        }

        private void OnDisable() => Active.Remove(this);

        private void Start()
        {
            foreach (PlayerController player in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                IgnoreEachOther(Array.FindAll(player.GetComponentsInChildren<Collider2D>(), c => !c.isTrigger));
            }
            UpdateAnimation();
        }

        private void IgnoreEachOther(Collider2D[] others)
        {
            foreach (Collider2D mine in colliders)
            {
                foreach (Collider2D theirs in others)
                {
                    if (mine != null && theirs != null) Physics2D.IgnoreCollision(mine, theirs, true);
                }
            }
        }

        private void FixedUpdate()
        {
            Vector2 velocity = body.linearVelocity;
            if (!CanMove || IsPaused)
            {
                velocity.x = 0f;
                if (body.gravityScale == 0f) velocity.y = 0f;
                body.linearVelocity = velocity;
                return;
            }

            if (WallAhead() || (turnAtLedges && !GroundAhead())) Direction = -Direction;
            velocity.x = Direction * moveSpeed;
            if (body.gravityScale == 0f) velocity.y = 0f; // a flier holds its height
            body.linearVelocity = velocity;
        }

        private void Update() => UpdateAnimation();

        private void UpdateAnimation()
        {
            if (clipPlayer == null || !CanMove) return;
            clipPlayer.Face(Direction > 0);
            bool idle = IsPaused && !string.IsNullOrEmpty(idleClip);
            clipPlayer.Play(idle ? idleClip : moveClip);
        }

        /// <summary>Whether something solid (not the player or another enemy) is right in front.</summary>
        private bool WallAhead()
        {
            int count = colliders[0].Cast(Vector2.right * Direction, filter, hits, wallCheckDistance);
            for (int i = 0; i < count; i++)
            {
                if (IsSolid(hits[i].collider) && Mathf.Abs(hits[i].normal.x) > 0.5f) return true;
            }
            return false;
        }

        /// <summary>Whether there is floor just ahead of the front foot.</summary>
        private bool GroundAhead()
        {
            Bounds bounds = colliders[0].bounds;
            var origin = new Vector2(bounds.center.x + Direction * (bounds.extents.x + 0.1f), bounds.min.y + 0.1f);
            int count = Physics2D.Raycast(origin, Vector2.down, filter, hits, ledgeCheckDepth + 0.1f);
            for (int i = 0; i < count; i++)
            {
                if (IsSolid(hits[i].collider) && hits[i].normal.y > 0.5f) return true;
            }
            return false;
        }

        private static bool IsSolid(Collider2D other)
        {
            return !other.isTrigger
                   && other.GetComponentInParent<EnemyPatrol>() == null
                   && other.GetComponentInParent<PlayerController>() == null;
        }
    }
}
