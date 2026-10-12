using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR || UNITY_WEBGL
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
        [SerializeField] private TMP_FontAsset russianTmpFont;
        [SerializeField] private TMP_FontAsset englishTmpFont;
        [SerializeField] private Font russianLegacyFont;
        [SerializeField] private Font englishLegacyFont;

        private GameLanguage currentLanguage;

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
            currentLanguage = LoadLanguage();
            LanguageChanged?.Invoke(currentLanguage);
        }

        private void OnEnable()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.Loaded += ApplySavedLanguage;
#if UNITY_EDITOR || UNITY_WEBGL
            GP_Init.OnReady += ApplyGamePushLanguage;
            GP_Language.OnChangeLanguage += OnGamePushLanguageChanged;
            if (GP_Init.isReady)
                ApplyGamePushLanguage();
#endif
        }

        private void OnDisable()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.Loaded -= ApplySavedLanguage;
#if UNITY_EDITOR || UNITY_WEBGL
            GP_Init.OnReady -= ApplyGamePushLanguage;
            GP_Language.OnChangeLanguage -= OnGamePushLanguageChanged;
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
            SaveManager.Settings.Language = language.ToString();
            SaveManager.Instance?.MarkDirty();

            if (changed)
                LanguageChanged?.Invoke(currentLanguage);

#if UNITY_EDITOR || UNITY_WEBGL
            if (GP_Init.isReady)
                GP_Language.Change(language == GameLanguage.Russian
                    ? Language.Russian
                    : Language.English);
#endif
        }

        public string Get(string key, string fallback = null)
        {
            if (string.IsNullOrWhiteSpace(key))
                return SafeFallback(fallback, string.Empty, currentLanguage);

            if (table != null && table.TryGet(key, currentLanguage, out string tableValue))
                return tableValue;

            if (LocalizationDefaults.TryGet(key, currentLanguage, out string builtinValue))
                return builtinValue;

            ReportMissingKey(key);
            return SafeFallback(fallback, key, currentLanguage);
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
            return SafeFallback(fallback, key ?? string.Empty, language);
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

            if (CurrentLanguage == GameLanguage.Russian && !string.IsNullOrEmpty(english))
                return english;

            return SafeFallback(fallback, string.Empty, CurrentLanguage);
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

            return GameLanguage.English;
        }

        private void ApplySavedLanguage()
        {
            currentLanguage = LoadLanguage();
            LanguageChanged?.Invoke(currentLanguage);
#if UNITY_EDITOR || UNITY_WEBGL
            ApplyGamePushLanguage();
#endif
        }

        private static GameLanguage GetSavedOrDefaultLanguage()
        {
            if (TryGetSavedLanguage(out GameLanguage savedLanguage))
                return savedLanguage;

            return GameLanguage.English;
        }

        private static bool TryGetSavedLanguage(out GameLanguage language)
        {
            language = GameLanguage.English;
            string savedValue = SaveManager.Settings.Language;
            return Enum.TryParse(savedValue, true, out language)
                && Enum.IsDefined(typeof(GameLanguage), language);
        }

        private static string SafeFallback(string fallback, string key, GameLanguage language)
        {
            if (string.IsNullOrEmpty(fallback))
                return key;

            if (language == GameLanguage.English)
            {
                for (int i = 0; i < fallback.Length; i++)
                {
                    if (fallback[i] >= '\u0400' && fallback[i] <= '\u052F')
                        return key;
                }
            }

            return fallback;
        }

#if UNITY_EDITOR || UNITY_WEBGL
        private void ApplyGamePushLanguage()
        {
            if (!TryGetSavedLanguage(out _))
                OnGamePushLanguageChanged(GP_Language.Current());
        }

        private void OnGamePushLanguageChanged(Language language)
        {
            GameLanguage platformLanguage = language == Language.Russian
                ? GameLanguage.Russian
                : GameLanguage.English;
            if (currentLanguage == platformLanguage)
                return;

            currentLanguage = platformLanguage;
            if (SaveManager.Instance != null && SaveManager.Instance.IsDataLoaded)
            {
                SaveManager.Settings.Language = platformLanguage.ToString();
                SaveManager.Instance.MarkDirty();
            }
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
