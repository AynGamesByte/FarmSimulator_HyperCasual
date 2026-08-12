import bpy
import datetime
import hashlib
import json
import os
import struct
from mathutils import Vector


PALETTE_NAME = "Material.001"

# Pixel centers in the project's 64x16 palette texture.
COLORS = {
    "cream_light": (29, 15),
    "cream": (29, 13),
    "cream_mid": (29, 11),
    "cream_dark": (29, 9),
    "brick_light": (21, 15),
    "brick": (21, 13),
    "brick_mid": (21, 11),
    "brick_dark": (21, 9),
    "wood_light": (31, 15),
    "wood": (31, 13),
    "wood_mid": (31, 11),
    "wood_dark": (31, 9),
    "clay_light": (33, 15),
    "clay": (33, 13),
    "clay_dark": (33, 9),
    "stone_light": (41, 13),
    "stone": (45, 11),
    "stone_mid": (45, 9),
    "stone_dark": (39, 11),
    "black": (39, 7),
    "metal": (45, 7),
    "orange": (23, 5),
    "yellow": (11, 5),
    "bread": (23, 15),
    "green": (53, 11),
    "green_pale": (49, 15),
    "red_light": (21, 15),
    "red": (5, 15),
    "red_dark": (5, 13),
    "blue_light": (15, 15),
    "blue": (15, 13),
    "blue_dark": (15, 11),
    "gold_light": (9, 15),
    "gold": (9, 13),
    "gold_dark": (9, 11),
    "timber_light": (23, 15),
    "timber": (23, 13),
    "timber_dark": (23, 11),
}

TARGETS = {
    "Sawmill": ("sawmill",),
    "workbench": ("workbench",),
    "windmill": ("windmill",),
    "jamStation": ("jamStation",),
    "pickleStation": ("pickleStation",),
}

KITCHEN_OBJECTS = {
    "OutdoorOven",
    "outdoorOvenDoor",
    "breadInBox_props",
    "Jar_props",
    "FireIron_prop",
    "CoalBag",
}

EXCLUDED_OBJECTS = KITCHEN_OBJECTS | {"house", "stoneCutter", "stone"}


def swatch_uv(key):
    x, y = COLORS[key]
    return (x / 64.0, y / 16.0)


def geometry_fingerprint(obj):
    digest = hashlib.sha256()
    mesh = obj.data
    digest.update(struct.pack("<III", len(mesh.vertices), len(mesh.edges), len(mesh.polygons)))
    for vertex in mesh.vertices:
        digest.update(struct.pack("<3d", *vertex.co))
    for edge in mesh.edges:
        digest.update(struct.pack("<2I", *edge.vertices))
    for polygon in mesh.polygons:
        digest.update(struct.pack("<I", len(polygon.vertices)))
        for vertex_index in polygon.vertices:
            digest.update(struct.pack("<I", vertex_index))
    return digest.hexdigest()


def appearance_fingerprint(obj):
    """Tracks material/UV state so the excluded Kitchen can be proven untouched."""
    digest = hashlib.sha256()
    mesh = obj.data
    for material in mesh.materials:
        digest.update((material.name if material else "<None>").encode("utf8"))
        digest.update(b"\0")
    for polygon in mesh.polygons:
        digest.update(struct.pack("<I", polygon.material_index))
    for layer in mesh.uv_layers:
        digest.update(layer.name.encode("utf8"))
        digest.update(b"\0")
        for loop in layer.data:
            digest.update(struct.pack("<2d", *loop.uv))
    return digest.hexdigest()


def object_bounds(obj):
    points = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    minimum = tuple(min(point[axis] for point in points) for axis in range(3))
    maximum = tuple(max(point[axis] for point in points) for axis in range(3))
    return minimum, maximum


