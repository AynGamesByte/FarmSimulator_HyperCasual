using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class PlaytimeRewardWindow : MonoBehaviour
    {
        [SerializeField] private PlaytimeRewardManager playtimeRewardManager;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI rewardsText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Slider progressSlider;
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
            if (playtimeRewardManager == null)
                playtimeRewardManager = FindFirstObjectByType<PlaytimeRewardManager>();

            if (playtimeRewardManager != null)
            {
                playtimeRewardManager.OnStateChanged += Refresh;
                playtimeRewardManager.OnRewardClaimed += HandleRewardClaimed;
            }

            Refresh();
        }

        private void OnDestroy()
        {
            if (claimButton != null)
                claimButton.onClick.RemoveListener(ClaimReward);

            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);

            if (playtimeRewardManager != null)
            {
                playtimeRewardManager.OnStateChanged -= Refresh;
                playtimeRewardManager.OnRewardClaimed -= HandleRewardClaimed;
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
            if (playtimeRewardManager == null) return;
            playtimeRewardManager.TryClaimNext(out _);
        }

        private void HandleRewardClaimed(PlaytimeRewardMilestone milestone)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (playtimeRewardManager == null || !playtimeRewardManager.IsInitialized)
            {
                SetText(titleText, "Награды за время");
                SetText(timerText, "");
                SetText(rewardsText, "");
                SetText(statusText, "Награды пока недоступны");
                SetProgress(0f);
                SetClaimButton(false);
                return;
            }

            if (playtimeRewardManager.AllRewardsClaimed)
            {
                SetText(titleText, "Награды за время");
                SetText(timerText, FormatTime(playtimeRewardManager.ActiveSeconds));
                SetText(rewardsText, "Все награды на сегодня получены");
                SetText(statusText, "Возвращайся завтра");
                SetProgress(1f);
                SetClaimButton(false);
                return;
            }

            PlaytimeRewardMilestone milestone = playtimeRewardManager.CurrentMilestone;
            if (milestone == null)
            {
                SetText(titleText, "Награды за время");
                SetText(timerText, "");
                SetText(rewardsText, "");
                SetText(statusText, "Награды не настроены");
                SetProgress(0f);
                SetClaimButton(false);
                return;
            }

            SetText(titleText, GetTitle(milestone));
            SetText(timerText, $"{FormatTime(playtimeRewardManager.ActiveSeconds)} / {FormatTime(milestone.RequiredSeconds)}");
            SetText(rewardsText, GetRewardsText(milestone));
            SetText(statusText, GetStatusText());
            SetProgress(playtimeRewardManager.GetProgress01());
            SetClaimButton(playtimeRewardManager.CanClaimNext);
        }

        private string GetTitle(PlaytimeRewardMilestone milestone)
        {
            if (milestone != null && !string.IsNullOrWhiteSpace(milestone.Title))
                return milestone.Title;

            return "Награда за время";
        }

        private string GetStatusText()
        {
            if (playtimeRewardManager.CanClaimNext)
                return "Можно забрать";

            return $"Осталось {FormatTime(playtimeRewardManager.GetSecondsUntilCurrentMilestone())}";
        }

        private string GetRewardsText(PlaytimeRewardMilestone milestone)
        {
            rewardsBuilder.Clear();

            if (milestone == null || milestone.Rewards == null || milestone.Rewards.Count == 0)
                return "Нет награды";

            for (int i = 0; i < milestone.Rewards.Count; i++)
            {
                RewardData reward = milestone.Rewards[i];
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

        private string FormatTime(float seconds)
        {
            int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            int hours = totalSeconds / 3600;
            int minutes = totalSeconds / 60 % 60;
            int remainingSeconds = totalSeconds % 60;

            if (hours > 0)
                return $"{hours}:{minutes:00}:{remainingSeconds:00}";

            return $"{minutes}:{remainingSeconds:00}";
        }

        private void SetProgress(float value)
        {
            if (progressSlider != null)
                progressSlider.value = value;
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
