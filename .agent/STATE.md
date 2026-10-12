# Goal
Device graphics defaults completed: GamePush mobile High, desktop Ultra, saved manual choice retained. Legacy pre-release graphics without marker reset to automatic with user permission.

# Relevant Files
Core/GraphicsManager.cs; Data/GameData.cs and SaveManager.cs; UI/SettingsWindow.cs; Settings/UniversalRenderPipelineAsset.asset (inspected only). Graphics validation source/evidence in tmp/GraphicsDefaultsValidationTask.cs and tmp/graphics-defaults-validation.txt.
UI/GameFeel/UIHoverScale.cs and GameFeelManager.cs; Prefabs/UI/UIManager.prefab. Local HUD setup evidence in tmp/hud-hover-setup.txt.
.agent/SAVE_REFACTOR.md; Data/SaveManager.cs and GameData.cs; Island/IslandManager.cs; Integrations/GamePush/GamePushService.cs and SpecialGoodsPurchaseRecovery.cs; UI/Merchant/SpecialGoodsShopWindow.cs; Localization/LocalizationDefaults.cs; Resources/Data/SpecialGoodsCatalog.asset.
Evidence: tmp/ReceiptAuditValidationTask.cs, tmp/receipt-audit-validation.txt; prior save results in tmp/save-refactor-validation.txt and tmp/save-refactor-play.txt.

# Established Facts
SDK ready follows player.ready. Saves use installed Set/SetScore/Sync(preferred,false)/DisableAutoSync/events. User confirmed preferred points to GamePush Cloud. No normal Load, custom WebGL files/IndexedDB/PlayerPrefs, merge or forceOverride.
GameData v8 retains gameplay collectors and v7 compatibility; settings added. New JSON10178B/gzip1789; migrated Editor13235B/gzip2439. No real cloud or maximum world sample.
Installed GamePush.FetchPlayerPurchases has tag/productId/payload/createdAt/expiredAt/gift/subscribed, no transaction ID. Purchase/Consume callbacks return product ID/tag. SHA256 ReceiptKey is only a fingerprint: distinct receipts with identical fields collide. createdAt uniqueness is undocumented, payload is platform-dependent.
Current SpecialGoods catalog: repeatable resource IAP SPECIAL_RESOURCES_950; resources_100/400 are diamonds-only. Other repeatable paid items: SPECIAL_BEE_KIT/FISHING_NET/CRAB_CAGE. Panel untouched.

# Decisions
One Unity dirty-only30s timer; important saves batch0.2s; failure cooldown5s. Version-bound callbacks, profile generation drains old Sync. SDK conflict-selected progress rebuilds gameplay; OnConnect blocks older session.
New repeatable checkout requires fresh Fetch with no old receipt, then acknowledged empty-journal snapshot. Existing receipt resumes without new payment. Grant+RewardGranted snapshot must be acknowledged before Consume. Hold purchase lock through cleanup result; next checkout always reconfirms clean boundary. Paid result remains success after grant saved+Consume even if cleanup Sync fails.
New checkout usually3 own full Syncs: boundary/delivery/cleanup. Recovery usually2. Only boundary/delivery/cleanup phases allow full Sync during purchase lock. Our Fetch calls serialized, background Fetch blocked during checkout/Consume.
Keep ReceiptKey format compatible, never claim unique payment ID. Multiple same-product receipts or changed/legacy empty fingerprints against granted journals block automatic grant/Consume. Equal fingerprint with stale journal from another client cannot be disambiguated; no absolute exactly-once guarantee. Stronger guarantee needs documented per-payment ID/token plus atomic server accounting.
No commits, pushes, branches, SDK edits, panel edits or subagents.

# Completed
Graphics now wait for data/SDK, use installed GP_Device.IsMobile(), and apply actual presets to the assigned URP asset. Manual preset/scale/shadows set persisted GraphicsChangedByPlayer=true, retained across devices. Without marker legacy settings become automatic; all other progress preserved. Settings fallback stores complete preset. Ultra shadows toggle returns Soft. Native Unity compilation and19 isolated assertions passed with SDK device emulator and ephemeral URP asset; no real browser/GPU. Temporary Editor helper removed, source/results retained in tmp.
HUD hover authored onto five existing navbar buttons and PerkClickArea in the UIManager prefab. Perk slider/level/points scale around click-area centre; floating XP popup retains its own animation. Read-only perk graphics pass raycasts through to the click area. Existing RectTransforms, IDs, hierarchy and scene overrides unchanged. Native Unity compilation and targeted prefab position/reference inspection passed; no PlayMode/browser test. Existing inventory punch completes safely when hover changes; hover completes before a new punch starts. Temporary Editor setup asset/meta removed.
Original save subsystem simplification complete. Detailed Russian SAVE_REFACTOR report updated with payment fields, bounded guarantees, interruption table, safe alternatives and actual catalog.
Prior: Editor main compilation,28 isolated assertions and limited PlayMode startup/collection/settings/batching; broader tests cancelled at user request.
Pending-purchase toast no longer promises guaranteed automatic restoration; support advised if restart does not restore goods.
Current: Unity Editor recompilation and26 targeted isolated payment assertions passed. Uses real client code, SDK Editor emulator and manual snapshot acknowledgement; no real money/network. Temporary test asset/meta removed, source/evidence retained in tmp.

# Next
User browser check of High on mobile and Ultra on desktop for automatic profiles, persisted manual choices after restart/device switch, and [Graphics] diagnostic logs.
User visual check of HUD hover, pointer exit, inventory feedback and perk opening in browser.
User browser checks: two same-SKU payments, interrupted delivery/Sync/Consume/cleanup, real offline errors and receipt history; general gameplay/cloud/profile/tab/device behavior.

# Issues
No WebGL/IL2CPP compilation or real browser/network/IAP/device/tab verification. Editor emulator does not create receipts on Purchase; same-field receipts and post-boundary grant checked separately. Real Consume/Fetch error paths inspected, not exercised against a server.
Remaining general-gameplay refinements not broadly retested. Full-world growth is an estimate. Mining lag connection to saves not profiled.
