# Goal
Work through the 41-item pre-release backlog for the Unity WebGL game one item at a time. The current item is defining practical Low/Medium/High/Ultra WebGL graphics profiles behind the existing settings window.

# Relevant Files
- `Assets/FarmingIsland/Scripts/Progression/ExperienceManager.cs`
- `Assets/FarmingIsland/Scripts/Quests/QuestEvents.cs`
- `Assets/FarmingIsland/Scripts/Inventories/Inventory.cs`
- `Assets/FarmingIsland/Scripts/Production/ProductionRecipeData.cs`
- `Assets/FarmingIsland/Scripts/Production/ProductionBuilding.cs`
- `Assets/FarmingIsland/Scripts/Production/KitchenBuilding.cs`
- `Assets/FarmingIsland/Resources/Items/{Corn,Eggplant,Radish,Aloe,Daikon,Millet,Cactus}.asset`
- `Assets/FarmingIsland/Scripts/Animals/AnimalDefinition.cs`
- `Assets/FarmingIsland/Resources/AnimalDefinitions/*.asset`
- Animal product items: Ostrich Egg, Camel Milk, Fox Wool, White Alpaca Wool
- `Assets/FarmingIsland/Scripts/Customization/CustomizationManager.cs`
- `Assets/FarmingIsland/Resources/Data/CustomizationDatabase.asset`
- `Assets/FarmingIsland/Scripts/Island/Props/PassiveResourceProducer.cs`
- `Assets/FarmingIsland/Scripts/UI/SettingsWindow.cs`
- `Assets/FarmingIsland/Scripts/Editor/GameplayUiPrefabBuilder.cs`
- `Assets/FarmingIsland/Scripts/Core/{AudioManager,GraphicsManager}.cs`
- `Assets/FarmingIsland/Prefabs/UI/SettingsWindow.prefab`
- `Assets/FarmingIsland/Prefabs/UI/UIManager.prefab`
- `Assets/FarmingIsland/Scripts/Data/{SaveSystem,WebGLSavePersistence}.cs`
- `Assets/FarmingIsland/Plugins/WebGL/FarmingIslandSaveSync.jslib`
- `Assets/FarmingIsland/Scripts/Island/IslandManager.cs`
- Critical transaction entry points in Rewards, Buildings, Animals, Production, Farming, Tools, Perks, Orders, Customization, and Merchant UI
- `Assets/FarmingIsland/Scripts/Integrations/GamePush/{GamePushService,SpecialGoodsPurchaseRecovery}.cs`
- `Assets/FarmingIsland/Scripts/UI/Merchant/SpecialGoodsShopWindow.cs`
- `Assets/FarmingIsland/Scripts/Data/GameData.cs`
- `Assets/FarmingIsland/Scripts/Production/{ProductionBuilding,KitchenBuilding}.cs`
- `Assets/FarmingIsland/Scripts/Inventories/Inventory.cs`
- Manual bulk collectors: animals, passive producers, fruit trees, worker houses, traps, resource nodes, and fishing
- `Assets/FarmingIsland/Scripts/Integrations/GamePush/GamePushService.cs`
- `Assets/FarmingIsland/Scripts/UI/Core/UIManager.cs`
- GamePush plugin sources: `GP_Init.cs`, `GP_Game.cs`, and `ProjectData.cs`
- `Assets/FarmingIsland/Scripts/Customization/CustomizationPreviewController.cs`
- Island unlock schema in `GameData.cs` and legacy migration in `IslandManager.cs`
- Automatic authoring hooks under `Assets/FarmingIsland/{Editor,Scripts/Editor}` and Unity Tutorial `ReadmeEditor.cs`
- 13 building icon `.png.meta` files under `Sprites/Buildings` and 3 special construction icon `.png.meta` files under `Textures/ConstructionIcons`
- `Assets/FarmingIsland/Scripts/Core/GraphicsManager.cs`
- `Assets/FarmingIsland/Settings/UniversalRenderPipelineAsset_Renderer.asset`

