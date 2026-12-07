using UnityEngine;

namespace KinkedFury.Animation
{
    /// <summary>
    /// All the animations of one character (for example the slime's idle, walk, attack, hurt and death), as an
    /// asset. Created by the editor menu Kinked Fury > Set Up Enemy Sprites from the sliced sprite sheets.
    /// </summary>
    [CreateAssetMenu(menuName = "Kinked Fury/Sprite Clip Set")]
    public class SpriteClipSet : ScriptableObject
    {
        [SerializeField] private SpriteClip[] clips = new SpriteClip[0];
        [Tooltip("True when the art is drawn facing right. The player flips the sprite to face the other way.")]
        [SerializeField] private bool artFacesRight = true;

        public bool ArtFacesRight => artFacesRight;
        public SpriteClip[] Clips => clips;

        public bool TryGet(string clipName, out SpriteClip clip)
        {
            foreach (SpriteClip candidate in clips)
            {
                if (candidate != null && candidate.name == clipName)
                {
                    clip = candidate;
                    return true;
                }
            }
            clip = null;
            return false;
        }
    }
}
