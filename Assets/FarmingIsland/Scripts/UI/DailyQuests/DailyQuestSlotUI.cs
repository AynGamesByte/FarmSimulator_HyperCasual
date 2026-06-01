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
                SetText(titleText, "Задание недоступно");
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
                return "Получено";

            if (questManager.CanClaimQuestReward(questIndex))
                return "Можно забрать";

            return "В процессе";
        }

        private string GetRewardsText(DailyQuestDefinition definition)
        {
            rewardsBuilder.Clear();

            if (definition == null || definition.Rewards == null || definition.Rewards.Count == 0)
                return "Нет награды";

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

            return rewardsBuilder.Length > 0 ? rewardsBuilder.ToString() : "Нет награды";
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
