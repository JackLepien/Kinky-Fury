using System.Collections.Generic;
using KinkedFury.Whip;
using NUnit.Framework;
using UnityEngine;

namespace KinkedFury.Tests
{
    /// <summary>Damage by position along the whip: 0.5x first third, 2x last half unit (tip), 1x between.</summary>
    public class WhipDamageZoneTests
    {
        private static WhipDamageProfile Default() => new WhipStatTuning().CreateProfile(10f);

        // ---------- zone boundaries on a max-length whip (12 units: root 0-4, body 4-11.5, tip 11.5-12) ----------

        [TestCase(0f, 0.5f)]
        [TestCase(2f, 0.5f)]
        [TestCase(3.99f, 0.5f)]
        [TestCase(4f, 1f)]
        [TestCase(7f, 1f)]
        [TestCase(11.49f, 1f)]
        [TestCase(11.5f, 2f)]
        [TestCase(11.8f, 2f)]
        [TestCase(12f, 2f)]
        public void Multiplier_OnAMaxLengthWhip(float distance, float expected)
        {
            Assert.AreEqual(expected, Default().MultiplierAt(distance, 12f), 1e-4f);
        }

        [TestCase(0f, 5f)]
        [TestCase(7f, 10f)]
        [TestCase(12f, 20f)]
        public void Damage_IsBaseTimesMultiplier(float distance, float expected)
        {
            Assert.AreEqual(expected, Default().DamageAt(distance, 12f), 1e-3f);
        }

        // ---------- the shortest legal whip: 3.6 units (root 0-1.2, body 1.2-3.1, tip 3.1-3.6) ----------

        [TestCase(0f, 0.5f)]
        [TestCase(1.19f, 0.5f)]
        [TestCase(1.2f, 1f)]
        [TestCase(3.09f, 1f)]
        [TestCase(3.1f, 2f)]
        [TestCase(3.6f, 2f)]
        public void Multiplier_OnTheShortestLegalWhip(float distance, float expected)
        {
            Assert.AreEqual(expected, Default().MultiplierAt(distance, 3.6f), 1e-4f);
        }

        [Test]
        public void Tip_IsAFixedHalfUnit_SoItIsASmallerShareOfALongerWhip()
        {
            WhipDamageProfile profile = Default();
            // A 6-unit whip's tip starts at 5.5; a 12-unit whip's tip starts at 11.5. Both are half a unit long.
            Assert.IsFalse(profile.IsTip(5.49f, 6f));
            Assert.IsTrue(profile.IsTip(5.5f, 6f));
            Assert.IsFalse(profile.IsTip(11.49f, 12f));
            Assert.IsTrue(profile.IsTip(11.5f, 12f));
            Assert.AreEqual(5.5f, profile.TipStart(6f), 1e-4f);
            Assert.AreEqual(11.5f, profile.TipStart(12f), 1e-4f);
        }

        [Test]
        public void Tip_TunedToAnotherLength_MovesTheBoundary()
        {
            var tuning = new WhipStatTuning { tipLength = 2f };
            WhipDamageProfile profile = tuning.CreateProfile(10f);
            Assert.AreEqual(10f, profile.TipStart(12f), 1e-4f);
            Assert.AreEqual(2f, profile.MultiplierAt(10.5f, 12f), 1e-4f);
            Assert.AreEqual(1f, profile.MultiplierAt(9.9f, 12f), 1e-4f);
        }

        [Test]
        public void Tip_OfZeroLength_DoesNotExist()
        {
            var tuning = new WhipStatTuning { tipLength = 0f };
            WhipDamageProfile profile = tuning.CreateProfile(10f);
            Assert.IsFalse(profile.IsTip(12f, 12f));
            Assert.AreEqual(1f, profile.MultiplierAt(12f, 12f), 1e-4f);
        }

        [Test]
        public void Overlapping_Zones_TakeTheHighestMultiplier()
        {
            // Contrived tuning where the root and tip overlap on a 1.5-unit whip: root 0-0.75 (x3), tip 0.6-1.5 (x2).
            var tuning = new WhipStatTuning { rootFraction = 0.5f, rootMultiplier = 3f, tipLength = 0.9f, tipMultiplier = 2f };
            WhipDamageProfile profile = tuning.CreateProfile(10f);

            Assert.AreEqual(3f, profile.MultiplierAt(0.7f, 1.5f), 1e-4f, "in both: the higher (root) wins");
            Assert.AreEqual(3f, profile.MultiplierAt(0.1f, 1.5f), 1e-4f, "root only");
            Assert.AreEqual(2f, profile.MultiplierAt(1.2f, 1.5f), 1e-4f, "tip only");
        }

