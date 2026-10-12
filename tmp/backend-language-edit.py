from pathlib import Path
import shutil
root=Path.cwd()
def edit(path, transform):
 p=root/path
 backup=root/'tmp/backend-language-before'/path
 backup.parent.mkdir(parents=True,exist_ok=True)
 if not backup.exists(): shutil.copy2(p,backup)
 raw=p.read_bytes(); bom=raw.startswith(b'\xef\xbb\xbf'); crlf=b'\r\n' in raw
 old=raw.decode('utf-8-sig').replace('\r\n','\n'); new=transform(old)
 assert new!=old,path
 p.write_bytes((b'\xef\xbb\xbf' if bom else b'')+new.replace('\n','\r\n' if crlf else '\n').encode('utf-8'))
def replace(s,old,new):
 assert s.count(old)==1,old[:100]
 return s.replace(old,new)

def localization(s):
 s=replace(s,'        private const string LanguagePrefsKey = "FarmingIsland.Language";\n\n','')
 s=s.replace('GetSavedOrDefaultLanguage()', 'GetPlatformOrDefaultLanguage()')
 s=s.replace('ApplySavedLanguage','ApplyLoadedLanguage')
 s=s.replace('            currentLanguage = LoadLanguage();','            currentLanguage = GetPlatformOrDefaultLanguage();')
 start=s.index('            bool changed = currentLanguage != language;',s.index('public void SetLanguage('))
 end=s.index('\n#if UNITY_EDITOR || UNITY_WEBGL',start)
 s=s[:start]+'''            language = language == GameLanguage.Russian ? GameLanguage.Russian : GameLanguage.English;
            ApplyLanguage(language);
'''+s[end:]
 start=s.index('        private GameLanguage LoadLanguage()')
 end=s.index('        private static string SafeFallback',start)
 s=s[:start]+'''        private void ApplyLoadedLanguage()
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

'''+s[end:]
 start=s.index('        private void ApplyGamePushLanguage()')
 end=s.index('\n#endif',start)
 s=s[:start]+'''        private void ApplyGamePushLanguage()
        {
            ApplyLanguage(GetPlatformOrDefaultLanguage());
        }

        private void OnGamePushLanguageChanged(Language language)
        {
            ApplyLanguage(language == Language.Russian ? GameLanguage.Russian : GameLanguage.English);
        }'''+s[end:]
 return s
edit(Path('Assets/FarmingIsland/Scripts/Localization/LocalizationManager.cs'),localization)
def ui(s):
 needle='        [Header("Core Resources")]'
 s=replace(s,needle,'''        [SerializeField, Tooltip("Existing top-right HUD buttons. Their scene positions define the slots; hidden buttons leave no gaps.")]
        private RectTransform[] hudNavigationButtons;
        private Vector2[] hudNavigationPositions;

'''+needle)
 s=replace(s,'            Instance = this;\n','            Instance = this;\n            InitializeHudNavigationLayout();\n            RefreshHudNavigationLayout();\n')
 needle='        private System.Collections.IEnumerator Start()'
 s=replace(s,needle,'''        private void InitializeHudNavigationLayout()
        {
            if (hudNavigationButtons == null || hudNavigationButtons.Length == 0)
                return;

            for (int i = 0; i < hudNavigationButtons.Length; i++)
                if (hudNavigationButtons[i] == null)
                    return;

            // Capture scene overrides before moving anything; preserve the authored order and spacing.
            System.Array.Sort(hudNavigationButtons,
                (left, right) => left.anchoredPosition.x.CompareTo(right.anchoredPosition.x));
            hudNavigationPositions = new Vector2[hudNavigationButtons.Length];
            for (int i = 0; i < hudNavigationButtons.Length; i++)
                hudNavigationPositions[i] = hudNavigationButtons[i].anchoredPosition;
        }

        internal void RefreshHudNavigationLayout()
        {
            if (hudNavigationPositions == null || hasStoredHudVisibility)
                return;

            int slot = hudNavigationPositions.Length - 1;
            for (int i = hudNavigationButtons.Length - 1; i >= 0; i--)
            {
                RectTransform rect = hudNavigationButtons[i];
                rect.anchoredPosition = rect.gameObject.activeSelf
                    ? hudNavigationPositions[slot--]
                    : hudNavigationPositions[i];
            }
        }

'''+needle)
 s=replace(s,'            hasStoredHudVisibility = false;\n','            hasStoredHudVisibility = false;\n            RefreshHudNavigationLayout();\n')
 return s
edit(Path('Assets/FarmingIsland/Scripts/UI/Core/UIManager.cs'),ui)
for path in ['GamePushChatButton.cs','GamePushLeaderboardButton.cs']:
 def button(s):
  start=s.index('        private void RefreshVisibility()')
  end=s.index('\n        }',start)
  return s[:end]+'\n            UIManager.Instance?.RefreshHudNavigationLayout();'+s[end:]
 edit(Path('Assets/FarmingIsland/Scripts/Integrations/GamePush')/path,button)
print('Updated: autosave 30 seconds, SDK language priority, existing HUD-slot reflow.')
