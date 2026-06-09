using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class BlueprintShopItemSlot : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private Image iconImage;
        [SerializeField] private Button buyButton;
        [SerializeField] private TextMeshProUGUI buyButtonText;

        [SerializeField] private string buyText = "\u041a\u0443\u043f\u0438\u0442\u044c";
        [SerializeField] private string ownedText = "\u041a\u0443\u043f\u043b\u0435\u043d\u043e";
        [SerializeField] private string notEnoughCoinsText = "\u041c\u0430\u043b\u043e \u043c\u043e\u043d\u0435\u0442";

        private BlueprintItem item;
        private BuildingManager manager;
        private BlueprintShopWindow window;

        public void Setup(BlueprintItem item, BuildingManager manager, BlueprintShopWindow window)
        {
            this.item = item;
            this.manager = manager;
            this.window = window;

            if (nameText != null)
                nameText.text = item.DisplayName;

            if (priceText != null)
                priceText.text = item.Price.ToString();

            if (iconImage != null)
            {
                iconImage.sprite = item.Icon;
                iconImage.enabled = item.Icon != null;
            }

            if (buyButton != null)
            {
                buyButton.onClick.RemoveListener(HandleBuy);
                buyButton.onClick.AddListener(HandleBuy);
            }

            UpdateState();
        }

        private void UpdateState()
        {
            bool owned = manager.IsBlueprintOwned(item);
            bool canAfford = manager.CanAfford(item);

            if (priceText != null)
                priceText.gameObject.SetActive(!owned);

            if (buyButton != null)
                buyButton.interactable = !owned && canAfford;

            if (buyButtonText == null) return;

            if (owned)
                buyButtonText.text = LocalizationManager.Tr("ui.button.owned", ownedText);
            else if (canAfford)
                buyButtonText.text = LocalizationManager.Tr("ui.button.buy", buyText);
            else
                buyButtonText.text = LocalizationManager.Tr("ui.toast.not_enough_coins", notEnoughCoinsText);
        }

        private void HandleBuy()
        {
            manager.TryPurchaseBlueprint(item);
            window.Refresh();
        }
    }
}
