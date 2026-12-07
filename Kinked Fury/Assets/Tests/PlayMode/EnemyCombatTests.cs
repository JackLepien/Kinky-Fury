using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KinkedFury.Animation;
using KinkedFury.Controller;
using KinkedFury.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace KinkedFury.Tests
{
    /// <summary>
    /// Enemy health and hitboxes on real objects: the whip's damage interface, the hurt and death animations
    /// (with the enemy holding still), removal after death, and contact damage to the player.
    /// </summary>
    public class EnemyCombatTests
    {
        private readonly List<Object> made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in made) if (o != null) Object.Destroy(o);
            made.Clear();
        }

        private static void Field(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }

        private static SpriteClip Clip(string name, int frames, float fps, bool loop)
        {
            var sprites = new Sprite[frames];
            for (int i = 0; i < frames; i++)
            {
                sprites[i] = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                sprites[i].name = $"{name}_{i}";
            }
            return new SpriteClip { name = name, frames = sprites, framesPerSecond = fps, loop = loop };
        }

        /// <summary>A walking enemy with health, a hurt clip of 0.2 s and a death clip of 0.2 s. No ground: gravity is off.</summary>
        private EnemyHealth Enemy(float maxHealth, float corpseSeconds, out EnemyPatrol patrol, out Rigidbody2D body)
        {
            var set = ScriptableObject.CreateInstance<SpriteClipSet>();
            Field(set, "clips", new[]
            {
                Clip("walk", 2, 10f, true), Clip("hurt", 2, 10f, false), Clip("death", 2, 10f, false),
            });
            made.Add(set);

            var go = new GameObject("Enemy");
            go.SetActive(false); // so the fields are set before Awake runs
            made.Add(go);
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<BoxCollider2D>().size = Vector2.one;
            body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            var clipPlayer = go.AddComponent<SpriteClipPlayer>();
            Field(clipPlayer, "clips", set);
            Field(clipPlayer, "startClip", "walk");
            patrol = go.AddComponent<EnemyPatrol>();
            Field(patrol, "moveSpeed", 3f);
            Field(patrol, "turnAtLedges", false);
            var health = go.AddComponent<EnemyHealth>();
            Field(health, "maxHealth", maxHealth);
            Field(health, "corpseSeconds", corpseSeconds);
            go.SetActive(true);
            return health;
        }

        [UnityTest]
        public IEnumerator Hit_LowersHealth_ThroughTheWhipInterface()
        {
            EnemyHealth health = Enemy(50f, 0f, out _, out _);
            yield return null;

            ((KinkedFury.Whip.IDamageable)health).TakeHit(20f);
            Assert.AreEqual(30f, health.Health, 0.001f);
            Assert.IsFalse(health.IsDead);
        }

        [UnityTest]
        public IEnumerator Hit_PlaysHurt_HoldsStill_ThenWalksAgain()
        {
            EnemyHealth health = Enemy(50f, 0f, out EnemyPatrol patrol, out Rigidbody2D body);
            yield return new WaitForSeconds(0.1f);
            Assert.AreNotEqual(0f, body.linearVelocity.x, "setup: it is walking");

            health.TakeHit(10f);
            Assert.IsFalse(patrol.CanMove);
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(0f, body.linearVelocity.x, 0.001f, "stands still while hurt");
            Assert.AreEqual("hurt", health.GetComponent<SpriteClipPlayer>().CurrentClip, "and the walk animation does not take over");

            yield return new WaitForSeconds(0.4f); // the hurt clip lasts 0.2 s
            Assert.IsTrue(patrol.CanMove);
            Assert.AreEqual("walk", health.GetComponent<SpriteClipPlayer>().CurrentClip);
        }

        [UnityTest]
        public IEnumerator FatalHit_Dies_SwitchesOffColliders_AndRaisesDiedOnce()
        {
            EnemyHealth health = Enemy(30f, 5f, out _, out Rigidbody2D body);
            yield return null;
            int died = 0;
            health.Died += () => died++;

            health.TakeHit(100f);
            health.TakeHit(100f);

            Assert.IsTrue(health.IsDead);
            Assert.AreEqual(1, died);
            Assert.IsFalse(health.GetComponent<Collider2D>().enabled, "cannot be hit or touched any more");
            Assert.IsFalse(body.simulated);
            Assert.AreEqual("death", health.GetComponent<SpriteClipPlayer>().CurrentClip);
        }

        [UnityTest]
        public IEnumerator Flier_WithFallOnDeath_DropsToTheGround_AndLiesOnItsFlatCollider()
        {
            var ground = new GameObject("Ground");
            made.Add(ground);
            ground.transform.position = new Vector2(0f, -0.5f);
            ground.AddComponent<BoxCollider2D>().size = new Vector2(20f, 1f); // top surface at y = 0

            EnemyHealth health = Enemy(30f, 10f, out _, out Rigidbody2D body);
            health.transform.position = new Vector2(0f, 5f);
            Field(health, "fallOnDeath", true);
            Field(health, "deathColliderSize", new Vector2(1f, 0.2f));
            Field(health, "deathColliderOffset", new Vector2(0f, -0.4f)); // its bottom is 0.5 below the pivot
            yield return null;

            health.TakeHit(100f);
            Assert.IsTrue(body.simulated, "keeps simulating so it can fall");
            yield return new WaitForSeconds(0.3f);
            Assert.Less(body.position.y, 4.5f, "already dropping");

            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0.5f, body.position.y, 0.1f, "lying on the ground, collider bottom on the floor");
            Assert.AreEqual(0f, body.position.x, 0.01f, "straight down, no drift");
        }

        [UnityTest]
        public IEnumerator Walker_WithoutFallOnDeath_StaysWhereItDied()
        {
            EnemyHealth health = Enemy(30f, 10f, out _, out Rigidbody2D body);
            health.transform.position = new Vector2(0f, 5f);
            yield return null;
            health.TakeHit(100f);
            float y = body.position.y;

            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(y, body.position.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator Dead_EnemyIsRemoved_AfterTheDeathAnimationAndCorpseTime()
        {
            EnemyHealth health = Enemy(30f, 0.2f, out _, out _);
            GameObject go = health.gameObject;
            yield return null;
            health.TakeHit(100f);

            yield return new WaitForSeconds(0.1f); // the death clip is still playing
            Assert.IsTrue(go != null, "still there while dying");

            yield return new WaitForSeconds(0.8f); // 0.2 s clip + 0.2 s corpse
            Assert.IsTrue(go == null, "removed afterwards");
        }

        [UnityTest]
        public IEnumerator NonPositiveDamage_DoesNothing()
        {
            EnemyHealth health = Enemy(50f, 0f, out EnemyPatrol patrol, out _);
            yield return null;
            health.TakeHit(0f);
            health.TakeHit(-5f);
            Assert.AreEqual(50f, health.Health, 0.001f);
            Assert.IsTrue(patrol.CanMove, "not even stunned");
        }

        // ---------- contact damage ----------

        private PlayerHealth Player(Vector2 position)
        {
            var go = new GameObject("Player");
            made.Add(go);
            go.transform.position = position;
            go.AddComponent<BoxCollider2D>().size = new Vector2(1f, 2f);
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            go.AddComponent<PlayerController>();
            return go.AddComponent<PlayerHealth>();
        }

        private GameObject Hitbox(Vector2 position, float damage)
        {
            var go = new GameObject("Enemy with hitbox");
            made.Add(go);
            go.transform.position = position;
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            var child = new GameObject("Hitbox");
            child.transform.SetParent(go.transform, false);
            child.AddComponent<BoxCollider2D>().isTrigger = true;
            var contact = child.AddComponent<ContactDamage>();
            Field(contact, "damage", damage);
            return go;
        }

        [UnityTest]
        public IEnumerator Touching_HurtsThePlayer()
        {
            PlayerHealth player = Player(new Vector2(0f, 0f));
            Hitbox(new Vector2(0.3f, 0f), 15f);

            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(player.MaxHealth - 15f, player.Health, 0.001f);
            Assert.IsTrue(player.IsHurt);
        }

        [UnityTest]
        public IEnumerator Touching_FlingsThePlayerAwayFromTheEnemy_AndLocksControlBriefly()
        {
            PlayerHealth player = Player(new Vector2(0f, 0f));
            var controller = player.GetComponent<PlayerController>();
            Hitbox(new Vector2(0.3f, 0f), 15f); // the enemy is to the player's right

            yield return new WaitForSeconds(0.1f);
            Assert.Less(player.transform.position.x, -0.1f, "pushed left, away from the enemy");
            Assert.Greater(player.transform.position.y, 0.05f, "with a small hop");
            Assert.IsTrue(controller.IsKnockedBack);

            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(controller.IsKnockedBack, "control returns after a moment");
        }

        [UnityTest]
        public IEnumerator Touching_FlingsAPlayerOnTheOtherSideTheOtherWay()
        {
            PlayerHealth player = Player(new Vector2(0f, 0f));
            Hitbox(new Vector2(-0.3f, 0f), 15f); // the enemy is to the player's left

            yield return new WaitForSeconds(0.1f);
            Assert.Greater(player.transform.position.x, 0.1f);
        }

        [UnityTest]
        public IEnumerator Touching_PausesTheEnemy_ThenItCarriesOn()
        {
            PlayerHealth player = Player(new Vector2(0f, 0f));
            EnemyHealth health = Enemy(50f, 0f, out EnemyPatrol patrol, out Rigidbody2D body);
            health.transform.position = new Vector2(-0.6f, 0f);

            var child = new GameObject("Hitbox");
            child.transform.SetParent(health.transform, false);
            child.AddComponent<BoxCollider2D>().isTrigger = true;
            Field(child.AddComponent<ContactDamage>(), "pauseSeconds", 0.5f);

            yield return new WaitForSeconds(0.15f); // it walks right into the player and hurts them
            Assert.Less(player.Health, player.MaxHealth);
            Assert.IsTrue(patrol.IsPaused);
            float stoppedAt = body.position.x;

            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(stoppedAt, body.position.x, 0.02f, "stands still during the pause");

            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(patrol.IsPaused);
            Assert.AreNotEqual(stoppedAt, body.position.x, "walking again afterwards");
        }

        [UnityTest]
        public IEnumerator Touching_DuringTheGracePeriod_DoesNotPushOrPauseAgain()
        {
            PlayerHealth player = Player(new Vector2(0f, 0f));
            player.TakeDamage(5f); // already hurt, so further hits are ignored
            var controller = player.GetComponent<PlayerController>();
            Hitbox(new Vector2(0.3f, 0f), 15f);

            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(controller.IsKnockedBack, "a hit that does no damage does not push");
            Assert.AreEqual(0f, player.transform.position.x, 0.05f);
        }

        [UnityTest]
        public IEnumerator Touching_DoesNotHurtThePlayerOutsideTheHitbox()
        {
            PlayerHealth player = Player(new Vector2(0f, 0f));
            Hitbox(new Vector2(6f, 0f), 15f);

            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(player.MaxHealth, player.Health, 0.001f);
        }

        [UnityTest]
        public IEnumerator Touching_KeepsHurtingOnlyOncePerGracePeriod()
        {
            PlayerHealth player = Player(new Vector2(0f, 0f));
            Hitbox(new Vector2(0.3f, 0f), 10f);

            yield return new WaitForSeconds(0.5f); // well inside the 0.75 s grace period
            Assert.AreEqual(player.MaxHealth - 10f, player.Health, 0.001f, "one hit, not one per frame");
        }
    }
}
