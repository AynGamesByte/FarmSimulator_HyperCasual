using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public sealed class PerkWindowOpenButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private PerkWindow perkWindow;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private GameObject pointsBadge;
        [SerializeField] private TMP_Text pointsText;

        private PerkManager subscribedManager;

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();

            if (labelText == null)
            {
                Transform label = transform.Find("Label");
                if (label != null)
                    labelText = label.GetComponent<TMP_Text>();
            }

            if (labelText != null)
                labelText.overflowMode = TextOverflowModes.Truncate;
            if (pointsText != null)
                pointsText.overflowMode = TextOverflowModes.Truncate;
        }

        private void OnEnable()
        {
            if (button != null)
                button.onClick.AddListener(OpenWindow);

            LocalizationManager.LanguageChanged += HandleLanguageChanged;
            Subscribe();
            RefreshLabel();
            RefreshBadge();
        }

        private void OnDisable()
        {
            if (button != null)
                button.onClick.RemoveListener(OpenWindow);

            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
            Unsubscribe();
        }

        public void SetWindow(PerkWindow window)
        {
            perkWindow = window;
        }

        public void Configure(
            Button configuredButton,
            TMP_Text configuredLabel,
            GameObject configuredBadge,
            TMP_Text configuredPointsText)
        {
            button = configuredButton;
            labelText = configuredLabel;
            pointsBadge = configuredBadge;
            pointsText = configuredPointsText;
        }

        private void OpenWindow()
        {
            if (perkWindow == null)
            {
                perkWindow = FindFirstObjectByType<PerkWindow>(
                    FindObjectsInactive.Include);
            }

            if (perkWindow != null)
                perkWindow.Show();
        }

        private void Subscribe()
        {
            PerkManager manager = PerkManager.Instance;
            if (subscribedManager == manager)
                return;

            Unsubscribe();
            subscribedManager = manager;
            if (subscribedManager != null)
                subscribedManager.PerkPointsChanged += HandlePointsChanged;
        }

        private void Unsubscribe()
        {
            if (subscribedManager != null)
                subscribedManager.PerkPointsChanged -= HandlePointsChanged;

            subscribedManager = null;
        }

        private void HandlePointsChanged(int _)
        {
            RefreshBadge();
        }

        private void RefreshBadge()
        {
            int points = PerkManager.Instance != null
                ? PerkManager.Instance.AvailablePoints
                : 0;

            if (pointsBadge != null)
                pointsBadge.SetActive(points > 0);
            if (pointsText != null)
                pointsText.text = points.ToString();
        }

        private void RefreshLabel()
        {
            if (labelText == null)
            {
                Transform label = transform.Find("Label");
                if (label != null)
                    labelText = label.GetComponent<TMP_Text>();
            }

            if (labelText != null)
            {
                labelText.text = PerkUiFormatting.Localized(
                    "ПЕРКИ",
                    "PERKS");
            }
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshLabel();
        }
    }
}
