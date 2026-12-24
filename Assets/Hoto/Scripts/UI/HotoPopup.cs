using UnityEngine;

namespace Hoto
{
    // Keep the responsive card fit separate from the animation, including during a resize.
    internal sealed class HotoPopup : MonoBehaviour
    {
        CanvasGroup screen;
        float fit, zoom = 1;
        public bool Open { get; private set; }

        public static HotoPopup Bind(RectTransform card)
        {
            var popup = card.gameObject.AddComponent<HotoPopup>();
            var parent = card.parent.gameObject;
            if (!parent.TryGetComponent(out popup.screen)) popup.screen = parent.AddComponent<CanvasGroup>();
            popup.fit = card.localScale.x;
            parent.SetActive(false);
            return popup;
        }

        public static void Fit(RectTransform card, float scale)
        {
            if (card.TryGetComponent<HotoPopup>(out var popup))
            {
                popup.fit = scale;
                scale *= popup.zoom;
            }
            card.localScale = Vector3.one * scale;
        }

        public void Show(bool show, bool animateClose = false, bool gentle = false)
        {
            if (Open == show)
            {
                if (!show && !animateClose && screen.gameObject.activeSelf) screen.gameObject.SetActive(false);
                return;
            }
            Open = show;
            screen.interactable = screen.blocksRaycasts = show;
            if (!show && !animateClose) { screen.gameObject.SetActive(false); return; }
            bool visible = screen.gameObject.activeSelf;
            float from = visible ? zoom : gentle ? .94f : .81f;
            float opacity = visible ? screen.alpha : 0;
            screen.gameObject.SetActive(true);
            if (show)
                HotoTween.Play(this, gentle ? .24f : .34f,
                    gentle ? iTween.EaseType.easeOutCubic : iTween.EaseType.easeOutBack,
                    t => Paint(Mathf.LerpUnclamped(from, 1, t), Mathf.Lerp(opacity, 1, t * 1.24f)));
            else
                HotoTween.Play(this, .16f, iTween.EaseType.easeInQuad,
                    t => Paint(Mathf.Lerp(from, .91f, t), opacity * (1 - t)),
                    () => screen.gameObject.SetActive(false));
        }

        void Paint(float scale, float opacity)
        {
            zoom = scale;
            transform.localScale = Vector3.one * (fit * scale);
            screen.alpha = opacity;
        }
    }
}
