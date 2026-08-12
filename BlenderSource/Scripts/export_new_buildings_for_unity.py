import bpy
import json
import os
import re


COLLECTION_EXPORTS = {
    "Kitchen": "Kitchen.fbx",
    "Sawmill": "Sawmill.fbx",
    "stoneCutter": "StoneCutter.fbx",
    "workbench": "Workbench.fbx",
    "windmill": "Windmill.fbx",
    "house": "House.fbx",
    "jamStation": "JamStation.fbx",
    "pickleStation": "PickleStation.fbx",
}

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", ".."))
EXPORT_DIRECTORY = os.path.join(
    PROJECT_ROOT,
    "Assets",
    "FarmingIsland",
    "Models",
    "Generated",
    "NewBuildings",
)


if os.path.basename(bpy.data.filepath).lower() != "newbuildings.blend":
    raise RuntimeError(f"Expected NewBuildings.blend, active file is: {bpy.data.filepath}")

missing_collections = set(COLLECTION_EXPORTS) - set(bpy.data.collections.keys())
if missing_collections:
    raise RuntimeError(f"Collections missing: {sorted(missing_collections)}")

os.makedirs(EXPORT_DIRECTORY, exist_ok=True)


def walk_layer_collections(layer_collection):
    yield layer_collection
    for child in layer_collection.children:
        yield from walk_layer_collections(child)


layer_collections = list(walk_layer_collections(bpy.context.view_layer.layer_collection))
previous_layer_visibility = [
    (layer_collection, layer_collection.exclude, layer_collection.hide_viewport)
    for layer_collection in layer_collections
]
previous_collection_visibility = {
    collection_name: (
        bpy.data.collections[collection_name].hide_viewport,
        bpy.data.collections[collection_name].hide_render,
    )
    for collection_name in COLLECTION_EXPORTS
}
for layer_collection in layer_collections:
    if layer_collection.collection.name in COLLECTION_EXPORTS:
        layer_collection.exclude = False
        layer_collection.hide_viewport = False
for collection_name in COLLECTION_EXPORTS:
    collection = bpy.data.collections[collection_name]
    collection.hide_viewport = False
    collection.hide_render = False

previous_active = bpy.context.view_layer.objects.active
previous_selection = {obj.name: obj.select_get() for obj in bpy.context.scene.objects}
previous_visibility = {
    obj.name: (obj.hide_get(), obj.hide_viewport, obj.hide_render)
    for obj in bpy.context.scene.objects
}
previous_mode = bpy.context.object.mode if bpy.context.object else "OBJECT"
if bpy.context.object and bpy.context.object.mode != "OBJECT":
    bpy.ops.object.mode_set(mode="OBJECT")

report = {}
for collection_name, filename in COLLECTION_EXPORTS.items():
    collection = bpy.data.collections[collection_name]
    mesh_objects = sorted(
        (obj for obj in collection.all_objects if obj.type == "MESH"),
        key=lambda obj: obj.name,
    )
    if not mesh_objects:
        raise RuntimeError(f"Collection '{collection_name}' contains no mesh objects")

    bpy.ops.object.select_all(action="DESELECT")
    for obj in mesh_objects:
        obj.hide_set(False)
        obj.hide_viewport = False
        obj.hide_render = False
        obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_objects[0]

    filepath = os.path.join(EXPORT_DIRECTORY, filename)
    result = bpy.ops.export_scene.fbx(
        filepath=filepath,
        check_existing=False,
        use_selection=True,
        object_types={"MESH"},
        use_mesh_modifiers=True,
        use_mesh_modifiers_render=True,
        mesh_smooth_type="FACE",
        use_subsurf=False,
        use_mesh_edges=False,
        use_tspace=False,
        use_triangles=True,
        use_custom_props=False,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        use_space_transform=True,
        bake_space_transform=False,
        axis_forward="-Z",
        axis_up="Y",
        path_mode="RELATIVE",
        embed_textures=False,
        add_leaf_bones=False,
        bake_anim=False,
    )
    if "FINISHED" not in result:
        raise RuntimeError(f"FBX export failed for {collection_name}: {result}")

    triangles = 0
    vertices = 0
    for obj in mesh_objects:
        obj.data.calc_loop_triangles()
        triangles += len(obj.data.loop_triangles)
        vertices += len(obj.data.vertices)

    file_size = os.path.getsize(filepath)
    if file_size <= 0:
        raise RuntimeError(f"Exported FBX is empty: {filepath}")
    report[collection_name] = {
        "file": filepath,
        "objects": [obj.name for obj in mesh_objects],
        "vertices_source": vertices,
        "triangles_export": triangles,
        "bytes": file_size,
    }

# Restore the user's viewport state and selection.
bpy.ops.object.select_all(action="DESELECT")
for name, selected in previous_selection.items():
    obj = bpy.data.objects.get(name)
    if obj:
        obj.select_set(selected)
for name, state in previous_visibility.items():
    obj = bpy.data.objects.get(name)
    if obj:
        hide, hide_viewport, hide_render = state
        obj.hide_set(hide)
        obj.hide_viewport = hide_viewport
        obj.hide_render = hide_render
for collection_name, (hide_viewport, hide_render) in previous_collection_visibility.items():
    collection = bpy.data.collections.get(collection_name)
    if collection:
        collection.hide_viewport = hide_viewport
        collection.hide_render = hide_render
for layer_collection, exclude, hide_viewport in previous_layer_visibility:
    layer_collection.exclude = exclude
    layer_collection.hide_viewport = hide_viewport
if previous_active and previous_active.name in bpy.data.objects:
    bpy.context.view_layer.objects.active = previous_active

print(json.dumps({
    "status": "exported_new_buildings_for_unity",
    "directory": EXPORT_DIRECTORY,
    "format": "FBX",
    "axis_forward": "-Z",
    "axis_up": "Y",
    "triangulated_on_export": True,
    "source_blend_modified": False,
    "exports": report,
}, ensure_ascii=False, indent=2))
