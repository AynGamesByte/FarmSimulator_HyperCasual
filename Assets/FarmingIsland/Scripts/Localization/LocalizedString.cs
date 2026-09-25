using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public struct LocalizedString
    {
        [SerializeField] private string key;
        [SerializeField, TextArea] private string russian;
        [SerializeField, TextArea] private string english;

        public string Key => key;
        public string Russian => russian;
        public string English => english;

        public string Get(string fallback = null)
        {
            if (!string.IsNullOrWhiteSpace(key))
                return LocalizationManager.Tr(key, GetLocalFallback(fallback));

            string localFallback = GetLocalFallback(fallback);
            return string.IsNullOrEmpty(localFallback) ? string.Empty : localFallback;
        }

        public bool HasValue()
        {
            return !string.IsNullOrWhiteSpace(key)
                || !string.IsNullOrWhiteSpace(russian)
                || !string.IsNullOrWhiteSpace(english);
        }

        private string GetLocalFallback(string fallback)
        {
            return LocalizationManager.Select(russian, english, fallback);
        }
    }
}
