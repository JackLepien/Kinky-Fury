using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KinkedFury.Controller;
using KinkedFury.Whip;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace KinkedFury.Tests
{
    /// <summary>The whip leaves the hand on the side the player is facing, using the controller's facing.</summary>
    public class WhipFacingTests : InputTestFixture
    {
        private class Target : MonoBehaviour, IDamageable
        {
            public float Total;
            public bool TakeHit(float damage) { Total += damage; return true; }
        }

        private Keyboard keyboard;
        private GameObject root;
        private WhipAttack attack;
        private Target leftTarget;
        private Target rightTarget;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            root = new GameObject("Test Root");
            var holder = new GameObject("Holder").AddComponent<WhipLoadoutHolder>();
            holder.transform.SetParent(root.transform);

            var player = new GameObject("Player");
            player.transform.SetParent(root.transform);
            player.SetActive(false);
            player.AddComponent<Rigidbody2D>().gravityScale = 0f; // hover, so the test needs no floor
            player.AddComponent<BoxCollider2D>().size = new Vector2(1f, 2f);
            player.AddComponent<PlayerController>();
            Transform hand = new GameObject("Hand").transform;
            hand.SetParent(player.transform, false);
            attack = player.AddComponent<WhipAttack>();
            Set(attack, "loadoutSource", holder);
            Set(attack, "hand", hand);
            player.SetActive(true);

            var points = new List<Vector2> { Vector2.zero, new Vector2(5f, 0f) };
            holder.Loadout.SetShape(0, WhipShape.FromPoints(points, WhipStatCalculator.Calculate(points, new WhipStatTuning())));

            leftTarget = MakeTarget(-3.5f);
            rightTarget = MakeTarget(3.5f);
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(root);
            base.TearDown();
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        private Target MakeTarget(float x)
        {
            var go = new GameObject("Target");
            go.transform.SetParent(root.transform);
            go.transform.position = new Vector3(x, 0f, 0f);
            go.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            go.AddComponent<BoxCollider2D>();
            return go.AddComponent<Target>();
        }

        private IEnumerator SwingAndWait()
        {
            Press(keyboard.jKey);
            yield return null;
            Release(keyboard.jKey);
            float timeout = Time.time + 3f;
            while (attack.IsSwinging && Time.time < timeout) yield return null;
        }

        [UnityTest]
        public IEnumerator FacingRight_TheWhipHitsTheRightTarget_NotTheLeft()
        {
            yield return null;
            yield return SwingAndWait();

            Assert.Greater(rightTarget.Total, 0f);
            Assert.AreEqual(0f, leftTarget.Total);
        }

        [UnityTest]
        public IEnumerator AfterWalkingLeft_TheWhipFollowsTheControllersFacing()
        {
            yield return null;
            Press(keyboard.aKey);
            yield return null;
            yield return null;
            Release(keyboard.aKey);
            yield return null;

            yield return SwingAndWait();

            Assert.Greater(leftTarget.Total, 0f, "facing left, the whip should reach the left target");
            Assert.AreEqual(0f, rightTarget.Total);
        }
    }
}
