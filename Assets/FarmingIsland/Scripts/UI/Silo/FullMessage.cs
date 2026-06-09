using TMPro;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class FullMessage : MonoBehaviour
    {
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private string messageKey = "ui.silo.full";
        [SerializeField] private string fallbackMessage = "The silo is full!";

        private Camera mainCamera;
        private Vector3 displayPosition;

        private void Awake()
        {
            if (messageText == null)
                messageText = GetComponentInChildren<TMP_Text>(true);
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            RefreshText();
        }

        private void Start()
        {
            mainCamera = Camera.main;
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        public void Initialize(Vector3 displayPosition)
        {
            this.displayPosition = displayPosition;
            RefreshText();
        }

        private void LateUpdate()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;

            if (mainCamera != null)
                transform.position = mainCamera.WorldToScreenPoint(displayPosition);
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshText();
        }

        private void RefreshText()
        {
            if (messageText != null)
                messageText.text = LocalizationManager.Tr(messageKey, fallbackMessage);
        }
    }
}
