using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KinkedFury.Whip
{
    /// <summary>
    /// A uGUI element that draws polylines as flat-colored quads (uGUI has no built-in line drawing, and a
    /// LineRenderer cannot render inside an overlay canvas). Points are in this element's local pixels.
    /// Each segment is extended by half the thickness at both ends so corners and joins have no gaps.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))] // Graphic does not add one itself; without it nothing is drawn
    public class UILineGraphic : MaskableGraphic
    {
        private readonly List<List<Vector2>> paths = new List<List<Vector2>>();
        private float thickness = 3f;

        public float Thickness
        {
            get => thickness;
            set { thickness = value; SetVerticesDirty(); }
        }

        /// <summary>Removes all paths. Call Apply() afterwards to redraw.</summary>
        public void Clear() => paths.Clear();

        public void AddPath(IReadOnlyList<Vector2> points)
        {
            paths.Add(new List<Vector2>(points));
        }

        public void Apply() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float half = thickness * 0.5f;
            foreach (List<Vector2> path in paths)
            {
                if (path.Count == 1) AddDot(vh, path[0], half);
                for (int i = 1; i < path.Count; i++) AddSegment(vh, path[i - 1], path[i], half);
            }
        }

        private void AddSegment(VertexHelper vh, Vector2 from, Vector2 to, float half)
        {
            Vector2 delta = to - from;
            if (delta.sqrMagnitude <= 0f) return;
            Vector2 direction = delta.normalized;
            Vector2 side = new Vector2(-direction.y, direction.x) * half;
            from -= direction * half;
            to += direction * half;
            AddQuad(vh, from - side, from + side, to + side, to - side);
        }

        private void AddDot(VertexHelper vh, Vector2 center, float half)
        {
            AddQuad(vh,
                center + new Vector2(-half, -half), center + new Vector2(-half, half),
                center + new Vector2(half, half), center + new Vector2(half, -half));
        }

        private void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int start = vh.currentVertCount;
            foreach (Vector2 corner in new[] { a, b, c, d })
            {
                UIVertex vertex = UIVertex.simpleVert;
                vertex.position = corner;
                vertex.color = color;
                vh.AddVert(vertex);
            }
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
