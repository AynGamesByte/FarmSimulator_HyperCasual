# Goal
Use the user's FarmFurrowNew and FarmFurrowEndNew prefabs for rows End-Middle-...-End, preserving gameplay and existing tuning.

# Relevant Files
Assets/FarmingIsland/Scripts/Farming/FarmVisual.cs
Assets/FarmingIsland/Prefabs/Farming/Farm.prefab
Assets/FarmingIsland/Prefabs/Farming/Modules/FarmFurrowNew.prefab (preserve)
Assets/FarmingIsland/Prefabs/Farming/Modules/FarmFurrowEndNew.prefab (preserve)
Assets/FarmingIsland/Prefabs/Farming/Modules/Example.prefab (preserve)
Assets/FarmingIsland/Models/Farming/FarmFurrow.fbx and FarmFurrowEnd.fbx (preserve)
ArtSource/FarmModules.md
tmp/FarmFurrowEndsTask.cs and tmp/farm-furrow-ends-report.json (validation evidence)

# Established Facts
Middle is a root MeshFilter/Renderer prefab variant: authored rotation converts FBX plane to parent X/Z, length1, width.76, crest.09641. Root saved X2.83076 is authoring placement.
End variant has matching inner section at parent X+.5, tapers towards -X with bounds[-.622054,.5]. Authored rotation differs from exact axis conversion by .02deg; seam tolerance accounts for this. Example mirrors opposite end with180yaw and repeats at roughly unit spacing.
Soil spawn code already preserves crop child0. Modules inherit Soil appearance animation and color/shadow callbacks. Original colliders/grid remain untouched in this follow-up.
All work local; no commits/branches. Unrelated existing user changes and tmp deletions untouched.

# Decisions
Add one optional Furrow End Prefab field. Replace first/last segments, mirror last180deg. No extra visual objects compared to previous implementation.
Preserve furrow prefab rotation/scale, ignore saved root position. Cache bounds per prefab from MeshFilter.sharedMesh.bounds only (no runtime vertex reads/mesh generation). Fit each segment to one cell; keep existing.18 row-end inset; preserve height/width profiles.
Keep all Inspector tuning, colors and Play Mode live rebuild. Configure the existing Farm prefab through Unity PrefabUtility; do not edit user module prefabs/models/Example/scenes.

# Completed
Inspected new prefabs/Example and actual Unity mesh points in a read-only temporary task. Unity currently in Edit Mode.
Implemented optional end selection, mirroring, authored orientation and bounds alignment. Updated guide for new modules/pivots/limits.
Assigned both New prefabs in Farm.prefab through Unity; preserved all other settings. All50 size/direction combinations passed seam, row-boundary, shared-mesh, color, crop-order, collider/transform and optional-end legacy checks. Inspected dry/top/wet renders; ends taper correctly.
Removed own temporary editor task and meta. Final Unity compilation succeeded without new errors/exceptions. Targeted diff check passed. Baseline comparison of18 files changed only FarmVisual.cs and Farm.prefab: Farm.cs/Soil.cs, user prefabs/models/import settings and all scene files unchanged.
Baseline hashes: tmp/farm-furrow-ends-before-hashes.json. Unity refresh helper: tmp/refresh-farm-modules.ps1.

# Next
Complete. User can tune Furrow Prefab/Furrow End Prefab and existing height/width/colors through Farm Visual. No commits or branches created.

# Issues
No Play Mode gameplay or WebGL build benchmark yet. Replacement models need matching profiles and axis-aligned authored orientation. Large visual height offsets may hide lower stems.
Creating then moving disposable render props marked the active editor scene dirty during QA (clean before, dirty after); no scenes saved or scene files changed. Preserve this flag rather than risk clearing any concurrent unsaved user edits.
