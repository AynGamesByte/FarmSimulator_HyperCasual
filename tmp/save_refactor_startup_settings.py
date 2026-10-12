from save_refactor_tools import *
b='Assets/FarmingIsland/Scripts/'
# Wait in existing components, without a second scene or persistence service.
for rel,decl in [('Inventories/Inventory.cs','private void Start()'),('Farming/Silo.cs','void Start()'),('Quests/QuestManager.cs','private void Start()'),('DailyRewards/DailyLoginManager.cs','private void Start()'),('DailyQuests/DailyQuestManager.cs','private void Start()'),('PlaytimeRewards/PlaytimeRewardManager.cs','private void Start()'),('Buildings/BuildingManager.cs','private void Start()'),('Customization/CustomizationManager.cs','private void Start()'),('Animals/AnimalHabitat.cs','private void Start()'),('Farming/FarmWorkerHouse.cs','private void Start()'),('Production/ProductionBuilding.cs','private void Start()'),('Production/KitchenBuilding.cs','private void Start()'),('Traps/TrapBuilding.cs','private void Start()'),('UI/Core/UIManager.cs','private void Start()')]:
 p=b+rel;s=read(p);old=method(s,decl)
 new=old.replace(decl,decl.replace('void','System.Collections.IEnumerator'),1).replace('{','{\n            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)\n                yield return null;',1).replace('return;','yield break;')
 s=s.replace(old,new,1)
 if 'private void LoadProgress()' in s:
  old=method(s,'private void LoadProgress()')
  new=old.replace('{','{\n            if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded) return;',1)
  s=s.replace(old,new,1)
 # Updates that query/advance progress cannot run before restore.
 if 'private void Update()' in s and rel in ['Animals/AnimalHabitat.cs','Farming/FarmWorkerHouse.cs','Production/ProductionBuilding.cs','Production/KitchenBuilding.cs','Traps/TrapBuilding.cs']:
  old=method(s,'private void Update()');new=old.replace('{','{\n            if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded) return;',1);s=s.replace(old,new,1)
 if rel=='Customization/CustomizationManager.cs':
  s=s.replace('            LoadProgress();\n            ApplyEquippedItems();\n            OnChanged?.Invoke();','            StartCoroutine(RestoreAfterSceneLoad());',1)
  s=s.replace('        private void LoadProgress()', '''        private System.Collections.IEnumerator RestoreAfterSceneLoad()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            LoadProgress();
            ApplyEquippedItems();
            OnChanged?.Invoke();
        }

        private void LoadProgress()''')
 write(p,s)
p=b+'Buildings/BuildingManager.cs';s=read(p).replace('IslandManager.Instance?.RequestSaveCheckpoint();','IslandManager.Instance?.SaveGameNow();');write(p,s)
p=b+'Rewards/RewardService.cs';s=read(p).replace('IslandManager.Instance.RequestSaveCheckpoint();','IslandManager.Instance.SaveGameNow();');write(p,s)
p=b+'Quests/QuestManager.cs';edit(p,[('                if (currentQuestIndex >= quests.Count)\n                    UIManager.Instance?.ShowMessage','                if (currentQuestIndex >= quests.Count)\n                {\n                    saveEventSource?.SaveGameNow();\n                    UIManager.Instance?.ShowMessage'),('                        "quest.tutorial.complete", "Tutorial complete"));','                        "quest.tutorial.complete", "Tutorial complete"));\n                }')])
p=b+'Traps/TrapBuilding.cs';s=read(p).replace('SaveImmediately','MarkProgressChanged').replace('IslandManager.Instance.SaveGameNow();','IslandManager.Instance.RequestSaveCheckpoint();');write(p,s)
p=b+'PlaytimeRewards/PlaytimeRewardManager.cs';edit(p,[('            activeSeconds += Time.deltaTime;','            activeSeconds += Time.deltaTime;\n            if (Time.deltaTime > 0f) SaveManager.Instance?.MarkDirty();')])
# Disable player updates until the restored game can be used, but keep authored controllability.
p=b+'Core/PlayerController.cs';s=read(p)
for d in ['private void Update()','private void FixedUpdate()']:
 if d in s:
  old=method(s,d);new=old.replace('{','{\n            if (SaveManager.Instance != null && !SaveManager.Instance.CanPlay) return;',1);s=s.replace(old,new,1)
write(p,s)
# Audio retains platform mute vs user preference distinction.
p=b+'Core/AudioManager.cs';s=read(p)
for key in ['SfxEnabledPrefsKey','BgmEnabledPrefsKey','SfxVolumePrefsKey','BgmVolumePrefsKey']:
 import re
 s=re.sub(r'        private const string '+key+r' = .*?;\n','',s)
