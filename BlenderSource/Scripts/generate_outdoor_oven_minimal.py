import bpy
import bmesh
import json
import math
import os
from mathutils import Vector


COLLECTION_NAME = "OUTDOOR_OVEN_MINIMAL"
PALETTE_NAME = "Material.001"

COLORS = {
    "cream_light": (29, 15),
    "cream": (29, 13),
    "cream_dark": (29, 9),
    "brick_light": (21, 15),
    "brick": (21, 13),
    "brick_dark": (21, 9),
    "wood_light": (31, 15),
    "wood": (31, 13),
    "wood_dark": (31, 9),
    "stone_light": (41, 13),
    "stone": (45, 11),
    "stone_dark": (39, 11),
    "black": (39, 7),
    "orange": (23, 5),
    "yellow": (11, 5),
}


if list(bpy.context.scene.objects):
    raise RuntimeError(
        "Minimal oven generator expects the prepared empty scene; "
        "existing scene objects were not changed."
    )

old_collection = bpy.data.collections.get(COLLECTION_NAME)
if old_collection:
    bpy.data.collections.remove(old_collection)
generated = bpy.data.collections.new(COLLECTION_NAME)
bpy.context.scene.collection.children.link(generated)

palette = bpy.data.materials.get(PALETTE_NAME)
if palette is None:
    raise RuntimeError(f"Required palette material '{PALETTE_NAME}' was not found")
if palette.use_nodes and palette.node_tree:
    for node in palette.node_tree.nodes:
        if node.bl_idname == "ShaderNodeTexImage" and node.image:
            node.interpolation = "Closest"
            node.extension = "EXTEND"


def activate_only(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def swatch_uv(color):
    x, y = COLORS[color] if isinstance(color, str) else color
    return (x / 64.0, y / 16.0)


def add_palette(obj):
    obj.data.materials.clear()
    obj.data.materials.append(palette)


def paint_mesh(obj, base, light=None, dark=None, cap=None, cap_axis=None):
    mesh = obj.data
    mesh.update()
    uv_layer = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    base_uv = swatch_uv(base)
    light_uv = swatch_uv(light or base)
    dark_uv = swatch_uv(dark or base)
    cap_uv = swatch_uv(cap or light or base)
    axis = Vector(cap_axis).normalized() if cap_axis else None
    for polygon in mesh.polygons:
        normal = polygon.normal.normalized()
        if axis is not None and abs(normal.dot(axis)) > 0.86:
            uv = cap_uv
        elif normal.z > 0.55:
            uv = light_uv
        elif normal.z < -0.45 or normal.y > 0.65 or normal.x < -0.65:
            uv = dark_uv
        else:
            uv = base_uv
        polygon.material_index = 0
        for loop_index in polygon.loop_indices:
            uv_layer.data[loop_index].uv = uv


def bevel_object(obj, width, angle=0.45):
    if width <= 0.0:
        return
    activate_only(obj)
    modifier = obj.modifiers.new(name="MinimalBevel", type="BEVEL")
    modifier.width = width
    modifier.segments = 1
    modifier.limit_method = "ANGLE"
    modifier.angle_limit = angle
    bpy.ops.object.modifier_apply(modifier=modifier.name)


def finish_object(obj, base, light=None, dark=None, bevel_width=0.0):
    for collection in list(obj.users_collection):
        collection.objects.unlink(obj)
    generated.objects.link(obj)
    add_palette(obj)
    bevel_object(obj, bevel_width)
    paint_mesh(obj, base, light, dark)
    return obj


def make_box(name, location, dimensions, base, light=None, dark=None,
             bevel_width=0.025):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    activate_only(obj)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return finish_object(obj, base, light, dark, bevel_width)


def mesh_object(name, vertices, faces, base, light=None, dark=None,
                bevel_width=0.0):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.validate(verbose=False)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    generated.objects.link(obj)
    add_palette(obj)
    bevel_object(obj, bevel_width)
    paint_mesh(obj, base, light, dark)
    return obj


def make_xz_prism(name, points, y_center, depth, base, light=None, dark=None,
                  bevel_width=0.0):
    front = y_center - depth * 0.5
    back = y_center + depth * 0.5
    count = len(points)
    vertices = [(x, front, z) for x, z in points]
    vertices += [(x, back, z) for x, z in points]
    faces = [tuple(range(count)), tuple(range(count, count * 2))[::-1]]
    for index in range(count):
        following = (index + 1) % count
        faces.append((index, following, count + following, count + index))
    return mesh_object(name, vertices, faces, base, light, dark, bevel_width)


def make_frustum(name, z_bottom, z_top, bottom_xy, top_xy,
                 center_y, base, light, dark, bevel_width=0.018):
    bottom_x = bottom_xy[0] * 0.5
    bottom_y = bottom_xy[1] * 0.5
    top_x = top_xy[0] * 0.5
    top_y = top_xy[1] * 0.5
    vertices = [
        (-bottom_x, center_y - bottom_y, z_bottom),
        (bottom_x, center_y - bottom_y, z_bottom),
        (bottom_x, center_y + bottom_y, z_bottom),
        (-bottom_x, center_y + bottom_y, z_bottom),
        (-top_x, center_y - top_y, z_top),
        (top_x, center_y - top_y, z_top),
        (top_x, center_y + top_y, z_top),
        (-top_x, center_y + top_y, z_top),
    ]
    faces = [
        (0, 3, 2, 1), (4, 5, 6, 7),
        (0, 1, 5, 4), (1, 2, 6, 5),
        (2, 3, 7, 6), (3, 0, 4, 7),
    ]
    return mesh_object(name, vertices, faces, base, light, dark, bevel_width)


def make_cylinder_between(name, start, end, radius, sides,
                          base, cap, light=None, dark=None):
    start_vector = Vector(start)
    end_vector = Vector(end)
    direction = end_vector - start_vector
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=sides,
        radius=radius,
        depth=direction.length,
        end_fill_type="NGON",
        location=(start_vector + end_vector) * 0.5,
    )
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = Vector((0.0, 0.0, 1.0)).rotation_difference(
        direction.normalized(),
    )
    activate_only(obj)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    for collection in list(obj.users_collection):
        collection.objects.unlink(obj)
    generated.objects.link(obj)
    add_palette(obj)
    bevel_object(obj, 0.006)
    paint_mesh(obj, base, light, dark, cap=cap, cap_axis=direction.normalized())
    return obj


