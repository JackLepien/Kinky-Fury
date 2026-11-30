using System.Reflection;
using KinkedFury.Whip;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KinkedFury.Tests
{
    /// <summary>
    /// Smoke tests for the drawing menu's open/close behaviour. They prove the code-built UI constructs without
    /// errors and that pausing and re-enabling gameplay is symmetric. They do not exercise mouse drawing.
    /// Runs under InputTestFixture even though it simulates no input: the menu creates an EventSystem whose UI
    /// input actions would otherwise bind to the real devices, and that state leaked into the next
    /// InputTestFixture test (WhipFacingTests failed with "statePtr" null, but only in a full run).
    /// </summary>
    public class WhipDrawingMenuSmokeTests : InputTestFixture
    {
        private GameObject root;
        private WhipDrawingMenu menu;
        private WhipLoadoutHolder holder;
        private Behaviour gameplay;
        private float originalTimeScale;

        public override void Setup()
        {
            base.Setup();
            originalTimeScale = Time.timeScale;
            root = new GameObject("Test Root");

            var player = new GameObject("Player");
            player.transform.SetParent(root.transform);
            player.transform.localScale = new Vector3(1f, 2f, 1f);
            var renderer = player.AddComponent<SpriteRenderer>();
            gameplay = player.AddComponent<WhipLoadoutHolder>(); // any Behaviour works as the "gameplay" stand-in
            var hand = new GameObject("Hand").transform;
            hand.SetParent(player.transform, false);
            hand.localPosition = new Vector3(0.55f, 0.1f, 0f);

            holder = new GameObject("Holder").AddComponent<WhipLoadoutHolder>();
            holder.transform.SetParent(root.transform);

            // Inactive while wiring, because the menu's Awake needs its references already assigned.
            var menuObject = new GameObject("Menu");
            menuObject.transform.SetParent(root.transform);
            menuObject.SetActive(false);
            menu = menuObject.AddComponent<WhipDrawingMenu>();
            Set(menu, "loadoutHolder", holder);
            Set(menu, "playerVisual", renderer);
            Set(menu, "hand", hand);
            Set(menu, "disableWhileOpen", new Behaviour[] { gameplay });
            menuObject.SetActive(true);
        }

        public override void TearDown()
        {
            Time.timeScale = originalTimeScale;
            Object.DestroyImmediate(root);
            var eventSystem = Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (eventSystem != null) Object.DestroyImmediate(eventSystem.gameObject);
            base.TearDown();
        }

        private static void Set(object target, string field, object value)
        {
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }

        [Test]
        public void Awake_BuildsUi_AndStartsClosed()
        {
            Assert.IsFalse(menu.IsOpen);
            Assert.IsNotNull(menu.GetComponentInChildren<Canvas>(true));
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void Canvas_IsPixelPerfect_SoTextIsNotBlurry()
        {
            Assert.IsTrue(menu.GetComponentInChildren<Canvas>(true).pixelPerfect);
        }

        [Test]
        public void Open_PausesTime_DisablesGameplay_HidesHud()
        {
            menu.Open();
            Assert.IsTrue(menu.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsFalse(gameplay.enabled);
            Assert.IsFalse(holder.HudVisible);
            Assert.IsTrue(menu.GetComponentInChildren<Canvas>().gameObject.activeSelf);
        }

        [Test]
        public void Close_RestoresTime_Gameplay_AndHud()
        {
            menu.Open();
            menu.Close();
            Assert.IsFalse(menu.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(gameplay.enabled);
            Assert.IsTrue(holder.HudVisible);
        }

        [Test]
        public void Close_DoesNotEnableBehaviourThatWasAlreadyDisabled()
        {
            gameplay.enabled = false;
            menu.Open();
            menu.Close();
            Assert.IsFalse(gameplay.enabled);
        }

        [Test]
        public void Disable_WhileOpen_ResumesTime()
        {
            menu.Open();
            menu.enabled = false;
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void Open_BuildsSlotButtonsAndActionButtons()
        {
            menu.Open();
            // 3 slot buttons + save, clear, delete, close.
            Assert.AreEqual(7, menu.GetComponentsInChildren<Button>(true).Length);
        }
    
        [Test]
        public void Open_GeneratesGeometryForGridAndAnchorRing()
        {
            menu.Open();
            Canvas.ForceUpdateCanvases(); // run the UI rebuild so meshes exist

            foreach (string lineName in new[] { "Grid", "Grid Major", "Anchor" })
            {
                UILineGraphic lines = FindLines(lineName);
                Assert.IsNotNull(lines.canvasRenderer, $"{lineName} has no CanvasRenderer, so it would never be drawn.");
                Mesh mesh = lines.canvasRenderer.GetMesh();
                Assert.IsNotNull(mesh, $"{lineName} produced no mesh.");
                Assert.Greater(mesh.vertexCount, 0, $"{lineName} mesh is empty.");
            }
        }

        private UILineGraphic FindLines(string objectName)
        {
            foreach (UILineGraphic lines in menu.GetComponentsInChildren<UILineGraphic>(true))
            {
                if (lines.name == objectName) return lines;
            }
            Assert.Fail($"No line graphic named {objectName}.");
            return null;
        }
    }
}
