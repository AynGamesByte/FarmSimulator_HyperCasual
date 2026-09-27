# Goal
Create Rare and Premium visual sets for all six tools and connect them to the existing purchase-style switch.

# Relevant Files
- Assets/FarmingIsland/Models/Tools/{Rare,Premium}/ (12 native Mesh assets)
- Assets/FarmingIsland/Prefabs/Tools/{Rare,Premium}/ (12 prefabs)
- Assets/FarmingIsland/Prefabs/Characters/Player.prefab
- Assets/FarmingIsland/Scripts/Core/PlayerController.cs
- Assets/FarmingIsland/Scripts/Tools/SpecialGoodsToolAppearance.cs
- Assets/FarmingIsland/Scripts/Editor/ToolTierAssetBuilder.cs
- ArtSource/Tools/ (authoring, Blender gallery, previews and validation reports)

# Established Facts
- Six tools: SeedBag, WateringCan, axe, pickaxe, FarmScythe, FishingRod.
- Source axe/pickaxe meshes are tiny; their standalone prefabs use scale 275. Preserve original local mesh coordinates for runtime swapping.
- Level01 has scene-only axe/pickaxe; all six source mesh mappings are inherited from Player.prefab.
- Existing SpecialGoodsProgression.ToolStyle and Changed event already handle purchase/save loading.
- User explicitly approved connecting the new models to the existing switch.

# Decisions
- Rare: blue/pale metal. Premium: violet/gold/mint gems.
- One shared Palette.mat, one renderer/submesh, 226-676 triangles per tool. No effects or runtime generation.
- Match variants by source Mesh reference; replace sharedMesh only. Default restores the original; unmapped tools retain legacy tint fallback.
- Base tools, animations, gameplay/purchase/save logic, Farmer.prefab and scene files unchanged.
- All work local; no commits or branches.

# Completed
- Authored twelve meshes and standalone prefabs with preserved grips and tool reach.
- Added six serialized mappings to Player.prefab and integrated mesh swapping.
- Unity compiled; Edit Mode verified all variants, material/transform preservation, 42 switch cases, inactive tools, default restoration, no legacy tint and Level01 inheritance.
- Exact preserved source triangle coordinates checked; comparison renders reviewed in Blender and Unity.
- Documented regeneration and limits in ArtSource/Tools/README.md.
- Removed temporary helpers and outputs; final focused diff is clean.

# Next
- User can inspect the two prefab folders and ArtSource/Tools/ToolTiers_Preview.png.

# Issues
- Full gameplay animations, purchase UI and WebGL build were not executed. Save data untouched.