def component_data(obj):
    mesh = obj.data
    adjacency = [set() for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        adjacency[a].add(b)
        adjacency[b].add(a)

    obj_minimum, obj_maximum = object_bounds(obj)
    obj_dimensions = tuple(max(obj_maximum[i] - obj_minimum[i], 1.0e-8) for i in range(3))
    vertex_component = [-1] * len(mesh.vertices)
    components = []
    unseen = set(range(len(mesh.vertices)))
    while unseen:
        start = min(unseen)
        unseen.remove(start)
        stack = [start]
        indices = [start]
        while stack:
            current = stack.pop()
            for neighbor in adjacency[current]:
                if neighbor in unseen:
                    unseen.remove(neighbor)
                    stack.append(neighbor)
                    indices.append(neighbor)

        component_index = len(components)
        for vertex_index in indices:
            vertex_component[vertex_index] = component_index
        world_coordinates = [obj.matrix_world @ mesh.vertices[index].co for index in indices]
        minimum = tuple(min(co[axis] for co in world_coordinates) for axis in range(3))
        maximum = tuple(max(co[axis] for co in world_coordinates) for axis in range(3))
        dimensions = tuple(maximum[axis] - minimum[axis] for axis in range(3))
        center = tuple((minimum[axis] + maximum[axis]) * 0.5 for axis in range(3))
        components.append({
            "index": component_index,
            "vertices": len(indices),
            "minimum": minimum,
            "maximum": maximum,
            "dimensions": dimensions,
            "center": center,
            "normalized_center": tuple(
                (center[axis] - obj_minimum[axis]) / obj_dimensions[axis]
                for axis in range(3)
            ),
            "normalized_dimensions": tuple(
                dimensions[axis] / obj_dimensions[axis]
                for axis in range(3)
            ),
        })
    return vertex_component, components


def component_variant(component, choices, salt=0):
    """Stable variation per disconnected detail; deliberately ignores face normals."""
    center = component["center"]
    seed = (
        component["vertices"] * 131
        + int(round(center[0] * 1000.0)) * 17
        + int(round(center[1] * 1000.0)) * 31
        + int(round(center[2] * 1000.0)) * 47
        + salt * 59
    )
    return choices[seed % len(choices)]


def classify_sawmill(component, face):
    index = component["index"]
    if index == 2:
        return "metal"            # circular saw blade
    if index in {13, 14}:
        return "metal"            # steel braces beside the blade
    if index in {9, 10}:
        # End grain is a material detail, not directional light shading.
        if abs(face["normal"][1]) > 0.78:
            return "timber_light"
        return "wood_mid"
    if index in {7, 8, 16, 19, 20, 21, 23, 24}:
        return "timber_light"     # feed rails, top pad and sawn boards
    if index in {0, 1, 12}:
        return "wood_dark"        # lower sled and cross-members
    return "wood"                 # main A-frame and posts


def classify_workbench(component, face):
    n = component["vertices"]
    c = component["normalized_center"]
    d = component["normalized_dimensions"]
    # Four compact foot blocks are stone; the long lower shelf remains timber.
    if c[2] < 0.09 and max(d[0], d[1]) < 0.22 and d[2] < 0.16:
        return "stone"
    # Broad boards, tabletop, backboard and legs form one warm timber family.
    if max(d) > 0.34 or d[2] > 0.24 or c[2] < 0.18:
        return "wood_mid"
    # Slender vertical islands are wooden tool handles.
    if d[2] > 0.11 and max(d[0], d[1]) < 0.14 and n < 140:
        return "wood_light"
    return "metal"                # vises, anvil, heads, wrenches and fittings


def classify_windmill(component, face):
    index = component["index"]
    c = face["normalized_center"]
    if index == 0:
        if c[2] > 0.85:
            return "gold"         # roof cap
        if c[2] > 0.54:
            return "blue"         # blue roof and eaves
        return "cream"            # plaster tower
    if index == 7:
        radial = ((c[0] - 0.50) ** 2 + (c[2] - 0.62) ** 2) ** 0.5
        if radial < 0.115:
            return "metal"        # central hub
        if face["area"] > 0.0155 and abs(face["normal"][1]) > 0.92:
            return "cream_light"  # the eight broad inset panel faces
        return "gold"             # orange timber blade frames
    if index == 6:
        return "stone"            # foundation
    if index == 1:
        return "timber"           # flour barrel body
    if index in {3, 4}:
        return "metal"            # barrel hoops / small band
    if index == 2:
        return "cream_light"      # flour chute
    if index == 5:
        return "timber"           # barrel shelf
    if index == 8:
        return "timber_dark"      # door
    if index == 9:
        return "timber"           # front grain bin
    return "cream"


def classify_jam_station(component, face):
    index = component["index"]
    c = face["normalized_center"]
    relative = face["component_relative_center"]
    if index in {0, 17, 18, 21}:
        return "green" if relative[2] > 0.76 else "red_light"
    if index in {20, 22, 23, 24, 26, 27, 28}:
        return "green"            # leaves and tiny stems
    if index == 6:
        return "red"              # main machine body
    if index == 4:
        return "cream_light"      # cream shoulder
    if index == 3:
        return "red_dark"         # collar below the funnel
    if index == 5:
        # There is no horizontal edge loop for the stripe in the reference.
        # A face-only stripe becomes a distracting triangular pattern.
        return "cream_light"
    if index == 7:
        return "cream_light"      # inside/bottom of the open funnel
    if index == 8:
        return "cream_light"      # front label plate
    if index == 11:
        return "red"              # jam jar body
    if index in {10, 13}:
        return "cream_light"      # jar rim / faucet ceramic band
    if index in {9, 12, 14}:
        return "red_dark"         # jar neck and small valve details
    if index in {1, 2, 25, 29}:
        return "timber"           # wooden feet
    if index == 15:
        return "timber_light"     # crank grip
    if index in {16, 19}:
        return "metal"
    return "metal"


def classify_pickle_station(component, face):
    index = component["index"]
    c = face["normalized_center"]
    relative = face["component_relative_center"]
    if index == 0:
        return "wood"             # wooden lid
    if index == 1:
        if c[2] < 0.49:
            return "metal"        # support ring under the pickle vessel
        return "green_pale"       # pale sage upper vessel
    if index == 2:
        return "metal"
    if index == 3:
        if c[2] < 0.10 or c[2] > 0.43:
            return "metal"        # lower and upper body bands
        return "timber"           # mustard-orange machine body
    if index == 4:
        return "green"            # square pickle outlet
    if index in {5, 8}:
        return "cream_light"      # label plates
    if index == 6:
        return "timber" if relative[2] > 0.66 else "green"
    if index == 7:
        return "timber" if c[0] > 0.92 else "metal"
    return "metal"


def classify(obj, component, face):
    if obj.name == "sawmill":
        return classify_sawmill(component, face)
    if obj.name == "workbench":
        return classify_workbench(component, face)
    if obj.name == "windmill":
        return classify_windmill(component, face)
    if obj.name == "jamStation":
        return classify_jam_station(component, face)
    if obj.name == "pickleStation":
        return classify_pickle_station(component, face)
    raise RuntimeError(f"No palette classifier for {obj.name}")


def look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


active_path = bpy.data.filepath
if os.path.basename(active_path).lower() != "newbuildings.blend":
    raise RuntimeError(f"Expected NewBuildings.blend, active file is: {active_path}")

expected_targets = {name for names in TARGETS.values() for name in names}
missing = expected_targets - set(bpy.data.objects.keys())
if missing:
    raise RuntimeError(f"Target mesh objects missing: {sorted(missing)}")
missing_excluded = EXCLUDED_OBJECTS - set(bpy.data.objects.keys())
if missing_excluded:
    raise RuntimeError(f"Excluded mesh objects missing: {sorted(missing_excluded)}")

palette = bpy.data.materials.get(PALETTE_NAME)
if palette is None:
    raise RuntimeError(f"Required palette material '{PALETTE_NAME}' was not found")
if palette.use_nodes and palette.node_tree:
    for node in palette.node_tree.nodes:
        if node.bl_idname == "ShaderNodeTexImage" and node.image:
            node.interpolation = "Closest"
            node.extension = "EXTEND"

target_objects = [bpy.data.objects[name] for name in sorted(expected_targets)]
excluded_objects = [bpy.data.objects[name] for name in sorted(EXCLUDED_OBJECTS)]
all_mesh_objects = [obj for obj in bpy.data.objects if obj.type == "MESH"]

geometry_before = {obj.name: geometry_fingerprint(obj) for obj in all_mesh_objects}
excluded_appearance_before = {obj.name: appearance_fingerprint(obj) for obj in excluded_objects}

backup_directory = os.path.join(os.path.dirname(active_path), "Backups")
os.makedirs(backup_directory, exist_ok=True)
timestamp = datetime.datetime.now().strftime("%Y%m%d_%H%M%S")
backup_path = os.path.join(backup_directory, f"NewBuildings_before_reference_repaint_{timestamp}.blend")
bpy.ops.wm.save_as_mainfile(filepath=backup_path, copy=True)

color_usage = {}
component_usage = {}
for obj in target_objects:
    mesh = obj.data
    mesh.materials.clear()
    mesh.materials.append(palette)
    uv_layer = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    vertex_component, components = component_data(obj)
    obj_minimum, obj_maximum = object_bounds(obj)
    obj_dimensions = tuple(max(obj_maximum[i] - obj_minimum[i], 1.0e-8) for i in range(3))
    normal_matrix = obj.matrix_world.to_3x3()
    usage = {}
    component_keys = {}

    for polygon in mesh.polygons:
        component = components[vertex_component[polygon.vertices[0]]]
        center = obj.matrix_world @ polygon.center
        normal = (normal_matrix @ polygon.normal).normalized()
        face = {
            "center": tuple(center),
            "normalized_center": tuple(
                (center[i] - obj_minimum[i]) / obj_dimensions[i]
                for i in range(3)
            ),
            "component_relative_center": tuple(
                (center[i] - component["minimum"][i])
                / max(component["dimensions"][i], 1.0e-8)
                for i in range(3)
            ),
            "normal": tuple(normal),
            "area": polygon.area,
        }
        key = classify(obj, component, face)
        usage[key] = usage.get(key, 0) + 1
        component_keys.setdefault(str(component["index"]), set()).add(key)
        polygon.material_index = 0
        uv = swatch_uv(key)
        for loop_index in polygon.loop_indices:
            uv_layer.data[loop_index].uv = uv

    mesh.update()
    color_usage[obj.name] = usage
    component_usage[obj.name] = {
        index: sorted(keys) for index, keys in component_keys.items()
    }

geometry_after_paint = {obj.name: geometry_fingerprint(obj) for obj in all_mesh_objects}
if geometry_before != geometry_after_paint:
    raise RuntimeError("Geometry changed while assigning palette UVs; refusing to save")
excluded_appearance_after = {obj.name: appearance_fingerprint(obj) for obj in excluded_objects}
if excluded_appearance_before != excluded_appearance_after:
    raise RuntimeError("An excluded object's material or UV state changed; refusing to save")

# Temporary preview rig. It is removed before the .blend file is saved.
scene = bpy.context.scene
old_camera = scene.camera
old_engine = scene.render.engine
old_resolution = (scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage)
old_filepath = scene.render.filepath
old_world = scene.world
old_hide = {obj.name: (obj.hide_viewport, obj.hide_render) for obj in bpy.data.objects}
preview_objects = []

preview_world = bpy.data.worlds.new("NewBuildingsPreviewWorld")
preview_world.use_nodes = True
preview_world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.055, 0.065, 0.080, 1.0)
preview_world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.35
scene.world = preview_world

