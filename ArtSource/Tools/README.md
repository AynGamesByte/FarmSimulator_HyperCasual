# Rare / Premium tools

Six tools per tier: SeedBag, WateringCan, axe, pickaxe, FarmScythe and FishingRod.

- Rare: blue enamel, pale metal, icy blue inset shields.
- Premium: violet enamel, gold framing, mint gemstones and more angular silhouettes.
- Unity meshes: `Assets/FarmingIsland/Models/Tools/{Rare,Premium}/*.asset`.
- Standalone prefabs: `Assets/FarmingIsland/Prefabs/Tools/{Rare,Premium}/*.prefab`.
- Every prefab uses the existing `Assets/FarmingIsland/Materials/Palette.mat` and one renderer/submesh.
- No particles, extra materials, runtime model generation or per-frame work.
- Cost: 226–676 triangles per tool.

## Integration

`Player.prefab` contains six `toolMeshVariants` mappings, keyed by the original mesh asset (not object names or tool array order). `SpecialGoodsToolAppearance` swaps `MeshFilter.sharedMesh` when the existing purchase/save-loading path calls `Apply`. Default restores the original meshes. Unmapped legacy renderers retain the previous tint fallback.

The open Level01 player inherits these mappings, including the scene-only axe and pickaxe. Existing save flags, purchase prices, rewards, animations, base tool prefabs and base models are unchanged. No scene file was edited.

## Attachment compatibility

Meshes use the exact local coordinates of their originals. The new prefabs copy each base prefab's transform; axe and pickaxe intentionally retain the base scale of 275. Swap the mesh on an existing tool to keep its character-specific attachment.

The original shaft/grip triangles, bag neck/mouth/tie, watering-can handle and spout, fishing-rod shaft and line guides were retained. Blade tips and overall tool lengths remain at the original reach; decorative heads and bodies are somewhat thicker. UVs sample the shared palette at pixel centres.

## Authoring

- `base_tools.json`: reference geometry extracted through Unity (read only).
- `build_tool_tiers.py`: generates the authored geometry in original Unity local space.
- `tool_tiers.json`: intermediate source for the native Unity mesh assets.
- `ToolTiers.blend`: editable gallery; object transforms arrange and normalise the display, mesh data retains source proportions. The palette texture is packed into this authoring file.
- `ToolTiers_Preview.png`: Blender comparison.
- `UnityPreview.png`: actual native mesh/Palette rendering in Unity.

Rebuild from the repository root with `python ArtSource/Tools/build_tool_tiers.py`, then select **Tools > Farming Island > Rebuild Rare and Premium Tools** in Unity. Existing asset GUIDs are preserved. This updates only the twelve variant meshes/prefabs and the player's six mesh mappings.

Optional Blender render: `blender -b --factory-startup --python ArtSource/Tools/preview_tools.py -- ArtSource/Tools/tool_tiers.json ArtSource/Tools/ToolTiers_Preview.png`.

## Validation

`GeometryValidation.txt` records exact preservation of source triangle coordinates and valid geometry. `UnityValidation.txt` records actual Edit Mode execution: twelve asset/material/attachment checks, 42 style-swap cases, restoration, inactive tools, no legacy tint on authored meshes, and Level01 inheritance.

The purchase UI, complete gameplay animation playback and a WebGL build were not run. No save data was changed for validation.
