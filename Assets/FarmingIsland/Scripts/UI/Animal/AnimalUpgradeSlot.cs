using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CryingSnow.FarmingIsland
{
    public class AnimalUpgradeSlot : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text rateText;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Button rewardedUpgradeButton;

        public void Setup(AnimalConfig config, int currentLevel, int maxLevel)
        {
            if (upgradeButton != null)
                upgradeButton.onClick.RemoveAllListeners();

            if (rewardedUpgradeButton != null)
                rewardedUpgradeButton.onClick.RemoveAllListeners();

            if (config.Icon != null) iconImage.sprite = config.Icon;
            nameText.text = LocalizationManager.TrFormat("ui.animal.title_format", config.GetDisplayName(), currentLevel);

            float currentSpeed = Barn.Instance.CalculateProductionTime(config.Type);

            rateText.text = LocalizationManager.TrFormat("ui.animal.rate_format", currentSpeed);

            if (currentLevel >= maxLevel)
            {
                priceText.text = LocalizationManager.Tr("ui.label.max", "\u041c\u0410\u041a\u0421");

                if (upgradeButton != null)
                    upgradeButton.interactable = false;

                if (rewardedUpgradeButton != null)
                {
                    rewardedUpgradeButton.gameObject.SetActive(false);
                    rewardedUpgradeButton.interactable = false;
                }
            }
            else
            {
                int cost = Barn.Instance.CalculateUpgradeCost(config.Type);
                priceText.text = cost.ToAbbreviatedString();

                if (upgradeButton != null)
                {
                    upgradeButton.interactable = IslandManager.Instance.Coin >= cost;
                    upgradeButton.onClick.AddListener(() => Barn.Instance.TryUpgradeAnimal(config.Type));
                }

                if (rewardedUpgradeButton != null)
                {
                    bool canShowRewardedUpgrade = GamePushService.Instance != null
                        && GamePushService.Instance.CanShowRewardedAd();

                    rewardedUpgradeButton.gameObject.SetActive(canShowRewardedUpgrade);
                    rewardedUpgradeButton.interactable = canShowRewardedUpgrade;

                    if (canShowRewardedUpgrade)
                        rewardedUpgradeButton.onClick.AddListener(() => Barn.Instance.TryUpgradeAnimalWithRewardedAd(config.Type));
                }
            }
        }
    }
}
