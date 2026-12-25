using UnityEngine;
using UnityEngine.UI;

namespace FlightCompass
{
    /// <summary>
    /// The tick marks of the compass card as one mesh. Only the ticks inside the rect are built, and the mesh is
    /// only rebuilt when the heading changes. The labels are TMP texts placed by <see cref="CompassView"/>,
    /// using <see cref="DegreeToX"/>.
    /// </summary>
    public class CompassCard : MaskableGraphic
    {
        public float pixelsPerDegree = 1.5f;
        public float longTick = 8f;
        public float shortTick = 5f;
        public float majorWidth = 1.2f;
        public float minorWidth = 1f;
        public float bottomMargin = 1f;
        /// <summary>true: reads like a real whiskey compass, numbers get bigger to the left</summary>
        public bool reversed = true;

        private float heading;

        public float Heading
        {
            get => heading;
            set
            {
                if (Mathf.Abs(Mathf.DeltaAngle(heading, value)) < 0.005f)
                {
                    return;
                }
                heading = value;
                SetVerticesDirty();
            }
        }

        /// <summary>Horizontal position of a card degree, relative to the center of the rect</summary>
        public float DegreeToX(float degree) => (reversed ? -1f : 1f) * (degree - heading) * pixelsPerDegree;

        /// <summary>How many degrees are visible left and right of the lubber line</summary>
        public float HalfRange => HalfRangeOf(rectTransform.rect);

        private float HalfRangeOf(Rect rect) => rect.width * 0.5f / pixelsPerDegree;

        protected override void OnPopulateMesh(VertexHelper vh) => Populate(vh, rectTransform.rect);

        internal void Populate(VertexHelper vh, Rect rect)
        {
            vh.Clear();
            float half = HalfRangeOf(rect) + 2f;
            float bottom = rect.yMin + bottomMargin;
            Color32 tint = color;

            int first = Mathf.CeilToInt((heading - half) / 5f) * 5;
            for (int degree = first; degree <= heading + half; degree += 5)
            {
                bool major = Mod(degree, 10) == 0;
                float length = major ? longTick : shortTick;
                float halfWidth = (major ? majorWidth : minorWidth) * 0.5f;
                float x = rect.center.x + DegreeToX(degree);
                AddQuad(vh, new Vector2(x - halfWidth, bottom), new Vector2(x + halfWidth, bottom + length), tint);
            }
        }

        internal static int Mod(int value, int modulo) => ((value % modulo) + modulo) % modulo;

        private static void AddQuad(VertexHelper vh, Vector2 min, Vector2 max, Color32 color)
        {
            int index = vh.currentVertCount;
            vh.AddVert(new Vector3(min.x, min.y), color, Vector2.zero);
            vh.AddVert(new Vector3(min.x, max.y), color, Vector2.zero);
            vh.AddVert(new Vector3(max.x, max.y), color, Vector2.zero);
            vh.AddVert(new Vector3(max.x, min.y), color, Vector2.zero);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index + 2, index + 3, index);
        }
    }
}
