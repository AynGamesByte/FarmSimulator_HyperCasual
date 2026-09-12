using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationItemSlot : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private Image iconImage;
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionText;
        [SerializeField] private Button previewButton;
        [SerializeField] private Image borderImage;
        [SerializeField] private Image actionBackground;
        [SerializeField] private GameObject priceContainer;
        [SerializeField] private UIFxSpinPulse previewEffect;

        [Header("Appearance")]
        [SerializeField] private Color normalBorderColor = new Color(0.3f, 0.28f, 0.33f);
        [SerializeField] private Color equippedBorderColor = new Color32(130, 244, 37, 255);
        [SerializeField] private Color purchaseColor = new Color(0.24f, 0.7f, 0.31f);
        [SerializeField] private Color ownedColor = new Color32(255, 194, 24, 255);
        [SerializeField] private Color equippedColor = new Color(0.18f, 0.52f, 0.22f);

        private CustomizationItem item;
        private CustomizationManager manager;

        public void Setup(CustomizationItem item, CustomizationManager manager, CustomizationWindow window)
        {
            if (item == null || manager == null || window == null)
            {
                gameObject.SetActive(false);
                return;
            }

            this.item = item;
            this.manager = manager;

            if (priceText != null) priceText.text = item.price.ToString();

            if (iconImage != null)
            {
                iconImage.sprite = item.icon;
                iconImage.enabled = item.icon != null;
            }

            if (previewEffect == null)
                previewEffect = GetComponentInChildren<UIFxSpinPulse>(true);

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

        public void UpdateState()
        {
            if (item == null || manager == null) return;
            bool owned = manager.IsOwned(item);
            bool equipped = manager.IsEquipped(item);
            bool canAfford = manager.CanAfford(item);

            if (previewEffect != null)
                previewEffect.SetRotationEnabled(manager.IsPreviewed(item));

            if (priceText != null)
                priceText.gameObject.SetActive(!owned);
            if (priceContainer != null) priceContainer.SetActive(!owned);
            if (borderImage != null) borderImage.color = equipped
                ? equippedBorderColor : normalBorderColor;
            if (actionBackground != null) actionBackground.color = equipped
                ? equippedColor : owned ? ownedColor : purchaseColor;

            if (actionButton != null)
                actionButton.interactable = !equipped && (owned || canAfford);

            if (actionText == null) return;
            actionText.gameObject.SetActive(owned);
            actionText.color = Color.white;

            if (equipped)
                actionText.text = LocalizationManager.Tr("ui.customization.equipped", "НАДЕТО");
            else if (owned)
                actionText.text = LocalizationManager.Tr("ui.customization.equip", "НАДЕТЬ");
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
        }
    }
}
