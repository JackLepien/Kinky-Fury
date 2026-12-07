namespace KinkedFury.Controller
{
    /// <summary>
    /// Whether the player has just been hit or has died, for the animation (and anything else that only watches
    /// the player). Implemented by PlayerHealth; a stand-in implementation drives the animator in tests.
    /// </summary>
    public interface IPlayerStatus
    {
        /// <summary>True for a short moment after taking a hit.</summary>
        bool IsHurt { get; }

        /// <summary>True once health has run out.</summary>
        bool IsDead { get; }
    }
}