# Established Facts
- Player inventory acquisition events also drive discovery and quest progress, so production must suppress only manual-collection XP, not the shared acquisition event.
- Worker harvesting uses non-player inventories; FarmWorkerHouse AutoSell converts storage directly to coins and emits no XP event.
- RewardService and special-goods grants use `TryAddRewardItem`, which does not grant collection XP.
- The project contains exactly nine `CropData` assets and all nine are already used in Level01; the six unavailable plant ingredients are FruitTree content, not farm crops.
- Level01 has 18 active Farmer House prefab instances. Three legacy Silo prefab instances remain serialized but each root is explicitly inactive, so their scripts/UI/upgrades cannot run.
- Random cosmetic rewards are resolved only through `CustomizationManager.TryGrantRandomItem`; the catalog contains 222 purchasable coin items, 3 free unequip entries, and 4 real-money costumes.
- The 222 ordinary cosmetics now cost 1,522,050 coins in total (250-50,000 each), with prices graded manually by category and visual distinctiveness.
- Level01 apiary and crab trap use `PassiveResourceProducer` with 120s/180s cycles and five stored collections; the former collection logic reset the whole timer to now.
- UIManager already contained disabled settings button/window wiring; the button is now enabled as the fifth top-right HUD button.
- SettingsWindow now has a serialized prefab hierarchy and references; runtime code only binds controls and refreshes state/localization.
- The authoritative save is a `GameData` JSON named after the scene. It is always written locally first; when GamePush is ready, the same JSON is written to player field `progress` and synced to cloud.
- In WebGL, writing the virtual file alone is asynchronous persistence; the project now explicitly calls `FS.syncfs(false, ...)` after each local JSON write.
- GamePush documents one-time consumables as purchase -> grant -> `GP_Player.Sync` -> consume. The former project flow consumed before granting/saving.
- All current normal production and kitchen recipe assets have exactly one output item, which allows saved partial-output accounting without changing recipe assets.
- GamePush Unity plugin 1.8.1 has `GAMEREADY_AUTOCALL = false`; its supported manual signal is `GP_Game.GameReady()`.
- CustomizationManager persists across scene reloads, while IslandManager/GameData, the player view, customization window, and preview-camera targets are scene-owned.
- Level01 currently has 122 Island components at unique X/Z grid coordinates. Pre-v6 saves store 122 positional booleans and therefore require a frozen index-to-coordinate migration map.
- Release audit H-06 identified automatic scene/prefab/data builders. Static inspection found 17 FarmingIsland InitializeOnLoad tools, one RBX importer/bootstrap, and the Unity Tutorial Readme auto-loader.
- Release audit H-04 measured roughly 96.18 MiB imported data from sixteen 1254x1254 UI PNGs whose WebGL overrides existed but were disabled at a 2048 limit.
- The water Shader Graph samples Scene Color, so every runtime preset continues to request Opaque Texture. Depth Texture also remains enabled pending device visual checks.

# Decisions
- Manual collection XP is item-value based and bulk amounts have strongly diminishing weight capped at 5.
- Sawmill/stone cutter award 4 XP per collected batch; windmill awards 6; fallback production awards 5.
- Cooking XP derives from ingredient kinds/amount/value and recipe duration; current recipes span 18-37 XP.
- Rewarded output multipliers and kitchen bonus portions do not multiply XP.
- Island unlock prices and duplicate field layout remain unchanged; farm-crop sale values now rise with first-unlock order.
- Animal species within each habitat now have strictly increasing direct income; animal levels compound a 10% timer reduction per level and use species-specific upgrade costs targeting about four active minutes of first-upgrade payback.
- Farmer House storage progression stays unchanged. Legacy Silo code/prefab/UI/save schema remain in the project only as dormant compatibility content.
- Playtime reward progress intentionally remains session-based and resets on exit.
- Random cosmetic rewards exclude every item whose catalog purchase type is `RealMoney`; exhausting ordinary items uses the existing diamond compensation path.
- Cosmetic pricing deliberately keeps basic faces/gloves/hair affordable, puts detailed accessories and clothing in mid tiers, and reserves the highest prices for novelty hats and full costumes; default unequip and IAP entries remain unchanged.
- Rewarded x2 accumulated-production behavior remains unchanged by explicit user decision.
- Passive-resource collection carries incomplete-cycle time forward unless storage reached its cap; time spent while full is intentionally discarded.
- A centralized/admin economy profile is deferred: a local aggregate would duplicate existing ScriptableObjects, while safe no-release tuning requires a separate GamePush Variables override layer loaded before economy state is generated.
- Graphics settings use four saved presets; existing legacy shadow/render-scale preferences are preserved until the player explicitly selects a preset.
- Full autosave snapshots run every 30 realtime seconds. Critical actions request an end-of-frame checkpoint so all parts of a transaction are captured and multiple grants in one frame coalesce into one save.
- Consumable IAP receipts remain unconsumed until the reward and pending marker are saved locally and confirmed by GamePush cloud sync. A saved `RewardGranted` marker prevents repeat grants during recovery.
- Partial production collection tracks already collected base output and pending rewarded output separately. Production XP is granted immediately in proportion to the base output collected; saved awarded-XP progress prevents rounding loss or duplicate XP across repeated partial collections.
- Manual GameReady waits for the final active scene, loaded game data, initialized UI/player inventory, and a controllable player. The persistent GamePushService owns the once-per-launch guard so a cloud-save scene reload cannot duplicate the signal.
- Customization progress caching is scoped to its owning IslandManager. A new manager invalidates the old progress object before any ownership/equip operation, including permanent-IAP recovery during the new scene's Awake.
- GameData v6 stores island unlocks by invariant coordinate ID (`island:x:z`). Missing IDs retain scene-authored defaults, while the frozen v5 map migrates legacy indexed saves even after hierarchy reordering or added islands.
- Editor authoring remains available only through explicit `Tools/Farming Island` menu or command-line methods. Delayed/update callbacks that remain are started only inside an explicit menu command; the DOTween play-mode callback is third-party runtime cleanup, not content authoring.
- The sixteen oversized icons use an explicit WebGL-only 256 max size with normal automatic platform compression; source PNG and non-WebGL importer settings stay unchanged. No atlas was added because resizing alone addresses the measured footprint without new asset-management risk.
- Graphics presets now scale render resolution, LOD bias, HDR, MSAA, SSAO, shadow type/resolution/distance/cascades. Low and Medium remove shadows/SSAO/HDR; High is the balanced default; Ultra preserves the former maximum settings.
- URP depth priming and intermediate texture allocation use Auto rather than Forced/Always.

