# Goal
Completed: looping airborne/falling animation from Jump frames15..24 and back, connected after the initial Jump until landing/swimming.

# Relevant Files
Assets/FarmingIsland/Animations/Clips/FallLoop.anim and .meta (new native assets)
Assets/FarmingIsland/Animations/Controllers/Player.controller (only existing gameplay asset changed)
Preserved: Jump.fbx/.meta, PlayerController.cs, Player prefab, Level01, controller meta/GUID.
Baseline tmp/fall-loop-before/Player.controller and tmp/fall-loop-before-hashes.json.
Reports tmp/fall-loop-inspect.txt, fall-loop-build.txt, fall-loop-verify.txt, fall-loop-static.txt.
Visual QA tmp/fall-loop-poses.png; author/verification helper retained only in tmp/FallLoopTask.cs.

# Established Facts
Source Jump is Humanoid, 30fps, .8666667s/26 frames; requested segment15..24 exists. New FallLoop is .6s, 18 frame intervals/19 endpoint keys, 130 numeric curves. First/last pose identical; reversals have zero tangents.
PlayerController enters Jump for LocomotionMode.Jumping and keeps that mode throughout airtime. Existing CrossFade switches to Idle/Move on landing and Swimming in water; no runtime C# edits needed. Existing islandEmergenceHeight Inspector setting preserved.
Native elevated tools needed; Unity refresh tmp/refresh-farm-modules.ps1. No commits/branches/push/subagents.

# Decisions
Native .anim created and state graph edited via Unity Editor APIs, preserve source Humanoid/root settings. Curves sample15->24->15 at source fps; repeated Fall has no gameplay events. State Fall has cycleOffset.5 to enter at24 going backward after original Jump. Jump->Fall exitTime1, fixed.06s blend, ordinary interruption settings. Landing/swimming remain script-driven.
Do not change existing CrossFade to shorten tests. During automatic transition, Swimming can remain the next blended state beyond.5s; verify selection and completed/stable result instead of only current-state name too early.

# Completed
Clip authored/imported and linked to native Animator state. Existing other states/transitions preserved via Editor JSON comparison. Source/defaults/GUID/prefab/scene/runtime-script hashes unchanged; controller diff contains only new Fall state/link/Jump transition plus Unity empty-value whitespace normalization.
Final checks PASS: all130 curves exact forward/reverse frame matches and continuous seams; actual avatar all19 poses match source via PlayableGraph. Actual Animator/PlayerController loops across multiple cycles and exits to Move/Idle/Swimming; water jumps restart Jump; landing/water immediately before/after transition selects proper target and completes. Native tests in isolated Editor scene, animation events disabled only in fixture to avoid unrelated audio managers. No Unity errors in final run, original scene/dirty state restored.
Visual strip rendered with CPU BakeMesh snapshots to bypass per-frame Editor skinning cache; actual15,18,21,24,21,18,15 poses viewed, first/end match. No per-frame code/allocations added to runtime.
Temporary Editor helper and generated meta removed from Assets. Whole Play Mode gameplay/WebGL build not run.

# Next
No required work remains; user can preview FallLoop.anim or test in normal Play Mode.

# Issues
Final Editor DLL checked: temporary helper absent. No blockers; full gameplay/WebGL build not run.

