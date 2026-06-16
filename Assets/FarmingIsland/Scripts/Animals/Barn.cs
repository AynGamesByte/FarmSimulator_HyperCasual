using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    public class Barn : MonoBehaviour, IProp
    {
        private const string AnimalUpgradeRewardTag = "ANIMAL_UPGRADE";

        public static Barn Instance { get; private set; }

        [Header("Database")]
        [SerializeField, Tooltip("List of animal config used to calculate production time and upgrades.")]
        private List<AnimalConfig> animalConfigs;

        public Location Location => Location.Barn;

        private bool isPlayerInside;
        private bool isUpgradeOpen;
        private bool isClosedManually;
        private bool rewardedUpgradeInProgress;

        private void Awake()
        {
            Instance = this;
            transform.localScale = Vector3.zero;
        }

        void IProp.Animate(bool instant, System.Action onFinished)
        {
            if (instant)
            {
                transform.localScale = Vector3.one;
                onFinished?.Invoke();
                return;
            }

            transform.DOScale(Vector3.one, 1f)
                .SetEase(Ease.OutBounce)
                .OnComplete(() => onFinished?.Invoke());
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                isPlayerInside = true;
                isClosedManually = false;
                ShowUpgrade();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                isPlayerInside = false;
                isClosedManually = false;
                HideUpgrade();
            }
        }

        public void CloseUpgradeWindow()
        {
            isClosedManually = true;
            HideUpgrade();
        }

        private void ShowUpgrade()
        {
            if (!isPlayerInside || isClosedManually || isUpgradeOpen) return;

            UIManager.Instance.AnimalUpgrade.Show(this, CloseUpgradeWindow);
            isUpgradeOpen = true;
        }

        private void HideUpgrade()
        {
            if (!isUpgradeOpen) return;

            UIManager.Instance.AnimalUpgrade.Hide();
            isUpgradeOpen = false;
        }

        public AnimalConfig GetConfig(AnimalType type)
        {
            return animalConfigs.FirstOrDefault(c => c.Type == type);
        }

        public float CalculateProductionTime(AnimalType type)
        {
            var config = GetConfig(type);
            if (config == null) return 60f;

            int level = IslandManager.Instance.AnimalLevels[(int)type];
            float reduction = config.BaseProductionTime * level * config.TimeReductionPerLevel;
            return Mathf.Max(1f, config.BaseProductionTime - reduction);
        }

        public int CalculateUpgradeCost(AnimalType type)
        {
            var config = GetConfig(type);
            int level = IslandManager.Instance.AnimalLevels[(int)type];
            return Mathf.RoundToInt(Mathf.Round(config.BaseUpgradePrice * Mathf.Pow(config.PriceMultiplier, level)) / 5f) * 5;
        }

        public void TryUpgradeAnimal(AnimalType type)
        {
            ApplyAnimalUpgrade(type, chargeCoins: true);
        }

        public void TryUpgradeAnimalWithRewardedAd(AnimalType type)
        {
            TryShowRewardedUpgrade(() => ApplyAnimalUpgrade(type, chargeCoins: false));
        }

        private void ApplyAnimalUpgrade(AnimalType type, bool chargeCoins)
        {
            var config = GetConfig(type);
            if (config == null) return;

            int index = (int)type;
            int currentLevel = IslandManager.Instance.AnimalLevels[index];

            if (currentLevel >= config.MaxLevel) return;

            int cost = CalculateUpgradeCost(type);
            if (chargeCoins)
            {
                if (IslandManager.Instance.Coin < cost)
                {
                    ShowNotEnoughCoinsMessage();
                    UIManager.Instance.AnimalUpgrade.RefreshUI();
                    return;
                }

                IslandManager.Instance.Coin -= cost;
            }

            IslandManager.Instance.AnimalLevels[index]++;
            AudioManager.Instance.PlaySFX(AudioID.Cash);
            UIManager.Instance.AnimalUpgrade.RefreshUI();
        }

        private bool TryShowRewardedUpgrade(System.Action onRewarded)
        {
            if (rewardedUpgradeInProgress) return false;

            var gamePushService = GamePushService.Instance;
            if (gamePushService == null)
            {
                ShowRewardedAdUnavailableMessage();
                return false;
            }

            rewardedUpgradeInProgress = true;

            bool started = gamePushService.TryShowRewarded(
                AnimalUpgradeRewardTag,
                _ => onRewarded?.Invoke(),
                _ => rewardedUpgradeInProgress = false);

            if (!started)
            {
                rewardedUpgradeInProgress = false;
                ShowRewardedAdUnavailableMessage();
            }

            return started;
        }

        private void ShowNotEnoughCoinsMessage()
        {
            UIManager.Instance.ShowMessage(LocalizationManager.Tr("ui.toast.not_enough_coins", "\u041c\u0430\u043b\u043e \u043c\u043e\u043d\u0435\u0442"));
        }

        private void ShowRewardedAdUnavailableMessage()
        {
            UIManager.Instance.ShowMessage(LocalizationManager.Tr("ui.toast.rewarded_ad_unavailable", "\u0420\u0435\u043a\u043b\u0430\u043c\u0430 \u043f\u043e\u043a\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u0430"));
        }
    }
}
