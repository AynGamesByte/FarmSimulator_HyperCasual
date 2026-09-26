using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// Editable offer window for the permanent AUTO_SELL GamePush product.
    /// The prefab owns the layout; this component only binds live store data.
    /// </summary>
    public sealed class AutoSellPurchaseWindow : MonoBehaviour
    {
        private const string PrefabResourcePath =
            "UI/AutoSellPurchaseWindow";

        private static readonly Color BuyColor =
            new Color32(52, 190, 80, 255);
        private static readonly Color DisabledColor =
            new Color32(86, 81, 95, 255);

        private static AutoSellPurchaseWindow instance;

        [Header("UI")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text permanentText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button purchaseButton;
        [SerializeField] private Image purchaseButtonImage;
        [SerializeField] private TMP_Text purchaseButtonText;
        [SerializeField] private Button closeButton;

        private FarmWorkerHouse targetHouse;
        private PlayerController blockedPlayer;
        private GamePushService subscribedService;
        private Color neutralSurfaceColor = DisabledColor;

        public static bool Show(FarmWorkerHouse house)
        {
            if (house == null)
                return false;

            AutoSellPurchaseWindow window = EnsureInstance();
            if (window == null)
                return false;

            window.targetHouse = house;
            window.blockedPlayer = house.CurrentWindowPlayer;
            WindowScaleAnimation.Show(window.gameObject, window.Hide);
            if (window.blockedPlayer != null)
                window.blockedPlayer.IsControllable = false;
            window.transform.SetAsLastSibling();
            window.SubscribeToPayments();
            window.Refresh();
            return true;
        }

        private static AutoSellPurchaseWindow EnsureInstance()
        {
            if (instance != null)
                return instance;

            Canvas canvas = UIManager.Instance != null
                ? UIManager.Instance.GetComponentInChildren<Canvas>(true)
                : FindFirstObjectByType<Canvas>(
                    FindObjectsInactive.Include);
            if (canvas == null)
            {
                Debug.LogWarning(
                    "Auto-sell purchase window needs a UI Canvas.");
                return null;
            }

            GameObject prefab = Resources.Load<GameObject>(
                PrefabResourcePath);
            if (prefab == null)
            {
                Debug.LogError(
                    "Missing Resources/UI/AutoSellPurchaseWindow prefab.");
                return null;
            }

            GameObject root = Instantiate(
                prefab,
                LandscapeCanvasAdapter.ResolveContentRoot(canvas),
                false);
            root.name = nameof(AutoSellPurchaseWindow);
            instance = root.GetComponent<AutoSellPurchaseWindow>();
            if (instance == null)
            {
                Destroy(root);
                Debug.LogError(
                    "Auto-sell purchase prefab has no window component.");
                return null;
            }

            root.SetActive(false);
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            Transform productIconPlate = transform.Find("Panel/ProductIconPlate");
            if (productIconPlate != null
                && productIconPlate.TryGetComponent(out Image plateImage))
            {
                neutralSurfaceColor = plateImage.color;
            }

            if (purchaseButton != null)
                purchaseButton.onClick.AddListener(Purchase);
            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += HandleLanguageChanged;
            SubscribeToPayments();
            Refresh();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
            UnsubscribeFromPayments();
        }

        private void OnDestroy()
        {
            if (purchaseButton != null)
                purchaseButton.onClick.RemoveListener(Purchase);
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);

            UnsubscribeFromPayments();
            if (instance == this)
                instance = null;
        }

        public void Configure(
            TMP_Text configuredTitle,
            TMP_Text configuredDescription,
            TMP_Text configuredPermanent,
            TMP_Text configuredStatus,
            Button configuredPurchaseButton,
            TMP_Text configuredPurchaseButtonText,
            Button configuredCloseButton)
        {
            titleText = configuredTitle;
            descriptionText = configuredDescription;
            permanentText = configuredPermanent;
            statusText = configuredStatus;
            purchaseButton = configuredPurchaseButton;
            purchaseButtonImage = configuredPurchaseButton != null
                ? configuredPurchaseButton.GetComponent<Image>()
                : null;
            purchaseButtonText = configuredPurchaseButtonText;
            closeButton = configuredCloseButton;
        }

        public void Hide()
        {
            if (GamePushService.Instance != null
                && GamePushService.Instance.IsPurchaseInProgress)
            {
                return;
            }

            targetHouse = null;
            if (blockedPlayer != null)
            {
                blockedPlayer.IsControllable = true;
                blockedPlayer = null;
            }
            WindowScaleAnimation.Hide(gameObject);
        }

        private void Purchase()
        {
            if (targetHouse == null)
            {
                Hide();
                return;
            }

            if (targetHouse.IsAutoSellUnlocked)
            {
                targetHouse.SetAutoSellEnabled(true);
                Hide();
                return;
            }

            GamePushService service = GamePushService.Instance;
            if (service != null
                && service.ShouldUseDiamondPaymentFallback())
            {
                PurchaseWithDiamonds();
                return;
            }

            if (service == null || !service.TryPurchaseAutoSell(
                    HandlePurchaseCompleted))
            {
                ShowPurchaseUnavailableMessage(service);
                Refresh();
            }
        }

        private void PurchaseWithDiamonds()
        {
            if (targetHouse == null)
                return;

            IslandManager manager = IslandManager.Instance;
            int price = GetFallbackDiamondPrice();
            if (manager == null || !manager.SpendDiamonds(price))
            {
                UIManager.Instance?.ShowMessage(LocalizationManager.Tr(
                    "ui.toast.not_enough_diamonds",
                    "Мало алмазов"));
                Refresh();
                return;
            }

            bool granted = manager.GrantAutoSellEntitlement();
            if (!granted && !manager.IsAutoSellUnlocked)
            {
                manager.AddDiamonds(price);
                Refresh();
                return;
            }

            targetHouse.SetAutoSellEnabled(true);
            UIManager.Instance?.ShowMessage(
                LocalizationManager.Tr(
                    "ui.toast.auto_sell_unlocked",
                    "Автопродажа разблокирована"));
            Hide();
        }

        private int GetFallbackDiamondPrice()
        {
            return targetHouse != null && targetHouse.Config != null
                ? targetHouse.Config.AutoSellFallbackDiamondPrice
                : 600;
        }

        private void HandlePurchaseCompleted(bool success)
        {
            if (success)
            {
                if (targetHouse != null)
                    targetHouse.SetAutoSellEnabled(true);

                UIManager.Instance?.ShowMessage(
                    LocalizationManager.Tr(
                        "ui.toast.auto_sell_unlocked",
                        "\u0410\u0432\u0442\u043e\u043f\u0440\u043e\u0434\u0430\u0436\u0430 \u0440\u0430\u0437\u0431\u043b\u043e\u043a\u0438\u0440\u043e\u0432\u0430\u043d\u0430"));
                Hide();
                return;
            }

            UIManager.Instance?.ShowMessage(
                LocalizationManager.Tr(
                    "ui.toast.purchase_failed",
                    "\u041f\u043e\u043a\u0443\u043f\u043a\u0430 \u043d\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0435\u043d\u0430"));
            Refresh();
        }

        private void ShowPurchaseUnavailableMessage(
            GamePushService service)
        {
            string key;
            string fallback;
            if (service != null
                && service.IsPaymentCatalogReady
                && !service.TryGetAutoSellProduct(out _))
            {
                key = "ui.toast.product_not_configured";
                fallback =
                    "\u0422\u043e\u0432\u0430\u0440 AUTO_SELL \u043d\u0435 \u043d\u0430\u0441\u0442\u0440\u043e\u0435\u043d";
            }
            else
            {
                key = "ui.toast.purchase_unavailable";
                fallback =
                    "\u041f\u043e\u043a\u0443\u043f\u043a\u0438 \u0441\u0435\u0439\u0447\u0430\u0441 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u044b";
            }

            UIManager.Instance?.ShowMessage(
                LocalizationManager.Tr(key, fallback));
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

        private void HandleLanguageChanged(GameLanguage _)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (!gameObject.activeInHierarchy)
                return;

            if (titleText != null)
            {
                titleText.text = LocalizationManager.Tr(
                    "ui.auto_sell_purchase.title",
                    "\u0410\u0412\u0422\u041e\u041f\u0420\u041e\u0414\u0410\u0416\u0410");
                LocalizationManager.ApplyCurrentFont(titleText);
            }

            if (descriptionText != null)
            {
                descriptionText.text = LocalizationManager.Tr(
                    "ui.auto_sell_purchase.description",
                    "\u0410\u0432\u0442\u043e\u043c\u0430\u0442\u0438\u0447\u0435\u0441\u043a\u0438 \u043f\u0440\u043e\u0434\u0430\u0451\u0442 \u0443\u0440\u043e\u0436\u0430\u0439, \u043a\u043e\u0433\u0434\u0430 \u0441\u043a\u043b\u0430\u0434 \u0434\u043e\u043c\u0438\u043a\u0430 \u0437\u0430\u043f\u043e\u043b\u043d\u0435\u043d.");
                LocalizationManager.ApplyCurrentFont(descriptionText);
            }

            if (permanentText != null)
            {
                permanentText.text = LocalizationManager.Tr(
                    "ui.auto_sell_purchase.permanent",
                    "\u0420\u0410\u0417\u0411\u041b\u041e\u041a\u0418\u0420\u0423\u0415\u0422\u0421\u042f \u041d\u0410\u0412\u0421\u0415\u0413\u0414\u0410 \u0414\u041b\u042f \u0412\u0421\u0415\u0425 \u0414\u041e\u041c\u0418\u041a\u041e\u0412");
                LocalizationManager.ApplyCurrentFont(permanentText);
            }

            GamePushService service = GamePushService.Instance;
            bool owned = targetHouse != null
                && targetHouse.IsAutoSellUnlocked;
            bool purchasing = service != null
                && service.IsPurchaseInProgress;
            bool paymentsAvailable = service != null
                && service.ArePaymentsAvailable();
            bool useDiamondFallback = service != null
                && service.ShouldUseDiamondPaymentFallback();
            int fallbackDiamondPrice = GetFallbackDiamondPrice();
            GamePushService.PaymentProductInfo product = default;
            bool hasProduct = service != null
                && service.TryGetAutoSellProduct(out product);

            if (purchaseButton != null)
            {
                purchaseButton.interactable = !owned
                    && !purchasing
                    && (useDiamondFallback
                        ? IslandManager.Instance != null
                            && IslandManager.Instance.Diamonds
                                >= fallbackDiamondPrice
                        : paymentsAvailable && hasProduct);
            }

            if (purchaseButtonImage != null)
            {
                purchaseButtonImage.color = purchaseButton != null
                    && purchaseButton.interactable
                    ? BuyColor
                    : neutralSurfaceColor;
            }

            if (closeButton != null)
                closeButton.interactable = !purchasing;

            if (purchaseButtonText != null)
            {
                if (owned)
                {
                    purchaseButtonText.text = LocalizationManager.Tr(
                        "ui.button.owned",
                        "\u041a\u0423\u041f\u041b\u0415\u041d\u041e");
                }
                else if (purchasing)
                {
                    purchaseButtonText.text = LocalizationManager.Tr(
                        "ui.auto_sell_purchase.processing",
                        "\u041e\u0411\u0420\u0410\u0411\u041e\u0422\u041a\u0410...");
                }
                else if (useDiamondFallback)
                {
                    purchaseButtonText.text = LocalizationManager.TrFormat(
                        "ui.auto_sell_purchase.buy_diamonds_format",
                        fallbackDiamondPrice);
                }
                else if (hasProduct)
                {
                    purchaseButtonText.text = LocalizationManager.TrFormat(
                        "ui.auto_sell_purchase.buy_format",
                        product.GetDisplayPrice());
                }
                else
                {
                    purchaseButtonText.text = LocalizationManager.Tr(
                        "ui.label.loading",
                        "\u0417\u0410\u0413\u0420\u0423\u0417\u041a\u0410");
                }

                LocalizationManager.ApplyCurrentFont(purchaseButtonText);
            }

            if (statusText != null)
            {
                if (owned)
                {
                    statusText.text = LocalizationManager.Tr(
                        "ui.auto_sell_purchase.owned_hint",
                        "\u0410\u0432\u0442\u043e\u043f\u0440\u043e\u0434\u0430\u0436\u0430 \u0443\u0436\u0435 \u043a\u0443\u043f\u043b\u0435\u043d\u0430.");
                }
                else if (service == null || !service.IsReady)
                {
                    statusText.text = LocalizationManager.Tr(
                        "ui.auto_sell_purchase.connecting",
                        "\u041f\u043e\u0434\u043a\u043b\u044e\u0447\u0430\u0435\u043c\u0441\u044f \u043a \u043c\u0430\u0433\u0430\u0437\u0438\u043d\u0443...");
                }
                else if (useDiamondFallback)
                {
                    statusText.text = string.Empty;
                }
                else if (service.IsPaymentCatalogReady && !hasProduct)
                {
                    statusText.text = LocalizationManager.Tr(
                        "ui.auto_sell_purchase.product_missing",
                        "\u0422\u043e\u0432\u0430\u0440 AUTO_SELL \u043d\u0435 \u043d\u0430\u0439\u0434\u0435\u043d \u0432 GamePush.");
                }
                else
                {
                    statusText.text = string.Empty;
                }

                LocalizationManager.ApplyCurrentFont(statusText);
            }
        }
    }
}
