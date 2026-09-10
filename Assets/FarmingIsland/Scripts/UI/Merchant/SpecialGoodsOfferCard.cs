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

        private SpecialGoodsOffer offer;
        private SpecialGoodsShopWindow owner;

        private void Awake()
        {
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
            TMP_Text configuredRealMoneyPrice)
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
        }

        public void Bind(
            SpecialGoodsOffer configuredOffer,
            SpecialGoodsShopWindow configuredOwner,
            Color cardColor)
        {
            offer = configuredOffer;
            owner = configuredOwner;

            if (background != null)
                background.color = cardColor;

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

            ItemData item = offer.Item;
            if (itemIcon != null)
            {
                itemIcon.sprite = item.Icon;
                itemIcon.enabled = item.Icon != null;
                itemIcon.preserveAspect = true;
            }

            if (nameText != null)
            {
                nameText.text = item.DisplayName;
                LocalizationManager.ApplyCurrentFont(nameText);
            }

            if (amountText != null)
            {
                amountText.text = $"x{offer.Amount}";
                LocalizationManager.ApplyCurrentFont(amountText);
            }

            if (ownedText != null)
            {
                ownedText.text = LocalizationManager.TrFormat(
                    "ui.special_shop.in_inventory_format",
                    owner.GetOwnedAmount(offer));
                LocalizationManager.ApplyCurrentFont(ownedText);
            }

            RefreshDiamondButton();
            RefreshRealMoneyButton();
        }

        private void RefreshDiamondButton()
        {
            bool visible = offer.DiamondPurchaseEnabled;
            if (diamondButton != null)
            {
                diamondButton.gameObject.SetActive(visible);
                diamondButton.interactable = visible
                    && owner.CanStartDiamondPurchase;
            }

            if (diamondButtonImage != null)
            {
                diamondButtonImage.color = diamondButton != null
                    && diamondButton.interactable
                    ? DiamondColor
                    : DisabledColor;
            }

            if (diamondPriceText != null)
            {
                diamondPriceText.text = offer.DiamondPrice.ToString();
                LocalizationManager.ApplyCurrentFont(diamondPriceText);
            }
        }

        private void RefreshRealMoneyButton()
        {
            bool visible = offer.RealMoneyPurchaseEnabled;
            bool hasProduct = owner.TryGetRealMoneyProduct(
                offer,
                out GamePushService.PaymentProductInfo product);
            bool purchasingThis = owner.IsPurchasing(offer);

            if (realMoneyButton != null)
            {
                realMoneyButton.gameObject.SetActive(visible);
                realMoneyButton.interactable = visible
                    && hasProduct
                    && owner.CanStartRealMoneyPurchase;
            }

            if (realMoneyButtonImage != null)
            {
                realMoneyButtonImage.color = realMoneyButton != null
                    && realMoneyButton.interactable
                    ? AvailableColor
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
