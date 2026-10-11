using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public sealed class SpecialGoodsOfferCard : MonoBehaviour
    {
        private static readonly Color AvailableColor =
            new Color32(43, 173, 235, 255);
        private static readonly Color DiamondColor =
            new Color32(63, 201, 60, 255);
        private static readonly Color DisabledColor =
            new Color32(82, 78, 91, 255);

        [SerializeField] private bool useAuthoredPaymentLayout;
        [SerializeField] private Image background;
        [SerializeField] private Image itemIcon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private TMP_Text ownedText;
        [SerializeField] private Button diamondButton;
        [SerializeField] private Image diamondButtonImage;
        [SerializeField] private TMP_Text diamondPriceText;
        [SerializeField] private Button realMoneyButton;
        [SerializeField] private Image realMoneyButtonImage;
        [SerializeField] private TMP_Text realMoneyPriceText;
        [SerializeField] private GameObject purchasedOverlay;
        [SerializeField] private TMP_Text purchasedText;

        private SpecialGoodsOffer offer;
        private SpecialGoodsShopWindow owner;
        private Image diamondCurrencyIcon;

        private void Awake()
        {
            CacheDiamondIcon();
            if (diamondButton != null)
                diamondButton.onClick.AddListener(BuyWithDiamonds);
            if (realMoneyButton != null)
                realMoneyButton.onClick.AddListener(BuyWithRealMoney);
        }

        private void OnDestroy()
        {
            if (diamondButton != null)
                diamondButton.onClick.RemoveListener(BuyWithDiamonds);
            if (realMoneyButton != null)
                realMoneyButton.onClick.RemoveListener(BuyWithRealMoney);
        }

        public void Configure(
            Image configuredBackground,
            Image configuredItemIcon,
            TMP_Text configuredName,
            TMP_Text configuredAmount,
            TMP_Text configuredOwned,
            Button configuredDiamondButton,
            TMP_Text configuredDiamondPrice,
            Button configuredRealMoneyButton,
            TMP_Text configuredRealMoneyPrice,
            GameObject configuredPurchasedOverlay = null,
            TMP_Text configuredPurchasedText = null)
        {
            background = configuredBackground;
            itemIcon = configuredItemIcon;
            nameText = configuredName;
            amountText = configuredAmount;
            ownedText = configuredOwned;
            diamondButton = configuredDiamondButton;
            diamondButtonImage = configuredDiamondButton != null
                ? configuredDiamondButton.GetComponent<Image>()
                : null;
            diamondPriceText = configuredDiamondPrice;
            realMoneyButton = configuredRealMoneyButton;
            realMoneyButtonImage = configuredRealMoneyButton != null
                ? configuredRealMoneyButton.GetComponent<Image>()
                : null;
            realMoneyPriceText = configuredRealMoneyPrice;
            purchasedOverlay = configuredPurchasedOverlay;
            purchasedText = configuredPurchasedText;
            CacheDiamondIcon();
        }

        public void Bind(
            SpecialGoodsOffer configuredOffer,
            SpecialGoodsShopWindow configuredOwner,
            Color cardColor)
        {
            offer = configuredOffer;
            owner = configuredOwner;

            if (background != null)
            {
                background.color = offer != null
                    && offer.RewardType == SpecialGoodsRewardType.SpeedPotion
                    ? new Color32(183, 53, 59, 255)
                    : offer != null
                        && offer.RewardType == SpecialGoodsRewardType.PremiumToolSet
                        ? new Color32(207, 153, 32, 255)
                        : cardColor;
            }

            Refresh();
        }

        public void Refresh()
        {
            bool valid = offer != null && offer.IsValid && owner != null;
            if (!valid)
            {
                gameObject.SetActive(false);
                return;
            }

            if (itemIcon != null)
            {
                itemIcon.sprite = offer.Icon;
                itemIcon.enabled = offer.Icon != null;
                itemIcon.preserveAspect = true;
                itemIcon.color = offer.RewardType == SpecialGoodsRewardType.RareToolSet
                    ? new Color32(164, 220, 255, 255)
                    : offer.RewardType == SpecialGoodsRewardType.PremiumToolSet
                        ? new Color32(255, 213, 116, 255)
                        : Color.white;
            }

            if (nameText != null)
            {
                nameText.text = offer.DisplayName;
                LocalizationManager.ApplyCurrentFont(nameText);
            }

            if (amountText != null)
            {
                amountText.gameObject.SetActive(offer.Item != null);
                amountText.text = $"x{offer.Amount}";
                LocalizationManager.ApplyCurrentFont(amountText);
            }

            if (ownedText != null)
            {
                ownedText.text = offer.Item != null
                    ? LocalizationManager.TrFormat(
                        "ui.special_shop.in_inventory_format",
                        owner.GetOwnedAmount(offer))
                    : offer.Description;
                LocalizationManager.ApplyCurrentFont(ownedText);
            }

            bool purchased = offer.IsOneTimePurchase && owner.IsOwned(offer);
            if (purchasedOverlay != null)
                purchasedOverlay.SetActive(purchased);
            if (purchasedText != null)
            {
                purchasedText.text = LocalizationManager.Tr(
                    "ui.special_shop.purchased",
                    LocalizationManager.Select("Приобретено", "Purchased"));
                LocalizationManager.ApplyCurrentFont(purchasedText);
            }

            if (!useAuthoredPaymentLayout)
                RefreshPaymentLayout();
            RefreshDiamondButton();
            RefreshRealMoneyButton();
        }

        private void RefreshDiamondButton()
        {
            bool visible = owner.IsDiamondPurchaseVisible(offer);
            if (diamondButton != null)
            {
                diamondButton.gameObject.SetActive(visible);
                diamondButton.interactable = visible
                    && !owner.IsOwned(offer)
                    && owner.CanStartDiamondPurchase;
            }

            if (diamondButtonImage != null)
            {
                diamondButtonImage.color = diamondButton != null
                    && diamondButton.interactable
                    ? DiamondColor
                    : owner != null
                        ? owner.NeutralSurfaceColor
                        : DisabledColor;
            }

            if (diamondPriceText != null)
            {
                diamondPriceText.text = owner.GetDiamondPrice(offer).ToString();
                LocalizationManager.ApplyCurrentFont(diamondPriceText);
            }
        }

        private void RefreshRealMoneyButton()
        {
            bool visible = owner.IsRealMoneyPurchaseVisible(offer)
                || (useAuthoredPaymentLayout
                    && offer.RealMoneyPurchaseEnabled
                    && !owner.UsesPaymentFallback(offer));
            bool hasProduct = owner.TryGetRealMoneyProduct(
                offer,
                out GamePushService.PaymentProductInfo product);
            bool purchasingThis = owner.IsPurchasing(offer);

            if (realMoneyButton != null)
            {
                realMoneyButton.gameObject.SetActive(visible);
                realMoneyButton.interactable = visible
                    && !owner.IsOwned(offer)
                    && hasProduct
                    && owner.CanStartRealMoneyPurchase;
            }

            if (realMoneyButtonImage != null)
            {
                realMoneyButtonImage.color = realMoneyButton != null
                    && realMoneyButton.interactable
                    ? AvailableColor
                    : owner != null
                        ? owner.NeutralSurfaceColor
                        : DisabledColor;
            }

            if (realMoneyPriceText == null)
                return;

            if (purchasingThis)
            {
                realMoneyPriceText.text = LocalizationManager.Tr(
                    "ui.special_shop.processing",
                    "ОБРАБОТКА...");
            }
            else if (hasProduct)
            {
                realMoneyPriceText.text = product.GetDisplayPrice();
            }
            else
            {
                GamePushService service = GamePushService.Instance;
                realMoneyPriceText.text = service != null
                    && service.IsPaymentCatalogReady
                    ? LocalizationManager.Tr(
                        "ui.status.unavailable",
                        "Недоступно")
                    : LocalizationManager.Tr(
                        "ui.label.loading",
                        "Загрузка");
            }

            LocalizationManager.ApplyCurrentFont(realMoneyPriceText);
        }

        private void CacheDiamondIcon()
        {
            Transform icon = diamondButton != null
                ? diamondButton.transform.Find("DiamondIcon")
                : null;
            diamondCurrencyIcon = icon != null ? icon.GetComponent<Image>() : null;
        }

        private void RefreshPaymentLayout()
        {
            // Most offers have one payment method. Keep that button full width;
            // catalogs that enable both methods share the same bottom row.
            bool both = owner.IsDiamondPurchaseVisible(offer)
                && owner.IsRealMoneyPurchaseVisible(offer);
            float width = both ? 123f : 258f;
            SetButtonRect(diamondButton, both ? -67.5f : 0f, width);
            SetButtonRect(realMoneyButton, both ? 67.5f : 0f, width);

            if (diamondCurrencyIcon != null)
            {
                diamondCurrencyIcon.rectTransform.anchoredPosition =
                    new Vector2(both ? -37f : -78f, 0f);
                diamondCurrencyIcon.rectTransform.sizeDelta =
                    Vector2.one * (both ? 25f : 34f);
            }
            if (diamondPriceText != null)
            {
                diamondPriceText.rectTransform.anchoredPosition =
                    new Vector2(both ? 18f : 24f, 0f);
                diamondPriceText.rectTransform.sizeDelta =
                    new Vector2(both ? 72f : 160f, 38f);
            }
            if (realMoneyPriceText != null)
                realMoneyPriceText.rectTransform.sizeDelta = new Vector2(width - 12f, 38f);
        }

        private static void SetButtonRect(Button button, float x, float width)
        {
            if (button == null)
                return;

            RectTransform rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x, -99f);
            rect.sizeDelta = new Vector2(width, 44f);
        }

        private void BuyWithDiamonds()
        {
            owner?.BuyWithDiamonds(offer);
        }

        private void BuyWithRealMoney()
        {
            owner?.BuyWithRealMoney(offer);
        }
    }
}
