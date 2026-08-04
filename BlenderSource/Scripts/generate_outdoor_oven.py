import bpy
import math
import os
from mathutils import Vector


ASSET_COLLECTION = "OUTDOOR_OVEN_GENERATED"
ROOT_NAME = "OutdoorOven_ROOT"
PALETTE_MATERIAL_NAME = "Material.001"

# Coordinates point to the centres of existing 2x2 swatches in Palette.png.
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
}


def remove_collection(name):
    collection = bpy.data.collections.get(name)
    if collection is None:
        return
    for obj in list(collection.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.collections.remove(collection)


remove_collection(ASSET_COLLECTION)
generated = bpy.data.collections.new(ASSET_COLLECTION)
bpy.context.scene.collection.children.link(generated)

palette = bpy.data.materials.get(PALETTE_MATERIAL_NAME)
if palette is None:
    raise RuntimeError(f"Required palette material '{PALETTE_MATERIAL_NAME}' was not found")

if palette.use_nodes and palette.node_tree:
    for node in palette.node_tree.nodes:
        if node.bl_idname == "ShaderNodeTexImage" and node.image:
            node.interpolation = "Closest"
            node.extension = "EXTEND"
        if node.bl_idname == "ShaderNodeBsdfPrincipled":
            roughness = node.inputs.get("Roughness")
            if roughness:
                roughness.default_value = 0.82


def move_to_generated(obj):
    if obj.name not in generated.objects:
        generated.objects.link(obj)
    for collection in list(obj.users_collection):
        if collection != generated:
            collection.objects.unlink(obj)


def activate(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def apply_transforms(obj):
    activate(obj)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)


def add_palette(obj):
    obj.data.materials.clear()
    obj.data.materials.append(palette)


def swatch_uv(key):
    x, y = COLORS[key] if isinstance(key, str) else key
    return (x / 64.0, y / 16.0)


def paint_mesh(obj, base, light=None, dark=None, cap=None, cap_axis=None):
    mesh = obj.data
    mesh.update()
    uv_layer = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    base_uv = swatch_uv(base)
    light_uv = swatch_uv(light or base)
    dark_uv = swatch_uv(dark or base)
    cap_uv = swatch_uv(cap or light or base)
    axis = Vector(cap_axis).normalized() if cap_axis else None

    for poly in mesh.polygons:
        normal = poly.normal.normalized()
        if axis is not None and abs(normal.dot(axis)) > 0.86:
            uv = cap_uv
        elif normal.z > 0.55:
            uv = light_uv
        elif normal.z < -0.45 or normal.y > 0.65:
            uv = dark_uv
        elif normal.x < -0.65:
            uv = dark_uv
        else:
            uv = base_uv
        for loop_index in poly.loop_indices:
            uv_layer.data[loop_index].uv = uv


def bevel(obj, width=0.04, segments=1, angle=0.45):
    if width <= 0:
        return
    activate(obj)
    modifier = obj.modifiers.new(name="LowPolyBevel", type="BEVEL")
    modifier.width = width
    modifier.segments = segments
    modifier.limit_method = "ANGLE"
    modifier.angle_limit = angle
    bpy.ops.object.modifier_apply(modifier=modifier.name)


def make_box(name, location, dimensions, base, light=None, dark=None,
             bevel_width=0.035, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    apply_transforms(obj)
    move_to_generated(obj)
    add_palette(obj)
    bevel(obj, bevel_width)
    paint_mesh(obj, base, light, dark)
    return obj


def mesh_object(name, vertices, faces, base, light=None, dark=None, bevel_width=0.0):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.validate(verbose=False)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    generated.objects.link(obj)
    add_palette(obj)
    if bevel_width:
        bevel(obj, bevel_width)
    paint_mesh(obj, base, light, dark)
    return obj


def make_frustum(name, z_bottom, z_top, bottom_xy, top_xy, base, light, dark, bevel_width=0.04):
    bx, by = bottom_xy[0] * 0.5, bottom_xy[1] * 0.5
    tx, ty = top_xy[0] * 0.5, top_xy[1] * 0.5
    verts = [
        (-bx, -by, z_bottom), (bx, -by, z_bottom), (bx, by, z_bottom), (-bx, by, z_bottom),
        (-tx, -ty, z_top), (tx, -ty, z_top), (tx, ty, z_top), (-tx, ty, z_top),
    ]
    faces = [
        (0, 3, 2, 1), (4, 5, 6, 7),
        (0, 1, 5, 4), (1, 2, 6, 5),
        (2, 3, 7, 6), (3, 0, 4, 7),
    ]
    return mesh_object(name, verts, faces, base, light, dark, bevel_width)


def make_xz_prism(name, points, y_center, depth, base, light=None, dark=None, bevel_width=0.0):
    yf = y_center - depth * 0.5
    yb = y_center + depth * 0.5
    count = len(points)
    verts = [(x, yf, z) for x, z in points] + [(x, yb, z) for x, z in points]
    faces = [tuple(range(count)), tuple(range(count, count * 2))[::-1]]
    for i in range(count):
        j = (i + 1) % count
        faces.append((i, j, count + j, count + i))
    return mesh_object(name, verts, faces, base, light, dark, bevel_width)


def make_cylinder_between(name, start, end, radius, sides, base, cap=None,
                          light=None, dark=None, bevel_width=0.0):
    start_v = Vector(start)
    end_v = Vector(end)
    direction = end_v - start_v
    length = direction.length
    midpoint = (start_v + end_v) * 0.5
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=sides,
        radius=radius,
        depth=length,
        end_fill_type="NGON",
        location=midpoint,
    )
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = Vector((0.0, 0.0, 1.0)).rotation_difference(direction.normalized())
    apply_transforms(obj)
    move_to_generated(obj)
    add_palette(obj)
    if bevel_width:
        bevel(obj, bevel_width)
    paint_mesh(obj, base, light, dark, cap, direction.normalized())
    return obj


def make_icosphere(name, location, scale, base, light=None, dark=None, subdivisions=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    apply_transforms(obj)
    move_to_generated(obj)
    add_palette(obj)
    paint_mesh(obj, base, light, dark)
    return obj


def make_lathe(name, location, profile, sides, base, light=None, dark=None):
    lx, ly, lz = location
    verts = []
    for radius, height in profile:
        for side in range(sides):
            angle = 2.0 * math.pi * side / sides
            verts.append((lx + radius * math.cos(angle), ly + radius * math.sin(angle), lz + height))
    faces = []
    rings = len(profile)
    for ring in range(rings - 1):
        for side in range(sides):
            nxt = (side + 1) % sides
            a = ring * sides + side
            b = ring * sides + nxt
            c = (ring + 1) * sides + nxt
            d = (ring + 1) * sides + side
            faces.append((a, b, c, d))
    faces.append(tuple(range(sides))[::-1])
    faces.append(tuple((rings - 1) * sides + i for i in range(sides)))
    return mesh_object(name, verts, faces, base, light, dark)


def make_arch_panel(name, x, bottom, spring, radius, y, depth):
    points = [(x - radius, bottom), (x + radius, bottom), (x + radius, spring)]
    for i in range(1, 9):
        angle = i * math.pi / 9.0
        points.append((x + radius * math.cos(angle), spring + radius * math.sin(angle)))
    points.append((x - radius, spring))
    return make_xz_prism(name, points, y, depth, "black", "stone_dark", "black")


def make_arch(name, x, bottom, spring, radius, thickness, y, depth, segments):
    parts = [make_arch_panel(name + "_Cavity", x, bottom, spring, radius, y + 0.055, depth * 0.55)]
    jamb_height = spring - bottom
    jamb_count = 3
    for side_index, side in enumerate((-1.0, 1.0)):
        for row in range(jamb_count):
            z = bottom + (row + 0.5) * jamb_height / jamb_count
            color = "brick" if (row + side_index) % 2 == 0 else "brick_mid"
            parts.append(make_box(
                f"{name}_Jamb_{side_index}_{row}",
                (x + side * (radius + thickness * 0.5), y, z),
                (thickness * 0.94, depth, jamb_height / jamb_count * 0.92),
                color, "brick_light", "brick_dark", 0.025,
            ))

    inner = radius
    outer = radius + thickness
    for index in range(segments):
        a0 = index * math.pi / segments
        a1 = (index + 1) * math.pi / segments
        points = [
            (x + inner * math.cos(a0), spring + inner * math.sin(a0)),
            (x + inner * math.cos(a1), spring + inner * math.sin(a1)),
            (x + outer * math.cos(a1), spring + outer * math.sin(a1)),
            (x + outer * math.cos(a0), spring + outer * math.sin(a0)),
        ]
        color = "brick_light" if index == segments // 2 else ("brick" if index % 2 == 0 else "brick_mid")
        parts.append(make_xz_prism(
            f"{name}_ArchBrick_{index:02d}", points, y, depth,
            color, "brick_light", "brick_dark", 0.018,
        ))
    return parts


def join_objects(objects, name):
    objects = [obj for obj in objects if obj and obj.name in bpy.data.objects]
    if not objects:
        return None
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    joined = objects[0]
    joined.name = name
    while len(joined.data.materials) > 1:
        joined.data.materials.pop(index=len(joined.data.materials) - 1)
    for poly in joined.data.polygons:
        poly.material_index = 0
    return joined


main_parts = []
prop_parts = []
fire_parts = []

# Stone foundation and masonry courses.
main_parts.append(make_box("BaseCore", (0.0, 0.0, 0.86), (4.65, 2.85, 1.72),
                           "stone_dark", "stone_mid", "black", 0.055))

stone_colors = ["stone", "stone_mid", "stone_light", "stone_mid"]
row_z = [0.28, 0.82, 1.36]
for row, z in enumerate(row_z):
    widths = [0.86, 1.02, 0.92, 1.06, 0.88]
    if row % 2:
        widths = [0.55, 1.0, 1.02, 1.0, 1.03]
    total = sum(widths) + 0.055 * (len(widths) - 1)
    cursor = -total * 0.5
    for col, width in enumerate(widths):
        x = cursor + width * 0.5
        cursor += width + 0.055
        color = stone_colors[(row + col) % len(stone_colors)]
        main_parts.append(make_box(
            f"FrontStone_{row}_{col}", (x, -1.485, z), (width, 0.20, 0.47),
            color, "stone_light", "stone_dark", 0.035,
        ))

for side_index, x in enumerate((-2.41, 2.41)):
    for row, z in enumerate(row_z):
        for col, y in enumerate((-0.94, 0.0, 0.94)):
            color = stone_colors[(row + col + side_index) % len(stone_colors)]
            main_parts.append(make_box(
                f"SideStone_{side_index}_{row}_{col}", (x, y, z), (0.20, 0.86, 0.47),
                color, "stone_light", "stone_dark", 0.035,
            ))

main_parts.extend(make_arch("WoodStorage", 0.0, 0.08, 0.69, 0.68, 0.23, -1.625, 0.20, 9))

# Stored logs, with their cut ends facing the viewer.
storage_logs = [
    (-0.43, 0.28, 0.18), (0.0, 0.27, 0.19), (0.43, 0.29, 0.18),
    (-0.23, 0.57, 0.18), (0.23, 0.57, 0.18), (0.0, 0.84, 0.16),
]
for index, (x, z, radius) in enumerate(storage_logs):
    main_parts.append(make_cylinder_between(
        f"StoredLog_{index:02d}", (x, -1.78, z), (x, -1.12, z), radius, 8,
        "wood_dark", cap="wood_light", light="wood", dark="wood_dark", bevel_width=0.01,
    ))

# Hearth, stucco oven body, hood and chimney.
main_parts.append(make_box("HearthSlab", (0.0, 0.0, 1.88), (5.05, 3.25, 0.28),
                           "stone", "stone_light", "stone_dark", 0.065))
main_parts.append(make_box("LowerBrickBelt", (0.0, 0.0, 2.10), (4.58, 2.82, 0.19),
                           "brick", "brick_light", "brick_dark", 0.035))
main_parts.append(make_frustum("StuccoBody", 2.18, 4.72, (4.30, 2.72), (3.22, 2.08),
                               "cream", "cream_light", "cream_dark", 0.06))
main_parts.append(make_box("UpperBrickBelt", (0.0, 0.0, 4.76), (3.55, 2.35, 0.20),
                           "brick", "brick_light", "brick_dark", 0.035))
main_parts.append(make_frustum("ChimneyShoulder", 4.86, 5.18, (2.55, 1.88), (1.75, 1.43),
                               "cream", "cream_light", "cream_dark", 0.035))
main_parts.append(make_box("ChimneyNeck", (0.0, 0.0, 5.62), (1.70, 1.40, 0.92),
                           "cream", "cream_light", "cream_dark", 0.045))
main_parts.append(make_box("ChimneyBrickBelt", (0.0, 0.0, 6.06), (1.94, 1.62, 0.18),
                           "brick", "brick_light", "brick_dark", 0.03))
main_parts.append(make_box("ChimneyCap", (0.0, 0.0, 6.26), (2.18, 1.88, 0.28),
                           "cream_mid", "cream_light", "cream_dark", 0.065))

# Main firebox and its brick surround.
main_parts.extend(make_arch("Firebox", 0.0, 2.18, 3.00, 0.82, 0.27, -1.49, 0.25, 11))
main_parts.append(make_box("FireboxFloor", (0.0, -1.55, 2.22), (1.58, 0.78, 0.10),
                           "stone_dark", "stone", "black", 0.02))

upper_logs = [
    ((-0.52, -1.72, 2.36), (0.34, -1.67, 2.42), 0.105),
    ((-0.28, -1.70, 2.37), (0.56, -1.72, 2.34), 0.10),
    ((-0.34, -1.75, 2.50), (0.32, -1.73, 2.30), 0.085),
]
for index, (start, end, radius) in enumerate(upper_logs):
    fire_parts.append(make_cylinder_between(
        f"FireLog_{index:02d}", start, end, radius, 8,
        "wood_dark", cap="wood_light", light="wood", dark="wood_dark", bevel_width=0.008,
    ))

# Two-layer stylised flame, built from flat extrusions.
outer_flame = [(-0.38, 2.32), (-0.30, 2.73), (-0.12, 2.57), (0.0, 3.24),
               (0.16, 2.78), (0.32, 3.02), (0.39, 2.38), (0.0, 2.24)]
inner_flame = [(-0.19, 2.34), (-0.12, 2.64), (0.0, 2.47), (0.10, 2.87),
               (0.22, 2.40), (0.0, 2.27)]
fire_parts.append(make_xz_prism("FlameOuter", outer_flame, -1.735, 0.035,
                                "orange", "yellow", "brick"))
fire_parts.append(make_xz_prism("FlameInner", inner_flame, -1.765, 0.025,
                                "yellow", "cream_light", "orange"))

# Small front plaque.
main_parts.append(make_box("OvenPlaque", (0.0, -1.19, 4.14), (0.62, 0.08, 0.25),
                           "stone_mid", "stone_light", "stone_dark", 0.035))
for x in (-0.19, 0.19):
    main_parts.append(make_icosphere(f"PlaqueRivet_{x}", (x, -1.245, 4.14),
                                     (0.035, 0.022, 0.035), "stone_dark", subdivisions=1))

# Clay pot on the left side of the hearth.
pot_profile = [
    (0.22, 0.00), (0.32, 0.07), (0.40, 0.30), (0.37, 0.49),
    (0.29, 0.60), (0.35, 0.66), (0.35, 0.72), (0.25, 0.75),
]
prop_parts.append(make_lathe("ClayPot", (-1.48, -1.50, 2.05), pot_profile, 12,
                             "clay", "clay_light", "clay_dark"))
prop_parts.append(make_cylinder_between("ClayPotOpening", (-1.48, -1.50, 2.79),
                                        (-1.48, -1.50, 2.81), 0.245, 12,
                                        "black", cap="black", light="black", dark="black"))

# Wooden bread crate and a low-poly loaf.
crate_x, crate_y, crate_z = 1.55, -1.42, 2.10
prop_parts.append(make_box("CrateBottom", (crate_x, crate_y, crate_z + 0.06),
                           (1.12, 0.76, 0.12), "wood", "wood_light", "wood_dark", 0.025))
for index, z in enumerate((crate_z + 0.22, crate_z + 0.46)):
    prop_parts.append(make_box(f"CrateFrontBoard_{index}", (crate_x, crate_y - 0.39, z),
                               (1.10, 0.10, 0.19), "wood", "wood_light", "wood_dark", 0.025))
    prop_parts.append(make_box(f"CrateBackBoard_{index}", (crate_x, crate_y + 0.39, z),
                               (1.10, 0.10, 0.19), "wood_mid", "wood_light", "wood_dark", 0.025))
for side, x in enumerate((crate_x - 0.56, crate_x + 0.56)):
    prop_parts.append(make_box(f"CrateSide_{side}", (x, crate_y, crate_z + 0.34),
                               (0.10, 0.70, 0.58), "wood_mid", "wood_light", "wood_dark", 0.025))
prop_parts.append(make_icosphere("BreadLoaf", (crate_x, crate_y, crate_z + 0.73),
                                 (0.48, 0.31, 0.22), "bread", "cream_light", "wood", 2))
cloth_points = [
    (crate_x - 0.40, crate_z + 0.73), (crate_x + 0.40, crate_z + 0.73),
    (crate_x + 0.32, crate_z + 0.34), (crate_x + 0.04, crate_z + 0.43),
    (crate_x - 0.30, crate_z + 0.34),
]
prop_parts.append(make_xz_prism("BreadCloth", cloth_points, crate_y - 0.47, 0.035,
                                "cream_light", "cream_light", "cream_mid"))

# Shovel and poker leaning against the left front corner.
shovel_start = (-2.06, -1.82, 0.69)
shovel_end = (-1.48, -1.74, 3.08)
prop_parts.append(make_cylinder_between("ShovelHandle", shovel_start, shovel_end, 0.055, 8,
                                        "wood", cap="wood_light", light="wood_light", dark="wood_dark", bevel_width=0.008))
blade_points = [(-2.36, 0.08), (-1.78, 0.15), (-1.85, 0.89), (-2.17, 0.85)]
prop_parts.append(make_xz_prism("ShovelBlade", blade_points, -1.86, 0.12,
                                "wood", "wood_light", "wood_dark", 0.025))
prop_parts.append(make_cylinder_between("ShovelCollar", (-2.03, -1.84, 0.82),
                                        (-1.94, -1.82, 1.14), 0.075, 8,
                                        "metal", cap="stone_light", light="stone", dark="black", bevel_width=0.008))

poker_start = (-1.58, -1.91, 0.23)
poker_end = (-1.30, -1.86, 2.45)
prop_parts.append(make_cylinder_between("PokerShaft", poker_start, poker_end, 0.025, 8,
                                        "metal", cap="stone_light", light="stone", dark="black"))
prop_parts.append(make_cylinder_between("PokerHook", poker_end, (-1.46, -1.86, 2.62), 0.025, 8,
                                        "metal", cap="stone_light", light="stone", dark="black"))
prop_parts.append(make_box("ToolBracket", (-1.36, -1.66, 2.53), (0.48, 0.10, 0.12),
                           "metal", "stone", "black", 0.02))

# A few small grass blades soften the base without creating a ground mesh.
for index, (x, y, scale, tilt) in enumerate([
    (-2.22, -1.47, 0.30, -0.12), (-2.06, -1.52, 0.24, 0.18),
    (2.18, -1.46, 0.25, -0.16), (2.29, -1.38, 0.19, 0.14),
]):
    points = [(x - 0.045, 0.0), (x + 0.045, 0.0), (x + tilt, scale)]
    prop_parts.append(make_xz_prism(f"Grass_{index}", points, y, 0.018,
                                    "green", "green", "stone_dark"))

# Consolidate to a small number of game-ready mesh objects, all sharing one material.
main_obj = join_objects(main_parts, "OutdoorOven_Main")
fire_obj = join_objects(fire_parts, "OutdoorOven_FireAndLogs")
props_obj = join_objects(prop_parts, "OutdoorOven_Props")

root = bpy.data.objects.new(ROOT_NAME, None)
generated.objects.link(root)
root.empty_display_type = "PLAIN_AXES"
root.empty_display_size = 0.65
root["asset_type"] = "low_poly_outdoor_oven"
root["target_tris_min"] = 2000
root["target_tris_max"] = 10000

bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
for obj in (main_obj, fire_obj, props_obj):
    if obj is None:
        continue
    obj.parent = root
    activate(obj)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR", center="MEDIAN")
    obj.rotation_mode = "XYZ"
    obj["uses_palette_atlas"] = True

# Deterministic triangle report after every modifier has been applied.
depsgraph = bpy.context.evaluated_depsgraph_get()
triangle_report = {}
total_tris = 0
for obj in (main_obj, fire_obj, props_obj):
    evaluated = obj.evaluated_get(depsgraph)
    evaluated_mesh = evaluated.to_mesh()
    evaluated_mesh.calc_loop_triangles()
    count = len(evaluated_mesh.loop_triangles)
    triangle_report[obj.name] = count
    total_tris += count
    evaluated.to_mesh_clear()

root["triangle_count"] = total_tris
root["triangle_report"] = str(triangle_report)

# Set a useful material-preview viewport view.
for area in bpy.context.screen.areas if bpy.context.screen else []:
    if area.type == "VIEW_3D":
        area.spaces.active.shading.type = "MATERIAL"
        area.spaces.active.shading.light = "STUDIO"
        area.spaces.active.shading.show_shadows = True
        area.spaces.active.shading.show_cavity = True
        area.spaces.active.shading.cavity_type = "BOTH"
        area.spaces.active.region_3d.view_distance = 9.0

# Save the asset before making the temporary preview setup.
if not bpy.data.filepath:
    raise RuntimeError("The .blend file must be saved before generation")
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)


def look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


# Render a review image, then remove all preview-only objects/materials.
scene = bpy.context.scene
preview_objects = []

camera_data = bpy.data.cameras.new("__OutdoorOvenPreviewCameraData")
camera = bpy.data.objects.new("__OutdoorOvenPreviewCamera", camera_data)
scene.collection.objects.link(camera)
preview_objects.append(camera)
camera.location = (8.3, -10.5, 7.0)
camera.data.lens = 57
look_at(camera, (0.0, 0.0, 2.85))
scene.camera = camera

for name, location, energy, size in [
    ("Key", (-5.0, -6.0, 9.0), 1050.0, 5.0),
    ("Fill", (5.0, -4.0, 6.0), 700.0, 4.0),
    ("Rim", (1.0, 5.0, 8.0), 900.0, 4.0),
]:
    light_data = bpy.data.lights.new("__Preview" + name + "Data", type="AREA")
    light_data.energy = energy
    light_data.shape = "DISK"
    light_data.size = size
    light = bpy.data.objects.new("__Preview" + name, light_data)
    scene.collection.objects.link(light)
    preview_objects.append(light)
    light.location = location
    look_at(light, (0.0, 0.0, 2.5))

ground_mat = bpy.data.materials.new("__OutdoorOvenPreviewGround")
ground_mat.diffuse_color = (0.12, 0.14, 0.11, 1.0)
ground_mat.use_nodes = True
ground_bsdf = ground_mat.node_tree.nodes.get("Principled BSDF")
if ground_bsdf:
    ground_bsdf.inputs["Base Color"].default_value = (0.12, 0.14, 0.11, 1.0)
    ground_bsdf.inputs["Roughness"].default_value = 0.95
bpy.ops.mesh.primitive_plane_add(size=30.0, location=(0.0, 0.0, -0.035))
ground = bpy.context.object
ground.name = "__OutdoorOvenPreviewGround"
ground.data.materials.append(ground_mat)
preview_objects.append(ground)

scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 768
scene.render.resolution_y = 768
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.film_transparent = False
scene.world.color = (0.035, 0.045, 0.055)
try:
    scene.view_settings.look = "AgX - Medium High Contrast"
except Exception:
    pass

preview_path = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "Renders", "outdoorOven_preview.png"))
os.makedirs(os.path.dirname(preview_path), exist_ok=True)
scene.render.filepath = preview_path
bpy.ops.render.render(write_still=True)

for obj in preview_objects:
    data = obj.data
    bpy.data.objects.remove(obj, do_unlink=True)
    if data and data.users == 0:
        if isinstance(data, bpy.types.Camera):
            bpy.data.cameras.remove(data)
        elif isinstance(data, bpy.types.Light):
            bpy.data.lights.remove(data)
        elif isinstance(data, bpy.types.Mesh):
            bpy.data.meshes.remove(data)
if ground_mat.users == 0:
    bpy.data.materials.remove(ground_mat)

scene.camera = None
activate(root)
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)

print({
    "status": "generated",
    "file": bpy.data.filepath,
    "preview": preview_path,
    "triangles": total_tris,
    "triangle_report": triangle_report,
    "mesh_objects": [obj.name for obj in (main_obj, fire_obj, props_obj)],
    "material": palette.name,
})
