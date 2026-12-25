using UnityEngine;
using UnityEngine.UI;

namespace FlightCompass
{
    /// <summary>
    /// A gradient over the rect, from one side to the other, in a few strips so the fade can follow a curve.
    /// Used for the dark edges of the card window (the card drum turning away) and the reflection on the glass.
    /// </summary>
    public class ShadeGraphic : MaskableGraphic
    {
        public Color from = Color.black;
        public Color to = Color.clear;
        /// <summary>true: from left to right, false: from bottom to top</summary>
        public bool horizontal = true;
        /// <summary>&gt; 1 makes the fade quicker near the "from" side</summary>
        public float power = 1f;
        /// <summary>runs the curve from the other side (a mirrored copy of a shade)</summary>
        public bool flip = false;
        public int strips = 8;

        protected override void OnPopulateMesh(VertexHelper vh) => Populate(vh, rectTransform.rect);

        internal void Populate(VertexHelper vh, Rect rect)
        {
            vh.Clear();
            for (int i = 0; i <= strips; i++)
            {
                float t = (float)i / strips;
                float curve = flip ? 1f - Mathf.Pow(1f - t, 1f / power) : Mathf.Pow(t, 1f / power);
                Color32 shade = Color.Lerp(from, to, curve) * color;
                if (horizontal)
                {
                    float x = Mathf.Lerp(rect.xMin, rect.xMax, t);
                    vh.AddVert(new Vector3(x, rect.yMin), shade, Vector2.zero);
                    vh.AddVert(new Vector3(x, rect.yMax), shade, Vector2.zero);
                }
                else
                {
                    float y = Mathf.Lerp(rect.yMin, rect.yMax, t);
                    vh.AddVert(new Vector3(rect.xMin, y), shade, Vector2.zero);
                    vh.AddVert(new Vector3(rect.xMax, y), shade, Vector2.zero);
                }
                if (i > 0)
                {
                    int index = i * 2;
                    vh.AddTriangle(index - 2, index - 1, index + 1);
                    vh.AddTriangle(index + 1, index, index - 2);
                }
            }
        }
    }
}
