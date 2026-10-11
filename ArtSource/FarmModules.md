# Modular farm visuals

The ready prefabs are in `Assets/FarmingIsland/Prefabs/Farming/Modules`.
They are already assigned to the `FarmVisual` component on `Farm.prefab`.
The game instantiates these shared models; it does not create or combine meshes.

| Prefab | Footprint and orientation |
| --- | --- |
| FarmBaseCenter | 1x1, flat top, height 0.045 |
| FarmBaseEdge | 1x1, outer slope faces local +Z |
| FarmBaseCorner | 1x1, outer slopes face local +X/+Z, chamfered corner |
| FarmFurrowNew | Middle segment along parent X after its authored rotation; width 0.76, crest height about 0.096 |
| FarmFurrowEndNew | Tapered row end towards parent -X after its authored rotation; matching interior profile at +X |

Base pivots are at the bottom center: local (0,0,0), with identity rotation/scale.
Furrow prefab rotation and scale are preserved, including FBX axis conversion.
Their saved root positions are ignored; mesh bounds align each segment to its cell.
Replacement prefabs need MeshRenderer/MeshFilter parts and
must not contain colliders or gameplay scripts. Keep the same footprint and
orientation so adjacent module profiles meet. The supplied models use explicit
hard normals and a shared URP Simple Lit material.

## Inspector

Select a Farm and edit its separate **Farm Visual** component:

- **Enable Visuals** switches between modular pieces and the original Soil plane.
- **Center / Edge / Corner Prefab** choose the base modules.
- **Enable Furrows / Furrow Prefab** control the middle ridge modules.
- **Furrow End Prefab** replaces the first and last module of each row; the last
  end rotates 180 degrees. Leave it empty to use the middle module throughout.
- **Furrow Direction** chooses rows along farm-local X (length) or Z (width).
- **Base Height Offset** moves the entire visible base vertically.
- **Furrow Height Offset** positions the ridge relative to the base offset.
- **Furrow Width Scale** scales the ridge cross-section, including both ends.
- **Use Custom Colors** enables separate dry/wet base and furrow colors.
  Disable it to retain the original Soil dry/wet variants, with a darker furrow tint.

Inspector changes rebuild only the visible modules during Play Mode, leaving
plants, soil states, colliders and animations intact. To keep runtime tuning,
Copy Component on Farm Visual before stopping, then Paste Component Values onto
the same component after stopping and save the scene or apply the prefab override.

## Integration and limits

Supported farm sizes are the existing 2..6 cells in each direction. Corners and
edges rotate automatically; parenting handles the farm's transform and rotation.
There is one base and at most one ridge segment per Soil. A row of N cells has
two end modules and N-2 middle modules: a 2-cell row is End-End, a 3-cell row is
End-Middle-End. Only row ends are inset by 0.18 units; internal segments join at
unit boundaries. Bounds determine length scaling and offset, so longer end models
fit inside the field. The two supplied FBX models and Example prefab are unchanged.
Different modules need matching cross-section profiles and axis-aligned authored
rotation so their seams meet.

All gameplay coordinates stay unchanged, including crop root height. Large visual
height offsets can therefore obscure the lower part of plants. No extra colliders
are created. The existing scale/drop animation runs on Soil and carries its pieces.
Plants remain first children; the Soil spawn paths explicitly preserve that order.

The default 6x5 field has 30 base and 30 ridge renderers, using
five shared model meshes and one shared material. It trades extra renderers for
independently colored wet/dry cells and the existing cell animation. Browser/mobile
FPS has not been benchmarked.

The current furrows use the user-authored `FarmFurrow.fbx` and `FarmFurrowEnd.fbx`
through the New prefabs. The base models remain the OBJ files in the same folder.
`create_farm_modules.py` exports the original OBJ set offline with standard Python;
it does not regenerate the user-authored FBX models or change the assigned prefabs.
