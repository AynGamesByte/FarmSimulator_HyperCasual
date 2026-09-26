using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationWindow : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform categoryContainer;
        [SerializeField] private CategoryButton categoryButtonPrefab;
        [SerializeField] private Transform itemContainer;
        [SerializeField] private CustomizationItemSlot itemSlotPrefab;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI coinText;
        [SerializeField] private TextMeshProUGUI diamondText;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private Image headerIconImage;
        [SerializeField] private TextMeshProUGUI categoryTitleText;
        [SerializeField] private TextMeshProUGUI collectionText;
        [SerializeField] private ScrollRect itemScroll;
        [SerializeField] private RectTransform panel;

        [Header("Preview Rotation")]
        [SerializeField, Min(0f)] private float previewRotationSensitivity = 0.25f;
        [SerializeField, Range(0f, 0.5f)] private float previewAreaBottom = 0.08f;
        [SerializeField, Range(0.5f, 1f)] private float previewAreaTop = 0.88f;
        [SerializeField, Min(0f)] private float previewAreaPadding = 12f;

        [System.Serializable]
        private class CategoryIcon
        {
            public string category;
            public Sprite icon;
        }

        [Header("Category Icons (optional)")]
        [SerializeField] private List<CategoryIcon> categoryIcons = new List<CategoryIcon>();

        private CustomizationManager manager;
        private GamePushService subscribedPaymentService;
        private string currentCategory;
        private bool initialized;
        private bool isDraggingPreview;
        private Vector2 previousPointerPosition;
        private readonly Vector3[] panelWorldCorners = new Vector3[4];
        private readonly List<CategoryButton> categoryButtons = new List<CategoryButton>();
        private readonly List<CustomizationItemSlot> itemSlots = new List<CustomizationItemSlot>();

        private void OnEnable()
        {
            FitPanel();
            if (headerIconImage != null) headerIconImage.enabled = headerIconImage.sprite != null;
        }
        private void OnRectTransformDimensionsChange() => FitPanel();

        private void Update()
        {
            if (Input.GetMouseButtonUp(0))
                isDraggingPreview = false;

            Vector2 pointerPosition = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                isDraggingPreview = manager != null && IsInsidePreviewArea(pointerPosition);
                previousPointerPosition = pointerPosition;
            }

            if (!isDraggingPreview || !Input.GetMouseButton(0)) return;

            float deltaX = pointerPosition.x - previousPointerPosition.x;
            previousPointerPosition = pointerPosition;
            if (Mathf.Abs(deltaX) > 0.01f)
                manager.RotatePreviewCamera(deltaX * previewRotationSensitivity);
        }

        private void OnDisable()
        {
            isDraggingPreview = false;
        }

        private void FitPanel()
        {
            if (panel == null || !(transform is RectTransform root)) return;
            float scale = Mathf.Min(root.rect.width * 0.46f / 860f, root.rect.height * 0.76f / 750f);
            if (scale <= 0f) return;
            panel.localScale = Vector3.one * scale;
        }

        private bool IsInsidePreviewArea(Vector2 screenPosition)
        {
            float leftEdge = Screen.width * 0.46f;
            if (panel != null)
            {
                Canvas canvas = panel.GetComponentInParent<Canvas>();
                Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? canvas.worldCamera
                    : null;
                panel.GetWorldCorners(panelWorldCorners);
                for (int i = 0; i < panelWorldCorners.Length; i++)
                    leftEdge = Mathf.Max(leftEdge, RectTransformUtility.WorldToScreenPoint(uiCamera, panelWorldCorners[i]).x);
            }

            float bottomEdge = Screen.height * previewAreaBottom;
            float topEdge = Screen.height * Mathf.Max(previewAreaBottom, previewAreaTop);
            return screenPosition.x >= leftEdge + previewAreaPadding
                && screenPosition.x <= Screen.width - previewAreaPadding
                && screenPosition.y >= bottomEdge
                && screenPosition.y <= topEdge;
        }

        public void Initialize(CustomizationManager manager)
        {
            if (manager == null)
            {
                Debug.LogWarning("CustomizationWindow initialization failed: manager is missing.", this);
                return;
            }

            if (initialized && this.manager == manager) return;

            CustomizationManager previousManager = this.manager;
            this.manager = manager;

            if (closeButton != null)
            {
                if (previousManager != null)
                    closeButton.onClick.RemoveListener(previousManager.CloseWindow);

                closeButton.onClick.RemoveListener(manager.CloseWindow);
                closeButton.onClick.AddListener(manager.CloseWindow);
            }

            PopulateCategories();
            UpdateCoinText(IslandManager.Instance != null ? IslandManager.Instance.Coin : 0);

            if (IslandManager.Instance != null)
            {
                IslandManager.Instance.OnCoinChanged -= UpdateCoinText;
                IslandManager.Instance.OnCoinChanged += UpdateCoinText;
                IslandManager.Instance.OnDiamondsChanged -= UpdateDiamondText;
                IslandManager.Instance.OnDiamondsChanged += UpdateDiamondText;
                UpdateDiamondText(IslandManager.Instance.Diamonds);
            }

            if (previousManager != null)
                previousManager.OnChanged -= RefreshItems;

            manager.OnChanged -= RefreshItems;
            manager.OnChanged += RefreshItems;
            SubscribeToPayments();

            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            initialized = true;
        }

        public void Show()
        {
            WindowScaleAnimation.Show(gameObject, CloseFromAnotherWindow);
            FitPanel();
            SubscribeToPayments();
            PopulateItems();
            RefreshItems();
        }

        public void Hide()
        {
            WindowScaleAnimation.Hide(gameObject);
        }

        private void CloseFromAnotherWindow()
        {
            if (manager != null)
                manager.CloseWindow();
            else
                Hide();
        }

        private void OnDestroy()
        {
            if (IslandManager.Instance != null)
            {
                IslandManager.Instance.OnCoinChanged -= UpdateCoinText;
                IslandManager.Instance.OnDiamondsChanged -= UpdateDiamondText;
            }

            if (manager != null)
                manager.OnChanged -= RefreshItems;

            if (subscribedPaymentService != null)
                subscribedPaymentService.PaymentsChanged -= RefreshItems;

            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void SubscribeToPayments()
        {
            GamePushService service = GamePushService.Instance;
            if (subscribedPaymentService == service) return;

            if (subscribedPaymentService != null)
                subscribedPaymentService.PaymentsChanged -= RefreshItems;

            subscribedPaymentService = service;
            if (subscribedPaymentService != null)
                subscribedPaymentService.PaymentsChanged += RefreshItems;
        }

        private void UpdateCoinText(int amount)
        {
            if (coinText != null) coinText.text = amount.ToString();
            foreach (var slot in itemSlots) slot.UpdateState();
        }

        private void UpdateDiamondText(int amount)
        {
            if (diamondText != null) diamondText.text = amount.ToString();
            foreach (var slot in itemSlots) slot.UpdateState();
        }

        private void PopulateCategories()
        {
            if (categoryContainer == null || categoryButtonPrefab == null || manager?.Database == null) return;

            foreach (Transform child in categoryContainer)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            categoryButtons.Clear();

            var categories = manager.Database.GetCategories();
            foreach (var category in categories)
            {
                var btn = Instantiate(categoryButtonPrefab, categoryContainer);
                Sprite icon = categoryIcons.Find(entry => entry.category == category)?.icon;
                btn.Setup(category, () => SelectCategory(category), icon);
                categoryButtons.Add(btn);
            }

            if (categories.Count > 0)
                SelectCategory(categories.Contains(currentCategory) ? currentCategory : categories[0]);
        }

        public void SelectCategory(string category)
        {
            currentCategory = category;
            foreach (var button in categoryButtons) button.SetSelected(button.Category == category);
            PopulateItems();
            if (itemScroll != null)
            {
                itemScroll.StopMovement();
                itemScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void PopulateItems()
        {
            if (itemContainer == null || itemSlotPrefab == null || manager?.Database == null) return;

            foreach (Transform child in itemContainer)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            itemSlots.Clear();

            var items = manager.Database.GetItemsByCategory(currentCategory);
            foreach (var item in items)
            {
                var slot = Instantiate(itemSlotPrefab, itemContainer);
                slot.gameObject.SetActive(true);
                slot.Setup(item, manager, this);
                itemSlots.Add(slot);
            }
            Canvas.ForceUpdateCanvases();
            if (itemContainer is RectTransform itemContent)
                LayoutRebuilder.ForceRebuildLayoutImmediate(itemContent);
            UpdateCategoryHeader();
        }

        public void RefreshItems()
        {
            if (manager == null || string.IsNullOrEmpty(currentCategory)) return;

            UpdateCoinText(IslandManager.Instance != null ? IslandManager.Instance.Coin : 0);
            if (IslandManager.Instance != null) UpdateDiamondText(IslandManager.Instance.Diamonds);
            UpdateCategoryHeader();
        }

        private void UpdateCategoryHeader()
        {
            if (titleText != null)
                titleText.text = LocalizationManager.Tr("ui.customization.title", "Кастомизация").ToUpperInvariant();
            if (categoryTitleText != null)
                categoryTitleText.text = CustomizationDatabase.GetLocalizedDisplayCategory(currentCategory);
            if (collectionText == null || manager?.Database == null) return;
            var items = manager.Database.GetItemsByCategory(currentCategory);
            int owned = 0;
            foreach (var item in items) if (manager.IsOwned(item)) owned++;
            collectionText.text = $"{owned} / {items.Count}";
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            if (manager == null) return;

            PopulateCategories();
            RefreshItems();
        }
    }
}