s=s.replace('            BindPlatformSoundState();','            if (SaveManager.Instance != null) SaveManager.Instance.Loaded += InitializeAudioSettings;\n            BindPlatformSoundState();',1)
s=s.replace('        private void OnDisable()\n        {','        private void OnDisable()\n        {\n            if (SaveManager.Instance != null) SaveManager.Instance.Loaded -= InitializeAudioSettings;',1)
s=s.replace(method(s,'        private void InitializeAudioSettings()'),'''        private void InitializeAudioSettings()
        {
            UserSettingsData settings = SaveManager.Settings;
            IsSFXOn = settings.SfxEnabled;
            IsBGMOn = settings.MusicEnabled;
            SFXVolume = IsSFXOn ? settings.SfxVolume : 0f;
            BGMVolume = IsBGMOn ? settings.MusicVolume : 0f;
            ApplyEffectiveSFXVolume();
            ApplyEffectiveBGMVolume();
        }''')
s=s.replace('PlayerPrefs.GetFloat(\n                    SfxVolumePrefsKey,\n                    DefaultSfxVolume)','SaveManager.Settings.SfxVolume').replace('PlayerPrefs.GetFloat(\n                    BgmVolumePrefsKey,\n                    DefaultBgmVolume)','SaveManager.Settings.MusicVolume')
s=s.replace('PlayerPrefs.SetInt(SfxEnabledPrefsKey, 0);','SaveManager.Settings.SfxEnabled = false;\n            SaveManager.Instance?.MarkDirty();').replace('PlayerPrefs.SetInt(BgmEnabledPrefsKey, 0);','SaveManager.Settings.MusicEnabled = false;\n            SaveManager.Instance?.MarkDirty();')
s=s.replace('PlayerPrefs.SetFloat(SfxVolumePrefsKey, SFXVolume);\n            PlayerPrefs.SetInt(SfxEnabledPrefsKey, IsSFXOn ? 1 : 0);','SaveManager.Settings.SfxVolume = SFXVolume;\n            SaveManager.Settings.SfxEnabled = IsSFXOn;\n            SaveManager.Instance?.MarkDirty();').replace('PlayerPrefs.SetFloat(BgmVolumePrefsKey, BGMVolume);\n            PlayerPrefs.SetInt(BgmEnabledPrefsKey, IsBGMOn ? 1 : 0);','SaveManager.Settings.MusicVolume = BGMVolume;\n            SaveManager.Settings.MusicEnabled = IsBGMOn;\n            SaveManager.Instance?.MarkDirty();')
write(p,s)
p=b+'Core/GraphicsManager.cs';s=read(p)
s=s.replace('        private const string QualityPresetPrefsKey =\n            "Graphics Quality Preset";\n','')
s=s.replace('            InitializeGraphics();','            InitializeGraphics();\n            if (SaveManager.Instance != null) SaveManager.Instance.Loaded += InitializeGraphics;',1)
s=s.replace('            SceneManager.sceneLoaded -= HandleSceneLoaded;','            if (SaveManager.Instance != null) SaveManager.Instance.Loaded -= InitializeGraphics;\n            SceneManager.sceneLoaded -= HandleSceneLoaded;',1)
s=s.replace(method(s,'        private void InitializeGraphics()'),'''        private void InitializeGraphics()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            UserSettingsData settings = SaveManager.Settings;
            CurrentQualityPreset = settings.GraphicsQuality;
            ApplyQualityPreset(CurrentQualityPreset, false);
            CurrentRenderScale = settings.RenderScale;
            IsShadowsOn = settings.ShadowsEnabled;
            _currentShadowMode = IsShadowsOn
                ? (CurrentQualityPreset == GraphicsQualityPreset.Ultra ? LightShadows.Soft : LightShadows.Hard)
                : LightShadows.None;
            ApplyRenderScale(CurrentRenderScale);
            ApplyShadows(_currentShadowMode);
        }''')
s=s.replace('PlayerPrefs.SetInt(QualityPresetPrefsKey, (int)preset);','SaveManager.Settings.GraphicsQuality = preset;\n            SaveManager.Instance?.MarkDirty();')
s=s.replace('PlayerPrefs.SetInt("Shadow ON", isOn ? 1 : 0);','SaveManager.Settings.ShadowsEnabled = isOn;\n            SaveManager.Instance?.MarkDirty();')
s=s.replace('PlayerPrefs.SetFloat("Render Scale", renderScale);','SaveManager.Settings.RenderScale = renderScale;\n            SaveManager.Instance?.MarkDirty();')
s=s.replace('PlayerPrefs.SetInt("Shadow ON", IsShadowsOn ? 1 : 0);','SaveManager.Settings.ShadowsEnabled = IsShadowsOn;')
a=s.index('        private GraphicsQualityPreset LoadQualityPreset()');b=s.index('        private void ApplyQualityPreset(',a);s=s[:a]+s[b:]
write(p,s)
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
