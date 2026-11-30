using System;
using System.Collections.Generic;
using KinkedFury.Whip;
using NUnit.Framework;
using UnityEngine;

namespace KinkedFury.Tests
{
    /// <summary>Slot rules for the whip loadout, and the drawing-panel coordinate maths.</summary>
    public class WhipLoadoutTests
    {
        private static WhipShape MakeShape(float length)
        {
            var points = new List<Vector2> { Vector2.zero, new Vector2(length, 0f) };
            return WhipShape.FromPoints(points, WhipStatCalculator.Calculate(points, new WhipStatTuning()));
        }

        [Test]
        public void NewLoadout_AllSlotsEmpty_FirstSelected()
        {
            var loadout = new WhipLoadout();
            for (int i = 0; i < WhipLoadout.SlotCount; i++) Assert.IsNull(loadout.GetShape(i));
            Assert.AreEqual(0, loadout.Selected);
            Assert.IsFalse(loadout.TryGetSelectedShape(out _));
        }

        [Test]
        public void SetShape_StoresInThatSlotOnly()
        {
            var loadout = new WhipLoadout();
            WhipShape shape = MakeShape(5f);
            loadout.SetShape(1, shape);
            Assert.AreSame(shape, loadout.GetShape(1));
            Assert.IsNull(loadout.GetShape(0));
            Assert.IsNull(loadout.GetShape(2));
        }

        [Test]
        public void SetShape_OverwritesExistingShape()
        {
            var loadout = new WhipLoadout();
            loadout.SetShape(0, MakeShape(3f));
            WhipShape replacement = MakeShape(8f);
            loadout.SetShape(0, replacement);
            Assert.AreSame(replacement, loadout.GetShape(0));
        }

        [Test]
        public void Clear_EmptiesOnlyThatSlot()
        {
            var loadout = new WhipLoadout();
            loadout.SetShape(0, MakeShape(3f));
            loadout.SetShape(2, MakeShape(4f));
            loadout.Clear(0);
            Assert.IsNull(loadout.GetShape(0));
            Assert.IsNotNull(loadout.GetShape(2));
        }

        [Test]
        public void TryGetSelectedShape_FollowsSelection()
        {
            var loadout = new WhipLoadout();
            WhipShape second = MakeShape(6f);
            loadout.SetShape(1, second);
            Assert.IsFalse(loadout.TryGetSelectedShape(out _)); // slot 0 selected and empty
            loadout.Select(1);
            Assert.IsTrue(loadout.TryGetSelectedShape(out WhipShape found));
            Assert.AreSame(second, found);
        }

        [Test]
        public void Changed_FiresOnSetClearAndRealSelectionChange_NotOnReselect()
        {
            var loadout = new WhipLoadout();
            int count = 0;
            loadout.Changed += () => count++;
            loadout.SetShape(0, MakeShape(3f));
            loadout.Clear(0);
            loadout.Select(2);
            loadout.Select(2); // already selected: no event
            Assert.AreEqual(3, count);
        }

