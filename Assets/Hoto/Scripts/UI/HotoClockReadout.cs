using UnityEngine;
using UnityEngine.UI;

namespace Hoto
{
    internal sealed class HotoClockReadout : MaskableGraphic
    {
        static readonly Color32 Border = new Color32(196, 156, 91, 230);
        public bool BorderOnly { get; set; }
        public float StrokeWidth { get; set; } = 1.5f;
        public float CornerRadius { get; set; }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (canvas == null) return;
            var rootCanvas = canvas.rootCanvas;
            var camera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            Rect area = rectTransform.rect;
            Vector2 min = ScreenPoint(area.min, camera);
            Vector2 max = ScreenPoint(area.max, camera);
            Vector2 screenSize = max - min;
            if (screenSize.x < 3 || screenSize.y < 3) return;

            Vector2 unitsPerPixel = new Vector2(area.width / screenSize.x, area.height / screenSize.y);
            Vector2 outerMin = area.min + Vector2.Scale(RoundToPixel(min) - min, unitsPerPixel);
            Vector2 outerMax = area.max + Vector2.Scale(RoundToPixel(max) - max, unitsPerPixel);
            // Use one integral stroke width in screen pixels for all four edges.
            float pixels = Mathf.Clamp(Mathf.Round(StrokeWidth / unitsPerPixel.x), 1, Mathf.Floor((Mathf.Min(screenSize.x, screenSize.y) - 1) / 2));
            Vector2 stroke = unitsPerPixel * pixels;
            if (CornerRadius > 0 && BorderOnly)
            {
                RoundedBorder(mesh, outerMin, outerMax, stroke);
                return;
            }
            Vector2 innerMin = outerMin + stroke;
            Vector2 innerMax = outerMax - stroke;

            Quad(mesh, outerMin.x, outerMin.y, outerMax.x, innerMin.y, Border);
            Quad(mesh, outerMin.x, innerMax.y, outerMax.x, outerMax.y, Border);
            Quad(mesh, outerMin.x, innerMin.y, innerMin.x, innerMax.y, Border);
            Quad(mesh, innerMax.x, innerMin.y, outerMax.x, innerMax.y, Border);
            if (!BorderOnly) Quad(mesh, innerMin.x, innerMin.y, innerMax.x, innerMax.y, color);
        }

        void RoundedBorder(VertexHelper mesh, Vector2 min, Vector2 max, Vector2 stroke)
        {
            const int arcSegments = 8;
            Vector2 radius = Vector2.Min(Vector2.one * CornerRadius, (max - min) * .5f);
            Vector2 innerRadius = Vector2.Max(Vector2.zero, radius - stroke);
            for (int corner = 0; corner < 4; corner++)
            {
                var center = new Vector2(corner == 0 || corner == 3 ? min.x + radius.x : max.x - radius.x,
                    corner < 2 ? min.y + radius.y : max.y - radius.y);
                for (int step = 0; step <= arcSegments; step++)
                {
                    float angle = (180 + 90 * (corner + step / (float)arcSegments)) * Mathf.Deg2Rad;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    mesh.AddVert(center + Vector2.Scale(radius, direction), Border, Vector2.zero);
                    mesh.AddVert(center + Vector2.Scale(innerRadius, direction), Border, Vector2.zero);
                }
            }
            int count = mesh.currentVertCount;
            for (int outer = 0; outer < count; outer += 2)
            {
                int next = (outer + 2) % count;
                mesh.AddTriangle(outer, outer + 1, next);
                mesh.AddTriangle(next, outer + 1, next + 1);
            }
        }

        Vector2 ScreenPoint(Vector2 point, Camera camera) =>
            RectTransformUtility.WorldToScreenPoint(camera, rectTransform.TransformPoint(point));

        static Vector2 RoundToPixel(Vector2 point) => new Vector2(Mathf.Round(point.x), Mathf.Round(point.y));

        static void Quad(VertexHelper mesh, float left, float bottom, float right, float top, Color32 tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bottom), tint, Vector2.zero);
            mesh.AddVert(new Vector3(left, top), tint, Vector2.zero);
            mesh.AddVert(new Vector3(right, top), tint, Vector2.zero);
            mesh.AddVert(new Vector3(right, bottom), tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
