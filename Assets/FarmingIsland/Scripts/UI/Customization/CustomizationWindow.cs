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

        private CustomizationManager manager;
        private string currentCategory;
        private bool initialized;

        public void Initialize(CustomizationManager manager)
        {
            if (initialized && this.manager == manager) return;

            this.manager = manager;

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(manager.CloseWindow);
                closeButton.onClick.AddListener(manager.CloseWindow);
            }

            PopulateCategories();
            UpdateCoinText(IslandManager.Instance.Coin);

            IslandManager.Instance.OnCoinChanged += UpdateCoinText;
            manager.OnChanged += RefreshItems;
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            initialized = true;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            RefreshItems();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged -= UpdateCoinText;

            if (manager != null)
                manager.OnChanged -= RefreshItems;

            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void UpdateCoinText(int amount)
        {
            if (coinText != null) coinText.text = amount.ToString();
        }

        private void PopulateCategories()
        {
            foreach (Transform child in categoryContainer) Destroy(child.gameObject);

            var categories = manager.Database.GetCategories();
            foreach (var category in categories)
            {
                var btn = Instantiate(categoryButtonPrefab, categoryContainer);
                btn.Setup(category, () => SelectCategory(category));
            }

            if (categories.Count > 0) SelectCategory(categories[0]);
        }

        public void SelectCategory(string category)
        {
            currentCategory = category;
            PopulateItems();
        }

        private void PopulateItems()
        {
            foreach (Transform child in itemContainer) Destroy(child.gameObject);

            var items = manager.Database.GetItemsByCategory(currentCategory);
            foreach (var item in items)
            {
                var slot = Instantiate(itemSlotPrefab, itemContainer);
                slot.Setup(item, manager, this);
            }
        }

        public void RefreshItems()
        {
            if (manager == null || string.IsNullOrEmpty(currentCategory)) return;

            UpdateCoinText(IslandManager.Instance.Coin);
            PopulateItems();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            if (manager == null) return;

            PopulateCategories();
            RefreshItems();
        }
    }
}
