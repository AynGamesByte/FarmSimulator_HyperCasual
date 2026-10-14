# Goal
Fix GamePush review findings: disabling inactive auto-sync and unconsumed/recoverable paid bee-kit purchases.

# Relevant Files
- Assets/FarmingIsland/Scripts/Data/SaveManager.cs
- Assets/FarmingIsland/Scripts/Integrations/GamePush/GamePushService.cs
- Assets/FarmingIsland/Scripts/Integrations/GamePush/SpecialGoodsPurchaseRecovery.cs
- tmp/GamePushReviewValidationTask.cs; tmp/gamepush-review-validation.txt

# Established Facts
- Working tree was clean at start. No commits, branch changes or remote mutations.
- GamePush docs: consumables use purchase -> grant -> acknowledged Sync -> Consume. Permanent entitlements are not consumed.
- SDK auto-sync is opt-in; project never calls EnableAutoSync. Four unconditional DisableAutoSync calls produced reported errors.
- Bee-kit authored offer is consumable: SPECIAL_BEE_KIT, Item reward, quantity 3.
- Recovery previously exited before SaveManager.CanPlay. Immediate coroutine completion could leave a completed handle assigned, blocking future recovery. Failed automatic attempts were suppressed until a later save/reset.
- Actual WebGL bridge is Assets/Plugins/GamePush/JS/_gpUnity.jspre, not the unused old TemplateData/gamepush-unity.js.
- Windows sandbox initialization fails; approved escalated PowerShell works.

# Decisions
- Keep existing receipt fingerprints, durable grant journal, grant/save/consume ordering, permanent products and authored assets unchanged.
- Wait for saving readiness; retain one recovery coroutine while receipts remain; retry each product after 10 seconds.
- Give every receipt fetch a 20-second timeout, release its lock on failure, retry after 10 seconds.

# Completed
- Removed inactive auto-sync disable calls.
- Fixed startup recovery readiness and coroutine handle lifetime.
- Added bounded retry delay and fetch timeout recovery.
- Final Unity batch run exited 0; temporary Editor helper and its meta removed. Test evidence retained in tmp.
- Unity batch Edit Mode passed 44 isolated checks including authored bee kit, gift receipt, snapshot persistence, no duplicate grant, save failure, startup order and fetch timeout.

# Next
- Rebuild WebGL and verify purchase/restore/consumed checkbox in the GamePush sandbox.

# Issues
- No real paid transaction or browser/WebGL build executed. SDK responses/sync outcomes emulated in Unity tests.
- Unity reports pre-existing malformed Assets/FarmingIsland/Resources/UI/InteractionTap.png.meta (line 104); unrelated and unchanged.
