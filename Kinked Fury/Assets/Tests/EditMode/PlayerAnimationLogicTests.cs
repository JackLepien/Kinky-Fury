using KinkedFury.Controller;
using NUnit.Framework;

namespace KinkedFury.Tests
{
    /// <summary>Which animation the player plays: ground states, the jump arc, landing, and frame selection.</summary>
    public class PlayerAnimationLogicTests
    {
        private const float Dt = 0.02f;
        private const float JumpDuration = 0.25f;
        private const float LandingDuration = 0.25f;

        private static PlayerAnimationLogic NewLogic() => new PlayerAnimationLogic(JumpDuration, LandingDuration);

        /// <summary>Runs the logic for the given number of seconds with constant inputs.</summary>
        private static void Run(PlayerAnimationLogic logic, float seconds, bool grounded, float vx, float vy)
        {
            int steps = (int)(seconds / Dt + 0.5f);
            for (int i = 0; i < steps; i++) logic.Tick(Dt, grounded, vx, vy);
        }

        // ---------- ground ----------

        [Test]
        public void StartsIdle()
        {
            Assert.AreEqual(PlayerAnimState.Idle, NewLogic().State);
        }

        [Test]
        public void OnTheGround_StandingStill_IsIdle()
        {
            var logic = NewLogic();
            Run(logic, 0.5f, true, 0f, 0f);
            Assert.AreEqual(PlayerAnimState.Idle, logic.State);
        }

        [Test]
        public void OnTheGround_Moving_IsRun_AndStoppingReturnsToIdle()
        {
            var logic = NewLogic();
            Run(logic, 0.2f, true, 7f, 0f);
            Assert.AreEqual(PlayerAnimState.Run, logic.State);
            Run(logic, 0.2f, true, 0f, 0f);
            Assert.AreEqual(PlayerAnimState.Idle, logic.State);
        }

        [Test]
        public void RunningLeft_IsAlsoRun()
        {
            var logic = NewLogic();
            Run(logic, 0.2f, true, -7f, 0f);
            Assert.AreEqual(PlayerAnimState.Run, logic.State);
        }

        [Test]
        public void TinyDrift_IsNotRun()
        {
            var logic = NewLogic();
            Run(logic, 0.2f, true, 0.05f, 0f);
            Assert.AreEqual(PlayerAnimState.Idle, logic.State);
        }

        // ---------- the jump arc ----------

        [Test]
        public void LeavingTheGroundUpward_PlaysJump_ThenRise()
        {
            var logic = NewLogic();
            Run(logic, 0.1f, true, 0f, 0f);

            logic.Tick(Dt, false, 0f, 10f);
            Assert.AreEqual(PlayerAnimState.Jump, logic.State);

            Run(logic, JumpDuration + 0.1f, false, 0f, 8f);
            Assert.AreEqual(PlayerAnimState.Rise, logic.State);
        }

        [Test]
        public void LaunchFrame_WhereTheGroundCheckStillReportsContact_IsAlreadyJump()
        {
            var logic = NewLogic();
            Run(logic, 0.1f, true, 0f, 0f);
            logic.Tick(Dt, true, 0f, 10f); // grounded flag lags one step behind the velocity
            Assert.AreEqual(PlayerAnimState.Jump, logic.State);
        }

        [Test]
        public void PassingTheTop_PlaysFall()
        {
            var logic = NewLogic();
            logic.Tick(Dt, false, 0f, 10f);
            Run(logic, 0.5f, false, 0f, 5f);
            Assert.AreEqual(PlayerAnimState.Rise, logic.State);

            logic.Tick(Dt, false, 0f, -3f);
            Assert.AreEqual(PlayerAnimState.Fall, logic.State);
        }

        [Test]
        public void NearTheTop_TheCurrentAirAnimationContinues_NoFlicker()
        {
            var logic = NewLogic();
            logic.Tick(Dt, false, 0f, 10f);
            Run(logic, 0.5f, false, 0f, 5f);
            Assert.AreEqual(PlayerAnimState.Rise, logic.State);

            logic.Tick(Dt, false, 0f, 0.2f);
            Assert.AreEqual(PlayerAnimState.Rise, logic.State, "slightly up: still rising");
            logic.Tick(Dt, false, 0f, -0.2f);
            Assert.AreEqual(PlayerAnimState.Rise, logic.State, "slightly down: not falling yet");
            logic.Tick(Dt, false, 0f, -0.6f);
            Assert.AreEqual(PlayerAnimState.Fall, logic.State);
        }

        [Test]
        public void WalkingOffALedge_PlaysFall_NotJump()
        {
            var logic = NewLogic();
            Run(logic, 0.2f, true, 5f, 0f);
            logic.Tick(Dt, false, 5f, 0f);
            Assert.AreEqual(PlayerAnimState.Fall, logic.State);
        }

