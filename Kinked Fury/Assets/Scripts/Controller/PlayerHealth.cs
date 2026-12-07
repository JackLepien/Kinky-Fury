using System;
using KinkedFury.Whip;
using UnityEngine;

namespace KinkedFury.Controller
{
    /// <summary>
    /// The player's health. Taking a damaging hit plays the hurt animation for a moment, during which further
    /// hits are ignored (a short grace period, so one touch cannot drain everything); running out of health
    /// plays the death animation, stops the player moving and swinging the whip, and raises <see cref="Died"/>.
    ///
    /// Nothing damages the player yet: enemy attacks will call <see cref="TakeDamage"/>. Until then, the
    /// component's right-click menu in the Inspector (during Play mode) has test buttons for a hit, death and revive.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IPlayerStatus
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [Tooltip("Seconds the hurt pose shows after a hit, and during which more hits are ignored. " +
                 "Match the length of the hurt animation: its frames divided by Hurt Fps on the PlayerAnimator.")]
        [SerializeField, Min(0f)] private float hurtDuration = 0.75f;

        private float hurtTimer;

        public float MaxHealth => maxHealth;
        public float Health { get; private set; }
        public bool IsDead => Health <= 0f;
        public bool IsHurt => hurtTimer > 0f && !IsDead;

        /// <summary>Raised once when health reaches zero.</summary>
        public event Action Died;

        private void Awake() => Health = maxHealth;

        private void Update()
        {
            if (hurtTimer > 0f) hurtTimer -= Time.deltaTime;
        }

        /// <summary>
        /// Takes damage unless dead, already hurt (the grace period) or the amount is not positive.
        /// Returns true if the damage was taken, so the attacker knows whether the hit landed.
        /// </summary>
        public bool TakeDamage(float amount)
        {
            if (IsDead || IsHurt || amount <= 0f) return false;

            float remaining = Health - amount;
            if (remaining <= 0f)
            {
                Kill();
                return true;
            }
            Health = remaining;
            hurtTimer = hurtDuration;
            return true;
        }

        /// <summary>Kills the player outright, even during the grace period.</summary>
        public void Kill()
        {
            if (IsDead) return;
            Health = 0f;
            SetControlEnabled(false);
            Died?.Invoke();
        }

        /// <summary>Brings the player back at full health with control restored.</summary>
        public void Revive()
        {
            Health = maxHealth;
            hurtTimer = 0f;
            SetControlEnabled(true);
        }

        // Disabled scripts stop reading input; the body's sideways speed is cleared so a dead player does not slide.
        private void SetControlEnabled(bool enabled)
        {
            var controller = GetComponent<PlayerController>();
            if (controller != null) controller.enabled = enabled;
            var whip = GetComponent<WhipAttack>();
            if (whip != null) whip.enabled = enabled;

            var body = GetComponent<Rigidbody2D>();
            if (!enabled && body != null) body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        }

        [ContextMenu("Test: take 25 damage")]
        private void TestHit() => TakeDamage(25f);

        [ContextMenu("Test: die")]
        private void TestDie() => Kill();

        [ContextMenu("Test: revive")]
        private void TestRevive() => Revive();
    }
}