# Completed
- Added reusable trap/passive-resource system and fish-trap UI/save/load flow.
- Added local debug button for +100 diamonds.
- Hid recipes requiring unavailable Level01 ingredients without deleting recipe assets.
- Rebalanced kitchen dish prices, with extra value for fish/crab/honey chains.
- Split windmill progression from the generic production curve and softened L5.
- Changed order-board lifecycle to longer batch refreshes while preserving accepted orders.
- Replaced exponential daily coin rewards with capped economic-stage rewards.
- Reworked XP sources: manual collection, production per batch, and cooking by recipe complexity; automatic output quantity and AutoSell no longer grant XP.
- Rebalanced the farm-crop price curve to Tomato 5, Corn 7, Eggplant 10, Carrot 15, Radish 22, Aloe 32, Daikon 48, Millet 70, Cactus 100.
- Rebalanced animal products and upgrades: category income rises with habitat tier, late product prices were raised, and first animal upgrades now have meaningful 10% timer reductions with lower costs.
- Prevented VIP/IAP cosmetics from entering the random-reward candidate pool.
- Repriced all 222 ordinary cosmetic items as a 1.52M-coin optional sink based on visual distinctiveness rather than catalog order.
- Fixed apiary/crab-trap collection so partial production-cycle progress survives collection.
- Replaced the legacy settings UI with a localized reference-style window containing SFX/music sliders and Low/Medium/High/Ultra graphics presets, authored as an editable `SettingsWindow.prefab` instead of generated at runtime.
- Added WebGL IndexedDB flushing, 30-second autosave, focus/pause/quit fallbacks, save reentrancy protection, and immediate checkpoints for purchases, construction, rewards, upgrades, orders/sales, and valuable passive/production collections.
- Added serialized GamePush sync requests and crash-safe consumable delivery/recovery. Permanent IAP remains recoverable through its unconsumed platform entitlement.
- Added partial collection across production, kitchen bonus portions, animals, passive producers, fruit trees, worker storage, trap collect-all, resource nodes, and fishing. Remaining stored production survives save/load and partial collection shows the existing inventory-full notification.
- Added a manual GamePush GameReady signal after SDK readiness and final gameplay/UI initialization, with cloud-reload protection and exactly-once behavior.
- Rebound persistent customization state and scene references after reload so cloud equipment is applied to the new player and later purchases/equips save into the new GameData.
- Added stable-ID island unlock persistence plus a verified 122-entry migration map for all pre-v6 Level01 saves; the legacy bool list is still written for downgrade compatibility.
- Removed all project-open/script-reload/import authoring hooks under Assets. Prefab/data/scene builders, decorators, test-scene generation, RBX import settings, and Tutorial layout changes now require an explicit action.
- Enabled 256x256 WebGL overrides for all 16 oversized building/construction icons. Worst-case RGBA32 footprint at that size is about 4 MiB total before any platform compression, down from the historical ~96 MiB measurement.
- Connected the four existing graphics buttons to complete runtime URP profiles and made shadow selection survive scene changes.

# Next
- Continue with the next pre-release backlog item selected by the user.
- In a hosted WebGL build, compare Low/Medium/High/Ultra FPS and water/post-processing visuals on a weak PC and phone; keep Opaque/Depth Texture enabled unless those checks justify changing them.

# Issues
- Unity script compilation passes. A real hosted WebGL/GamePush session was not available, so the platform loading-state and cloud-reload cosmetic scenarios remain manual smoke tests.
