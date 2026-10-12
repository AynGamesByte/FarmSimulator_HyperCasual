from pathlib import Path
import shutil
paths=['Assets/FarmingIsland/Scripts/Core/GraphicsManager.cs','Assets/FarmingIsland/Scripts/Data/GameData.cs','Assets/FarmingIsland/Scripts/UI/SettingsWindow.cs','Assets/FarmingIsland/Scripts/Data/SaveManager.cs']
for rel in paths:
 target=Path('tmp/graphics-defaults-before')/rel;target.parent.mkdir(parents=True,exist_ok=True)
 if not target.exists():shutil.copy2(rel,target)
def load(rel):return Path(rel).read_text(encoding='utf-8-sig')
def save(rel,text):
 p=Path(rel);newline='\r\n' if b'\r\n' in p.read_bytes() else '\n';p.write_bytes(text.replace('\r\n','\n').replace('\n',newline).encode('utf-8'))
def replace(text,old,new):
 assert text.count(old)==1,(old[:75],text.count(old));return text.replace(old,new,1)
p=paths[1];s=load(p)
s=s.replace('        // False means choose the preset from the GamePush device at each startup.\n        public bool GraphicsChangedByPlayer;\n','')
s=replace(s,'        public GraphicsQualityPreset GraphicsQuality = GraphicsQualityPreset.High;','''        // False means choose the preset from the GamePush device at each startup.
        public bool GraphicsChangedByPlayer;
        public GraphicsQualityPreset GraphicsQuality = GraphicsQualityPreset.High;''')
save(p,s)
p=paths[0];s=load(p)
s='using GamePush;\n'+s
s=replace(s,'''            InitializeGraphics();
            if (SaveManager.Instance != null) SaveManager.Instance.Loaded += InitializeGraphics;''','''            if (SaveManager.Instance != null) SaveManager.Instance.Loaded += InitializeGraphics;
            GP_Init.OnReady += InitializeGraphics;
            InitializeGraphics();''')
s=replace(s,'''            if (SaveManager.Instance != null) SaveManager.Instance.Loaded -= InitializeGraphics;
            SceneManager.sceneLoaded''','''            if (SaveManager.Instance != null) SaveManager.Instance.Loaded -= InitializeGraphics;
            GP_Init.OnReady -= InitializeGraphics;
            SceneManager.sceneLoaded''')
