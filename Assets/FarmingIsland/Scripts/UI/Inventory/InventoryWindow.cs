using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class InventoryWindow : MonoBehaviour
    {
        private static readonly Color OverlayColor =
            new Color(0.04f, 0.04f, 0.06f, 0.56f);
        private static readonly Color PanelColor =
            new Color32(33, 31, 41, 254);
        private static readonly Color SlotColor =
            new Color32(51, 46, 59, 255);
        private static readonly Color BorderColor =
            new Color32(74, 69, 82, 255);
        private static readonly Color ScrollbarColor =
            new Color32(74, 69, 82, 255);
        private static readonly Color ScrollHandleColor =
            new Color32(244, 145, 28, 255);
        private static readonly Color CloseColor =
            new Color32(190, 57, 51, 255);
        private static readonly Color OutlineColor =
            new Color(0f, 0f, 0f, 0.78f);

        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text slotsText;
        [SerializeField] private Transform slotContainer;
        [SerializeField] private InventorySlotUI slotPrefab;
        [SerializeField] private InventorySlotUI[] slots;

        [Header("Style")]
        [SerializeField] private Sprite roundedSprite;

        private readonly List<InventorySlotUI> activeSlots =
            new List<InventorySlotUI>();

        private bool slotsInitialized;
        private bool useGeneratedSlots;
        private TMP_FontAsset font;
        private RectTransform contentRect;
        private List<Item> pendingItems;
        private int pendingSlotCount;
        private bool refreshDirty;

        private void Awake()
        {
            EnsureCurrentLayout();
            CacheUiReferences();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            RefreshStaticText();

            if (closeButton == null)
                return;

            closeButton.onClick.RemoveListener(Hide);
            closeButton.onClick.AddListener(Hide);
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;

            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);
        }

        private void LateUpdate()
        {
            if (refreshDirty)
                ApplyPendingRefresh();
        }

        public void Show(List<Item> items, int slotCount)
        {
            QueueRefresh(items, slotCount);
            WindowScaleAnimation.Show(gameObject);
            ApplyPendingRefresh();
        }

        public void Hide()
        {
            WindowScaleAnimation.Hide(gameObject);
        }

        public void Refresh(List<Item> items, int slotCount)
        {
            QueueRefresh(items, slotCount);
        }

        private void QueueRefresh(List<Item> items, int slotCount)
        {
            pendingItems = items;
            pendingSlotCount = Mathf.Max(0, slotCount);
            refreshDirty = true;
        }

        private void ApplyPendingRefresh()
        {
            if (!refreshDirty)
                return;

            refreshDirty = false;

            List<Item> items = pendingItems;
            int slotCount = pendingSlotCount;
            int itemCount = items != null ? items.Count : 0;
            int visibleSlotCount = Mathf.Max(slotCount, itemCount);

            EnsureSlotCount(visibleSlotCount);

            if (slotsText != null)
                slotsText.text = $"{itemCount}/{slotCount}";

            for (int i = 0; i < activeSlots.Count; i++)
            {
                InventorySlotUI slot = activeSlots[i];
                if (slot == null)
                    continue;

                bool isVisible = i < visibleSlotCount;
                slot.gameObject.SetActive(isVisible);
                if (!isVisible)
                    continue;

                if (items != null && i < itemCount)
                    slot.SetItem(items[i]);
                else
                    slot.SetEmpty();
            }

            if (contentRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
        }

        private void EnsureSlotCount(int slotCount)
        {
            InitializeSlots();

            while (activeSlots.Count < slotCount)
            {
                InventorySlotUI slot = useGeneratedSlots
                    ? CreateStyledSlot(activeSlots.Count)
                    : InstantiateLegacySlot();
                if (slot == null)
                    break;

                activeSlots.Add(slot);
            }
        }

        private InventorySlotUI InstantiateLegacySlot()
        {
            if (slotPrefab == null || slotContainer == null)
                return null;

            return Instantiate(slotPrefab, slotContainer);
        }

        private void InitializeSlots()
        {
            if (slotsInitialized)
                return;

            activeSlots.Clear();

            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == null)
                        continue;

                    activeSlots.Add(slots[i]);
                    if (slotContainer == null)
                        slotContainer = slots[i].transform.parent;
                }
            }

            slotsInitialized = true;
        }

        private void EnsureCurrentLayout()
        {
            Transform panel = transform.Find("Panel");
            bool current = panel != null
                && panel.Find("LayoutV2") != null
                && panel.Find("CapacityBadge/Value") != null
                && panel.Find("ScrollView/Viewport/Content") != null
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
            closeButton = FindComponent<Button>(panel, "CloseButton");
            slotsText = FindComponent<TMP_Text>(
                panel,
                "CapacityBadge/Value");
            contentRect = FindComponent<RectTransform>(
                panel,
                "ScrollView/Viewport/Content");
            slotContainer = contentRect;
            slotPrefab = null;
            slots = contentRect != null
                ? contentRect.GetComponentsInChildren<InventorySlotUI>(true)
                : System.Array.Empty<InventorySlotUI>();
            useGeneratedSlots = panel.Find("LayoutV2") != null;
            slotsInitialized = false;
            activeSlots.Clear();
        }

        private void BuildRuntimeUi()
        {
            RectTransform root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.localScale = Vector3.one;

            CanvasRenderer canvasRenderer = GetComponent<CanvasRenderer>();
            if (canvasRenderer == null)
                canvasRenderer = gameObject.AddComponent<CanvasRenderer>();

            Image overlay = GetComponent<Image>();
            if (overlay == null)
                overlay = gameObject.AddComponent<Image>();
            overlay.sprite = null;
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            font = ResolveFont();

            RectTransform panel = CreatePanel(
                "Panel",
                root,
                PanelColor,
                new Vector2(820f, 650f));
            panel.localScale = Vector3.one * 2f;
            AddOutline(
                panel.gameObject,
                OutlineColor,
                new Vector2(2f, -2f));

            RectTransform marker = new GameObject(
                "LayoutV2",
                typeof(RectTransform))
                .GetComponent<RectTransform>();
            marker.SetParent(panel, false);

            titleText = CreateText(
                "Title",
                panel,
                GetLocalizedTitle(),
                36f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 286f),
                new Vector2(570f, 52f));

            closeButton = CreateButton(
                "CloseButton",
                panel,
                new Vector2(370f, 286f),
                new Vector2(58f, 58f),
                CloseColor,
                "X",
                34f);

            RectTransform capacityBadge = CreatePanel(
                "CapacityBadge",
                panel,
                BorderColor,
                new Vector2(132f, 40f));
            capacityBadge.anchoredPosition = new Vector2(0f, 244f);
            slotsText = CreateText(
                "Value",
                capacityBadge,
                "0/0",
                22f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(124f, 34f));

            CreateScrollView(panel);

            slotPrefab = null;
            slots = System.Array.Empty<InventorySlotUI>();
            useGeneratedSlots = true;
            slotsInitialized = false;
            activeSlots.Clear();
        }

        private void CreateScrollView(RectTransform panel)
        {
            RectTransform scrollRoot = new GameObject(
                "ScrollView",
                typeof(RectTransform),
                typeof(ScrollRect))
                .GetComponent<RectTransform>();
            scrollRoot.SetParent(panel, false);
            SetRect(
                scrollRoot,
                new Vector2(-4f, -48f),
                new Vector2(754f, 500f));

            RectTransform viewport = CreatePanel(
                "Viewport",
                scrollRoot,
                new Color(0f, 0f, 0f, 0f),
                new Vector2(730f, 500f));
            viewport.anchoredPosition = new Vector2(-12f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.GetComponent<Image>().raycastTarget = true;

            contentRect = new GameObject(
                "Content",
                typeof(RectTransform),
                typeof(GridLayoutGroup),
                typeof(ContentSizeFitter))
                .GetComponent<RectTransform>();
            contentRect.SetParent(viewport, false);
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            GridLayoutGroup grid =
                contentRect.GetComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(4, 4, 4, 8);
            grid.cellSize = new Vector2(112f, 120f);
            grid.spacing = new Vector2(10f, 10f);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;

            ContentSizeFitter fitter =
                contentRect.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform scrollbarRect = CreatePanel(
                "Scrollbar",
                scrollRoot,
                ScrollbarColor,
                new Vector2(12f, 500f));
            scrollbarRect.anchoredPosition = new Vector2(371f, 0f);

            RectTransform slidingArea = new GameObject(
                "SlidingArea",
                typeof(RectTransform))
                .GetComponent<RectTransform>();
            slidingArea.SetParent(scrollbarRect, false);
            Stretch(slidingArea, new Vector2(2f, 2f));

            RectTransform handle = CreatePanel(
                "Handle",
                slidingArea,
                ScrollHandleColor,
                Vector2.zero);
            Stretch(handle, Vector2.zero);

            Scrollbar scrollbar =
                scrollbarRect.gameObject.AddComponent<Scrollbar>();
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scrollbar.handleRect = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.navigation = new Navigation
            {
                mode = Navigation.Mode.None
            };

            ScrollRect scrollRect =
                scrollRoot.GetComponent<ScrollRect>();
            scrollRect.content = contentRect;
            scrollRect.viewport = viewport;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;
            scrollRect.scrollSensitivity = 38f;
            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.AutoHide;

            slotContainer = contentRect;
        }

        private InventorySlotUI CreateStyledSlot(int index)
        {
            if (contentRect == null)
                return null;

            RectTransform card = CreatePanel(
                $"Slot{index + 1}",
                contentRect,
                SlotColor,
                new Vector2(112f, 120f));
            card.GetComponent<Image>().raycastTarget = false;
            AddOutline(
                card.gameObject,
                BorderColor,
                Vector2.one);

            RectTransform content = new GameObject(
                "Content",
                typeof(RectTransform))
                .GetComponent<RectTransform>();
            content.SetParent(card, false);
            Stretch(content, Vector2.zero);

            Image icon = CreateImage(
                "Icon",
                content,
                new Vector2(0f, 13f),
                new Vector2(78f, 78f));
            TMP_Text amount = CreateText(
                "Amount",
                content,
                string.Empty,
                23f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -43f),
                new Vector2(96f, 30f));

            InventorySlotUI slot =
                card.gameObject.AddComponent<InventorySlotUI>();
            slot.SetUiReferences(content.gameObject, icon, amount);
            return slot;
        }

        private void RefreshStaticText()
        {
            if (titleText != null)
                titleText.text = GetLocalizedTitle();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshStaticText();
        }

        private static string GetLocalizedTitle()
        {
            return LocalizationManager.Tr(
                    "ui.inventory.title",
                    "Inventory")
                .ToUpperInvariant();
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
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.58f, 0.58f, 0.61f, 1f);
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
                size - new Vector2(10f, 8f));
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
                TMP_FontAsset localizedFont = LocalizationManager.Instance
                    .GetCurrentTmpFont();
                if (localizedFont != null)
                    return localizedFont;
            }

            if (UIManager.Instance != null)
            {
                TMP_Text existingText = UIManager.Instance
                    .GetComponentInChildren<TMP_Text>(true);
                if (existingText != null && existingText.font != null)
                    return existingText.font;
            }

            return TMP_Settings.defaultFontAsset;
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

        private static void SetRect(
            RectTransform rect,
            Vector2 position,
            Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(
            RectTransform rect,
            Vector2 inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = inset;
            rect.offsetMax = -inset;
        }

        private static void AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
        }

        private void ClearChildren(bool immediate)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (immediate)
                {
                    DestroyImmediate(child);
                }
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

        [ContextMenu("Rebuild Inventory UI Layout")]
        public void RebuildEditorLayout()
        {
            ClearChildren(true);
            BuildRuntimeUi();
            CacheUiReferences();
        }
#endif
    }
}
