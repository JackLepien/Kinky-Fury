using UnityEngine;

namespace KinkedFury.Level
{
    /// <summary>
    /// Loops a set of sprites on this object's SpriteRenderer, for scenery such as torch flames.
    /// Time-based, so it freezes while the game is paused.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFlipbook : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField, Min(0.1f)] private float framesPerSecond = 8f;
        [Tooltip("Shifts where in the loop this one starts, so neighbouring torches do not flicker in step.")]
        [SerializeField] private float startOffsetSeconds;

        private SpriteRenderer spriteRenderer;

        private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            int index = Mathf.FloorToInt((Time.time + startOffsetSeconds) * framesPerSecond) % frames.Length;
            spriteRenderer.sprite = frames[index];
        }
    }
}
