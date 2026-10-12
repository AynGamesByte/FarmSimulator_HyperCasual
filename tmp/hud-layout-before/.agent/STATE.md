# Goal
Current requests complete: backend capability visibility with right-packed HUD; SDK language ru => Russian, otherwise English; autosave configured through GamePush with 30-second fallback. Browser verification remains with user.

# Relevant Files
Data/SaveManager.cs; Integrations/GamePush/GamePushService.cs, GamePushChatButton.cs, GamePushLeaderboardButton.cs; UI/Core/UIManager.cs; Localization/LocalizationManager.cs; Prefabs/UI/UIManager.prefab.
Installed plugin Modules/GP_Custom, GP_Platform, GP_Language, GP_Variables.cs and JS/_gpUnity.jspre/gamepushProvider.jslib inspected only.
.agent/SAVE_REFACTOR.md. Evidence tmp/BackendLanguageHudTask.cs, backend-language-hud-validation.txt; backend-sdk-bridge-validation.js/.txt; autosave-variable-bridge-validation.js/.txt. Backups tmp/backend-visibility-before and tmp/backend-language-before.

# Established Facts
GamePush Unity plugin1.8.1 has no typed IsBackendAllowed/IsChatAvailable wrapper. GP_Custom.Value reads paths relative to GamePushUnityInner, including gp.platform.isBackendAllowed/isChatAvailable. Actual installed JS bridge verified in Node with fake flags.
SaveManager has one dirty-only Unity timer, preferred Sync(false), version-bound acknowledgements; no normal extra Load or own WebGL persistence. Preferred points to GamePush Cloud per user. v7 gameplay compatible with v8.
Variables preload enabled in user's panel. GetInt accepts number/numeric string through native bridge. MCP provides docs only; panel unchanged.
Level01 UIManager base prefab GUID35ef21b59712adb4bb066d5ba6c2c348. Scene X overrides: Inventory -830, Rewards -670, Settings -510; Chat -350 and LeaderBoard -190. Existing hierarchy retained.
User v9 logs confirmed preferred/CLOUD Sync, JSON11664B and stored currency; startup0 HUD race was fixed with existing currency events in IslandManager.LoadGameData.
Receipt fields lack guaranteed unique transaction ID. SHA256 ReceiptKey is a fingerprint, not absolute exactly-once protection.

# Decisions
autosave_interval_seconds: type number, positive integer seconds, default30. Read at gameplay readiness and Variables.OnFetchSuccess. Only changed interval reschedules existing timer. No extra Fetch/per-frame SDK reads/save on config change.
Keep important saves at0.2s batching, including merchant sale and construction with paid kits/nets; payment boundary/delivery/cleanup independent of interval.
SDK language overrides Settings.Language on startup/load; settings mirrors choice. Manual selectors retain GP_Language.Change.
Hidden buttons retain Ready subscription; chat also respects platform/global chat availability. UIManager places visible buttons into original rightmost slots, retains scene order and hover. No new UI hierarchy or per-frame layout.
Keep payment safeguards: fresh receipt Fetch+acknowledged empty journal before checkout, acknowledged granted snapshot before Consume, lock through cleanup, ambiguous/multiple receipts blocked. Usually3 own Syncs new checkout;2 recovery.
No commits/pushes/branches, SDK/panel changes, subagents, WebGL build or broad QA. Preserve user/Editor changes.

# Completed
Unity compilation passed.33 isolated Edit Mode checks passed: backend buttons, HUD3/4/5 layout and actual Level01 overrides, HUD restore, SDK English over saved Russian, ru/tr/unknown languages/events/manual selectors, default30 and one-timer rescheduling.
Node tested5 platform combinations through real CustomGetValue and8 number/string/invalid values through real Variables JS bridge. i32 conversion simulated; no server/Wasm.
Prefab task delta only6 reference lines versus task backup; pre-existing/concurrent Editor serialization differences preserved. Temporary Editor helper removed after checks; evidence in tmp.
SAVE_REFACTOR updated with variable/default30 and language/backend behavior.
Prior isolated checks:35 sale/construction,8 currency startup,19 graphics,26 payment,28 original save. No real IAP/network tests.

# Next
User adds autosave_interval_seconds=30 to GamePush panel, rebuilds, checks browser interval log/dirty saves/important sale+construction, backend3/5-button row and ru/en/unsupported language after reload.
User verifies payment interruptions/recovery, network errors, old cloud progress, account/tab/device changes and leaderboard.

# Issues
No latest WebGL/IL2CPP build, browser visual or real network/IAP execution. Node fixtures test client bridge only.
Mining lag not profiled; maximum-world save growth not measured. Receipt uniqueness limitation remains documented.
