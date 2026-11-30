using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KinkedFury.Whip;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace KinkedFury.Tests
{
    /// <summary>
    /// Whip controls with simulated key presses: J/K/L each select and swing their own slot, other swing inputs
    /// are inactive in loadout mode, and inside the drawing menu the same keys only select a slot.
    /// </summary>
    public class WhipSwingControlTests : InputTestFixture
    {
        private Keyboard keyboard;
        private Mouse mouse;
        private GameObject root;
        private WhipAttack attack;
        private WhipLoadoutHolder holder;
        private Transform hand;
        private SpriteRenderer playerRenderer;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();

            root = new GameObject("Test Root");
            holder = new GameObject("Holder").AddComponent<WhipLoadoutHolder>();
            holder.transform.SetParent(root.transform);

            // Inactive while wiring so Start sees the assigned references.
            var player = new GameObject("Player");
            player.transform.SetParent(root.transform);
            playerRenderer = player.AddComponent<SpriteRenderer>();
            player.SetActive(false);
            hand = new GameObject("Hand").transform;
            hand.SetParent(player.transform, false);
            attack = player.AddComponent<WhipAttack>();
            Set(attack, "loadoutSource", holder);
            Set(attack, "hand", hand);
            player.SetActive(true);
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(root);
            var eventSystem = Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (eventSystem != null) Object.DestroyImmediate(eventSystem.gameObject);
            base.TearDown();
        }

        private static void Set(object target, string field, object value)
        {
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }

        private static WhipShape StraightShape()
        {
            var points = new List<Vector2> { Vector2.zero, new Vector2(6f, 0f) };
            return WhipShape.FromPoints(points, WhipStatCalculator.Calculate(points, new WhipStatTuning()));
        }

        private IEnumerator PressAndRelease(UnityEngine.InputSystem.Controls.ButtonControl key)
        {
            Press(key);
            yield return null; // one frame so the Update that reads wasPressedThisFrame runs
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PressingK_SelectsSlotTwo_AndSwingsIt()
        {
            holder.Loadout.SetShape(1, StraightShape());
            yield return null; // let Start run

            Press(keyboard.kKey);
            yield return null;

            Assert.AreEqual(1, holder.Loadout.Selected);
            Assert.IsTrue(attack.IsSwinging);
        }

        [UnityTest]
        public IEnumerator PressingKeyForEmptySlot_SelectsIt_ButDoesNotSwing()
        {
            yield return null;

            Press(keyboard.lKey);
            yield return null;

            Assert.AreEqual(2, holder.Loadout.Selected);
            Assert.IsFalse(attack.IsSwinging);
        }

        [UnityTest]
        public IEnumerator PressingAnotherSlotKey_DuringSwing_IsIgnored()
        {
            holder.Loadout.SetShape(0, StraightShape());
            holder.Loadout.SetShape(1, StraightShape());
            yield return null;

            Press(keyboard.jKey);
            yield return null;
            Assert.IsTrue(attack.IsSwinging);
            Release(keyboard.jKey);

            Press(keyboard.kKey);
            yield return null;

            Assert.AreEqual(0, holder.Loadout.Selected, "the second press must not change the slot mid-swing");
        }

        [UnityTest]
        public IEnumerator FKeyAndRightMouse_NoLongerSwing_WhenUsingLoadout()
        {
            holder.Loadout.SetShape(0, StraightShape());
            yield return null;

            yield return PressAndRelease(keyboard.fKey);
            Assert.IsFalse(attack.IsSwinging);

            yield return PressAndRelease(mouse.rightButton);
            Assert.IsFalse(attack.IsSwinging);
        }

        [UnityTest]
        public IEnumerator InsideTheMenu_SlotKeysOnlySelect_AndDoNotSwing()
        {
            holder.Loadout.SetShape(1, StraightShape());

            var menuObject = new GameObject("Menu");
            menuObject.transform.SetParent(root.transform);
            menuObject.SetActive(false);
            var menu = menuObject.AddComponent<WhipDrawingMenu>();
            Set(menu, "loadoutHolder", holder);
            Set(menu, "playerVisual", playerRenderer);
            Set(menu, "hand", hand);
            Set(menu, "disableWhileOpen", new Behaviour[] { attack });
            menuObject.SetActive(true);
            yield return null;

            menu.Open();
            Press(keyboard.kKey);
            yield return null;

            Assert.AreEqual(1, holder.Loadout.Selected, "K should select slot two inside the menu");
            Assert.IsFalse(attack.IsSwinging, "the whip must not swing while the menu is open");
            menu.Close();
        }
    }
}
