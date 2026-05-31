using TMPro;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class DiamondDisplay : MonoBehaviour
    {
        private TextMeshProUGUI displayText;

        private void Awake()
        {
            displayText = GetComponent<TextMeshProUGUI>();
        }

        private void Start()
        {
            if (IslandManager.Instance == null) return;

            IslandManager.Instance.OnDiamondsChanged += UpdateDisplay;
            UpdateDisplay(IslandManager.Instance.Diamonds);
        }

        private void OnDestroy()
        {
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnDiamondsChanged -= UpdateDisplay;
        }

        private void UpdateDisplay(int diamonds)
        {
            displayText.text = diamonds.ToAbbreviatedString();
        }
    }
}
