import bpy
import datetime
import hashlib
import json
import os
import struct
from mathutils import Vector


PALETTE_NAME = "Material.001"
TARGET_NAMES = {"stoneCutter", "stone"}

COLORS = {
    "cream_light": (29, 15),
    "stone_light": (41, 13),
    "stone": (45, 11),
    "stone_mid": (45, 9),
    "stone_dark": (39, 11),
    "metal": (45, 7),
    "water": (15, 15),
    "timber_light": (23, 15),
    "timber": (31, 13),
    "timber_dark": (31, 11),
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


def appearance_fingerprint(obj):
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
        coordinates = [obj.matrix_world @ mesh.vertices[index].co for index in indices]
        minimum = tuple(min(co[axis] for co in coordinates) for axis in range(3))
        maximum = tuple(max(co[axis] for co in coordinates) for axis in range(3))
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
        })
    return vertex_component, components


def classify_stone_cutter(component, face):
    index = component["index"]
    c = face["normalized_center"]

    if index == 0:
        # The long wooden beam is welded into the otherwise stone base mesh.
        if c[1] < 0.29 and 0.25 < c[2] < 0.43:
            return "timber_dark"
        return "stone_mid"
    if index == 1:
        return "stone_light"      # top masonry rim and working platform
    if index == 2:
        return "water"            # basin water plane
    if index == 3:
        return "cream_light"      # stone block being cut
    if index in {4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15}:
        return "metal"            # rails, clamps, spout and fasteners
    if index == 26:
        return "timber_dark"      # wooden top bridge block
    if index in {16, 17, 18, 21, 22, 23, 24, 25}:
        return "metal"            # bridge plate and bolts
    if index in {19, 20}:
        return "stone_dark"       # rear pillar support strips
    if index in {29, 33}:
        return "cream_light"      # pale stone overhead arch
    if index in {34, 35}:
        return "timber_dark"      # two wooden vertical pillars
    if index in {27, 28, 30, 31}:
        return "stone_dark"       # pillar capitals and bases
    if index == 37:
        return "metal"            # circular cutting blade
    if index in {32, 36, 38, 39, 40, 41}:
        return "metal"            # blade axle and bed hardware
    return "stone"


def look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


active_path = bpy.data.filepath
if os.path.basename(active_path).lower() != "newbuildings.blend":
    raise RuntimeError(f"Expected NewBuildings.blend, active file is: {active_path}")
missing = TARGET_NAMES - set(bpy.data.objects.keys())
if missing:
    raise RuntimeError(f"Stone cutter objects missing: {sorted(missing)}")

palette = bpy.data.materials.get(PALETTE_NAME)
if palette is None:
    raise RuntimeError(f"Required palette material '{PALETTE_NAME}' was not found")

target_objects = [bpy.data.objects[name] for name in sorted(TARGET_NAMES)]
all_mesh_objects = [obj for obj in bpy.data.objects if obj.type == "MESH"]
excluded_objects = [obj for obj in all_mesh_objects if obj.name not in TARGET_NAMES]
geometry_before = {obj.name: geometry_fingerprint(obj) for obj in all_mesh_objects}
excluded_appearance_before = {
    obj.name: appearance_fingerprint(obj) for obj in excluded_objects
}

backup_directory = os.path.join(os.path.dirname(active_path), "Backups")
os.makedirs(backup_directory, exist_ok=True)
timestamp = datetime.datetime.now().strftime("%Y%m%d_%H%M%S")
backup_path = os.path.join(
    backup_directory,
    f"NewBuildings_before_stone_cutter_repaint_{timestamp}.blend",
)
bpy.ops.wm.save_as_mainfile(filepath=backup_path, copy=True)

color_usage = {}
for obj in target_objects:
    mesh = obj.data
    mesh.materials.clear()
    mesh.materials.append(palette)
    uv_layer = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    usage = {}
    if obj.name == "stone":
        for polygon in mesh.polygons:
            key = "stone_light"
            usage[key] = usage.get(key, 0) + 1
            polygon.material_index = 0
            uv = swatch_uv(key)
            for loop_index in polygon.loop_indices:
                uv_layer.data[loop_index].uv = uv
    else:
        vertex_component, components = component_data(obj)
        obj_minimum, obj_maximum = object_bounds(obj)
        obj_dimensions = tuple(max(obj_maximum[i] - obj_minimum[i], 1.0e-8) for i in range(3))
        for polygon in mesh.polygons:
            component = components[vertex_component[polygon.vertices[0]]]
            center = obj.matrix_world @ polygon.center
            face = {
                "normalized_center": tuple(
                    (center[i] - obj_minimum[i]) / obj_dimensions[i]
                    for i in range(3)
                ),
            }
            key = classify_stone_cutter(component, face)
            usage[key] = usage.get(key, 0) + 1
            polygon.material_index = 0
            uv = swatch_uv(key)
            for loop_index in polygon.loop_indices:
                uv_layer.data[loop_index].uv = uv
    mesh.update()
    color_usage[obj.name] = usage

