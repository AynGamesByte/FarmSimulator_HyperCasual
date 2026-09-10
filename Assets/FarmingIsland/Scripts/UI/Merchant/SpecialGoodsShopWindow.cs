using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public sealed class SpecialGoodsShopWindow : MonoBehaviour
    {
        private static readonly Color[] CardColors =
        {
            new Color32(57, 104, 190, 255),
            new Color32(186, 108, 42, 255),
            new Color32(111, 71, 177, 255)
        };

        [Header("UI")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text diamondBalanceText;
        [SerializeField] private Button closeButton;
        [SerializeField] private RectTransform offersContent;
        [SerializeField] private SpecialGoodsOfferCard offerTemplate;
        [SerializeField] private TMP_Text statusText;

        private readonly List<SpecialGoodsOfferCard> cards =
            new List<SpecialGoodsOfferCard>();

        private SpecialGoodsShop owner;
        private PlayerController player;
        private Inventory inventory;
        private SpecialGoodsCatalog catalog;
        private SpecialGoodsOffer purchasingOffer;
        private GamePushService subscribedService;

        internal bool CanStartDiamondPurchase => player != null
            && inventory != null
            && purchasingOffer == null;
        internal bool CanStartRealMoneyPurchase => player != null
            && inventory != null
            && purchasingOffer == null
            && subscribedService != null
            && subscribedService.ArePaymentsAvailable();

        private void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(HandleClose);

            if (offerTemplate != null)
                offerTemplate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += HandleLanguageChanged;
            SubscribeToPayments();

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnDiamondsChanged += HandleDiamondsChanged;

            Refresh();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
            UnsubscribeFromPayments();

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnDiamondsChanged -= HandleDiamondsChanged;
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(HandleClose);

            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
            UnsubscribeFromPayments();
        }

        public void Configure(
            TMP_Text configuredTitle,
            TMP_Text configuredSubtitle,
            TMP_Text configuredDiamondBalance,
            Button configuredClose,
            RectTransform configuredOffersContent,
            SpecialGoodsOfferCard configuredOfferTemplate,
            TMP_Text configuredStatus)
        {
            titleText = configuredTitle;
            subtitleText = configuredSubtitle;
            diamondBalanceText = configuredDiamondBalance;
            closeButton = configuredClose;
            offersContent = configuredOffersContent;
            offerTemplate = configuredOfferTemplate;
            statusText = configuredStatus;
        }

        public void Show(
            SpecialGoodsShop configuredOwner,
            PlayerController configuredPlayer,
            SpecialGoodsCatalog configuredCatalog)
        {
            owner = configuredOwner;
            player = configuredPlayer;
            inventory = player != null ? player.Inventory : null;
            catalog = configuredCatalog;
            purchasingOffer = null;

            gameObject.SetActive(true);
            SubscribeToPayments();
            RebuildCards();
            Refresh();
        }

        public void Hide()
        {
            if (purchasingOffer != null)
                return;

            owner = null;
            player = null;
            inventory = null;
            catalog = null;
            gameObject.SetActive(false);
        }

        internal int GetOwnedAmount(SpecialGoodsOffer offer)
        {
            return inventory != null && offer != null && offer.Item != null
                ? inventory.CountItem(offer.Item.ItemId)
                : 0;
        }

        internal bool IsPurchasing(SpecialGoodsOffer offer)
        {
            return purchasingOffer == offer;
        }

        internal bool TryGetRealMoneyProduct(
            SpecialGoodsOffer offer,
            out GamePushService.PaymentProductInfo product)
        {
            if (offer != null
                && offer.RealMoneyPurchaseEnabled
                && subscribedService != null)
            {
                return subscribedService.TryGetPaymentProduct(
                    offer.GamePushProductTag,
                    out product);
            }

            product = default;
            return false;
        }

        internal void BuyWithDiamonds(SpecialGoodsOffer offer)
        {
            if (!CanBeginPurchase(offer)
                || !offer.DiamondPurchaseEnabled)
            {
                return;
            }

            if (!EnsureInventorySpace(offer))
                return;

            IslandManager manager = IslandManager.Instance;
            if (manager == null || !manager.SpendDiamonds(offer.DiamondPrice))
            {
                UIManager.Instance?.ShowMessage(
                    LocalizationManager.Tr(
                        "ui.toast.not_enough_diamonds",
                        "Мало алмазов"));
                return;
            }

            if (!inventory.TryAddRewardItem(
                    offer.Item.ItemId,
                    offer.Amount))
            {
                manager.AddDiamonds(offer.DiamondPrice);
                return;
            }

            manager.SaveGameNow();
            CompleteItemGrant(offer);
        }

        internal void BuyWithRealMoney(SpecialGoodsOffer offer)
        {
            if (!CanBeginPurchase(offer)
                || !offer.RealMoneyPurchaseEnabled)
            {
                return;
            }

            if (!EnsureInventorySpace(offer))
                return;

            GamePushService service = subscribedService;
            purchasingOffer = offer;
            Refresh();

            if (service == null
                || !service.TryPurchaseConsumable(
                    offer.GamePushProductTag,
                    success => HandleRealMoneyPurchaseCompleted(
                        offer,
                        success)))
            {
                purchasingOffer = null;
                ShowPurchaseUnavailable(offer);
                return;
            }
        }

        private bool CanBeginPurchase(SpecialGoodsOffer offer)
        {
            return offer != null
                && offer.IsValid
                && player != null
                && inventory != null
                && purchasingOffer == null;
        }

        private bool EnsureInventorySpace(SpecialGoodsOffer offer)
        {
            bool hasSpace = inventory != null
                && offer != null
                && offer.Item != null
                && inventory.CanAddItem(
                    offer.Item.ItemId,
                    offer.Amount);
            if (!hasSpace)
                UIManager.Instance?.ShowInventoryFullMessage();

            return hasSpace;
        }

        private void HandleRealMoneyPurchaseCompleted(
            SpecialGoodsOffer offer,
            bool success)
        {
            purchasingOffer = null;

            if (!success)
            {
                UIManager.Instance?.ShowMessage(
                    LocalizationManager.Tr(
                        "ui.toast.purchase_failed",
                        "Покупка не завершена"));
                Refresh();
                return;
            }

            if (!EnsureInventorySpace(offer)
                || !inventory.TryAddRewardItem(
                    offer.Item.ItemId,
                    offer.Amount))
            {
                Debug.LogError(
                    $"Paid special item could not be added: {offer.Item.ItemId}.",
                    this);
                Refresh();
                return;
            }

            IslandManager.Instance?.SaveGameNow();
            CompleteItemGrant(offer);
        }

        private void CompleteItemGrant(SpecialGoodsOffer offer)
        {
            AudioManager.Instance?.PlaySFX(AudioID.Cash);
            UIManager.Instance?.ShowMessage(
                LocalizationManager.TrFormat(
                    "ui.special_shop.received_format",
                    offer.Amount,
                    offer.Item.DisplayName));
            Refresh();
        }

        private void ShowPurchaseUnavailable(SpecialGoodsOffer offer)
        {
            string message = subscribedService != null
                && subscribedService.IsPaymentCatalogReady
                && !subscribedService.TryGetPaymentProduct(
                    offer.GamePushProductTag,
                    out _)
                ? LocalizationManager.TrFormat(
                    "ui.special_shop.product_missing_format",
                    offer.GamePushProductTag)
                : LocalizationManager.Tr(
                    "ui.toast.purchase_unavailable",
                    "Покупки сейчас недоступны");

            UIManager.Instance?.ShowMessage(message);
            Refresh();
        }

        private void RebuildCards()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null)
                    Destroy(cards[i].gameObject);
            }
            cards.Clear();

            if (catalog == null
                || offersContent == null
                || offerTemplate == null)
            {
                return;
            }

            IReadOnlyList<SpecialGoodsOffer> offers = catalog.Offers;
            for (int i = 0; i < offers.Count; i++)
            {
                SpecialGoodsOffer offer = offers[i];
                if (offer == null || !offer.IsValid)
                    continue;

                SpecialGoodsOfferCard card = Instantiate(
                    offerTemplate,
                    offersContent,
                    false);
                card.name = $"Offer_{offer.OfferId}";
                card.gameObject.SetActive(true);
                card.Bind(
                    offer,
                    this,
                    CardColors[cards.Count % CardColors.Length]);
                cards.Add(card);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(offersContent);
        }

        private void HandleClose()
        {
            if (purchasingOffer != null)
                return;

            if (owner != null)
                owner.CloseShopWindow();
            else
                Hide();
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            Refresh();
        }

        private void HandleDiamondsChanged(int _)
        {
            Refresh();
        }

        private void SubscribeToPayments()
        {
            GamePushService service = GamePushService.Instance;
            if (subscribedService == service)
                return;

            UnsubscribeFromPayments();
            subscribedService = service;
            if (subscribedService != null)
                subscribedService.PaymentsChanged += Refresh;
        }

        private void UnsubscribeFromPayments()
        {
            if (subscribedService != null)
                subscribedService.PaymentsChanged -= Refresh;
            subscribedService = null;
        }

        private void Refresh()
        {
            if (!gameObject.activeInHierarchy)
                return;

            if (titleText != null)
            {
                titleText.text = LocalizationManager.Tr(
                    "ui.special_shop.title",
                    "ОСОБЫЕ ТОВАРЫ");
                LocalizationManager.ApplyCurrentFont(titleText);
            }

            if (subtitleText != null)
            {
                subtitleText.text = LocalizationManager.Tr(
                    "ui.special_shop.subtitle",
                    "Покупки сразу попадают в инвентарь");
                LocalizationManager.ApplyCurrentFont(subtitleText);
            }

            if (diamondBalanceText != null)
            {
                diamondBalanceText.text = IslandManager.Instance != null
                    ? IslandManager.Instance.Diamonds.ToAbbreviatedString()
                    : "0";
                LocalizationManager.ApplyCurrentFont(diamondBalanceText);
            }

            bool purchasing = purchasingOffer != null;
            if (closeButton != null)
                closeButton.interactable = !purchasing;

            if (statusText != null)
            {
                statusText.text = purchasing
                    ? LocalizationManager.Tr(
                        "ui.special_shop.payment_hint",
                        "Завершите покупку в окне оплаты")
                    : LocalizationManager.Tr(
                        "ui.special_shop.choice_hint",
                        "Выберите оплату алмазами или реальными деньгами");
                LocalizationManager.ApplyCurrentFont(statusText);
            }

            for (int i = 0; i < cards.Count; i++)
                cards[i]?.Refresh();
        }
    }
}
