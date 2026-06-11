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
            if (item == null || manager == null || window == null)
            {
                gameObject.SetActive(false);
                return;
            }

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
                actionText.text = LocalizationManager.Tr("ui.button.selected", "\u0412\u044b\u0431\u0440\u0430\u043d\u043e");
            else if (owned)
                actionText.text = LocalizationManager.Tr("ui.button.select", "\u0412\u044b\u0431\u0440\u0430\u0442\u044c");
            else if (canAfford)
                actionText.text = LocalizationManager.Tr("ui.button.buy", "\u041a\u0443\u043f\u0438\u0442\u044c");
            else
                actionText.text = LocalizationManager.Tr("ui.toast.not_enough_coins", "\u041c\u0430\u043b\u043e \u043c\u043e\u043d\u0435\u0442");
        }

        private void HandlePreview()
        {
            manager.Preview(item);
        }

        private void HandleAction()
        {
            if (manager.IsOwned(item))
                manager.Equip(item);
            else
                manager.TryPurchaseAndEquip(item);

            window.RefreshItems();
        }
    }
}
