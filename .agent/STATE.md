# Goal
Completed: safely pop a swimming/embedded buyer upward when the purchased island appears through him, preventing growing colliders from trapping or deforming the player.

# Relevant Files
Assets/FarmingIsland/Scripts/Island/Island.cs
Assets/FarmingIsland/Scripts/Core/PlayerController.cs
Assets/FarmingIsland/Scripts/Island/Purchaser.cs
Baseline: tmp/island-emergence-before/ and island-emergence-before-hashes.json.
Validation: tmp/island-emergence-verify.txt, tmp/island-emergence-static.txt; temporary helper source retained only in tmp/IslandEmergenceTask.cs.

# Established Facts
Island appearance uses jump2 and scale0->1 over1s. CharacterController height1.9/radius.4, gravity-9.81, swimming visual offset-.65. Solid body is BoxCollider on Colliders child, size8x8x8 center0,-4,0 for all3 island prefabs. Bridges have no such body. Level01 water top is -1; island surface0.
Existing Start/isActivating guard prevents duplicate prop initialization. Prior farm held-action/speed changes preserved. Unity refresh uses tmp/refresh-farm-modules.ps1; elevated tools needed in this session.

# Decisions
Purchaser tracks actual triggering player and passes it to Activate(player), preserving parameterless Activate(). Enable target at full authored size, read bounds before scale0; synchronous setup finishes before next render/physics frame.
Only capsule footprints intersecting the island at/below its top or swimming receive the burst. Ignore only active solid colliders of that island; preserve triggers, other islands and preexisting ignored pairs. Move feet just above future surface without controller toggling or changing yaw, leave swimming, apply upward velocity sqrt(2g*max(jumpHeight,islandEmergenceHeight)). Normal movement/gravity/jump animation and existing visual blend provide landing.
Owned collision pairs restored on appearance completion/kill or Player.OnDisable. No new managers/assets/UI, no commits/branches/push/subagents.

# Completed
Follow-up: height exposed as serialized PlayerController.islandEmergenceHeight under Jump & Swimming, default2.6. Existing Jump Height minimum retained, hidden+.6 addition removed, Island uses two-argument method. Unity runtime assembly compiled, targeted checks passed, Player prefab/Level01 unchanged. Baseline tmp/island-emergence-height-before-hashes.json.
Three scoped runtime edits compiled in Unity. Actual Editor physics at120Hz over2s with real Player/Island01/02/03 prefabs and manual DOTween advancement: impulse, upright landing, no horizontal drift, ignore survival through scale0, completion/kill/disable cleanup, exact buyer tracking, outside/above untouched, edge/embedded impulses, preexisting unrelated ignore preserved, single prop initialization. All PASS, no Unity errors during final run. Test IProps replaced by isolated probe; gravity advanced manually, no full gameplay purchase or WebGL build.
User explicitly authorized stopping Play Mode for checks; Unity left stopped. Test fixtures used additive scene and fake save guard, quest listeners absent; original scene/random/tweens/singleton restored.
Targeted diff whitespace check passed. Player/island/bridge prefabs, Level01 and IslandManager hashes unchanged from baseline. Temporary Editor helper and generated meta removed from Assets.

# Next
No required implementation remains. User can verify visual feel in normal Play Mode.

# Issues
Full Play Mode gameplay and WebGL build not executed for this change. Final Editor DLL checked: temporary helper/probe absent; no remaining blockers.


