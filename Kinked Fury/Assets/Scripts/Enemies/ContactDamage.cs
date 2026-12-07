using KinkedFury.Controller;
using UnityEngine;

namespace KinkedFury.Enemies
{
    /// <summary>
    /// An enemy's attack hitbox: the player takes damage while touching this trigger collider. Put it on a child
    /// of the enemy (so it moves with it) with a trigger collider a little bigger than the body. The player's own
    /// grace period after a hit (PlayerHealth) stops one touch from draining everything. Switched off with the
    /// rest of the enemy's colliders when it dies.
    ///
    /// When a touch actually costs the player health, the player is flung gently away from the enemy and loses
    /// control briefly, and the enemy pauses before carrying on with its patrol.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ContactDamage : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float damage = 10f;

        [Header("Knockback (the player)")]
        [Tooltip("Sideways speed, in world units per second, away from the enemy.")]
        [SerializeField, Min(0f)] private float knockbackSpeed = 5f;
        [Tooltip("Upward speed of the hop, in world units per second. The player's jump launches at about 9.")]
        [SerializeField, Min(0f)] private float knockbackLift = 3f;
        [Tooltip("Seconds the player cannot steer or jump, so the push is felt.")]
        [SerializeField, Min(0f)] private float controlLockSeconds = 0.3f;

        [Header("Enemy reaction")]
        [Tooltip("Seconds the enemy stands still after hurting the player, before resuming its patrol.")]
        [SerializeField, Min(0f)] private float pauseSeconds = 0.6f;

        // New components start with a trigger collider; an existing non-trigger collider is left to the user.
        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || !health.TakeDamage(damage)) return;

            // The hit landed: push the player away and give the enemy a moment.
            var enemy = GetComponentInParent<EnemyPatrol>();
            if (enemy != null) enemy.Pause(pauseSeconds);

            var player = health.GetComponent<PlayerController>();
            if (player != null && !health.IsDead)
            {
                float away = health.transform.position.x >= transform.position.x ? 1f : -1f;
                player.Knockback(new Vector2(away * knockbackSpeed, knockbackLift), controlLockSeconds);
            }
        }
    }
}