def make_arch_panel(name, x, bottom, spring, radius, y, depth):
    points = [(x - radius, bottom), (x + radius, bottom), (x + radius, spring)]
    for index in range(1, 8):
        angle = index * math.pi / 8.0
        points.append((
            x + radius * math.cos(angle),
            spring + radius * math.sin(angle),
        ))
    points.append((x - radius, spring))
    return make_xz_prism(name, points, y, depth, "black", "black", "black")


def make_unified_arch(name, x, bottom, spring, radius, thickness,
                      y, depth, curve_segments=7):
    parts = [make_arch_panel(
        name + "_Cavity", x, bottom, spring, radius,
        y + depth * 0.32, depth * 0.28,
    )]
    inner = radius
    outer = radius + thickness
    jamb_mid = bottom + (spring - bottom) * 0.52
    nodes = [
        ((x - inner, bottom), (x - outer, bottom)),
        ((x - inner, jamb_mid), (x - outer, jamb_mid)),
        ((x - inner, spring), (x - outer, spring)),
    ]
    for index in range(1, curve_segments + 1):
        angle = math.pi - index * math.pi / curve_segments
        nodes.append((
            (x + inner * math.cos(angle), spring + inner * math.sin(angle)),
            (x + outer * math.cos(angle), spring + outer * math.sin(angle)),
        ))
    nodes.extend([
        ((x + inner, jamb_mid), (x + outer, jamb_mid)),
        ((x + inner, bottom), (x + outer, bottom)),
    ])

    front = y - depth * 0.5
    back = y + depth * 0.5
    seam_half = 0.020
    groove_depth = 0.015

    def move_toward(point, target, distance):
        dx = target[0] - point[0]
        dz = target[1] - point[1]
        length = math.hypot(dx, dz)
        amount = min(0.42, distance / length)
        return (point[0] + dx * amount, point[1] + dz * amount)

    def offset_section(section, neighbor):
        return (
            move_toward(section[0], neighbor[0], seam_half),
            move_toward(section[1], neighbor[1], seam_half),
        )

    sections = [(nodes[0], front)]
    for index in range(1, len(nodes) - 1):
        sections.extend([
            (offset_section(nodes[index], nodes[index - 1]), front),
            (nodes[index], front + groove_depth),
            (offset_section(nodes[index], nodes[index + 1]), front),
        ])
    sections.append((nodes[-1], front))

    vertices = []
    for (inner_point, outer_point), section_front in sections:
        vertices.extend([
            (inner_point[0], section_front, inner_point[1]),
            (outer_point[0], section_front, outer_point[1]),
            (inner_point[0], back, inner_point[1]),
            (outer_point[0], back, outer_point[1]),
        ])
    faces = []
    for index in range(len(sections) - 1):
        current = index * 4
        following = (index + 1) * 4
        faces.extend([
            (current, current + 1, following + 1, following),
            (current + 2, following + 2, following + 3, current + 3),
            (current, following, following + 2, current + 2),
            (current + 1, current + 3, following + 3, following + 1),
        ])
    last = (len(sections) - 1) * 4
    faces.extend([(0, 2, 3, 1), (last, last + 1, last + 3, last + 2)])
    parts.append(mesh_object(
        name + "_Unified", vertices, faces,
        "brick", "brick_light", "brick_dark", 0.007,
    ))
    return parts


