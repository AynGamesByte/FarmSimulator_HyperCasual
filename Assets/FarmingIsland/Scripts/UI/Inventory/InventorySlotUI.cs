using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class InventorySlotUI : MonoBehaviour
    {
        [SerializeField] private GameObject contentRoot;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private string amountSuffix;

        public void SetUiReferences(
            GameObject content,
            Image icon,
            TMP_Text amount)
        {
            contentRoot = content;
            iconImage = icon;
            amountText = amount;
            amountSuffix = string.Empty;
        }

        public void SetItem(Item item)
        {
            if (item == null || item.Data == null)
            {
                SetEmpty();
                return;
            }

            SetContentVisible(true);

            if (iconImage != null)
            {
                iconImage.sprite = item.Data.Icon;
                iconImage.enabled = item.Data.Icon != null;
            }

            if (amountText != null)
                amountText.text = $"{item.Amount.ToAbbreviatedString()}{amountSuffix}";
        }

        public void SetEmpty()
        {
            SetContentVisible(false);

            if (iconImage != null)
            {
                iconImage.sprite = null;
                iconImage.enabled = false;
            }

            if (amountText != null)
                amountText.text = string.Empty;
        }

        private void SetContentVisible(bool visible)
        {
            if (contentRoot != null)
                contentRoot.SetActive(visible);
        }
    }
}