ground_material = bpy.data.materials.new("NewBuildingsPreviewGround")
ground_material.diffuse_color = (0.14, 0.16, 0.19, 1.0)

camera_data = bpy.data.cameras.new("NewBuildingsPreviewCamera")
camera = bpy.data.objects.new("NewBuildingsPreviewCamera", camera_data)
scene.collection.objects.link(camera)
preview_objects.append(camera)
camera.data.type = "PERSP"
camera.data.lens = 58


def add_area_light(name, energy, size, color):
    data = bpy.data.lights.new(name, type="AREA")
    data.energy = energy
    data.shape = "DISK"
    data.size = size
    data.color = color
    light = bpy.data.objects.new(name, data)
    scene.collection.objects.link(light)
    preview_objects.append(light)
    return light


key_light = add_area_light("NewBuildingsPreviewKey", 900.0, 3.5, (1.0, 0.88, 0.76))
fill_light = add_area_light("NewBuildingsPreviewFill", 650.0, 3.0, (0.74, 0.84, 1.0))
rim_light = add_area_light("NewBuildingsPreviewRim", 700.0, 2.5, (1.0, 0.72, 0.56))

scene.camera = camera
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 700
scene.render.resolution_y = 700
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.film_transparent = False
try:
    scene.view_settings.look = "AgX - Medium High Contrast"
