using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class QuestHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private Image progressFill;

        public RectTransform RewardFlySource
        {
            get
            {
                if (rewardText != null && rewardText.transform is RectTransform rewardRect)
                    return rewardRect;

                return transform as RectTransform;
            }
        }

        public void Show(QuestStep quest, int progress)
        {
            gameObject.SetActive(quest != null);
            if (quest == null) return;

            titleText.text = quest.Title;
            progressText.text = $"{Mathf.Min(progress, quest.TargetAmount)} / {quest.TargetAmount}";

            if (rewardText != null)
                rewardText.text = quest.RewardCoins > 0 ? $"+{quest.RewardCoins}" : "";

            if (progressFill != null)
                progressFill.fillAmount = Mathf.Clamp01((float)progress / quest.TargetAmount);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
