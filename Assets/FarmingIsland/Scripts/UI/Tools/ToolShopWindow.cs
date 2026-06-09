using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class ToolShopWindow : MonoBehaviour
    {
        [SerializeField] private Transform itemContainer;
        [SerializeField] private ToolShopItemSlot itemSlotPrefab;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI coinText;

        private ToolShopManager manager;
        private bool initialized;

        public void Initialize(ToolShopManager manager)
        {
            if (initialized && this.manager == manager) return;

            this.manager = manager;

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(manager.CloseWindow);
                closeButton.onClick.AddListener(manager.CloseWindow);
            }

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged += UpdateCoinText;

            manager.OnChanged += Refresh;
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            initialized = true;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            Refresh();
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
                manager.OnChanged -= Refresh;

            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        public void Refresh()
        {
            if (manager == null || manager.Database == null || itemContainer == null || itemSlotPrefab == null)
                return;

            if (IslandManager.Instance != null)
                UpdateCoinText(IslandManager.Instance.Coin);

            foreach (Transform child in itemContainer)
                Destroy(child.gameObject);

            for (int i = 0; i < manager.Database.Items.Count; i++)
            {
                ToolShopItem item = manager.Database.Items[i];
                if (item == null) continue;

                var slot = Instantiate(itemSlotPrefab, itemContainer);
                slot.Setup(item, manager, this);
            }
        }

        private void UpdateCoinText(int amount)
        {
            if (coinText != null)
                coinText.text = amount.ToString();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            Refresh();
        }
    }
}