def join_objects(objects, name):
    objects = [obj for obj in objects if obj and obj.name in bpy.data.objects]
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    joined = objects[0]
    joined.name = name
    # Cylinder primitives keep their midpoint as object origin. Bake the joined
    # world transform before parenting so resetting transforms cannot move wood.
    activate_only(joined)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    joined.data.materials.clear()
    joined.data.materials.append(palette)
    for polygon in joined.data.polygons:
        polygon.material_index = 0
    joined.data.validate(verbose=False, clean_customdata=False)
    joined.data.update()
    return joined


main_parts = []
fire_parts = []
wood_parts = []

# One chunky U-shaped gray base with a rectangular storage niche.
base_width = 4.60
base_height = 1.20
opening_width = 2.80
opening_height = 0.66
base_points = [
    (-base_width * 0.5, 0.0),
    (-opening_width * 0.5, 0.0),
    (-opening_width * 0.5, opening_height),
    (opening_width * 0.5, opening_height),
    (opening_width * 0.5, 0.0),
    (base_width * 0.5, 0.0),
    (base_width * 0.5, base_height),
    (-base_width * 0.5, base_height),
]
main_parts.append(make_xz_prism(
    "Minimal_Base", base_points, 0.30, 4.00,
    "stone_light", "stone_light", "stone", 0.045,
))

# The body is a single readable tapered mass.
main_parts.append(make_frustum(
    "Minimal_Body", 1.17, 3.58,
    (3.95, 3.38), (3.45, 2.98), 0.30,
    "cream", "cream_light", "cream_dark", 0.025,
))

# Minimal cornice, hood, chimney neck, collar and cap.
main_parts.append(make_box(
    "Minimal_MainBelt", (0.0, 0.30, 3.72), (4.25, 3.65, 0.34),
    "brick", "brick_light", "brick_dark", 0.035,
))
main_parts.append(make_frustum(
    "Minimal_Hood", 3.89, 4.72,
    (3.76, 3.18), (1.52, 1.28), 0.30,
    "cream", "cream_light", "cream_dark", 0.022,
))
main_parts.append(make_box(
    "Minimal_ChimneyNeck", (0.0, 0.30, 5.04), (1.45, 1.20, 0.64),
    "cream", "cream_light", "cream_dark", 0.018,
))
main_parts.append(make_box(
    "Minimal_ChimneyCollar", (0.0, 0.30, 5.37), (1.62, 1.38, 0.28),
    "brick", "brick_light", "brick_dark", 0.025,
))
main_parts.append(make_box(
    "Minimal_ChimneyCap", (0.0, 0.30, 5.66), (1.95, 1.70, 0.34),
    "stone", "stone_light", "stone_dark", 0.045,
))

# One solid arch with integrated shallow joints, plus a simple hearth sill.
main_parts.extend(make_unified_arch(
    "Minimal_Firebox", 0.0, 1.24, 2.08, 0.88, 0.30,
    -1.50, 0.20, curve_segments=7,
))
main_parts.append(make_box(
    "Minimal_Hearth", (0.0, -1.48, 1.22), (2.20, 0.82, 0.10),
    "stone", "stone_light", "stone_dark", 0.018,
))

# Layered, flat flames keep the icon readable without expensive geometry.
outer_flame = [
    (-0.46, 1.33), (-0.39, 1.78), (-0.18, 1.63),
    (-0.02, 2.40), (0.18, 1.74), (0.33, 2.02),
    (0.48, 1.33),
]
middle_flame = [
    (-0.32, 1.32), (-0.25, 1.68), (-0.08, 1.52),
    (0.06, 2.06), (0.19, 1.61), (0.31, 1.80),
    (0.35, 1.32),
]
inner_flame = [
    (-0.19, 1.31), (-0.13, 1.55), (0.0, 1.46),
    (0.09, 1.78), (0.21, 1.31),
]
fire_parts.append(make_xz_prism(
    "Minimal_FlameOuter", outer_flame, -1.525, 0.022,
    "brick", "brick_light", "brick_dark",
))
fire_parts.append(make_xz_prism(
    "Minimal_FlameMiddle", middle_flame, -1.545, 0.022,
    "orange", "orange", "brick",
))
fire_parts.append(make_xz_prism(
    "Minimal_FlameInner", inner_flame, -1.565, 0.022,
    "yellow", "yellow", "orange",
))

