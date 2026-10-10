using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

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

    /// <summary>
    /// Shared pop animation for modal windows. The fullscreen overlay stays in
    /// place while the authored Panel scales in and out.
    /// </summary>
    public static class WindowScaleAnimation
    {
        private sealed class WindowState
        {
            public GameObject Root;
            public Transform Target;
            public Vector3 VisibleScale;
            public Action CloseRequest;
            public Tween Tween;
            public int Version;
            public bool HasBeenShown;
            public bool RequestedVisible;
        }

        private const float ShowDuration = 0.24f;
        private const float HideDuration = 0.14f;

        private static readonly Dictionary<int, WindowState> States =
            new Dictionary<int, WindowState>();
        private static WindowState activeWindow;

        public static bool HasVisibleWindow
        {
            get
            {
                // Keep closing windows in this check until their animation ends.
                foreach (WindowState state in States.Values)
                {
                    if (state.Root != null && state.Root.activeInHierarchy)
                        return true;
                }
                return false;
            }
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            foreach (WindowState state in States.Values)
                state.Tween?.Kill();

            States.Clear();
            activeWindow = null;
        }

        public static void Show(
            GameObject window,
            Action closeRequest = null)
        {
            if (window == null)
                return;

            Image blocker = window.GetComponent<Image>();
            if (blocker != null)
            {
                Color color = blocker.color;
                color.a = 0f;
                blocker.color = color;
                blocker.raycastTarget = true;
            }

            WindowState state = GetState(window);
            ClosePreviousWindow(state);
            state.CloseRequest = closeRequest;
            activeWindow = state;

            if (window.activeSelf
                && state.HasBeenShown
                && state.RequestedVisible)
            {
                return;
            }

            state.Version++;
            state.Tween?.Kill();
            state.Tween = null;
            state.RequestedVisible = true;

            bool wasActive = window.activeSelf;
            if (!wasActive || !state.HasBeenShown)
                state.Target.localScale = Vector3.zero;

            state.HasBeenShown = true;
            if (!wasActive)
                window.SetActive(true);
            window.transform.SetAsLastSibling();

            GamePushService.Instance?.SetBlockingGameplayUiVisible(
                window,
                true);

            int version = state.Version;
            state.Tween = state.Target
                .DOScale(state.VisibleScale, ShowDuration)
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (state.Version == version)
                        state.Tween = null;
                });
        }

        public static void Hide(
            GameObject window,
            bool immediate = false)
        {
            if (window == null || !window.activeSelf)
                return;

            WindowState state = GetState(window);
            if (state.HasBeenShown && !state.RequestedVisible)
                return;

            if (activeWindow == state)
                activeWindow = null;

            state.Version++;
            state.Tween?.Kill();
            state.Tween = null;
            state.RequestedVisible = false;

            if (immediate || !state.HasBeenShown)
            {
                CompleteHide(state);
                return;
            }

            int version = state.Version;
            state.Tween = state.Target
                .DOScale(Vector3.zero, HideDuration)
                .SetEase(Ease.InBack)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (state.Version != version)
                        return;

                    state.Tween = null;
                    CompleteHide(state);
                });
        }

        private static void ClosePreviousWindow(WindowState nextWindow)
        {
            WindowState previous = activeWindow;
            if (previous == null || previous == nextWindow)
                return;

            activeWindow = null;
            if (previous.Root == null || !previous.Root.activeSelf)
                return;

            if (previous.CloseRequest != null)
                previous.CloseRequest.Invoke();
            else
                Hide(previous.Root);
        }

        private static WindowState GetState(GameObject window)
        {
            int id = window.GetInstanceID();
            if (States.TryGetValue(id, out WindowState state)
                && state.Root == window
                && state.Target != null)
            {
                return state;
            }

            Transform target = window.transform.Find("Panel");
            if (target == null)
                target = window.transform;

            state = new WindowState
            {
                Root = window,
                Target = target,
                VisibleScale = target.localScale
            };
            States[id] = state;
            return state;
        }

        private static void CompleteHide(WindowState state)
        {
            state.Target.localScale = state.VisibleScale;
            state.HasBeenShown = false;
            state.RequestedVisible = false;
            if (state.Root != null)
            {
                state.Root.SetActive(false);
                GamePushService.Instance?.SetBlockingGameplayUiVisible(
                    state.Root,
                    false);
            }
        }
    }
}
