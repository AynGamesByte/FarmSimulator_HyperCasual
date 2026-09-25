using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#if !UNITY_EDITOR && UNITY_WEBGL
using GamePush;
#endif

namespace CryingSnow.FarmingIsland
{
    public class LocalizationManager : MonoBehaviour
    {
        private const string LanguagePrefsKey = "FarmingIsland.Language";

        public static LocalizationManager Instance { get; private set; }
        public static event Action<GameLanguage> LanguageChanged;

        [SerializeField] private LocalizationTable table;
        [SerializeField] private GameLanguage defaultLanguage = GameLanguage.English;
        [SerializeField] private bool useSystemLanguageOnFirstLaunch = true;
        [SerializeField] private TMP_FontAsset russianTmpFont;
        [SerializeField] private TMP_FontAsset englishTmpFont;
        [SerializeField] private Font russianLegacyFont;
        [SerializeField] private Font englishLegacyFont;

        private GameLanguage currentLanguage;
        private bool hasSavedLanguage;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static readonly HashSet<string> ReportedMissingKeys =
            new HashSet<string>(StringComparer.Ordinal);
#endif

        public static GameLanguage CurrentLanguage => Instance != null
            ? Instance.currentLanguage
            : GetSavedOrDefaultLanguage();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            hasSavedLanguage = TryGetSavedLanguage(out _);
            currentLanguage = LoadLanguage();
            LanguageChanged?.Invoke(currentLanguage);
        }

        private void OnEnable()
        {
#if !UNITY_EDITOR && UNITY_WEBGL
            GP_Init.OnReady += ApplyGamePushLanguageOnFirstLaunch;
            if (GP_Init.isReady)
                ApplyGamePushLanguageOnFirstLaunch();
#endif
        }

