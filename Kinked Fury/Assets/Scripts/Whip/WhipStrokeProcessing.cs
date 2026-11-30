using System.Collections.Generic;
using UnityEngine;

namespace KinkedFury.Whip
{
    /// <summary>
    /// The chosen stroke-processing chain (Simplify > Spline) in one place, so every drawing surface
    /// (the prototype tester and the drawing menu) turns a raw stroke into a whip line the same way.
    /// </summary>
    public static class WhipStrokeProcessing
    {
        /// <param name="simplifyTolerance">Ramer-Douglas-Peucker tolerance in world units.</param>
        /// <param name="splineSamplesPerSegment">Smoothing samples inserted per simplified segment.</param>
        public static List<Vector2> Process(IReadOnlyList<Vector2> rawPoints, float simplifyTolerance, int splineSamplesPerSegment)
        {
            // Simplify removes hand jitter and keeps the real corners; the spline then rounds them into a smooth path.
            var processors = new List<IStrokeProcessor>
            {
                new SimplifyProcessor(simplifyTolerance),
                new SplineProcessor(splineSamplesPerSegment),
            };
            return StrokePipeline.Run(rawPoints, processors);
        }
    }
}
