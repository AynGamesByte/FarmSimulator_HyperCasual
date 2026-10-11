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

        [Header("Window size")]
        [SerializeField] private RectTransform panel;
        [SerializeField, Range(0.5f, 1f)] private float screenWidthFraction = 0.9f;
        [SerializeField, Range(0.5f, 1f)] private float screenHeightFraction = 0.8f;

        private readonly List<SpecialGoodsOfferCard> cards =
            new List<SpecialGoodsOfferCard>();

        private SpecialGoodsShop owner;
        private PlayerController player;
        private Inventory inventory;
        private SpecialGoodsCatalog catalog;
        private SpecialGoodsOffer purchasingOffer;
        private GamePushService subscribedService;
        private Color neutralSurfaceColor = new Color32(82, 78, 91, 255);

        public event System.Action Refreshed;
        public bool IsPurchasePending => purchasingOffer != null;
        internal Color NeutralSurfaceColor => neutralSurfaceColor;

        internal bool CanStartDiamondPurchase => player != null
            && inventory != null
            && purchasingOffer == null
            && (subscribedService == null || !subscribedService.IsPurchaseInProgress);
        internal bool CanStartRealMoneyPurchase => player != null
            && inventory != null
            && purchasingOffer == null
            && subscribedService != null
            && !subscribedService.IsPurchaseInProgress
            && subscribedService.ArePaymentsAvailable();

        internal bool UsesPaymentFallback(SpecialGoodsOffer offer)
        {
            return offer != null
                && offer.PaymentFallbackDiamondPurchaseEnabled
                && subscribedService != null
                && subscribedService.ShouldUseDiamondPaymentFallback();
        }

        internal bool IsDiamondPurchaseVisible(SpecialGoodsOffer offer)
        {
            return offer != null
                && (UsesPaymentFallback(offer)
                    || offer.DiamondPurchaseEnabled);
        }

        internal int GetDiamondPrice(SpecialGoodsOffer offer)
        {
            if (offer == null)
                return 0;

            return UsesPaymentFallback(offer)
                ? offer.PaymentFallbackDiamondPrice
                : offer.DiamondPrice;
        }

        internal bool IsRealMoneyPurchaseVisible(SpecialGoodsOffer offer)
        {
            return offer != null
                && offer.RealMoneyPurchaseEnabled
                && subscribedService != null
                && subscribedService.ArePaymentsAvailable();
        }

        private void Awake()
        {
            CachePaletteColor();

            if (closeButton != null)
                closeButton.onClick.AddListener(HandleClose);

            if (offerTemplate != null)
                offerTemplate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            FitPanel();
            LocalizationManager.LanguageChanged += HandleLanguageChanged;
            SpecialGoodsProgression.Changed += Refresh;
            SubscribeToPayments();

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnDiamondsChanged += HandleDiamondsChanged;

            Refresh();
        }

        private void OnRectTransformDimensionsChange()
        {
            FitPanel();
        }

        private void FitPanel()
        {
            if (panel == null)
                panel = transform.Find("Panel") as RectTransform;
            if (panel == null || !(transform is RectTransform root))
                return;

            Vector2 available = root.rect.size;
            Vector2 authoredSize = panel.rect.size;
            if (available.x <= 0f || available.y <= 0f
                || authoredSize.x <= 0f || authoredSize.y <= 0f)
            {
                return;
            }

            // Measure in the parent's units: LandscapeCanvasAdapter already
            // scales that parent, so a fixed panel scale is too small on PC.
            float scale = Mathf.Min(
                available.x * screenWidthFraction / authoredSize.x,
                available.y * screenHeightFraction / authoredSize.y);
            if (!Mathf.Approximately(panel.localScale.x, scale)
                || !Mathf.Approximately(panel.localScale.y, scale))
            {
                panel.localScale = Vector3.one * scale;
            }
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
            SpecialGoodsProgression.Changed -= Refresh;
            UnsubscribeFromPayments();

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnDiamondsChanged -= HandleDiamondsChanged;
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(HandleClose);

            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
            SpecialGoodsProgression.Changed -= Refresh;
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
            panel = transform.Find("Panel") as RectTransform;
            CachePaletteColor();
        }

        private void CachePaletteColor()
        {
            Image background = diamondBalanceText != null
                ? diamondBalanceText.transform.parent.GetComponent<Image>()
                : null;
            if (background != null)
                neutralSurfaceColor = background.color;
        }

        public void BindInlineOffer(
            SpecialGoodsOffer offer,
            PlayerController configuredPlayer,
            SpecialGoodsOfferCard card)
        {
            if (purchasingOffer != null || card == null)
                return;

            player = configuredPlayer;
            inventory = player != null ? player.Inventory : null;
            owner = null;
            cards.Clear();
            cards.Add(card);
            SubscribeToPayments();
            Image background = card.GetComponent<Image>();
            card.Bind(offer, this,
                background != null ? background.color : neutralSurfaceColor);
            Refresh();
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

            WindowScaleAnimation.Show(gameObject, HandleClose);
            FitPanel();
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
            WindowScaleAnimation.Hide(gameObject);
        }

        internal int GetOwnedAmount(SpecialGoodsOffer offer)
        {
            return inventory != null && offer != null && offer.Item != null
                ? inventory.CountItem(offer.Item.ItemId)
                : 0;
        }

        internal bool IsOwned(SpecialGoodsOffer offer)
        {
            return SpecialGoodsProgression.IsOwned(offer);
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
                || !IsDiamondPurchaseVisible(offer))
            {
                return;
            }

            if (!EnsureCanGrant(offer))
                return;

            IslandManager manager = IslandManager.Instance;
            if (manager == null)
                return;

            // Lock before the debit: DiamondsChanged and reward events refresh UI
            // synchronously, and a one-time offer must never be charged twice.
            purchasingOffer = offer;
            try
            {
                int diamondPrice = GetDiamondPrice(offer);
                bool usePaymentFallback = UsesPaymentFallback(offer);
                if (manager.Diamonds < diamondPrice)
                {
                    UIManager.Instance?.ShowMessage(LocalizationManager.Tr(
                        "ui.toast.not_enough_diamonds", "Мало алмазов"));
                    return;
                }

                if (!SpecialGoodsProgression.TryBuyWithDiamonds(
                        offer,
                        inventory,
                        usePaymentFallback))
                {
                    return;
                }

                manager.SaveGameNow();
                CompleteItemGrant(offer);
            }
            finally
            {
                purchasingOffer = null;
                Refresh();
            }
        }

        internal void BuyWithRealMoney(SpecialGoodsOffer offer)
        {
            if (!CanBeginPurchase(offer)
                || !IsRealMoneyPurchaseVisible(offer))
            {
                return;
            }

            if (!EnsureCanGrant(offer))
                return;

            GamePushService service = subscribedService;
            purchasingOffer = offer;
            Refresh();

            // Keep delivery independent of an open card/window. Permanent
            // products are never consumed and are also restored at startup.
            Inventory purchaseInventory = inventory;
            bool started;
            if (service == null)
            {
                started = false;
            }
            else if (offer.IsOneTimePurchase)
            {
                started = service.TryPurchasePermanent(
                    offer.GamePushProductTag,
                    success => HandlePermanentPurchaseCompleted(
                        offer,
                        purchaseInventory,
                        success));
            }
            else
            {
                started = service.TryPurchaseConsumable(
                    offer.GamePushProductTag,
                    deliveryCompleted => SpecialGoodsPurchaseRecovery
                        .BeginConsumableDelivery(
                            offer,
                            purchaseInventory,
                            deliveryCompleted),
                    success => HandleConsumablePurchaseCompleted(
                        offer,
                        success));
            }

            if (!started)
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
                && CanStartDiamondPurchase
                && !IsOwned(offer);
        }

        private bool EnsureCanGrant(SpecialGoodsOffer offer)
        {
            if (SpecialGoodsProgression.CanGrant(offer, inventory))
                return true;

            if (offer != null && offer.RewardType == SpecialGoodsRewardType.Item)
                UIManager.Instance?.ShowInventoryFullMessage();
            else
                UIManager.Instance?.ShowMessage(LocalizationManager.Tr(
                    "ui.special_shop.cannot_grant", "Сейчас покупка недоступна"));

            return false;
        }

        private void HandlePermanentPurchaseCompleted(
            SpecialGoodsOffer offer,
            Inventory purchaseInventory,
            bool success)
        {
            purchasingOffer = null;

            if (!success)
            {
                if (this == null)
                    return;
                UIManager.Instance?.ShowMessage(
                    LocalizationManager.Tr(
                        "ui.toast.purchase_failed",
                        "Покупка не завершена"));
                Refresh();
                return;
            }

            if (!SpecialGoodsProgression.TryGrant(offer, purchaseInventory))
            {
                Debug.LogError(
                    $"Paid special goods could not be delivered: {offer.OfferId}.");
                if (this != null)
                    Refresh();
                return;
            }

            IslandManager.Instance?.SaveGameNow();
            if (this != null)
                CompleteItemGrant(offer);
        }

        private void HandleConsumablePurchaseCompleted(
            SpecialGoodsOffer offer,
            bool success)
        {
            purchasingOffer = null;

            if (!success)
            {
                if (this == null)
                    return;

                bool pending = SpecialGoodsPurchaseRecovery
                    .HasPendingConsumablePurchase(offer.GamePushProductTag);
                UIManager.Instance?.ShowMessage(pending
                    ? LocalizationManager.Tr(
                        "ui.toast.purchase_pending",
                        "Покупка не потеряна и будет восстановлена автоматически")
                    : LocalizationManager.Tr(
                        "ui.toast.purchase_failed",
                        "Покупка не завершена"));
                Refresh();
                return;
            }

            if (this != null)
                CompleteItemGrant(offer);
        }

        private void CompleteItemGrant(SpecialGoodsOffer offer)
        {
            AudioManager.Instance?.PlaySFX(AudioID.Cash);
            UIManager.Instance?.ShowMessage(
                offer.RewardType == SpecialGoodsRewardType.Item
                    ? LocalizationManager.TrFormat(
                        "ui.special_shop.received_format", offer.Amount, offer.DisplayName)
                    : LocalizationManager.TrFormat(
                        "ui.special_shop.purchase_received_format", offer.DisplayName));
            Refresh();
        }

        private void ShowPurchaseUnavailable(SpecialGoodsOffer offer)
        {
            string message = LocalizationManager.Tr(
                "ui.toast.purchase_unavailable", "Покупки сейчас недоступны");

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
                    "ui.special_shop.catalog_subtitle",
                    "Ресурсы, улучшения и особые инструменты");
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
                if (purchasing)
                {
                    statusText.text = LocalizationManager.Tr(
                        "ui.special_shop.payment_hint",
                        "Завершите покупку в окне оплаты");
                }
                else if (subscribedService != null
                    && subscribedService.ShouldUseDiamondPaymentFallback())
                {
                    statusText.text = string.Empty;
                }
                else
                {
                    statusText.text = LocalizationManager.Tr(
                        "ui.special_shop.choice_hint",
                        "Выберите оплату алмазами или реальными деньгами");
                }

                LocalizationManager.ApplyCurrentFont(statusText);
            }

            for (int i = 0; i < cards.Count; i++)
                cards[i]?.Refresh();

            Refreshed?.Invoke();
        }
    }
}
