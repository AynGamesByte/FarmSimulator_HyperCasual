using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class MerchantWindow : MonoBehaviour
    {
        private const int MinimumOfferSlots = 12;
        private const int AuthoredInventorySlots = 55;
        private const int AuthoredOfferSlots = 55;

        private sealed class TradeSlotView
        {
            public RectTransform Rect;
            public Button Button;
            public Image Background;
            public Image Icon;
            public Image CoinIcon;
            public TMP_Text AmountText;
            public TMP_Text PriceText;
            public Item Stack;
            public bool IsOffer;
            public Color NeutralColor;
        }

        private static readonly Color OverlayColor =
            new Color(0f, 0f, 0f, 0f);
        private static readonly Color PanelColor =
            new Color(0.13f, 0.12f, 0.16f, 0.995f);
        private static readonly Color SectionColor =
            new Color(0.20f, 0.18f, 0.23f, 1f);
        private static readonly Color OfferSlotColor =
            new Color(0.39f, 0.31f, 0.18f, 1f);
        private static readonly Color EmptySlotColor =
            new Color(0.17f, 0.16f, 0.20f, 1f);
        private static readonly Color AccentColor =
            new Color(0.92f, 0.58f, 0.17f, 1f);
        private static readonly Color SellColor =
            new Color(0.24f, 0.70f, 0.31f, 1f);
        private static readonly Color DisabledButtonColor =
            new Color(0.34f, 0.34f, 0.38f, 1f);
        private static readonly Color ClearColor =
            new Color(0.36f, 0.33f, 0.39f, 1f);

        [SerializeField] private Sprite roundedSprite;

        private readonly List<Item> selectedStacks = new List<Item>();
        private readonly List<Item> availableStacks = new List<Item>();
        private readonly List<TradeSlotView> inventorySlotViews =
            new List<TradeSlotView>();
        private readonly List<TradeSlotView> offerSlotViews =
            new List<TradeSlotView>();

        private Stall owner;
        private PlayerController player;
        private Inventory inventory;
        private TMP_FontAsset font;
        private Sprite coinSprite;

        private RectTransform inventoryContent;
        private RectTransform offerContent;
        private ScrollRect inventoryScrollRect;
        private ScrollRect offerScrollRect;
        private Coroutine scrollResetRoutine;
        private RectTransform coinBalanceTarget;
        private TMP_Text titleText;
        private TMP_Text inventoryTitleText;
        private TMP_Text offerTitleText;
        private TMP_Text inventoryCountText;
        private TMP_Text selectedText;
        private TMP_Text totalText;
        private TMP_Text inventoryEmptyText;
        private TMP_Text offerEmptyText;
        private TMP_Text coinBalanceText;
        private Image saleTotalCoinIcon;
        private Button closeButton;
        private Button selectAllButton;
        private Button clearButton;
        private Button sellButton;
        private TMP_Text selectAllButtonText;
        private TMP_Text clearButtonText;
        private TMP_Text sellButtonText;
        private Image sellButtonImage;
        private Vector2 saleTotalCenter;
        private Vector2 saleTotalAreaSize;
        private bool saleTotalLayoutCached;
        private bool slotCapacityErrorLogged;
        private bool missingTotalIconErrorLogged;
        private Color neutralSurfaceColor = DisabledButtonColor;

        private void Awake()
        {
            if (transform.Find("Panel") == null)
            {
                Debug.LogError(
                    "MerchantWindow prefab layout is missing. Rebuild the UI prefabs in Edit Mode.",
                    this);
                enabled = false;
                return;
            }

            CacheUiReferences();
            EnsureSaleTotalPresentation();
            BindUiEvents();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;

            if (PerkManager.Instance != null)
                PerkManager.Instance.PerkUpgraded += HandlePerkUpgraded;

            if (IslandManager.Instance != null)
            {
                IslandManager.Instance.OnCoinChanged += UpdateCoinBalance;
                UpdateCoinBalance(IslandManager.Instance.Coin);
            }

            RefreshLocalizedText();
            Refresh();
        }

        private void OnDisable()
        {
            StopScrollReset();
            LocalizationManager.LanguageChanged -= OnLanguageChanged;

            if (PerkManager.Instance != null)
                PerkManager.Instance.PerkUpgraded -= HandlePerkUpgraded;

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged -= UpdateCoinBalance;
        }

        private void OnDestroy()
        {
            StopScrollReset();
            LocalizationManager.LanguageChanged -= OnLanguageChanged;

            if (PerkManager.Instance != null)
                PerkManager.Instance.PerkUpgraded -= HandlePerkUpgraded;

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged -= UpdateCoinBalance;
        }

        public void Show(Stall owner, PlayerController player)
        {
            this.owner = owner;
            this.player = player;
            inventory = player != null ? player.Inventory : null;
            selectedStacks.Clear();

            WindowScaleAnimation.Show(gameObject, HandleClose);
            Refresh();
            ScheduleScrollReset();
            ShowTutorialGuide();
        }

        public void Hide()
        {
            TutorialOverlay.HideCurrent();
            selectedStacks.Clear();
            inventory = null;
            player = null;
            owner = null;
            WindowScaleAnimation.Hide(gameObject);
        }

        private void HandleClose()
        {
            if (owner != null)
                owner.CloseTradeWindow();
            else
                Hide();
        }

        private void HandleSlotClicked(TradeSlotView view)
        {
            if (view == null || view.Stack == null) return;

            Item stack = view.Stack;
            ItemData data = stack.Data;
            if (data == null) return;

            Vector3 sourcePosition = view.Rect.position;

            if (view.IsOffer)
            {
                selectedStacks.Remove(stack);
                Refresh();
                ShowTutorialGuide();
                AnimateTransfer(stack, data, sourcePosition, inventorySlotViews);
                return;
            }

            if (!CanSell(stack) || selectedStacks.Contains(stack))
                return;

            selectedStacks.Add(stack);
            Refresh();
            ShowTutorialGuide();
            AnimateTransfer(stack, data, sourcePosition, offerSlotViews);
        }

        private void HandleSelectAll()
        {
            if (inventory == null) return;

            selectedStacks.Clear();
            for (int i = 0; i < inventory.Items.Count; i++)
            {
                Item stack = inventory.Items[i];
                if (CanSell(stack))
                    selectedStacks.Add(stack);
            }

            AudioManager.Instance?.PlaySFX(AudioID.UI_Select);
            Refresh();
            ShowTutorialGuide();
        }

        private void HandleClear()
        {
            if (selectedStacks.Count == 0) return;

            selectedStacks.Clear();
            AudioManager.Instance?.PlaySFX(AudioID.UI_Select);
            Refresh();
            ShowTutorialGuide();
        }

        private void ShowTutorialGuide()
        {
            if (QuestManager.Instance == null || !QuestManager.Instance.IsSellingTomatoes)
                return;

            for (int i = 0; i < selectedStacks.Count; i++)
            {
                ItemData data = selectedStacks[i].Data;
                if (data == null || data.ItemId != "Tomato") continue;
                TutorialOverlay.Show(new[]
                {
                    sellButton != null ? sellButton.transform as RectTransform : null,
                    closeButton != null ? closeButton.transform as RectTransform : null
                });
                return;
            }

            var targets = new List<RectTransform>();
            if (selectAllButton != null && selectAllButton.interactable)
                targets.Add(selectAllButton.transform as RectTransform);
            for (int i = 0; i < inventorySlotViews.Count; i++)
            {
                TradeSlotView view = inventorySlotViews[i];
                if (view.Stack != null && view.Stack.ItemId == "Tomato" &&
                    view.Rect.gameObject.activeInHierarchy)
                    targets.Add(view.Rect);
            }
            if (closeButton != null)
                targets.Add(closeButton.transform as RectTransform);
            TutorialOverlay.Show(targets);
        }

        private void HandleSell()
        {
            PruneInvalidSelection();
            if (inventory == null
                || selectedStacks.Count == 0
                || IslandManager.Instance == null)
            {
                Refresh();
                ShowTutorialGuide();
                return;
            }

            long coinTotal = 0;
            int soldItemCount = 0;

            for (int i = 0; i < selectedStacks.Count; i++)
            {
                Item stack = selectedStacks[i];
                if (!CanSell(stack)) continue;

                soldItemCount += Mathf.Max(0, stack.Amount);
                coinTotal += EconomyModifiers.GetMerchantSaleValue(
                    stack.Data,
                    stack.Amount);
            }

            int currentCoins = IslandManager.Instance.Coin;
            int maxEarnable = Mathf.Max(0, int.MaxValue - currentCoins);
            int earnedCoins = (int)System.Math.Min(coinTotal, maxEarnable);
            if (soldItemCount <= 0 || earnedCoins <= 0)
            {
                Refresh();
                ShowTutorialGuide();
                return;
            }

            Vector3 feedbackSource = sellButton != null
                ? sellButton.transform.position
                : GetComponent<RectTransform>().position;

            for (int i = 0; i < selectedStacks.Count; i++)
            {
                Item stack = selectedStacks[i];
                if (!CanSell(stack)) continue;

                QuestEvents.ReportPlayerItemProgress(
                    QuestType.SellItem,
                    stack.Data.ItemId,
                    stack.Amount);
            }

            for (int i = selectedStacks.Count - 1; i >= 0; i--)
                inventory.RemoveStack(selectedStacks[i]);

            selectedStacks.Clear();
            IslandManager.Instance.Coin += earnedCoins;
            QuestEvents.ReportPlayerAction(QuestType.SellItem, soldItemCount);
            QuestEvents.ReportPlayerAction(QuestType.EarnCoins, earnedCoins);
            SaveManager.Instance?.SaveNow(reason: "merchant sale");

            AudioManager.Instance?.PlaySFX(AudioID.Cash);

            GameFeelManager gameFeel = UIManager.Instance != null
                ? GameFeelManager.Ensure(UIManager.Instance)
                : GameFeelManager.Instance;
            ItemData coin = ItemDatabase.GetItemDataById("Coin");
            gameFeel?.FlyItemToUiTarget(
                coin,
                earnedCoins,
                feedbackSource,
                coinBalanceTarget);

            Refresh();
            ShowTutorialGuide();
        }

        private void Refresh()
        {
            PruneInvalidSelection();
            BuildAvailableStackList();

            int inventorySlots = inventory != null
                ? Mathf.Max(inventory.MaxSlots, availableStacks.Count)
                : 0;
            EnsureSlotViewCount(
                inventorySlotViews,
                inventorySlots,
                inventoryContent,
                false);

            int offerSlots = Mathf.Max(
                MinimumOfferSlots,
                selectedStacks.Count);
            EnsureSlotViewCount(
                offerSlotViews,
                offerSlots,
                offerContent,
                true);

            for (int i = 0; i < inventorySlotViews.Count; i++)
            {
                bool visible = i < inventorySlots;
                inventorySlotViews[i].Rect.gameObject.SetActive(visible);
                if (!visible) continue;

                Item stack = i < availableStacks.Count
                    ? availableStacks[i]
                    : null;
                BindSlot(inventorySlotViews[i], stack, false);
            }

            for (int i = 0; i < offerSlotViews.Count; i++)
            {
                bool visible = i < offerSlots;
                offerSlotViews[i].Rect.gameObject.SetActive(visible);
                if (!visible) continue;

                Item stack = i < selectedStacks.Count
                    ? selectedStacks[i]
                    : null;
                BindSlot(offerSlotViews[i], stack, true);
            }

            long totalCoins = 0;
            for (int i = 0; i < selectedStacks.Count; i++)
            {
                Item stack = selectedStacks[i];
                if (!CanSell(stack)) continue;

                totalCoins += EconomyModifiers.GetMerchantSaleValue(
                    stack.Data,
                    stack.Amount);
            }

            if (inventoryCountText != null)
            {
                int maxSlots = inventory != null ? inventory.MaxSlots : 0;
                inventoryCountText.text =
                    $"{availableStacks.Count}/{maxSlots}";
            }

            if (selectedText != null)
                selectedText.gameObject.SetActive(false);

            if (totalText != null)
            {
                int displayTotal = (int)System.Math.Min(
                    totalCoins,
                    int.MaxValue);
                UpdateSaleTotalPresentation(displayTotal);
            }

            bool hasSellableItems = false;
            for (int i = 0; i < availableStacks.Count; i++)
            {
                if (!CanSell(availableStacks[i])) continue;
                hasSellableItems = true;
                break;
            }

            if (inventoryEmptyText != null)
            {
                inventoryEmptyText.text = selectedStacks.Count > 0
                    ? LocalizationManager.Tr(
                        "ui.merchant.all_selected",
                        "All stacks are selected")
                    : LocalizationManager.Tr(
                        "ui.merchant.empty_inventory",
                        "No resources to sell");
                inventoryEmptyText.gameObject.SetActive(
                    availableStacks.Count == 0);
            }

            if (offerEmptyText != null)
                offerEmptyText.gameObject.SetActive(selectedStacks.Count == 0);

            if (selectAllButton != null)
                selectAllButton.interactable = hasSellableItems;

            if (clearButton != null)
                clearButton.interactable = selectedStacks.Count > 0;

            if (sellButton != null)
                sellButton.interactable = selectedStacks.Count > 0;

            if (sellButtonImage != null)
            {
                sellButtonImage.color = selectedStacks.Count > 0
                    ? SellColor
                    : neutralSurfaceColor;
            }

            Canvas.ForceUpdateCanvases();
        }

        private void BuildAvailableStackList()
        {
            availableStacks.Clear();
            if (inventory == null) return;

            for (int i = 0; i < inventory.Items.Count; i++)
            {
                Item stack = inventory.Items[i];
                if (stack == null || selectedStacks.Contains(stack))
                    continue;

                availableStacks.Add(stack);
            }
        }

        private void PruneInvalidSelection()
        {
            if (inventory == null)
            {
                selectedStacks.Clear();
                return;
            }

            for (int i = selectedStacks.Count - 1; i >= 0; i--)
            {
                Item stack = selectedStacks[i];
                if (stack == null
                    || !inventory.Items.Contains(stack)
                    || !CanSell(stack))
                {
                    selectedStacks.RemoveAt(i);
                }
            }
        }

        private static bool CanSell(Item stack)
        {
            if (stack == null || stack.Amount <= 0 || stack.Data == null)
                return false;

            return stack.Data.CanBeSold
                && stack.Data.Price > 0
                && stack.ItemId != "Coin";
        }

        private void AnimateTransfer(
            Item stack,
            ItemData data,
            Vector3 sourcePosition,
            List<TradeSlotView> targetViews)
        {
            Canvas.ForceUpdateCanvases();

            TradeSlotView target = FindView(targetViews, stack);
            if (target != null)
            {
                GameFeelManager gameFeel = UIManager.Instance != null
                    ? GameFeelManager.Ensure(UIManager.Instance)
                    : GameFeelManager.Instance;
                gameFeel?.FlyItemToUiTarget(
                    data,
                    stack.Amount,
                    sourcePosition,
                    target.Rect);
            }

            AudioManager.Instance?.PlaySFX(AudioID.Pop);
        }

        private static TradeSlotView FindView(
            List<TradeSlotView> views,
            Item stack)
        {
            for (int i = 0; i < views.Count; i++)
            {
                TradeSlotView view = views[i];
                if (view.Rect.gameObject.activeSelf
                    && ReferenceEquals(view.Stack, stack))
                {
                    return view;
                }
            }

            return null;
        }

        private void EnsureSlotViewCount(
            List<TradeSlotView> views,
            int count,
            RectTransform parent,
            bool isOffer)
        {
            if (parent == null) return;
            if (views.Count >= count || slotCapacityErrorLogged)
                return;

            slotCapacityErrorLogged = true;
            Debug.LogError(
                $"MerchantWindow prefab contains {views.Count} {(isOffer ? "offer" : "inventory")} slots, but {count} are required. Rebuild the UI prefabs in Edit Mode.",
                this);
        }

        private TradeSlotView CreateTradeSlot(
            RectTransform parent,
            bool isOffer)
        {
            RectTransform rect = CreatePanel(
                isOffer ? "OfferSlot" : "InventorySlot",
                parent,
                EmptySlotColor,
                new Vector2(82f, 100f));

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            Image icon = CreateImage(
                "Icon",
                rect,
                new Vector2(0f, 12f),
                new Vector2(56f, 56f));

            TMP_Text amount = CreateText(
                "Amount",
                rect,
                string.Empty,
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.TopRight,
                new Vector2(18f, 35f),
                new Vector2(42f, 24f));

            Image coinIcon = CreateImage(
                "CoinIcon",
                rect,
                new Vector2(-25f, -36f),
                new Vector2(18f, 18f));
            coinIcon.sprite = coinSprite;

            TMP_Text price = CreateText(
                "Price",
                rect,
                string.Empty,
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(12f, -36f),
                new Vector2(52f, 24f));
            price.color = new Color(1f, 0.82f, 0.30f, 1f);
            ConfigureTradeSlotLabels(amount, coinIcon, price);

            var view = new TradeSlotView
            {
                Rect = rect,
                Button = button,
                Background = rect.GetComponent<Image>(),
                Icon = icon,
                CoinIcon = coinIcon,
                AmountText = amount,
                PriceText = price,
                IsOffer = isOffer,
                NeutralColor = rect.GetComponent<Image>().color
            };

            button.onClick.AddListener(() => HandleSlotClicked(view));
            return view;
        }

        private static void ConfigureTradeSlotLabels(
            TMP_Text amount,
            Image coinIcon,
            TMP_Text price)
        {
            RectTransform amountRect = amount.rectTransform;
            amountRect.anchorMin = Vector2.one;
            amountRect.anchorMax = Vector2.one;
            amountRect.pivot = Vector2.one;
            amountRect.anchoredPosition = new Vector2(-8f, -7f);
            amount.alignment = TextAlignmentOptions.TopRight;

            RectTransform coinRect = coinIcon.rectTransform;
            coinRect.anchorMin = new Vector2(0.5f, 0f);
            coinRect.anchorMax = new Vector2(0.5f, 0f);
            coinRect.pivot = new Vector2(0.5f, 0.5f);
            coinRect.anchoredPosition = new Vector2(-25f, 14f);

            RectTransform priceRect = price.rectTransform;
            priceRect.anchorMin = new Vector2(0.5f, 0f);
            priceRect.anchorMax = new Vector2(0.5f, 0f);
            priceRect.pivot = new Vector2(0.5f, 0.5f);
            priceRect.anchoredPosition = new Vector2(12f, 14f);
            price.alignment = TextAlignmentOptions.MidlineLeft;
        }

        private void BindSlot(
            TradeSlotView view,
            Item stack,
            bool isOffer)
        {
            view.Stack = stack;
            view.IsOffer = isOffer;

            if (stack == null || stack.Data == null)
            {
                view.Background.color = view.NeutralColor;
                view.Button.interactable = false;
                view.Icon.sprite = null;
                view.Icon.enabled = false;
                view.CoinIcon.enabled = false;
                view.AmountText.text = string.Empty;
                view.PriceText.text = string.Empty;
                return;
            }

            bool sellable = CanSell(stack);
            view.Background.color = isOffer
                ? OfferSlotColor
                : sellable
                    ? view.NeutralColor
                    : WithAlpha(view.NeutralColor, 0.72f);
            view.Button.interactable = isOffer || sellable;
            view.Icon.sprite = stack.Data.Icon;
            view.Icon.enabled = stack.Data.Icon != null;
            view.AmountText.text = stack.Amount.ToAbbreviatedString();
            view.CoinIcon.enabled = sellable && coinSprite != null;
            view.PriceText.text = sellable
                ? GetStackPrice(stack).ToAbbreviatedString()
                : string.Empty;
        }

        private static int GetStackPrice(Item stack)
        {
            if (!CanSell(stack)) return 0;

            return EconomyModifiers.GetMerchantSaleValue(
                stack.Data,
                stack.Amount);
        }

        private static Color WithAlpha(Color color, float alphaMultiplier)
        {
            color.a *= alphaMultiplier;
            return color;
        }

        private void BuildEditorLayout()
        {
            RectTransform root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            Image overlay = GetComponent<Image>();
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            font = ResolveFont();
            ItemData coin = ItemDatabase.GetItemDataById("Coin");
            coinSprite = coin != null ? coin.Icon : null;

            RectTransform panel = CreatePanel(
                "Panel",
                root,
                PanelColor,
                new Vector2(1240f, 650f));
            panel.localScale = Vector3.one * 1.45f;
            AddOutline(
                panel.gameObject,
                new Color(0f, 0f, 0f, 0.85f),
                new Vector2(2f, -2f));

            titleText = CreateText(
                "Title",
                panel,
                string.Empty,
                36f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 282f),
                new Vector2(420f, 54f));

            coinBalanceTarget = CreatePanel(
                "CoinBalance",
                panel,
                SectionColor,
                new Vector2(200f, 50f));
            coinBalanceTarget.anchoredPosition =
                new Vector2(458f, 282f);
            Image headerCoin = CreateImage(
                "Icon",
                coinBalanceTarget,
                new Vector2(-72f, 0f),
                new Vector2(34f, 34f));
            headerCoin.sprite = coinSprite;
            coinBalanceText = CreateText(
                "Amount",
                coinBalanceTarget,
                string.Empty,
                23f,
                FontStyles.Bold,
                TextAlignmentOptions.Right,
                new Vector2(22f, 0f),
                new Vector2(138f, 40f));

            closeButton = CreateButton(
                "CloseButton",
                panel,
                new Vector2(588f, 282f),
                new Vector2(50f, 50f),
                new Color(0.68f, 0.22f, 0.20f, 1f),
                "\u00D7",
                32f);

            inventoryTitleText = CreateText(
                "InventoryTitle",
                panel,
                string.Empty,
                23f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(-398f, 213f),
                new Vector2(350f, 38f));

            offerTitleText = CreateText(
                "OfferTitle",
                panel,
                string.Empty,
                23f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(130f, 213f),
                new Vector2(350f, 38f));

            inventoryCountText = CreateText(
                "InventoryCount",
                panel,
                string.Empty,
                20f,
                FontStyles.Bold,
                TextAlignmentOptions.Right,
                new Vector2(-112f, 213f),
                new Vector2(150f, 36f));

            inventoryContent = CreateScrollArea(
                "InventoryScroll",
                panel,
                new Vector2(-306f, 5f),
                new Vector2(580f, 445f),
                6);
            offerContent = CreateScrollArea(
                "OfferScroll",
                panel,
                new Vector2(306f, 5f),
                new Vector2(580f, 445f),
                4);

            inventoryEmptyText = CreateText(
                "InventoryEmpty",
                panel,
                string.Empty,
                18f,
                FontStyles.Italic,
                TextAlignmentOptions.Center,
                new Vector2(-306f, -3f),
                new Vector2(500f, 70f));
            inventoryEmptyText.color = new Color(1f, 1f, 1f, 0.58f);

            offerEmptyText = CreateText(
                "OfferEmpty",
                panel,
                string.Empty,
                18f,
                FontStyles.Italic,
                TextAlignmentOptions.Center,
                new Vector2(306f, -3f),
                new Vector2(470f, 70f));
            offerEmptyText.color = new Color(1f, 1f, 1f, 0.58f);

            selectAllButton = CreateButton(
                "SelectAllButton",
                panel,
                new Vector2(-462f, -278f),
                new Vector2(250f, 58f),
                AccentColor,
                string.Empty,
                20f);
            selectAllButtonText =
                selectAllButton.GetComponentInChildren<TMP_Text>(true);

            clearButton = CreateButton(
                "ClearButton",
                panel,
                new Vector2(305f, -278f),
                new Vector2(160f, 58f),
                ClearColor,
                string.Empty,
                19f);
            clearButtonText =
                clearButton.GetComponentInChildren<TMP_Text>(true);

            selectedText = CreateText(
                "Selected",
                panel,
                string.Empty,
                17f,
                FontStyles.Normal,
                TextAlignmentOptions.Left,
                new Vector2(94f, -265f),
                new Vector2(220f, 27f));
            totalText = CreateText(
                "Total",
                panel,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(94f, -291f),
                new Vector2(220f, 29f));
            totalText.color = new Color(1f, 0.82f, 0.30f, 1f);

            sellButton = CreateButton(
                "SellButton",
                panel,
                new Vector2(500f, -278f),
                new Vector2(200f, 62f),
                SellColor,
                string.Empty,
                21f);
            sellButtonImage = sellButton.GetComponent<Image>();
            sellButtonText =
                sellButton.GetComponentInChildren<TMP_Text>(true);
        }

        private RectTransform CreateScrollArea(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size,
            int columns)
        {
            RectTransform background = CreatePanel(
                objectName,
                parent,
                SectionColor,
                size);
            background.anchoredPosition = position;
            AddOutline(
                background.gameObject,
                new Color(0f, 0f, 0f, 0.34f),
                new Vector2(1f, -1f));

            GameObject viewportObject = new GameObject(
                "Viewport",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(RectMask2D));
            viewportObject.transform.SetParent(background, false);

            RectTransform viewport =
                viewportObject.GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(12f, 12f);
            viewport.offsetMax = new Vector2(-30f, -56f);
            viewportObject.GetComponent<Image>().color =
                new Color(0f, 0f, 0f, 0.001f);

            GameObject contentObject = new GameObject(
                "Content",
                typeof(RectTransform),
                typeof(GridLayoutGroup),
                typeof(ContentSizeFitter));
            contentObject.transform.SetParent(viewport, false);

            RectTransform content =
                contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            GridLayoutGroup grid =
                contentObject.GetComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(4, 4, 4, 4);
            grid.cellSize = new Vector2(82f, 100f);
            grid.spacing = new Vector2(7f, 8f);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = columns == 4
                ? TextAnchor.UpperCenter
                : TextAnchor.UpperLeft;
            grid.constraint =
                GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Mathf.Max(1, columns);

            ContentSizeFitter fitter =
                contentObject.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit =
                ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            Scrollbar scrollbar = CreateVerticalScrollbar(background);

            ScrollRect scroll = background.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.12f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 38f;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.AutoHide;
            scroll.verticalScrollbarSpacing = 4f;

            return content;
        }

        private Scrollbar CreateVerticalScrollbar(RectTransform parent)
        {
            RectTransform scrollbarRect = CreatePanel(
                "Scrollbar",
                parent,
                new Color(0.10f, 0.09f, 0.12f, 0.9f),
                Vector2.zero);
            scrollbarRect.anchorMin = new Vector2(1f, 0f);
            scrollbarRect.anchorMax = new Vector2(1f, 1f);
            scrollbarRect.pivot = new Vector2(1f, 0.5f);
            scrollbarRect.anchoredPosition = new Vector2(-8f, 0f);
            scrollbarRect.sizeDelta = new Vector2(12f, -24f);

            GameObject slidingObject = new GameObject(
                "Sliding Area",
                typeof(RectTransform));
            slidingObject.transform.SetParent(scrollbarRect, false);
            RectTransform sliding =
                slidingObject.GetComponent<RectTransform>();
            sliding.anchorMin = Vector2.zero;
            sliding.anchorMax = Vector2.one;
            sliding.offsetMin = new Vector2(2f, 2f);
            sliding.offsetMax = new Vector2(-2f, -2f);

            RectTransform handle = CreatePanel(
                "Handle",
                sliding,
                AccentColor,
                Vector2.zero);
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = Vector2.one;
            handle.offsetMin = Vector2.zero;
            handle.offsetMax = Vector2.zero;

            Scrollbar scrollbar =
                scrollbarRect.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            return scrollbar;
        }

        private void CacheUiReferences()
        {
            RectTransform panel = transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            font = ResolveFont();
            ItemData coin = ItemDatabase.GetItemDataById("Coin");
            coinSprite = coin != null ? coin.Icon : null;

            titleText = FindComponent<TMP_Text>(panel, "Title");
            inventoryTitleText =
                FindComponent<TMP_Text>(panel, "InventoryTitle");
            offerTitleText =
                FindComponent<TMP_Text>(panel, "OfferTitle");
            inventoryCountText =
                FindComponent<TMP_Text>(panel, "InventoryCount");
            selectedText =
                FindComponent<TMP_Text>(panel, "Selected");
            totalText =
                FindComponent<TMP_Text>(panel, "Total");
            inventoryEmptyText =
                FindComponent<TMP_Text>(panel, "InventoryEmpty");
            offerEmptyText =
                FindComponent<TMP_Text>(panel, "OfferEmpty");

            closeButton =
                FindComponent<Button>(panel, "CloseButton")
                ?? FindComponent<Button>(panel, "CloseButton ");
            selectAllButton =
                FindComponent<Button>(panel, "SelectAllButton");
            clearButton =
                FindComponent<Button>(panel, "ClearButton");
            sellButton =
                FindComponent<Button>(panel, "SellButton");

            selectAllButtonText = selectAllButton != null
                ? selectAllButton.GetComponentInChildren<TMP_Text>(true)
                : null;
            clearButtonText = clearButton != null
                ? clearButton.GetComponentInChildren<TMP_Text>(true)
                : null;
            sellButtonText = sellButton != null
                ? sellButton.GetComponentInChildren<TMP_Text>(true)
                : null;
            sellButtonImage = sellButton != null
                ? sellButton.GetComponent<Image>()
                : null;

            coinBalanceTarget =
                panel.Find("CoinBalance") as RectTransform;
            coinBalanceText = coinBalanceTarget != null
                ? FindComponent<TMP_Text>(coinBalanceTarget, "Amount")
                : null;

            Transform inventoryScroll = panel.Find("InventoryScroll");
            inventoryScrollRect = inventoryScroll != null
                ? inventoryScroll.GetComponent<ScrollRect>()
                : null;
            inventoryContent = inventoryScroll != null
                ? inventoryScroll.Find("Viewport/Content") as RectTransform
                : null;
            Transform offerScroll = panel.Find("OfferScroll");
            offerScrollRect = offerScroll != null
                ? offerScroll.GetComponent<ScrollRect>()
                : null;
            offerContent = offerScroll != null
                ? offerScroll.Find("Viewport/Content") as RectTransform
                : null;

            CacheTradeSlotViews(
                inventorySlotViews,
                inventoryContent,
                false);
            CacheTradeSlotViews(
                offerSlotViews,
                offerContent,
                true);

            if (inventorySlotViews.Count > 0)
                neutralSurfaceColor = inventorySlotViews[0].NeutralColor;
        }

        private void ResetScrollPositions()
        {
            if (inventoryContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(inventoryContent);
            if (offerContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(offerContent);
            Canvas.ForceUpdateCanvases();

            ResetScrollPosition(inventoryScrollRect);
            ResetScrollPosition(offerScrollRect);
        }

        private void ScheduleScrollReset()
        {
            StopScrollReset();
            ResetScrollPositions();
            if (isActiveAndEnabled)
                scrollResetRoutine = StartCoroutine(
                    ResetScrollPositionsAfterLayout());
        }

        private IEnumerator ResetScrollPositionsAfterLayout()
        {
            yield return null;
            ResetScrollPositions();
            yield return null;
            ResetScrollPositions();
            scrollResetRoutine = null;
        }

        private void StopScrollReset()
        {
            if (scrollResetRoutine == null)
                return;

            StopCoroutine(scrollResetRoutine);
            scrollResetRoutine = null;
        }

        private static void ResetScrollPosition(ScrollRect scroll)
        {
            if (scroll == null) return;

            scroll.StopMovement();
            scroll.velocity = Vector2.zero;
            scroll.verticalNormalizedPosition = 1f;
        }

        private void CacheTradeSlotViews(
            List<TradeSlotView> views,
            RectTransform parent,
            bool isOffer)
        {
            views.Clear();
            if (parent == null)
                return;

            string expectedName = isOffer ? "OfferSlot" : "InventorySlot";
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name != expectedName)
                    continue;

                Button button = child.GetComponent<Button>();
                Image background = child.GetComponent<Image>();
                if (button == null || background == null)
                    continue;

                var view = new TradeSlotView
                {
                    Rect = child as RectTransform,
                    Button = button,
                    Background = background,
                    Icon = FindComponent<Image>(child, "Icon"),
                    CoinIcon = FindComponent<Image>(child, "CoinIcon"),
                    AmountText = FindComponent<TMP_Text>(child, "Amount"),
                    PriceText = FindComponent<TMP_Text>(child, "Price"),
                    IsOffer = isOffer,
                    NeutralColor = background.color
                };
                TradeSlotView capturedView = view;
                button.onClick.AddListener(
                    () => HandleSlotClicked(capturedView));
                views.Add(view);
            }
        }

        private void BindUiEvents()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(HandleClose);
            if (selectAllButton != null)
                selectAllButton.onClick.AddListener(HandleSelectAll);
            if (clearButton != null)
                clearButton.onClick.AddListener(HandleClear);
            if (sellButton != null)
                sellButton.onClick.AddListener(HandleSell);
        }

        private void RefreshLocalizedText()
        {
            if (titleText != null)
            {
                titleText.text = LocalizationManager
                    .Tr("ui.merchant.title", "Merchant")
                    .ToUpperInvariant();
            }

            if (inventoryTitleText != null)
            {
                inventoryTitleText.text = LocalizationManager
                    .Tr("ui.merchant.inventory", "Your inventory")
                    .ToUpperInvariant();
            }

            if (offerTitleText != null)
            {
                offerTitleText.text = LocalizationManager
                    .Tr("ui.merchant.for_sale", "For sale")
                    .ToUpperInvariant();
            }

            if (selectAllButtonText != null)
            {
                selectAllButtonText.text = LocalizationManager
                    .Tr("ui.merchant.select_all", "Select all")
                    .ToUpperInvariant();
            }

            if (clearButtonText != null)
            {
                clearButtonText.text = LocalizationManager
                    .Tr("ui.merchant.clear", "Clear")
                    .ToUpperInvariant();
            }

            if (sellButtonText != null)
            {
                sellButtonText.text = LocalizationManager
                    .Tr("ui.button.sell", "Sell")
                    .ToUpperInvariant();
            }

            if (inventoryEmptyText != null)
            {
                inventoryEmptyText.text = LocalizationManager.Tr(
                    "ui.merchant.empty_inventory",
                    "No resources to sell");
            }

            if (offerEmptyText != null)
            {
                offerEmptyText.text = LocalizationManager.Tr(
                    "ui.merchant.empty_offer",
                    "Choose a stack on the left");
            }
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
                LocalizationManager.ApplyCurrentFont(texts[i]);

            RefreshLocalizedText();
            Refresh();
        }

        private void HandlePerkUpgraded(PerkId perkId, int level)
        {
            if (perkId == PerkId.GoodDeal)
                Refresh();
        }

        private void UpdateCoinBalance(int coins)
        {
            if (coinBalanceText != null)
                coinBalanceText.text = coins.ToAbbreviatedString();
        }

        private void EnsureSaleTotalPresentation()
        {
            if (totalText == null) return;

            RectTransform totalRect = totalText.rectTransform;
            RectTransform selectedRect = selectedText != null
                ? selectedText.rectTransform
                : null;

            if (!saleTotalLayoutCached)
            {
                saleTotalCenter = totalRect.anchoredPosition;
                saleTotalAreaSize = totalRect.sizeDelta;

                if (selectedRect != null)
                {
                    saleTotalCenter.y =
                        (selectedRect.anchoredPosition.y
                            + totalRect.anchoredPosition.y) * 0.5f;
                    saleTotalAreaSize.x = Mathf.Max(
                        selectedRect.sizeDelta.x,
                        totalRect.sizeDelta.x);
                    saleTotalAreaSize.y = Mathf.Max(
                        selectedRect.sizeDelta.y,
                        totalRect.sizeDelta.y);
                }

                saleTotalLayoutCached = true;
            }

            if (selectedText != null)
                selectedText.gameObject.SetActive(false);

            if (saleTotalCoinIcon == null)
            {
                RectTransform parent = totalRect.parent as RectTransform;
                if (parent == null) return;

                Transform existing = parent.Find("TotalCoinIcon");
                saleTotalCoinIcon = existing != null
                    ? existing.GetComponent<Image>()
                    : null;
#if UNITY_EDITOR
                if (saleTotalCoinIcon == null && !Application.isPlaying)
                {
                    saleTotalCoinIcon = CreateImage(
                        "TotalCoinIcon",
                        parent,
                        saleTotalCenter,
                        new Vector2(28f, 28f));
                }
#endif
                if (saleTotalCoinIcon == null)
                {
                    if (!missingTotalIconErrorLogged)
                    {
                        missingTotalIconErrorLogged = true;
                        Debug.LogError(
                            "MerchantWindow prefab is missing TotalCoinIcon. Rebuild the UI prefabs in Edit Mode.",
                            this);
                    }
                    return;
                }
            }

            saleTotalCoinIcon.sprite = coinSprite;
            saleTotalCoinIcon.enabled = coinSprite != null;
            saleTotalCoinIcon.color = Color.white;
        }

        private void UpdateSaleTotalPresentation(int totalCoins)
        {
            EnsureSaleTotalPresentation();
            if (totalText == null) return;

            string amount = totalCoins.ToAbbreviatedString();
            totalText.text = amount;
            totalText.alignment = TextAlignmentOptions.MidlineLeft;

            float iconSize = saleTotalCoinIcon != null
                ? Mathf.Clamp(saleTotalAreaSize.y, 24f, 30f)
                : 0f;
            float gap = saleTotalCoinIcon != null
                && saleTotalCoinIcon.enabled
                ? 8f
                : 0f;
            float textWidth = Mathf.Max(
                24f,
                Mathf.Ceil(totalText.GetPreferredValues(amount).x) + 4f);
            float groupWidth = iconSize + gap + textWidth;
            float left = saleTotalCenter.x - groupWidth * 0.5f;

            if (saleTotalCoinIcon != null)
            {
                RectTransform iconRect =
                    saleTotalCoinIcon.rectTransform;
                iconRect.sizeDelta = new Vector2(iconSize, iconSize);
                iconRect.anchoredPosition = new Vector2(
                    left + iconSize * 0.5f,
                    saleTotalCenter.y);
            }

            RectTransform totalRect = totalText.rectTransform;
            totalRect.sizeDelta = new Vector2(
                textWidth,
                saleTotalAreaSize.y);
            totalRect.anchoredPosition = new Vector2(
                left + iconSize + gap + textWidth * 0.5f,
                saleTotalCenter.y);
        }

        private RectTransform CreatePanel(
            string objectName,
            RectTransform parent,
            Color color,
            Vector2 size)
        {
            GameObject panelObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            panelObject.transform.SetParent(parent, false);

            RectTransform rect =
                panelObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax =
                rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            Image image = panelObject.GetComponent<Image>();
            image.color = color;
            image.sprite = roundedSprite;
            image.type = roundedSprite != null
                ? Image.Type.Sliced
                : Image.Type.Simple;
            return rect;
        }

        private Button CreateButton(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size,
            Color color,
            string label,
            float fontSize)
        {
            RectTransform rect = CreatePanel(
                objectName,
                parent,
                color,
                size);
            rect.anchoredPosition = position;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation =
                new Navigation { mode = Navigation.Mode.None };

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor =
                new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            TMP_Text text = CreateText(
                "Label",
                rect,
                label,
                fontSize,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                size - new Vector2(12f, 8f));
            text.raycastTarget = false;
            return button;
        }

        private Image CreateImage(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size)
        {
            GameObject imageObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            imageObject.transform.SetParent(parent, false);

            RectTransform rect =
                imageObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax =
                rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = imageObject.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private TMP_Text CreateText(
            string objectName,
            RectTransform parent,
            string value,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            Vector2 position,
            Vector2 size)
        {
            GameObject textObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            TextMeshProUGUI text =
                textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax =
                rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return text;
        }

        private TMP_FontAsset ResolveFont()
        {
            if (LocalizationManager.Instance != null)
            {
                TMP_FontAsset localizedFont =
                    LocalizationManager.Instance.GetCurrentTmpFont();
                if (localizedFont != null)
                    return localizedFont;
            }

            if (UIManager.Instance != null)
            {
                TMP_Text existingText =
                    UIManager.Instance.GetComponentInChildren<TMP_Text>(true);
                if (existingText != null && existingText.font != null)
                    return existingText.font;
            }

            return TMP_Settings.defaultFontAsset;
        }

        private static void AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
        }

        private static T FindComponent<T>(
            Transform parent,
            string childPath)
            where T : Component
        {
            if (parent == null) return null;

            Transform child = parent.Find(childPath);
            return child != null ? child.GetComponent<T>() : null;
        }

#if UNITY_EDITOR
        public void SetRoundedSprite(Sprite sprite)
        {
            roundedSprite = sprite;
        }

        public void RebuildEditorLayout()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            inventorySlotViews.Clear();
            offerSlotViews.Clear();
            BuildEditorLayout();
            CacheUiReferences();
            EnsureSaleTotalPresentation();

            for (int i = 0; i < AuthoredInventorySlots; i++)
            {
                TradeSlotView view = CreateTradeSlot(
                    inventoryContent,
                    false);
                view.Rect.gameObject.SetActive(false);
            }

            for (int i = 0; i < AuthoredOfferSlots; i++)
            {
                TradeSlotView view = CreateTradeSlot(
                    offerContent,
                    true);
                view.Rect.gameObject.SetActive(false);
            }

            CacheUiReferences();
        }
#endif
    }
}
