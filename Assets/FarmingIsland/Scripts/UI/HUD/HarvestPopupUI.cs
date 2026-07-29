using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(CanvasGroup))]
    public class HarvestPopupUI : MonoBehaviour
    {
        private static GameFeelProfile legacyFallbackProfile;

        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private float moveUpPixels = 64f;
        [SerializeField] private float duration = 0.75f;

        public bool IsPlaying { get; private set; }

        private RectTransform rectTransform;
        private CanvasGroup canvasGroup;
        private Tween animationTween;
        private string currentItemId;
        private int currentAmount;
        private float lastPlayTime;
        private Vector3 lastScreenPosition;

        private void Awake()
        {
            CacheComponents();
            gameObject.SetActive(false);
        }

        public void Show(Sprite icon, int amount, Vector3 worldPosition, Camera camera)
        {
            Vector3 screenPosition = camera != null
                ? camera.WorldToScreenPoint(worldPosition)
                : worldPosition;

            GameFeelProfile fallbackProfile = GameFeelManager.Instance != null
                ? GameFeelManager.Instance.Profile
                : GetLegacyFallbackProfile();

            Show(
                icon != null ? icon.name : string.Empty,
                icon,
                amount,
                screenPosition,
                fallbackProfile);
        }

        public void Show(
            string itemId,
            Sprite icon,
            int amount,
            Vector3 screenPosition,
            GameFeelProfile profile)
        {
            CacheComponents();

            currentItemId = itemId;
            currentAmount = Mathf.Max(1, amount);
            lastPlayTime = Time.unscaledTime;
            lastScreenPosition = screenPosition;

            gameObject.SetActive(true);
            IsPlaying = true;

            if (iconImage != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = icon != null;
            }

            RefreshAmountText();
            ApplyProfile(profile);
            PlayAnimation(screenPosition, profile, isMerge: false);
        }

        public bool CanMerge(
            string itemId,
            Vector3 screenPosition,
            GameFeelProfile profile)
        {
            if (!IsPlaying
                || string.IsNullOrEmpty(itemId)
                || itemId != currentItemId
                || profile == null)
            {
                return false;
            }

            if (Time.unscaledTime - lastPlayTime > profile.PopupMergeWindow)
                return false;

            return Vector3.Distance(lastScreenPosition, screenPosition)
                <= profile.PopupMergeDistancePixels;
        }

        public void Merge(
            int amount,
            Vector3 screenPosition,
            GameFeelProfile profile)
        {
            if (!IsPlaying || amount <= 0 || profile == null)
                return;

            currentAmount += amount;
            lastPlayTime = Time.unscaledTime;
            lastScreenPosition = Vector3.Lerp(
                lastScreenPosition,
                screenPosition,
                0.35f);

            RefreshAmountText();
            PlayAnimation(lastScreenPosition, profile, isMerge: true);
        }

        public void HideImmediate()
        {
            CacheComponents();
            animationTween?.Kill();
            animationTween = null;
            IsPlaying = false;
            currentItemId = string.Empty;
            currentAmount = 0;
            gameObject.SetActive(false);
        }

        private void CacheComponents()
        {
            if (rectTransform == null)
                rectTransform = GetComponent<RectTransform>();

            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }

        private void ApplyProfile(GameFeelProfile profile)
        {
            if (profile == null)
                return;

            rectTransform.sizeDelta = profile.PopupSize;

            if (iconImage != null)
            {
                RectTransform iconRect = iconImage.rectTransform;
                iconRect.sizeDelta = Vector2.one * profile.PopupIconSize;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
            }

            if (amountText != null)
            {
                amountText.fontSize = profile.PopupFontSize;
                amountText.fontStyle = FontStyles.Bold;
                amountText.color = profile.PopupTextColor;
                amountText.raycastTarget = false;
            }
        }

        private void PlayAnimation(
            Vector3 screenPosition,
            GameFeelProfile profile,
            bool isMerge)
        {
            animationTween?.Kill();

            float animationDuration =
                profile != null ? profile.PopupDuration : duration;
            float movement =
                profile != null ? profile.PopupMoveUpPixels : moveUpPixels;
            float horizontalJitter =
                profile != null ? profile.PopupHorizontalJitter : 0f;
            float baseScale =
                profile != null ? profile.PopupBaseScale : 1f;
            float startScale = isMerge
                ? baseScale * 0.9f
                : profile != null
                    ? profile.PopupStartScale
                    : 0.65f;
            float peakScale = isMerge
                ? baseScale * 1.14f
                : profile != null
                    ? profile.PopupPeakScale
                    : 1.15f;
            float fadeStart = profile != null
                ? profile.PopupFadeStart
                : 0.45f;
            Ease movementEase = profile != null
                ? profile.PopupMoveEase
                : Ease.OutQuad;

            gameObject.SetActive(true);
            IsPlaying = true;
            canvasGroup.alpha = 1f;
            rectTransform.localScale = Vector3.one * startScale;

            transform.position =
                screenPosition
                + Vector3.right * Random.Range(
                    -horizontalJitter,
                    horizontalJitter);
            Vector2 startPosition = rectTransform.anchoredPosition;
            Vector2 endPosition =
                startPosition + Vector2.up * movement;

            float popSeconds = Mathf.Min(0.14f, animationDuration * 0.3f);
            float settleSeconds = Mathf.Min(
                0.11f,
                Mathf.Max(0.01f, animationDuration - popSeconds));
            float fadeAt = animationDuration * fadeStart;
            float fadeSeconds = Mathf.Max(
                0.01f,
                animationDuration - fadeAt);

            Sequence sequence = DOTween.Sequence()
                .SetUpdate(true);
            sequence.Insert(
                0f,
                rectTransform
                    .DOAnchorPos(endPosition, animationDuration)
                    .SetEase(movementEase));
            sequence.Insert(
                0f,
                rectTransform
                    .DOScale(Vector3.one * peakScale, popSeconds)
                    .SetEase(Ease.OutBack));
            sequence.Insert(
                popSeconds,
                rectTransform
                    .DOScale(Vector3.one * baseScale, settleSeconds)
                    .SetEase(Ease.OutCubic));
            sequence.Insert(
                fadeAt,
                canvasGroup
                    .DOFade(0f, fadeSeconds)
                    .SetEase(Ease.InQuad));
            sequence.OnComplete(HideImmediate);

            animationTween = sequence;
        }

        private void RefreshAmountText()
        {
            if (amountText != null)
                amountText.text = $"+{currentAmount}";
        }

        private static GameFeelProfile GetLegacyFallbackProfile()
        {
            if (legacyFallbackProfile == null)
                legacyFallbackProfile =
                    GameFeelProfile.CreateRuntimeDefault();

            return legacyFallbackProfile;
        }
    }
}
