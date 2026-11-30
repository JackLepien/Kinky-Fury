using System;

namespace KinkedFury.Whip
{
    /// <summary>
    /// The player's saved whip shapes: a fixed number of slots, one of which is selected for swinging.
    /// Plain C# (no scene dependencies) so slot rules are unit tested. Held for the play session only;
    /// saving to disk is a later step.
    /// </summary>
    public class WhipLoadout
    {
        public const int SlotCount = 3;

        private readonly WhipShape[] slots = new WhipShape[SlotCount];

        /// <summary>Index (0-based) of the slot used for swings.</summary>
        public int Selected { get; private set; }

        /// <summary>Raised when a slot's contents or the selected slot changes.</summary>
        public event Action Changed;

        /// <summary>The shape in a slot, or null if the slot is empty.</summary>
        public WhipShape GetShape(int slot)
        {
            CheckSlot(slot);
            return slots[slot];
        }

        public bool TryGetSelectedShape(out WhipShape shape)
        {
            shape = slots[Selected];
            return shape != null;
        }

        /// <summary>Stores a shape in a slot, replacing whatever was there. Passing null empties the slot.</summary>
        public void SetShape(int slot, WhipShape shape)
        {
            CheckSlot(slot);
            slots[slot] = shape;
            Changed?.Invoke();
        }

        public void Clear(int slot) => SetShape(slot, null);

        public void Select(int slot)
        {
            CheckSlot(slot);
            if (slot == Selected) return;
            Selected = slot;
            Changed?.Invoke();
        }

        private static void CheckSlot(int slot)
        {
            if (slot < 0 || slot >= SlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), slot, $"Slot must be 0..{SlotCount - 1}.");
            }
        }
    }
}
