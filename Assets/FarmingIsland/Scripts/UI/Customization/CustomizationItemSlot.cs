using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationItemSlot : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private Image iconImage;
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionText;
        [SerializeField] private Button previewButton;

        private CustomizationItem item;
        private CustomizationManager manager;
        private CustomizationWindow window;

        public void Setup(CustomizationItem item, CustomizationManager manager, CustomizationWindow window)
        {
            this.item = item;
            this.manager = manager;
            this.window = window;

            if (nameText != null) nameText.text = item.DisplayName;
            if (priceText != null) priceText.text = item.price.ToString();

            if (iconImage != null)
            {
                iconImage.sprite = item.icon;
                iconImage.enabled = item.icon != null;
            }

            SetupPreviewButton();

            if (actionButton != null)
            {
                actionButton.onClick.RemoveListener(HandleAction);
                actionButton.onClick.AddListener(HandleAction);
            }

            UpdateState();
        }

        private void SetupPreviewButton()
        {
            if (previewButton == null)
                previewButton = GetComponent<Button>();

            if (previewButton == null)
            {
                previewButton = gameObject.AddComponent<Button>();
                previewButton.transition = Selectable.Transition.None;
                previewButton.targetGraphic = GetComponent<Graphic>();
            }

            previewButton.onClick.RemoveListener(HandlePreview);
            previewButton.onClick.AddListener(HandlePreview);
        }

        private void UpdateState()
        {
            bool owned = manager.IsOwned(item);
            bool equipped = manager.IsEquipped(item);
            bool canAfford = manager.CanAfford(item);

            if (priceText != null)
                priceText.gameObject.SetActive(!owned);

            if (actionButton != null)
                actionButton.interactable = !equipped && (owned || canAfford);

            if (actionText == null) return;

            if (equipped)
                actionText.text = "Выбрано";
            else if (owned)
                actionText.text = "Выбрать";
            else if (canAfford)
                actionText.text = "Купить";
            else
                actionText.text = "Мало монет";
        }

        private void HandlePreview()
        {
            manager.Preview(item);
        }

        private void HandleAction()
        {
            if (manager.IsOwned(item))
            {
                manager.Equip(item);
            }
            else
            {
                manager.TryPurchaseAndEquip(item);
            }

            window.RefreshItems();
        }
    }
}