        [Test]
        public void ZoneValues_FollowTheTuning()
        {
            var tuning = new WhipStatTuning { baseDamage = 20f, tipMultiplier = 3f, rootMultiplier = 0.25f, tipLength = 3f };
            WhipDamageProfile profile = tuning.CreateProfile(tuning.baseDamage);

            Assert.AreEqual(5f, profile.DamageAt(0f, 12f), 1e-3f);
            Assert.AreEqual(20f, profile.DamageAt(6f, 12f), 1e-3f);
            Assert.AreEqual(60f, profile.DamageAt(10f, 12f), 1e-3f, "the tip is now the last 3 units");
        }

        [Test]
        public void Stats_CarryTheZones_AndDegenerateWhipsDealNoDamage()
        {
            var tuning = new WhipStatTuning();
            var line = new List<Vector2> { Vector2.zero, new Vector2(8f, 0f) };
            WhipStats stats = WhipStatCalculator.Calculate(line, tuning);
            Assert.AreEqual(8f, stats.Length, 1e-4f);
            Assert.AreEqual(20f, stats.Zones.DamageAt(stats.Length, stats.Length), 1e-3f);

            WhipStats empty = WhipStatCalculator.Calculate(new List<Vector2>(), tuning);
            Assert.AreEqual(0f, empty.Zones.DamageAt(0f, 0f));
        }

        // ---------- zone boundaries for colouring (distances from the hand) ----------

        [Test]
        public void ZoneBoundaries_FullyExtendedMaxLengthWhip()
        {
            Default().ZoneBoundaries(12f, 12f, out float rootEnd, out float tipStart);
            Assert.AreEqual(4f, rootEnd, 1e-4f);
            Assert.AreEqual(11.5f, tipStart, 1e-4f);
        }

        [Test]
        public void ZoneBoundaries_HalfExtended_TipNotVisibleYet()
        {
            // 6 of 12 units out: the root still ends at 4, and the tip (starting at 11.5) is beyond the visible end.
            Default().ZoneBoundaries(12f, 6f, out float rootEnd, out float tipStart);
            Assert.AreEqual(4f, rootEnd, 1e-4f);
            Assert.AreEqual(6f, tipStart, 1e-4f, "clamped to the visible end");
        }

        [Test]
        public void ZoneBoundaries_BarelyExtended_IsAllRoot()
        {
            Default().ZoneBoundaries(12f, 2f, out float rootEnd, out float tipStart);
            Assert.AreEqual(2f, rootEnd, 1e-4f);
            Assert.AreEqual(2f, tipStart, 1e-4f);
        }

        [Test]
        public void ZoneBoundaries_StayOrdered_WhenZonesOverlapOnATinyWhip()
        {
            var tuning = new WhipStatTuning { rootFraction = 0.9f, tipLength = 0.75f };
            tuning.CreateProfile(10f).ZoneBoundaries(1.5f, 1.5f, out float rootEnd, out float tipStart);
            Assert.GreaterOrEqual(tipStart, rootEnd);
        }

        [Test]
        public void ZoneBoundaries_NothingVisible_IsZero()
        {
            Default().ZoneBoundaries(12f, 0f, out float rootEnd, out float tipStart);
            Assert.AreEqual(0f, rootEnd);
            Assert.AreEqual(0f, tipStart);
        }

        // ---------- splitting the visible line into zone pieces ----------

        private static float PolylineLength(List<Vector2> points)
        {
            float total = 0f;
            for (int i = 1; i < points.Count; i++) total += (points[i] - points[i - 1]).magnitude;
            return total;
        }

        [Test]
        public void Split_StraightTwoPointLine_GetsExactBoundaryPoints()
        {
            // The worst case for colouring by vertex: a straight whip with only two points.
            var line = new List<Vector2> { Vector2.zero, new Vector2(12f, 0f) };
            var root = new List<Vector2>();
            var body = new List<Vector2>();
            var tip = new List<Vector2>();
            WhipSweep.SplitByDistance(line, 4f, 11f, root, body, tip);

            Assert.AreEqual(4f, PolylineLength(root), 1e-4f);
            Assert.AreEqual(7f, PolylineLength(body), 1e-4f);
            Assert.AreEqual(1f, PolylineLength(tip), 1e-4f);
            Assert.AreEqual(new Vector2(4f, 0f), root[root.Count - 1]);
            Assert.AreEqual(root[root.Count - 1], body[0], "pieces share their boundary point, so there is no gap");
            Assert.AreEqual(body[body.Count - 1], tip[0]);
            Assert.AreEqual(new Vector2(12f, 0f), tip[tip.Count - 1]);
        }

