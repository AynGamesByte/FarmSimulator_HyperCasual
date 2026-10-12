from save_refactor_tools import *
base='Assets/FarmingIsland/Scripts/'
edit(base+'Data/GameData.cs', [
('public const int CurrentSaveVersion = 7;', 'public const int CurrentSaveVersion = 8;'),
('''        public string SaveLineageId = string.Empty;
        public long SaveRevision;
        public long LastServerUtcTicks;
        public int CloudPlayerId;
        // Legacy/client timestamp. Kept for old saves and as a final
        // tie-breaker only; it is no longer the primary conflict authority.
        public long LastSavedUtcTicks;''', '        public UserSettingsData Settings;'),
('''            if (SaveLineageId == null)
                SaveLineageId = string.Empty;

            SaveRevision = System.Math.Max(0L, SaveRevision);
            LastServerUtcTicks = SanitizeUtcTicks(LastServerUtcTicks);
            LastSavedUtcTicks = SanitizeUtcTicks(LastSavedUtcTicks);
            CloudPlayerId = Mathf.Max(0, CloudPlayerId);''', '''            if (Settings == null)
                Settings = new UserSettingsData();
            Settings.EnsureDefaults();''')
])
s=read(base+'Data/GameData.cs')
old=method(s,'        private static long SanitizeUtcTicks(')
s=s.replace(old,'',1)
marker='    [System.Serializable]\n    public class IslandUnlockData'
settings='''    [System.Serializable]
    public class UserSettingsData
    {
        public bool SfxEnabled = true;
        public bool MusicEnabled = true;
        public float SfxVolume = 0.8f;
        public float MusicVolume = 0.6f;
        // Empty means use the platform language on the first load.
        public string Language = string.Empty;
        public GraphicsQualityPreset GraphicsQuality = GraphicsQualityPreset.High;
        public float RenderScale = 0.9f;
        public bool ShadowsEnabled = true;
        public bool VibrationEnabled = true;

        public void EnsureDefaults()
        {
            SfxVolume = float.IsNaN(SfxVolume) || float.IsInfinity(SfxVolume)
                ? 0.8f : Mathf.Clamp01(SfxVolume);
            MusicVolume = float.IsNaN(MusicVolume) || float.IsInfinity(MusicVolume)
                ? 0.6f : Mathf.Clamp01(MusicVolume);
            RenderScale = float.IsNaN(RenderScale) || float.IsInfinity(RenderScale)
                ? 0.9f : Mathf.Clamp(RenderScale, 0.5f, 1f);
            if (!System.Enum.IsDefined(typeof(GraphicsQualityPreset), GraphicsQuality))
                GraphicsQuality = GraphicsQualityPreset.High;
            if (Language == null) Language = string.Empty;
        }
    }

'''
assert s.count(marker)==1
write(base+'Data/GameData.cs',s.replace(marker,settings+marker,1))

rel=base+'Island/IslandManager.cs'
s=read(rel)
s=s.replace('''        [SerializeField, Min(5f), Tooltip("Seconds between full progress checkpoints.")]
        private float autosaveIntervalSeconds = 30f;

''','',1)
s=s.replace('        private string saveFileName;\n','',1)
start=s.index('        private bool isReloadingFromCloudSave;')
end=s.index('        private readonly Dictionary<int, int>',start)
s=s[:start]+'        private bool gameDataInitialized;\n\n'+s[end:]
s=s.replace('public bool IsGameDataLoaded => data != null;', 'public bool IsGameDataLoaded => gameDataInitialized;')
s=s.replace('get => data.Coin;', 'get => data != null ? data.Coin : 0;')
s=s.replace('''                data.Coin = value;
                OnCoinChanged''', '''                if (data == null) return;
                data.Coin = value;
                SaveManager.Instance?.MarkDirty();
                OnCoinChanged''',1)
s=s.replace('get => data.Diamonds;', 'get => data != null ? data.Diamonds : 0;')
s=s.replace('''                data.Diamonds = Mathf.Max(0, value);
                OnDiamondsChanged''', '''                if (data == null) return;
                data.Diamonds = Mathf.Max(0, value);
                SaveManager.Instance?.MarkDirty();
                OnDiamondsChanged''',1)
