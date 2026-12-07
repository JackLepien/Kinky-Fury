using System.Collections;
using System.Reflection;
using KinkedFury.Controller;
using KinkedFury.Enemies;
using KinkedFury.Whip;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace KinkedFury.Tests
{
    public class WhipProjectileReflectionTests : InputTestFixture
    {
        private const float BaseDamage = 13f;
        private GameObject root;
        private Keyboard keyboard;
        private WhipAttack whip;
        private PlayerHealth player;
        private EnemyHealth caster;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            root = new GameObject("Whip Reflection Test");

            GameObject playerObject = CreateObject("Player", Vector2.zero);
            playerObject.AddComponent<BoxCollider2D>().size = new Vector2(0.6f, 2f);
            player = playerObject.AddComponent<PlayerHealth>();
            whip = playerObject.AddComponent<WhipAttack>();
            Transform hand = CreateObject("Hand", Vector2.zero).transform;
            hand.SetParent(playerObject.transform);
            var loadout = CreateObject("Loadout", Vector2.zero).AddComponent<WhipLoadoutHolder>();
            Vector2[] points = { Vector2.zero, new Vector2(6f, 0f) };
            var stats = WhipStatCalculator.Calculate(points, new WhipStatTuning { baseDamage = BaseDamage });
            loadout.Loadout.SetShape(0, WhipShape.FromPoints(points, stats));
            SetWhipReference("hand", hand);
            SetWhipReference("loadoutSource", loadout);

            GameObject casterObject = CreateObject("Caster", new Vector2(8f, 1f));
            casterObject.AddComponent<BoxCollider2D>().isTrigger = true;
            caster = casterObject.AddComponent<EnemyHealth>();
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(root);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator RootReflectsThroughTerrainTowardCasterAtDoubleSpeedAndDoubleBaseDamage()
        {
            CreateWall();
            yield return null;
            WizardProjectile bolt = SpawnBolt(new Vector2(1.55f, 0f), Vector2.left);
            Rigidbody2D body = bolt.GetComponent<Rigidbody2D>();
            float originalSpeed = body.linearVelocity.magnitude;
            yield return Swing();

            float deadline = Time.realtimeSinceStartup + 1f;
            while (body.linearVelocity.x < 0f && Time.realtimeSinceStartup < deadline) yield return null;
            Vector2 towardCaster = (Vector2)caster.transform.position - body.position;
            Assert.That(body.linearVelocity.magnitude, Is.EqualTo(originalSpeed * 2f).Within(0.001f));
            Assert.Greater(Vector2.Dot(towardCaster.normalized, body.linearVelocity.normalized), 0.999f);
            Assert.IsFalse(bolt.TryReflect(BaseDamage), "The same bolt can only be reflected once.");

            deadline = Time.realtimeSinceStartup + 2f;
            while (bolt != null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(bolt == null);
            Assert.AreEqual(caster.MaxHealth - 2f * BaseDamage, caster.Health);
            Assert.AreEqual(player.MaxHealth, player.Health);
        }

        [UnityTest]
        public IEnumerator IncomingBoltPassesThroughTerrainAndHitsPlayer()
        {
            CreateWall();
            yield return null;
            WizardProjectile bolt = SpawnBolt(new Vector2(6f, 0f), Vector2.left);

            float deadline = Time.realtimeSinceStartup + 2f;
            while (bolt != null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(bolt == null);
            Assert.AreEqual(player.MaxHealth - 15f, player.Health);
        }

        [UnityTest]
        public IEnumerator MiddleDoesNotReflectProjectile()
        {
            yield return CheckUnreflected(new Vector2(3.5f, -0.75f));
        }

        [UnityTest]
        public IEnumerator TipDoesNotReflectProjectile()
        {
            yield return CheckUnreflected(new Vector2(5.9f, -1.1f));
        }

        private IEnumerator CheckUnreflected(Vector2 start)
        {
            yield return null;
            WizardProjectile bolt = SpawnBolt(start, Vector2.up);
            Rigidbody2D body = bolt.GetComponent<Rigidbody2D>();
            Vector2 velocity = body.linearVelocity;
            yield return Swing();

            float deadline = Time.realtimeSinceStartup + 1f;
            while (whip.IsSwinging && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(whip.IsSwinging);
            Assert.Greater(body.position.y, 0f);
            Assert.AreEqual(velocity, body.linearVelocity);
            Assert.AreEqual(caster.MaxHealth, caster.Health);
        }

        private IEnumerator Swing()
        {
            Press(keyboard.jKey);
            yield return null;
            Release(keyboard.jKey);
        }

        private WizardProjectile SpawnBolt(Vector2 position, Vector2 direction)
        {
            var bolt = CreateObject("Bolt", position).AddComponent<WizardProjectile>();
            bolt.GetComponent<CircleCollider2D>().isTrigger = true;
            bolt.GetComponent<CircleCollider2D>().radius = 0.32f;
            bolt.GetComponent<Rigidbody2D>().gravityScale = 0f;
            bolt.Launch(direction, caster);
            return bolt;
        }

        private void CreateWall()
        {
            BoxCollider2D wall = CreateObject("Wall", new Vector2(4f, 0.5f)).AddComponent<BoxCollider2D>();
            wall.size = new Vector2(0.3f, 3f);
        }

        private GameObject CreateObject(string name, Vector2 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform);
            go.transform.position = position;
            return go;
        }

        private void SetWhipReference(string field, Object value)
        {
            typeof(WhipAttack).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(whip, value);
        }
    }
}
