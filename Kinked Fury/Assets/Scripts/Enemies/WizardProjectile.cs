using KinkedFury.Controller;
using UnityEngine;

namespace KinkedFury.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public class WizardProjectile : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float speed = 8f;
        [SerializeField, Min(0f)] private float damage = 15f;
        [SerializeField, Min(0.01f)] private float lifetime = 2f;

        private Rigidbody2D body;
        private SpriteRenderer visual;
        private EnemyHealth caster;
        private bool spent;
        private bool reflected;
        private float reflectedDamage;
        private float expiresAt = float.PositiveInfinity;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            visual = GetComponent<SpriteRenderer>();
        }

        public void Launch(Vector2 direction, EnemyHealth source = null)
        {
            caster = source;
            SetTravel(direction, speed);
        }

        public bool TryReflect(float whipBaseDamage)
        {
            if (spent || reflected) return false;

            Vector2 direction = -body.linearVelocity;
            if (caster != null && !caster.IsDead)
            {
                // Aim inside the hurtbox instead of at the wizard's feet on the platform.
                Collider2D hurtbox = caster.GetComponent<Collider2D>();
                Vector2 target = hurtbox != null ? hurtbox.bounds.center : caster.transform.position;
                Vector2 towardCaster = target - body.position;
                if (towardCaster != Vector2.zero) direction = towardCaster;
            }

            reflected = true;
            reflectedDamage = 2f * whipBaseDamage;
            SetTravel(direction, 2f * speed);
            return true;
        }

        private void SetTravel(Vector2 direction, float travelSpeed)
        {
            bool facesLeft = direction.x < 0f;
            visual.flipX = facesLeft;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, facesLeft ? angle - 180f : angle);
            body.linearVelocity = direction.normalized * travelSpeed;
            expiresAt = Time.time + lifetime;
        }

        private void Update()
        {
            if (Time.time >= expiresAt) Spend();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (spent || HandleEnemyContact(other) || reflected || other.isTrigger) return;

            PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
            if (player == null) return;

            player.TakeDamage(damage);
            Spend();
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            // A bolt may already be overlapping an enemy at the moment it changes sides.
            if (reflected && !spent) HandleEnemyContact(other);
        }

        private bool HandleEnemyContact(Collider2D other)
        {
            EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
            if (enemy == null) return false;

            if (reflected && enemy.TakeHit(reflectedDamage)) Spend();
            return true;
        }

        private void Spend()
        {
            spent = true;
            Destroy(gameObject);
        }
    }
}
