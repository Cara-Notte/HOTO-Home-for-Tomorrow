using System.Collections.Generic;
using UnityEngine;

namespace Hoto
{
    /// <summary>Interaction identity stays on the root; the cue follows the actual object silhouette.</summary>
    public sealed class HotoTarget : MonoBehaviour
    {
        public string Kind;
        public string DisplayName;
        public TextMesh Label;
        public Transform AnimatedVisual;
        public Vector2 Anchor;
        public Vector2 WorldAnchor => (Vector2)transform.position + Anchor;
        readonly List<(SpriteRenderer source, SpriteRenderer edge, float opacity)> outline =
            new List<(SpriteRenderer, SpriteRenderer, float)>();
        bool selected;

        public void ConfigureHighlight(SpriteRenderer[] artwork)
        {
            SpriteRenderer highlighted = null;
            foreach (var renderer in artwork)
            {
                if (renderer.sprite == null || !renderer.sprite.name.StartsWith("HOTO_Coastal_")) continue;
                if (highlighted == null || renderer.bounds.size.sqrMagnitude > highlighted.bounds.size.sqrMagnitude) highlighted = renderer;
            }
            // The exit mat is a procedural shape rather than an illustrated sprite.
            if (highlighted == null)
                foreach (var renderer in artwork)
                    if (renderer.sprite != null && !renderer.name.Contains("Shadow") &&
                        (highlighted == null || renderer.bounds.size.sqrMagnitude > highlighted.bounds.size.sqrMagnitude)) highlighted = renderer;
            ClearOutline();
            if (highlighted != null) AddOutline(highlighted, .045f, .85f);
            SyncOutline();
        }

        public void ConfigureCompositeHighlight(SpriteRenderer[] artwork, float thickness, float opacity)
        {
            ClearOutline();
            foreach (var renderer in artwork) AddOutline(renderer, thickness, opacity);
            SyncOutline();
        }

        void ClearOutline()
        {
            foreach (var (_, edge, _) in outline) Destroy(edge.gameObject);
            outline.Clear();
        }

        void AddOutline(SpriteRenderer source, float thickness, float opacity)
        {
            Vector3 scale = source.transform.lossyScale;
            for (int i = 0; i < 4; i++)
            {
                var edge = new GameObject("Object Highlight Edge " + i).AddComponent<SpriteRenderer>();
                edge.transform.SetParent(source.transform, false);
                Vector2 direction = i == 0 ? Vector2.left : i == 1 ? Vector2.right : i == 2 ? Vector2.up : Vector2.down;
                edge.transform.localPosition = new Vector3(direction.x * thickness / Mathf.Abs(scale.x), direction.y * thickness / Mathf.Abs(scale.y), 0);
                edge.sharedMaterial = source.sharedMaterial;
                edge.color = ProceduralArt.Hex(0xf4dea2, opacity);
                outline.Add((source, edge, opacity));
            }
        }

        void LateUpdate() { if (selected) SyncOutline(); }

        void SyncOutline()
        {
            foreach (var (source, edge, opacity) in outline)
            {
                edge.sprite = source.sprite;
                edge.flipX = source.flipX;
                edge.flipY = source.flipY;
                edge.sortingLayerID = source.sortingLayerID;
                edge.sortingOrder = source.sortingOrder - 1;
                Color color = edge.color;
                color.a = opacity * source.color.a;
                edge.color = color;
                edge.enabled = selected && source.enabled;
            }
        }

        public void Select(bool value)
        {
            selected = value;
            SyncOutline();
            if (Label != null) Label.color = ProceduralArt.TextColor(value ? 0x653716u : 0x253c3eu);
        }
    }
}