except Exception:
    pass

render_directory = os.path.abspath(os.path.join(os.path.dirname(active_path), "..", "Renders"))
os.makedirs(render_directory, exist_ok=True)
preview_paths = {}

for collection_name, object_names in TARGETS.items():
    visible_objects = [bpy.data.objects[name] for name in object_names]
    visible_set = set(visible_objects)
    for obj in all_mesh_objects:
        obj.hide_viewport = obj not in visible_set
        obj.hide_render = obj not in visible_set

    points = []
    for obj in visible_objects:
        points.extend(obj.matrix_world @ Vector(corner) for corner in obj.bound_box)
    minimum = Vector(tuple(min(point[axis] for point in points) for axis in range(3)))
    maximum = Vector(tuple(max(point[axis] for point in points) for axis in range(3)))
    dimensions = maximum - minimum
    target = (minimum + maximum) * 0.5
    target.z = minimum.z + dimensions.z * 0.47
    extent = max(dimensions.x, dimensions.y, dimensions.z, 0.5)

    bpy.ops.mesh.primitive_plane_add(
        size=extent * 7.0,
        location=(target.x, target.y, minimum.z - extent * 0.012),
    )
    ground = bpy.context.object
    ground.name = f"NewBuildingsPreviewGround_{collection_name}"
    ground.data.materials.append(ground_material)

    camera.location = target + Vector((1.45, -2.35, 1.28)).normalized() * extent * 2.55
    look_at(camera, target)
    camera.data.clip_start = 0.01
    camera.data.clip_end = max(100.0, extent * 20.0)

    key_light.location = target + Vector((-1.5, -2.2, 2.5)).normalized() * extent * 2.0
    fill_light.location = target + Vector((2.4, -0.4, 1.4)).normalized() * extent * 2.2
    rim_light.location = target + Vector((0.3, 2.0, 2.1)).normalized() * extent * 2.0
    for light in (key_light, fill_light, rim_light):
        look_at(light, target)
        light.data.size = max(1.0, extent * 1.3)

    preview_path = os.path.join(render_directory, f"NewBuildings_painted_{collection_name}.png")
    scene.render.filepath = preview_path
    bpy.ops.render.render(write_still=True)
    preview_paths[collection_name] = preview_path

    ground_mesh = ground.data
    bpy.data.objects.remove(ground, do_unlink=True)
    if ground_mesh.users == 0:
        bpy.data.meshes.remove(ground_mesh)

