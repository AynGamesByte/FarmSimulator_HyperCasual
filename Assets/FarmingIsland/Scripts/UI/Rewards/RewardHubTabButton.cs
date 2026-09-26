using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class RewardHubTabButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TextMeshProUGUI labelText;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private GameObject notificationDot;
        [SerializeField] private Color selectedColor = new Color(0.28f, 0.28f, 0.32f, 1f);
        [SerializeField] private Color normalColor = new Color(0.04f, 0.04f, 0.05f, 1f);

        public Button Button => button != null ? button : GetComponent<Button>();

        private void Awake()
        {
            if (backgroundImage == null)
                return;

            normalColor = backgroundImage.color;
            selectedColor = backgroundImage.color;
        }

        public void SetUiReferences(
            Button targetButton,
            TextMeshProUGUI targetLabel,
            Image targetBackground,
            GameObject targetNotification,
            Color selected,
            Color normal)
        {
            button = targetButton;
            labelText = targetLabel;
            backgroundImage = targetBackground;
            notificationDot = targetNotification;
            selectedColor = selected;
            normalColor = normal;
        }

        public void SetSelected(bool selected)
        {
            if (backgroundImage != null)
                backgroundImage.color = selected ? selectedColor : normalColor;
        }

        public void SetNotification(bool visible)
        {
            if (notificationDot != null)
                notificationDot.SetActive(visible);
        }

        public void SetLabel(string value)
        {
            if (labelText != null)
                labelText.text = value;
        }
    }
}
