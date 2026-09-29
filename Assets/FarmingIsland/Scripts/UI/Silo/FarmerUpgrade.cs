using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class FarmerUpgrade : MonoBehaviour
    {
        [Tooltip("Text component for displaying the farmer's title (e.g., Farmer 1 (Lv. X)).")]
        [SerializeField] private TMP_Text titleText;

        [Tooltip("Image component for displaying the crop icon associated with the farmer's farm.")]
        [SerializeField] private Image cropIcon;

        [Tooltip("Text component for displaying the farmer's current capacity.")]
        [SerializeField] private TMP_Text capacityText;

        [Tooltip("Button used to either hire or upgrade the farmer.")]
        [SerializeField] private Button upgradeButton;

        [Tooltip("Button used to hire or upgrade the farmer after a rewarded ad.")]
        [SerializeField] private Button rewardedUpgradeButton;

        [Tooltip("Color used for the upgrade button when hiring a new farmer.")]
        [SerializeField] private Color hireColor;

        [Tooltip("Color used for the upgrade button when upgrading an existing farmer.")]
        [SerializeField] private Color upgradeColor;

        [Tooltip("Text component for displaying 'Upgrade' or 'Hire' on the button.")]
        [SerializeField] private TMP_Text upgradeText;

        [Tooltip("Text component for displaying the upgrade or hire price.")]
        [SerializeField] private TMP_Text priceText;

        private int farmerIndex;
        private System.Action<int> onUpgradeClicked;
        private System.Action<int> onRewardedUpgradeClicked;
        private Vector2 upgradeButtonOriginalSize;

        private void Awake()
        {
            if (upgradeButton != null)
            {
                upgradeButton.onClick.AddListener(HandleUpgradeClicked);
                upgradeButtonOriginalSize = ((RectTransform)upgradeButton.transform).sizeDelta;
            }

            if (rewardedUpgradeButton != null)
                rewardedUpgradeButton.onClick.AddListener(HandleRewardedUpgradeClicked);
        }

        private void OnDestroy()
        {
            if (upgradeButton != null)
                upgradeButton.onClick.RemoveListener(HandleUpgradeClicked);

            if (rewardedUpgradeButton != null)
                rewardedUpgradeButton.onClick.RemoveListener(HandleRewardedUpgradeClicked);
        }

        public void UpdateDisplay(int index, FarmerData farmer, System.Action<int> onFarmerUpgrade)
        {
            UpdateDisplay(index, farmer, onFarmerUpgrade, null);
        }

        public void UpdateDisplay(int index, FarmerData farmer, System.Action<int> onFarmerUpgrade, System.Action<int> onRewardedFarmerUpgrade)
        {
            farmerIndex = index;
            onUpgradeClicked = onFarmerUpgrade;
            onRewardedUpgradeClicked = onRewardedFarmerUpgrade;

            int level = farmer.Level;
            Farm farm = farmer.Farm;
            int capacity = farmer.Capacity;
            int price = farmer.UpgradePrice;

            string title = LocalizationManager.Tr("ui.farmer.no_farm", "\u0424\u0435\u0440\u043c\u0430 \u043d\u0435 \u043d\u0430\u0439\u0434\u0435\u043d\u0430");
            if (level > 0)
                title = LocalizationManager.TrFormat("ui.farmer.title_format", index + 1, level);
            else if (farm.IsReady)
                title = LocalizationManager.Tr("ui.farmer.no_farmer", "\u0424\u0435\u0440\u043c\u0435\u0440 \u043d\u0435 \u043d\u0430\u043d\u044f\u0442");

            titleText.text = title;

            cropIcon.sprite = farm.CropData.Icon;

            if (level > 0)
            {
                string upgradeHint = price > 0 ? "<color=#3FC36D>(+10)</color>" : "";
                capacityText.text = LocalizationManager.TrFormat("ui.silo.capacity_format", capacity, upgradeHint);
            }
            else
            {
                capacityText.text = "";
            }

            upgradeButton.interactable = price > 0 && IslandManager.Instance.Coin >= price && farm.IsReady;
            upgradeButton.image.color = level > 0 ? upgradeColor : hireColor;

            if (rewardedUpgradeButton != null)
            {
                GamePushService service = GamePushService.Instance;
                bool rewardedAvailable = service != null
                    && service.AreRewardedAdsAvailable();
                bool visible = price > 0
                    && farm.IsReady
                    && onRewardedFarmerUpgrade != null
                    && rewardedAvailable;
                bool canShowRewardedUpgrade = visible
                    && service.CanShowRewardedAd();

                rewardedUpgradeButton.gameObject.SetActive(visible);
                rewardedUpgradeButton.interactable = canShowRewardedUpgrade;
                UpdateUpgradeButtonLayout(visible);
            }

            upgradeText.text = level > 0
                ? LocalizationManager.Tr("ui.button.upgrade", "\u0423\u043b\u0443\u0447\u0448\u0438\u0442\u044c")
                : LocalizationManager.Tr("ui.button.hire", "\u041d\u0430\u043d\u044f\u0442\u044c");

            priceText.text = price > 0
                ? price.ToAbbreviatedString()
                : LocalizationManager.Tr("ui.label.max", "\u041c\u0410\u041a\u0421");
        }

        private void UpdateUpgradeButtonLayout(bool rewardedVisible)
        {
            if (upgradeButton == null || rewardedUpgradeButton == null) return;

            RectTransform upgradeRect = (RectTransform)upgradeButton.transform;
            RectTransform rewardedRect = (RectTransform)rewardedUpgradeButton.transform;
            float width = rewardedVisible
                ? upgradeButtonOriginalSize.x
                : Mathf.Max(upgradeButtonOriginalSize.x,
                    upgradeRect.anchoredPosition.x -
                    (rewardedRect.anchoredPosition.x - rewardedRect.rect.width));
            upgradeRect.sizeDelta = new Vector2(width, upgradeButtonOriginalSize.y);
        }

        public void Clear()
        {
            onUpgradeClicked = null;
            onRewardedUpgradeClicked = null;
        }

        private void HandleUpgradeClicked()
        {
            onUpgradeClicked?.Invoke(farmerIndex);
        }

        private void HandleRewardedUpgradeClicked()
        {
            onRewardedUpgradeClicked?.Invoke(farmerIndex);
        }
    }
}