a=s.index('        private void InitializeGraphics()');b=s.index('        public void SetShadows(',a)
s=s[:a]+'''        private void InitializeGraphics()
        {
            SaveManager saves = SaveManager.Instance;
            if (saves == null || !saves.IsDataLoaded) return;
            UserSettingsData settings = saves.Data.Settings;
            if (!settings.GraphicsChangedByPlayer && !GP_Init.isReady) return;

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            string source;
            if (settings.GraphicsChangedByPlayer)
            {
                CurrentQualityPreset = settings.GraphicsQuality;
                source = "saved graphics settings";
            }
            else
            {
                bool mobile = GP_Device.IsMobile();
                CurrentQualityPreset = mobile ? GraphicsQualityPreset.High : GraphicsQualityPreset.Ultra;
                source = mobile ? "GamePush mobile default" : "GamePush desktop default";
            }
            ApplyQualityPreset(CurrentQualityPreset);
            if (settings.GraphicsChangedByPlayer)
            {
                CurrentRenderScale = settings.RenderScale;
                IsShadowsOn = settings.ShadowsEnabled;
                _currentShadowMode = IsShadowsOn ? GetPresetShadows(CurrentQualityPreset) : LightShadows.None;
                // A custom shadow toggle can enable shadows even on Low/Medium.
                if (IsShadowsOn && _currentShadowMode == LightShadows.None)
                    _currentShadowMode = LightShadows.Hard;
                ApplyRenderScale(CurrentRenderScale);
                ApplyShadows(_currentShadowMode);
            }
            else
            {
                bool changed = settings.GraphicsQuality != CurrentQualityPreset
                    || !Mathf.Approximately(settings.RenderScale, CurrentRenderScale)
                    || settings.ShadowsEnabled != IsShadowsOn;
                settings.GraphicsQuality = CurrentQualityPreset;
                settings.RenderScale = CurrentRenderScale;
                settings.ShadowsEnabled = IsShadowsOn;
                if (changed) saves.MarkDirty();
            }
            Debug.Log($"[Graphics] Applied: source={source}, preset={CurrentQualityPreset}, renderScale={CurrentRenderScale:F2}, shadows={_currentShadowMode}.");
        }

        public void SetQualityPreset(GraphicsQualityPreset preset)
        {
            SaveQualityPreference(preset);
            CurrentQualityPreset = SaveManager.Settings.GraphicsQuality;
            ApplyQualityPreset(CurrentQualityPreset);
        }

        internal static void SaveQualityPreference(GraphicsQualityPreset preset)
        {
            if (!System.Enum.IsDefined(typeof(GraphicsQualityPreset), preset))
                preset = GraphicsQualityPreset.High;
            UserSettingsData settings = SaveManager.Settings;
            settings.GraphicsChangedByPlayer = true;
            settings.GraphicsQuality = preset;
            settings.RenderScale = GetPresetRenderScale(preset);
            settings.ShadowsEnabled = GetPresetShadows(preset) != LightShadows.None;
            SaveManager.Instance?.MarkDirty();
        }

        private static float GetPresetRenderScale(GraphicsQualityPreset preset)
        {
            switch (preset)
            {
                case GraphicsQualityPreset.Low: return 0.6f;
                case GraphicsQualityPreset.Medium: return 0.75f;
                case GraphicsQualityPreset.Ultra: return 1f;
                default: return 0.9f;
            }
        }

        private static LightShadows GetPresetShadows(GraphicsQualityPreset preset)
        {
            switch (preset)
            {
                case GraphicsQualityPreset.High: return LightShadows.Hard;
                case GraphicsQualityPreset.Ultra: return LightShadows.Soft;
                default: return LightShadows.None;
            }
        }

''' +s[b:]
s=replace(s,'''            _currentShadowMode = isOn
                ? LightShadows.Hard
                : LightShadows.None;
            SaveManager.Settings.ShadowsEnabled = isOn;''','''            _currentShadowMode = isOn
                ? (CurrentQualityPreset == GraphicsQualityPreset.Ultra ? LightShadows.Soft : LightShadows.Hard)
                : LightShadows.None;
            SaveManager.Settings.GraphicsChangedByPlayer = true;
            SaveManager.Settings.ShadowsEnabled = isOn;''')
s=replace(s,'''            CurrentRenderScale = renderScale;
            SaveManager.Settings.RenderScale = renderScale;
            SaveManager.Instance?.MarkDirty();''','''            CurrentRenderScale = renderScale;
            SaveManager.Settings.GraphicsChangedByPlayer = true;
            SaveManager.Settings.RenderScale = renderScale;
            SaveManager.Instance?.MarkDirty();''')
s=replace(s,'''        private void ApplyQualityPreset(
            GraphicsQualityPreset preset,
            bool saveLegacyValues)
        {
            float renderScale;''','''        private void ApplyQualityPreset(GraphicsQualityPreset preset)
        {
            float renderScale = GetPresetRenderScale(preset);''')
s=replace(s,'            LightShadows shadows;','            LightShadows shadows = GetPresetShadows(preset);')
for old in ['                    renderScale = 0.6f;\n','                    renderScale = 0.75f;\n','                    renderScale = 1f;\n','                    renderScale = 0.9f;\n','                    shadows = LightShadows.None;\n','                    shadows = LightShadows.Soft;\n','                    shadows = LightShadows.Hard;\n']:
 s=s.replace(old,'')
s=replace(s,'''            ApplyShadows(shadows);

            if (!saveLegacyValues)
                return;

            SaveManager.Settings.RenderScale = renderScale;
            SaveManager.Instance?.MarkDirty();
            SaveManager.Settings.ShadowsEnabled = IsShadowsOn;''','''            ApplyShadows(shadows);''')
save(p,s)
p=paths[2];s=load(p)
s=replace(s,'''            else
                SaveManager.Settings.GraphicsQuality = preset;''','''            else
                GraphicsManager.SaveQualityPreference(preset);''')
save(p,s)
print('Added device defaults after SDK/profile ready and a persisted marker for all manual graphics changes.')
