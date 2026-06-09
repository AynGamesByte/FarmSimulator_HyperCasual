using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class RewardHubWindow : MonoBehaviour
    {
        [Header("Managers")]
        [SerializeField] private PlaytimeRewardManager playtimeRewardManager;
        [SerializeField] private DailyLoginManager dailyLoginManager;
        [SerializeField] private DailyQuestManager dailyQuestManager;

        [Header("Window")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private Button closeButton;
        [SerializeField] private RewardHubTab defaultTab = RewardHubTab.Playtime;

        [Header("Panels")]
        [SerializeField] private PlaytimeRewardWindow playtimePanel;
        [SerializeField] private DailyLoginWindow dailyPanel;
        [SerializeField] private DailyQuestWindow questsPanel;

        [Header("Tabs")]
        [SerializeField] private RewardHubTabButton playtimeTabButton;
        [SerializeField] private RewardHubTabButton dailyTabButton;
        [SerializeField] private RewardHubTabButton questsTabButton;

        private RewardHubTab currentTab;
        private int lastTimerSecond = -1;

        private void Awake()
        {
            AddButtonListener(closeButton, Hide);
            AddButtonListener(playtimeTabButton != null ? playtimeTabButton.Button : null, ShowPlaytime);
            AddButtonListener(dailyTabButton != null ? dailyTabButton.Button : null, ShowDaily);
            AddButtonListener(questsTabButton != null ? questsTabButton.Button : null, ShowQuests);

            RefreshTabLabels();
        }

        private void Start()
        {
            EnsureManagers();
            Subscribe();
            RefreshNotifications();
            SelectTab(defaultTab);
            Hide();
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
            RemoveButtonListener(closeButton, Hide);
            RemoveButtonListener(playtimeTabButton != null ? playtimeTabButton.Button : null, ShowPlaytime);
            RemoveButtonListener(dailyTabButton != null ? dailyTabButton.Button : null, ShowDaily);
            RemoveButtonListener(questsTabButton != null ? questsTabButton.Button : null, ShowQuests);
            Unsubscribe();
        }

        private void Update()
        {
            int currentSecond = Mathf.FloorToInt(Time.unscaledTime);
            if (currentSecond == lastTimerSecond) return;

            lastTimerSecond = currentSecond;
            RefreshTitle();
        }

        public void Show()
        {
            Show(defaultTab);
        }

        public void Show(RewardHubTab tab)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            EnsureManagers();
            SelectTab(tab);
            RefreshNotifications();
            RefreshTitle();
        }

        public void ShowPlaytime()
        {
            Show(RewardHubTab.Playtime);
        }

        public void ShowDaily()
        {
            Show(RewardHubTab.Daily);
        }

        public void ShowQuests()
        {
            Show(RewardHubTab.Quests);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void SelectTab(RewardHubTab tab)
        {
            currentTab = tab;

            HidePanels();

            switch (currentTab)
            {
                case RewardHubTab.Playtime:
                    if (playtimePanel != null) playtimePanel.Show();
                    break;

                case RewardHubTab.Daily:
                    if (dailyPanel != null) dailyPanel.Show();
                    break;

                case RewardHubTab.Quests:
                    if (questsPanel != null) questsPanel.Show();
                    break;
            }

            RefreshTabSelection();
        }

        private void HidePanels()
        {
            if (playtimePanel != null) playtimePanel.Hide();
            if (dailyPanel != null) dailyPanel.Hide();
            if (questsPanel != null) questsPanel.Hide();
        }

        private void RefreshTabSelection()
        {
            if (playtimeTabButton != null)
                playtimeTabButton.SetSelected(currentTab == RewardHubTab.Playtime);

            if (dailyTabButton != null)
                dailyTabButton.SetSelected(currentTab == RewardHubTab.Daily);

            if (questsTabButton != null)
                questsTabButton.SetSelected(currentTab == RewardHubTab.Quests);
        }

        private void RefreshNotifications()
        {
            if (playtimeTabButton != null)
                playtimeTabButton.SetNotification(playtimeRewardManager != null && playtimeRewardManager.CanClaimNext);

            if (dailyTabButton != null)
                dailyTabButton.SetNotification(dailyLoginManager != null && dailyLoginManager.CanClaimToday);

            if (questsTabButton != null)
                questsTabButton.SetNotification(HasClaimableDailyQuestReward());
        }

        private bool HasClaimableDailyQuestReward()
        {
            if (dailyQuestManager == null || !dailyQuestManager.IsInitialized)
                return false;

            if (dailyQuestManager.CanClaimCompletionReward)
                return true;

            for (int i = 0; i < dailyQuestManager.ActiveQuestCount; i++)
            {
                if (dailyQuestManager.CanClaimQuestReward(i))
                    return true;
            }

            return false;
        }

        private void RefreshTitle()
        {
            if (titleText == null) return;

            titleText.text = LocalizationManager.TrFormat("ui.rewards_hub.title_format", FormatTimeUntilDailyReset());
        }

        private void RefreshTabLabels()
        {
            if (playtimeTabButton != null)
                playtimeTabButton.SetLabel(LocalizationManager.Tr("ui.rewards_hub.tab_playtime", "PLAYTIME"));

            if (dailyTabButton != null)
                dailyTabButton.SetLabel(LocalizationManager.Tr("ui.rewards_hub.tab_daily", "DAILY"));

            if (questsTabButton != null)
                questsTabButton.SetLabel(LocalizationManager.Tr("ui.rewards_hub.tab_quests", "QUESTS"));
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshTabLabels();
            RefreshTitle();
        }

        private string FormatTimeUntilDailyReset()
        {
            DateTime now = DateTime.Now;
            TimeSpan remaining = now.Date.AddDays(1d) - now;

            if (remaining.TotalSeconds <= 0d)
                return "0h 00m";

            return $"{Mathf.FloorToInt((float)remaining.TotalHours)}h {remaining.Minutes:00}m";
        }

        private void EnsureManagers()
        {
            if (playtimeRewardManager == null)
                playtimeRewardManager = FindFirstObjectByType<PlaytimeRewardManager>();

            if (dailyLoginManager == null)
                dailyLoginManager = FindFirstObjectByType<DailyLoginManager>();

            if (dailyQuestManager == null)
                dailyQuestManager = FindFirstObjectByType<DailyQuestManager>();
        }

        private void Subscribe()
        {
            if (playtimeRewardManager != null)
                playtimeRewardManager.OnStateChanged += RefreshNotifications;

            if (dailyLoginManager != null)
                dailyLoginManager.OnStateChanged += RefreshNotifications;

            if (dailyQuestManager != null)
                dailyQuestManager.OnStateChanged += RefreshNotifications;
        }

        private void Unsubscribe()
        {
            if (playtimeRewardManager != null)
                playtimeRewardManager.OnStateChanged -= RefreshNotifications;

            if (dailyLoginManager != null)
                dailyLoginManager.OnStateChanged -= RefreshNotifications;

            if (dailyQuestManager != null)
                dailyQuestManager.OnStateChanged -= RefreshNotifications;
        }

        private void AddButtonListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
                button.onClick.AddListener(action);
        }

        private void RemoveButtonListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
                button.onClick.RemoveListener(action);
        }
    }
}
