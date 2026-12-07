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

        private class FakeStatus : MonoBehaviour, IPlayerStatus
        {
            public bool Hurt;
            public bool Dead;

            public bool IsHurt => Hurt;
            public bool IsDead => Dead;
        }

        private class FakeSwing : MonoBehaviour, ISwingPose
        {
            public SwingPhase CurrentPhase;
            public float CurrentProgress;

            public SwingPhase Phase => CurrentPhase;
            public float PhaseProgress => CurrentProgress;
        }

        private static readonly Vector2[] FistOffsets =
        {
            new Vector2(0.3f, 0.7f), new Vector2(0.4f, 0.3f), new Vector2(0.7f, 0.6f),
            new Vector2(1f, 0.4f), new Vector2(0.7f, 0.3f), new Vector2(0.4f, 0f),
        };
        private static readonly Vector3 RestHand = new Vector3(0.43f, 0f, 0f);

        private GameObject root;
        private FakeSwing swing;
        private FakeStatus status;
        private Transform hand;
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
            swing = root.AddComponent<FakeSwing>();
            status = root.AddComponent<FakeStatus>();
            hand = new GameObject("Hand").transform;
            hand.SetParent(root.transform, false);
            hand.localPosition = RestHand;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            spriteRenderer = visual.AddComponent<SpriteRenderer>();
            visual.SetActive(false);
            animator = visual.AddComponent<PlayerAnimator>();
            foreach (string state in new[] { "idle", "run", "jump", "rise", "fall", "landing" })
            {
                SetField(state, MakeFrames(state, 4));
            }
            SetField("whip", MakeFrames("whip", 6)); // four frames for the extension, two for the retraction
            SetField("hurt", MakeFrames("hurt", 4));
            SetField("death", MakeFrames("death", 5));
            SetField("hand", hand);
            SetField("whipHandOffsets", FistOffsets);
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

        private void SetField(string name, object value)
        {
            typeof(PlayerAnimator).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(animator, value);
        }

        /// <summary>Distinct, named stand-in frames for an animation.</summary>
        private Sprite[] MakeFrames(string state, int count)
        {
            var frames = new Sprite[count];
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
        public IEnumerator WhipSwing_OnTheGround_ShowsTheThrowFramesInStepWithThePhases()
        {
            yield return null;
            Stand();

            swing.CurrentPhase = SwingPhase.Extending;
            swing.CurrentProgress = 0f;
            yield return null;
            Assert.AreEqual("whip_0", spriteRenderer.sprite.name, "wind-up as the swing starts");

            swing.CurrentProgress = 0.6f;
            yield return null;
            Assert.AreEqual("whip_2", spriteRenderer.sprite.name);

            swing.CurrentPhase = SwingPhase.Holding;
            swing.CurrentProgress = 0.5f;
            yield return null;
            Assert.AreEqual("whip_3", spriteRenderer.sprite.name, "fully extended while the whip is out");

            swing.CurrentPhase = SwingPhase.Retracting;
            swing.CurrentProgress = 0.2f;
            yield return null;
            Assert.AreEqual("whip_4", spriteRenderer.sprite.name);
            swing.CurrentProgress = 0.8f;
            yield return null;
            Assert.AreEqual("whip_5", spriteRenderer.sprite.name);

            swing.CurrentPhase = SwingPhase.None;
            yield return null;
            StringAssert.StartsWith("idle_", spriteRenderer.sprite.name, "back to the normal animation when the swing ends");
        }

        [UnityTest]
        public IEnumerator WhipSwing_WhileRunning_ShowsTheThrow_AndFacingStillMirrorsIt()
        {
            yield return null;
            RunLeft();
            swing.CurrentPhase = SwingPhase.Holding;
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual("whip_3", spriteRenderer.sprite.name);
            Assert.IsTrue(spriteRenderer.flipX);
        }

        [UnityTest]
        public IEnumerator WhipSwing_MovesTheHandToTheFist_AndBackToRest()
        {
            yield return null;
            Stand();

            swing.CurrentPhase = SwingPhase.Holding;
            yield return null;
            Assert.AreEqual(FistOffsets[3].x, hand.localPosition.x, 0.0001f);
            Assert.AreEqual(FistOffsets[3].y, hand.localPosition.y, 0.0001f);

            swing.CurrentPhase = SwingPhase.None;
            yield return null;
            Assert.AreEqual(RestHand.x, hand.localPosition.x, 0.0001f);
            Assert.AreEqual(RestHand.y, hand.localPosition.y, 0.0001f);
        }

        [UnityTest]
        public IEnumerator WhipSwing_InTheAir_KeepsTheAirAnimation_AndTheHandAtRest()
        {
            yield return null;
            motion.Grounded = false;
            motion.CurrentVelocity = new Vector2(0f, -6f);
            swing.CurrentPhase = SwingPhase.Holding;
            yield return null;
            yield return null;
            StringAssert.StartsWith("fall_", spriteRenderer.sprite.name);
            Assert.AreEqual(RestHand.x, hand.localPosition.x, 0.0001f);
        }

        [UnityTest]
        public IEnumerator Hurt_ShowsTheHurtFrames_ThenGoesBackToIdle()
        {
            yield return null;
            Stand();

            status.Hurt = true;
            yield return null;
            Assert.AreEqual(PlayerAnimState.Hurt, animator.State);
            Assert.AreEqual("hurt_0", spriteRenderer.sprite.name, "starts on the white flash");

            yield return new WaitForSeconds(0.8f); // 4 frames at 5.33 fps = 0.75 s
            Assert.AreEqual("hurt_3", spriteRenderer.sprite.name, "a one-shot: holds its last frame");

            status.Hurt = false;
            yield return null;
            StringAssert.StartsWith("idle_", spriteRenderer.sprite.name);
        }

        [UnityTest]
        public IEnumerator Dead_PlaysTheFall_AndHoldsTheLastFrame_FacingTheSameWay()
        {
            yield return null;
            RunLeft();
            yield return null;
            Stand();
            motion.FacingDirection = -1;

            status.Dead = true;
            yield return null;
            Assert.AreEqual("death_0", spriteRenderer.sprite.name);

            yield return new WaitForSeconds(0.8f); // 5 frames at 10 fps
            Assert.AreEqual(PlayerAnimState.Dead, animator.State);
            Assert.AreEqual("death_4", spriteRenderer.sprite.name, "lies on the floor");
            Assert.IsTrue(spriteRenderer.flipX, "she falls the way she was facing");
        }

        [UnityTest]
        public IEnumerator WhipSwing_DoesNotShowWhileHurt()
        {
            yield return null;
            Stand();
            status.Hurt = true;
            swing.CurrentPhase = SwingPhase.Holding;
            yield return null;
            StringAssert.StartsWith("hurt_", spriteRenderer.sprite.name);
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
