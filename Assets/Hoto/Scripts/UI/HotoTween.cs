using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace Hoto
{
    // One interruptible value per UI element. iTween drives painted values independently of timeScale.
    [DisallowMultipleComponent]
    internal sealed class HotoTween : MonoBehaviour
    {
        Action<float> paint;
        Action done;
        internal static bool Reduced;

        internal static void Play(Component target, float seconds, iTween.EaseType curve,
            Action<float> apply, Action complete = null)
        {
            if (!target.TryGetComponent<HotoTween>(out var motion))
                motion = target.gameObject.AddComponent<HotoTween>();
            motion.Cancel();
            if (Reduced || !target.gameObject.activeInHierarchy)
            {
                apply(1);
                complete?.Invoke();
                return;
            }
            motion.paint = apply;
            motion.done = complete;
            apply(0);
            iTween.ValueTo(target.gameObject, iTween.Hash("from", 0f, "to", 1f, "time", seconds,
                "easetype", curve, "ignoretimescale", true, "onupdate", nameof(PaintHotoValue),
                "oncomplete", nameof(FinishHotoValue)));
        }

        [Preserve] void PaintHotoValue(float value) => paint?.Invoke(value);

        [Preserve] void FinishHotoValue()
        {
            var complete = done;
            paint = null;
            done = null;
            complete?.Invoke();
        }

        void Cancel()
        {
            if (paint == null) return;
            paint = null;
            done = null;
            // Destroy is deferred. A replaced tween must not send one last callback this frame.
            foreach (var tween in GetComponents<iTween>()) tween.enabled = false;
            iTween.Stop(gameObject);
        }

        void OnDisable()
        {
            var settle = paint;
            Cancel();
            settle?.Invoke(1);
        }
    }
}
