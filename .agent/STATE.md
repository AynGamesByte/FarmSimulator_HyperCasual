# Goal
Complete: add rarity, speed and storage upgrades to apiary/crab trap, including rare honey and rare crab chosen explicitly by the user.

# Relevant Files
Assets/FarmingIsland/Scripts/Traps/TrapBuilding.cs
Assets/FarmingIsland/Scripts/Traps/TrapConfig.cs
Assets/FarmingIsland/Scripts/Editor/SpecialBuildSitesSetup.cs
Assets/FarmingIsland/Resources/Traps/Apiary.asset and CrabTrap.asset
Assets/FarmingIsland/Resources/Items/RareHoney.asset and RareCrab.asset
Assets/FarmingIsland/Scenes/Level01.unity
Validation: tmp/trap-upgrades-author.txt, trap-upgrades-test.txt, trap-upgrades-static.txt
Baselines: tmp/trap-upgrades-before/ and trap-upgrades-before-hashes.json
Temporary helper source: tmp/TrapUpgradeTask.cs

# Established Facts
Unity6000.3.6f1 compiled changed runtime/editor scripts. Authoring and isolated Editor checks passed.
Both scene sources now use TrapBuilding instead of PassiveResourceProducer on same BuiltRoot, preserving existing models/colliders/site bindings/interactionPoint/popup offsets. Shared prefab remains unchanged and countdown hidden.
Existing UI script, producer script, FishTrap config and normal Honey/Crab assets byte-preserved against this task baseline.
Scene diff confined to two component replacements, BuiltRoot component lists and fish serialized popup default.
Elevated native commands needed because sandbox shell/apply_patch unavailable. Refresh via tmp/refresh-farm-modules.ps1.

# Decisions
Reuse existing fish slotted saves/upgrades; no parallel system. Old PassiveResources timestamps migrate only when no TrapBuildings record exists, retaining normal stored products and partial cycle/full-cap behavior. Old entries retained, saved trap record prevents duplicate imports.
Honey speed120->100->80->60sec; crab180->150->120->90sec. Storage5->6. Rare chance5->8->12->18%. Costs reuse fish progression.
Distinct rare items, same existing icon/stack64, bilingual names, sale prices700/2400 (double normal); existing UI rare badge differentiates them.
Preserve legacy collection quest events/harvest popup for converted sources. Explicit editor setup now creates TrapBuilding for new apiary/crab sites.
All work local; no commits/pushes/branches or subagents.

# Completed
Created four assets with Unity-generated GUIDs; targeted scene conversion and one-time save migration implemented.
Executed actual tab/upgrade/collection button callbacks: exact coin/plank/stone costs, all levels, insufficient-resource failure, max-level disabled, speed cycle percentage, sixth slot, rare badge/item collection, inventory limits, collection quests, player control restored.
Executed migration checks for empty/partial/full/future/fresh timestamps and repeat loads without duplication; actual SaveSystem serialization restores all upgrades, rare items and cycle progress. Fishing regression and seeded loot rolls passed.
Isolated fake manager used in-memory data and isSaving=true guard, preventing disk/cloud writes; singleton/random/main-scene state restored. Main scene dirty flag preserved by tests.
Static scene/GUID/preservation assertions passed. Temporary Assets editor helper/meta removed; final Editor compilation excludes the helper. Unique new item IDs verified.

# Next
Complete. User may check presentation and interaction in Play Mode.

# Issues
No Play Mode or WebGL build executed. Isolated Editor execution validates logic/buttons/serialization, not live gameplay presentation.
