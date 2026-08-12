import bpy
import math
import os
import shutil
from datetime import datetime
from mathutils import Vector


SOURCE_NAME = "NewBuildings.blend"
OUTPUT_PATH = r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource\Models\NewBuildings_Rebuilt.blend"
BACKUP_DIR = r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource\Models\Backups"
RENDER_PATH = r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource\Renders\Rebuilt\StoneCutter_CLEAN.png"
COLLECTION_NAME = "stoneCutter_CLEAN"
OBJECT_NAME = "StoneCutter_CLEAN"
PALETTE_NAME = "Material.001"

COLORS = {
    "cream": (29, 15),
    "stone_light": (41, 13),
    "stone": (45, 11),
    "stone_dark": (39, 11),
    "metal": (45, 7),
    "metal_dark": (39, 7),
    "water": (15, 15),
    "timber_light": (23, 15),
    "timber": (31, 13),
    "timber_dark": (31, 11),
}


def swatch_uv(key):
    x, y = COLORS[key]
    return (x / 64.0, y / 16.0)


def activate(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def apply_palette(obj, color_key):
    palette = bpy.data.materials.get(PALETTE_NAME)
    if palette is None:
        raise RuntimeError(f"Palette material '{PALETTE_NAME}' not found")
    mesh = obj.data
    mesh.materials.clear()
    mesh.materials.append(palette)
    uv_layer = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    uv = swatch_uv(color_key)
    for polygon in mesh.polygons:
        polygon.material_index = 0
        for loop_index in polygon.loop_indices:
            uv_layer.data[loop_index].uv = uv
    mesh.update()


def apply_transform(obj):
    activate(obj)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)


def bevel(obj, width=0.025):
    if width <= 0:
        return
    activate(obj)
    modifier = obj.modifiers.new(name="Clean bevel", type="BEVEL")
    modifier.width = width
    modifier.segments = 1
    modifier.affect = "EDGES"
    modifier.limit_method = "ANGLE"
    modifier.angle_limit = math.radians(25.0)
    modifier.harden_normals = True
    bpy.ops.object.modifier_apply(modifier=modifier.name)


def finish(obj, name, color, bevel_width=0.025):
    obj.name = name
    apply_transform(obj)
    bevel(obj, bevel_width)
    for polygon in obj.data.polygons:
        polygon.use_smooth = False
    apply_palette(obj, color)
    return obj


