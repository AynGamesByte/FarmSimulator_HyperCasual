using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class OrderBoardWindow : MonoBehaviour
    {
        private static readonly Color OverlayColor =
            new Color(0.04f, 0.04f, 0.06f, 0.62f);
        private static readonly Color PanelColor =
            new Color32(33, 31, 41, 254);
        private static readonly Color CardColor =
            new Color32(51, 46, 59, 255);
        private static readonly Color EntryColor =
            new Color32(74, 69, 82, 255);
        private static readonly Color IconCardColor =
            new Color32(40, 37, 48, 255);
        private static readonly Color ProgressBackColor =
            new Color(0.12f, 0.11f, 0.15f, 1f);
        private static readonly Color ProgressColor =
            new Color(0.29f, 0.78f, 0.22f, 1f);
        private static readonly Color SellColor =
            new Color(0.16f, 0.76f, 0.28f, 1f);
        private static readonly Color RemoveColor =
            new Color(0.34f, 0.32f, 0.39f, 1f);
        private static readonly Color CloseColor =
            new Color(0.74f, 0.22f, 0.20f, 1f);
        private static readonly Color OutlineColor =
            new Color(0f, 0f, 0f, 0.78f);

        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text emptyStateText;
        [SerializeField] private Button closeButton;
        [SerializeField] private OrderBoardSlotUI[] orderSlots;

        [Header("Style")]
        [SerializeField] private Sprite roundedSprite;

        private const float TimerRefreshInterval = 0.25f;
        private const int VisibleOrderSlots = 10;

        private OrderBoard orderBoard;
        private bool showingEmptyState;
        private float nextTimerRefreshTime;
        private int lastDisplayedSeconds = -1;
        private int lastSubtitleSeconds = -1;
        private TMP_FontAsset font;
        private RectTransform orderContent;

        private void Awake()
        {
            EnsureCurrentLayout();
            CacheUiReferences();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            RefreshStaticText();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void Update()
        {
            if (orderBoard == null
                || Time.unscaledTime < nextTimerRefreshTime)
            {
                return;
            }

            nextTimerRefreshTime =
                Time.unscaledTime + TimerRefreshInterval;
            orderBoard.RefreshIfDue();
            RefreshTimerText();
            if (showingEmptyState)
                RefreshEmptyStateText();
        }

        public void Show(
            OrderBoard orderBoard,
            List<OrderBoardOrder> orders)
        {
            WindowScaleAnimation.Show(gameObject);
            this.orderBoard = orderBoard;
            RefreshStaticText();
            RefreshTimerText();

            bool hasAnyOrder = false;
            int displayedOrderCount = 0;
            if (orderSlots != null)
            {
                for (int i = 0; i < orderSlots.Length; i++)
                {
                    if (orderSlots[i] == null)
                        continue;

                    bool hasOrder = orders != null
                        && i < orders.Count
                        && orders[i] != null;
                    orderSlots[i].gameObject.SetActive(hasOrder);
                    hasAnyOrder |= hasOrder;
                    if (hasOrder)
                        displayedOrderCount++;

                    if (hasOrder)
                    {
                        orderSlots[i].Initialize(
                            orderBoard,
                            i,
                            orders[i]);
                    }
                }
            }

            ResizeOrderContent(displayedOrderCount);

            SetEmptyStateVisible(!hasAnyOrder);

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
        }

        public void Hide()
        {
            WindowScaleAnimation.Hide(gameObject);
            orderBoard = null;
            showingEmptyState = false;
            nextTimerRefreshTime = 0f;
            lastDisplayedSeconds = -1;
            lastSubtitleSeconds = -1;
        }

        private void OnDestroy()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Close);
        }

        private void Close()
        {
            if (orderBoard != null)
                orderBoard.Close();
            else
                Hide();
        }

        private void SetEmptyStateVisible(bool visible)
        {
            showingEmptyState = visible;
            lastDisplayedSeconds = -1;

            if (emptyStateText != null)
                emptyStateText.gameObject.SetActive(visible);

            if (visible)
                RefreshEmptyStateText();
        }

        private void RefreshEmptyStateText()
        {
            if (emptyStateText == null || orderBoard == null)
                return;

            if (orderBoard.HasAvailableOrderItems)
            {
                int seconds = orderBoard.SecondsUntilRefresh;
                if (lastDisplayedSeconds == seconds)
                    return;

                lastDisplayedSeconds = seconds;
                emptyStateText.text = string.Format(
                    LocalizationManager.Tr(
                        "ui.order_board.next_orders_format",
                        "Новые заказы через {0}"),
                    FormatCountdown(seconds));
            }
            else
            {
                if (lastDisplayedSeconds == -2)
                    return;

                lastDisplayedSeconds = -2;
                emptyStateText.text = LocalizationManager.Tr(
                    "ui.order_board.no_orders",
                    "Заказы появятся после открытия первого ресурса");
            }
        }

        private void RefreshStaticText()
        {
            lastSubtitleSeconds = -1;
            if (titleText != null)
            {
                titleText.text = LocalizationManager.Tr(
                    "ui.order_board.title",
                    "ДОСКА ЗАКАЗОВ");
            }

            if (subtitleText != null)
            {
                subtitleText.text = LocalizationManager.Tr(
                    "ui.order_board.subtitle",
                    "Выполняй заказы и получай монеты");
            }
        }

        private void RefreshTimerText()
        {
            if (subtitleText == null || orderBoard == null)
                return;

            int seconds = orderBoard.SecondsUntilRefresh;
            if (lastSubtitleSeconds == seconds)
                return;

            lastSubtitleSeconds = seconds;
            subtitleText.text = string.Format(
                LocalizationManager.Tr(
                    "ui.order_board.next_orders_format",
                    "Новые заказы через {0}"),
                FormatCountdown(seconds));
        }

        private static string FormatCountdown(int totalSeconds)
        {
            int safeSeconds = Mathf.Max(0, totalSeconds);
            return $"{safeSeconds / 60:00}:{safeSeconds % 60:00}";
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshStaticText();
        }

        private void EnsureCurrentLayout()
        {
            Transform panel = transform.Find("Panel");
            bool current = panel != null
                && panel.Find("Subtitle") != null
                && panel.Find("LayoutV3") != null
                && panel.Find("OrdersViewport/Orders/Slot1/ProgressBar/Fill") != null
                && transform.childCount == 1;
            if (current)
                return;

            ClearChildren(!Application.isPlaying);
            BuildRuntimeUi();
        }

        private void CacheUiReferences()
        {
            Transform panel = transform.Find("Panel");
            if (panel == null)
                return;

            font = ResolveFont();
            titleText = FindComponent<TMP_Text>(panel, "Title");
            subtitleText = FindComponent<TMP_Text>(panel, "Subtitle");
            emptyStateText = FindComponent<TMP_Text>(
                panel,
                "EmptyState");
            closeButton = FindComponent<Button>(
                panel,
                "CloseButton");

            Transform orders = panel.Find("OrdersViewport/Orders");
            orderContent = orders as RectTransform;
            orderSlots = new OrderBoardSlotUI[VisibleOrderSlots];
            if (orders == null)
                return;

            for (int i = 0; i < orderSlots.Length; i++)
            {
                orderSlots[i] = FindComponent<OrderBoardSlotUI>(
                    orders,
                    $"Slot{i + 1}");
            }
        }

        private void BuildRuntimeUi()
        {
            RectTransform root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.localScale = Vector3.one;

            Image overlay = GetComponent<Image>();
            if (overlay == null)
                overlay = gameObject.AddComponent<Image>();
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            font = ResolveFont();

            RectTransform panel = CreatePanel(
                "Panel",
                root,
                PanelColor,
                new Vector2(750f, 660f));
            panel.localScale = Vector3.one * 2f;
            AddOutline(
                panel.gameObject,
                OutlineColor,
                new Vector2(2f, -2f));

            RectTransform layoutMarker = new GameObject(
                "LayoutV3",
                typeof(RectTransform))
                .GetComponent<RectTransform>();
            layoutMarker.SetParent(panel, false);

            CreateText(
                "Title",
                panel,
                LocalizationManager.Tr(
                    "ui.order_board.title",
                    "ДОСКА ЗАКАЗОВ"),
                36f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 292f),
                new Vector2(570f, 48f));
            CreateText(
                "Subtitle",
                panel,
                LocalizationManager.Tr(
                    "ui.order_board.subtitle",
                    "Выполняй заказы и получай монеты"),
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 252f),
                new Vector2(600f, 34f));
            CreateButton(
                "CloseButton",
                panel,
                new Vector2(334f, 292f),
                new Vector2(56f, 56f),
                CloseColor,
                "X",
                34f);

            RectTransform ordersViewport = CreatePanel(
                "OrdersViewport",
                panel,
                new Color(0f, 0f, 0f, 0.01f),
                new Vector2(710f, 520f));
            ordersViewport.anchoredPosition = new Vector2(0f, -25f);
            ordersViewport.gameObject.AddComponent<RectMask2D>();

            ScrollRect scrollRect =
                ordersViewport.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.inertia = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 48f;

            RectTransform orders = new GameObject(
                "Orders",
                typeof(RectTransform))
                .GetComponent<RectTransform>();
            orders.SetParent(ordersViewport, false);
            orders.anchorMin = new Vector2(0f, 1f);
            orders.anchorMax = Vector2.one;
            orders.pivot = new Vector2(0.5f, 1f);
            orders.anchoredPosition = Vector2.zero;

            const float slotHeight = 154f;
            const float slotSpacing = 16f;
            float contentHeight = VisibleOrderSlots * slotHeight
                + (VisibleOrderSlots - 1) * slotSpacing;
            orders.sizeDelta = new Vector2(0f, contentHeight);
            orderContent = orders;
            scrollRect.viewport = ordersViewport;
            scrollRect.content = orders;

            orderSlots = new OrderBoardSlotUI[VisibleOrderSlots];
            for (int i = 0; i < orderSlots.Length; i++)
            {
                orderSlots[i] = CreateOrderSlot(
                    orders,
                    i,
                    -slotHeight * 0.5f - i * (slotHeight + slotSpacing));
            }

            emptyStateText = CreateText(
                "EmptyState",
                panel,
                string.Empty,
                24f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -5f),
                new Vector2(600f, 100f));
            emptyStateText.gameObject.SetActive(false);
        }

        private void ResizeOrderContent(int orderCount)
        {
            if (orderContent == null)
                return;

            const float viewportHeight = 520f;
            const float slotHeight = 154f;
            const float slotSpacing = 16f;
            int visibleCount = Mathf.Clamp(orderCount, 0, VisibleOrderSlots);
            float requiredHeight = visibleCount > 0
                ? visibleCount * slotHeight + (visibleCount - 1) * slotSpacing
                : 0f;
            orderContent.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Vertical,
                Mathf.Max(viewportHeight, requiredHeight));
        }

        private OrderBoardSlotUI CreateOrderSlot(
            RectTransform parent,
            int index,
            float y)
        {
            RectTransform card = CreatePanel(
                $"Slot{index + 1}",
                parent,
                CardColor,
                new Vector2(710f, 154f));
            card.anchoredPosition = new Vector2(0f, y);
            card.anchorMin = card.anchorMax =
                new Vector2(0.5f, 1f);
            card.pivot = new Vector2(0.5f, 0.5f);
            AddOutline(
                card.gameObject,
                EntryColor,
                Vector2.one);

            RectTransform iconCard = CreatePanel(
                "IconCard",
                card,
                IconCardColor,
                new Vector2(118f, 122f));
            iconCard.anchoredPosition = new Vector2(-282f, 0f);
            Image itemIcon = CreateImage(
                "Icon",
                iconCard,
                Vector2.zero,
                new Vector2(98f, 98f));

            TMP_Text name = CreateText(
                "Name",
                card,
                string.Empty,
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(-25f, 47f),
                new Vector2(360f, 38f));
            TMP_Text status = CreateText(
                "Status",
                card,
                string.Empty,
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(-25f, 16f),
                new Vector2(360f, 28f));

            RectTransform progressBar = CreatePanel(
                "ProgressBar",
                card,
                ProgressBackColor,
                new Vector2(360f, 22f));
            progressBar.anchoredPosition =
                new Vector2(-25f, -17f);
            Image progressFill = CreateImage(
                "Fill",
                progressBar,
                Vector2.zero,
                new Vector2(356f, 18f));
            progressFill.sprite = roundedSprite;
            progressFill.preserveAspect = false;
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = 0;
            progressFill.fillAmount = 0f;
            progressFill.color = ProgressColor;

            Image rewardIcon = CreateImage(
                "RewardIcon",
                card,
                new Vector2(-185f, -55f),
                new Vector2(34f, 34f));
            rewardIcon.sprite = ResolveCoinIcon();
            TMP_Text reward = CreateText(
                "Reward",
                card,
                string.Empty,
                24f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(-113f, -55f),
                new Vector2(120f, 34f));
            reward.color = new Color(1f, 0.84f, 0.08f, 1f);

            Button sell = CreateButton(
                "SellButton",
                card,
                new Vector2(256f, 36f),
                new Vector2(168f, 58f),
                SellColor,
                LocalizationManager.Tr(
                    "ui.button.sell",
                    "ПРОДАТЬ"),
                21f);
            Button remove = CreateButton(
                "DeleteButton",
                card,
                new Vector2(256f, -38f),
                new Vector2(168f, 48f),
                RemoveColor,
                LocalizationManager.Tr(
                    "ui.button.remove",
                    "УБРАТЬ"),
                19f);

            OrderBoardSlotUI slot =
                card.gameObject.AddComponent<OrderBoardSlotUI>();
            slot.SetUiReferences(
                itemIcon,
                name,
                null,
                reward,
                status,
                progressFill,
                sell,
                remove,
                sell.GetComponentInChildren<TMP_Text>(true),
                remove.GetComponentInChildren<TMP_Text>(true));
            return slot;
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
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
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
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.None
            };

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor =
                new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor =
                new Color(0.58f, 0.58f, 0.61f, 1f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            CreateText(
                "Label",
                rect,
                label,
                fontSize,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                size - new Vector2(12f, 8f));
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
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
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
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return text;
        }

        private TMP_FontAsset ResolveFont()
        {
            if (LocalizationManager.Instance != null)
            {
                TMP_FontAsset localizedFont =
                    LocalizationManager.Instance
                        .GetCurrentTmpFont();
                if (localizedFont != null)
                    return localizedFont;
            }

            if (UIManager.Instance != null)
            {
                TMP_Text existingText = UIManager.Instance
                    .GetComponentInChildren<TMP_Text>(true);
                if (existingText != null
                    && existingText.font != null)
                {
                    return existingText.font;
                }
            }

            return TMP_Settings.defaultFontAsset;
        }

        private static Sprite ResolveCoinIcon()
        {
            ItemData coin =
                Resources.Load<ItemData>("Items/Coin");
            return coin != null ? coin.Icon : null;
        }

        private static T FindComponent<T>(
            Transform parent,
            string path)
            where T : Component
        {
            Transform child = parent != null
                ? parent.Find(path)
                : null;
            return child != null
                ? child.GetComponent<T>()
                : null;
        }

        private static void AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
            if (target == null)
                return;

            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
        }

        private void ClearChildren(bool immediate)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child =
                    transform.GetChild(i).gameObject;
                if (immediate)
                    DestroyImmediate(child);
                else
                {
                    child.name = $"Legacy_{child.name}_{i}";
                    Destroy(child);
                }
            }
        }

#if UNITY_EDITOR
        public void SetRoundedSprite(Sprite sprite)
        {
            roundedSprite = sprite;
        }

        public void RebuildEditorLayout()
        {
            ClearChildren(true);
            BuildRuntimeUi();
            CacheUiReferences();
        }
#endif
    }
}