        [Test]
        public void Split_FollowsBends_AndKeepsEveryOriginalPoint()
        {
            // 3 right, then 4 up: 7 long. Boundaries at 2 (before the corner) and 5 (after it).
            var line = new List<Vector2> { Vector2.zero, new Vector2(3f, 0f), new Vector2(3f, 4f) };
            var root = new List<Vector2>();
            var body = new List<Vector2>();
            var tip = new List<Vector2>();
            WhipSweep.SplitByDistance(line, 2f, 5f, root, body, tip);

            Assert.AreEqual(2f, PolylineLength(root), 1e-4f);
            Assert.AreEqual(3f, PolylineLength(body), 1e-4f);
            Assert.AreEqual(2f, PolylineLength(tip), 1e-4f);
            CollectionAssert.Contains(body, new Vector2(3f, 0f), "the corner belongs to the body piece");
            Assert.AreEqual(new Vector2(3f, 2f), body[body.Count - 1]);
        }

        [Test]
        public void Split_PartlyExtendedWhip_LeavesLaterPiecesEmpty()
        {
            // Only 2 units are out, and the root runs to 4: everything is root.
            var line = new List<Vector2> { Vector2.zero, new Vector2(2f, 0f) };
            var root = new List<Vector2>();
            var body = new List<Vector2>();
            var tip = new List<Vector2>();
            WhipSweep.SplitByDistance(line, 2f, 2f, root, body, tip);

            Assert.AreEqual(2f, PolylineLength(root), 1e-4f);
            Assert.AreEqual(0, body.Count);
            Assert.AreEqual(0, tip.Count);
        }

        [Test]
        public void Split_ZeroLengthRoot_LeavesItEmpty()
        {
            var line = new List<Vector2> { Vector2.zero, new Vector2(6f, 0f) };
            var root = new List<Vector2>();
            var body = new List<Vector2>();
            var tip = new List<Vector2>();
            WhipSweep.SplitByDistance(line, 0f, 5f, root, body, tip);

            Assert.AreEqual(0, root.Count);
            Assert.AreEqual(5f, PolylineLength(body), 1e-4f);
            Assert.AreEqual(1f, PolylineLength(tip), 1e-4f);
        }

        [Test]
        public void Split_PiecesAddUpToTheWholeLine()
        {
            var line = new List<Vector2> { Vector2.zero, new Vector2(2f, 1f), new Vector2(5f, -1f), new Vector2(9f, 3f) };
            var root = new List<Vector2>();
            var body = new List<Vector2>();
            var tip = new List<Vector2>();
            WhipSweep.SplitByDistance(line, 3f, 8f, root, body, tip);

            float whole = PolylineLength(line);
            Assert.AreEqual(whole, PolylineLength(root) + PolylineLength(body) + PolylineLength(tip), 1e-3f);
        }

        [Test]
        public void Split_EmptyOrSinglePointInput_YieldsNothing()
        {
            var root = new List<Vector2>();
            var body = new List<Vector2>();
            var tip = new List<Vector2>();
            WhipSweep.SplitByDistance(new List<Vector2>(), 1f, 2f, root, body, tip);
            Assert.AreEqual(0, root.Count + body.Count + tip.Count);
            WhipSweep.SplitByDistance(new List<Vector2> { Vector2.one }, 1f, 2f, root, body, tip);
            Assert.AreEqual(0, root.Count + body.Count + tip.Count);
        }

        // ---------- distance of each hit circle along the line ----------

        [Test]
        public void CircleChain_DistancesStartAtZero_AscendAndEndAtTheTip()
        {
            var line = new List<Vector2> { Vector2.zero, new Vector2(3f, 0f), new Vector2(3f, 4f) }; // 7 units with a corner
            List<Vector2> centers = WhipSweep.CircleChain(line, 0.25f, out List<float> distances);

            Assert.AreEqual(centers.Count, distances.Count);
            Assert.AreEqual(0f, distances[0]);
            Assert.AreEqual(7f, distances[distances.Count - 1], 1e-3f);
            for (int i = 1; i < distances.Count; i++) Assert.GreaterOrEqual(distances[i], distances[i - 1]);
        }

        [Test]
        public void CircleChain_DistanceMatchesPositionAlongTheLine()
        {
            var line = new List<Vector2> { Vector2.zero, new Vector2(6f, 0f) };
            List<Vector2> centers = WhipSweep.CircleChain(line, 0.25f, out List<float> distances);
            for (int i = 0; i < centers.Count; i++) Assert.AreEqual(distances[i], centers[i].x, 1e-3f);
        }
    }
}
