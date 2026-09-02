using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CryingSnow.FarmingIsland
{
    public class ItemPriceInfo : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text priceText;

        private ItemData itemData;

        private void OnEnable()
        {
            if (PerkManager.Instance != null)
                PerkManager.Instance.PerkUpgraded += HandlePerkUpgraded;

            RefreshPrice();
        }

        private void OnDisable()
        {
            if (PerkManager.Instance != null)
                PerkManager.Instance.PerkUpgraded -= HandlePerkUpgraded;
        }

        public void Initialize(ItemData itemData)
        {
            this.itemData = itemData;
            if (iconImage != null)
                iconImage.sprite = itemData != null ? itemData.Icon : null;

            RefreshPrice();
        }

        private void HandlePerkUpgraded(PerkId perkId, int level)
        {
            if (perkId == PerkId.GoodDeal)
                RefreshPrice();
        }

        private void RefreshPrice()
        {
            if (priceText == null || itemData == null) return;

            priceText.text = EconomyModifiers
                .GetMerchantSaleValue(itemData, 1)
                .ToAbbreviatedString();
        }
    }
}
