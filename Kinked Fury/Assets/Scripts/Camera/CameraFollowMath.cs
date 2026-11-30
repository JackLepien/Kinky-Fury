using UnityEngine;

namespace KinkedFury.Cameras
{
    /// <summary>The camera follow rules as plain per-axis maths, so every rule is unit tested.</summary>
    public static class CameraFollowMath
    {
        /// <summary>
        /// Where the camera should be so the target stays inside a dead zone around the camera's centre:
        /// the camera does not move while the target is inside it, and otherwise moves just far enough to
        /// put the target on the zone's edge.
        /// </summary>
        public static float DeadZone(float camera, float target, float halfZone)
        {
            halfZone = Mathf.Max(halfZone, 0f);
            float offset = target - camera;
            if (offset > halfZone) return target - halfZone;
            if (offset < -halfZone) return target + halfZone;
            return camera;
        }

        /// <summary>
        /// Frame-rate independent easing factor (0..1) for Lerp: the same motion at any frame rate.
        /// A speed of 0 or less means no easing (jump straight to the goal); a zero delta time means no movement.
        /// </summary>
        public static float SmoothingFactor(float speed, float deltaTime)
        {
            if (speed <= 0f) return 1f;
            return 1f - Mathf.Exp(-speed * Mathf.Max(deltaTime, 0f));
        }

        /// <summary>
        /// Keeps the camera centre where its view stays inside [boundsMin, boundsMax]. If the view is larger than
        /// the bounds, the camera centres on them instead.
        /// </summary>
        public static float ClampAxis(float value, float boundsMin, float boundsMax, float halfView)
        {
            float low = boundsMin + halfView;
            float high = boundsMax - halfView;
            if (low > high) return (boundsMin + boundsMax) * 0.5f;
            return Mathf.Clamp(value, low, high);
        }

        /// <summary>Rounds to the nearest multiple of <paramref name="step"/> (no change if step is 0 or less).</summary>
        public static float Snap(float value, float step)
        {
            return step <= 0f ? value : Mathf.Round(value / step) * step;
        }
    }
}