geometry_after = {obj.name: geometry_fingerprint(obj) for obj in all_mesh_objects}
excluded_appearance_after = {
    obj.name: appearance_fingerprint(obj) for obj in excluded_objects
}
if geometry_before != geometry_after:
    raise RuntimeError("Geometry changed during stone cutter repaint; refusing to save")
if excluded_appearance_before != excluded_appearance_after:
    raise RuntimeError("An excluded object's appearance changed; refusing to save")

# Temporary studio preview; removed before the .blend file is saved.
scene = bpy.context.scene
old_camera = scene.camera
old_engine = scene.render.engine
old_resolution = (scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage)
old_filepath = scene.render.filepath
old_world = scene.world
old_hide = {obj.name: (obj.hide_viewport, obj.hide_render) for obj in bpy.data.objects}
preview_objects = []

preview_world = bpy.data.worlds.new("StoneCutterPreviewWorld")
preview_world.use_nodes = True
preview_world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.055, 0.065, 0.080, 1.0)
preview_world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.35
scene.world = preview_world

ground_material = bpy.data.materials.new("StoneCutterPreviewGround")
ground_material.diffuse_color = (0.14, 0.16, 0.19, 1.0)

points = []
for obj in target_objects:
    points.extend(obj.matrix_world @ Vector(corner) for corner in obj.bound_box)
minimum = Vector(tuple(min(point[axis] for point in points) for axis in range(3)))
maximum = Vector(tuple(max(point[axis] for point in points) for axis in range(3)))
dimensions = maximum - minimum
target = (minimum + maximum) * 0.5
target.z = minimum.z + dimensions.z * 0.46
extent = max(dimensions.x, dimensions.y, dimensions.z, 0.5)

bpy.ops.mesh.primitive_plane_add(
    size=extent * 7.0,
    location=(target.x, target.y, minimum.z - extent * 0.012),
)
ground = bpy.context.object
ground.data.materials.append(ground_material)

camera_data = bpy.data.cameras.new("StoneCutterPreviewCamera")
camera = bpy.data.objects.new("StoneCutterPreviewCamera", camera_data)
scene.collection.objects.link(camera)
preview_objects.append(camera)
camera.data.lens = 58
camera.location = target + Vector((1.45, -2.35, 1.28)).normalized() * extent * 2.55
look_at(camera, target)


def add_area(name, offset, energy, color):
    data = bpy.data.lights.new(name, type="AREA")
    data.energy = energy
    data.shape = "DISK"
    data.size = max(1.0, extent * 1.3)
    data.color = color
    light = bpy.data.objects.new(name, data)
    scene.collection.objects.link(light)
    light.location = target + Vector(offset).normalized() * extent * 2.1
    look_at(light, target)
    preview_objects.append(light)


add_area("StoneCutterPreviewKey", (-1.5, -2.2, 2.5), 900.0, (1.0, 0.88, 0.76))
add_area("StoneCutterPreviewFill", (2.4, -0.4, 1.4), 650.0, (0.74, 0.84, 1.0))
add_area("StoneCutterPreviewRim", (0.3, 2.0, 2.1), 700.0, (1.0, 0.72, 0.56))

visible_set = set(target_objects)
for obj in all_mesh_objects:
    obj.hide_viewport = obj not in visible_set
    obj.hide_render = obj not in visible_set

scene.camera = camera
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 700
scene.render.resolution_y = 700
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
render_directory = os.path.abspath(os.path.join(os.path.dirname(active_path), "..", "Renders"))
os.makedirs(render_directory, exist_ok=True)
preview_path = os.path.join(render_directory, "NewBuildings_reference_stoneCutter.png")
scene.render.filepath = preview_path
bpy.ops.render.render(write_still=True)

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
excluded_appearance_final = {
    obj.name: appearance_fingerprint(obj) for obj in excluded_objects
}
geometry_unchanged = geometry_before == geometry_final
excluded_untouched = excluded_appearance_before == excluded_appearance_final
if not geometry_unchanged or not excluded_untouched:
    raise RuntimeError("Final validation failed; refusing to save")

bpy.ops.object.select_all(action="DESELECT")
for obj in target_objects:
    obj.select_set(True)
bpy.context.view_layer.objects.active = bpy.data.objects["stoneCutter"]
bpy.ops.wm.save_as_mainfile(filepath=active_path)

print(json.dumps({
    "status": "reference_repainted_stone_cutter",
    "file": active_path,
    "backup": backup_path,
    "preview": preview_path,
    "geometry_unchanged": geometry_unchanged,
    "excluded_untouched": excluded_untouched,
    "color_usage": color_usage,
}, ensure_ascii=False, indent=2))
