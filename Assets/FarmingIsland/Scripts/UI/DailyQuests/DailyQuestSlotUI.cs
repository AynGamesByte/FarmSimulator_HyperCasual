using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class DailyQuestSlotUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private TextMeshProUGUI rewardsText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private Button claimButton;

        private readonly StringBuilder rewardsBuilder = new StringBuilder(64);
        private DailyQuestManager questManager;
        private int questIndex = -1;

        private void Awake()
        {
            if (claimButton != null)
                claimButton.onClick.AddListener(ClaimReward);
        }

        private void OnDestroy()
        {
            if (claimButton != null)
                claimButton.onClick.RemoveListener(ClaimReward);
        }

        public void Initialize(DailyQuestManager manager, int index)
        {
            questManager = manager;
            questIndex = index;
            Refresh();
        }

        public void Refresh()
        {
            if (questManager == null || questIndex < 0)
            {
                SetClaimButton(false);
                return;
            }

            DailyQuestDefinition definition = questManager.GetDefinition(questIndex);
            DailyQuestSaveData questData = questManager.GetQuestData(questIndex);
            if (definition == null || questData == null)
            {
                SetText(titleText, LocalizationManager.Tr("ui.daily_quests.quest_unavailable", "\u0417\u0430\u0434\u0430\u043d\u0438\u0435 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u043e"));
                SetText(progressText, "");
                SetText(rewardsText, "");
                SetText(statusText, "");
                SetProgress(0f);
                SetClaimButton(false);
                return;
            }

            SetText(titleText, definition.Title);
            SetText(progressText, $"{questData.CurrentProgress}/{definition.TargetAmount}");
            SetText(rewardsText, GetRewardsText(definition));
            SetText(statusText, GetStatusText(questData));
            SetProgress(definition.TargetAmount > 0 ? (float)questData.CurrentProgress / definition.TargetAmount : 1f);
            SetClaimButton(questManager.CanClaimQuestReward(questIndex));
        }

        private void ClaimReward()
        {
            if (questManager == null || questIndex < 0) return;

            questManager.TryClaimQuestReward(questIndex);
        }

        private string GetStatusText(DailyQuestSaveData questData)
        {
            if (questData.RewardClaimed)
                return LocalizationManager.Tr("ui.status.claimed", "\u041f\u043e\u043b\u0443\u0447\u0435\u043d\u043e");

            if (questManager.CanClaimQuestReward(questIndex))
                return LocalizationManager.Tr("ui.status.can_claim", "\u041c\u043e\u0436\u043d\u043e \u0437\u0430\u0431\u0440\u0430\u0442\u044c");

            return LocalizationManager.Tr("ui.status.in_progress", "\u0412 \u043f\u0440\u043e\u0446\u0435\u0441\u0441\u0435");
        }

        private string GetRewardsText(DailyQuestDefinition definition)
        {
            rewardsBuilder.Clear();

            if (definition == null || definition.Rewards == null || definition.Rewards.Count == 0)
                return LocalizationManager.Tr("ui.status.no_reward", "\u041d\u0435\u0442 \u043d\u0430\u0433\u0440\u0430\u0434\u044b");

            for (int i = 0; i < definition.Rewards.Count; i++)
            {
                RewardData reward = definition.Rewards[i];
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

        private void SetProgress(float value)
        {
            if (progressSlider != null)
                progressSlider.value = Mathf.Clamp01(value);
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
