using KinkedFury.Controller;
using NUnit.Framework;

namespace KinkedFury.Tests
{
    /// <summary>Tests for the jump rules: launch speed, coyote time, jump buffer, and the variable-height cut.</summary>
    public class JumpLogicTests
    {
        private const float Step = 0.02f;

        [Test]
        public void LaunchSpeed_ReachesRequestedHeight()
        {
            // v^2 / (2g) is the peak height under constant gravity.
            float speed = JumpLogic.LaunchSpeed(2.75f, 9.81f);
            Assert.AreEqual(2.75f, speed * speed / (2f * 9.81f), 0.001f);
        }

        [Test]
        public void LaunchSpeed_ZeroOrNegativeHeight_IsZero()
        {
            Assert.AreEqual(0f, JumpLogic.LaunchSpeed(0f, 9.81f));
            Assert.AreEqual(0f, JumpLogic.LaunchSpeed(-3f, 9.81f));
        }

        [Test]
        public void Jump_WhenGrounded_Launches()
        {
            var jump = new JumpLogic(0.08f, 0.1f);
            Assert.IsTrue(jump.Step(Step, true, true));
        }

        [Test]
        public void Jump_InAir_NeverGrounded_DoesNotLaunch()
        {
            var jump = new JumpLogic(0.08f, 0.1f);
            Assert.IsFalse(jump.Step(Step, false, true));
        }

        [Test]
        public void Jump_HeldPress_DoesNotRetrigger()
        {
            var jump = new JumpLogic(0.08f, 0.1f);
            Assert.IsTrue(jump.Step(Step, true, true));
            // Still grounded on the next steps with no new press: must not launch again.
            Assert.IsFalse(jump.Step(Step, true, false));
            Assert.IsFalse(jump.Step(Step, true, false));
        }

        [Test]
        public void Jump_NoDoubleJump_AfterLeavingGround()
        {
            var jump = new JumpLogic(0.08f, 0.1f);
            Assert.IsTrue(jump.Step(Step, true, true));
            // Airborne right after launch, inside the coyote window: a second press must not launch.
            Assert.IsFalse(jump.Step(Step, false, true));
        }

        [Test]
        public void Coyote_JumpJustAfterLeavingLedge_Launches()
        {
            var jump = new JumpLogic(0.08f, 0.1f);
            jump.Step(Step, true, false);
            jump.Step(Step, false, false);
            Assert.IsTrue(jump.Step(Step, false, true)); // 0.04 s after leaving: inside 0.08 s
        }

        [Test]
        public void Coyote_JumpTooLateAfterLeavingLedge_DoesNotLaunch()
        {
            var jump = new JumpLogic(0.08f, 0.1f);
            jump.Step(Step, true, false);
            for (int i = 0; i < 6; i++) jump.Step(Step, false, false); // 0.12 s in the air
            Assert.IsFalse(jump.Step(Step, false, true));
        }

        [Test]
        public void Buffer_PressJustBeforeLanding_LaunchesOnLanding()
        {
            var jump = new JumpLogic(0.0f, 0.1f);
            Assert.IsFalse(jump.Step(Step, false, true)); // pressed in the air
            Assert.IsFalse(jump.Step(Step, false, false));
            Assert.IsTrue(jump.Step(Step, true, false)); // lands 0.04 s later: inside 0.1 s
        }

        [Test]
        public void Buffer_PressTooEarlyBeforeLanding_IsForgotten()
        {
            var jump = new JumpLogic(0.0f, 0.1f);
            jump.Step(Step, false, true);
            for (int i = 0; i < 6; i++) jump.Step(Step, false, false); // 0.12 s later
            Assert.IsFalse(jump.Step(Step, true, false));
        }

        [Test]
        public void Cut_WhileRising_ScalesUpwardSpeed()
        {
            Assert.AreEqual(4f, JumpLogic.CutRisingSpeed(10f, 0.4f), 0.0001f);
        }

        [Test]
        public void Cut_WhileFallingOrStill_LeavesSpeedUnchanged()
        {
            Assert.AreEqual(-6f, JumpLogic.CutRisingSpeed(-6f, 0.4f));
            Assert.AreEqual(0f, JumpLogic.CutRisingSpeed(0f, 0.4f));
        }

        [Test]
        public void Cut_FactorOutsideRange_IsClamped()
        {
            Assert.AreEqual(10f, JumpLogic.CutRisingSpeed(10f, 5f), 0.0001f);
            Assert.AreEqual(0f, JumpLogic.CutRisingSpeed(10f, -1f), 0.0001f);
        }
    }
}
