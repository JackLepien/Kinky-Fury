using KinkedFury.Animation;
using KinkedFury.Controller;
using UnityEngine;

namespace KinkedFury.Enemies
{
    [RequireComponent(typeof(SpriteClipPlayer), typeof(EnemyHealth))]
    public class StationaryWizard : MonoBehaviour
    {
        private const string Idle = "idle";
        private const string Attack = "attack1";
        private const string Hurt = "hurt";

        [SerializeField] private WizardProjectile projectilePrefab;
        [SerializeField, Min(0f)] private float attackRange = 12f;
        [SerializeField, Min(0f)] private float attackInterval = 1.5f;
        [Tooltip("Attack 1 frame on which the projectile leaves, counting from 1.")]
        [SerializeField, Min(1)] private int releaseFrame = 4;
        [SerializeField] private Vector2 muzzleOffset = new Vector2(1.65f, 1.4f);

        private SpriteClipPlayer clips;
        private EnemyHealth health;
        private PlayerHealth target;
        private float cooldown;
        private bool facingRight = true;
        private bool released;

        private void Awake()
        {
            clips = GetComponent<SpriteClipPlayer>();
            health = GetComponent<EnemyHealth>();
            cooldown = attackInterval;
        }

        private void OnEnable() => clips.Finished += OnClipFinished;
        private void OnDisable() => clips.Finished -= OnClipFinished;

        private void Start() => target = FindFirstObjectByType<PlayerHealth>();

        private void Update()
        {
            if (health.IsDead || clips.CurrentClip != Idle) return;
            cooldown -= Time.deltaTime;
            if (target == null || target.IsDead || projectilePrefab == null) return;

            Vector2 offset = target.transform.position - transform.position;
            if (offset.sqrMagnitude > attackRange * attackRange) return;
            FaceTarget(offset.x);
            if (cooldown > 0f) return;

            released = false;
            clips.Play(Attack);
        }

        private void LateUpdate()
        {
            if (!health.IsDead && clips.CurrentClip == Attack && clips.CurrentFrameIndex >= releaseFrame - 1)
                ReleaseProjectile();
        }

        private void OnClipFinished(string clip)
        {
            if (health.IsDead || (clip != Attack && clip != Hurt)) return;

            // The animation can finish before Update observes the release frame during a long frame.
            if (clip == Attack) ReleaseProjectile();
            cooldown = attackInterval;
            clips.Play(Idle);
        }

        private void ReleaseProjectile()
        {
            if (released || projectilePrefab == null || target == null || target.IsDead) return;
            released = true;

            Vector2 origin = transform.position;
            Vector2 targetPosition = target.transform.position;
            float horizontalDistance = targetPosition.x - origin.x;
            FaceTarget(horizontalDistance);

            float facingSign = facingRight ? 1f : -1f;
            // Start closer to the wizard when the player is inside the usual muzzle offset.
            float muzzleX = Mathf.Min(Mathf.Abs(muzzleOffset.x), Mathf.Abs(horizontalDistance) * 0.5f);
            Vector2 position = origin + new Vector2(muzzleX * facingSign, muzzleOffset.y);
            Vector2 direction = targetPosition - position;
            if (direction == Vector2.zero) direction = Vector2.right * facingSign;

            var projectile = Instantiate(projectilePrefab, position, Quaternion.identity);
            projectile.Launch(direction, health);
        }

        private void FaceTarget(float horizontalDistance)
        {
            if (horizontalDistance != 0f) facingRight = horizontalDistance > 0f;
            clips.Face(facingRight);
        }
    }
}
