using UnityEngine;

namespace KinkedFury.Animation
{
    /// <summary>The frame-picking rule for sprite clips, as plain C# so it can be unit tested.</summary>
    public static class SpriteClipTimeline
    {
        /// <summary>
        /// Which frame to show <paramref name="elapsed"/> seconds after a clip starts. Looping clips wrap around.
        /// One-shot clips hold their last frame and report <paramref name="finished"/> once it is reached.
        /// Bad input (no frames, no speed, negative time) stays on a valid frame.
        /// </summary>
        public static int FrameIndex(float elapsed, int frameCount, float framesPerSecond, bool loop, out bool finished)
        {
            finished = false;
            if (frameCount <= 0 || framesPerSecond <= 0f) return 0;

            int step = Mathf.FloorToInt(Mathf.Max(0f, elapsed) * framesPerSecond);
            if (loop) return step % frameCount;
            if (step >= frameCount)
            {
                finished = true;
                return frameCount - 1;
            }
            return step;
        }
    }
}