for obj in preview_objects:
    data = obj.data
    bpy.data.objects.remove(obj, do_unlink=True)
    if data and data.users == 0:
        if isinstance(data, bpy.types.Camera):
            bpy.data.cameras.remove(data)
        elif isinstance(data, bpy.types.Light):
            bpy.data.lights.remove(data)
if ground_material.users == 0:
    bpy.data.materials.remove(ground_material)
scene.world = old_world
if preview_world.users == 0:
    bpy.data.worlds.remove(preview_world)

scene.camera = old_camera
scene.render.engine = old_engine
scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = old_resolution
scene.render.filepath = old_filepath
for name, (hide_viewport, hide_render) in old_hide.items():
    obj = bpy.data.objects.get(name)
    if obj:
        obj.hide_viewport = hide_viewport
        obj.hide_render = hide_render

geometry_final = {obj.name: geometry_fingerprint(obj) for obj in all_mesh_objects}
excluded_appearance_final = {obj.name: appearance_fingerprint(obj) for obj in excluded_objects}
geometry_unchanged = geometry_before == geometry_final
excluded_untouched = excluded_appearance_before == excluded_appearance_final
if not geometry_unchanged or not excluded_untouched:
    raise RuntimeError("Final validation failed; refusing to save")

bpy.ops.object.select_all(action="DESELECT")
for obj in target_objects:
    obj.select_set(True)
bpy.context.view_layer.objects.active = bpy.data.objects["sawmill"]
bpy.ops.wm.save_as_mainfile(filepath=active_path)

print(json.dumps({
    "status": "reference_repainted_new_buildings_atlas",
    "file": active_path,
    "backup": backup_path,
    "previews": preview_paths,
    "material": palette.name,
    "geometry_unchanged": geometry_unchanged,
    "excluded_untouched": excluded_untouched,
    "excluded_objects": sorted(EXCLUDED_OBJECTS),
    "geometry_fingerprints": geometry_final,
    "color_usage": color_usage,
    "component_usage": component_usage,
}, ensure_ascii=False, indent=2))
