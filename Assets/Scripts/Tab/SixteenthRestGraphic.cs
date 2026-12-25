using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Tab
{
    // Draws a 16th rest (slanted stem, two flags) from triangles, so it needs no font or
    // sprite. It fills the height of its RectTransform and stays centered.
    [RequireComponent(typeof(CanvasRenderer))]
    public class SixteenthRestGraphic : MaskableGraphic
    {
        // Coordinates are fractions of the symbol's height, measured from its center.
        static readonly Vector2 StemTop = new Vector2(0.37f, 0.45f);
        static readonly Vector2 StemBottom = new Vector2(0.03f, -0.5f);
        const float LineThickness = 0.065f;
        const float DotRadius = 0.095f;
        const int CurveSegments = 8;
        const int DotSegments = 14;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            AddLine(vh, StemTop, StemBottom);
            AddFlag(vh, 0f);
            AddFlag(vh, 0.36f);
        }

        // A dot on the left with a curve sweeping up to the stem. "along" is how far down the stem.
        void AddFlag(VertexHelper vh, float along)
        {
            Vector2 tip = Vector2.Lerp(StemTop, StemBottom, along);
            Vector2 dot = tip + new Vector2(-0.43f, -0.09f);
            Vector2 start = dot + new Vector2(0.02f, -DotRadius + LineThickness * 0.5f);
            Vector2 bend = tip + new Vector2(-0.14f, -0.23f);

            Vector2 from = start;
            for (int i = 1; i <= CurveSegments; i++)
            {
                float t = i / (float)CurveSegments;
                Vector2 to = Vector2.Lerp(Vector2.Lerp(start, bend, t), Vector2.Lerp(bend, tip, t), t);
                AddLine(vh, from, to);
                from = to;
            }
            AddDot(vh, dot);
        }

        void AddLine(VertexHelper vh, Vector2 a, Vector2 b)
        {
            Vector2 direction = (b - a).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x) * (LineThickness * 0.5f);
            int first = vh.currentVertCount;
            AddPoint(vh, a - side);
            AddPoint(vh, a + side);
            AddPoint(vh, b + side);
            AddPoint(vh, b - side);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
        }

        void AddDot(VertexHelper vh, Vector2 center)
        {
            int first = vh.currentVertCount;
            AddPoint(vh, center);
            for (int i = 0; i < DotSegments; i++)
            {
                float angle = i * 2f * Mathf.PI / DotSegments;
                AddPoint(vh, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * DotRadius);
            }
            for (int i = 0; i < DotSegments; i++)
                vh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % DotSegments);
        }

        void AddPoint(VertexHelper vh, Vector2 point)
        {
            Rect rect = rectTransform.rect;
            Vector2 position = rect.center + point * rect.height;
            vh.AddVert(new Vector3(position.x, position.y), color, Vector2.zero);
        }
    }
}
