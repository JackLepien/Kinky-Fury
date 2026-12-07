using KinkedFury.Controller;
using UnityEngine;

namespace KinkedFury.Level
{
    /// <summary>
    /// The end of the level. A trigger zone: when the player touches it, "LEVEL COMPLETE" shows on screen.
    /// Needs a Collider2D set to Is Trigger on the same object.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LevelExit : MonoBehaviour
    {
        public bool Reached { get; private set; }

        private GUIStyle style;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() != null) Reached = true;
        }

        private void OnGUI()
        {
            if (!Reached) return;
            style ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 48,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white },
            };
            GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), "LEVEL COMPLETE", style);
        }
    }
}
