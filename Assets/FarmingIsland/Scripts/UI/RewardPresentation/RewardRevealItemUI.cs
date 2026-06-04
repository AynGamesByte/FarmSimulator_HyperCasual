using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class RewardRevealItemUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text amountText;

        private RectTransform rectTransform;

        public RectTransform RectTransform
        {
            get
            {
                if (rectTransform == null)
                    rectTransform = transform as RectTransform;

                return rectTransform;
            }
        }

        public void Set(RewardPresentationViewData data)
        {
            SetActive(data != null);
            if (data == null) return;

            if (iconImage != null)
            {
                iconImage.sprite = data.Icon;
                iconImage.enabled = data.Icon != null;
            }

            if (amountText != null)
                amountText.text = data.AmountText;
        }

        public void SetActive(bool active)
        {
            gameObject.SetActive(active);
            SetAlpha(active ? 1f : 0f);
        }

        public void SetAlpha(float alpha)
        {
            if (canvasGroup != null)
                canvasGroup.alpha = alpha;
        }
    }
}
