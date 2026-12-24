using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hoto
{
    internal sealed class HotoButton : Button
    {
        const float PressedScale = .915f;
        const float ClickHoldSeconds = .07f;

        HotoButtonScale[] effects;
        bool pendingClick;
        float targetScale = 1;
        internal bool AnimateArtwork { get; set; } = true;
        internal float VisualOffset { get; private set; }
        internal float VisualScale { get; private set; } = 1;
        internal RectTransform Rect => (RectTransform)transform;

        protected override void Start()
        {
            base.Start();
            if (!AnimateArtwork) return;
            var graphics = GetComponentsInChildren<Graphic>(true);
            effects = new HotoButtonScale[graphics.Length];
            for (int i = 0; i < graphics.Length; i++)
            {
                effects[i] = graphics[i].gameObject.AddComponent<HotoButtonScale>();
                effects[i].Initialize(this);
            }
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (!AnimateArtwork || !isActiveAndEnabled || pendingClick) return;
            float next = state == SelectionState.Pressed ? PressedScale :
                state == SelectionState.Highlighted ? 1.045f : state == SelectionState.Selected ? 1.024f : 1;
            if (next == targetScale) return;
            targetScale = next;
            float start = VisualScale, offset = VisualOffset;
            if (instant || effects == null) { SetPose(next, 0); return; }
            bool pressed = state == SelectionState.Pressed;
            HotoTween.Play(this, pressed ? .06f : .16f, pressed ? iTween.EaseType.easeOutQuad : iTween.EaseType.easeOutBack,
                t => SetPose(Mathf.LerpUnclamped(start, next, t), offset * (1 - t)));
        }

        internal void SlideIn(int index)
        {
            float delay = .045f * index;
            HotoTween.Play(this, .26f + delay, iTween.EaseType.linear, t =>
            {
                float remaining = Mathf.Clamp01((1 - t) * (.26f + delay) / .26f);
                float slide = remaining * remaining * remaining;
                SetPose(targetScale - .09f * slide, 32 * slide);
            });
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) QueueClick();
        }

        public override void OnSubmit(BaseEventData eventData) => QueueClick();

        void QueueClick()
        {
            if (pendingClick || !IsActive()) return;
            if (!IsInteractable())
            {
                if (!interactable && name.StartsWith("ConfirmActionButton", System.StringComparison.Ordinal))
                    HotoTween.Play(this, .31f, iTween.EaseType.linear,
                        t => SetPose(1, 8 * Mathf.Sin(t * 4 * Mathf.PI) * (1 - t)));
                return;
            }
            GetComponentInParent<GameController>()?.Sounds.Play(Sound.Click);
            DoStateTransition(SelectionState.Pressed, false);
            pendingClick = true;
            StartCoroutine(CompleteClick());
        }

        IEnumerator CompleteClick()
        {
            // Give even a quick click a visible press before it changes screens.
            yield return new WaitForSecondsRealtime(ClickHoldSeconds);
            pendingClick = false;
            if (!IsActive() || !IsInteractable()) yield break;
            DoStateTransition(currentSelectionState, false);
            onClick.Invoke();
        }

        protected override void OnDisable()
        {
            StopAllCoroutines();
            pendingClick = false;
            targetScale = 1;
            SetPose(1, 0);
            base.OnDisable();
        }

        void SetPose(float scale, float offset)
        {
            if (!isActiveAndEnabled) { scale = 1; offset = 0; }
            if (VisualScale == scale && VisualOffset == offset) return;
            VisualOffset = offset;
            VisualScale = scale;
            if (effects == null) return;
            foreach (var effect in effects) effect.SetVerticesDirty();
        }
    }
}
