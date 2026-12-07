using System;
using KinkedFury.Animation;
using KinkedFury.Whip;
using UnityEngine;

namespace KinkedFury.Enemies
{
    /// <summary>
    /// An enemy's health. The whip finds it through <see cref="IDamageable"/> on any of the enemy's colliders,
    /// so the enemy's body collider is its hurtbox. A hit that does not kill plays the hurt animation while the
    /// enemy stands still; a killing hit switches off its hitbox and plays the death animation, then removes the
    /// enemy shortly after it ends. A walker's colliders and physics are switched off too, so it stays where it
    /// died. A flier can instead fall to the ground as it dies (Fall On Death), landing on a flattened collider.
    /// </summary>
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float maxHealth = 50f;
        [Tooltip("Clip played when hit and not killed, from the object's SpriteClipSet.")]
        [SerializeField] private string hurtClip = "hurt";
        [Tooltip("Clip played on death.")]
        [SerializeField] private string deathClip = "death";
        [Tooltip("Seconds the body stays after the death animation, before it is removed. 0 = removed at once.")]
        [SerializeField, Min(0f)] private float corpseSeconds = 1.5f;

        [Header("Falling death (fliers)")]
        [Tooltip("On death, drop to the ground under gravity instead of stopping where it is.")]
        [SerializeField] private bool fallOnDeath;
        [Tooltip("Gravity while falling, as a multiple of normal gravity.")]
        [SerializeField, Min(0f)] private float deathGravityScale = 1f;
        [Tooltip("The body collider while falling. The death art ends with the body lying below its pivot, so " +
                 "this is flat and low, letting the corpse lie on the floor instead of sinking into it.")]
        [SerializeField] private Vector2 deathColliderSize = new Vector2(1.4f, 0.3f);
        [SerializeField] private Vector2 deathColliderOffset = new Vector2(0f, -0.9f);

        public float MaxHealth => maxHealth;
        public float Health { get; private set; }
        public bool IsDead => Health <= 0f;

        /// <summary>Raised once, as the enemy dies.</summary>
        public event Action Died;

        private SpriteClipPlayer clips;
        private EnemyPatrol patrol;
        private Rigidbody2D body;

        private void Awake()
        {
            Health = maxHealth;
            clips = GetComponent<SpriteClipPlayer>();
            patrol = GetComponent<EnemyPatrol>();
            body = GetComponent<Rigidbody2D>();
        }

        private void OnEnable()
        {
            if (clips != null) clips.Finished += OnClipFinished;
        }

        private void OnDisable()
        {
            if (clips != null) clips.Finished -= OnClipFinished;
        }

        public bool TakeHit(float damage)
        {
            if (IsDead || damage <= 0f) return false;

            Health = Mathf.Max(Health - damage, 0f);
            if (IsDead) Die();
            else Hurt();
            return true;
        }

        private void Hurt()
        {
            SetMoving(false);
            // With no hurt animation to wait for, carry straight on.
            if (clips == null || !clips.Play(hurtClip, restart: true)) SetMoving(true);
        }

        private void Die()
        {
            SetMoving(false);
            // Triggers (the attack hitbox) always switch off. Solid colliders stay only for a falling death.
            foreach (Collider2D collider in GetComponentsInChildren<Collider2D>())
            {
                if (collider.isTrigger || !fallOnDeath) collider.enabled = false;
            }
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                if (fallOnDeath) StartFalling();
                else body.simulated = false; // the body stays where it fell
            }
            Died?.Invoke();

            if (clips == null || !clips.Play(deathClip, restart: true)) Remove();
        }

        private void StartFalling()
        {
            // The player and other enemies are already ignored by the patrol script, so only the level stops the fall.
            foreach (BoxCollider2D box in GetComponents<BoxCollider2D>())
            {
                if (box.isTrigger) continue;
                box.size = deathColliderSize;
                box.offset = deathColliderOffset;
                break;
            }
            body.gravityScale = deathGravityScale;
            body.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionX;
        }

        private void OnClipFinished(string clip)
        {
            if (IsDead) { if (clip == deathClip) Remove(); }
            else if (clip == hurtClip) SetMoving(true);
        }

        private void Remove() => Destroy(gameObject, corpseSeconds);

        private void SetMoving(bool moving)
        {
            if (patrol != null) patrol.CanMove = moving;
        }
    }
}
