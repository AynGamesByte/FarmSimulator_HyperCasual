using System;
using DG.Tweening;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    /// <summary>Reusable, interruptible appearance for UI and world visuals. No idle Update callback.</summary>
    [DisallowMultipleComponent]
    public sealed class ScaleVisibility : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField, Min(0f)] private float showDuration = 0.24f;
        [SerializeField, Min(0f)] private float hideDuration = 0.18f;
        [SerializeField] private Ease showEase = Ease.OutBack;
        [SerializeField] private Ease hideEase = Ease.InCubic;
        [SerializeField] private bool useUnscaledTime = true;
        [SerializeField] private bool startHidden = true;

        public event Action<bool> VisibilitySettled;
        public bool IsAnimating => visibilityTween != null && visibilityTween.IsActive();
        public bool IsShown => target != null && target.gameObject.activeSelf;

        private Vector3 visibleScale;
        private Tween visibilityTween;
        private float amount;
        private bool initialized;
        private bool requestedVisible;

        private void Awake() { Initialize(); }
        private void OnDisable() { CancelAnimation(); }
        private void OnDestroy() { CancelAnimation(); }

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            if (target == null) target = transform;
            visibleScale = target.localScale;
            requestedVisible = !startHidden;
            Apply(requestedVisible ? 1f : 0f);
            target.gameObject.SetActive(requestedVisible);
        }

        public void SetVisible(bool visible, bool immediate = false)
        {
            Initialize();
            if (!immediate && requestedVisible == visible && IsAnimating) return;
            requestedVisible = visible;
            CancelAnimation();
            float destination = visible ? 1f : 0f;
            if (visible) target.gameObject.SetActive(true);
            float duration = visible ? showDuration : hideDuration;
            if (immediate || duration <= 0f || Mathf.Approximately(amount, destination))
            {
                Complete(visible);
                return;
            }

            // Reverse from the current scale, so rapid show/hide requests never snap or run stale callbacks.
            visibilityTween = DOTween.To(() => amount, Apply, destination, duration)
                .SetEase(visible ? showEase : hideEase)
                .SetUpdate(useUnscaledTime)
                .OnComplete(() => Complete(visible));
        }

        private void Apply(float value)
        {
            amount = value;
            if (target != null) target.localScale = visibleScale * Mathf.Max(0f, value);
            if (canvasGroup != null) canvasGroup.alpha = Mathf.Clamp01(value);
        }

        private void Complete(bool visible)
        {
            visibilityTween = null;
            Apply(visible ? 1f : 0f);
            if (target != null) target.gameObject.SetActive(visible);
            VisibilitySettled?.Invoke(visible);
        }

        private void CancelAnimation()
        {
            visibilityTween?.Kill();
            visibilityTween = null;
        }
    }
}
