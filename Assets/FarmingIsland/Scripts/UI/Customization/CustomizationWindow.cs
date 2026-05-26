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

        public void Initialize(CustomizationManager manager)
        {
            this.manager = manager;
            closeButton.onClick.AddListener(manager.CloseWindow);
            
            PopulateCategories();
            UpdateCoinText(IslandManager.Instance.Coin);
            
            IslandManager.Instance.OnCoinChanged += UpdateCoinText;
        }

        private void OnDestroy()
        {
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged -= UpdateCoinText;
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
                slot.Setup(item, manager);
            }
        }
    }
}