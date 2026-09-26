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
        [SerializeField] private Image actionIcon;
        [SerializeField] private Image rewardIcon;
        [SerializeField] private Image claimBackground;

        [Header("Reward icons")]
        [SerializeField] private Sprite coinIcon;
        [SerializeField] private Sprite diamondIcon;
        [SerializeField] private Sprite fallbackIcon;

        private DailyQuestManager questManager;
        private int questIndex = -1;
        private Color neutralSurfaceColor = new Color32(91, 87, 101, 255);

        private void Awake()
        {
            CachePaletteColor();
            BindClaimButton();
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

        public void SetUiReferences(
            TextMeshProUGUI targetTitle,
            TextMeshProUGUI targetProgress,
            TextMeshProUGUI targetRewardAmount,
            TextMeshProUGUI targetStatus,
            Slider targetProgressSlider,
            Button targetClaimButton,
            Image targetActionIcon,
            Image targetRewardIcon,
            Image targetClaimBackground,
            Sprite coins,
            Sprite diamonds,
            Sprite fallback)
        {
            if (claimButton != null)
                claimButton.onClick.RemoveListener(ClaimReward);

            titleText = targetTitle;
            progressText = targetProgress;
            rewardsText = targetRewardAmount;
            statusText = targetStatus;
            progressSlider = targetProgressSlider;
            claimButton = targetClaimButton;
            actionIcon = targetActionIcon;
            rewardIcon = targetRewardIcon;
            claimBackground = targetClaimBackground;
            coinIcon = coins;
            diamondIcon = diamonds;
            fallbackIcon = fallback;

            CachePaletteColor();
            BindClaimButton();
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

            int targetAmount = questManager.GetTargetAmount(questIndex);
            SetText(titleText, questManager.GetQuestTitle(questIndex));
            SetText(progressText, $"{questData.CurrentProgress}/{targetAmount}");
            SetText(rewardsText, "");
            SetRewardIcon(null);
            SetActionIcon(GetActionIcon(definition));
            SetText(statusText, GetStatusText(questData));
            SetProgress(targetAmount > 0 ? (float)questData.CurrentProgress / targetAmount : 1f);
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
            {
                return LocalizationManager.Tr(
                    "ui.status.claimed",
                    "CLAIMED").ToUpperInvariant();
            }

            if (questManager.CanClaimQuestReward(questIndex))
            {
                return LocalizationManager.Tr(
                    "ui.button.claim",
                    "CLAIM").ToUpperInvariant();
            }

            return LocalizationManager.Tr(
                "ui.status.in_progress",
                "IN PROGRESS").ToUpperInvariant();
        }

        private string GetRewardsText(DailyQuestDefinition definition)
        {
            RewardData reward = GetFirstReward(definition);
            if (reward == null)
                return "";

            switch (reward.Type)
            {
                case RewardType.Coins:
                case RewardType.Diamonds:
                case RewardType.Item:
                case RewardType.Experience:
                    return reward.Amount.ToAbbreviatedString();

                case RewardType.CosmeticItem:
                    return "x1";

                default:
                    return "";
            }
        }

        private Sprite GetRewardIcon(DailyQuestDefinition definition)
        {
            RewardData reward = GetFirstReward(definition);
            if (reward == null)
                return fallbackIcon;

            switch (reward.Type)
            {
                case RewardType.Coins:
                    return coinIcon != null ? coinIcon : fallbackIcon;

                case RewardType.Diamonds:
                    return diamondIcon != null ? diamondIcon : fallbackIcon;

                case RewardType.Item:
                    return reward.Item != null && reward.Item.Icon != null
                        ? reward.Item.Icon
                        : fallbackIcon;

                default:
                    return fallbackIcon;
            }
        }

        private Sprite GetActionIcon(DailyQuestDefinition definition)
        {
            if (definition == null)
                return fallbackIcon;

            if (!string.IsNullOrWhiteSpace(definition.ItemId))
            {
                ItemData item = ItemDatabase.GetItemDataById(definition.ItemId);
                if (item != null && item.Icon != null)
                    return item.Icon;
            }

            switch (definition.ProgressType)
            {
                case QuestType.EarnCoins:
                case QuestType.SellItem:
                    return coinIcon != null ? coinIcon : fallbackIcon;

                default:
                    return fallbackIcon;
            }
        }

        private static RewardData GetFirstReward(DailyQuestDefinition definition)
        {
            if (definition == null || definition.Rewards == null)
                return null;

            for (int i = 0; i < definition.Rewards.Count; i++)
            {
                RewardData reward = definition.Rewards[i];
                if (reward != null && reward.IsValid)
                    return reward;
            }

            return null;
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

            if (claimBackground != null)
            {
                claimBackground.color = interactable
                    ? new Color32(52, 190, 80, 255)
                    : neutralSurfaceColor;
            }
        }

        private void CachePaletteColor()
        {
            if (claimBackground != null)
                neutralSurfaceColor = claimBackground.color;
        }

        private void SetRewardIcon(Sprite sprite)
        {
            if (rewardIcon == null)
                return;

            rewardIcon.sprite = sprite;
            rewardIcon.enabled = sprite != null;
        }

        private void SetActionIcon(Sprite sprite)
        {
            if (actionIcon == null)
                return;

            actionIcon.sprite = sprite;
            actionIcon.enabled = sprite != null;
        }

        private void BindClaimButton()
        {
            if (claimButton == null)
                return;

            claimButton.onClick.RemoveListener(ClaimReward);
            claimButton.onClick.AddListener(ClaimReward);
        }

        private void SetText(TextMeshProUGUI text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
