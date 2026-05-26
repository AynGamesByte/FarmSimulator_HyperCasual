using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationItemSlot : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private Image iconImage;
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionText;

        private CustomizationItem item;
        private CustomizationManager manager;

        public void Setup(CustomizationItem item, CustomizationManager manager)
        {
            this.item = item;
            this.manager = manager;

            if (nameText != null) nameText.text = item.name;
            if (priceText != null) priceText.text = item.price.ToString();
            
            UpdateState();

            actionButton.onClick.AddListener(HandleAction);
        }

        private void UpdateState()
        {
            if (manager.IsOwned(item.id))
            {
                actionText.text = "Equip";
                if (priceText != null) priceText.gameObject.SetActive(false);
            }
            else
            {
                actionText.text = "Buy";
                if (priceText != null) priceText.gameObject.SetActive(true);
            }
        }

        private void HandleAction()
        {
            if (manager.IsOwned(item.id))
            {
                manager.Equip(item);
            }
            else
            {
                if (manager.TryPurchase(item))
                {
                    UpdateState();
                }
            }
        }
    }
}