import bpy
import datetime
import hashlib
import json
import math
import os
import struct
from mathutils import Vector


PALETTE_NAME = "Material.001"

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
}


EXPECTED_OBJECTS = {
    "OutdoorOven",
    "outdoorOvenDoor",
    "breadInBox_props",
    "Jar_props",
    "FireIron_prop",
    "CoalBag",
}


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


def component_data(obj):
    mesh = obj.data
    adjacency = [set() for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        adjacency[a].add(b)
        adjacency[b].add(a)

    vertex_component = [-1] * len(mesh.vertices)
    components = []
    unseen = set(range(len(mesh.vertices)))
    while unseen:
        start = unseen.pop()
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
        world_coordinates = [
            obj.matrix_world @ mesh.vertices[vertex_index].co
            for vertex_index in indices
        ]
        minimum = tuple(min(co[axis] for co in world_coordinates) for axis in range(3))
        maximum = tuple(max(co[axis] for co in world_coordinates) for axis in range(3))
        components.append({
            "vertices": len(indices),
            "minimum": minimum,
            "maximum": maximum,
            "dimensions": tuple(maximum[axis] - minimum[axis] for axis in range(3)),
            "center": tuple((minimum[axis] + maximum[axis]) * 0.5 for axis in range(3)),
        })
    return vertex_component, components


def normal_shade(base, normal):
    shades = {
        "cream": ("cream", "cream_light", "cream_dark"),
        "brick": ("brick", "brick_light", "brick_dark"),
        "stone": ("stone", "stone_light", "stone_mid"),
        "stone_light": ("stone_light", "stone_light", "stone"),
        "wood": ("wood", "wood_light", "wood_dark"),
        "clay": ("clay", "clay_light", "clay_dark"),
        "bread": ("bread", "bread", "wood"),
        "metal": ("metal", "stone_dark", "black"),
        "black": ("black", "stone_dark", "black"),
        "cloth": ("cream_light", "cream_light", "cream_dark"),
        "coal": ("black", "stone_dark", "black"),
    }
    base_key, light_key, dark_key = shades[base]
    if normal.z > 0.55:
        return light_key
    if normal.z < -0.45 or normal.y > 0.65 or normal.x < -0.65:
        return dark_key
    return base_key


def oven_arch_mask(center, face_info):
    center_x = 0.214
    spring_z = 1.055
    dx = center.x - center_x
    # Brick faces reach forward to Y < -0.32. Large plaster polygons around the
    # opening stop near Y=-0.30, even when their centers fall inside the arch.
    if face_info["minimum_y"] > -0.32 or center.z < 0.68 or center.z > 1.58:
        return False
    if center.z <= spring_z + 0.025:
        return 0.235 < abs(dx) < 0.585
    radius = math.hypot(dx, center.z - spring_z)
    return 0.235 < radius < 0.585


def classify_oven_face(component, center, normal, face_info):
    minimum = component["minimum"]
    maximum = component["maximum"]
    dimensions = component["dimensions"]
    vertex_count = component["vertices"]

    is_upper_structure = vertex_count > 400 and minimum[2] > 0.60
    is_foundation = vertex_count > 300 and maximum[2] < 0.70

    if is_upper_structure:
        if center.z > 2.585:
            return normal_shade("stone_light", normal)
        if 2.435 < center.z < 2.605:
            return normal_shade("brick", normal)
        if 1.595 < center.z < 1.805:
            return normal_shade("brick", normal)
        if oven_arch_mask(center, face_info):
            return normal_shade("brick", normal)
        if center.z < 0.875:
            return normal_shade("stone_light", normal)
        return normal_shade("cream", normal)

    if is_foundation:
        key = normal_shade("stone", normal)
        if normal.y < -0.55 and normal.z < 0.45:
            column = int(math.floor((center.x + 0.80) / 0.42))
            row = int(math.floor((center.z + 0.11) / 0.22))
            if (column + row) % 4 == 0:
                key = "stone_mid"
        return key

    # Flat six-vertex panel behind the lower niche.
    if vertex_count <= 8 and dimensions[1] < 0.03:
        return "black"

    # Stored and firebox logs are separate connected islands inside OutdoorOven.
    if maximum[2] < 0.30 or (minimum[2] > 0.64 and maximum[2] < 0.98):
        if abs(normal.y) > 0.78:
            return "wood_light"
        return normal_shade("wood", normal)

    # Small plaque above the firebox.
    if minimum[2] > 1.30:
        return normal_shade("stone", normal)

    return normal_shade("wood", normal)


def classify_door_face(component, center, normal, face_info):
    if component["vertices"] < 40:
        return normal_shade("metal", normal)
    # Slightly lighter upward bevels keep the dark door readable.
    return normal_shade("metal", normal)


def classify_bread_box_face(component, center, normal, face_info):
    minimum = component["minimum"]
    maximum = component["maximum"]
    if maximum[2] > 1.02:
        return normal_shade("bread", normal)
    if minimum[2] > 0.82:
        return normal_shade("cloth", normal)
    return normal_shade("wood", normal)


def classify_jar_face(component, center, normal, face_info):
    if center.z > 0.89 and normal.z < -0.15:
        return "clay_dark"
    return normal_shade("clay", normal)


def classify_fire_iron_face(component, center, normal, face_info):
    if center.z < 0.26:
        return normal_shade("metal", normal)
    return normal_shade("wood", normal)


def classify_coal_bag_face(component, center, normal, face_info):
    if component["vertices"] > 130:
        return normal_shade("wood", normal)
    return normal_shade("coal", normal)


CLASSIFIERS = {
    "OutdoorOven": classify_oven_face,
    "outdoorOvenDoor": classify_door_face,
    "breadInBox_props": classify_bread_box_face,
    "Jar_props": classify_jar_face,
    "FireIron_prop": classify_fire_iron_face,
    "CoalBag": classify_coal_bag_face,
}


current_names = {obj.name for obj in bpy.context.scene.objects if obj.type == "MESH"}
missing = EXPECTED_OBJECTS - current_names
if missing:
    raise RuntimeError(f"Kitchen mesh objects missing: {sorted(missing)}")

palette = bpy.data.materials.get(PALETTE_NAME)
if palette is None:
    raise RuntimeError(f"Required palette material '{PALETTE_NAME}' was not found")
if palette.use_nodes and palette.node_tree:
    for node in palette.node_tree.nodes:
        if node.bl_idname == "ShaderNodeTexImage" and node.image:
            node.interpolation = "Closest"
            node.extension = "EXTEND"

mesh_objects = [bpy.data.objects[name] for name in sorted(EXPECTED_OBJECTS)]
fingerprints_before = {obj.name: geometry_fingerprint(obj) for obj in mesh_objects}

backup_directory = os.path.join(os.path.dirname(bpy.data.filepath), "Backups")
os.makedirs(backup_directory, exist_ok=True)
timestamp = datetime.datetime.now().strftime("%Y%m%d_%H%M%S")
backup_path = os.path.join(backup_directory, f"Kitchen_before_paint_{timestamp}.blend")
bpy.ops.wm.save_as_mainfile(filepath=backup_path, copy=True)

color_usage = {}
for obj in mesh_objects:
    obj.hide_viewport = False
    obj.hide_render = False
    mesh = obj.data
    mesh.materials.clear()
    mesh.materials.append(palette)
    uv_layer = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    vertex_component, components = component_data(obj)
    classifier = CLASSIFIERS[obj.name]
    usage = {}
    normal_matrix = obj.matrix_world.to_3x3()

    for polygon in mesh.polygons:
        component = components[vertex_component[polygon.vertices[0]]]
        center = obj.matrix_world @ polygon.center
        normal = (normal_matrix @ polygon.normal).normalized()
        world_vertices = [
            obj.matrix_world @ mesh.vertices[vertex_index].co
            for vertex_index in polygon.vertices
        ]
        face_info = {
            "minimum_y": min(vertex.y for vertex in world_vertices),
            "maximum_y": max(vertex.y for vertex in world_vertices),
        }
        key = classifier(component, center, normal, face_info)
        usage[key] = usage.get(key, 0) + 1
        polygon.material_index = 0
        uv = swatch_uv(key)
        for loop_index in polygon.loop_indices:
            uv_layer.data[loop_index].uv = uv

    mesh.update()
    color_usage[obj.name] = usage

fingerprints_after = {obj.name: geometry_fingerprint(obj) for obj in mesh_objects}
geometry_unchanged = fingerprints_before == fingerprints_after
if not geometry_unchanged:
    raise RuntimeError("Geometry fingerprint changed while painting; file was not saved")

# Temporary neutral preview rig; it is removed before saving the painted file.
scene = bpy.context.scene
preview_objects = []
old_engine = scene.render.engine
old_resolution = (scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage)
old_filepath = scene.render.filepath
old_camera = scene.camera
old_world_color = tuple(scene.world.color) if scene.world else None

bpy.ops.mesh.primitive_plane_add(size=10.0, location=(0.2, 0.1, -0.125))
ground = bpy.context.object
preview_objects.append(ground)
ground_material = bpy.data.materials.new("KitchenPreviewGround")
ground_material.diffuse_color = (0.12, 0.14, 0.16, 1.0)
ground.data.materials.append(ground_material)

camera_data = bpy.data.cameras.new("KitchenPreviewCamera")
camera = bpy.data.objects.new("KitchenPreviewCamera", camera_data)
scene.collection.objects.link(camera)
preview_objects.append(camera)


def look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def add_area_light(name, location, energy, size, color):
    data = bpy.data.lights.new(name, type="AREA")
    data.energy = energy
    data.shape = "DISK"
    data.size = size
    data.color = color
    light = bpy.data.objects.new(name, data)
    scene.collection.objects.link(light)
    light.location = location
    look_at(light, (0.2, 0.05, 1.25))
    preview_objects.append(light)


add_area_light("KitchenKey", (-2.8, -4.5, 5.5), 850.0, 3.5, (1.0, 0.86, 0.72))
add_area_light("KitchenFill", (4.2, -1.0, 3.2), 550.0, 3.0, (0.72, 0.84, 1.0))
add_area_light("KitchenRim", (0.5, 4.0, 4.5), 650.0, 2.5, (1.0, 0.75, 0.58))

camera.data.type = "PERSP"
camera.data.lens = 60
camera.location = (4.15, -6.30, 3.55)
look_at(camera, (0.20, 0.05, 1.25))
scene.camera = camera
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 768
scene.render.resolution_y = 768
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
if scene.world:
    scene.world.color = (0.035, 0.045, 0.055)
try:
    scene.view_settings.look = "AgX - Medium High Contrast"
except Exception:
    pass

render_directory = os.path.abspath(os.path.join(
    os.path.dirname(bpy.data.filepath), "..", "Renders",
))
os.makedirs(render_directory, exist_ok=True)
preview_path = os.path.join(render_directory, "Kitchen_painted_preview.png")
scene.render.filepath = preview_path
bpy.ops.render.render(write_still=True)

for obj in preview_objects:
    data = obj.data
    bpy.data.objects.remove(obj, do_unlink=True)
    if data and data.users == 0:
        if isinstance(data, bpy.types.Mesh):
            bpy.data.meshes.remove(data)
        elif isinstance(data, bpy.types.Camera):
            bpy.data.cameras.remove(data)
        elif isinstance(data, bpy.types.Light):
            bpy.data.lights.remove(data)
if ground_material.users == 0:
    bpy.data.materials.remove(ground_material)

scene.render.engine = old_engine
scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = old_resolution
scene.render.filepath = old_filepath
scene.camera = old_camera
if scene.world and old_world_color is not None:
    scene.world.color = old_world_color

bpy.ops.object.select_all(action="DESELECT")
for obj in mesh_objects:
    obj.select_set(True)
bpy.context.view_layer.objects.active = bpy.data.objects["OutdoorOven"]
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)

print(json.dumps({
    "status": "painted_kitchen_atlas",
    "file": bpy.data.filepath,
    "backup": backup_path,
    "preview": preview_path,
    "material": palette.name,
    "geometry_unchanged": geometry_unchanged,
    "fingerprints": fingerprints_after,
    "color_usage": color_usage,
}, ensure_ascii=False, indent=2))
