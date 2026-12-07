using System;
using UnityEngine;

namespace KinkedFury.Animation
{
    /// <summary>One named animation: its frames, how fast they play, and whether it repeats.</summary>
    [Serializable]
    public class SpriteClip
    {
        public string name;
        public Sprite[] frames;
        [Min(0.1f)] public float framesPerSecond = 10f;
        [Tooltip("Looping clips (idle, walk) repeat. One-shots (attack, hurt, death) stop on their last frame.")]
        public bool loop = true;

        public int FrameCount => frames == null ? 0 : frames.Length;
        public float Duration => FrameCount == 0 ? 0f : FrameCount / framesPerSecond;
    }
}
