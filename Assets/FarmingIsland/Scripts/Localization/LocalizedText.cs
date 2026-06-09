using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    [DisallowMultipleComponent]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key;
        [SerializeField, TextArea] private string fallbackText;
        [SerializeField] private TMP_Text tmpText;
        [SerializeField] private Text legacyText;

        private void Awake()
        {
            if (tmpText == null)
                tmpText = GetComponent<TMP_Text>();

            if (legacyText == null)
                legacyText = GetComponent<Text>();

            if (string.IsNullOrEmpty(fallbackText))
                fallbackText = GetCurrentText();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            Apply();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        public void SetKey(string value, bool applyNow = true)
        {
            key = value;
            if (applyNow)
                Apply();
        }

        public void Apply()
        {
            string value = LocalizationManager.Tr(key, fallbackText);

            LocalizationManager.ApplyCurrentFont(tmpText);
            LocalizationManager.ApplyCurrentFont(legacyText);

            if (tmpText != null)
                tmpText.text = value;

            if (legacyText != null)
                legacyText.text = value;
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            Apply();
        }

        private string GetCurrentText()
        {
            if (tmpText != null)
                return tmpText.text;

            return legacyText != null ? legacyText.text : string.Empty;
        }
    }
}
