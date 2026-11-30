using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KinkedFury.Cameras
{
    /// <summary>
    /// Follows a target (the player) with a dead zone, smooth easing and level bounds, and snaps the camera to
    /// whole screen pixels so pixel art does not shimmer. Put it on the camera. While time is paused (the whip
    /// drawing menu) the camera holds still.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;

        [Header("Feel")]
        [Tooltip("Easing speed in 1/seconds: higher is tighter, 0 jumps straight to the target.")]
        [SerializeField, Min(0f)] private float followSpeed = 8f;
        [Tooltip("Half-size of the box around the camera centre inside which the target can move without the camera reacting, in world units.")]
        [SerializeField] private Vector2 deadZoneHalfSize = new Vector2(1.5f, 3.5f);
        [Tooltip("Shifts what the camera aims at relative to the target, for example upward to show more of what is ahead.")]
        [SerializeField] private Vector2 offset = Vector2.zero;

        [Header("Limits")]
        [Tooltip("Keep the whole view inside the bounds below.")]
        [SerializeField] private bool useBounds = true;
        [Tooltip("Lower-left corner of the area the camera may show, in world units.")]
        [SerializeField] private Vector2 boundsMin = new Vector2(-20f, -5f);
        [Tooltip("Upper-right corner of the area the camera may show, in world units.")]
        [SerializeField] private Vector2 boundsMax = new Vector2(20f, 40f);

        [Header("Pixel snapping")]
        [Tooltip("Round the camera position to whole screen pixels (needs the pixel-perfect camera; otherwise no effect).")]
        [SerializeField] private bool snapToPixels = true;

        private Camera cam;
        private PixelPerfectCamera pixelPerfect;
        private Vector2 smoothed; // unsnapped position the easing works on, so snapping can never stall the camera

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        private void Start()
        {
            cam = GetComponent<Camera>();
            pixelPerfect = GetComponent<PixelPerfectCamera>();
            if (target != null) JumpToTarget();
        }

        /// <summary>Puts the camera straight on the target (within the bounds), with no easing.</summary>
        public void JumpToTarget()
        {
            smoothed = Clamp(AimPoint());
            Apply();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector2 aim = AimPoint();
            var desired = new Vector2(
                CameraFollowMath.DeadZone(smoothed.x, aim.x, deadZoneHalfSize.x),
                CameraFollowMath.DeadZone(smoothed.y, aim.y, deadZoneHalfSize.y));

            smoothed = Vector2.Lerp(smoothed, desired, CameraFollowMath.SmoothingFactor(followSpeed, Time.deltaTime));
            smoothed = Clamp(smoothed);
            Apply();
        }

        private Vector2 AimPoint() => (Vector2)target.position + offset;

        private Vector2 Clamp(Vector2 position)
        {
            if (!useBounds) return position;
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            return new Vector2(
                CameraFollowMath.ClampAxis(position.x, boundsMin.x, boundsMax.x, halfWidth),
                CameraFollowMath.ClampAxis(position.y, boundsMin.y, boundsMax.y, halfHeight));
        }

        private void Apply()
        {
            float step = SnapStep();
            transform.position = new Vector3(
                CameraFollowMath.Snap(smoothed.x, step),
                CameraFollowMath.Snap(smoothed.y, step),
                transform.position.z);
        }

        /// <summary>World size of one screen pixel under the pixel-perfect camera, or 0 when snapping does not apply.</summary>
        private float SnapStep()
        {
            if (!snapToPixels || pixelPerfect == null || !pixelPerfect.isActiveAndEnabled) return 0f;
            int screenPixelsPerArtPixel = pixelPerfect.pixelRatio;
            if (screenPixelsPerArtPixel <= 0 || pixelPerfect.assetsPPU <= 0) return 0f;
            return 1f / (pixelPerfect.assetsPPU * screenPixelsPerArtPixel);
        }
    }
}
