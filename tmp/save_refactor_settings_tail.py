from save_refactor_tools import *
b='Assets/FarmingIsland/Scripts/'
p=b+'Utilities/Vibration.cs';edit(p,[('PlayerPrefs.GetInt("Vibration ON", 1) <= 0','!SaveManager.Settings.VibrationEnabled')])
p=b+'Localization/LocalizationManager.cs';s=read(p)
s=s.replace('        private const string LanguagePrefsKey = "Language";\n','')
s=s.replace('        private void OnEnable()\n        {','        private void OnEnable()\n        {\n            if (SaveManager.Instance != null) SaveManager.Instance.Loaded += ApplySavedLanguage;',1)
s=s.replace('        private void OnDisable()\n        {','        private void OnDisable()\n        {\n            if (SaveManager.Instance != null) SaveManager.Instance.Loaded -= ApplySavedLanguage;',1)
s=s.replace('PlayerPrefs.SetString(LanguagePrefsKey, language.ToString());\n            PlayerPrefs.Save();','SaveManager.Settings.Language = language.ToString();\n            SaveManager.Instance?.MarkDirty();')
s=s.replace('            if (!PlayerPrefs.HasKey(LanguagePrefsKey))\n                return false;\n\n            string savedValue = PlayerPrefs.GetString(LanguagePrefsKey);','            string savedValue = SaveManager.Settings.Language;')
s=s.replace('            OnGamePushLanguageChanged(GP_Language.Current());','            if (!TryGetSavedLanguage(out _))\n                OnGamePushLanguageChanged(GP_Language.Current());')
s=s.replace('            PlayerPrefs.SetString(LanguagePrefsKey, platformLanguage.ToString());\n            PlayerPrefs.Save();','            if (SaveManager.Instance != null && SaveManager.Instance.IsDataLoaded)\n            {\n                SaveManager.Settings.Language = platformLanguage.ToString();\n                SaveManager.Instance.MarkDirty();\n            }')
s=s.replace('        private static GameLanguage GetSavedOrDefaultLanguage()', '''        private void ApplySavedLanguage()
        {
            currentLanguage = LoadLanguage();
            LanguageChanged?.Invoke(currentLanguage);
#if UNITY_EDITOR || UNITY_WEBGL
            ApplyGamePushLanguage();
#endif
        }

        private static GameLanguage GetSavedOrDefaultLanguage()''')
write(p,s)
p=b+'UI/SettingsWindow.cs';s=read(p)
s=s.replace('PlayerPrefs.SetInt("Graphics Quality Preset", (int)preset);','SaveManager.Settings.GraphicsQuality = preset;')
s=s.replace('PlayerPrefs.SetFloat("SFX Volume Value", value);\n                PlayerPrefs.SetInt("SFX ON", value > 0.0001f ? 1 : 0);','SaveManager.Settings.SfxVolume = value;\n                SaveManager.Settings.SfxEnabled = value > 0.0001f;')
s=s.replace('PlayerPrefs.SetFloat("BGM Volume Value", value);\n                PlayerPrefs.SetInt("BGM ON", value > 0.0001f ? 1 : 0);','SaveManager.Settings.MusicVolume = value;\n                SaveManager.Settings.MusicEnabled = value > 0.0001f;')
s=s.replace('            preferencesDirty = true;\n            preferencesSaveTime = Time.unscaledTime + PreferencesSaveDelay;','            SaveManager.Instance?.MarkDirty();')
s=s.replace('            PlayerPrefs.Save();','            SaveManager.Instance?.MarkDirty();')
s=s.replace('PlayerPrefs.GetInt("SFX ON", 1) > 0\n                    ? PlayerPrefs.GetFloat("SFX Volume Value", 0.8f)','SaveManager.Settings.SfxEnabled\n                    ? SaveManager.Settings.SfxVolume').replace('PlayerPrefs.GetInt("BGM ON", 1) > 0\n                    ? PlayerPrefs.GetFloat("BGM Volume Value", 0.6f)','SaveManager.Settings.MusicEnabled\n                    ? SaveManager.Settings.MusicVolume')
a=s.index('                : (GraphicsQualityPreset)Mathf.Clamp(');z=s.index('            RefreshQualitySelection(preset);',a);s=s[:a]+'                : SaveManager.Settings.GraphicsQuality;\n'+s[z:]
# Remove the now-unused local preference flush timer.
s=s.replace('        private const float PreferencesSaveDelay = 0.25f;\n','').replace('        private bool preferencesDirty;\n','').replace('        private float preferencesSaveTime;\n','')
old=method(s,'        private void Update()');s=s.replace(old,'')
s=s.replace(method(s,'        private void FlushPreferences()'),'''        private void FlushPreferences()
        {
            SaveManager.Instance?.MarkDirty();
        }''')
write(p,s)
