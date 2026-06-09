using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class PlaytimeRewardSlotUI : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private Button claimButton;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image giftImage;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject claimedIcon;
        [SerializeField] private GameObject readyMarker;
        [SerializeField] private TextMeshProUGUI timeText;
        [SerializeField] private TextMeshProUGUI rewardText;

        [Header("Colors")]
        [SerializeField] private Color lockedColor = new Color(0.45f, 0.45f, 0.45f, 1f);
        [SerializeField] private Color readyColor = Color.white;
        [SerializeField] private Color claimedColor = new Color(0.35f, 0.35f, 0.35f, 1f);

        private readonly StringBuilder rewardBuilder = new StringBuilder(64);
        private PlaytimeRewardManager rewardManager;
        private int milestoneIndex = -1;

        private void Awake()
        {
            if (claimButton == null)
                claimButton = GetComponent<Button>();

            if (claimButton != null)
                claimButton.onClick.AddListener(ClaimReward);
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

        public void Initialize(PlaytimeRewardManager manager, int index)
        {
            rewardManager = manager;
            milestoneIndex = index;
            Refresh();
        }

        public void Refresh()
        {
            if (rewardManager == null || milestoneIndex < 0)
            {
                SetInteractable(false);
                SetActiveState(lockIcon, true);
                SetActiveState(claimedIcon, false);
                SetActiveState(readyMarker, false);
                SetText(timeText, "");
                SetText(rewardText, "");
                return;
            }

            PlaytimeRewardMilestone milestone = rewardManager.GetMilestone(milestoneIndex);
            if (milestone == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            bool claimed = rewardManager.IsMilestoneClaimed(milestoneIndex);
            bool canClaim = rewardManager.CanClaimMilestone(milestoneIndex);
            bool timerMilestone = milestoneIndex == rewardManager.NextTimedMilestoneIndex;
            bool locked = !claimed && !canClaim && !timerMilestone;

            SetInteractable(canClaim);
            SetActiveState(lockIcon, locked);
            SetActiveState(claimedIcon, claimed);
            SetActiveState(readyMarker, canClaim);
            SetText(timeText, GetTimeText(claimed, canClaim, timerMilestone));
            SetText(rewardText, GetRewardText(milestone));
            SetTint(claimed, canClaim, timerMilestone);
        }

        private void ClaimReward()
        {
            if (rewardManager == null || !rewardManager.CanClaimMilestone(milestoneIndex))
                return;

            rewardManager.TryClaimMilestone(milestoneIndex, out _);
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            Refresh();
        }

        private string GetTimeText(bool claimed, bool canClaim, bool timerMilestone)
        {
            if (claimed)
                return LocalizationManager.Tr("ui.button.done", "\u041f\u043e\u043b\u0443\u0447\u0435\u043d\u043e");

            if (canClaim)
                return LocalizationManager.Tr("ui.button.claim", "\u0417\u0430\u0431\u0440\u0430\u0442\u044c");

            if (timerMilestone)
                return FormatTime(rewardManager.GetSecondsUntilMilestone(milestoneIndex));

            return "";
        }

        private string GetRewardText(PlaytimeRewardMilestone milestone)
        {
            rewardBuilder.Clear();

            if (milestone == null || milestone.Rewards == null || milestone.Rewards.Count == 0)
                return "";

            for (int i = 0; i < milestone.Rewards.Count; i++)
            {
                RewardData reward = milestone.Rewards[i];
                if (reward == null || !reward.IsValid) continue;

                string text = RewardText.Format(reward);
                if (string.IsNullOrEmpty(text)) continue;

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

        private void SetTint(bool claimed, bool canClaim, bool timerMilestone)
        {
            Color color = lockedColor;

            if (claimed)
                color = claimedColor;
            else if (canClaim || timerMilestone)
                color = readyColor;

            if (backgroundImage != null)
                backgroundImage.color = color;

            if (giftImage != null)
                giftImage.color = color;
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
