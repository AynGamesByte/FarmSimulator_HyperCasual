using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class ChestOpenWindow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI rewardsText;
        [SerializeField] private Button closeButton;

        private readonly StringBuilder rewardsBuilder = new StringBuilder(96);

        private void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);
        }

        public void Show(ChestData chest, IReadOnlyList<RewardData> rewards)
        {
            gameObject.SetActive(true);

            SetText(titleText, chest != null ? chest.DisplayName : "Сундук");
            SetText(rewardsText, GetRewardsText(rewards));
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private string GetRewardsText(IReadOnlyList<RewardData> rewards)
        {
            rewardsBuilder.Clear();

            if (rewards == null || rewards.Count == 0)
                return "Нет награды";

            for (int i = 0; i < rewards.Count; i++)
            {
                string rewardText = RewardText.Format(rewards[i]);
                if (string.IsNullOrEmpty(rewardText)) continue;

                if (rewardsBuilder.Length > 0)
                    rewardsBuilder.AppendLine();

                rewardsBuilder.Append(rewardText);
            }

            return rewardsBuilder.Length > 0 ? rewardsBuilder.ToString() : "Нет награды";
        }

        private void SetText(TextMeshProUGUI text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
