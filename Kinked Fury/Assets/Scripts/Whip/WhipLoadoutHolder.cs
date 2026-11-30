using UnityEngine;
using UnityEngine.InputSystem;

namespace KinkedFury.Whip
{
    /// <summary>
    /// Scene owner of the whip loadout and the J/K/L slot keys' definitions. In game WhipAttack turns those keys
    /// into swings of the matching slot; in the drawing menu they select the slot being edited. Also draws a small
    /// slot readout while the menu is closed, marking the slot used last.
    /// </summary>
    public class WhipLoadoutHolder : MonoBehaviour
    {
        private static readonly Key[] SlotKeys = { Key.J, Key.K, Key.L };
        private static readonly string[] SlotLabels = { "J", "K", "L" };

        public WhipLoadout Loadout { get; } = new WhipLoadout();

        /// <summary>The drawing menu hides the in-game readout while it is open.</summary>
        public bool HudVisible { get; set; } = true;

        public static string SlotLabel(int slot) => SlotLabels[slot];

        /// <summary>The key bound to a slot: J, K, L for slots 1-3.</summary>
        public static Key SlotKey(int slot) => SlotKeys[slot];

        public bool TryGetSelectedShape(out WhipShape shape) => Loadout.TryGetSelectedShape(out shape);

        private GUIStyle labelStyle;

        private void OnGUI()
        {
            if (!HudVisible) return;
            labelStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = Color.white } };

            string text = "Swing:";
            for (int i = 0; i < WhipLoadout.SlotCount; i++)
            {
                string marker = Loadout.GetShape(i) != null ? "" : " (empty)";
                text += i == Loadout.Selected ? $"  [{SlotLabels[i]}{marker}]" : $"  {SlotLabels[i]}{marker}";
            }
            GUI.Label(new Rect(12, 8, 700, 28), text, labelStyle);
        }
    }
}
