namespace KinkedFury.Controller
{
    public enum SwingPhase { None, Extending, Holding, Retracting }

    /// <summary>
    /// What the player's animation needs to know about a whip swing: which phase it is in and how far through
    /// that phase (0-1, by time). Implemented by WhipAttack; the animator plays the arm's pose from it, so the
    /// fist is fully out exactly when the whip is.
    /// </summary>
    public interface ISwingPose
    {
        SwingPhase Phase { get; }

        /// <summary>Progress through the current phase, 0 to 1, by time (not eased).</summary>
        float PhaseProgress { get; }
    }
}
