using System.Collections.Generic;
using UnityEngine;

namespace KinkedFury.Whip
{
    /// <summary>Pure helpers for playing a whip shape out: how much is visible, where the hit circles go, and mirroring.</summary>
    public static class WhipSweep
    {
        /// <summary>
        /// The part of the line that has been drawn out so far. <paramref name="fraction"/> is the share of
        /// total length revealed (0 = just the hand, 1 = whole whip). The tip is interpolated along its segment
        /// so it moves smoothly instead of jumping from point to point.
        /// </summary>
        public static List<Vector2> VisiblePrefix(IReadOnlyList<Vector2> points, float fraction)
        {
            var visible = new List<Vector2>();
            if (points == null || points.Count == 0) return visible;

            visible.Add(points[0]);
            if (points.Count == 1) return visible;

            float total = 0f;
            for (int i = 1; i < points.Count; i++) total += (points[i] - points[i - 1]).magnitude;

            float target = total * Mathf.Clamp01(fraction);
            float travelled = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                float segment = (points[i] - points[i - 1]).magnitude;
                if (travelled + segment >= target)
                {
                    float t = segment > 0f ? (target - travelled) / segment : 0f;
                    Vector2 tip = Vector2.Lerp(points[i - 1], points[i], t);
                    if ((tip - visible[visible.Count - 1]).sqrMagnitude > 1e-10f) visible.Add(tip);
                    return visible;
                }
                travelled += segment;
                visible.Add(points[i]);
            }
            return visible;
        }

        /// <summary>
        /// Centres for the chain of hit circles along the line. Spacing is 1.5x the radius, so neighbouring
        /// circles always overlap and nothing can slip between them, while keeping the circle count modest.
        /// </summary>
        public static List<Vector2> CircleCenters(IReadOnlyList<Vector2> points, float radius)
        {
            float spacing = Mathf.Max(radius, 0.001f) * 1.5f;
            return new ResampleProcessor(spacing).Process(points);
        }

        /// <summary>
        /// Splits a polyline into three consecutive pieces at two distances measured along it from its start:
        /// points up to <paramref name="firstBoundary"/> go in <paramref name="first"/>, up to
        /// <paramref name="secondBoundary"/> in <paramref name="second"/>, and the rest in <paramref name="third"/>.
        /// Each boundary gets an exact interpolated point shared by the two pieces either side, so the pieces
        /// join with no gap. A piece with fewer than two points has no visible length and is cleared.
        /// </summary>
        public static void SplitByDistance(IReadOnlyList<Vector2> points, float firstBoundary, float secondBoundary,
                                           List<Vector2> first, List<Vector2> second, List<Vector2> third)
        {
            first.Clear();
            second.Clear();
            third.Clear();
            if (points == null || points.Count == 0) return;

            var pieces = new[] { first, second, third };
            var ends = new[] { firstBoundary, secondBoundary, float.PositiveInfinity };
            int piece = 0;
            AddIfNew(first, points[0]);
            float travelled = 0f;

            for (int i = 1; i < points.Count; i++)
            {
                Vector2 a = points[i - 1];
                Vector2 b = points[i];
                float segment = (b - a).magnitude;

                // A segment can contain more than one boundary (for example when a zone is very short).
                while (piece < 2 && travelled + segment >= ends[piece])
                {
                    float t = segment > 0f ? Mathf.Clamp01((ends[piece] - travelled) / segment) : 0f;
                    Vector2 boundaryPoint = Vector2.Lerp(a, b, t);
                    AddIfNew(pieces[piece], boundaryPoint);
                    piece++;
                    AddIfNew(pieces[piece], boundaryPoint);
                }

                AddIfNew(pieces[piece], b);
                travelled += segment;
            }

            foreach (List<Vector2> p in pieces)
            {
                if (p.Count < 2) p.Clear();
            }
        }

        private static void AddIfNew(List<Vector2> list, Vector2 point)
        {
            if (list.Count == 0 || (list[list.Count - 1] - point).sqrMagnitude > 1e-10f) list.Add(point);
        }

        /// <summary>Total length of a polyline.</summary>
        public static float Length(IReadOnlyList<Vector2> points)
        {
            float total = 0f;
            for (int i = 1; i < points.Count; i++) total += (points[i] - points[i - 1]).magnitude;
            return total;
        }

        /// <summary>
        /// Like <see cref="CircleCenters"/>, but also returns how far along the line (from the hand) each circle
        /// sits, so damage zones can be looked up per circle. The line is resampled by arc length, so circle k is
        /// k x spacing along the line and the last circle is at the end of the visible line.
        /// </summary>
        public static List<Vector2> CircleChain(IReadOnlyList<Vector2> points, float radius, out List<float> distances)
        {
            List<Vector2> centers = CircleCenters(points, radius);
            float spacing = Mathf.Max(radius, 0.001f) * 1.5f;

            float total = Length(points);

            distances = new List<float>(centers.Count);
            for (int k = 0; k < centers.Count; k++) distances.Add(Mathf.Min(k * spacing, total));
            return centers;
        }

        /// <summary>Anchors a local whip point at the hand, flipping horizontally when facing left (facing = -1).</summary>
        public static Vector2 ToWorld(Vector2 local, Vector2 hand, int facing)
        {
            return hand + new Vector2(local.x * (facing < 0 ? -1f : 1f), local.y);
        }
    }
}
