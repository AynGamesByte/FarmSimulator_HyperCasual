using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    [DisallowMultipleComponent]
    public sealed class UIHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private RectTransform[] scaleTargets;
        [SerializeField, Tooltip("Optional shared centre for a HUD block. Leave empty to scale each target in place.")]
        private RectTransform scaleOrigin;
        [SerializeField, Min(1f)] private float hoverScale = 1.06f;
        [SerializeField, Min(0.01f)] private float duration = 0.15f;

        private struct TargetState
        {
            public RectTransform Rect;
            public Vector3 Scale;
            public Vector3 Position;
            public Vector3 Origin;
        }

        private TargetState[] targets;
        private Selectable selectable;
        private Tween hoverTween;
        private float scaleAmount = 1f;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            if (scaleTargets == null || scaleTargets.Length == 0)
                scaleTargets = new[] { transform as RectTransform };

            targets = new TargetState[scaleTargets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                RectTransform rect = scaleTargets[i];
                if (rect == null) continue;
                targets[i] = new TargetState
                {
                    Rect = rect,
                    Scale = rect.localScale,
                    Position = rect.localPosition
                };
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (isActiveAndEnabled && (selectable == null || selectable.IsInteractable()))
                AnimateTo(hoverScale);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (isActiveAndEnabled) AnimateTo(1f);
        }

        private void OnDisable() { ResetScale(); }
        private void OnApplicationFocus(bool focused) { if (!focused) ResetScale(); }

        internal void CompleteAnimation()
        {
            hoverTween?.Complete();
            hoverTween = null;
        }

        private void CompleteTargetPunches()
        {
            if (targets == null) return;
            for (int i = 0; i < targets.Length; i++)
                GameFeelManager.Instance?.CompleteTargetPunch(targets[i].Rect);
        }

        private void AnimateTo(float amount)
        {
            if (targets == null) return;
            CompleteTargetPunches();
            hoverTween?.Kill();
            if (scaleOrigin != null)
            {
                Vector3 centre = scaleOrigin.TransformPoint(scaleOrigin.rect.center);
                for (int i = 0; i < targets.Length; i++)
                {
                    RectTransform rect = targets[i].Rect;
                    if (rect != null)
                        targets[i].Origin = rect.parent != null
                            ? rect.parent.InverseTransformPoint(centre)
                            : centre;
                }
            }
            hoverTween = DOTween.To(() => scaleAmount, ApplyScale, amount, duration)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true)
                .OnComplete(() => hoverTween = null);
        }

        private void ApplyScale(float amount)
        {
            scaleAmount = amount;
            for (int i = 0; i < targets.Length; i++)
            {
                TargetState state = targets[i];
                if (state.Rect == null) continue;
                state.Rect.localScale = state.Scale * amount;
                if (scaleOrigin != null)
                    state.Rect.localPosition = state.Origin + (state.Position - state.Origin) * amount;
            }
        }

        private void ResetScale()
        {
            CompleteTargetPunches();
            hoverTween?.Kill();
            hoverTween = null;
            if (targets != null) ApplyScale(1f);
        }
    }
}
