# Goal
Complete: add inexpensive local foam deformation to Stylized Ocean Water Lite and create separate presets while preserving all user tuning and a flat surface.

# Relevant Files
Assets/FarmingIsland/Shaders/Stylized Ocean Water Lite.shader
Assets/FarmingIsland/Materials/Environments/StylizedOceanWater_Lite.mat
Assets/FarmingIsland/Materials/Environments/WaterPresets/StylizedOceanWater_UserOriginal.mat
Assets/FarmingIsland/Materials/Environments/WaterPresets/StylizedOceanWater_Calm.mat
Assets/FarmingIsland/Materials/Environments/WaterPresets/StylizedOceanWater_Tropical.mat
Assets/FarmingIsland/Materials/Environments/WaterPresets/StylizedOceanWater_Roblox.mat

# Established Facts
Unity6000.3.6f1 / URP17.3.0, WebGL target. Shader/material GUIDs preserved. Source maps512 shared across all presets.
Shader still uses one pass, four texture samples and one depth sample. New deformation reuses the two existing moving noise samples to offset foam UVs locally, with opposite offsets for the second layer. No sin, new samplers, vertex displacement, runtime controller or shader variants.
Control: Foam shape distortion (tiles), _FoamDistortion. Default0 preserves previous appearance. Current user material enabled at .075; all other settings exactly preserved against tmp/ocean-user-settings-before-deformation.mat.
UserOriginal is an exact snapshot of user tuning with distortion0. Calm .045, Tropical .09, Roblox .13; new presets use depth tint distance2.5 to reduce bright underwater bridge support streaks. User's distance10 retained.
Scene Level01 and previous SimpleWater/SimpleWater_Original bytes unchanged. No scene assignment changes, saves, Git commits or branches.

# Decisions
Preserve user material tuning and separate original snapshot. Offer separate editable materials, not a runtime preset system. Deformation speed follows existing Highlight noise A/B scroll speeds to avoid additional texture samples.
Native Assets/Refresh IDs must be resolved dynamically. Preview uses NewPreviewScene, synchronous shader compilation and warmup render; never PlayMode.

# Completed
Implemented 9-line shader extension and added only new float to user's current material. Created four material assets and folder via Unity, with generated GUIDs/metas.
Shader import/render passed without errors/messages. Compared materials in identical ocean views; inspected Tropical shoreline and narrowed tint zone only in new presets.
Verified deformation with fixed foam UVs and glints/shore noise disabled: strength0 produced identical cropped images at phases0/12, enabled .075 produced clear pixel differences. User settings and UserOriginal snapshot exactly match original after excluding new float/name.
Evidence: tmp/ocean-deformation-report.json and tmp/ocean-deformation-validation.json. Comparison tmp/ocean-presets-comparison.png. Shape-only demonstration tmp/ocean-deformation-demo.gif (accelerated4x, foam scrolling disabled).
Removed temporary editor script/meta, retained validation source outside Assets. Final Unity refresh completed with no new C# or shader errors.

# Next
No remaining implementation work; deliver preset links, strength control and validation/performance limits.

# Issues
No live gameplay or WebGL build/FPS benchmark. Only arithmetic added; no precise browser performance claim.

