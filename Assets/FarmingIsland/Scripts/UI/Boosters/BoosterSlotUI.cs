using TMPro;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class BoosterSlotUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI multiplierText;
        [SerializeField] private TextMeshProUGUI timerText;

        public void Show(ActiveBoosterData booster)
        {
            if (booster == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            SetText(nameText, BoosterText.GetName(booster.Type));
            SetText(multiplierText, BoosterText.FormatMultiplier(booster.Multiplier));
            SetText(timerText, BoosterText.FormatDuration(booster.RemainingSeconds));
        }

        private void SetText(TextMeshProUGUI text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
