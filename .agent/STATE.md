# Goal
Complete: create a lightweight URP/WebGL shader and separate material based on AureDevGames M_StylizedOceanWater, with scrolling texture layers and no vertex waves.

# Relevant Files
Assets/FarmingIsland/Shaders/Stylized Ocean Water Lite.shader (+meta)
Assets/FarmingIsland/Materials/Environments/StylizedOceanWater_Lite.mat (+meta)
Assets/FarmingIsland/Textures/Water/OceanNoise.png (+meta)
Assets/FarmingIsland/Textures/Water/OceanFoam.png (+meta)
Assets/AureDevGames/Water Stylized Shader Orto & Perspective Camera/PresetMaterials/M_StylizedOceanWater.mat
Assets/FarmingIsland/Scenes/Level01.unity

# Established Facts
Unity6000.3.6f1 / URP17.3.0 / WebGL target. Pipeline depth enabled, Level01 camera uses pipeline depth setting. New shader GUID c7873d71640ab71489b3bb9cfc70482b, material GUID4cf82d3081911ad4badf37785d7bc6cc.
Original preset retains obsolete saved BaseColor/WaterAlpha/FoamBlend/Fresnel fields absent from its actual Unlit shader. Its visible water tint is ShallowColor; copied this to new material and matched foam strength visually (.33).
New textures copy original perlin/voronoi content, import as linear repeating mipmapped masks, max512 on WebGL/Standalone. Unity generated GUIDs.
SimpleWater.mat, SimpleWater_Original.mat, Level01 scene and original texture import settings remain identical to task baselines. Original AureDev preset hash changed during editor activity (mtime19:58:17); task never writes it directly. Preserve that state, do not undo it.

# Decisions
New material is ready but not assigned to scenes. Preserve earlier materials and user settings; Water still uses SimpleWater. No Git changes, runtime scripts, pipeline changes or scene/save writes.
One pass, four texture samples plus one shared scene-depth sample. Four independent scrolling layers, sun glints, grazing tint, shallow tint, shore foam and fog. No vertex waves, scene-color/refraction, reflections, UV sin distortion or extra-light loops.
Native Unity Assets/Refresh IDs change; resolve dynamically. Preview uses NewPreviewScene and Camera.Render with synchronous shader compilation and warmup render after changing shaders in same editor update.

# Completed
Implemented shader and separate material. Created and configured two512 texture copies through Unity AssetDatabase.
Unity import and isolated original/candidate/shore/perspective/orthographic renders passed with no shader messages/errors, one material pass. Offset-advanced image differs as expected. Mesh vertices remain unchanged in shader.
Preview report tmp/ocean-lite-report.json, final appearance tmp/ocean-lite-preview.png; shore and orthographic images nearby. Shader sample count statically verified. Scene dirty state preserved (already true) and scene file unchanged.
Removed temporary editor code and meta; validation source retained outside Assets in tmp/OceanLitePreviewTask.cs. Final native refresh requested.

# Next
Deliver shader/material paths, preview, application instruction (assign material to Water) and validation limits.

# Issues
No live gameplay or WebGL build/benchmark performed; render used editor DX12 with WebGL as active build target.
