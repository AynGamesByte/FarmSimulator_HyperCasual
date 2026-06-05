using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(CanvasGroup))]
    public class HarvestPopupUI : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private float moveUpPixels = 64f;
        [SerializeField] private float duration = 0.75f;

        public bool IsPlaying { get; private set; }

        private RectTransform rectTransform;
        private CanvasGroup canvasGroup;
        private Tween animationTween;

        private void Awake()
        {
            CacheComponents();
            gameObject.SetActive(false);
        }

        public void Show(Sprite icon, int amount, Vector3 worldPosition, Camera camera)
        {
            CacheComponents();
            animationTween?.Kill();

            gameObject.SetActive(true);
            IsPlaying = true;
            canvasGroup.alpha = 1f;
            rectTransform.localScale = Vector3.one;

            if (iconImage != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = icon != null;
            }

            if (amountText != null)
                amountText.text = $"+{amount}";

            Vector3 screenPosition = camera != null
                ? camera.WorldToScreenPoint(worldPosition)
                : worldPosition;

            transform.position = screenPosition;
            Vector2 startPosition = rectTransform.anchoredPosition;

            var sequence = DOTween.Sequence();
            sequence.Insert(0f, rectTransform.DOAnchorPos(startPosition + Vector2.up * moveUpPixels, duration).SetEase(Ease.OutQuad));
            sequence.Insert(0f, rectTransform.DOScale(1.15f, 0.12f).SetEase(Ease.OutBack));
            sequence.Insert(0.12f, rectTransform.DOScale(1f, 0.1f));
            sequence.Insert(duration * 0.45f, canvasGroup.DOFade(0f, duration * 0.55f));
            sequence.OnComplete(HideImmediate);

            animationTween = sequence;
        }

        public void HideImmediate()
        {
            CacheComponents();
            animationTween?.Kill();
            animationTween = null;
            IsPlaying = false;
            gameObject.SetActive(false);
        }

        private void CacheComponents()
        {
            if (rectTransform == null)
                rectTransform = GetComponent<RectTransform>();

            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
        }
    }
}
