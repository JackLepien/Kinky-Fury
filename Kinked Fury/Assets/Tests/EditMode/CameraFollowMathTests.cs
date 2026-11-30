using KinkedFury.Cameras;
using NUnit.Framework;

namespace KinkedFury.Tests
{
    /// <summary>Camera follow rules: dead zone, easing, bounds and pixel snapping.</summary>
    public class CameraFollowMathTests
    {
        // ---------- dead zone ----------

        [Test]
        public void DeadZone_TargetInsideTheZone_CameraStaysPut()
        {
            Assert.AreEqual(10f, CameraFollowMath.DeadZone(10f, 10f, 1.5f));
            Assert.AreEqual(10f, CameraFollowMath.DeadZone(10f, 11.4f, 1.5f));
            Assert.AreEqual(10f, CameraFollowMath.DeadZone(10f, 8.6f, 1.5f));
        }

        [Test]
        public void DeadZone_TargetBeyondTheEdge_CameraMovesJustEnoughToPutItOnTheEdge()
        {
            Assert.AreEqual(8.5f, CameraFollowMath.DeadZone(0f, 10f, 1.5f), 1e-4f);   // target to the right
            Assert.AreEqual(-8.5f, CameraFollowMath.DeadZone(0f, -10f, 1.5f), 1e-4f); // target to the left
        }

        [Test]
        public void DeadZone_ZeroOrNegativeSize_FollowsExactly()
        {
            Assert.AreEqual(7f, CameraFollowMath.DeadZone(0f, 7f, 0f), 1e-4f);
            Assert.AreEqual(7f, CameraFollowMath.DeadZone(0f, 7f, -3f), 1e-4f);
        }

        // ---------- easing ----------

        [Test]
        public void SmoothingFactor_NoSpeed_JumpsStraightToTheGoal()
        {
            Assert.AreEqual(1f, CameraFollowMath.SmoothingFactor(0f, 0.016f));
        }

        [Test]
        public void SmoothingFactor_NoTimePassed_MeansNoMovement()
        {
            Assert.AreEqual(0f, CameraFollowMath.SmoothingFactor(8f, 0f));
            Assert.AreEqual(0f, CameraFollowMath.SmoothingFactor(8f, -1f));
        }

        [Test]
        public void SmoothingFactor_GrowsWithTimeAndSpeed_AndStaysBelowOne()
        {
            float slow = CameraFollowMath.SmoothingFactor(4f, 0.016f);
            float fast = CameraFollowMath.SmoothingFactor(12f, 0.016f);
            float longStep = CameraFollowMath.SmoothingFactor(4f, 0.5f);
            Assert.Greater(fast, slow);
            Assert.Greater(longStep, slow);
            Assert.Less(longStep, 1f);
        }

        [Test]
        public void SmoothingFactor_IsFrameRateIndependent()
        {
            // One 0.1 s step must land where ten 0.01 s steps do.
            float gap = 10f;
            float oneStep = gap * CameraFollowMath.SmoothingFactor(8f, 0.1f);
            float remaining = gap;
            for (int i = 0; i < 10; i++) remaining -= remaining * CameraFollowMath.SmoothingFactor(8f, 0.01f);
            Assert.AreEqual(oneStep, gap - remaining, 1e-3f);
        }

        // ---------- bounds ----------

        [Test]
        public void ClampAxis_KeepsTheWholeViewInsideTheBounds()
        {
            // Bounds -20..20 and a view 16 wide each side: the centre may range over -4..4.
            Assert.AreEqual(-4f, CameraFollowMath.ClampAxis(-15f, -20f, 20f, 16f), 1e-4f);
            Assert.AreEqual(4f, CameraFollowMath.ClampAxis(15f, -20f, 20f, 16f), 1e-4f);
            Assert.AreEqual(1.5f, CameraFollowMath.ClampAxis(1.5f, -20f, 20f, 16f), 1e-4f);
        }

        [Test]
        public void ClampAxis_ViewLargerThanTheBounds_CentresOnThem()
        {
            Assert.AreEqual(0f, CameraFollowMath.ClampAxis(7f, -10f, 10f, 15f), 1e-4f);
            Assert.AreEqual(5f, CameraFollowMath.ClampAxis(-99f, 0f, 10f, 15f), 1e-4f);
        }

        // ---------- pixel snapping ----------

        [Test]
        public void Snap_RoundsToTheNearestPixel()
        {
            float pixel = 1f / 60f; // 30 art pixels per unit, 2 screen pixels per art pixel
            Assert.AreEqual(3f * pixel, CameraFollowMath.Snap(3.4f * pixel, pixel), 1e-5f);
            Assert.AreEqual(4f * pixel, CameraFollowMath.Snap(3.6f * pixel, pixel), 1e-5f);
            Assert.AreEqual(-4f * pixel, CameraFollowMath.Snap(-3.6f * pixel, pixel), 1e-5f);
        }

        [Test]
        public void Snap_WithNoStep_LeavesTheValueAlone()
        {
            Assert.AreEqual(1.2345f, CameraFollowMath.Snap(1.2345f, 0f));
        }

        [Test]
        public void SnappingTheSmoothedValue_NeverStallsTheCameraShortOfItsGoal()
        {
            // The follow keeps the unsnapped value and only snaps what it shows. Easing at 1000 frames a second moves
            // far less than a pixel per frame; snapping the eased value itself would freeze it. This is that
            // scenario done the way the camera does it.
            float pixel = 1f / 60f;
            float smoothed = 0f;
            const float goal = 1f;
            for (int i = 0; i < 2000; i++) // 2 seconds at 1000 fps
            {
                smoothed += (goal - smoothed) * CameraFollowMath.SmoothingFactor(8f, 0.001f);
            }
            float shown = CameraFollowMath.Snap(smoothed, pixel);
            Assert.AreEqual(goal, shown, pixel, "the shown position must reach the goal to within a pixel");
        }
    }
}
