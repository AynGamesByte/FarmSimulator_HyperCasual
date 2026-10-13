# Goal
Follow-up: fix built farmer houses restoring as ConstructionSiteMarker while hired workers and house windows work. Preserve the previous Island.Start fix, player saves, Recorder package and user changes.

# Relevant Files
Assets/FarmingIsland/Scripts/Island/Island.cs, IslandManager.cs; Farming/Farm.cs, FarmWorkerHouse.cs; Buildings/BuildSite.cs; Quests/QuestManager.cs; Data/SaveManager.cs.
Assets/FarmingIsland/Scenes/Level01.unity; Prefabs/Farming/Farm.prefab, Buildings/WorkerHouse.prefab (inspect only).
Previous evidence: tmp/FarmAvailabilityTask.cs; tmp/farm-availability-{inspect,reproduce,validate}.txt. Previous temporary helper removed.\nCurrent evidence: tmp/BuildSiteRestoreTask.cs; tmp/build-site-restore-{inspect,reproduce,validate}.txt. Temporary helper and its own meta removed.

# Established Facts
User screenshots: Island (10) contains Corn farm with inactive Soil clones and no farmer-house construction. Other farms/build sites work. Persists after reload; tutorial was played out of order.
Before the first fix, Island.Start exited if authored IsUnlocked=false before saved unlocks were applied. Current Island.Start now waits for IsGameDataLoaded.
Farm.Awake creates inactive soils and a disabled farm trigger; IProp.Animate enables them. FarmWorkerHouse.Awake zeros BuildSite root scale; IProp.Animate restores it.
Corn scene island: position (0,0,-8), authored IsUnlocked=false, active=true, house ID worker_house_island_10. Local existing save v8 confirms island:0:-8 unlocked=true, tutorial index19 (finished), coin2855. No tutorial-specific visibility gate; save progress is intact.\nNew screenshot: tomato farmer house has hired worker and working window but model replaced by active construction marker. BuildSite.Start reads IsSiteBuilt before IslandManager.IsGameDataLoaded and caches false; BuildingManager.LoadProgress waits for data and FarmWorkerHouse loads later/use fallback, so gameplay and visual state disagree. No later visual refresh was registered. Existing local save confirms tomato house worker_house_island_3 built=true, worker level1, carried28; corn house not built. Data is intact.\nBuildSite now restores on every OnEnable through a coroutine waiting for IslandManager.IsGameDataLoaded and BuildingManager.Instance. OnDisable stops pending restoration. This handles islands disabled while loading and enabled after purchase.
Unity Editor is running. Read-only helper inspection confirmed authored references on actual scene; Editor was in Edit Mode. No recent relevant exceptions found.
Windows sandbox initialization fails (sandbox bin ACL); approved escalated PowerShell works. apply_patch cannot write here. Browser runtime also failed to start because of the sandbox issue.

# Decisions
Small local initialization fix; preserve tutorial, saved unlock/build states, economy and authored references. No resets or writes to player progress. No commits, pushes, branches, subagents or WebGL build.
Existing user changes at task start: Level01.unity, GP_PlatformSettings.asset, Packages/manifest.json, Packages/packages-lock.json, ProjectSettings/EditorSettings.asset. Preserve all.

# Completed\nFollow-up:14 reproducer checks and30 fixed checks passed in Unity Edit Mode using actual tomato/corn house objects and isolated managers. Verified built renderers, no marker/build trigger, hired-worker access, unchanged coins, unbuilt and normal construction, legacy built state, marker reuse, actual OnEnable after re-enable and canceled-load restoration. Existing player save and original scene state unchanged. Focused BuildSite diff preserves serialization/encoding.
Confirmed the bug on an isolated copy of actual Level01 corn island: early Start exits while locked, saved unlock later leaves all soils inactive and farmer-house root at zero scale. Manual prop initialization restores both. 11 reproducer checks and18 corrected lifecycle checks passed in Unity Edit Mode on actual Level01 corn farm/house with isolated managers. Saved unlocked recovery, waiting for manager-applied state, locked-state and activating-state guards, callback/location count, no coin/build mutation, exact save preservation and original scene state all verified. Changed only Island.Start to wait for IslandManager.IsGameDataLoaded before restoring unlocked props. Original BOM/CRLF preserved; focused diff-check passes.

# Next
User restarts Play Mode to confirm house model; rebuild/reload WebGL for browser verification. No save reset or repurchase required.

# Issues
No full gameplay or WebGL/IL2CPP build performed. Isolated Unity lifecycle execution confirms bug/fix; cloud/browser verification remains with user.