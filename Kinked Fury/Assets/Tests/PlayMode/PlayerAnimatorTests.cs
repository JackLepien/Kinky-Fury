using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KinkedFury.Controller;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace KinkedFury.Tests
{
    /// <summary>
    /// The real PlayerAnimator, fed by a stand-in motion source so each movement state can be set exactly:
    /// the right frames for idle, running, the whole jump arc and landing, flipping with the facing, and
    /// freezing while time is paused.
    /// </summary>
    public class PlayerAnimatorTests
    {
        private class FakeMotion : MonoBehaviour, IPlayerMotion
        {
            public bool Grounded = true;
            public int FacingDirection = 1;
            public Vector2 CurrentVelocity;

            public bool IsGrounded => Grounded;
            public int Facing => FacingDirection;
            public Vector2 Velocity => CurrentVelocity;
        }

        private GameObject root;
        private FakeMotion motion;
        private PlayerAnimator animator;
        private SpriteRenderer spriteRenderer;
        private readonly List<Texture2D> textures = new List<Texture2D>();

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Player");
            root.SetActive(false); // wire everything before Awake runs
            motion = root.AddComponent<FakeMotion>();

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            spriteRenderer = visual.AddComponent<SpriteRenderer>();
            visual.SetActive(false);
            animator = visual.AddComponent<PlayerAnimator>();
            foreach (string state in new[] { "idle", "run", "jump", "rise", "fall", "landing" })
            {
                typeof(PlayerAnimator).GetField(state, BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(animator, MakeFrames(state));
            }
            visual.SetActive(true);
            root.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Object.DestroyImmediate(root);
            foreach (Texture2D texture in textures) Object.DestroyImmediate(texture);
        }

        /// <summary>Four distinct, named stand-in frames per animation.</summary>
        private Sprite[] MakeFrames(string state)
        {
            var frames = new Sprite[4];
            for (int i = 0; i < frames.Length; i++)
            {
                var texture = new Texture2D(2, 2);
                textures.Add(texture);
                frames[i] = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0f), 2f);
                frames[i].name = state + "_" + i;
            }
            return frames;
        }

        private void Stand() { motion.Grounded = true; motion.CurrentVelocity = Vector2.zero; }
        private void RunRight() { motion.Grounded = true; motion.FacingDirection = 1; motion.CurrentVelocity = new Vector2(7f, 0f); }
        private void RunLeft() { motion.Grounded = true; motion.FacingDirection = -1; motion.CurrentVelocity = new Vector2(-7f, 0f); }

        [UnityTest]
        public IEnumerator Starts_OnTheFirstIdleFrame_FacingRight()
        {
            yield return null;
            Assert.AreEqual(PlayerAnimState.Idle, animator.State);
            Assert.AreEqual("idle_0", spriteRenderer.sprite.name);
            Assert.IsFalse(spriteRenderer.flipX);
        }

        [UnityTest]
        public IEnumerator IdleFrames_Cycle()
        {
            Stand();
            var seen = new HashSet<string>();
            float until = Time.time + 1f; // idle runs at 8 fps over 4 frames: all of them show within a second
            while (Time.time < until)
            {
                seen.Add(spriteRenderer.sprite.name);
                yield return null;
            }
            CollectionAssert.AreEquivalent(new[] { "idle_0", "idle_1", "idle_2", "idle_3" }, seen);
        }

        [UnityTest]
        public IEnumerator Moving_ShowsRunFrames_ThenIdleAgain()
        {
            yield return null;
            RunRight();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(PlayerAnimState.Run, animator.State);
            StringAssert.StartsWith("run_", spriteRenderer.sprite.name);

            Stand();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(PlayerAnimState.Idle, animator.State);
            StringAssert.StartsWith("idle_", spriteRenderer.sprite.name);
        }

        [UnityTest]
        public IEnumerator FacingLeft_MirrorsTheSprite_AndStaysMirroredWhenStopped()
        {
            yield return null;
            RunRight();
            yield return new WaitForSeconds(0.1f);
            Assert.IsFalse(spriteRenderer.flipX);

            RunLeft();
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(spriteRenderer.flipX);

            Stand(); // the facing keeps its last value
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(spriteRenderer.flipX);
        }

        [UnityTest]
        public IEnumerator TheWholeJumpArc_PlaysJump_Rise_Fall_Landing_ThenIdle_InOrder()
        {
            yield return null;
            var seen = new List<PlayerAnimState> { animator.State };
            void Note() { if (animator.State != seen[seen.Count - 1]) seen.Add(animator.State); }

            // Takeoff: rising and just off the ground.
            motion.Grounded = false;
            motion.CurrentVelocity = new Vector2(0f, 9f);
            yield return null;
            Note();
            StringAssert.StartsWith("jump_", spriteRenderer.sprite.name);

            // Keep rising long enough for the one-shot jump frames (4 at 16 fps = 0.25 s) to finish.
            yield return new WaitForSeconds(0.4f);
            Note();
            StringAssert.StartsWith("rise_", spriteRenderer.sprite.name);

            // Past the top.
            motion.CurrentVelocity = new Vector2(0f, -6f);
            yield return new WaitForSeconds(0.1f);
            Note();
            StringAssert.StartsWith("fall_", spriteRenderer.sprite.name);

            // Touchdown.
            motion.Grounded = true;
            Stand();
            yield return null;
            Note();
            StringAssert.StartsWith("landing_", spriteRenderer.sprite.name);

            // The one-shot landing frames finish, then idle.
            yield return new WaitForSeconds(0.5f);
            Note();

            CollectionAssert.AreEqual(
                new[]
                {
                    PlayerAnimState.Idle, PlayerAnimState.Jump, PlayerAnimState.Rise,
                    PlayerAnimState.Fall, PlayerAnimState.Landing, PlayerAnimState.Idle,
                },
                seen);
        }

        [UnityTest]
        public IEnumerator Landing_DoesNotBlockMovement_RunningStartsAtOnce()
        {
            yield return null;
            motion.Grounded = false;
            motion.CurrentVelocity = new Vector2(0f, -6f);
            yield return null;
            Assert.AreEqual(PlayerAnimState.Fall, animator.State);

            RunRight(); // lands while already running
            yield return null;
            yield return null;
            Assert.AreEqual(PlayerAnimState.Run, animator.State);
        }

        [UnityTest]
        public IEnumerator WhilePaused_TheAnimationDoesNotAdvance()
        {
            yield return null;
            RunRight();
            yield return new WaitForSeconds(0.3f);

            Time.timeScale = 0f;
            yield return null;
            Sprite before = spriteRenderer.sprite;
            yield return new WaitForSecondsRealtime(0.4f);

            Assert.AreSame(before, spriteRenderer.sprite, "the frame must not change while time is paused");
        }
    }
}
