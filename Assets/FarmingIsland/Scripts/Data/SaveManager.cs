using System;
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
        private const float DefaultAutosaveInterval = 30f;
        private const string AutosaveIntervalVariableKey = "autosave_interval_seconds";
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

        // Project 28549 preferred storage is configured as GamePush cloud.
        private const SyncStorageType syncStorage = SyncStorageType.preferred;

        private IslandManager owner;
        private bool gameplayInitialized;
        private bool errorMessagePending;
        private long changeVersion;
        private long syncedVersion;
        private long activeVersion;
        private int activePlayerId;
        private int profileGeneration;
        private int activeProfileGeneration;
        private bool sceneReloadPending;
        private string activeJson;
        private float autosaveInterval = DefaultAutosaveInterval;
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
#if UNITY_EDITOR || UNITY_WEBGL
            GP_Variables.OnFetchSuccess += HandleVariablesFetched;
#endif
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
#if UNITY_EDITOR || UNITY_WEBGL
            GP_Variables.OnFetchSuccess -= HandleVariablesFetched;
#endif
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
            sceneReloadPending = false;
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
            RefreshAutosaveInterval();
            gameplayInitialized = true;
            nextAutosaveTime = Time.unscaledTime + autosaveInterval;
            Debug.Log($"[Save] Autosave interval: {autosaveInterval:F0}s; variable={AutosaveIntervalVariableKey}, fallback={DefaultAutosaveInterval:F0}s.");
            GamePushService.Instance?.RefreshSaveState();
        }

        private void HandleVariablesFetched(List<VariablesData> _)
        {
            RefreshAutosaveInterval();
        }

        private void RefreshAutosaveInterval()
        {
            float interval = DefaultAutosaveInterval;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (GP_Init.isReady && GP_Variables.Has(AutosaveIntervalVariableKey))
            {
                int seconds = GP_Variables.GetInt(AutosaveIntervalVariableKey);
                if (seconds > 0)
                    interval = seconds;
            }
#endif
            if (autosaveInterval == interval)
                return;

            autosaveInterval = interval;
            if (gameplayInitialized)
            {
                // Updating configuration reschedules the same timer, without creating another one.
                nextAutosaveTime = Time.unscaledTime + autosaveInterval;
                Debug.Log($"[Save] Autosave interval updated: {autosaveInterval:F0}s.");
            }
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
            JToken versionToken = document["SaveVersion"];
            if (versionToken != null && (versionToken.Type != JTokenType.Integer
                || !int.TryParse(versionToken.ToString(), out _)))
                throw new JsonException("Invalid progress version.");
            if (!int.TryParse(document["Coin"].ToString(), out _))
                throw new JsonException("Invalid saved balance.");
            if (document["Settings"] != null && document["Settings"].Type != JTokenType.Null
                && !(document["Settings"] is JObject))
                throw new JsonException("Invalid saved settings.");
            JObject savedSettings = document["Settings"] as JObject;
            JToken graphicsChoice = savedSettings?[nameof(UserSettingsData.GraphicsChangedByPlayer)];
            if (graphicsChoice != null && graphicsChoice.Type != JTokenType.Boolean)
                throw new JsonException("Invalid graphics preference marker.");
            bool missingGraphicsChoice = savedSettings != null && graphicsChoice == null;
            int version = versionToken?.Value<int>() ?? 0;
            if (version > GameData.CurrentSaveVersion)
                throw new JsonException("Progress was created by a newer game version.");
            GameData parsed;
            try { parsed = JsonUtility.FromJson<GameData>(json); }
            catch (Exception exception) { throw new JsonException("Invalid progress data.", exception); }
            if (parsed == null) throw new JsonException("Empty progress data.");
            migrated = version < GameData.CurrentSaveVersion || document["Settings"] == null
                || document["Settings"].Type == JTokenType.Null || missingGraphicsChoice;
            parsed.EnsureDefaults();
            // Legacy pre-release settings have no manual-choice marker; use device defaults.
            if (missingGraphicsChoice) parsed.Settings.GraphicsChangedByPlayer = false;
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
                nextAutosaveTime = Time.unscaledTime + autosaveInterval;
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
            // Purchase/Consume can sync internally. Allow our full Sync only while
            // that transaction is waiting for a durable boundary, delivery, or cleanup.
            if (GamePushService.Instance != null && GamePushService.Instance.IsPurchaseInProgress
                && !GamePushService.Instance.IsSavingConsumableProgress) return;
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
                activeProfileGeneration = profileGeneration;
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
            if (!IsSyncing) return;
            Debug.LogWarning("[Save] SDK Sync failed; progress stays dirty and delivery is not confirmed.");
            CompleteSync(false, null, PlayerId);
        }

        private void CompleteSync(bool success, string returnedJson, int playerId)
        {
            if (!IsSyncing) return;
            if (activeProfileGeneration != profileGeneration)
            {
                // Drain the old request before permitting a Sync for the new profile.
                IsSyncing = false;
                activeJson = null;
                Debug.Log("[Save] Previous profile Sync finished; its acknowledgements were cancelled.");
                return;
            }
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
            if (success) GamePushService.Instance?.RetryPurchaseRecoveryAfterSave();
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
            gameplayInitialized = false;
            profileGeneration++;
            // Keep an outstanding SDK request in flight until its callback drains.
            Data = null;
            LoadState = ProgressLoadState.WaitingForSdk;
            FailAcknowledgements();
            changeVersion = syncedVersion = 0;
            immediateSaveTime = float.PositiveInfinity;
            TryInitialize();
            GamePushService.Instance?.ResetPlayerPurchases();
            GamePushService.Instance?.RefreshSaveState();
            if (IsDataLoaded && owner != null && !sceneReloadPending)
            {
                sceneReloadPending = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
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
