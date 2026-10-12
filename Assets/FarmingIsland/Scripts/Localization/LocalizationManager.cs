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
            : GetPlatformOrDefaultLanguage();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            currentLanguage = GetPlatformOrDefaultLanguage();
            LanguageChanged?.Invoke(currentLanguage);
        }

        private void OnEnable()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.Loaded += ApplyLoadedLanguage;
#if UNITY_EDITOR || UNITY_WEBGL
            GP_Init.OnReady += ApplyGamePushLanguage;
            GP_Language.OnChangeLanguage += OnGamePushLanguageChanged;
            if (GP_Init.isReady)
                ApplyGamePushLanguage();
#endif
        }

        private void OnDisable()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.Loaded -= ApplyLoadedLanguage;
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
            language = language == GameLanguage.Russian ? GameLanguage.Russian : GameLanguage.English;
            ApplyLanguage(language);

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

            GameLanguage language = GetPlatformOrDefaultLanguage();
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

        private void ApplyLoadedLanguage()
        {
            ApplyLanguage(GetPlatformOrDefaultLanguage());
        }

        private static GameLanguage GetPlatformOrDefaultLanguage()
        {
#if UNITY_EDITOR || UNITY_WEBGL
            if (GP_Init.isReady)
                return string.Equals(GP_Language.CurrentISO(), "ru", StringComparison.OrdinalIgnoreCase)
                    ? GameLanguage.Russian
                    : GameLanguage.English;
#endif
            return GameLanguage.English;
        }

        private void ApplyLanguage(GameLanguage language)
        {
            bool changed = currentLanguage != language;
            currentLanguage = language;

            // Stored language mirrors the SDK; it must not override platform detection on reload.
            SaveManager saves = SaveManager.Instance;
            if (saves != null && saves.IsDataLoaded && SaveManager.Settings.Language != language.ToString())
            {
                SaveManager.Settings.Language = language.ToString();
                saves.MarkDirty();
            }

            if (changed)
                LanguageChanged?.Invoke(currentLanguage);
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
            ApplyLanguage(GetPlatformOrDefaultLanguage());
        }

        private void OnGamePushLanguageChanged(Language language)
        {
            ApplyLanguage(language == Language.Russian ? GameLanguage.Russian : GameLanguage.English);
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
