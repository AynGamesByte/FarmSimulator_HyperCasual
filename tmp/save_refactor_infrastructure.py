from save_refactor_tools import *
base='Assets/FarmingIsland/Scripts/'
p=base+'Data/SaveManager.cs'
edit(p,[('// Keep the existing cloud storage until preferred is confirmed to reach the same profiles.\n        [SerializeField] private SyncStorageType syncStorage = SyncStorageType.cloud;','// Project 28549 preferred storage is configured as GamePush cloud.\n        private const SyncStorageType syncStorage = SyncStorageType.preferred;'),('            FailAcknowledgements();\n            Data = null;\n            LoadState = ProgressLoadState.WaitingForSdk;','            Data = null;\n            LoadState = ProgressLoadState.WaitingForSdk;\n            FailAcknowledgements();')])
p=base+'Integrations/GamePush/GamePushService.cs';s=read(p)
s=s.replace('        private const string DefaultCloudSaveFieldKey = "progress";\n','').replace('        private const string LeaderboardExperienceFieldKey = "experience";\n','')
a=s.index('        [Header("Cloud Save")]');b=s.index('#if UNITY_EDITOR',a);s=s[:a]+s[b:]
a=s.index('        private sealed class PlayerSyncRequest');b=s.index('        private readonly List<FetchProducts>',a);s=s[:a]+s[b:]
a=s.index('        private readonly Queue<PlayerSyncRequest>');b=s.index('        private Coroutine consumableRecoveryCoroutine;',a);s=s[:a]+s[b:]
s=s.replace('            GP_Player.OnSyncComplete += HandlePlayerSyncComplete;\n            GP_Player.OnSyncError += HandlePlayerSyncError;\n','').replace('            GP_Player.OnSyncComplete -= HandlePlayerSyncComplete;\n            GP_Player.OnSyncError -= HandlePlayerSyncError;\n','')
s=s.replace(method(s,'            if (editorSyncCompletionCoroutine != null)'), '')
s=s.replace('            FailQueuedPlayerSyncs();\n','')
for d in ['        public void SetScore(', '        public void SetLeaderboardExperience(', '        public bool IsLeaderboardProgressCurrent(', '        public void SyncPlayer(', '        public bool TryGetCloudSaveJson(', '        public bool TryGetCloudPlayerId(', '        public bool TryGetServerUtcTicks(', '        public bool SaveCloudJson(', '        private bool CanUseCloudSave(', '        private void ClearCloudSaveField(']:
    s=s.replace(method(s,d),'')
a=s.index('        private void EnqueuePlayerSync(');b=s.index('        private bool HasPlayerPurchase(',a);s=s[:a]+s[b:]
s=s.replace('            bool hasSave = TryGetCloudSaveJson(out string json);','            string json = GP_Init.isReady ? GP_Player.GetString(SaveManager.ProgressField) : string.Empty;\n            bool hasSave = !string.IsNullOrWhiteSpace(json);')
s=s.replace('        [ContextMenu("GamePush/Clear Cloud Save Field")]\n','')
s=s.replace('            || activeAdvertisementCount > 0;','            || activeAdvertisementCount > 0\n            || (SaveManager.Instance != null && !SaveManager.Instance.CanPlay);',1)
s=s.replace('            // Ready subscribers can replace the local save with a newer cloud\n            // save and reload the scene. Let that reconciliation run first.','            // Wait for SDK progress, gameplay restoration and the first rendered UI frame.')
s=s.replace('                gameplaySceneReady = true;','                SaveManager.Instance?.NotifyGameplayReady();\n                gameplaySceneReady = true;',1)
s=s.replace('                && gameplaySceneReady\n                && applicationHasFocus','                && gameplaySceneReady\n                && (SaveManager.Instance == null || SaveManager.Instance.CanPlay)\n                && applicationHasFocus',1)
s=s.replace('            if (platformPaused || applicationPaused || !applicationHasFocus\n                || activeAdvertisementCount > 0)','            if (platformPaused || applicationPaused || !applicationHasFocus\n                || activeAdvertisementCount > 0\n                || (SaveManager.Instance != null && !SaveManager.Instance.CanPlay))',1)
insert='''        internal void RefreshSaveState()
        {
            RefreshGamePause();
            RefreshGameplayLifecycle();
        }

        internal void ResetPlayerPurchases()
        {
            confirmedPermanentPurchases.Clear();
            HasVerifiedAutoSellPurchase = false;
            SpecialGoodsPurchaseRecovery.ResetRecoveryAttempts();
#if UNITY_WEBGL || UNITY_EDITOR
            playerPurchases.Clear();
            playerPurchasesReady = false;
            RefreshPayments();
#endif
        }

'''
s=s.replace('        private bool ShouldManagePause()',insert+'        private bool ShouldManagePause()')
write(p,s)
# Experience publishes using the same complete snapshot, never a second Sync owner.
p=base+'Progression/ExperienceManager.cs';s=read(p)
for field in ['        private Coroutine waitForGamePushServiceCoroutine;\n','        private int lastSubmittedLeaderboardLevel = -1;\n','        private int lastSubmittedLeaderboardExperience = -1;\n','        private bool subscribedToGamePushReady;\n']:s=s.replace(field,'')
a=s.index('            if (waitForGamePushServiceCoroutine != null)');b=s.index('\n        }',a);s=s[:a]+s[b:]
s=s.replace(method(s,'        public void PublishLeaderboardLevel('),'''        public void PublishLeaderboardLevel(bool force = false, Action<bool> onCompleted = null)
        {
            if (SaveManager.Instance == null)
            {
                onCompleted?.Invoke(false);
                return;
            }
            if (force || onCompleted != null)
                SaveManager.Instance.SaveNow(onCompleted, "leaderboard requested");
            else
                SaveManager.Instance.MarkDirty();
        }''')