# Four stored logs and three cooking logs are enough to sell the function.
for index, x in enumerate((-0.96, -0.32, 0.32, 0.96)):
    wood_parts.append(make_cylinder_between(
        f"Minimal_StoredLog_{index}",
        (x, -2.25, 0.33), (x, 0.55, 0.33),
        0.22, 6, "wood", "wood_light", "wood_light", "wood_dark",
    ))

wood_parts.append(make_cylinder_between(
    "Minimal_FireLog_A", (-0.56, -1.73, 1.40), (0.52, -1.69, 1.40),
    0.13, 6, "wood", "wood_light", "wood_light", "wood_dark",
))
wood_parts.append(make_cylinder_between(
    "Minimal_FireLog_B", (0.52, -1.72, 1.42), (-0.42, -1.68, 1.42),
    0.13, 6, "wood", "wood_light", "wood_light", "wood_dark",
))
wood_parts.append(make_cylinder_between(
    "Minimal_FireLog_C", (-0.48, -1.71, 1.50), (0.50, -1.67, 1.50),
    0.12, 6, "wood", "wood_light", "wood_light", "wood_dark",
))

main = join_objects(main_parts, "OutdoorOvenMinimal_Main")
fire = join_objects(fire_parts, "OutdoorOvenMinimal_Fire")
wood = join_objects(wood_parts, "OutdoorOvenMinimal_Wood")

root = bpy.data.objects.new("OutdoorOvenMinimal_ROOT", None)
generated.objects.link(root)
for obj in (main, fire, wood):
    obj.parent = root
    obj.location = (0.0, 0.0, 0.0)
    obj.rotation_euler = (0.0, 0.0, 0.0)
    obj.scale = (1.0, 1.0, 1.0)

root["style"] = "super_minimal_hypercasual"
root["design_revision"] = "minimal_1.0_reference_blockout"
root["front_axis"] = "-Y"

triangle_report = {}
for obj in (main, fire, wood):
    triangle_report[obj.name] = sum(
        max(0, len(polygon.vertices) - 2) for polygon in obj.data.polygons
    )
total_triangles = sum(triangle_report.values())
root["triangle_count"] = total_triangles

# Temporary preview rig.
scene = bpy.context.scene
preview_objects = []

bpy.ops.mesh.primitive_plane_add(size=20.0, location=(0.0, 0.3, -0.03))
ground = bpy.context.object
preview_objects.append(ground)
ground_material = bpy.data.materials.new("MinimalPreviewGround")
ground_material.diffuse_color = (0.12, 0.14, 0.16, 1.0)
ground.data.materials.append(ground_material)

camera_data = bpy.data.cameras.new("MinimalPreviewCamera")
camera = bpy.data.objects.new("MinimalPreviewCamera", camera_data)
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
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = location
    look_at(obj, (0.0, 0.2, 2.6))
    preview_objects.append(obj)


add_area_light("MinimalKey", (-4.5, -6.0, 8.5), 1250.0, 5.0, (1.0, 0.86, 0.72))
add_area_light("MinimalFill", (5.5, -1.0, 5.0), 850.0, 4.0, (0.72, 0.84, 1.0))
add_area_light("MinimalRim", (0.0, 5.0, 7.0), 950.0, 3.5, (1.0, 0.72, 0.55))

scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 768
scene.render.resolution_y = 768
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.world.color = (0.035, 0.045, 0.055)
try:
    scene.view_settings.look = "AgX - Medium High Contrast"
except Exception:
    pass

camera.data.type = "PERSP"
camera.data.lens = 60
camera.location = (7.5, -10.0, 6.8)
look_at(camera, (0.0, 0.25, 2.65))
scene.camera = camera

render_directory = os.path.abspath(os.path.join(
    os.path.dirname(bpy.data.filepath), "..", "Renders",
))
os.makedirs(render_directory, exist_ok=True)
preview_path = os.path.join(render_directory, "outdoorOven_minimal_preview.png")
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
scene.camera = None

output_path = os.path.join(os.path.dirname(bpy.data.filepath), "outdoorOven_minimal.blend")
activate_only(root)
bpy.ops.wm.save_as_mainfile(filepath=output_path)

validation = {}
for obj in (main, fire, wood):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    validation[obj.name] = {
        "triangles": triangle_report[obj.name],
        "non_manifold_edges": sum(1 for edge in bm.edges if not edge.is_manifold),
        "zero_area_faces": sum(1 for face in bm.faces if face.calc_area() < 1e-10),
    }
    bm.free()

print(json.dumps({
    "status": "generated_minimal_oven",
    "file": output_path,
    "preview": preview_path,
    "triangles": total_triangles,
    "triangle_report": triangle_report,
    "validation": validation,
    "material": palette.name,
}, indent=2))
