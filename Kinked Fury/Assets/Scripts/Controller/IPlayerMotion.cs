using UnityEngine;

namespace KinkedFury.Controller
{
    /// <summary>
    /// What the animation (and anything else that only watches the player) needs to know about its movement.
    /// Implemented by PlayerController; a stand-in implementation drives the animator in tests.
    /// </summary>
    public interface IPlayerMotion
    {
        bool IsGrounded { get; }

        /// <summary>1 = facing right, -1 = facing left.</summary>
        int Facing { get; }

        /// <summary>World units per second.</summary>
        Vector2 Velocity { get; }
    }
}
