# Goal
Implement one SaveManager for WebGL GamePush progress, dirty-only 30s autosave, batched immediate important saves, settings in GameData, no custom WebGL local storage. Preserve legacy cloud schema and payment grant -> acknowledged matching snapshot -> Consume protection.

# Relevant Files
Island/IslandManager.cs; Data/GameData.cs; Data/SaveSystem.cs; new Data/SaveManager.cs; Integrations/GamePush/GamePushService.cs; SpecialGoodsPurchaseRecovery.cs; Progression/ExperienceManager.cs.
User settings: AudioManager, GraphicsManager, LocalizationManager, SettingsWindow, Vibration.
Initialization/dirty consumers: Inventory, Silo, QuestManager, reward managers, BuildingManager, CustomizationManager, worker/production/kitchen/traps/animals/passive producers.
SDK: GP_Player.cs, GP_Payments.cs, GP_Initialization.cs, _gpUnity.jspre, gamepushProvider.jslib.

# Established Facts
SDK bootstrap creates persistent GamePushSDK BeforeSceneLoad; JS ready callback follows gp.player.ready. GP_Init.OnReady is safe profile-read gate.
Installed APIs: GP_Player.Sync(SyncStorageType, bool forceOverride=false), Set, GetString/GetID, DisableAutoSync, OnSyncComplete/Error, OnConnect, OnPlayerChange, login/logout/load events. SDK purchase callbacks cannot identify a Sync request; prohibit checkout during our in-flight Sync and ordinary saves during an active checkout/Consume.
Current integration explicitly uses cloud. Awaiting user answer for preferred storage; preserve cloud unless old save access is verified. Do not use forceOverride or GP_Player.Load on normal startup.
Project already references Newtonsoft.Json; no new dependency needed for strict JObject shape validation. GameData current version7; retain gameplay serialized sections and migrate to added user settings.
Old IslandManager initializes local data in Awake and can reload newer cloud; replacement must wait for SDK before gameplay restore. Plan deferred coroutine Start in dependent components plus readiness guards, preserving authored scene/prefabs.
Payments journal uses PendingConsumablePurchases with RewardGranted; callbacks currently require successful cloud Sync before Consume. SDK receipt fields available: productId, tag, payload string, createdAt; consider stable receipt key to avoid stale tag marker hiding a new purchase.
Runtime PlayerPrefs only in audio, graphics, language, settings UI and vibration. Custom WebGL FS sync uses FarmingIslandSaveSync.jslib + WebGLSavePersistence.

# Decisions
Keep OnSaveGame GameData collection; IslandManager delegates saving and retains gameplay APIs. One Unity 30s timer; no EnableAutoSync. Immediate requests coalesce for0.2s; a dirty generation/captured version binds payment callbacks to the correct snapshot. On failure keep dirty, do not consume; newer mutations survive successful older Sync.
Freeze gameplay/saving on SDK load failure, corrupt/nonempty JSON, profile replacement or OnConnect notification. Account/profile change reloads initialized gameplay from SDK, never merges local progress. No own local storage or PlayerPrefs in WebGL; Editor one simple JSON.
All existing user edits retained. No commits/pushes/branches/subagents. Browser failed previous turn; only assert native/static tests actually executed.

# Completed
Read requested official docs (cloud-saves, manager, state, fields, leaderboards, publishing) and purchases/payments. Inspected installed SDK APIs and key save/payment/settings/startup dependencies. No code edits in this task yet.

# Next
Implement SaveManager + GameData settings; remove old IslandManager save/conflict/timer and service Sync queue. Adapt initialization/dirty points/settings. Preserve and test transaction receipts. Native Unity compilation and isolated state-machine tests; measure actual Editor save and scene-expanded progress sizes; remove obsolete assets after reference checks.

# Issues
Preferred platform setting not yet known. Real cross-device/network/IAP WebGL tests unavailable until a new browser run.