        [Test]
        public void FallingThenRisingAgain_RestartsTheJump()
        {
            var logic = NewLogic();
            logic.Tick(Dt, false, 0f, -5f);
            Assert.AreEqual(PlayerAnimState.Fall, logic.State);
            logic.Tick(Dt, false, 0f, 8f);
            Assert.AreEqual(PlayerAnimState.Jump, logic.State);
        }

        [Test]
        public void ShortHop_LandsBeforeTheJumpAnimationEnds()
        {
            var logic = NewLogic();
            logic.Tick(Dt, false, 0f, 6f);
            Assert.AreEqual(PlayerAnimState.Jump, logic.State);
            logic.Tick(Dt, true, 0f, 0f);
            Assert.AreEqual(PlayerAnimState.Landing, logic.State);
        }

        // ---------- landing ----------

        [Test]
        public void Touchdown_PlaysLanding_ThenIdleOnceItEnds()
        {
            var logic = NewLogic();
            logic.Tick(Dt, false, 0f, -6f);
            logic.Tick(Dt, true, 0f, 0f);
            Assert.AreEqual(PlayerAnimState.Landing, logic.State);

            Run(logic, LandingDuration - 0.1f, true, 0f, 0f);
            Assert.AreEqual(PlayerAnimState.Landing, logic.State, "still landing partway through");

            Run(logic, 0.2f, true, 0f, 0f);
            Assert.AreEqual(PlayerAnimState.Idle, logic.State);
        }

        [Test]
        public void Landing_IsCutShortByMoving_SoItNeverDelaysMovement()
        {
            var logic = NewLogic();
            logic.Tick(Dt, false, 0f, -6f);
            logic.Tick(Dt, true, 4f, 0f);
            Assert.AreEqual(PlayerAnimState.Landing, logic.State);

            logic.Tick(Dt, true, 4f, 0f);
            Assert.AreEqual(PlayerAnimState.Run, logic.State);
        }

        [Test]
        public void LeavingTheGroundDuringLanding_GoesBackToTheAir()
        {
            var logic = NewLogic();
            logic.Tick(Dt, false, 0f, -6f);
            logic.Tick(Dt, true, 0f, 0f);
            Assert.AreEqual(PlayerAnimState.Landing, logic.State);

            logic.Tick(Dt, false, 0f, 9f);
            Assert.AreEqual(PlayerAnimState.Jump, logic.State);
        }

        [Test]
        public void TimeInState_ResetsOnEveryChange()
        {
            var logic = NewLogic();
            Run(logic, 0.3f, true, 0f, 0f);
            Assert.Greater(logic.TimeInState, 0.25f);
            logic.Tick(Dt, true, 5f, 0f);
            Assert.AreEqual(PlayerAnimState.Run, logic.State);
            Assert.AreEqual(0f, logic.TimeInState);
        }

        // ---------- frame selection ----------

        [Test]
        public void FrameIndex_Looping_WrapsAround()
        {
            Assert.AreEqual(0, PlayerAnimationLogic.FrameIndex(0f, 10f, 4, true));
            Assert.AreEqual(1, PlayerAnimationLogic.FrameIndex(0.1f, 10f, 4, true));
            Assert.AreEqual(3, PlayerAnimationLogic.FrameIndex(0.35f, 10f, 4, true));
            Assert.AreEqual(0, PlayerAnimationLogic.FrameIndex(0.4f, 10f, 4, true));
            Assert.AreEqual(1, PlayerAnimationLogic.FrameIndex(1.35f, 10f, 4, true));
        }

        [Test]
        public void FrameIndex_OneShot_HoldsTheLastFrame()
        {
            Assert.AreEqual(3, PlayerAnimationLogic.FrameIndex(0.4f, 10f, 4, false));
            Assert.AreEqual(3, PlayerAnimationLogic.FrameIndex(5f, 10f, 4, false));
        }

        // ---------- hurt and death ----------

        private static void RunStatus(PlayerAnimationLogic logic, float seconds, bool grounded, float vx, float vy, bool hurt, bool dead)
        {
            int steps = (int)(seconds / Dt + 0.5f);
            for (int i = 0; i < steps; i++) logic.Tick(Dt, grounded, vx, vy, hurt, dead);
        }

        [Test]
        public void Hurt_OverridesRunning_ThenReturnsToTheGroundState()
        {
            var logic = NewLogic();
            Run(logic, 0.2f, true, 7f, 0f);
            RunStatus(logic, 0.1f, true, 7f, 0f, hurt: true, dead: false);
            Assert.AreEqual(PlayerAnimState.Hurt, logic.State, "the hurt pose wins over running");

            RunStatus(logic, 0.1f, true, 7f, 0f, hurt: false, dead: false);
            Assert.AreEqual(PlayerAnimState.Run, logic.State, "still moving once the hurt ends");
        }

