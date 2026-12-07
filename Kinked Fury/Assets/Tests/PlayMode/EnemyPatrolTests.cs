using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KinkedFury.Controller;
using KinkedFury.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace KinkedFury.Tests
{
    /// <summary>
    /// The real EnemyPatrol on real physics: it turns at walls and platform edges, flies level when it has no
    /// gravity, and passes through the player and through other enemies.
    /// </summary>
    public class EnemyPatrolTests
    {
        private readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in made) if (go != null) Object.Destroy(go);
            made.Clear();
        }

        private GameObject Block(string name, Vector2 centre, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.position = centre;
            go.AddComponent<BoxCollider2D>().size = size;
            made.Add(go);
            return go;
        }

        /// <summary>A 1x1 enemy resting at the given centre. Built inactive so its fields are set before Awake.</summary>
        private EnemyPatrol Enemy(Vector2 centre, float speed, bool facingRight, bool ledges, float gravity = 1f)
        {
            var go = new GameObject("Enemy");
            go.SetActive(false);
            go.transform.position = centre;
            go.AddComponent<BoxCollider2D>().size = Vector2.one;
            go.AddComponent<Rigidbody2D>().gravityScale = gravity;
            var patrol = go.AddComponent<EnemyPatrol>();
            Field(patrol, "moveSpeed", speed);
            Field(patrol, "startFacingRight", facingRight);
            Field(patrol, "turnAtLedges", ledges);
            go.SetActive(true);
            made.Add(go);
            return patrol;
        }

        private static void Field(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }

        [UnityTest]
        public IEnumerator Enemy_TurnsAtWalls_AndStaysBetweenThem()
        {
            Block("Ground", new Vector2(0f, -0.5f), new Vector2(30f, 1f));
            Block("Wall L", new Vector2(-4f, 2f), new Vector2(1f, 6f));
            Block("Wall R", new Vector2(4f, 2f), new Vector2(1f, 6f));
            EnemyPatrol enemy = Enemy(new Vector2(0f, 0.6f), 5f, true, false);

            bool sawRight = false, sawLeft = false;
            float end = Time.time + 3f;
            while (Time.time < end)
            {
                if (enemy.Direction > 0) sawRight = true; else sawLeft = true;
                Assert.Less(Mathf.Abs(enemy.transform.position.x), 3.2f, "never gets into a wall (their faces are at +-3.5, the enemy is 1 wide)");
                yield return null;
            }
            Assert.IsTrue(sawRight && sawLeft, "walked both ways, so it turned around at a wall");
        }

        [UnityTest]
        public IEnumerator Enemy_WithLedgeTurning_StaysOnItsPlatform()
        {
            Block("Platform", new Vector2(0f, -0.5f), new Vector2(6f, 1f)); // spans x -3..3
            EnemyPatrol enemy = Enemy(new Vector2(0f, 0.6f), 4f, true, true);

            float end = Time.time + 3f;
            while (Time.time < end)
            {
                Assert.Greater(enemy.transform.position.y, 0.2f, "has not fallen off");
                yield return null;
            }
            Assert.Less(Mathf.Abs(enemy.transform.position.x), 3.5f);
        }

        [UnityTest]
        public IEnumerator Enemy_WithoutLedgeTurning_WalksOffTheEdge()
        {
            Block("Platform", new Vector2(0f, -0.5f), new Vector2(6f, 1f));
            EnemyPatrol enemy = Enemy(new Vector2(0f, 0.6f), 4f, true, false);

            yield return new WaitForSeconds(2f);
            Assert.Less(enemy.transform.position.y, -1f, "fell off the right edge");
        }

        [UnityTest]
        public IEnumerator Flier_WithNoGravity_HoldsItsHeight_AndStillTurnsAtWalls()
        {
            Block("Wall L", new Vector2(-4f, 2f), new Vector2(1f, 8f));
            Block("Wall R", new Vector2(4f, 2f), new Vector2(1f, 8f));
            EnemyPatrol enemy = Enemy(new Vector2(0f, 3f), 5f, true, false, gravity: 0f);

            bool sawLeft = false;
            float end = Time.time + 3f;
            while (Time.time < end)
            {
                if (enemy.Direction < 0) sawLeft = true;
                Assert.AreEqual(3f, enemy.transform.position.y, 0.05f, "height unchanged");
                yield return null;
            }
            Assert.IsTrue(sawLeft, "turned around at the right wall");
        }

        [UnityTest]
        public IEnumerator Enemy_PassesThroughThePlayer_WithoutMovingIt()
        {
            Block("Ground", new Vector2(0f, -0.5f), new Vector2(30f, 1f));

            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector2(3f, 1f);
            playerGo.AddComponent<BoxCollider2D>().size = new Vector2(1f, 2f);
            playerGo.AddComponent<Rigidbody2D>();
            playerGo.AddComponent<PlayerController>();
            made.Add(playerGo);

            EnemyPatrol enemy = Enemy(new Vector2(0f, 0.6f), 4f, true, false);
            float playerStart = playerGo.transform.position.x;

            yield return new WaitForSeconds(1.8f); // 4 units per second: well past the player at x = 3
            Assert.Greater(enemy.transform.position.x, playerStart + 1.5f, "walked through the player");
            Assert.AreEqual(playerStart, playerGo.transform.position.x, 0.05f, "the player was not shoved");
        }

        [UnityTest]
        public IEnumerator Enemies_PassThroughEachOther()
        {
            Block("Ground", new Vector2(0f, -0.5f), new Vector2(40f, 1f));
            EnemyPatrol left = Enemy(new Vector2(-3f, 0.6f), 4f, true, false);
            EnemyPatrol right = Enemy(new Vector2(3f, 0.6f), 4f, false, false);

            yield return new WaitForSeconds(1.5f); // they meet at x = 0 after 0.75 s and keep going
            Assert.Greater(left.transform.position.x, 1.5f, "the left enemy got past the right one");
            Assert.Less(right.transform.position.x, -1.5f, "and the right one got past the left");
        }
    }
}
