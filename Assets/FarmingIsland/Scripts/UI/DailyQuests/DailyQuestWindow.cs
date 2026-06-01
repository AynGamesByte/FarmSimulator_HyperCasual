using System.Text;
using System.Collections.Generic;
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
        [SerializeField] private Button completionRewardButton;
        [SerializeField] private Button closeButton;

        private readonly StringBuilder rewardsBuilder = new StringBuilder(64);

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

        private void OnDestroy()
        {
            if (completionRewardButton != null)
                completionRewardButton.onClick.RemoveListener(ClaimCompletionReward);

            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);

            Unsubscribe();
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
            SetText(titleText, "Ежедневные задания");

            if (dailyQuestManager == null || !dailyQuestManager.IsInitialized)
            {
                SetText(statusText, "Задания пока недоступны");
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
                SetCompletionButton(false);
                return;
            }

            SetText(completionRewardText, GetCompletionRewardText());
            SetCompletionButton(dailyQuestManager.CanClaimCompletionReward);
        }

        private string GetStatusText()
        {
            if (dailyQuestManager.ActiveQuestCount == 0)
                return "Задания не настроены";

            if (dailyQuestManager.CanClaimCompletionReward)
                return "Все задания выполнены";

            if (dailyQuestManager.IsCompletionRewardClaimed)
                return "Все награды на сегодня получены";

            return "Выполни задания и забери награды";
        }

        private string GetCompletionRewardText()
        {
            rewardsBuilder.Clear();
            rewardsBuilder.Append("Бонус за все задания: ");

            IReadOnlyList<RewardData> rewards = dailyQuestManager.CompletionRewards;
            if (rewards == null || rewards.Count == 0)
                return "";

            for (int i = 0; i < rewards.Count; i++)
            {
                RewardData reward = rewards[i];
                if (reward == null || !reward.IsValid) continue;

                string rewardText = RewardText.Format(reward);
                if (string.IsNullOrEmpty(rewardText)) continue;

                if (rewardsBuilder.Length > "Бонус за все задания: ".Length)
                    rewardsBuilder.Append(", ");

                rewardsBuilder.Append(rewardText);
            }

            return rewardsBuilder.ToString();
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
