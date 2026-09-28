using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class DailyLoginWindow : MonoBehaviour
    {
        [Header("Manager")]
        [SerializeField] private DailyLoginManager dailyLoginManager;

        [Header("Details")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI rewardsText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Button claimButton;
        [SerializeField] private Button closeButton;

        [Header("Rewards Grid")]
        [SerializeField] private Transform slotsRoot;
        [SerializeField] private DailyLoginRewardSlotUI slotPrefab;
        [SerializeField] private DailyLoginRewardSlotUI[] staticSlots;
        [SerializeField] private TextMeshProUGUI emptyText;
        [SerializeField, Min(0)] private int visibleSlotLimit;

        private readonly StringBuilder rewardsBuilder = new StringBuilder(64);
        private readonly List<DailyLoginRewardSlotUI> generatedSlots = new List<DailyLoginRewardSlotUI>(7);
        private readonly List<DailyLoginRewardSlotUI> rootSlots = new List<DailyLoginRewardSlotUI>(7);
        private bool rootSlotsCached;
        private int lastRefreshSecond = -1;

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

            if (dailyLoginManager != null)
            {
                dailyLoginManager.OnStateChanged += Refresh;
                dailyLoginManager.OnRewardClaimed += HandleRewardClaimed;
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

            if (dailyLoginManager != null)
            {
                dailyLoginManager.OnStateChanged -= Refresh;
                dailyLoginManager.OnRewardClaimed -= HandleRewardClaimed;
            }
        }

        private void Update()
        {
            int currentSecond = Mathf.FloorToInt(Time.unscaledTime);
            if (currentSecond == lastRefreshSecond) return;

            lastRefreshSecond = currentSecond;
            RefreshSlots();
        }

        public void Show()
        {
            gameObject.SetActive(true);
            EnsureManager();
            Refresh();
        }

        public void SetUiReferences(
            DailyLoginManager manager,
            Transform targetSlotsRoot,
            DailyLoginRewardSlotUI[] targetStaticSlots,
            TextMeshProUGUI targetEmptyText = null)
        {
            dailyLoginManager = manager;
            slotsRoot = targetSlotsRoot;
            staticSlots = targetStaticSlots;
            emptyText = targetEmptyText;
            slotPrefab = null;
            visibleSlotLimit = 0;
            generatedSlots.Clear();
            rootSlots.Clear();
            rootSlotsCached = false;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void ClaimReward()
        {
            if (dailyLoginManager == null
                || !dailyLoginManager.CanClaimToday)
            {
                return;
            }

            int index = dailyLoginManager.CurrentDayIndex;
            DailyLoginRewardDay rewardDay =
                dailyLoginManager.GetDay(index);
            if (rewardDay == null)
                return;

            bool shown = RewardedRewardChoiceWindow.Show(
                () => rewardDay.Title,
                rewardDay.Rewards,
                "daily_login_reward_x2",
                () => dailyLoginManager.TryClaimDay(
                    index,
                    rewardMultiplier: 1,
                    out _),
                () => dailyLoginManager.TryClaimDay(
                    index,
                    rewardMultiplier: 2,
                    out _));

            if (!shown)
                dailyLoginManager.TryClaimDay(index, out _);
        }

        private void HandleRewardClaimed(DailyLoginRewardDay rewardDay)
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
            if (dailyLoginManager == null)
                dailyLoginManager = FindFirstObjectByType<DailyLoginManager>();
        }

        private void RefreshSlots()
        {
            if (!HasGrid())
                return;

            if (dailyLoginManager == null || !dailyLoginManager.IsInitialized)
            {
                SetText(emptyText, LocalizationManager.Tr("ui.daily_rewards.loading", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u0437\u0430\u0433\u0440\u0443\u0436\u0430\u044e\u0442\u0441\u044f"));
                SetSlotsVisible(0);
                return;
            }

            int dayCount = dailyLoginManager.DayCount;
            if (visibleSlotLimit > 0)
                dayCount = Mathf.Min(dayCount, visibleSlotLimit);

            if (dayCount <= 0)
            {
                SetText(emptyText, LocalizationManager.Tr("ui.daily_rewards.no_config", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0435 \u043d\u0430\u0441\u0442\u0440\u043e\u0435\u043d\u044b"));
                SetSlotsVisible(0);
                return;
            }

            SetText(emptyText, "");
            EnsureGeneratedSlotCount(dayCount);

            IReadOnlyList<DailyLoginRewardSlotUI> slots = GetSlots();
            int visibleCount = Mathf.Min(dayCount, slots.Count);

            for (int i = 0; i < slots.Count; i++)
            {
                DailyLoginRewardSlotUI slot = slots[i];
                if (slot == null) continue;

                bool visible = i < visibleCount;
                slot.gameObject.SetActive(visible);

                if (visible)
                    slot.Initialize(dailyLoginManager, i);
            }
        }

        private void RefreshDetails()
        {
            if (dailyLoginManager == null || !dailyLoginManager.IsInitialized)
            {
                SetText(titleText, LocalizationManager.Tr("ui.daily_rewards.title", "\u0415\u0436\u0435\u0434\u043d\u0435\u0432\u043d\u0430\u044f \u043d\u0430\u0433\u0440\u0430\u0434\u0430"));
                SetText(rewardsText, "");
                SetText(statusText, LocalizationManager.Tr("ui.daily_rewards.unavailable", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u043f\u043e\u043a\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u044b"));
                SetClaimButton(false);
                return;
            }

            DailyLoginRewardDay rewardDay = dailyLoginManager.CurrentRewardDay;
            if (rewardDay == null)
            {
                SetText(titleText, LocalizationManager.Tr("ui.daily_rewards.title", "\u0415\u0436\u0435\u0434\u043d\u0435\u0432\u043d\u0430\u044f \u043d\u0430\u0433\u0440\u0430\u0434\u0430"));
                SetText(rewardsText, "");
                SetText(statusText, LocalizationManager.Tr("ui.daily_rewards.not_configured", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0435 \u043d\u0430\u0441\u0442\u0440\u043e\u0435\u043d\u044b"));
                SetClaimButton(false);
                return;
            }

            SetText(titleText, GetTitle(rewardDay));
            SetText(rewardsText, GetRewardsText(rewardDay));
            SetText(statusText, GetStatusText());
            SetClaimButton(dailyLoginManager.CanClaimToday);
        }

        private bool HasGrid()
        {
            return HasStaticSlots() || HasRootSlots() || (slotsRoot != null && slotPrefab != null);
        }

        private bool HasStaticSlots()
        {
            if (staticSlots == null || staticSlots.Length == 0)
                return false;

            for (int i = 0; i < staticSlots.Length; i++)
            {
                if (staticSlots[i] != null)
                    return true;
            }

            return false;
        }

        private IReadOnlyList<DailyLoginRewardSlotUI> GetSlots()
        {
            if (HasStaticSlots())
                return staticSlots;

            if (HasRootSlots())
                return rootSlots;

            return generatedSlots;
        }

        private void EnsureGeneratedSlotCount(int count)
        {
            if (HasStaticSlots() || HasRootSlots() || slotsRoot == null || slotPrefab == null)
                return;

            while (generatedSlots.Count < count)
            {
                DailyLoginRewardSlotUI slot = Instantiate(slotPrefab, slotsRoot);
                generatedSlots.Add(slot);
            }
        }

        private bool HasRootSlots()
        {
            EnsureRootSlots();
            return rootSlots.Count > 0;
        }

        private void EnsureRootSlots()
        {
            if (rootSlotsCached)
                return;

            rootSlotsCached = true;
            rootSlots.Clear();

            if (slotsRoot == null)
                return;

            slotsRoot.GetComponentsInChildren(true, rootSlots);
        }

        private void SetSlotsVisible(int visibleCount)
        {
            IReadOnlyList<DailyLoginRewardSlotUI> slots = GetSlots();

            for (int i = 0; i < slots.Count; i++)
            {
                DailyLoginRewardSlotUI slot = slots[i];
                if (slot != null)
                    slot.gameObject.SetActive(i < visibleCount);
            }
        }

        private string GetTitle(DailyLoginRewardDay rewardDay)
        {
            if (rewardDay != null && !string.IsNullOrWhiteSpace(rewardDay.Title))
                return rewardDay.Title;

            return LocalizationManager.TrFormat("ui.daily_rewards.day_format", dailyLoginManager.CurrentDayNumber);
        }

        private string GetStatusText()
        {
            if (dailyLoginManager.CanClaimToday)
                return LocalizationManager.Tr("ui.status.can_claim", "\u041c\u043e\u0436\u043d\u043e \u0437\u0430\u0431\u0440\u0430\u0442\u044c");

            return LocalizationManager.TrFormat("ui.daily_rewards.next_format", FormatTime(dailyLoginManager.GetSecondsUntilDailyReset()));
        }

        private string GetRewardsText(DailyLoginRewardDay rewardDay)
        {
            rewardsBuilder.Clear();

            if (rewardDay == null || rewardDay.Rewards == null || rewardDay.Rewards.Count == 0)
                return LocalizationManager.Tr("ui.status.no_reward", "\u041d\u0435\u0442 \u043d\u0430\u0433\u0440\u0430\u0434\u044b");

            for (int i = 0; i < rewardDay.Rewards.Count; i++)
            {
                RewardData reward = rewardDay.Rewards[i];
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

            return $"{minutes:00}:{remainingSeconds:00}";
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
