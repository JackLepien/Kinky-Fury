using System.Collections;
using KinkedFury.Controller;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace KinkedFury.Tests
{
    /// <summary>The real PlayerHealth on a real player object: hits, the grace period, death and revival.</summary>
    public class PlayerHealthTests
    {
        private GameObject root;
        private PlayerHealth health;
        private PlayerController controller;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Player");
            root.AddComponent<BoxCollider2D>();
            root.AddComponent<Rigidbody2D>();
            controller = root.AddComponent<PlayerController>();
            health = root.AddComponent<PlayerHealth>();
        }

        [TearDown]
        public void TearDown() => Object.Destroy(root);

        [UnityTest]
        public IEnumerator Hit_LowersHealth_AndIsHurtForAMoment()
        {
            yield return null;
            health.TakeDamage(30f);

            Assert.AreEqual(70f, health.Health, 0.001f);
            Assert.IsTrue(health.IsHurt);
            Assert.IsFalse(health.IsDead);

            yield return new WaitForSeconds(0.9f); // longer than the 0.75 s hurt time
            Assert.IsFalse(health.IsHurt);
        }

        [UnityTest]
        public IEnumerator WhileHurt_FurtherHitsAreIgnored_ThenCountAgain()
        {
            yield return null;
            health.TakeDamage(10f);
            health.TakeDamage(10f);
            Assert.AreEqual(90f, health.Health, 0.001f, "the second hit landed during the grace period");

            yield return new WaitForSeconds(0.9f);
            health.TakeDamage(10f);
            Assert.AreEqual(80f, health.Health, 0.001f);
        }

        [UnityTest]
        public IEnumerator FatalHit_Kills_StopsControl_AndRaisesDiedOnce()
        {
            yield return null;
            int died = 0;
            health.Died += () => died++;

            health.TakeDamage(1000f);

            Assert.IsTrue(health.IsDead);
            Assert.IsFalse(health.IsHurt, "dead, not hurt");
            Assert.IsFalse(controller.enabled, "a dead player cannot be moved");
            health.TakeDamage(10f);
            Assert.AreEqual(1, died, "raised once");
        }

        [UnityTest]
        public IEnumerator Kill_WorksEvenDuringTheGracePeriod()
        {
            yield return null;
            health.TakeDamage(10f);
            health.Kill();
            Assert.IsTrue(health.IsDead);
        }

        [UnityTest]
        public IEnumerator Revive_RestoresHealthAndControl()
        {
            yield return null;
            health.Kill();
            health.Revive();

            Assert.IsFalse(health.IsDead);
            Assert.AreEqual(health.MaxHealth, health.Health, 0.001f);
            Assert.IsTrue(controller.enabled);
        }

        [UnityTest]
        public IEnumerator NonPositiveDamage_DoesNothing()
        {
            yield return null;
            health.TakeDamage(0f);
            health.TakeDamage(-5f);
            Assert.AreEqual(health.MaxHealth, health.Health, 0.001f);
            Assert.IsFalse(health.IsHurt);
        }
    }
}
