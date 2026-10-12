from pathlib import Path
root=Path('tmp/backend-visibility-before')
paths=['Assets/FarmingIsland/Scripts/Integrations/GamePush/GamePushService.cs','Assets/FarmingIsland/Scripts/Integrations/GamePush/GamePushLeaderboardButton.cs','Assets/FarmingIsland/Scripts/Integrations/GamePush/GamePushChatButton.cs']
for rel in paths:
    p=Path(rel); backup=root/rel; backup.parent.mkdir(parents=True,exist_ok=True)
    assert not backup.exists(),backup
    backup.write_bytes(p.read_bytes())

def save(rel,s):
    p=Path(rel); original=p.read_bytes(); newline='\r\n' if b'\r\n' in original else '\n'
    encoded=s.replace('\r\n','\n').replace('\n',newline).encode('utf-8')
    if original.startswith(b'\xef\xbb\xbf'): encoded=b'\xef\xbb\xbf'+encoded
    p.write_bytes(encoded)

rel=paths[0];s=Path(rel).read_text(encoding='utf-8-sig')
s=s.replace('        public bool IsReady { get; private set; }','        public bool IsReady { get; private set; }\n        public bool IsBackendAllowed { get; private set; }\n        private bool platformChatAvailable;')
s=s.replace('        [Header("Editor Debug")]\n','        [Header("Editor Debug")]\n        [SerializeField] private bool emulateBackendAllowedInEditor = true;\n')
s=s.replace('            IsReady = true;\n            if (ProjectData.GAMEREADY_AUTOCALL)','            IsReady = true;\n            ReadPlatformCapabilities();\n            if (ProjectData.GAMEREADY_AUTOCALL)')
anchor='        private void HandleReady()\n'
assert s.count(anchor)==1
s=s.replace(anchor,'''        private void ReadPlatformCapabilities()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Unity SDK 1.8.1 exposes these JS properties through its custom-value API.
            IsBackendAllowed = bool.TryParse(GP_Custom.Value("gp.platform.isBackendAllowed"), out bool allowed) && allowed;
            platformChatAvailable = bool.TryParse(GP_Custom.Value("gp.platform.isChatAvailable"), out bool chatAllowed) && chatAllowed;
#elif UNITY_EDITOR
            IsBackendAllowed = emulateBackendAllowedInEditor;
            platformChatAvailable = true;
#else
            IsBackendAllowed = false;
            platformChatAvailable = false;
#endif
            Debug.Log($"[GamePush] Platform capabilities: backendAllowed={IsBackendAllowed}, chatAvailable={platformChatAvailable}.");
        }

'''+anchor)
# Guard backend-only entry points; player saves and platform payments keep their existing paths.
names=['OpenLeaderboard','OpenAchievements','UnlockAchievement','SetAchievementProgress']
for name in names:
    start=s.index('        public void '+name+'(')
    end=s.index('\n        public ',start+1)
    block=s[start:end]
    assert 'if (!IsReady' in block,name
    block=block.replace('if (!IsReady','if (!IsReady || !IsBackendAllowed',1)
    s=s[:start]+block+s[end:]
s=s.replace('return IsReady && GP_Channels.IsMainChatEnabled();','return IsReady && IsBackendAllowed && platformChatAvailable && GP_Channels.IsMainChatEnabled();')
start=s.index('        public void OpenMainChat(');end=s.index('\n        public ',start+1);block=s[start:end]
block=block.replace('if (!IsReady)','if (!IsReady || !IsBackendAllowed || !platformChatAvailable)',1)
s=s[:start]+block+s[end:]
s=s.replace('return IsReady && !string.IsNullOrWhiteSpace(idOrTag) && GP_Achievements.Has(idOrTag);','return IsReady && IsBackendAllowed && !string.IsNullOrWhiteSpace(idOrTag) && GP_Achievements.Has(idOrTag);')
s=s.replace('return IsReady && !string.IsNullOrWhiteSpace(idOrTag) ? GP_Achievements.GetProgress(idOrTag) : 0;','return IsReady && IsBackendAllowed && !string.IsNullOrWhiteSpace(idOrTag) ? GP_Achievements.GetProgress(idOrTag) : 0;')
save(rel,s)

for rel in paths[1:]:
    s=Path(rel).read_text(encoding='utf-8-sig')
    anchor='        private void Awake()\n'
    assert s.count(anchor)==1
    s=s.replace(anchor,'        private GamePushService boundService;\n\n'+anchor)
    anchor='            if (button == null)\n                button = GetComponent<Button>();\n'
    assert s.count(anchor)==1
    s=s.replace(anchor,anchor+'''
            // Keep the Ready subscription while the button is hidden.
            boundService = GamePushService.Instance;
            if (boundService != null)
                boundService.Ready += RefreshVisibility;
''')
    callback='OpenLeaderboard' if 'LeaderboardButton' in rel else 'OpenChat'
    anchor=f'                button.onClick.AddListener({callback});\n'
    assert s.count(anchor)==1
    s=s.replace(anchor,anchor+'\n            RefreshVisibility();\n')
    anchor=f'        public void {callback}()\n'
    assert s.count(anchor)==1
    condition='boundService != null && boundService.IsReady && boundService.IsBackendAllowed' if callback=='OpenLeaderboard' else 'boundService != null && boundService.IsMainChatEnabled()'
    s=s.replace(anchor,f'''        private void OnDestroy()
        {{
            if (boundService != null)
                boundService.Ready -= RefreshVisibility;
        }}

        private void RefreshVisibility()
        {{
            gameObject.SetActive({condition});
        }}

'''+anchor)
    if callback=='OpenLeaderboard':
        s=s.replace('if (opening || service == null || !service.IsReady) return;','if (opening || service == null || !service.IsReady || !service.IsBackendAllowed) return;')
    save(rel,s)
print('Backend/chat capabilities read through installed GP_Custom.Value; HUD buttons hidden and backend calls guarded.')
