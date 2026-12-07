using System.Collections;
using System.Reflection;
using KinkedFury.Animation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace KinkedFury.Tests
{
    /// <summary>The real SpriteClipPlayer with small stand-in clips: looping, one-shots, restarts and facing.</summary>
    public class SpriteClipPlayerTests
    {
        private GameObject root;
        private SpriteClipSet set;
        private SpriteClipPlayer player;
        private SpriteRenderer spriteRenderer;
        private bool artFacesRight;

        [SetUp]
        public void SetUp()
        {
            artFacesRight = true;
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.Destroy(root);
            if (set != null) Object.Destroy(set);
        }

        private void Build()
        {
            set = ScriptableObject.CreateInstance<SpriteClipSet>();
            Field(set, "clips", new[]
            {
                MakeClip("idle", 3, 20f, true),
                MakeClip("attack", 3, 20f, false),
            });
            Field(set, "artFacesRight", artFacesRight);

            root = new GameObject("Enemy");
            root.SetActive(false); // so the serialized fields are set before Awake runs
            spriteRenderer = root.AddComponent<SpriteRenderer>();
            player = root.AddComponent<SpriteClipPlayer>();
            Field(player, "clips", set);
            Field(player, "startClip", "idle");
            root.SetActive(true);
        }

        private static void Field(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }

        private static SpriteClip MakeClip(string name, int count, float fps, bool loop)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                var texture = new Texture2D(2, 2);
                frames[i] = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
                frames[i].name = $"{name}_{i}";
            }
            return new SpriteClip { name = name, frames = frames, framesPerSecond = fps, loop = loop };
        }

        [UnityTest]
        public IEnumerator StartClip_PlaysOnAppearing_AndLoops()
        {
            Build();
            Assert.AreEqual("idle", player.CurrentClip);
            Assert.AreEqual("idle_0", spriteRenderer.sprite.name);

            yield return new WaitForSeconds(0.3f); // 6 frames at 20 per second: more than one loop
            StringAssert.StartsWith("idle_", spriteRenderer.sprite.name);
            Assert.IsFalse(player.IsFinished);
        }

        [UnityTest]
        public IEnumerator OneShot_StopsOnTheLastFrame_AndRaisesFinishedOnce()
        {
            Build();
            string finishedClip = null;
            int finishedCount = 0;
            player.Finished += clip => { finishedClip = clip; finishedCount++; };

            Assert.IsTrue(player.Play("attack"));
            yield return new WaitForSeconds(0.5f); // the clip lasts 0.15 s

            Assert.AreEqual("attack_2", spriteRenderer.sprite.name);
            Assert.IsTrue(player.IsFinished);
            Assert.AreEqual("attack", finishedClip);
            Assert.AreEqual(1, finishedCount, "raised once, not every frame");
        }

        [UnityTest]
        public IEnumerator Play_TheSameLoopingClip_DoesNotRestartIt_ButRestartDoes()
        {
            Build();
            yield return new WaitForSeconds(0.08f); // past the first frame
            string before = spriteRenderer.sprite.name;
            Assert.AreNotEqual("idle_0", before, "setup: the clip has moved on");

            player.Play("idle");
            Assert.AreEqual(before, spriteRenderer.sprite.name, "asking again for the same clip changes nothing");

            player.Play("idle", restart: true);
            Assert.AreEqual("idle_0", spriteRenderer.sprite.name);
        }

        [UnityTest]
        public IEnumerator Play_AFinishedOneShot_PlaysAgain()
        {
            Build();
            player.Play("attack");
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(player.IsFinished);

            player.Play("attack");
            Assert.IsFalse(player.IsFinished);
            Assert.AreEqual("attack_0", spriteRenderer.sprite.name);
        }

        [Test]
        public void Play_UnknownClip_ReturnsFalse_AndKeepsTheCurrentOne()
        {
            Build();
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no clip called"));
            Assert.IsFalse(player.Play("dance"));
            Assert.AreEqual("idle", player.CurrentClip);
        }

        [Test]
        public void Face_FlipsAgainstTheWayTheArtIsDrawn()
        {
            Build();
            player.Face(true);
            Assert.IsFalse(spriteRenderer.flipX, "art faces right, so facing right needs no flip");
            player.Face(false);
            Assert.IsTrue(spriteRenderer.flipX);
        }

        [Test]
        public void Face_WhenTheArtFacesLeft_IsTheOtherWayRound()
        {
            artFacesRight = false;
            Build();
            player.Face(true);
            Assert.IsTrue(spriteRenderer.flipX);
            player.Face(false);
            Assert.IsFalse(spriteRenderer.flipX);
        }
    }
}