        private void OnDisable()
        {
#if !UNITY_EDITOR && UNITY_WEBGL
            GP_Init.OnReady -= ApplyGamePushLanguageOnFirstLaunch;
#endif
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void SetRussian()
        {
            SetLanguage(GameLanguage.Russian);
        }

        public void SetEnglish()
        {
            SetLanguage(GameLanguage.English);
        }

        public void SetLanguage(GameLanguage language)
        {
            bool changed = currentLanguage != language;

            currentLanguage = language;
            hasSavedLanguage = true;
            PlayerPrefs.SetString(LanguagePrefsKey, language.ToString());
            PlayerPrefs.Save();

            if (changed)
                LanguageChanged?.Invoke(currentLanguage);
        }

        public string Get(string key, string fallback = null)
        {
            if (string.IsNullOrWhiteSpace(key))
                return fallback ?? string.Empty;

            if (table != null && table.TryGet(key, currentLanguage, out string tableValue))
                return tableValue;

            if (LocalizationDefaults.TryGet(key, currentLanguage, out string builtinValue))
                return builtinValue;

            ReportMissingKey(key);
            return fallback ?? key;
        }

        public string Format(string key, params object[] args)
        {
            string format = Get(key, key);
            if (args == null || args.Length == 0)
                return format;

            try
            {
                return string.Format(format, args);
            }
            catch (FormatException)
            {
                return format;
            }
        }

        public TMP_FontAsset GetCurrentTmpFont()
        {
            return currentLanguage == GameLanguage.Russian ? russianTmpFont : englishTmpFont;
        }

        public Font GetCurrentLegacyFont()
        {
            return currentLanguage == GameLanguage.Russian ? russianLegacyFont : englishLegacyFont;
        }

        public static string Tr(string key, string fallback = null)
        {
            if (Instance != null)
                return Instance.Get(key, fallback);

            GameLanguage language = GetSavedOrDefaultLanguage();
            if (LocalizationDefaults.TryGet(key, language, out string builtinValue))
                return builtinValue;

            ReportMissingKey(key);
            return fallback ?? key ?? string.Empty;
        }

        public static string Select(
            string russian,
            string english,
            string fallback = null)
        {
            string value = CurrentLanguage == GameLanguage.Russian
                ? russian
                : english;
            if (!string.IsNullOrEmpty(value))
                return value;

            value = CurrentLanguage == GameLanguage.Russian
                ? english
                : russian;
            return string.IsNullOrEmpty(value) ? fallback ?? string.Empty : value;
        }

        public static string TrFormat(string key, params object[] args)
        {
            if (Instance != null)
                return Instance.Format(key, args);

            string format = Tr(key, key);
            if (args == null || args.Length == 0)
                return format;

            try
            {
                return string.Format(format, args);
            }
            catch (FormatException)
            {
                return format;
            }
        }

        public static void ApplyCurrentFont(TMP_Text text)
        {
            if (text == null || Instance == null)
                return;

            TMP_FontAsset targetFont = Instance.GetCurrentTmpFont();
            if (targetFont != null && text.font != targetFont)
                text.font = targetFont;
        }

        public static void ApplyCurrentFont(Text text)
        {
            if (text == null || Instance == null)
                return;

            Font targetFont = Instance.GetCurrentLegacyFont();
            if (targetFont != null && text.font != targetFont)
                text.font = targetFont;
        }

        public static string NormalizeKey(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            StringBuilder builder = new StringBuilder(raw.Length);
            bool lastSeparator = false;

            for (int i = 0; i < raw.Length; i++)
            {
                char current = char.ToLowerInvariant(raw[i]);

                if ((current >= 'a' && current <= 'z') || (current >= '0' && current <= '9'))
                {
                    builder.Append(current);
                    lastSeparator = false;
                    continue;
                }

                if (!lastSeparator)
                {
                    builder.Append('_');
                    lastSeparator = true;
                }
            }

            return builder.ToString().Trim('_');
        }

        private GameLanguage LoadLanguage()
        {
            if (TryGetSavedLanguage(out GameLanguage savedLanguage))
                return savedLanguage;

            if (useSystemLanguageOnFirstLaunch)
                return ResolveSystemLanguage(Application.systemLanguage);

            return defaultLanguage;
        }

        private static GameLanguage GetSavedOrDefaultLanguage()
        {
            if (TryGetSavedLanguage(out GameLanguage savedLanguage))
                return savedLanguage;

            return ResolveSystemLanguage(Application.systemLanguage);
        }

        private static bool TryGetSavedLanguage(out GameLanguage language)
        {
            language = GameLanguage.English;
            if (!PlayerPrefs.HasKey(LanguagePrefsKey))
                return false;

            string savedValue = PlayerPrefs.GetString(LanguagePrefsKey);
            return Enum.TryParse(savedValue, true, out language)
                && Enum.IsDefined(typeof(GameLanguage), language);
        }

        private static GameLanguage ResolveSystemLanguage(SystemLanguage language)
        {
            return language == SystemLanguage.Russian
                ? GameLanguage.Russian
                : GameLanguage.English;
        }

#if !UNITY_EDITOR && UNITY_WEBGL
        private void ApplyGamePushLanguageOnFirstLaunch()
        {
            if (hasSavedLanguage || !useSystemLanguageOnFirstLaunch)
                return;

            GameLanguage platformLanguage = GP_Language.Current() == Language.Russian
                ? GameLanguage.Russian
                : GameLanguage.English;
            if (currentLanguage == platformLanguage)
                return;

            currentLanguage = platformLanguage;
            LanguageChanged?.Invoke(currentLanguage);
        }
#endif

        private static void ReportMissingKey(string key)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!string.IsNullOrWhiteSpace(key) && ReportedMissingKeys.Add(key))
            {
                Debug.LogWarning(
                    $"Missing localization key '{key}'. Add it to LocalizationDefaults " +
                    "or the LocalizationTable assigned to LocalizationManager.");
            }
#endif
        }
    }
}
