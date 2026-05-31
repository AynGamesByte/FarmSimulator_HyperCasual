using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class DailyLoginWindow : MonoBehaviour
    {
        [SerializeField] private DailyLoginManager dailyLoginManager;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI rewardsText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Button claimButton;
        [SerializeField] private Button closeButton;

        private readonly StringBuilder rewardsBuilder = new StringBuilder(64);

        private void Awake()
        {
            if (claimButton != null)
                claimButton.onClick.AddListener(ClaimReward);

            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
        }

        private void Start()
        {
            if (dailyLoginManager == null)
                dailyLoginManager = FindFirstObjectByType<DailyLoginManager>();

            if (dailyLoginManager != null)
            {
                dailyLoginManager.OnStateChanged += Refresh;
                dailyLoginManager.OnRewardClaimed += HandleRewardClaimed;
            }

            Refresh();
        }

        private void OnDestroy()
        {
            if (claimButton != null)
                claimButton.onClick.RemoveListener(ClaimReward);

            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);

            if (dailyLoginManager != null)
            {
                dailyLoginManager.OnStateChanged -= Refresh;
                dailyLoginManager.OnRewardClaimed -= HandleRewardClaimed;
            }
        }

        public void Show()
        {
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void ClaimReward()
        {
            if (dailyLoginManager == null) return;
            dailyLoginManager.TryClaimToday(out _);
        }

        private void HandleRewardClaimed(DailyLoginRewardDay rewardDay)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (dailyLoginManager == null || !dailyLoginManager.IsInitialized)
            {
                SetText(titleText, "Ежедневная награда");
                SetText(rewardsText, "");
                SetText(statusText, "Награды пока недоступны");
                SetClaimButton(false);
                return;
            }

            DailyLoginRewardDay rewardDay = dailyLoginManager.CurrentRewardDay;
            if (rewardDay == null)
            {
                SetText(titleText, "Ежедневная награда");
                SetText(rewardsText, "");
                SetText(statusText, "Награды не настроены");
                SetClaimButton(false);
                return;
            }

            SetText(titleText, GetTitle(rewardDay));
            SetText(rewardsText, GetRewardsText(rewardDay));
            SetText(statusText, dailyLoginManager.CanClaimToday ? "Можно забрать" : "Уже забрано сегодня");
            SetClaimButton(dailyLoginManager.CanClaimToday);
        }

        private string GetTitle(DailyLoginRewardDay rewardDay)
        {
            if (rewardDay != null && !string.IsNullOrWhiteSpace(rewardDay.Title))
                return rewardDay.Title;

            return $"День {dailyLoginManager.CurrentDayNumber}";
        }

        private string GetRewardsText(DailyLoginRewardDay rewardDay)
        {
            rewardsBuilder.Clear();

            if (rewardDay == null || rewardDay.Rewards == null || rewardDay.Rewards.Count == 0)
                return "Нет награды";

            for (int i = 0; i < rewardDay.Rewards.Count; i++)
            {
                RewardData reward = rewardDay.Rewards[i];
                if (reward == null || !reward.IsValid) continue;

                if (rewardsBuilder.Length > 0)
                    rewardsBuilder.AppendLine();

                rewardsBuilder.Append("+");
                rewardsBuilder.Append(reward.Amount.ToAbbreviatedString());
                rewardsBuilder.Append(" ");
                rewardsBuilder.Append(GetRewardName(reward.Type));
            }

            return rewardsBuilder.Length > 0 ? rewardsBuilder.ToString() : "Нет награды";
        }

        private string GetRewardName(RewardType rewardType)
        {
            switch (rewardType)
            {
                case RewardType.Coins:
                    return "монет";

                case RewardType.Diamonds:
                    return "алмазов";

                default:
                    return "";
            }
        }

        private void SetClaimButton(bool interactable)
        {
            if (claimButton != null)
                claimButton.interactable = interactable;
        }

        private void SetText(TextMeshProUGUI text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
