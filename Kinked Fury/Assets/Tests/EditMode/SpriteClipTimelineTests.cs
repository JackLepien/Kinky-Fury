using KinkedFury.Animation;
using NUnit.Framework;

namespace KinkedFury.Tests
{
    public class SpriteClipTimelineTests
    {
        [Test]
        public void Looping_StepsThroughFramesAndWrapsAround()
        {
            // 4 frames at 10 per second: a new frame every 0.1 s.
            Assert.AreEqual(0, SpriteClipTimeline.FrameIndex(0f, 4, 10f, true, out _));
            Assert.AreEqual(1, SpriteClipTimeline.FrameIndex(0.15f, 4, 10f, true, out _));
            Assert.AreEqual(3, SpriteClipTimeline.FrameIndex(0.35f, 4, 10f, true, out _));
            Assert.AreEqual(0, SpriteClipTimeline.FrameIndex(0.4f, 4, 10f, true, out _), "wraps to the first frame");
            Assert.AreEqual(2, SpriteClipTimeline.FrameIndex(10.25f, 4, 10f, true, out _), "still right after many loops");
        }

        [Test]
        public void Looping_NeverFinishes()
        {
            SpriteClipTimeline.FrameIndex(100f, 4, 10f, true, out bool finished);
            Assert.IsFalse(finished);
        }

        [Test]
        public void OneShot_HoldsTheLastFrame_AndReportsFinished()
        {
            Assert.AreEqual(2, SpriteClipTimeline.FrameIndex(0.25f, 4, 10f, false, out bool finished));
            Assert.IsFalse(finished, "still playing before the last frame is reached");

            Assert.AreEqual(3, SpriteClipTimeline.FrameIndex(0.4f, 4, 10f, false, out finished));
            Assert.IsTrue(finished, "finished once the last frame is reached");
            Assert.AreEqual(3, SpriteClipTimeline.FrameIndex(5f, 4, 10f, false, out finished), "and it stays on the last frame");
            Assert.IsTrue(finished);
        }

        [Test]
        public void BadInputs_StayOnAValidFrame()
        {
            Assert.AreEqual(0, SpriteClipTimeline.FrameIndex(1f, 0, 10f, true, out bool finished), "no frames");
            Assert.IsFalse(finished);
            Assert.AreEqual(0, SpriteClipTimeline.FrameIndex(1f, 4, 0f, false, out finished), "no speed");
            Assert.IsFalse(finished);
            Assert.AreEqual(0, SpriteClipTimeline.FrameIndex(-3f, 4, 10f, true, out _), "negative time");
        }
    }
}
