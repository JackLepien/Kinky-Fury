using UnityEngine;

namespace KinkedFury.Whip
{
    /// <summary>
    /// Converts between drawing-panel pixels and whip units. Whip units are what the stroke pipeline and
    /// WhipShape use: origin at the hand anchor, one unit = one world unit in game. Pure maths, unit tested.
    /// </summary>
    public readonly struct WhipDrawingSpace
    {
        public float PixelsPerUnit { get; }
        /// <summary>Anchor position in panel pixels (measured from the panel centre).</summary>
        public Vector2 AnchorPixels { get; }

        public WhipDrawingSpace(float pixelsPerUnit, Vector2 anchorPixels)
        {
            PixelsPerUnit = Mathf.Max(pixelsPerUnit, 0.0001f);
            AnchorPixels = anchorPixels;
        }

        public Vector2 ToUnits(Vector2 panelPixels) => (panelPixels - AnchorPixels) / PixelsPerUnit;

        public Vector2 ToPixels(Vector2 whipUnits) => whipUnits * PixelsPerUnit + AnchorPixels;

        public bool IsNearAnchor(Vector2 panelPixels, float radiusUnits)
        {
            return ToUnits(panelPixels).sqrMagnitude <= radiusUnits * radiusUnits;
        }

        /// <summary>
        /// The largest scale (panel pixels per whip unit) at which a whip of <paramref name="maxLength"/> drawn in
        /// any direction from the anchor stays at least <paramref name="marginUnits"/> inside the panel edge.
        /// The anchor sits off-centre (<paramref name="anchorOffsetUnits"/> from the panel centre), so the tightest
        /// direction is the one toward the nearer edge on each axis.
        /// </summary>
        public static float FitPixelsPerUnit(Vector2 panelSize, Vector2 anchorOffsetUnits, float maxLength, float marginUnits)
        {
            float reach = Mathf.Max(maxLength, 0f) + Mathf.Max(marginUnits, 0f);
            float fitX = panelSize.x * 0.5f / (reach + Mathf.Abs(anchorOffsetUnits.x));
            float fitY = panelSize.y * 0.5f / (reach + Mathf.Abs(anchorOffsetUnits.y));
            return Mathf.Min(fitX, fitY);
        }

        /// <summary>
        /// Panel-local canvas coordinate of grid line number <paramref name="k"/> (counted from the anchor line),
        /// snapped to the centre of a screen pixel. Works in whole screen pixels so every cell is exactly
        /// <paramref name="cellScreenPixels"/> wide and every 1-pixel line covers exactly one pixel: the anchor
        /// line is rounded down to a pixel once, then lines are added at exact integer steps.
        /// </summary>
        /// <param name="panelCentreScreen">Panel centre in screen pixels along this axis.</param>
        /// <param name="anchorLocal">Anchor position in panel-local canvas units along this axis.</param>
        /// <param name="cellScreenPixels">Whole number of screen pixels per whip unit.</param>
        /// <param name="scale">Canvas scale (screen pixels per canvas unit).</param>
        public static float GridLineCoordinate(float panelCentreScreen, float anchorLocal, int k,
                                               float cellScreenPixels, float scale)
        {
            float anchorScreenPixel = Mathf.Floor(panelCentreScreen + anchorLocal * scale);
            float lineCentreScreen = anchorScreenPixel + k * cellScreenPixels + 0.5f;
            return (lineCentreScreen - panelCentreScreen) / scale;
        }
    }
}
