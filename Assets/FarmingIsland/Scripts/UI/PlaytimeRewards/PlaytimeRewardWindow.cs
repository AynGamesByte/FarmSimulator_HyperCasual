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

        [Header("Details")]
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

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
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

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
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

        public void SetUiReferences(
            PlaytimeRewardManager manager,
            Transform targetSlotsRoot,
            PlaytimeRewardSlotUI[] targetStaticSlots,
            TextMeshProUGUI targetEmptyText = null)
        {
            playtimeRewardManager = manager;
            slotsRoot = targetSlotsRoot;
            staticSlots = targetStaticSlots;
            emptyText = targetEmptyText;
            slotPrefab = null;
            visibleSlotLimit = 0;
            generatedSlots.Clear();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void ClaimReward()
        {
            if (playtimeRewardManager == null
                || !playtimeRewardManager.CanClaimNext)
            {
                return;
            }

            int index = playtimeRewardManager.NextMilestoneIndex;
            PlaytimeRewardMilestone milestone =
                playtimeRewardManager.GetMilestone(index);
            if (milestone == null)
                return;

            bool shown = RewardedRewardChoiceWindow.Show(
                () => milestone.Title,
                milestone.Rewards,
                "playtime_reward_x2",
                () => playtimeRewardManager.TryClaimMilestone(
                    index,
                    rewardMultiplier: 1,
                    out _),
                () => playtimeRewardManager.TryClaimMilestone(
                    index,
                    rewardMultiplier: 2,
                    out _));

            if (!shown)
                playtimeRewardManager.TryClaimMilestone(index, out _);
        }

        private void HandleRewardClaimed(PlaytimeRewardMilestone milestone)
        {
            Refresh();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            Refresh();
        }

        private void Refresh()
        {
            EnsureManager();
            RefreshSlots();
            RefreshDetails();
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
                SetText(emptyText, LocalizationManager.Tr("ui.daily_rewards.loading", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u0437\u0430\u0433\u0440\u0443\u0436\u0430\u044e\u0442\u0441\u044f"));
                SetSlotsVisible(0);
                return;
            }

            int milestoneCount = playtimeRewardManager.MilestoneCount;
            if (visibleSlotLimit > 0)
                milestoneCount = Mathf.Min(milestoneCount, visibleSlotLimit);

            if (milestoneCount <= 0)
            {
                SetText(emptyText, LocalizationManager.Tr("ui.daily_rewards.no_config", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0435 \u043d\u0430\u0441\u0442\u0440\u043e\u0435\u043d\u044b"));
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

        private void RefreshDetails()
        {
            if (playtimeRewardManager == null || !playtimeRewardManager.IsInitialized)
            {
                SetText(titleText, LocalizationManager.Tr("ui.playtime_rewards.title", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u0437\u0430 \u0432\u0440\u0435\u043c\u044f"));
                SetText(timerText, "");
                SetText(rewardsText, "");
                SetText(statusText, LocalizationManager.Tr("ui.playtime_rewards.unavailable", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u043f\u043e\u043a\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u044b"));
                SetProgress(0f);
                SetClaimButton(false);
                return;
            }

            if (playtimeRewardManager.AllRewardsClaimed)
            {
                SetText(titleText, LocalizationManager.Tr("ui.playtime_rewards.title", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u0437\u0430 \u0432\u0440\u0435\u043c\u044f"));
                SetText(timerText, FormatTime(playtimeRewardManager.ActiveSeconds));
                SetText(rewardsText, LocalizationManager.Tr("ui.playtime_rewards.all_claimed", "\u0412\u0441\u0435 \u043d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0430 \u0441\u0435\u0433\u043e\u0434\u043d\u044f \u043f\u043e\u043b\u0443\u0447\u0435\u043d\u044b"));
                SetText(statusText, LocalizationManager.Tr("ui.playtime_rewards.come_back_tomorrow", "\u0412\u043e\u0437\u0432\u0440\u0430\u0449\u0430\u0439\u0441\u044f \u0437\u0430\u0432\u0442\u0440\u0430"));
                SetProgress(1f);
                SetClaimButton(false);
                return;
            }

            PlaytimeRewardMilestone milestone = playtimeRewardManager.CurrentMilestone;
            if (milestone == null)
            {
                SetText(titleText, LocalizationManager.Tr("ui.playtime_rewards.title", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u0437\u0430 \u0432\u0440\u0435\u043c\u044f"));
                SetText(timerText, "");
                SetText(rewardsText, "");
                SetText(statusText, LocalizationManager.Tr("ui.playtime_rewards.not_configured", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0435 \u043d\u0430\u0441\u0442\u0440\u043e\u0435\u043d\u044b"));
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

            return LocalizationManager.Tr("ui.playtime_rewards.title", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u0437\u0430 \u0432\u0440\u0435\u043c\u044f");
        }

        private string GetStatusText()
        {
            if (playtimeRewardManager.CanClaimNext)
                return LocalizationManager.Tr("ui.status.can_claim", "\u041c\u043e\u0436\u043d\u043e \u0437\u0430\u0431\u0440\u0430\u0442\u044c");

            return LocalizationManager.TrFormat("ui.playtime_rewards.next_format", FormatTime(playtimeRewardManager.GetSecondsUntilCurrentMilestone()));
        }

        private string GetRewardsText(PlaytimeRewardMilestone milestone)
        {
            rewardsBuilder.Clear();

            if (milestone == null || milestone.Rewards == null || milestone.Rewards.Count == 0)
                return LocalizationManager.Tr("ui.status.no_reward", "\u041d\u0435\u0442 \u043d\u0430\u0433\u0440\u0430\u0434\u044b");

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

            return rewardsBuilder.Length > 0
                ? rewardsBuilder.ToString()
                : LocalizationManager.Tr("ui.status.no_reward", "\u041d\u0435\u0442 \u043d\u0430\u0433\u0440\u0430\u0434\u044b");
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
