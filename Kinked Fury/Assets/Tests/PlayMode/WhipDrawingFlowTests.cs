using System.Collections;
using System.Reflection;
using KinkedFury.Whip;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace KinkedFury.Tests
{
    /// <summary>
    /// End-to-end mouse drawing through the menu with simulated input: start-on-anchor rule, minimum length,
    /// accepted strokes, and saving to a slot. Stroke geometry is placed in screen pixels from the anchor and the
    /// menu's own scale, so the tests hold at any canvas size.
    /// </summary>
    public class WhipDrawingFlowTests : InputTestFixture
    {
        private Mouse mouse;
        private GameObject root;
        private WhipDrawingMenu menu;
        private WhipLoadoutHolder holder;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>(); // the menu's Update needs a keyboard present
            mouse = InputSystem.AddDevice<Mouse>();

            root = new GameObject("Test Root");
            holder = new GameObject("Holder").AddComponent<WhipLoadoutHolder>();
            holder.transform.SetParent(root.transform);

            var player = new GameObject("Player");
            player.transform.SetParent(root.transform);
            player.transform.localScale = new Vector3(1f, 2f, 1f);
            var renderer = player.AddComponent<SpriteRenderer>();
            var hand = new GameObject("Hand").transform;
            hand.SetParent(player.transform, false);
            hand.localPosition = new Vector3(0.55f, 0.1f, 0f);

            var menuObject = new GameObject("Menu");
            menuObject.transform.SetParent(root.transform);
            menuObject.SetActive(false);
            menu = menuObject.AddComponent<WhipDrawingMenu>();
            Set(menu, "loadoutHolder", holder);
            Set(menu, "playerVisual", renderer);
            Set(menu, "hand", hand);
            Set(menu, "disableWhileOpen", new Behaviour[0]);
            menuObject.SetActive(true);
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(root);
            var eventSystem = Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (eventSystem != null) Object.DestroyImmediate(eventSystem.gameObject);
            base.TearDown();
        }

        private static void Set(object target, string field, object value) => Field(target, field).SetValue(target, value);
        private static object Get(object target, string field) => Field(target, field).GetValue(target);
        private static FieldInfo Field(object target, string name) =>
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);

        private string Status => ((TMP_Text)Get(menu, "statusText")).text;
        private WhipShape Draft => (WhipShape)Get(menu, "draftShape");

        /// <summary>Screen position that is <paramref name="units"/> whip units from the anchor along <paramref name="direction"/>.</summary>
        private Vector2 ScreenPoint(Vector2 direction, float units)
        {
            var panel = (RectTransform)Get(menu, "panelRect");
            var space = (WhipDrawingSpace)Get(menu, "space");
            float canvasScale = panel.lossyScale.x; // screen pixels per canvas unit
            Vector2 anchorScreen = panel.TransformPoint(space.AnchorPixels);
            return anchorScreen + direction * units * space.PixelsPerUnit * canvasScale;
        }

        private IEnumerator Stroke(Vector2 start, Vector2 end)
        {
            Set(mouse.position, start);
            Press(mouse.leftButton);
            yield return null;
            Set(mouse.position, end);
            yield return null;
            Release(mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LongStrokeFromAnchor_BecomesADraft()
        {
            yield return null;
            menu.Open();
            yield return null;

            yield return Stroke(ScreenPoint(Vector2.right, 0f), ScreenPoint(Vector2.right, 6f));

            Assert.IsNotNull(Draft, "a 6-unit stroke should be accepted. Status: " + Status);
            Assert.AreEqual(6f, Draft.Stats.Length, 0.2f);
        }

        [UnityTest]
        public IEnumerator StrokeShorterThanMinimum_IsRejected_WithAMessage()
        {
            yield return null;
            menu.Open();
            yield return null;

            // Default minimum is 30% of 12 = 3.6 units; draw 2.
            yield return Stroke(ScreenPoint(Vector2.right, 0f), ScreenPoint(Vector2.right, 2f));

            Assert.IsNull(Draft);
            StringAssert.Contains("Too short", Status);
            StringAssert.Contains("3.6", Status);
        }

        [UnityTest]
        public IEnumerator StrokeJustOverMinimum_IsAccepted()
        {
            yield return null;
            menu.Open();
            yield return null;

            yield return Stroke(ScreenPoint(Vector2.right, 0f), ScreenPoint(Vector2.right, 3.8f));

            Assert.IsNotNull(Draft, "3.8 units is above the 3.6 minimum. Status: " + Status);
        }

        [UnityTest]
        public IEnumerator StrokeNotStartedOnAnchor_IsIgnored()
        {
            yield return null;
            menu.Open();
            yield return null;

            // Two whip units away from the anchor is outside the 0.6-unit ring.
            yield return Stroke(ScreenPoint(Vector2.up, 2f), ScreenPoint(Vector2.up, 8f));

            Assert.IsNull(Draft);
            StringAssert.Contains("anchor", Status);
        }

        [UnityTest]
        public IEnumerator DraftSavedToSelectedSlot_AppearsInLoadout_AndDraftIsConsumed()
        {
            yield return null;
            menu.Open();
            yield return null;
            holder.Loadout.Select(1);
            yield return null;

            yield return Stroke(ScreenPoint(Vector2.right, 0f), ScreenPoint(Vector2.right, 6f));
            Assert.IsNotNull(Draft);

            typeof(WhipDrawingMenu).GetMethod("SaveToSelectedSlot", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(menu, null);

            Assert.IsNotNull(holder.Loadout.GetShape(1));
            Assert.IsNull(holder.Loadout.GetShape(0));
            Assert.IsNull(Draft);
        }
    }
}
