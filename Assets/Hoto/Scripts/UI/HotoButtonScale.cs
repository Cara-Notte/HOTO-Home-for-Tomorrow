using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hoto
{
    // Scale only painted vertices. The button's layout and mouse hit area stay fixed.
    internal sealed class HotoButtonScale : BaseMeshEffect
    {
        HotoButton button;
        TextMeshProUGUI label;

        internal void Initialize(HotoButton owner)
        {
            button = owner;
            label = graphic as TextMeshProUGUI;
            if (label != null) label.OnPreRenderText += ScaleText;
        }

        internal void SetVerticesDirty()
        {
            if (label != null) label.havePropertiesChanged = true;
            graphic.SetVerticesDirty();
        }

        protected override void OnDestroy()
        {
            if (label != null) label.OnPreRenderText -= ScaleText;
            base.OnDestroy();
        }

        Vector3 LocalCenter => transform.InverseTransformPoint(button.Rect.TransformPoint(button.Rect.rect.center));

        void ScaleText(TMP_TextInfo text)
        {
            if ((button.VisualScale == 1 && button.VisualOffset == 0)) return;
            Vector3 center = LocalCenter;
            foreach (var mesh in text.meshInfo)
                for (int i = 0; i < mesh.vertexCount; i++)
                    mesh.vertices[i] = center + (mesh.vertices[i] - center) * button.VisualScale + Vector3.right * button.VisualOffset;
        }

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || button == null || (button.VisualScale == 1 && button.VisualOffset == 0)) return;
            Vector3 center = LocalCenter;
            var vertex = new UIVertex();
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                vertex.position = center + (vertex.position - center) * button.VisualScale + Vector3.right * button.VisualOffset;
                vertices.SetUIVertex(vertex, i);
            }
        }
    }
}
