using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FlightCompass
{
    /// <summary>
    /// A rounded rectangle with a vertical gradient and a rim, drawn as a mesh: sharp at every UI scale and without
    /// textures. The outer edge gets a thin transparent ring as anti-aliasing (UI has no MSAA).
    /// Used for the bezel (lighter rim at the top, like the stock altimeter) and the instrument window
    /// (lighter rim at the bottom, so it looks sunk in).
    /// </summary>
    public class RoundedPanel : MaskableGraphic
    {
        public float radius = 7f;
        public float rimWidth = 1.5f;
        public float feather = 1f;
        public int cornerSegments = 6;
        public Color fillTop = Color.gray;
        public Color fillBottom = Color.black;
        public Color rimTop = Color.white;
        public Color rimBottom = Color.gray;

        protected override void OnPopulateMesh(VertexHelper vh) => Populate(vh, rectTransform.rect);

        /// <summary>Builds the mesh for a rect (separate from OnPopulateMesh so it can be tested outside KSP)</summary>
        internal void Populate(VertexHelper vh, Rect rect)
        {
            vh.Clear();
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }
            float r = Mathf.Min(radius, rect.width * 0.5f, rect.height * 0.5f);

            // rings from outside to inside, all with the same number of points so they can be stitched
            // (only rebuilt when the panel changes, so the lists aren't kept)
            List<Vector2> outer = new List<Vector2>(), edge = new List<Vector2>(), rimInner = new List<Vector2>(), fill = new List<Vector2>();
            Outline(rect, r, -feather * 0.5f, outer);
            Outline(rect, r, feather * 0.5f, edge);
            Outline(rect, r, rimWidth, rimInner);
            Outline(rect, r, rimWidth + feather, fill);

            int outerStart = AddRing(vh, outer, rect, rimTop, rimBottom, 0f);
            int edgeStart = AddRing(vh, edge, rect, rimTop, rimBottom, 1f);
            int rimStart = AddRing(vh, rimInner, rect, rimTop, rimBottom, 1f);
            int fillStart = AddRing(vh, fill, rect, fillTop, fillBottom, 1f);
            Stitch(vh, outerStart, edgeStart, outer.Count);
            Stitch(vh, edgeStart, rimStart, outer.Count);
            Stitch(vh, rimStart, fillStart, outer.Count);

            // the fill is a fan from the center; the gradient is linear in y, so it interpolates exactly
            int center = vh.currentVertCount;
            vh.AddVert(rect.center, Shade(rect, rect.center.y, fillTop, fillBottom, 1f), Vector2.zero);
            for (int i = 0; i < fill.Count; i++)
            {
                vh.AddTriangle(center, fillStart + i, fillStart + (i + 1) % fill.Count);
            }
        }

        /// <summary>Points around the rect, moved inwards by inset (negative: outwards), clockwise from top left</summary>
        private void Outline(Rect rect, float r, float inset, List<Vector2> points)
        {
            points.Clear();
            float cornerRadius = Mathf.Max(0f, r - inset);
            // corner centers stay where they are, so the rings are evenly spaced
            Vector2[] centers =
            {
                new Vector2(rect.xMin + r, rect.yMax - r),
                new Vector2(rect.xMax - r, rect.yMax - r),
                new Vector2(rect.xMax - r, rect.yMin + r),
                new Vector2(rect.xMin + r, rect.yMin + r),
            };
            float[] startAngles = { 180f, 90f, 0f, 270f };
            for (int corner = 0; corner < 4; corner++)
            {
                for (int step = 0; step <= cornerSegments; step++)
                {
                    float angle = (startAngles[corner] - 90f * step / cornerSegments) * Mathf.Deg2Rad;
                    points.Add(centers[corner] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * cornerRadius);
                }
            }
        }

        private int AddRing(VertexHelper vh, List<Vector2> points, Rect rect, Color top, Color bottom, float alpha)
        {
            int start = vh.currentVertCount;
            foreach (Vector2 point in points)
            {
                vh.AddVert(point, Shade(rect, point.y, top, bottom, alpha), Vector2.zero);
            }
            return start;
        }

        private static void Stitch(VertexHelper vh, int outerStart, int innerStart, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                vh.AddTriangle(outerStart + i, outerStart + next, innerStart + next);
                vh.AddTriangle(innerStart + next, innerStart + i, outerStart + i);
            }
        }

        private Color32 Shade(Rect rect, float y, Color top, Color bottom, float alpha)
        {
            Color shade = Color.Lerp(bottom, top, Mathf.InverseLerp(rect.yMin, rect.yMax, y)) * color;
            shade.a *= alpha;
            return shade;
        }
    }
}
