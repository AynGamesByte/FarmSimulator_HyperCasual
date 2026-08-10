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
        [SerializeField] private Button closeButton;

        private void Awake()
        {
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
            Button targetCompletionButton)
        {
            if (completionRewardButton != null)
                completionRewardButton.onClick.RemoveListener(
                    ClaimCompletionReward);

            dailyQuestManager = manager;
            questSlots = targetQuestSlots;
            completionRewardText = targetCompletionText;
            completionRewardIcon = targetCompletionIcon;
            completionRewardButton = targetCompletionButton;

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
            SetCompletionButton(dailyQuestManager.CanClaimCompletionReward);
        }

        private string GetStatusText()
        {
            if (dailyQuestManager.ActiveQuestCount == 0)
                return LocalizationManager.Tr("ui.daily_quests.not_configured", "\u0417\u0430\u0434\u0430\u043d\u0438\u044f \u043d\u0435 \u043d\u0430\u0441\u0442\u0440\u043e\u0435\u043d\u044b");

            if (dailyQuestManager.CanClaimCompletionReward)
                return LocalizationManager.Tr("ui.daily_quests.all_completed", "\u0412\u0441\u0435 \u0437\u0430\u0434\u0430\u043d\u0438\u044f \u0432\u044b\u043f\u043e\u043b\u043d\u0435\u043d\u044b");

            if (dailyQuestManager.IsCompletionRewardClaimed)
                return LocalizationManager.Tr("ui.daily_quests.all_rewards_claimed", "\u0412\u0441\u0435 \u043d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0430 \u0441\u0435\u0433\u043e\u0434\u043d\u044f \u043f\u043e\u043b\u0443\u0447\u0435\u043d\u044b");

            return LocalizationManager.Tr("ui.daily_quests.hint", "\u0412\u044b\u043f\u043e\u043b\u043d\u0438 \u0437\u0430\u0434\u0430\u043d\u0438\u044f \u0438 \u0437\u0430\u0431\u0435\u0440\u0438 \u043d\u0430\u0433\u0440\u0430\u0434\u044b");
        }

        private string GetCompletionRewardText()
        {
            return LocalizationManager.CurrentLanguage == GameLanguage.Russian
                ? "\u0411\u043e\u043d\u0443\u0441 \u0437\u0430 \u0432\u0441\u0435 \u0437\u0430\u0434\u0430\u043d\u0438\u044f: \u0421\u0435\u043a\u0440\u0435\u0442\u043d\u0430\u044f \u043d\u0430\u0433\u0440\u0430\u0434\u0430"
                : "All tasks bonus: Mystery reward";
        }

        private void SetCompletionButton(bool interactable)
        {
            if (completionRewardButton != null)
                completionRewardButton.interactable = interactable;
        }

        private void SetText(TextMeshProUGUI text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
