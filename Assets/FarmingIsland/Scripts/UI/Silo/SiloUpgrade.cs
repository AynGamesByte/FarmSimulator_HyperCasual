using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CryingSnow.FarmingIsland
{
    public class SiloUpgrade : MonoBehaviour
    {
        [Tooltip("Displays the title with the current silo level.")]
        [SerializeField] private TMP_Text titleText;

        [Tooltip("Displays the current and upgraded storage capacity.")]
        [SerializeField] private TMP_Text capacityText;

        [Tooltip("Button to trigger the silo upgrade.")]
        [SerializeField] private Button upgradeButton;

        [Tooltip("Button to trigger a free silo upgrade after a rewarded ad.")]
        [SerializeField] private Button rewardedUpgradeButton;

        [Tooltip("Button to close the silo upgrade window.")]
        [SerializeField] private Button closeButton;

        [Tooltip("Displays the price of the next upgrade.")]
        [SerializeField] private TMP_Text priceText;

        [Tooltip("Prefab used to display farmer upgrade options.")]
        [SerializeField] private FarmerUpgrade farmerUpgradePrefab;

        private readonly List<FarmerUpgrade> farmerUpgrades = new List<FarmerUpgrade>(); // Pool of reusable FarmerUpgrade components.
        private System.Action onSiloUpgrade;
        private System.Action onRewardedSiloUpgrade;
        private System.Action onClose;
        private Vector2 upgradeButtonOriginalSize;

        void Awake()
        {
            if (upgradeButton != null)
            {
                upgradeButton.onClick.AddListener(HandleSiloUpgradeClicked);
                upgradeButtonOriginalSize = ((RectTransform)upgradeButton.transform).sizeDelta;
            }

            if (rewardedUpgradeButton != null)
                rewardedUpgradeButton.onClick.AddListener(HandleRewardedSiloUpgradeClicked);

            if (closeButton != null)
                closeButton.onClick.AddListener(Close);

            // Initially hide the UI until it is needed.
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (upgradeButton != null)
                upgradeButton.onClick.RemoveListener(HandleSiloUpgradeClicked);

            if (rewardedUpgradeButton != null)
                rewardedUpgradeButton.onClick.RemoveListener(HandleRewardedSiloUpgradeClicked);

            if (closeButton != null)
                closeButton.onClick.RemoveListener(Close);
        }

        /// <summary>
        /// Displays the silo upgrade UI with the given information.
        /// </summary>
        /// <param name="level">Current silo level.</param>
        /// <param name="capacity">Current silo capacity.</param>
        /// <param name="upgradePrice">Cost of the next upgrade.</param>
        /// <param name="onSiloUpgrade">Action triggered when the upgrade button is pressed.</param>
        /// <param name="farmers">List of farmers associated with the silo.</param>
        /// <param name="onFarmerUpgrade">Action triggered when a farmer is upgraded.</param>
        public void Show(int level, int capacity, int upgradePrice, System.Action onSiloUpgrade,
            List<FarmerData> farmers, System.Action<int> onFarmerUpgrade)
        {
            Show(level, capacity, upgradePrice, onSiloUpgrade, farmers, onFarmerUpgrade, null, null, null);
        }

        public void Show(int level, int capacity, int upgradePrice, System.Action onSiloUpgrade,
            List<FarmerData> farmers, System.Action<int> onFarmerUpgrade, System.Action onClose)
        {
            Show(level, capacity, upgradePrice, onSiloUpgrade, farmers, onFarmerUpgrade, onClose, null, null);
        }

        public void Show(int level, int capacity, int upgradePrice, System.Action onSiloUpgrade,
            List<FarmerData> farmers, System.Action<int> onFarmerUpgrade, System.Action onClose,
            System.Action onRewardedSiloUpgrade, System.Action<int> onRewardedFarmerUpgrade)
        {
            this.onSiloUpgrade = onSiloUpgrade;
            this.onRewardedSiloUpgrade = onRewardedSiloUpgrade;
            this.onClose = onClose;

            // Set the silo title with the current level.
            titleText.text = LocalizationManager.TrFormat("ui.silo.title_format", level);

            // Display the current capacity and indicate additional capacity from the upgrade.
            string upgradeHint = upgradePrice > 0 ? "<color=#3FC36D>(+100)</color>" : "";
            capacityText.text = LocalizationManager.TrFormat("ui.silo.capacity_format", capacity, upgradeHint);

            // Enable or disable the upgrade button based on the upgrade price and player's coin amount.
            upgradeButton.interactable = upgradePrice > 0 && IslandManager.Instance.Coin >= upgradePrice;

            if (rewardedUpgradeButton != null)
            {
                GamePushService service = GamePushService.Instance;
                bool rewardedAvailable = service != null
                    && service.AreRewardedAdsAvailable();
                bool visible = upgradePrice > 0
                    && onRewardedSiloUpgrade != null
                    && rewardedAvailable;
                bool canShowRewardedUpgrade = visible
                    && service.CanShowRewardedAd();

                rewardedUpgradeButton.gameObject.SetActive(visible);
                rewardedUpgradeButton.interactable = canShowRewardedUpgrade;
                UpdateUpgradeButtonLayout(visible);
            }

            // Show the upgrade price or "MAX" if the upgrade is unavailable.
            priceText.text = upgradePrice > 0
                ? upgradePrice.ToAbbreviatedString()
                : LocalizationManager.Tr("ui.label.max", "\u041c\u0410\u041a\u0421");

            // Loop through the farmers and display their respective upgrade options.
            for (int index = 0; index < farmers.Count; index++)
            {
                var farmer = farmers[index];
                FarmerUpgrade farmerUpgrade;

                // Reuse existing FarmerUpgrade components if available, otherwise instantiate new ones.
                if (index < farmerUpgrades.Count)
                {
                    farmerUpgrade = farmerUpgrades[index];
                }
                else
                {
                    farmerUpgrade = Instantiate(farmerUpgradePrefab, transform);
                    farmerUpgrades.Add(farmerUpgrade);
                }

                // Update the farmer upgrade UI with the relevant data.
                farmerUpgrade.UpdateDisplay(index, farmer, onFarmerUpgrade, onRewardedFarmerUpgrade);
                farmerUpgrade.gameObject.SetActive(true);
            }

            HideUnusedFarmerUpgrades(farmers.Count);

            // Show the UI after setting up the data.
            WindowScaleAnimation.Show(gameObject, Close);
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

        /// <summary>
        /// Hides the silo upgrade UI and cleans up any instantiated farmer upgrade components.
        /// </summary>
        public void Hide()
        {
            onSiloUpgrade = null;
            onRewardedSiloUpgrade = null;
            onClose = null;

            HideUnusedFarmerUpgrades(0);

            // Hide the main UI.
            WindowScaleAnimation.Hide(gameObject);
        }

        private void HideUnusedFarmerUpgrades(int firstUnusedIndex)
        {
            for (int i = firstUnusedIndex; i < farmerUpgrades.Count; i++)
            {
                farmerUpgrades[i].Clear();
                farmerUpgrades[i].gameObject.SetActive(false);
            }
        }

        private void HandleSiloUpgradeClicked()
        {
            onSiloUpgrade?.Invoke();
        }

        private void HandleRewardedSiloUpgradeClicked()
        {
            onRewardedSiloUpgrade?.Invoke();
        }

        private void Close()
        {
            if (onClose != null)
            {
                onClose.Invoke();
                return;
            }

            Hide();
        }
    }
}
