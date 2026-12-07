using System;
using UnityEngine;

namespace KinkedFury.Animation
{
    /// <summary>
    /// Plays the clips of a <see cref="SpriteClipSet"/> on this object's SpriteRenderer. Other scripts (enemy
    /// behaviour) call <see cref="Play"/> and <see cref="Face"/>; one-shot clips raise <see cref="Finished"/> so
    /// behaviour can move on (for example back to idle after an attack, or remove the enemy after its death).
    /// Time-based, so it freezes while the game is paused.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteClipPlayer : MonoBehaviour
    {
        [SerializeField] private SpriteClipSet clips;
        [Tooltip("The clip that plays when the object appears. Leave empty to start on nothing.")]
        [SerializeField] private string startClip = "idle";

        private SpriteRenderer spriteRenderer;
        private SpriteClip current;
        private float elapsed;

        /// <summary>Raised once when a one-shot clip reaches its last frame, with that clip's name.</summary>
        public event Action<string> Finished;

        public string CurrentClip => current == null ? null : current.name;
        public int CurrentFrameIndex { get; private set; }
        public bool IsFinished { get; private set; }

        private SpriteRenderer Renderer
        {
            get
            {
                if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
                return spriteRenderer;
            }
        }

        private void Awake()
        {
            if (clips != null && !string.IsNullOrEmpty(startClip)) Play(startClip);
        }

        /// <summary>
        /// Starts a clip. Asking for the clip that is already playing does nothing (so a behaviour can call this
        /// every frame), unless it is a finished one-shot or <paramref name="restart"/> is set. False if unknown.
        /// </summary>
        public bool Play(string clipName, bool restart = false)
        {
            if (clips == null || !clips.TryGet(clipName, out SpriteClip clip))
            {
                Debug.LogWarning($"{name}: no clip called '{clipName}'.", this);
                return false;
            }
            if (!restart && clip == current && !IsFinished) return true;

            current = clip;
            elapsed = 0f;
            CurrentFrameIndex = 0;
            IsFinished = false;
            if (clip.FrameCount > 0) Renderer.sprite = clip.frames[0];
            return true;
        }

        /// <summary>Turns the sprite to face right or left, whichever way the art was drawn.</summary>
        public void Face(bool facingRight)
        {
            bool artFacesRight = clips == null || clips.ArtFacesRight;
            Renderer.flipX = facingRight != artFacesRight;
        }

        private void Update()
        {
            if (current == null || IsFinished) return;

            elapsed += Time.deltaTime;
            CurrentFrameIndex = SpriteClipTimeline.FrameIndex(elapsed, current.FrameCount, current.framesPerSecond, current.loop, out bool done);
            if (current.FrameCount > 0) Renderer.sprite = current.frames[CurrentFrameIndex];
            if (!done) return;

            IsFinished = true;
            Finished?.Invoke(current.name);
        }
    }
}
