using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class RewardCardView : MonoBehaviour
    {
        [SerializeField] private RectTransform root;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI amountText;
        [SerializeField] private TextMeshProUGUI rarityText;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image borderImage;

        [Header("Animation")]
        [SerializeField, Min(0.01f)] private float appearSeconds = 0.22f;

        [Header("Rarity Colors")]
        [SerializeField] private Color commonColor = new Color32(210, 218, 226, 255);
        [SerializeField] private Color uncommonColor = new Color32(74, 222, 128, 255);
        [SerializeField] private Color rareColor = new Color32(96, 165, 250, 255);
        [SerializeField] private Color epicColor = new Color32(192, 132, 252, 255);
        [SerializeField] private Color legendaryColor = new Color32(251, 191, 36, 255);

        public RectTransform RectTransform
        {
            get
            {
                if (root == null)
                    root = transform as RectTransform;

                return root;
            }
        }

        public RectTransform FlySource
        {
            get
            {
                if (iconImage != null)
                    return iconImage.rectTransform;

                return RectTransform;
            }
        }

        private void Awake()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            HideImmediate();
        }

        public void Setup(RewardPresentationViewData reward)
        {
            gameObject.SetActive(reward != null);
            if (reward == null) return;

            if (iconImage != null)
            {
                iconImage.sprite = reward.Icon;
                iconImage.enabled = reward.Icon != null;
            }

            if (titleText != null)
                titleText.text = reward.TitleText;

            if (amountText != null)
                amountText.text = reward.AmountText;

            if (rarityText != null)
                rarityText.text = GetRarityText(reward.Rarity);

            SetRarityVisual(reward.Rarity);
        }

        public void SetRarityVisual(RewardRarity rarity)
        {
            Color rarityColor = GetRarityColor(rarity);

            if (borderImage != null)
                borderImage.color = rarityColor;

            if (backgroundImage != null)
                backgroundImage.color = Color.Lerp(Color.black, rarityColor, 0.18f);
        }

        public IEnumerator PlayAppearAnimation()
        {
            RectTransform rect = RectTransform;
            if (rect == null) yield break;

            gameObject.SetActive(true);
            SetAlpha(0f);
            rect.localScale = Vector3.zero;

            float elapsed = 0f;
            while (elapsed < appearSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / appearSeconds);
                float eased = EaseOutBack(t);

                rect.localScale = Vector3.one * eased;
                SetAlpha(t);

                yield return null;
            }

            rect.localScale = Vector3.one;
            SetAlpha(1f);
        }

        public void HideImmediate()
        {
            SetAlpha(0f);

            RectTransform rect = RectTransform;
            if (rect != null)
                rect.localScale = Vector3.zero;

            gameObject.SetActive(false);
        }

        private void SetAlpha(float alpha)
        {
            if (canvasGroup != null)
                canvasGroup.alpha = alpha;
        }

        private Color GetRarityColor(RewardRarity rarity)
        {
            switch (rarity)
            {
                case RewardRarity.Uncommon:
                    return uncommonColor;

                case RewardRarity.Rare:
                    return rareColor;

                case RewardRarity.Epic:
                    return epicColor;

                case RewardRarity.Legendary:
                    return legendaryColor;

                default:
                    return commonColor;
            }
        }

        private string GetRarityText(RewardRarity rarity)
        {
            switch (rarity)
            {
                case RewardRarity.Uncommon:
                    return LocalizationManager.Tr("reward.rarity.uncommon", "Uncommon");

                case RewardRarity.Rare:
                    return LocalizationManager.Tr("reward.rarity.rare", "Rare");

                case RewardRarity.Epic:
                    return LocalizationManager.Tr("reward.rarity.epic", "Epic");

                case RewardRarity.Legendary:
                    return LocalizationManager.Tr("reward.rarity.legendary", "Legendary");

                default:
                    return LocalizationManager.Tr("reward.rarity.common", "Common");
            }
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}
