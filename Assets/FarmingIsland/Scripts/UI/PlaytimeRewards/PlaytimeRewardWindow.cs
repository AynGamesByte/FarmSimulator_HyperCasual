using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class PlaytimeRewardWindow : MonoBehaviour
    {
        [Header("Manager")]
        [SerializeField] private PlaytimeRewardManager playtimeRewardManager;

        [Header("Legacy Details")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI rewardsText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private Button claimButton;
        [SerializeField] private Button closeButton;

        [Header("Rewards Grid")]
        [SerializeField] private Transform slotsRoot;
        [SerializeField] private PlaytimeRewardSlotUI slotPrefab;
        [SerializeField] private PlaytimeRewardSlotUI[] staticSlots;
        [SerializeField] private TextMeshProUGUI emptyText;
        [SerializeField, Min(0)] private int visibleSlotLimit;

        private readonly StringBuilder rewardsBuilder = new StringBuilder(64);
        private readonly List<PlaytimeRewardSlotUI> generatedSlots = new List<PlaytimeRewardSlotUI>(16);

        private void Awake()
        {
            if (claimButton != null)
                claimButton.onClick.AddListener(ClaimReward);

            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
        }

        private void Start()
        {
            EnsureManager();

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
            EnsureManager();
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
            EnsureManager();
            RefreshSlots();
            RefreshLegacyDetails();
        }

        private void EnsureManager()
        {
            if (playtimeRewardManager == null)
                playtimeRewardManager = FindFirstObjectByType<PlaytimeRewardManager>();
        }

        private void RefreshSlots()
        {
            if (!HasGrid())
                return;

            if (playtimeRewardManager == null || !playtimeRewardManager.IsInitialized)
            {
                SetText(emptyText, "Rewards are loading");
                SetSlotsVisible(0);
                return;
            }

            int milestoneCount = playtimeRewardManager.MilestoneCount;
            if (visibleSlotLimit > 0)
                milestoneCount = Mathf.Min(milestoneCount, visibleSlotLimit);

            if (milestoneCount <= 0)
            {
                SetText(emptyText, "No rewards configured");
                SetSlotsVisible(0);
                return;
            }

            SetText(emptyText, "");
            EnsureGeneratedSlotCount(milestoneCount);

            IReadOnlyList<PlaytimeRewardSlotUI> slots = GetSlots();
            int visibleCount = Mathf.Min(milestoneCount, slots.Count);

            for (int i = 0; i < slots.Count; i++)
            {
                PlaytimeRewardSlotUI slot = slots[i];
                if (slot == null) continue;

                bool visible = i < visibleCount;
                slot.gameObject.SetActive(visible);

                if (visible)
                    slot.Initialize(playtimeRewardManager, i);
            }
        }

        private void RefreshLegacyDetails()
        {
            if (playtimeRewardManager == null || !playtimeRewardManager.IsInitialized)
            {
                SetText(titleText, "\u041D\u0430\u0433\u0440\u0430\u0434\u044B \u0437\u0430 \u0432\u0440\u0435\u043C\u044F");
                SetText(timerText, "");
                SetText(rewardsText, "");
                SetText(statusText, "\u041D\u0430\u0433\u0440\u0430\u0434\u044B \u043F\u043E\u043A\u0430 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B");
                SetProgress(0f);
                SetClaimButton(false);
                return;
            }

            if (playtimeRewardManager.AllRewardsClaimed)
            {
                SetText(titleText, "\u041D\u0430\u0433\u0440\u0430\u0434\u044B \u0437\u0430 \u0432\u0440\u0435\u043C\u044F");
                SetText(timerText, FormatTime(playtimeRewardManager.ActiveSeconds));
                SetText(rewardsText, "\u0412\u0441\u0435 \u043D\u0430\u0433\u0440\u0430\u0434\u044B \u043D\u0430 \u0441\u0435\u0433\u043E\u0434\u043D\u044F \u043F\u043E\u043B\u0443\u0447\u0435\u043D\u044B");
                SetText(statusText, "\u0412\u043E\u0437\u0432\u0440\u0430\u0449\u0430\u0439\u0441\u044F \u0437\u0430\u0432\u0442\u0440\u0430");
                SetProgress(1f);
                SetClaimButton(false);
                return;
            }

            PlaytimeRewardMilestone milestone = playtimeRewardManager.CurrentMilestone;
            if (milestone == null)
            {
                SetText(titleText, "\u041D\u0430\u0433\u0440\u0430\u0434\u044B \u0437\u0430 \u0432\u0440\u0435\u043C\u044F");
                SetText(timerText, "");
                SetText(rewardsText, "");
                SetText(statusText, "\u041D\u0430\u0433\u0440\u0430\u0434\u044B \u043D\u0435 \u043D\u0430\u0441\u0442\u0440\u043E\u0435\u043D\u044B");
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

        private bool HasGrid()
        {
            return HasStaticSlots() || (slotsRoot != null && slotPrefab != null);
        }

        private bool HasStaticSlots()
        {
            return staticSlots != null && staticSlots.Length > 0;
        }

        private IReadOnlyList<PlaytimeRewardSlotUI> GetSlots()
        {
            if (HasStaticSlots())
                return staticSlots;

            return generatedSlots;
        }

        private void EnsureGeneratedSlotCount(int count)
        {
            if (HasStaticSlots() || slotsRoot == null || slotPrefab == null)
                return;

            while (generatedSlots.Count < count)
            {
                PlaytimeRewardSlotUI slot = Instantiate(slotPrefab, slotsRoot);
                generatedSlots.Add(slot);
            }
        }

        private void SetSlotsVisible(int visibleCount)
        {
            IReadOnlyList<PlaytimeRewardSlotUI> slots = GetSlots();

            for (int i = 0; i < slots.Count; i++)
            {
                PlaytimeRewardSlotUI slot = slots[i];
                if (slot != null)
                    slot.gameObject.SetActive(i < visibleCount);
            }
        }

        private string GetTitle(PlaytimeRewardMilestone milestone)
        {
            if (milestone != null && !string.IsNullOrWhiteSpace(milestone.Title))
                return milestone.Title;

            return "\u041D\u0430\u0433\u0440\u0430\u0434\u0430 \u0437\u0430 \u0432\u0440\u0435\u043C\u044F";
        }

        private string GetStatusText()
        {
            if (playtimeRewardManager.CanClaimNext)
                return "\u041C\u043E\u0436\u043D\u043E \u0437\u0430\u0431\u0440\u0430\u0442\u044C";

            return $"\u041E\u0441\u0442\u0430\u043B\u043E\u0441\u044C {FormatTime(playtimeRewardManager.GetSecondsUntilCurrentMilestone())}";
        }

        private string GetRewardsText(PlaytimeRewardMilestone milestone)
        {
            rewardsBuilder.Clear();

            if (milestone == null || milestone.Rewards == null || milestone.Rewards.Count == 0)
                return "\u041D\u0435\u0442 \u043D\u0430\u0433\u0440\u0430\u0434\u044B";

            for (int i = 0; i < milestone.Rewards.Count; i++)
            {
                RewardData reward = milestone.Rewards[i];
                if (reward == null || !reward.IsValid) continue;

                string rewardText = RewardText.Format(reward);
                if (string.IsNullOrEmpty(rewardText)) continue;

                if (rewardsBuilder.Length > 0)
                    rewardsBuilder.AppendLine();

                rewardsBuilder.Append(rewardText);
            }

            return rewardsBuilder.Length > 0 ? rewardsBuilder.ToString() : "\u041D\u0435\u0442 \u043D\u0430\u0433\u0440\u0430\u0434\u044B";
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
