using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class RewardHubOpenButton : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private Button button;
        [SerializeField] private GameObject notificationDot;

        [Header("Rewards")]
        [SerializeField] private RewardHubWindow rewardHubWindow;
        [SerializeField] private PlaytimeRewardManager playtimeRewardManager;
        [SerializeField] private DailyLoginManager dailyLoginManager;
        [SerializeField] private DailyQuestManager dailyQuestManager;
        [SerializeField] private RewardHubTab fallbackTab = RewardHubTab.Playtime;
        [SerializeField] private bool openFirstClaimableTab = true;

        private int lastRefreshSecond = -1;

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            EnsureReferences();
            Subscribe();
            AddButtonListener();
            RefreshNotification();
        }

        private void OnDisable()
        {
            RemoveButtonListener();
            Unsubscribe();
        }

        private void Update()
        {
            int currentSecond = Mathf.FloorToInt(Time.unscaledTime);
            if (currentSecond == lastRefreshSecond) return;

            lastRefreshSecond = currentSecond;
            RefreshNotification();
        }

        private void OpenWindow()
        {
            EnsureReferences();

            if (rewardHubWindow == null) return;

            if (openFirstClaimableTab && TryGetFirstClaimableTab(out RewardHubTab tab))
            {
                rewardHubWindow.Show(tab);
                return;
            }

            rewardHubWindow.Show(fallbackTab);
        }

        private void RefreshNotification()
        {
            if (notificationDot == null) return;

            notificationDot.SetActive(HasAnyClaimableReward());
        }

        private bool HasAnyClaimableReward()
        {
            return HasClaimablePlaytimeReward() ||
                   HasClaimableDailyReward() ||
                   HasClaimableDailyQuestReward();
        }

        private bool TryGetFirstClaimableTab(out RewardHubTab tab)
        {
            if (HasClaimablePlaytimeReward())
            {
                tab = RewardHubTab.Playtime;
                return true;
            }

            if (HasClaimableDailyReward())
            {
                tab = RewardHubTab.Daily;
                return true;
            }

            if (HasClaimableDailyQuestReward())
            {
                tab = RewardHubTab.Quests;
                return true;
            }

            tab = fallbackTab;
            return false;
        }

        private bool HasClaimablePlaytimeReward()
        {
            return playtimeRewardManager != null && playtimeRewardManager.CanClaimNext;
        }

        private bool HasClaimableDailyReward()
        {
            return dailyLoginManager != null && dailyLoginManager.CanClaimToday;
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

        private void EnsureReferences()
        {
            if (rewardHubWindow == null)
                rewardHubWindow = FindFirstObjectByType<RewardHubWindow>(FindObjectsInactive.Include);

            if (playtimeRewardManager == null)
                playtimeRewardManager = FindFirstObjectByType<PlaytimeRewardManager>();

            if (dailyLoginManager == null)
                dailyLoginManager = FindFirstObjectByType<DailyLoginManager>();

            if (dailyQuestManager == null)
                dailyQuestManager = FindFirstObjectByType<DailyQuestManager>();
        }

        private void Subscribe()
        {
            Unsubscribe();

            if (playtimeRewardManager != null)
                playtimeRewardManager.OnStateChanged += RefreshNotification;

            if (dailyLoginManager != null)
                dailyLoginManager.OnStateChanged += RefreshNotification;

            if (dailyQuestManager != null)
                dailyQuestManager.OnStateChanged += RefreshNotification;
        }

        private void Unsubscribe()
        {
            if (playtimeRewardManager != null)
                playtimeRewardManager.OnStateChanged -= RefreshNotification;

            if (dailyLoginManager != null)
                dailyLoginManager.OnStateChanged -= RefreshNotification;

            if (dailyQuestManager != null)
                dailyQuestManager.OnStateChanged -= RefreshNotification;
        }

        private void AddButtonListener()
        {
            if (button != null)
                button.onClick.AddListener(OpenWindow);
        }

        private void RemoveButtonListener()
        {
            if (button != null)
                button.onClick.RemoveListener(OpenWindow);
        }
    }
}