s=s.replace('''            saveFileName = SceneManager.GetActiveScene().name;
            LoadGameData();
            GamePushService.Instance?.ApplyKnownPurchaseEntitlements();
            ApplyLoadedIslandVisibility();
            RegisterGamePushSaveCallbacks();''', '''            SaveManager.Instance.Register(this);''',1)
s=s.replace('''        private void Start()
        {
            // Events Subscription''', '''        private IEnumerator Start()
        {
            while (!SaveManager.Instance.IsDataLoaded)
                yield return null;

            LoadGameData();
            ApplyLoadedIslandVisibility();

            // Events Subscription''',1)
s=s.replace('''            AudioManager.Instance.PlayBGMPlaylist();
            autosaveCoroutine = StartCoroutine(AutosaveRoutine());''', '''            gameDataInitialized = true;
            GamePushService.Instance?.ApplyKnownPurchaseEntitlements();
            AudioManager.Instance.PlayBGMPlaylist();''',1)
start=s.index('        private void OnDisable()')
end=s.index('        #endregion',start)
s=s[:start]+'''        private void OnDisable()
        {
            SaveManager.Instance?.Unregister(this);
            gameDataInitialized = false;
            DOTween.KillAll();
        }
'''+s[end:]
s=s.replace('            RequestSaveCheckpoint();\n        }\n', '            SaveGameNow();\n        }\n',1)
s=s.replace('            SaveGameData();\n            return true;', '            SaveGameNow();\n            return true;',1)
s=s.replace('''            data.CoreResources.SetAmount(itemId, nextAmount);
            OnCoreResourceChanged''', '''            data.CoreResources.SetAmount(itemId, nextAmount);
            SaveManager.Instance?.MarkDirty();
            OnCoreResourceChanged''')
s=s.replace('            data.CoreResources.InventoryMigrationCompleted = true;', '            data.CoreResources.InventoryMigrationCompleted = true;\n            SaveManager.Instance?.MarkDirty();',1)
start=s.index('        public void SaveGameNow()')
end=s.index('        private void ApplyIslandUnlockProgress()',start)
s=s[:start]+'''        public void SaveGameNow()
        {
            SaveManager.Instance?.SaveNow();
        }

        public bool SaveGameNow(Action<bool> onCloudSyncCompleted)
        {
            if (SaveManager.Instance != null)
                return SaveManager.Instance.SaveNow(onCloudSyncCompleted);
            onCloudSyncCompleted?.Invoke(false);
            return false;
        }

        public void RequestSaveCheckpoint()
        {
            SaveManager.Instance?.MarkDirty();
        }

        private void LoadGameData()
        {
            data = SaveManager.Instance.Data;
            data.EnsureDefaults();
            ApplyIslandUnlockProgress();
            foreach (var purchaser in data.Purchasers)
            {
                if (islandGrid.TryGetValue(purchaser.Position, out Island island)
                    && !island.IsUnlocked)
                    SpawnPurchaserFor(island, purchaser.Price);
            }
        }

'''+s[end:]
start=s.index('        private bool SaveGameData(')
end=s.index('        #endregion',start)
s=s[:start]+'''        internal void CollectGameData(GameData target)
        {
            if (!IsGameDataLoaded || !ReferenceEquals(data, target))
                throw new InvalidOperationException("Gameplay data is not initialized.");
            WriteIslandUnlockProgress();
            data.Purchasers = Purchasers;
            OnSaveGame?.Invoke(data);
        }

        internal GameData CreateNewGameData()
        {
            var createdData = new GameData(
                startingMoney,
                new List<bool>(authoredIslandUnlocks));
            createdData.ControlHintsState = 1;
            return createdData;
        }
'''+s[end:]
write(rel,s)

