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

        public void Setup(AnimalConfig config, int currentLevel, int maxLevel)
        {
            if (config.Icon != null) iconImage.sprite = config.Icon;
            nameText.text = LocalizationManager.TrFormat("ui.animal.title_format", config.GetDisplayName(), currentLevel);

            float currentSpeed = Barn.Instance.CalculateProductionTime(config.Type);

            rateText.text = LocalizationManager.TrFormat("ui.animal.rate_format", currentSpeed);

            if (currentLevel >= maxLevel)
            {
                priceText.text = LocalizationManager.Tr("ui.label.max", "\u041c\u0410\u041a\u0421");
                upgradeButton.interactable = false;
            }
            else
            {
                int cost = Barn.Instance.CalculateUpgradeCost(config.Type);
                priceText.text = cost.ToAbbreviatedString();

                upgradeButton.interactable = IslandManager.Instance.Coin >= cost;

                upgradeButton.onClick.RemoveAllListeners();
                upgradeButton.onClick.AddListener(() => Barn.Instance.TryUpgradeAnimal(config.Type));
            }
        }
    }
}
