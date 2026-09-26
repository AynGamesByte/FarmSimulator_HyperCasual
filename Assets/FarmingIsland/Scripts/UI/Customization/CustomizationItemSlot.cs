using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationItemSlot : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private Image iconImage;
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionText;
        [SerializeField] private Button previewButton;
        [SerializeField] private Image borderImage;
        [SerializeField] private Image actionBackground;
        [SerializeField] private GameObject priceContainer;
        [SerializeField] private GameObject currencyIcon;
        [SerializeField] private UIFxSpinPulse previewEffect;

        [Header("Appearance")]
        [SerializeField] private Color normalBorderColor = new Color(0.3f, 0.28f, 0.33f);
        [SerializeField] private Color equippedBorderColor = new Color32(130, 244, 37, 255);
        [SerializeField] private Color purchaseColor = new Color(0.24f, 0.7f, 0.31f);
        [SerializeField] private Color ownedColor = new Color32(255, 194, 24, 255);
        [SerializeField] private Color equippedColor = new Color(0.18f, 0.52f, 0.22f);

        [Header("Selected Action Pulse")]
        [SerializeField, Range(1f, 1.15f)] private float actionPulseScale = 1.045f;
        [SerializeField, Min(0.05f)] private float actionPulseHalfDuration = 0.42f;

        private CustomizationItem item;
        private CustomizationManager manager;
        private Tween actionPulseTween;
        private RectTransform actionPulseTarget;
        private Vector3 actionButtonBaseScale = Vector3.one;
        private Image currencyImage;
        private Sprite authoredCurrencySprite;
        private RectTransform priceRect;
        private Vector2 authoredPriceAnchorMin;
        private Vector2 authoredPriceAnchorMax;
        private Vector2 authoredPriceOffsetMin;
        private Vector2 authoredPriceOffsetMax;
        private TextAlignmentOptions authoredPriceAlignment;
        private bool priceLayoutCached;

        private void Awake()
        {
            if (borderImage != null)
                normalBorderColor = borderImage.color;
        }

        public void Setup(CustomizationItem item, CustomizationManager manager, CustomizationWindow window)
        {
            if (item == null || manager == null || window == null)
            {
                gameObject.SetActive(false);
                return;
            }

            this.item = item;
            this.manager = manager;

            if (currencyIcon == null && priceContainer != null)
            {
                Transform icon = priceContainer.transform.Find("CurrencyIcon");
                if (icon != null)
                    currencyIcon = icon.gameObject;
            }

            CachePriceLayout();
            CacheCurrencyImage();

            if (iconImage != null)
            {
                iconImage.sprite = item.icon;
                iconImage.enabled = item.icon != null;
            }

            if (previewEffect == null)
                previewEffect = GetComponentInChildren<UIFxSpinPulse>(true);

            SetupPreviewButton();

            if (actionButton != null)
            {
                actionButton.onClick.RemoveListener(HandleAction);
                actionButton.onClick.AddListener(HandleAction);
                actionPulseTarget = actionButton.transform as RectTransform;
                CenterPivotPreservingPosition(actionPulseTarget);
                actionButtonBaseScale = actionPulseTarget.localScale;
            }

            UpdateState();
        }

        private void OnDisable()
        {
            SetActionPulse(false);
        }

        private void SetupPreviewButton()
        {
            if (previewButton == null)
                previewButton = GetComponent<Button>();

            if (previewButton == null)
            {
                previewButton = gameObject.AddComponent<Button>();
                previewButton.transition = Selectable.Transition.None;
                previewButton.targetGraphic = GetComponent<Graphic>();
            }

            previewButton.onClick.RemoveListener(HandlePreview);
            previewButton.onClick.AddListener(HandlePreview);
        }

        public void UpdateState()
        {
            if (item == null || manager == null) return;
            bool owned = manager.IsOwned(item);
            bool equipped = manager.IsEquipped(item);
            bool canAfford = manager.CanAfford(item);
            bool usesPaymentFallback = manager.UsesPaymentFallback(item);

            ConfigurePriceLayout(usesPaymentFallback);

            if (priceText != null)
                priceText.text = manager.GetPriceText(item);
            if (currencyIcon != null)
                currencyIcon.SetActive(
                    (!item.IsRealMoneyPurchase || usesPaymentFallback)
                    && !owned);
            if (currencyImage != null)
            {
                Sprite diamondSprite = UIManager.Instance != null
                    ? UIManager.Instance.DiamondCurrencyIconSprite
                    : null;
                currencyImage.sprite = usesPaymentFallback
                    && diamondSprite != null
                    ? diamondSprite
                    : authoredCurrencySprite;
            }

            if (previewEffect != null)
                previewEffect.SetRotationEnabled(manager.IsPreviewed(item));

            if (priceText != null)
                priceText.gameObject.SetActive(!owned);
            if (priceContainer != null) priceContainer.SetActive(!owned);
            if (borderImage != null) borderImage.color = equipped
                ? equippedBorderColor : normalBorderColor;
            if (actionBackground != null) actionBackground.color = equipped
                ? equippedColor : owned ? ownedColor : purchaseColor;

            if (actionButton != null)
                actionButton.interactable = !equipped && (owned || canAfford);

            bool pulseAction = manager.IsPreviewed(item)
                && !equipped
                && actionButton != null
                && actionButton.interactable
                && actionButton.gameObject.activeInHierarchy;
            SetActionPulse(pulseAction);

            if (actionText == null) return;
            actionText.gameObject.SetActive(owned);
            actionText.color = Color.white;

            if (equipped)
                actionText.text = LocalizationManager.Tr("ui.customization.equipped", "НАДЕТО");
            else if (owned)
                actionText.text = LocalizationManager.Tr("ui.customization.equip", "НАДЕТЬ");
        }

        private void CacheCurrencyImage()
        {
            currencyImage = currencyIcon != null
                ? currencyIcon.GetComponent<Image>()
                : null;
            if (currencyImage != null && authoredCurrencySprite == null)
                authoredCurrencySprite = currencyImage.sprite;
        }

        private void CachePriceLayout()
        {
            if (priceLayoutCached || priceText == null)
                return;

            priceRect = priceText.transform as RectTransform;
            if (priceRect != null)
            {
                authoredPriceAnchorMin = priceRect.anchorMin;
                authoredPriceAnchorMax = priceRect.anchorMax;
                authoredPriceOffsetMin = priceRect.offsetMin;
                authoredPriceOffsetMax = priceRect.offsetMax;
            }

            authoredPriceAlignment = priceText.alignment;
            priceLayoutCached = true;
        }

        private void ConfigurePriceLayout(bool usesPaymentFallback)
        {
            if (item == null || priceText == null)
                return;

            bool stretchForRealMoney = item.IsRealMoneyPurchase
                && !usesPaymentFallback;
            if (priceRect != null)
            {
                priceRect.anchorMin = stretchForRealMoney
                    ? Vector2.zero
                    : authoredPriceAnchorMin;
                priceRect.anchorMax = stretchForRealMoney
                    ? Vector2.one
                    : authoredPriceAnchorMax;
                priceRect.offsetMin = stretchForRealMoney
                    ? Vector2.zero
                    : authoredPriceOffsetMin;
                priceRect.offsetMax = stretchForRealMoney
                    ? Vector2.zero
                    : authoredPriceOffsetMax;
            }

            priceText.alignment = stretchForRealMoney
                ? TextAlignmentOptions.Center
                : authoredPriceAlignment;
        }

        private void HandlePreview()
        {
            manager.Preview(item);
        }

        private void HandleAction()
        {
            if (manager.IsOwned(item))
                manager.Equip(item);
            else
                manager.TryPurchaseAndEquip(item);
        }

        private void SetActionPulse(bool shouldPulse)
        {
            if (actionPulseTarget == null)
                return;

            if (!shouldPulse)
            {
                actionPulseTween?.Kill();
                actionPulseTween = null;
                actionPulseTarget.localScale = actionButtonBaseScale;
                return;
            }

            if (actionPulseTween != null && actionPulseTween.IsActive())
                return;

            actionPulseTarget.localScale = actionButtonBaseScale;
            actionPulseTween = actionPulseTarget
                .DOScale(actionButtonBaseScale * actionPulseScale, actionPulseHalfDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        private static void CenterPivotPreservingPosition(RectTransform target)
        {
            if (target == null || target.pivot == new Vector2(0.5f, 0.5f))
                return;

            Vector3 worldCenter = target.TransformPoint(target.rect.center);
            target.pivot = new Vector2(0.5f, 0.5f);
            Vector3 shiftedWorldCenter = target.TransformPoint(target.rect.center);
            target.position += worldCenter - shiftedWorldCenter;
        }
    }
}