def add_box(name, location, dimensions, color, bevel_width=0.025, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(location=location, rotation=rotation)
    obj = bpy.context.object
    obj.dimensions = dimensions
    return finish(obj, name, color, bevel_width)


def add_cylinder(name, location, radius, depth, color, vertices=12, axis="Z", bevel_width=0.015, rotation=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location)
    obj = bpy.context.object
    if axis == "X":
        obj.rotation_euler = (0.0, math.radians(90.0), rotation)
    elif axis == "Y":
        obj.rotation_euler = (math.radians(90.0), 0.0, rotation)
    else:
        obj.rotation_euler = (0.0, 0.0, rotation)
    return finish(obj, name, color, bevel_width)


def add_arch(name, center, inner_radius, outer_radius, depth, color, segments=8, bevel_width=0.015):
    cx, cy, cz = center
    vertices = []
    for y in (cy - depth * 0.5, cy + depth * 0.5):
        for radius in (outer_radius, inner_radius):
            for index in range(segments + 1):
                angle = index * math.pi / segments
                vertices.append((cx + math.cos(angle) * radius, y, cz + math.sin(angle) * radius))

    ring = segments + 1
    outer_front = 0
    inner_front = ring
    outer_back = ring * 2
    inner_back = ring * 3
    faces = []
    for index in range(segments):
        nxt = index + 1
        faces.append((outer_front + index, outer_front + nxt, inner_front + nxt, inner_front + index))
        faces.append((outer_back + index, inner_back + index, inner_back + nxt, outer_back + nxt))
        faces.append((outer_front + index, outer_back + index, outer_back + nxt, outer_front + nxt))
        faces.append((inner_front + index, inner_front + nxt, inner_back + nxt, inner_back + index))
    faces.append((outer_front, inner_front, inner_back, outer_back))
    faces.append((outer_front + segments, outer_back + segments, inner_back + segments, inner_front + segments))

    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return finish(obj, name, color, bevel_width)


def add_rail(name, start, end, width, height, color, bevel_width=0.012):
    start = Vector(start)
    end = Vector(end)
    delta = end - start
    length = math.hypot(delta.x, delta.y)
    angle = math.atan2(delta.y, delta.x)
    center = (start + end) * 0.5
    return add_box(
        name,
        center,
        (length, width, height),
        color,
        bevel_width,
        rotation=(0, 0, angle),
    )


def link_to_collection(obj, collection):
    for old_collection in list(obj.users_collection):
        old_collection.objects.unlink(obj)
    collection.objects.link(obj)


def add_stone_course(parts):
    # Clean masonry rhythm: straight modules with one-segment bevels, no random skew.
    front_y = -0.72
    for row, z in enumerate((0.25, 0.57)):
        offset = 0.28 if row == 1 else 0.0
        centers = (-0.92 + offset, -0.31 + offset, 0.31 + offset, 0.92 + offset)
        for index, x in enumerate(centers):
            if x > 1.16:
                continue
            # Leave a centered front service opening in the bottom row.
            if row == 0 and abs(x) < 0.55:
                continue
            parts.append(add_box(
                f"BaseFront_{row}_{index}",
                (x, front_y, z),
                (0.56, 0.34, 0.28),
                "stone" if (row + index) % 2 == 0 else "stone_light",
                0.025,
            ))

    # Side and back walls are deliberately structural, not noisy brick soup.
    for x in (-1.05, 1.05):
        for y in (-0.25, 0.32):
            for row, z in enumerate((0.25, 0.57)):
                parts.append(add_box(
                    f"BaseSide_{x}_{y}_{row}",
                    (x, y, z),
                    (0.34, 0.52, 0.28),
                    "stone" if row == 0 else "stone_light",
                    0.025,
                ))
    for x in (-0.78, -0.26, 0.26, 0.78):
        for row, z in enumerate((0.25, 0.57)):
            parts.append(add_box(
                f"BaseBack_{x}_{row}",
                (x, 0.72, z),
                (0.48, 0.30, 0.28),
                "stone" if (row + int((x + 1.0) * 10)) % 2 == 0 else "stone_light",
                0.025,
            ))


def build_stone_cutter():
    collection = bpy.data.collections.new(COLLECTION_NAME)
    bpy.context.scene.collection.children.link(collection)
    parts = []

    add_stone_course(parts)

    # Upper slab and water basin form a clean rectangular footprint.
    parts.append(add_box("BaseTop", (0, 0, 0.79), (2.42, 1.72, 0.18), "stone_dark", 0.03))
    parts.append(add_box("Water", (0, 0.03, 0.92), (2.04, 1.35, 0.055), "water", 0.01))
    parts.append(add_box("RimFront", (0, -0.73, 0.96), (2.42, 0.25, 0.22), "stone_light", 0.03))
    parts.append(add_box("RimBack", (0, 0.74, 0.96), (2.42, 0.25, 0.22), "stone_light", 0.03))
    parts.append(add_box("RimLeft", (-1.08, 0, 0.96), (0.25, 1.30, 0.22), "stone_light", 0.03))
    parts.append(add_box("RimRight", (1.08, 0, 0.96), (0.25, 1.30, 0.22), "stone_light", 0.03))

    # Front work shelf and stone carriage.
    parts.append(add_box("FrontBeam", (0, -0.94, 0.93), (2.22, 0.30, 0.24), "timber", 0.03))
    parts.append(add_box("StoneBlank", (0, -0.26, 1.12), (0.76, 0.62, 0.22), "cream", 0.035))
    for x in (-0.49, 0.49):
        parts.append(add_box(f"CarriageRail_{x}", (x, -0.29, 1.03), (0.10, 0.90, 0.08), "metal", 0.012))
        parts.append(add_box(f"RailClamp_{x}", (x, -0.72, 1.08), (0.18, 0.12, 0.14), "metal_dark", 0.015))
    parts.append(add_box("CarriageCrossbar", (0, -0.65, 1.08), (1.12, 0.10, 0.11), "metal", 0.012))

    # Exact circular cutting wheel and concentric axle.
    parts.append(add_cylinder("CuttingWheel", (0.08, 0.24, 1.43), 0.49, 0.105, "metal", 16, "Y", 0.012, math.radians(11.25)))
    parts.append(add_cylinder("WheelHubFront", (0.08, 0.17, 1.43), 0.15, 0.08, "metal", 12, "Y", 0.012))
    parts.append(add_cylinder("WheelHubCap", (0.08, 0.115, 1.43), 0.075, 0.06, "metal_dark", 10, "Y", 0.010))

    # Symmetric bridge. Wood carries the load; pale stone forms the arch.
    for x in (-0.78, 0.78):
        parts.append(add_box(f"BridgeFoot_{x}", (x, 0.35, 1.08), (0.34, 0.34, 0.16), "stone_dark", 0.025))
        parts.append(add_box(f"BridgePost_{x}", (x, 0.35, 1.50), (0.22, 0.24, 0.72), "timber_dark", 0.025))
        parts.append(add_box(f"BridgeCap_{x}", (x, 0.35, 1.86), (0.32, 0.34, 0.14), "stone_dark", 0.022))
    parts.append(add_arch("BridgeArch", (0, 0.35, 1.78), 0.58, 0.78, 0.30, "cream", 8, 0.015))
    parts.append(add_box("BridgeCrownWood", (0, 0.35, 2.33), (0.42, 0.40, 0.27), "timber", 0.03))
    parts.append(add_box("BridgeCrownPlate", (0, 0.135, 2.33), (0.28, 0.035, 0.22), "metal_dark", 0.012))
    parts.append(add_cylinder("BridgeBolt", (0, 0.108, 2.33), 0.065, 0.045, "metal", 8, "Y", 0.008))

    # Water feed on the left bridge post.
    parts.append(add_cylinder("SpoutSocket", (-0.78, 0.15, 1.62), 0.105, 0.12, "metal_dark", 10, "Y", 0.010))
    parts.append(add_box("Spout", (-0.78, -0.02, 1.58), (0.11, 0.30, 0.11), "metal", 0.015, rotation=(math.radians(-12), 0, 0)))

    # Side crank: every radial part shares one true center.
    parts.append(add_cylinder("CrankWheel", (1.225, 0.20, 0.62), 0.25, 0.10, "metal", 12, "X", 0.015))
    parts.append(add_cylinder("CrankHub", (1.29, 0.20, 0.62), 0.095, 0.10, "metal", 10, "X", 0.012))
    parts.append(add_box("CrankArm", (1.36, 0.20, 0.42), (0.09, 0.09, 0.38), "metal", 0.015, rotation=(math.radians(-15), 0, 0)))
    parts.append(add_cylinder("CrankHandle", (1.40, 0.12, 0.26), 0.06, 0.26, "timber", 8, "Y", 0.012))

    for obj in parts:
        link_to_collection(obj, collection)

    # Join into one game-ready mesh with disconnected clean islands.
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    result = bpy.context.object
    result.name = OBJECT_NAME
    result.data.name = OBJECT_NAME + "Mesh"
    result.data.calc_loop_triangles()
    return collection, result


def prepare_output_file():
    if os.path.basename(bpy.data.filepath).lower() == SOURCE_NAME.lower():
        if os.path.exists(OUTPUT_PATH):
            os.makedirs(BACKUP_DIR, exist_ok=True)
            timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
            shutil.copy2(OUTPUT_PATH, os.path.join(BACKUP_DIR, f"NewBuildings_Rebuilt_{timestamp}.blend"))
        bpy.ops.wm.save_as_mainfile(filepath=OUTPUT_PATH)
    elif os.path.normcase(bpy.data.filepath) != os.path.normcase(OUTPUT_PATH):
        raise RuntimeError(f"Unexpected active file: {bpy.data.filepath}")

    old = bpy.data.collections.get(COLLECTION_NAME)
    if old:
        for obj in list(old.all_objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(old)

    for collection in bpy.data.collections:
        collection.hide_render = True
        collection.hide_viewport = True


def look_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def render_preview(collection, obj):
    scene = bpy.context.scene
    collection.hide_render = False
    collection.hide_viewport = False
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 800
    scene.render.resolution_y = 800
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False

    world = bpy.data.worlds.new("RebuiltPreviewWorld")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.055, 0.06, 0.07, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.38
    scene.world = world

    points = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    minimum = Vector(tuple(min(point[i] for point in points) for i in range(3)))
    maximum = Vector(tuple(max(point[i] for point in points) for i in range(3)))
    center = (minimum + maximum) * 0.5
    dimensions = maximum - minimum
    size = max(dimensions)

    camera_data = bpy.data.cameras.new("RebuiltPreviewCamera")
    camera = bpy.data.objects.new("RebuiltPreviewCamera", camera_data)
    scene.collection.objects.link(camera)
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = size * 1.35
    camera.location = center + Vector((size * 1.35, -size * 1.65, size * 1.15))
    look_at(camera, center + Vector((0, 0, dimensions.z * 0.03)))
    scene.camera = camera

    for name, location, energy, size_value in (
        ("RebuiltKey", center + Vector((-size, -size, size * 1.8)), 1050, 4.0),
        ("RebuiltFill", center + Vector((size * 1.4, -size * 0.2, size)), 600, 3.0),
    ):
        data = bpy.data.lights.new(name, "AREA")
        data.energy = energy
        data.shape = "DISK"
        data.size = size_value
        light = bpy.data.objects.new(name, data)
        scene.collection.objects.link(light)
        light.location = location
        look_at(light, center)

    os.makedirs(os.path.dirname(RENDER_PATH), exist_ok=True)
    scene.render.filepath = RENDER_PATH
    bpy.ops.render.render(write_still=True)

    for name in ("RebuiltPreviewCamera", "RebuiltKey", "RebuiltFill"):
        preview = bpy.data.objects.get(name)
        if preview:
            data = preview.data
            bpy.data.objects.remove(preview, do_unlink=True)
            if data and data.users == 0:
                if isinstance(data, bpy.types.Camera):
                    bpy.data.cameras.remove(data)
                elif isinstance(data, bpy.types.Light):
                    bpy.data.lights.remove(data)
    bpy.data.worlds.remove(world)
    scene.world = None


def main():
    prepare_output_file()
    collection, obj = build_stone_cutter()
    render_preview(collection, obj)
    obj.data.calc_loop_triangles()
    report = {
        "file": OUTPUT_PATH,
        "collection": COLLECTION_NAME,
        "object": OBJECT_NAME,
        "vertices": len(obj.data.vertices),
        "faces": len(obj.data.polygons),
        "triangles": len(obj.data.loop_triangles),
        "dimensions": [round(value, 4) for value in obj.dimensions],
        "render": RENDER_PATH,
    }
    bpy.ops.wm.save_as_mainfile(filepath=OUTPUT_PATH)
    print("REBUILD_REPORT", report)


main()
