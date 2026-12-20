using UnityEngine;
using UnityEngine.UI;

namespace Heartwood.Cheats
{
    // A magnifying glass drawn as a mesh, so the default menu needs no art.
    [RequireComponent(typeof(CanvasRenderer))]
    public class MagnifierGraphic : MaskableGraphic
    {
        private const int Segments = 32;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();
            var size = Mathf.Min(rect.width, rect.height);
            var center = rect.center + new Vector2(-0.1f, 0.1f) * size;
            var outer = size * 0.36f;
            var inner = outer - size * 0.1f;

            for (var i = 0; i < Segments; i++)
            {
                var a = Direction(i);
                var b = Direction(i + 1);
                Quad(vh, center + a * inner, center + a * outer, center + b * outer, center + b * inner);
            }

            var along = new Vector2(1f, -1f).normalized;
            var across = new Vector2(1f, 1f).normalized * (size * 0.065f);
            var start = center + along * (outer - size * 0.03f);
            var end = center + along * (outer + size * 0.3f);
            Quad(vh, start - across, start + across, end + across, end - across);
        }

        private static Vector2 Direction(int segment)
        {
            var angle = segment * Mathf.PI * 2f / Segments;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            var first = vh.currentVertCount;
            vh.AddVert(a, color, default);
            vh.AddVert(b, color, default);
            vh.AddVert(c, color, default);
            vh.AddVert(d, color, default);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