        [Test]
        public void Hurt_ResetsTheClock_SoTheOneShotStartsFromItsFirstFrame()
        {
            var logic = NewLogic();
            Run(logic, 0.5f, true, 0f, 0f);
            logic.Tick(Dt, true, 0f, 0f, hurt: true);
            Assert.AreEqual(PlayerAnimState.Hurt, logic.State);
            Assert.AreEqual(0f, logic.TimeInState, 0.0001f);
            RunStatus(logic, 0.2f, true, 0f, 0f, hurt: true, dead: false);
            Assert.AreEqual(0.2f, logic.TimeInState, 0.001f, "keeps counting while hurt, so the frames advance");
        }

        [Test]
        public void Hurt_InTheAir_ThenFalls_WhenItEnds()
        {
            var logic = NewLogic();
            Run(logic, 0.1f, false, 0f, -6f);
            RunStatus(logic, 0.1f, false, 0f, -6f, hurt: true, dead: false);
            Assert.AreEqual(PlayerAnimState.Hurt, logic.State);

            RunStatus(logic, 0.1f, false, 0f, -6f, hurt: false, dead: false);
            Assert.AreEqual(PlayerAnimState.Fall, logic.State);
        }

        [Test]
        public void Dead_WinsOverHurt_AndStaysDead()
        {
            var logic = NewLogic();
            RunStatus(logic, 0.1f, true, 0f, 0f, hurt: true, dead: false);
            RunStatus(logic, 0.1f, true, 0f, 0f, hurt: true, dead: true);
            Assert.AreEqual(PlayerAnimState.Dead, logic.State);

            RunStatus(logic, 1f, true, 7f, 0f, hurt: false, dead: true);
            Assert.AreEqual(PlayerAnimState.Dead, logic.State, "movement input does not get her up");
            Assert.AreEqual(1f, logic.TimeInState, 0.01f, "the clock keeps running, so the death plays through");
        }

        [Test]
        public void Revived_ReturnsToIdle()
        {
            var logic = NewLogic();
            RunStatus(logic, 0.5f, true, 0f, 0f, hurt: false, dead: true);
            RunStatus(logic, 0.1f, true, 0f, 0f, hurt: false, dead: false);
            Assert.AreEqual(PlayerAnimState.Idle, logic.State);
        }

        // ---------- whip pose ----------

        [Test]
        public void WhipFrame_Extending_StepsThroughTheFirstFrames()
        {
            // Six frames, four of them for the extension: each gets a quarter of it.
            Assert.AreEqual(0, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Extending, 0f, 6, 4));
            Assert.AreEqual(1, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Extending, 0.3f, 6, 4));
            Assert.AreEqual(2, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Extending, 0.6f, 6, 4));
            Assert.AreEqual(3, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Extending, 0.8f, 6, 4));
            Assert.AreEqual(3, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Extending, 1f, 6, 4), "the end of the phase stays in range");
        }

        [Test]
        public void WhipFrame_Holding_KeepsTheFullyExtendedPose()
        {
            Assert.AreEqual(3, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Holding, 0f, 6, 4));
            Assert.AreEqual(3, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Holding, 0.9f, 6, 4));
        }

        [Test]
        public void WhipFrame_Retracting_PlaysTheRemainingFrames()
        {
            Assert.AreEqual(4, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Retracting, 0f, 6, 4));
            Assert.AreEqual(4, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Retracting, 0.4f, 6, 4));
            Assert.AreEqual(5, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Retracting, 0.6f, 6, 4));
            Assert.AreEqual(5, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Retracting, 1f, 6, 4));
        }

        [Test]
        public void WhipFrame_BadInputs_StayInRange()
        {
            Assert.AreEqual(0, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Extending, 0.5f, 0, 4), "no frames");
            Assert.AreEqual(3, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Retracting, 0.5f, 4, 4), "no retract frames: hold the last");
            Assert.AreEqual(0, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Extending, 0.9f, 4, 0), "extend count below one");
            Assert.AreEqual(3, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Extending, 5f, 4, 9), "progress and extend count too big");
            Assert.AreEqual(0, PlayerAnimationLogic.WhipFrameIndex(SwingPhase.Extending, -1f, 6, 4), "negative progress");
        }

        [Test]
        public void FrameIndex_BadInputs_StayInRange()
        {
            Assert.AreEqual(0, PlayerAnimationLogic.FrameIndex(1f, 10f, 0, true), "no frames");
            Assert.AreEqual(0, PlayerAnimationLogic.FrameIndex(-1f, 10f, 4, true), "negative time");
            Assert.AreEqual(0, PlayerAnimationLogic.FrameIndex(1f, 0f, 4, true), "zero speed");
        }
    }
}
