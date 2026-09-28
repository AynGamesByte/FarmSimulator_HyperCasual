using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class DailyLoginRewardSlotUI : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private Button claimButton;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image giftImage;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject claimedIcon;
        [SerializeField] private GameObject readyMarker;
        [SerializeField] private TextMeshProUGUI dayText;
        [SerializeField] private TextMeshProUGUI timeText;
        [SerializeField] private TextMeshProUGUI rewardText;

        [Header("Colors")]
        [SerializeField] private Color lockedColor = new Color32(42, 38, 49, 255);
        [SerializeField] private Color readyColor = new Color32(62, 55, 73, 255);
        [SerializeField] private Color claimedColor = new Color32(46, 42, 54, 255);

        private DailyLoginManager dailyLoginManager;
        private int dayIndex = -1;
        private readonly StringBuilder rewardBuilder =
            new StringBuilder(64);
        private Color neutralSurfaceColor = new Color32(42, 38, 49, 255);

        private void Awake()
        {
            if (claimButton == null)
                claimButton = GetComponent<Button>();

            CachePaletteColor();
            BindClaimButton();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void OnDestroy()
        {
            if (claimButton != null)
                claimButton.onClick.RemoveListener(ClaimReward);
        }

        public void Initialize(DailyLoginManager manager, int index)
        {
            dailyLoginManager = manager;
            dayIndex = index;
            Refresh();
        }

        public void SetUiReferences(
            Button targetButton,
            Image targetBackground,
            Image targetGift,
            GameObject targetLock,
            GameObject targetClaimed,
            GameObject targetReadyMarker,
            TextMeshProUGUI targetDay,
            TextMeshProUGUI targetTime,
            TextMeshProUGUI targetReward)
        {
            if (claimButton != null)
                claimButton.onClick.RemoveListener(ClaimReward);

            claimButton = targetButton;
            backgroundImage = targetBackground;
            giftImage = targetGift;
            lockIcon = targetLock;
            claimedIcon = targetClaimed;
            readyMarker = targetReadyMarker;
            dayText = targetDay;
            timeText = targetTime;
            rewardText = targetReward;

            CachePaletteColor();
            BindClaimButton();
        }

        public void Refresh()
        {
            if (dailyLoginManager == null || dayIndex < 0)
            {
                SetInteractable(false);
                SetActiveState(lockIcon, true);
                SetActiveState(claimedIcon, false);
                SetActiveState(readyMarker, false);
                SetText(dayText, "");
                SetText(timeText, "");
                SetText(rewardText, "");
                return;
            }

            DailyLoginRewardDay rewardDay = dailyLoginManager.GetDay(dayIndex);
            if (rewardDay == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            bool claimed = dailyLoginManager.IsDayClaimed(dayIndex);
            bool canClaim = dailyLoginManager.CanClaimDay(dayIndex);
            bool timerDay = dailyLoginManager.IsTimerDay(dayIndex);
            bool locked = !claimed && !canClaim && !timerDay;

            SetInteractable(canClaim);
            SetActiveState(lockIcon, locked);
            SetActiveState(claimedIcon, claimed);
            SetActiveState(readyMarker, canClaim);
            SetText(dayText, GetDayText(rewardDay));
            SetText(timeText, GetTimeText(claimed, canClaim, timerDay));
            SetText(rewardText, GetRewardText(rewardDay));
            SetTint(claimed, canClaim, timerDay);
        }

        private void ClaimReward()
        {
            if (dailyLoginManager == null || !dailyLoginManager.CanClaimDay(dayIndex))
                return;

            DailyLoginRewardDay rewardDay =
                dailyLoginManager.GetDay(dayIndex);
            if (rewardDay == null)
                return;

            bool shown = RewardedRewardChoiceWindow.Show(
                () => rewardDay.Title,
                rewardDay.Rewards,
                "daily_login_reward_x2",
                () => dailyLoginManager.TryClaimDay(
                    dayIndex,
                    rewardMultiplier: 1,
                    out _),
                () => dailyLoginManager.TryClaimDay(
                    dayIndex,
                    rewardMultiplier: 2,
                    out _));

            if (!shown)
                dailyLoginManager.TryClaimDay(dayIndex, out _);
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            Refresh();
        }

        private string GetDayText(DailyLoginRewardDay rewardDay)
        {
            if (rewardDay != null && !string.IsNullOrWhiteSpace(rewardDay.Title))
                return rewardDay.Title;

            return LocalizationManager.TrFormat("ui.daily_rewards.day_format", dayIndex + 1);
        }

        private string GetTimeText(bool claimed, bool canClaim, bool timerDay)
        {
            if (claimed)
            {
                return LocalizationManager.Tr(
                    "ui.status.claimed",
                    "CLAIMED").ToUpperInvariant();
            }

            if (canClaim)
            {
                return LocalizationManager.Tr(
                    "ui.status.available",
                    "AVAILABLE").ToUpperInvariant();
            }

            if (timerDay)
                return FormatTime(dailyLoginManager.GetSecondsUntilDailyReset());

            return "";
        }

        private string GetRewardText(DailyLoginRewardDay rewardDay)
        {
            rewardBuilder.Clear();

            if (rewardDay == null || rewardDay.Rewards == null)
                return string.Empty;

            for (int i = 0; i < rewardDay.Rewards.Count; i++)
            {
                RewardData reward = rewardDay.Rewards[i];
                if (reward == null || !reward.IsValid)
                    continue;

                string text = RewardText.Format(reward);
                if (string.IsNullOrWhiteSpace(text))
                    continue;

                if (rewardBuilder.Length > 0)
                    rewardBuilder.AppendLine();
                rewardBuilder.Append(text);
            }

            return rewardBuilder.ToString();
        }

        private string FormatTime(float seconds)
        {
            int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            int hours = totalSeconds / 3600;
            int minutes = totalSeconds / 60 % 60;
            int remainingSeconds = totalSeconds % 60;

            if (hours > 0)
                return $"{hours}:{minutes:00}:{remainingSeconds:00}";

            return $"{minutes:00}:{remainingSeconds:00}";
        }

        private void SetTint(bool claimed, bool canClaim, bool timerDay)
        {
            Color backgroundColor = neutralSurfaceColor;
            Color giftColor = new Color(0.42f, 0.42f, 0.46f, 1f);

            if (claimed)
            {
                giftColor = new Color(0.34f, 0.34f, 0.38f, 1f);
            }
            else if (canClaim || timerDay)
            {
                giftColor = Color.white;
            }

            if (backgroundImage != null)
                backgroundImage.color = backgroundColor;

            if (giftImage != null)
                giftImage.color = giftColor;
        }

        private void CachePaletteColor()
        {
            if (backgroundImage != null)
                neutralSurfaceColor = backgroundImage.color;
        }

        private void BindClaimButton()
        {
            if (claimButton == null)
                return;

            claimButton.onClick.RemoveListener(ClaimReward);
            claimButton.onClick.AddListener(ClaimReward);
        }

        private void SetInteractable(bool interactable)
        {
            if (claimButton != null)
                claimButton.interactable = interactable;
        }

        private void SetText(TextMeshProUGUI text, string value)
        {
            if (text != null)
                text.text = value;
        }

        private void SetActiveState(GameObject target, bool active)
        {
            if (target != null)
                target.SetActive(active);
        }
    }
}