write(base+'Data/SaveManager.cs','''using System;
using System.Collections.Generic;
using System.Text;
using GamePush;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland
{
    public enum ProgressLoadState
    {
        WaitingForSdk, NewProfile, Loaded, CorruptProgress,
        InitializationFailed, SessionReplaced
    }

    /// <summary>One full progress snapshot and one Sync at a time. GamePush owns WebGL storage.</summary>
    public sealed class SaveManager : MonoBehaviour
    {
        public const string ProgressField = "progress";
        private const float AutosaveInterval = 30f;
        private const float ImmediateBatchDelay = 0.2f;
        private const float FailedSyncRetryDelay = 5f;
        // Reserve profile space for SDK fields and receipts; the SDK limit is 1 MB overall.
        private const int MaxProgressPayloadBytes = 900000;
        private const string ExperienceField = "experience";
        private static readonly UserSettingsData StartupSettings = new UserSettingsData();

        private sealed class SaveAcknowledgement
        {
            public long Version;
            public Action<bool> Completed;
        }

        public static SaveManager Instance { get; private set; }
        public GameData Data { get; private set; }
        public ProgressLoadState LoadState { get; private set; } = ProgressLoadState.WaitingForSdk;
        public bool IsDataLoaded => Data != null
            && (LoadState == ProgressLoadState.Loaded || LoadState == ProgressLoadState.NewProfile);
        public bool CanPlay => IsDataLoaded && gameplayInitialized;
        public bool IsDirty => changeVersion != syncedVersion;
        public bool IsSyncing { get; private set; }
        public int PlayerId { get; private set; }
        public event Action Loaded;
        public event Action<bool> SyncCompleted;
        public static UserSettingsData Settings => Instance != null && Instance.IsDataLoaded
            ? Instance.Data.Settings : StartupSettings;

        // Keep the existing cloud storage until preferred is confirmed to reach the same profiles.
        [SerializeField] private SyncStorageType syncStorage = SyncStorageType.cloud;

        private IslandManager owner;
        private bool gameplayInitialized;
        private bool errorMessagePending;
        private long changeVersion;
        private long syncedVersion;
        private long activeVersion;
        private int activePlayerId;
        private string activeJson;
        private float nextAutosaveTime;
        private float immediateSaveTime = float.PositiveInfinity;
        private float retryNotBefore;
        private float syncStartedAt;
        private string immediateReason = "important action";
        private string errorMessageKey;
        private readonly List<SaveAcknowledgement> acknowledgements = new List<SaveAcknowledgement>();
        private readonly Queue<float> syncTimes = new Queue<float>();
        private int syncCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance == null)
                new GameObject(nameof(SaveManager)).AddComponent<SaveManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            GamePushService.Instance?.RefreshSaveState();
        }

        private void OnEnable()
        {
            QuestEvents.OnProgress += HandleProgress;
            QuestEvents.OnPlayerItemProgress += HandleItemProgress;
            QuestEvents.OnItemCollected += HandleItemCollected;
#if !UNITY_EDITOR && UNITY_WEBGL
            GP_Init.OnReady += TryInitialize;
            GP_Init.OnError += HandleInitializationError;
            GP_Player.OnSyncComplete += HandleSyncComplete;
            GP_Player.OnSyncError += HandleSyncError;
            GP_Player.OnPlayerChange += HandlePlayerChange;
            GP_Player.OnLoginComplete += HandleProfileReplaced;
            GP_Player.OnLogoutComplete += HandleProfileReplaced;
            GP_Player.OnLoadComplete += HandleProfileReplaced;
            GP_Player.OnConnect += HandleOtherSessionConnected;
#endif
        }

        private void OnDisable()
        {
            QuestEvents.OnProgress -= HandleProgress;
            QuestEvents.OnPlayerItemProgress -= HandleItemProgress;
            QuestEvents.OnItemCollected -= HandleItemCollected;
#if !UNITY_EDITOR && UNITY_WEBGL
            GP_Init.OnReady -= TryInitialize;
            GP_Init.OnError -= HandleInitializationError;
            GP_Player.OnSyncComplete -= HandleSyncComplete;
            GP_Player.OnSyncError -= HandleSyncError;
            GP_Player.OnPlayerChange -= HandlePlayerChange;
            GP_Player.OnLoginComplete -= HandleProfileReplaced;
            GP_Player.OnLogoutComplete -= HandleProfileReplaced;
            GP_Player.OnLoadComplete -= HandleProfileReplaced;
            GP_Player.OnConnect -= HandleOtherSessionConnected;
#endif
            FailAcknowledgements();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Register(IslandManager manager)
        {
            owner = manager;
            gameplayInitialized = false;
            TryInitialize();
            GamePushService.Instance?.RefreshSaveState();
        }

        public void Unregister(IslandManager manager)
        {
            if (owner != manager) return;
            owner = null;
            gameplayInitialized = false;
        }

        public void NotifyGameplayReady()
        {
            if (!IsDataLoaded || owner == null || !owner.IsGameDataLoaded) return;
            gameplayInitialized = true;
            nextAutosaveTime = Time.unscaledTime + AutosaveInterval;
            GamePushService.Instance?.RefreshSaveState();
        }

        private void TryInitialize()
        {
            if (owner == null || IsDataLoaded || LoadState == ProgressLoadState.CorruptProgress
                || LoadState == ProgressLoadState.SessionReplaced) return;
            try
            {
                string json;
                bool newProfile;
#if UNITY_EDITOR
                json = SaveSystem.ReadEditorJson(out newProfile);
                PlayerId = 0;
#else
                if (!GP_Init.isReady) return;
                PlayerId = GP_Player.GetID();
                if (PlayerId <= 0) throw new InvalidOperationException("SDK player is not ready.");
                // Disable SDK timers; this manager gathers GameData on its own single timer.
                GP_Player.DisableAutoSync(SyncStorageType.preferred);
                GP_Player.DisableAutoSync(SyncStorageType.cloud);
                GP_Player.DisableAutoSync(SyncStorageType.platform);
                GP_Player.DisableAutoSync(SyncStorageType.local);
                json = GP_Player.GetString(ProgressField);
                newProfile = string.IsNullOrWhiteSpace(json);
#endif
                if (newProfile)
                {
                    Data = owner.CreateNewGameData();
                    LoadState = ProgressLoadState.NewProfile;
                    MarkDirty();
                }
                else
                {
                    Data = ParseProgress(json, out bool migrated);
                    LoadState = ProgressLoadState.Loaded;
                    if (migrated) MarkDirty();
                }
                Debug.Log($"[Save] Loaded: {LoadState}, player={PlayerId}, utf8Bytes={Encoding.UTF8.GetByteCount(json ?? string.Empty)}.");
                Loaded?.Invoke();
            }
            catch (JsonException exception)
            {
                BlockLoading(ProgressLoadState.CorruptProgress, exception.Message);
            }
            catch (Exception exception)
            {
                BlockLoading(ProgressLoadState.InitializationFailed, exception.Message);
            }
        }

        internal static GameData ParseProgress(string json, out bool migrated)
        {
            JObject document = JObject.Parse(json, new JsonLoadSettings
            {
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
            });
            if (document["Coin"]?.Type != JTokenType.Integer
                || !(document["IslandUnlocks"] is JArray || document["UnlockedIslands"] is JArray))
                throw new JsonException("JSON is not a Farming Island save.");
            int version = document["SaveVersion"]?.Value<int>() ?? 0;
            if (version > GameData.CurrentSaveVersion)
                throw new JsonException("Progress was created by a newer game version.");
            GameData parsed;
            try { parsed = JsonUtility.FromJson<GameData>(json); }
            catch (Exception exception) { throw new JsonException("Invalid progress data.", exception); }
            if (parsed == null) throw new JsonException("Empty progress data.");
            migrated = version < GameData.CurrentSaveVersion || document["Settings"] == null
                || document["Settings"].Type == JTokenType.Null;
            parsed.EnsureDefaults();
            return parsed;
        }

        public void MarkDirty()
        {
            if (!IsDataLoaded) return;
            // One generation per unsaved snapshot, plus one when a mutation occurs during Sync.
            if (!IsDirty || (IsSyncing && changeVersion == activeVersion))
                changeVersion++;
        }

        public bool SaveNow(Action<bool> onCompleted = null, string reason = "important action")
        {
            if (!IsDataLoaded || owner == null)
            {
                onCompleted?.Invoke(false);
                return false;
            }
            MarkDirty();
            if (onCompleted != null)
                acknowledgements.Add(new SaveAcknowledgement { Version = changeVersion, Completed = onCompleted });
            immediateSaveTime = Mathf.Min(immediateSaveTime, Time.unscaledTime + ImmediateBatchDelay);
            immediateReason = reason;
            return true;
        }

        public bool IsProfileCurrent(int playerId)
        {
            if (!IsDataLoaded || playerId != PlayerId) return false;
#if UNITY_EDITOR
            return true;
#else
            return GP_Init.isReady && GP_Player.GetID() == PlayerId;
#endif
        }

        private void Update()
        {
            if (errorMessagePending && UIManager.Instance != null)
            {
                errorMessagePending = false;
                UIManager.Instance.ShowMessage(LocalizationManager.Tr(errorMessageKey,
                    "Could not load progress. Reload the page."));
            }
            if (!CanPlay) return;
            if (Time.unscaledTime >= nextAutosaveTime)
            {
                nextAutosaveTime = Time.unscaledTime + AutosaveInterval;
                if (IsDirty && float.IsPositiveInfinity(immediateSaveTime))
                {
                    immediateSaveTime = Time.unscaledTime;
                    immediateReason = "autosave";
                }
            }
            if (!IsSyncing && IsDirty && Time.unscaledTime >= immediateSaveTime
                && Time.unscaledTime >= retryNotBefore)
                BeginSave(immediateReason);
        }

        private void BeginSave(string reason)
        {
            if (!CanPlay || IsSyncing || owner == null || !owner.IsGameDataLoaded
                || !IsProfileCurrent(PlayerId)) return;
            // A purchase/Consume can internally sync SDK data. Only its delivery acknowledgement
            // may request our full Sync while the transaction is active.
            if (GamePushService.Instance != null && GamePushService.Instance.IsPurchaseInProgress
                && acknowledgements.Count == 0) return;
            immediateSaveTime = float.PositiveInfinity;
            try
            {
                owner.CollectGameData(Data);
                Data.EnsureDefaults();
                long started = System.Diagnostics.Stopwatch.GetTimestamp();
                string json = JsonUtility.ToJson(Data);
                double serializationMs = (System.Diagnostics.Stopwatch.GetTimestamp() - started)
                    * 1000d / System.Diagnostics.Stopwatch.Frequency;
                int jsonBytes = Encoding.UTF8.GetByteCount(json);
                int payloadBytes = Encoding.UTF8.GetByteCount(JsonConvert.ToString(json));
                if (payloadBytes >= MaxProgressPayloadBytes)
                    throw new InvalidOperationException($"Progress payload too large: {payloadBytes} bytes.");

                activeVersion = changeVersion;
                activePlayerId = PlayerId;
                activeJson = json;
                IsSyncing = true;
                syncStartedAt = Time.unscaledTime;
#if UNITY_EDITOR
                Debug.Log($"[Save] Editor save started: reason={reason}, jsonBytes={jsonBytes}, serializationMs={serializationMs:F3}.");
                SaveSystem.WriteEditorJson(json);
                CompleteSync(true, json, PlayerId);
#else
                GP_Player.Set(ProgressField, json);
                GP_Player.SetScore(Data.ExperienceProgress.Level);
                GP_Player.Set(ExperienceField, Data.ExperienceProgress.CurrentExperience);
                if (!IsProfileCurrent(activePlayerId) || GP_Player.GetString(ProgressField) != json)
                    throw new InvalidOperationException("SDK rejected progress or changed player before Sync.");
                syncCount++;
                syncTimes.Enqueue(Time.unscaledTime);
                while (syncTimes.Count > 0 && syncTimes.Peek() <= Time.unscaledTime - 60f)
                    syncTimes.Dequeue();
                Debug.Log($"[Save] Sync #{syncCount} started: reason={reason}, storage={syncStorage}, "
                    + $"jsonBytes={jsonBytes}, payloadBytes={payloadBytes}, serializationMs={serializationMs:F3}, syncsLast60s={syncTimes.Count}.");
                GP_Player.Sync(syncStorage, forceOverride: false);
#endif
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Save] Save failed: {exception.Message}");
                if (IsSyncing) CompleteSync(false, null, PlayerId);
                else
                {
                    retryNotBefore = Time.unscaledTime + FailedSyncRetryDelay;
                    CompleteAcknowledgements(changeVersion, false);
                }
            }
        }

        private void HandleSyncComplete()
        {
            if (!IsSyncing) return;
            CompleteSync(true, GP_Player.GetString(ProgressField), GP_Player.GetID());
        }

        private void HandleSyncError()
        {
            if (IsSyncing) CompleteSync(false, null, PlayerId);
        }

        private void CompleteSync(bool success, string returnedJson, int playerId)
        {
            if (!IsSyncing) return;
            long completedVersion = activeVersion;
            bool sameProfile = IsProfileCurrent(activePlayerId) && playerId == activePlayerId;
            bool conflict = success && sameProfile && !string.Equals(returnedJson, activeJson, StringComparison.Ordinal);
            success = success && sameProfile && !conflict;
            IsSyncing = false;
            activeJson = null;
            if (success) syncedVersion = completedVersion;
            else retryNotBefore = Time.unscaledTime + FailedSyncRetryDelay;
            Debug.Log($"[Save] Sync completed: success={success}, elapsedMs={(Time.unscaledTime - syncStartedAt) * 1000f:F1}, dirty={IsDirty}.");
            if (conflict)
            {
                // Let the SDK-selected profile win; never consume a purchase against another snapshot.
                HandleProfileReplaced();
                return;
            }
            CompleteAcknowledgements(completedVersion, success);
            SyncCompleted?.Invoke(success);
        }

        private void CompleteAcknowledgements(long version, bool success)
        {
            // Remove eligible callbacks before invocation, so callbacks can enqueue later saves safely.
            var completed = new List<Action<bool>>();
            for (int i = acknowledgements.Count - 1; i >= 0; i--)
            {
                if (acknowledgements[i].Version > version) continue;
                completed.Add(acknowledgements[i].Completed);
                acknowledgements.RemoveAt(i);
            }
            for (int i = completed.Count - 1; i >= 0; i--)
            {
                try { completed[i]?.Invoke(success); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        private void FailAcknowledgements()
        {
            CompleteAcknowledgements(long.MaxValue, false);
        }

        private void HandleProgress(QuestType _, int amount) { if (amount > 0) MarkDirty(); }
        private void HandleItemProgress(QuestType _, string __, int amount) { if (amount > 0) MarkDirty(); }
        private void HandleItemCollected(string _, int amount) { if (amount > 0) MarkDirty(); }

        private void HandleInitializationError()
        {
            BlockLoading(ProgressLoadState.InitializationFailed, "SDK initialization failed; existing progress is left untouched.");
        }

        private void BlockLoading(ProgressLoadState state, string detail)
        {
            LoadState = state;
            gameplayInitialized = false;
            errorMessageKey = state == ProgressLoadState.SessionReplaced
                ? "ui.toast.save_other_session" : "ui.toast.save_load_failed";
            errorMessagePending = true;
            Debug.LogError($"[Save] {state}: {detail}");
            FailAcknowledgements();
            GamePushService.Instance?.RefreshSaveState();
        }

        private void HandlePlayerChange()
        {
            if (IsDataLoaded && GP_Player.GetID() != PlayerId) HandleProfileReplaced();
        }

        private void HandleProfileReplaced()
        {
            if (owner == null) return;
            gameplayInitialized = false;
            IsSyncing = false;
            FailAcknowledgements();
            Data = null;
            LoadState = ProgressLoadState.WaitingForSdk;
            changeVersion = syncedVersion = 0;
            immediateSaveTime = float.PositiveInfinity;
            TryInitialize();
            GamePushService.Instance?.ResetPlayerPurchases();
            GamePushService.Instance?.RefreshSaveState();
            if (IsDataLoaded)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void HandleOtherSessionConnected()
        {
            BlockLoading(ProgressLoadState.SessionReplaced, "Another tab or device connected; reload this page to continue.");
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && CanPlay && IsDirty) SaveNow(reason: "focus lost");
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && CanPlay && IsDirty) SaveNow(reason: "application paused");
        }

        private void OnApplicationQuit()
        {
            // Best effort only in a browser: its close lifecycle cannot guarantee an async response.
            if (CanPlay && IsDirty && !IsSyncing) BeginSave("application quit");
        }
    }
}
''')
print('Created SaveManager, settings schema, and removed IslandManager legacy save/conflict code.')
