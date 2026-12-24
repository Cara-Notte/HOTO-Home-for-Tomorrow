using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Sprites;

namespace Hoto
{
    // The texture and its ink share a single projection around the fixed, left-hand hinge.
    internal sealed class HotoDiaryLeaf : UnityEngine.UI.Image
    {
        const int Strips = 16;
        internal Rect ArtworkRegion = new Rect(0, 0, 1, 1);
        float extent, perspectiveDepth, lift, curl;

        internal float ProjectedExtent => extent;

        internal void SetPose(float extent, float depth = 0, float lift = 0, float curl = 0)
        {
            this.extent = extent;
            perspectiveDepth = depth;
            this.lift = lift;
            this.curl = curl;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            if (sprite == null || Mathf.Abs(extent) < .01f) return;

            var uv = DataUtility.GetOuterUV(sprite);
            var bounds = rectTransform.rect;
            for (int i = 0; i <= Strips; i++)
            {
                float strip = (float)i / Strips;
                float u = Mathf.Lerp(ArtworkRegion.xMin, ArtworkRegion.xMax, strip);
                float perspective = 1 / (1 - perspectiveDepth * u);
                float x = bounds.xMin + extent * u * (1 - perspectiveDepth) * perspective;
                float curvature = curl * (Mathf.Exp(-8 * u) - Mathf.Exp(-28 * u));
                float center = bounds.center.y + lift * u + curvature;
                float top = center + (.5f - ArtworkRegion.yMin) * bounds.height * perspective;
                float bottom = center + (.5f - ArtworkRegion.yMax) * bounds.height * perspective;
                float inkX = Mathf.Lerp(uv.x, uv.z, strip);
                mesh.AddVert(new Vector3(x, bottom), color, new Vector2(inkX, uv.y));
                mesh.AddVert(new Vector3(x, top), color, new Vector2(inkX, uv.w));
                if (i == 0) continue;

                int vertex = i * 2;
                if (extent > 0)
                {
                    mesh.AddTriangle(vertex - 2, vertex - 1, vertex);
                    mesh.AddTriangle(vertex - 1, vertex + 1, vertex);
                }
                else
                {
                    mesh.AddTriangle(vertex, vertex - 1, vertex - 2);
                    mesh.AddTriangle(vertex, vertex + 1, vertex - 1);
                }
            }
        }
    }

    internal sealed class HotoDiaryCoverInput : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        internal System.Action Open;
        bool waitForPointerExit;

        internal void SuppressHoverUnderPointer()
        {
            waitForPointerExit = PointerOverCover();
        }

        void Update()
        {
            if (waitForPointerExit && !PointerOverCover()) waitForPointerExit = false;
        }

        bool PointerOverCover()
        {
            var pointer = Pointer.current;
            return pointer != null && !(pointer is Touchscreen) &&
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, pointer.position.ReadValue());
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (waitForPointerExit ||
                (eventData is ExtendedPointerEventData pointer && pointer.pointerType == UIPointerType.Touch)) return;
            Open?.Invoke();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Open?.Invoke();
        }
    }
}
