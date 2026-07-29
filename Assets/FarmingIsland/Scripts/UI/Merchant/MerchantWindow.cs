using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class MerchantWindow : MonoBehaviour
    {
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
        }

        private static readonly Color OverlayColor =
            new Color(0.04f, 0.04f, 0.06f, 0.80f);
        private static readonly Color PanelColor =
            new Color(0.13f, 0.12f, 0.16f, 0.995f);
        private static readonly Color SectionColor =
            new Color(0.20f, 0.18f, 0.23f, 1f);
        private static readonly Color SlotColor =
            new Color(0.29f, 0.27f, 0.32f, 1f);
        private static readonly Color OfferSlotColor =
            new Color(0.39f, 0.31f, 0.18f, 1f);
        private static readonly Color EmptySlotColor =
            new Color(0.17f, 0.16f, 0.20f, 1f);
        private static readonly Color DisabledSlotColor =
            new Color(0.22f, 0.21f, 0.24f, 0.72f);
        private static readonly Color AccentColor =
            new Color(0.92f, 0.58f, 0.17f, 1f);
        private static readonly Color SellColor =
            new Color(0.24f, 0.70f, 0.31f, 1f);
        private static readonly Color DisabledButtonColor =
            new Color(0.34f, 0.34f, 0.38f, 1f);
        private static readonly Color ClearColor =
            new Color(0.36f, 0.33f, 0.39f, 1f);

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
        private Button closeButton;
        private Button selectAllButton;
        private Button clearButton;
        private Button sellButton;
        private TMP_Text selectAllButtonText;
        private TMP_Text clearButtonText;
        private TMP_Text sellButtonText;
        private Image sellButtonImage;

        public static MerchantWindow CreateRuntime()
        {
            Canvas canvas = null;
            if (UIManager.Instance != null)
                canvas = UIManager.Instance.GetComponentInChildren<Canvas>(true);

            if (canvas == null)
                canvas = FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);

            if (canvas == null)
            {
                Debug.LogWarning("Merchant window needs a Canvas.");
                return null;
            }

            GameObject root = new GameObject(
                "MerchantWindow",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            root.transform.SetParent(canvas.transform, false);

            MerchantWindow window = root.AddComponent<MerchantWindow>();
            root.SetActive(false);
            return window;
        }

        private void Awake()
        {
            if (transform.Find("Panel") == null)
                BuildRuntimeUi();

            CacheUiReferences();
            BindUiEvents();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;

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
            LocalizationManager.LanguageChanged -= OnLanguageChanged;

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged -= UpdateCoinBalance;
        }

        private void OnDestroy()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged -= UpdateCoinBalance;
        }

        public void Show(Stall owner, PlayerController player)
        {
            this.owner = owner;
            this.player = player;
            inventory = player != null ? player.Inventory : null;
            selectedStacks.Clear();

            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            selectedStacks.Clear();
            inventory = null;
            player = null;
            owner = null;
            gameObject.SetActive(false);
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
                AnimateTransfer(stack, data, sourcePosition, inventorySlotViews);
                return;
            }

            if (!CanSell(stack) || selectedStacks.Contains(stack))
                return;

            selectedStacks.Add(stack);
            Refresh();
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
        }

        private void HandleClear()
        {
            if (selectedStacks.Count == 0) return;

            selectedStacks.Clear();
            AudioManager.Instance?.PlaySFX(AudioID.UI_Select);
            Refresh();
        }

        private void HandleSell()
        {
            PruneInvalidSelection();
            if (inventory == null
                || selectedStacks.Count == 0
                || IslandManager.Instance == null)
            {
                Refresh();
                return;
            }

            long coinTotal = 0;
            int soldItemCount = 0;

            for (int i = 0; i < selectedStacks.Count; i++)
            {
                Item stack = selectedStacks[i];
                if (!CanSell(stack)) continue;

                soldItemCount += Mathf.Max(0, stack.Amount);
                coinTotal += (long)stack.Amount * stack.Data.Price;
            }

            int currentCoins = IslandManager.Instance.Coin;
            int maxEarnable = Mathf.Max(0, int.MaxValue - currentCoins);
            int earnedCoins = (int)System.Math.Min(coinTotal, maxEarnable);
            if (soldItemCount <= 0 || earnedCoins <= 0)
            {
                Refresh();
                return;
            }

            Vector3 feedbackSource = sellButton != null
                ? sellButton.transform.position
                : GetComponent<RectTransform>().position;

            for (int i = selectedStacks.Count - 1; i >= 0; i--)
                inventory.RemoveStack(selectedStacks[i]);

            selectedStacks.Clear();
            IslandManager.Instance.Coin += earnedCoins;
            QuestEvents.Report(QuestType.SellItem, soldItemCount);
            QuestEvents.Report(QuestType.EarnCoins, earnedCoins);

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
            EnsureSlotViewCount(
                offerSlotViews,
                selectedStacks.Count,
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
                bool visible = i < selectedStacks.Count;
                offerSlotViews[i].Rect.gameObject.SetActive(visible);
                if (!visible) continue;

                BindSlot(offerSlotViews[i], selectedStacks[i], true);
            }

            int selectedItems = 0;
            long totalCoins = 0;
            for (int i = 0; i < selectedStacks.Count; i++)
            {
                Item stack = selectedStacks[i];
                if (!CanSell(stack)) continue;

                selectedItems += Mathf.Max(0, stack.Amount);
                totalCoins += (long)stack.Amount * stack.Data.Price;
            }

            if (inventoryCountText != null)
            {
                int maxSlots = inventory != null ? inventory.MaxSlots : 0;
                inventoryCountText.text =
                    $"{availableStacks.Count}/{maxSlots}";
            }

            if (selectedText != null)
            {
                selectedText.text = LocalizationManager.TrFormat(
                    "ui.merchant.selected_format",
                    selectedItems.ToAbbreviatedString());
            }

            if (totalText != null)
            {
                int displayTotal = (int)System.Math.Min(
                    totalCoins,
                    int.MaxValue);
                totalText.text = LocalizationManager.TrFormat(
                    "ui.merchant.total_format",
                    displayTotal.ToAbbreviatedString());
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
                    : DisabledButtonColor;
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

            return stack.Data.Price > 0 && stack.ItemId != "Coin";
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

            while (views.Count < count)
                views.Add(CreateTradeSlot(parent, isOffer));
        }

        private TradeSlotView CreateTradeSlot(
            RectTransform parent,
            bool isOffer)
        {
            RectTransform rect = CreatePanel(
                isOffer ? "OfferSlot" : "InventorySlot",
                parent,
                EmptySlotColor,
                new Vector2(92f, 106f));

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            Image icon = CreateImage(
                "Icon",
                rect,
                new Vector2(0f, 13f),
                new Vector2(62f, 62f));

            TMP_Text amount = CreateText(
                "Amount",
                rect,
                string.Empty,
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.TopRight,
                new Vector2(20f, 37f),
                new Vector2(46f, 24f));

            Image coinIcon = CreateImage(
                "CoinIcon",
                rect,
                new Vector2(-28f, -38f),
                new Vector2(20f, 20f));
            coinIcon.sprite = coinSprite;

            TMP_Text price = CreateText(
                "Price",
                rect,
                string.Empty,
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(14f, -38f),
                new Vector2(58f, 24f));
            price.color = new Color(1f, 0.82f, 0.30f, 1f);

            var view = new TradeSlotView
            {
                Rect = rect,
                Button = button,
                Background = rect.GetComponent<Image>(),
                Icon = icon,
                CoinIcon = coinIcon,
                AmountText = amount,
                PriceText = price,
                IsOffer = isOffer
            };

            button.onClick.AddListener(() => HandleSlotClicked(view));
            return view;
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
                view.Background.color = EmptySlotColor;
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
                    ? SlotColor
                    : DisabledSlotColor;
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

            long value = (long)stack.Amount * stack.Data.Price;
            return (int)System.Math.Min(value, int.MaxValue);
        }

        private void BuildRuntimeUi()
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
                new Vector2(1320f, 720f));
            panel.localScale = Vector3.one * 1.45f;

            titleText = CreateText(
                "Title",
                panel,
                string.Empty,
                40f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 315f),
                new Vector2(440f, 58f));

            coinBalanceTarget = CreatePanel(
                "CoinBalance",
                panel,
                SectionColor,
                new Vector2(220f, 54f));
            coinBalanceTarget.anchoredPosition = new Vector2(485f, 315f);
            Image headerCoin = CreateImage(
                "Icon",
                coinBalanceTarget,
                new Vector2(-78f, 0f),
                new Vector2(38f, 38f));
            headerCoin.sprite = coinSprite;
            coinBalanceText = CreateText(
                "Amount",
                coinBalanceTarget,
                string.Empty,
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.Right,
                new Vector2(24f, 0f),
                new Vector2(150f, 42f));

            closeButton = CreateButton(
                "CloseButton",
                panel,
                new Vector2(620f, 315f),
                new Vector2(58f, 58f),
                new Color(0.68f, 0.22f, 0.20f, 1f),
                "X",
                36f);

            inventoryTitleText = CreateText(
                "InventoryTitle",
                panel,
                string.Empty,
                26f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(-355f, 260f),
                new Vector2(510f, 42f));

            offerTitleText = CreateText(
                "OfferTitle",
                panel,
                string.Empty,
                26f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(360f, 260f),
                new Vector2(520f, 42f));

            inventoryContent = CreateScrollArea(
                "InventoryScroll",
                panel,
                new Vector2(-350f, 10f),
                new Vector2(630f, 470f),
                6);
            offerContent = CreateScrollArea(
                "OfferScroll",
                panel,
                new Vector2(350f, 10f),
                new Vector2(560f, 470f),
                4);

            RectTransform divider = CreatePanel(
                "Divider",
                panel,
                new Color(0.37f, 0.34f, 0.41f, 0.9f),
                new Vector2(4f, 540f));
            divider.anchoredPosition = new Vector2(0f, 6f);

            inventoryEmptyText = CreateText(
                "InventoryEmpty",
                panel,
                string.Empty,
                20f,
                FontStyles.Italic,
                TextAlignmentOptions.Center,
                new Vector2(-350f, 10f),
                new Vector2(500f, 80f));
            inventoryEmptyText.color = new Color(1f, 1f, 1f, 0.58f);

            offerEmptyText = CreateText(
                "OfferEmpty",
                panel,
                string.Empty,
                20f,
                FontStyles.Italic,
                TextAlignmentOptions.Center,
                new Vector2(350f, 10f),
                new Vector2(470f, 80f));
            offerEmptyText.color = new Color(1f, 1f, 1f, 0.58f);

            selectAllButton = CreateButton(
                "SelectAllButton",
                panel,
                new Vector2(-470f, -305f),
                new Vector2(260f, 62f),
                AccentColor,
                string.Empty,
                22f);
            selectAllButtonText =
                selectAllButton.GetComponentInChildren<TMP_Text>(true);

            inventoryCountText = CreateText(
                "InventoryCount",
                panel,
                string.Empty,
                22f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(-210f, -305f),
                new Vector2(170f, 50f));

            clearButton = CreateButton(
                "ClearButton",
                panel,
                new Vector2(105f, -305f),
                new Vector2(170f, 62f),
                ClearColor,
                string.Empty,
                21f);
            clearButtonText =
                clearButton.GetComponentInChildren<TMP_Text>(true);

            selectedText = CreateText(
                "Selected",
                panel,
                string.Empty,
                20f,
                FontStyles.Normal,
                TextAlignmentOptions.Left,
                new Vector2(300f, -289f),
                new Vector2(230f, 30f));
            totalText = CreateText(
                "Total",
                panel,
                string.Empty,
                21f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(300f, -322f),
                new Vector2(230f, 34f));
            totalText.color = new Color(1f, 0.82f, 0.30f, 1f);

            sellButton = CreateButton(
                "SellButton",
                panel,
                new Vector2(535f, -305f),
                new Vector2(220f, 70f),
                SellColor,
                string.Empty,
                24f);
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
            viewport.offsetMax = new Vector2(-30f, -12f);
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
            grid.cellSize = new Vector2(92f, 106f);
            grid.spacing = new Vector2(8f, 10f);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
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
                FindComponent<Button>(panel, "CloseButton");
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
            inventoryContent = inventoryScroll != null
                ? inventoryScroll.Find("Viewport/Content") as RectTransform
                : null;
            Transform offerScroll = panel.Find("OfferScroll");
            offerContent = offerScroll != null
                ? offerScroll.Find("Viewport/Content") as RectTransform
                : null;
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

        private void UpdateCoinBalance(int coins)
        {
            if (coinBalanceText != null)
                coinBalanceText.text = coins.ToAbbreviatedString();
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

        private static T FindComponent<T>(
            Transform parent,
            string childPath)
            where T : Component
        {
            if (parent == null) return null;

            Transform child = parent.Find(childPath);
            return child != null ? child.GetComponent<T>() : null;
        }
    }
}
