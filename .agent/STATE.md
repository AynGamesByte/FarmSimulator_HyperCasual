# Goal
Continue the requested release-safe gameplay/UI improvements for the Unity WebGL game.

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

# Next
- Await the user's next task; fruit trees and currently hidden recipes remain deferred until the user adds those sources.

# Issues
- No known issue in the latest change. Unity-compatible Roslyn compilation passed; only two pre-existing obsolete API warnings were emitted.
