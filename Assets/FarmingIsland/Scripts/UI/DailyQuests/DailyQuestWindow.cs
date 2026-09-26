using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class DailyQuestWindow : MonoBehaviour
    {
        [SerializeField] private DailyQuestManager dailyQuestManager;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private DailyQuestSlotUI[] questSlots;
        [SerializeField] private TextMeshProUGUI completionRewardText;
        [SerializeField] private Image completionRewardIcon;
        [SerializeField] private Button completionRewardButton;
        [SerializeField] private TextMeshProUGUI completionProgressText;
        [SerializeField] private TextMeshProUGUI completionButtonText;
        [SerializeField] private Image completionButtonBackground;
        [SerializeField] private Image[] completionDayIndicators;
        [SerializeField] private Button closeButton;

        private static readonly Color CompletedDayColor = new Color32(241, 143, 25, 255);
        private static readonly Color PendingDayColor = new Color32(74, 69, 82, 255);
        private static readonly Color ReadyButtonColor = new Color32(52, 190, 80, 255);
        private static readonly Color DisabledButtonColor = new Color32(91, 87, 101, 255);
        private Color pendingIndicatorColor = PendingDayColor;
        private Color neutralSurfaceColor = DisabledButtonColor;

        private void Awake()
        {
            CachePaletteColors();
            if (completionRewardButton != null)
                completionRewardButton.onClick.AddListener(ClaimCompletionReward);

            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
        }

        private void Start()
        {
            EnsureManager();
            Refresh();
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
            if (completionRewardButton != null)
                completionRewardButton.onClick.RemoveListener(ClaimCompletionReward);

            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);

            Unsubscribe();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            Refresh();
        }

        public void Show()
        {
            gameObject.SetActive(true);
            EnsureManager();
            Refresh();
        }

        public void SetUiReferences(
            DailyQuestManager manager,
            DailyQuestSlotUI[] targetQuestSlots,
            TextMeshProUGUI targetCompletionText,
            Image targetCompletionIcon,
            Button targetCompletionButton,
            TextMeshProUGUI targetCompletionProgress,
            TextMeshProUGUI targetCompletionButtonText,
            Image targetCompletionButtonBackground,
            Image[] targetCompletionDayIndicators)
        {
            if (completionRewardButton != null)
                completionRewardButton.onClick.RemoveListener(
                    ClaimCompletionReward);

            dailyQuestManager = manager;
            questSlots = targetQuestSlots;
            completionRewardText = targetCompletionText;
            completionRewardIcon = targetCompletionIcon;
            completionRewardButton = targetCompletionButton;
            completionProgressText = targetCompletionProgress;
            completionButtonText = targetCompletionButtonText;
            completionButtonBackground = targetCompletionButtonBackground;
            completionDayIndicators = targetCompletionDayIndicators;
            CachePaletteColors();

            if (completionRewardButton != null)
            {
                completionRewardButton.onClick.RemoveListener(
                    ClaimCompletionReward);
                completionRewardButton.onClick.AddListener(
                    ClaimCompletionReward);
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void EnsureManager()
        {
            if (dailyQuestManager == null)
                dailyQuestManager = FindFirstObjectByType<DailyQuestManager>();

            if (dailyQuestManager == null) return;

            Unsubscribe();
            dailyQuestManager.OnStateChanged += Refresh;
            dailyQuestManager.OnQuestRewardClaimed += HandleQuestRewardClaimed;
            dailyQuestManager.OnCompletionRewardClaimed += HandleCompletionRewardClaimed;
        }

        private void Unsubscribe()
        {
            if (dailyQuestManager == null) return;

            dailyQuestManager.OnStateChanged -= Refresh;
            dailyQuestManager.OnQuestRewardClaimed -= HandleQuestRewardClaimed;
            dailyQuestManager.OnCompletionRewardClaimed -= HandleCompletionRewardClaimed;
        }

        private void ClaimCompletionReward()
        {
            if (dailyQuestManager == null) return;

            dailyQuestManager.TryClaimCompletionReward();
        }

        private void HandleQuestRewardClaimed(int questIndex)
        {
            Refresh();
        }

        private void HandleCompletionRewardClaimed()
        {
            Refresh();
        }

        private void Refresh()
        {
            SetText(titleText, LocalizationManager.Tr("ui.daily_quests.title", "\u0415\u0436\u0435\u0434\u043d\u0435\u0432\u043d\u044b\u0435 \u0437\u0430\u0434\u0430\u043d\u0438\u044f"));

            if (dailyQuestManager == null || !dailyQuestManager.IsInitialized)
            {
                SetText(statusText, LocalizationManager.Tr("ui.daily_quests.unavailable", "\u0417\u0430\u0434\u0430\u043d\u0438\u044f \u043f\u043e\u043a\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u044b"));
                RefreshSlots(0);
                RefreshCompletionReward();
                return;
            }

            SetText(statusText, GetStatusText());
            RefreshSlots(dailyQuestManager.ActiveQuestCount);
            RefreshCompletionReward();
        }

        private void RefreshSlots(int activeCount)
        {
            if (questSlots == null) return;

            for (int i = 0; i < questSlots.Length; i++)
            {
                DailyQuestSlotUI slot = questSlots[i];
                if (slot == null) continue;

                bool isActive = dailyQuestManager != null && i < activeCount;
                slot.gameObject.SetActive(isActive);

                if (isActive)
                    slot.Initialize(dailyQuestManager, i);
            }
        }

        private void RefreshCompletionReward()
        {
            if (dailyQuestManager == null || !dailyQuestManager.HasCompletionRewards)
            {
                SetText(completionRewardText, "");
                if (completionRewardIcon != null)
                    completionRewardIcon.gameObject.SetActive(false);
                SetCompletionButton(false);
                return;
            }

            SetText(completionRewardText, GetCompletionRewardText());
            if (completionRewardIcon != null)
                completionRewardIcon.gameObject.SetActive(true);

            int progress = dailyQuestManager.CompletionCycleProgress;
            int target = dailyQuestManager.CompletionCycleLength;
            SetText(completionProgressText, $"{progress}/{target}");
            RefreshCompletionIndicators(progress);

            bool canClaim = dailyQuestManager.CanClaimCompletionReward;
            SetCompletionButton(canClaim);
            SetText(completionButtonText, GetCompletionButtonText(canClaim));
        }

        private string GetStatusText()
        {
            if (dailyQuestManager.ActiveQuestCount == 0)
                return LocalizationManager.Tr("ui.daily_quests.not_configured", "\u0417\u0430\u0434\u0430\u043d\u0438\u044f \u043d\u0435 \u043d\u0430\u0441\u0442\u0440\u043e\u0435\u043d\u044b");

            if (dailyQuestManager.CanClaimCompletionReward)
                return LocalizationManager.Tr("ui.daily_quests.completion_ready", "\u041d\u0430\u0433\u0440\u0430\u0434\u0430 \u0433\u043e\u0442\u043e\u0432\u0430!");

            if (dailyQuestManager.IsCompletionRewardClaimed)
                return LocalizationManager.Tr("ui.daily_quests.all_rewards_claimed", "\u0412\u0441\u0435 \u043d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0430 \u0441\u0435\u0433\u043e\u0434\u043d\u044f \u043f\u043e\u043b\u0443\u0447\u0435\u043d\u044b");

            return LocalizationManager.Tr("ui.daily_quests.hint", "\u0412\u044b\u043f\u043e\u043b\u043d\u0438 \u0437\u0430\u0434\u0430\u043d\u0438\u044f \u0438 \u0437\u0430\u0431\u0435\u0440\u0438 \u043d\u0430\u0433\u0440\u0430\u0434\u044b");
        }

        private string GetCompletionRewardText()
        {
            return LocalizationManager.Tr(
                "ui.daily_quests.three_day_reward",
                "REWARD EVERY 3 DAYS").ToUpperInvariant();
        }

        private string GetCompletionButtonText(bool canClaim)
        {
            if (canClaim)
            {
                return LocalizationManager.Tr(
                    "ui.button.claim",
                    "CLAIM").ToUpperInvariant();
            }

            if (dailyQuestManager != null && dailyQuestManager.IsCompletionRewardClaimed)
            {
                return LocalizationManager.Tr(
                    "ui.status.counted",
                    "COUNTED").ToUpperInvariant();
            }

            return LocalizationManager.Tr(
                "ui.status.in_progress",
                "IN PROGRESS").ToUpperInvariant();
        }

        private void RefreshCompletionIndicators(int completedDays)
        {
            if (completionDayIndicators == null) return;

            for (int i = 0; i < completionDayIndicators.Length; i++)
            {
                Image indicator = completionDayIndicators[i];
                if (indicator != null)
                    indicator.color = i < completedDays
                        ? CompletedDayColor
                        : pendingIndicatorColor;
            }
        }

        private void SetCompletionButton(bool interactable)
        {
            if (completionRewardButton != null)
                completionRewardButton.interactable = interactable;

            if (completionButtonBackground != null)
                completionButtonBackground.color = interactable
                    ? ReadyButtonColor
                    : neutralSurfaceColor;
        }

        private void CachePaletteColors()
        {
            if (completionButtonBackground != null)
                neutralSurfaceColor = completionButtonBackground.color;

            if (completionDayIndicators == null)
                return;

            for (int i = 0; i < completionDayIndicators.Length; i++)
            {
                if (completionDayIndicators[i] == null)
                    continue;

                pendingIndicatorColor = completionDayIndicators[i].color;
                break;
            }
        }

        private void SetText(TextMeshProUGUI text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