s=s.replace('            if (amount <= 0) return;','            if (amount <= 0 || boundIslandManager == null || !boundIslandManager.IsGameDataLoaded) return;\n            SaveManager.Instance?.MarkDirty();',1)
s=s.replace('            while (IslandManager.Instance == null)','            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)')
s=s.replace('            PublishLeaderboardLevel();\n        }\n\n        private void SaveProgress','        }\n\n        private void SaveProgress',1)
a=s.index('            // Publish the latest fields with the full checkpoint');b=s.index('\n        private void NormalizeLevel()',a)
s=s[:a]+'        }\n'+s[b:]
write(p,s)
# Editor only single JSON; never compiled into WebGL.
write(base+'Data/SaveSystem.cs','''#if UNITY_EDITOR
using System.IO;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class SaveSystem
    {
        public const string SaveExtension = ".json";
        public const string EditorFileName = "FarmingIslandEditor";
        public const string SaveFileSearchPattern = EditorFileName + SaveExtension;
        public static string EditorPath => Path.Combine(Application.persistentDataPath, SaveFileSearchPattern);

        public static string ReadEditorJson(out bool newProfile)
        {
            newProfile = !File.Exists(EditorPath);
            return newProfile ? null : File.ReadAllText(EditorPath);
        }

        public static void WriteEditorJson(string json)
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(EditorPath, json);
        }

        public static string GetLatestSaveFileName() => File.Exists(EditorPath) ? EditorFileName : null;
        public static T LoadData<T>(string unusedFileName) where T : class
        {
            string json = ReadEditorJson(out bool missing);
            return missing ? null : JsonUtility.FromJson<T>(json);
        }
        public static bool SaveData<T>(T data, string unusedFileName) where T : class
        {
            WriteEditorJson(JsonUtility.ToJson(data));
            return true;
        }
    }
}
#endif
''')
write(base+'Editor/SaveFileManager.cs','''using System.IO;
using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland.Editor
{
    public class SaveFileManager : EditorWindow
    {
        [MenuItem("Tools/Farming Island/Save File Manager")]
        private static void OpenWindow() => GetWindow<SaveFileManager>("Editor Save");

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Editor uses one JSON for testing without GamePush. WebGL uses the SDK player profile.", MessageType.Info);
            EditorGUILayout.SelectableLabel(SaveSystem.EditorPath);
            if (GUILayout.Button("Open Save Folder"))
                EditorUtility.RevealInFinder(Application.persistentDataPath);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(SaveSystem.EditorPath)))
            {
                if (GUILayout.Button("Reset Editor Test Progress") && EditorUtility.DisplayDialog(
                    "Reset Editor Progress", "Delete the Editor test JSON? GamePush progress is unaffected.", "Reset", "Cancel"))
                    File.Delete(SaveSystem.EditorPath);
            }
        }
    }
}
''')
p=base+'UI/Core/MainMenu.cs';s=read(p);a=s.index('            // Get the default scene');b=s.index('            // Add a listener',a);s=s[:a]+'''            int levelIndex = SceneManager.sceneCountInBuildSettings > 1 ? 1 : 0;
            string defaultScenePath = SceneUtility.GetScenePathByBuildIndex(levelIndex);
            string latestSceneName = System.IO.Path.GetFileNameWithoutExtension(defaultScenePath);

'''+s[b:];write(p,s)
p=base+'UI/Minimap/LevelSelect.cs';edit(p,[('sceneIsAvailable && (levelIndex == 1 || SaveSystem.SaveFileExists(sceneName))','sceneIsAvailable && levelIndex == 1')])