        [Test]
        public void OutOfRangeSlots_Throw()
        {
            var loadout = new WhipLoadout();
            Assert.Throws<ArgumentOutOfRangeException>(() => loadout.GetShape(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => loadout.SetShape(WhipLoadout.SlotCount, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => loadout.Select(3));
        }

        // ---------- drawing space ----------

        [Test]
        public void DrawingSpace_RoundTripsPixelsAndUnits()
        {
            var space = new WhipDrawingSpace(36f, new Vector2(20f, 7f));
            Vector2 units = new Vector2(2.5f, -1.25f);
            Vector2 back = space.ToUnits(space.ToPixels(units));
            Assert.AreEqual(units.x, back.x, 0.0001f);
            Assert.AreEqual(units.y, back.y, 0.0001f);
        }

        [Test]
        public void DrawingSpace_AnchorIsTheUnitOrigin()
        {
            var space = new WhipDrawingSpace(36f, new Vector2(20f, 7f));
            Assert.AreEqual(Vector2.zero, space.ToUnits(new Vector2(20f, 7f)));
        }

        [Test]
        public void DrawingSpace_OneUnitIsPixelsPerUnitPixels()
        {
            var space = new WhipDrawingSpace(36f, new Vector2(20f, 7f));
            Assert.AreEqual(new Vector2(56f, 7f), space.ToPixels(Vector2.right));
        }

        [Test]
        public void DrawingSpace_IsNearAnchor_UsesRadiusInUnits()
        {
            var space = new WhipDrawingSpace(36f, new Vector2(20f, 7f));
            Assert.IsTrue(space.IsNearAnchor(new Vector2(20f + 20f, 7f), 0.6f));  // 0.56 units away
            Assert.IsFalse(space.IsNearAnchor(new Vector2(20f + 24f, 7f), 0.6f)); // 0.67 units away
        }

        // ---------- pixel-snapped grid ----------

        [TestCase(0.44f, 16f, 483.37f, 12.3f)]
        [TestCase(0.44f, 16f, 480.0f, 0.0f)]
        [TestCase(1.0f, 36f, 960.25f, 20.1f)]
        [TestCase(1.7f, 61f, 1000.9f, -7.7f)]
        public void GridLines_AreWholePixelsApart_AndCentredOnPixels(float scale, float cell, float panelCentre, float anchor)
        {
            // Convert each line back to screen pixels, as the renderer sees it.
            float previous = float.NaN;
            for (int k = -10; k <= 10; k++)
            {
                float local = WhipDrawingSpace.GridLineCoordinate(panelCentre, anchor, k, cell, scale);
                float screen = panelCentre + local * scale;
                Assert.AreEqual(0.5f, screen - Mathf.Floor(screen), 0.001f, $"line {k} is not centred on a pixel");
                if (!float.IsNaN(previous)) Assert.AreEqual(cell, screen - previous, 0.001f, $"gap before line {k} is uneven");
                previous = screen;
            }
        }

        // ---------- zoom to fit the maximum whip ----------

        [TestCase(1.0f, 12f, 0.5f)]
        [TestCase(0.44f, 12f, 0.5f)]
        [TestCase(1.7f, 12f, 0.5f)]
        [TestCase(1.0f, 20f, 0.25f)] // a longer cap zooms out automatically
        public void Zoom_FullLengthWhipInAnyDirection_StaysInsidePanelWithMargin(float scale, float maxLength, float margin)
        {
            var panel = new Vector2(1020f, 1020f);
            var offset = new Vector2(0.55f, 0.2f);
            float fit = WhipDrawingSpace.FitPixelsPerUnit(panel, offset, maxLength, margin);
            float cell = Mathf.Floor(fit * scale);          // whole screen pixels per unit, as the menu does
            float unitPixels = cell / scale;
            var space = new WhipDrawingSpace(unitPixels, offset * unitPixels);

            // Distance from the anchor to each edge, in whip units.
            Vector2 half = panel * 0.5f;
            float toRight = (half.x - space.AnchorPixels.x) / unitPixels;
            float toLeft = (half.x + space.AnchorPixels.x) / unitPixels;
            float toTop = (half.y - space.AnchorPixels.y) / unitPixels;
            float toBottom = (half.y + space.AnchorPixels.y) / unitPixels;
            float tightest = Mathf.Min(Mathf.Min(toRight, toLeft), Mathf.Min(toTop, toBottom));

            Assert.GreaterOrEqual(tightest - maxLength, margin - 0.001f, "the whip tip could reach the edge");
            // And it is "just enough": less than one extra whip unit of slack beyond the requested margin.
            Assert.LessOrEqual(tightest - maxLength, margin + 1f, "the panel is zoomed out more than needed");
        }

        // ---------- minimum whip length ----------

        [Test]
        public void MinLength_IsThirtyPercentOfMaxByDefault()
        {
            var tuning = new WhipStatTuning();
            Assert.AreEqual(0.3f, tuning.minLengthFraction, 0.0001f);
            Assert.AreEqual(3.6f, tuning.MinLength, 0.0001f); // 30% of the default 12
        }

        [Test]
        public void MinLength_FollowsMaxLength()
        {
            var tuning = new WhipStatTuning { maxLength = 20f };
            Assert.AreEqual(6f, tuning.MinLength, 0.0001f);
        }
    }
}
