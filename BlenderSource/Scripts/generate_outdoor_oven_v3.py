import bpy
import bmesh
import math
import os
from mathutils import Vector


# Load only the proven mesh/palette helpers. The split prevents the V1 asset from building.
helper_path = os.path.join(os.path.dirname(__file__), "generate_outdoor_oven.py")
with open(helper_path, "r", encoding="utf-8") as helper_file:
    helper_source = helper_file.read().split("main_parts = []", 1)[0]
exec(compile(helper_source, helper_path + "::<helpers>", "exec"), globals())


def superellipse_component(value, exponent):
    if abs(value) < 1e-8:
        return 0.0
    return math.copysign(abs(value) ** (2.0 / exponent), value)


def make_faceted_dome(name, rings, sides=16):
    """Build a square-ish faceted oven shell from rounded-rectangle rings."""
    verts = []
    for z, width, depth, center_y, exponent in rings:
        half_w = width * 0.5
        half_d = depth * 0.5
        for i in range(sides):
            angle = 2.0 * math.pi * i / sides
            x = half_w * superellipse_component(math.cos(angle), exponent)
            y = center_y + half_d * superellipse_component(math.sin(angle), exponent)
            verts.append((x, y, z))

    faces = []
    ring_count = len(rings)
    for ring in range(ring_count - 1):
        for i in range(sides):
            nxt = (i + 1) % sides
            a = ring * sides + i
            b = ring * sides + nxt
            c = (ring + 1) * sides + nxt
            d = (ring + 1) * sides + i
            faces.append((a, b, c, d))
    faces.append(tuple(range(sides))[::-1])
    top = (ring_count - 1) * sides
    faces.append(tuple(top + i for i in range(sides)))
    return mesh_object(name, verts, faces, "cream", "cream_light", "cream_dark")


def make_segmented_arch(name, x, bottom, spring, radius, thickness,
                        y, depth, segments, gap_degrees=1.2):
    """One connected arch with shallow radial mortar seams on its front face."""
    parts = [make_arch_panel(name + "_Cavity", x, bottom, spring, radius,
                             y + depth * 0.33, depth * 0.30)]

    # Build the jambs and curved header as one watertight U-shaped strip.
    # Each path node stores an inner and outer point in the X/Z plane.
    inner = radius
    outer = radius + thickness
    nodes = [
        ((x - inner, bottom), (x - outer, bottom)),
        ((x - inner, spring), (x - outer, spring)),
    ]
    for index in range(1, segments + 1):
        angle = math.pi - index * math.pi / segments
        nodes.append((
            (x + inner * math.cos(angle), spring + inner * math.sin(angle)),
            (x + outer * math.cos(angle), spring + outer * math.sin(angle)),
        ))
    nodes.append(((x + inner, bottom), (x + outer, bottom)))

    y_front = y - depth * 0.5
    y_back = y + depth * 0.5

    def move_toward(point, target, distance):
        dx = target[0] - point[0]
        dz = target[1] - point[1]
        length = math.hypot(dx, dz)
        amount = min(0.45, distance / length)
        return (point[0] + dx * amount, point[1] + dz * amount)

    def offset_section(section, neighbor, distance):
        return (
            move_toward(section[0], neighbor[0], distance),
            move_toward(section[1], neighbor[1], distance),
        )

    # Three front cross-sections around every joint make a narrow recessed V.
    # The groove is part of the same mesh, rather than a floating line or a gap.
    seam_half_width = max(0.018, min(
        0.026, thickness * math.radians(gap_degrees) * 2.5,
    ))
    groove_depth = min(0.018, depth * 0.065)
    sections = [(nodes[0], y_front)]
    for index in range(1, len(nodes) - 1):
        sections.extend([
            (offset_section(nodes[index], nodes[index - 1], seam_half_width), y_front),
            (nodes[index], y_front + groove_depth),
            (offset_section(nodes[index], nodes[index + 1], seam_half_width), y_front),
        ])
    sections.append((nodes[-1], y_front))

    vertices = []
    for (inner_point, outer_point), section_front in sections:
        vertices.extend([
            (inner_point[0], section_front, inner_point[1]),
            (outer_point[0], section_front, outer_point[1]),
            (inner_point[0], y_back, inner_point[1]),
            (outer_point[0], y_back, outer_point[1]),
        ])

    faces = []
    for index in range(len(sections) - 1):
        current = index * 4
        following = (index + 1) * 4
        # Front, back, inner reveal and outer perimeter.
        faces.extend([
            (current, current + 1, following + 1, following),
            (current + 2, following + 2, following + 3, current + 3),
            (current, following, following + 2, current + 2),
            (current + 1, current + 3, following + 3, following + 1),
        ])
    last = (len(sections) - 1) * 4
    faces.extend([
        (0, 2, 3, 1),
        (last, last + 1, last + 3, last + 2),
    ])
    parts.append(mesh_object(
        name + "_Unified", vertices, faces,
        "brick", "brick_light", "brick_dark", 0.008,
    ))
    return parts


def make_running_bond_facade(name, axis, u_min, u_max, z_min, z_max,
                             front_plane, back_plane, outward_sign,
                             courses=2, bricks_per_course=4,
                             seam_half_width=0.027, groove_depth=0.020):
    """A single watertight masonry skin with staggered V-grooves."""
    row_height = (z_max - z_min) / courses
    brick_width = (u_max - u_min) / bricks_per_course

    # Running bond: the lower course begins with a half brick; the next is full.
    joints_by_row = []
    all_joints = []
    for row in range(courses):
        offset = 0.5 * brick_width if row % 2 == 0 else brick_width
        joints = []
        joint = u_min + offset
        while joint < u_max - 1e-6:
            joints.append(joint)
            all_joints.append(joint)
            joint += brick_width
        joints_by_row.append(joints)

    u_values = {u_min, u_max}
    for joint in all_joints:
        u_values.update((joint - seam_half_width, joint, joint + seam_half_width))
    u_values = sorted(max(u_min, min(u_max, value)) for value in u_values)

    z_values = {z_min, z_max}
    horizontal_joints = []
    for row in range(1, courses):
        joint_z = z_min + row * row_height
        horizontal_joints.append(joint_z)
        z_values.update((
            joint_z - seam_half_width,
            joint_z,
            joint_z + seam_half_width,
        ))
    z_values = sorted(max(z_min, min(z_max, value)) for value in z_values)

    def triangular_groove(distance):
        if distance >= seam_half_width:
            return 0.0
        return groove_depth * (1.0 - distance / seam_half_width)

    def recess_at(u, z):
        recess = 0.0
        for joint_z in horizontal_joints:
            recess = max(recess, triangular_groove(abs(z - joint_z)))
        for row, joints in enumerate(joints_by_row):
            row_bottom = z_min + row * row_height
            row_top = row_bottom + row_height
            if row_bottom - 1e-6 <= z <= row_top + 1e-6:
                for joint in joints:
                    recess = max(recess, triangular_groove(abs(u - joint)))
        return recess

    inward_sign = 1.0 if back_plane > front_plane else -1.0

    def point(u, plane, z):
        if axis == "Y":
            return (u, plane, z)
        return (plane, u, z)

    columns = len(u_values)
    rows = len(z_values)
    vertices = []
    for z in z_values:
        for u in u_values:
            plane = front_plane + inward_sign * recess_at(u, z)
            vertices.append(point(u, plane, z))
    front_count = len(vertices)
    for z in z_values:
        for u in u_values:
            vertices.append(point(u, back_plane, z))

    faces = []
    natural_outward = -1.0 if axis == "Y" else 1.0
    front_reversed = outward_sign != natural_outward
    for row in range(rows - 1):
        for column in range(columns - 1):
            bottom_left = row * columns + column
            bottom_right = bottom_left + 1
            top_left = bottom_left + columns
            top_right = top_left + 1
            front_face = (bottom_left, bottom_right, top_right, top_left)
            if front_reversed:
                front_face = front_face[::-1]
            faces.append(front_face)
            back_face = tuple(index + front_count for index in front_face)[::-1]
            faces.append(back_face)

    # Close the four perimeter walls. Normal orientation is fixed below.
    perimeter = []
    perimeter.extend(range(columns))
    perimeter.extend(row * columns + columns - 1 for row in range(1, rows))
    perimeter.extend(range((rows - 1) * columns + columns - 2,
                           (rows - 1) * columns - 1, -1))
    perimeter.extend(row * columns for row in range(rows - 2, 0, -1))
    for index, current in enumerate(perimeter):
        following = perimeter[(index + 1) % len(perimeter)]
        faces.append((current, following, following + front_count, current + front_count))

    facade = mesh_object(
        name, vertices, faces, "stone", "stone", "stone_mid", 0.0,
    )
    bm = bmesh.new()
    bm.from_mesh(facade.data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(facade.data)
    bm.free()
    facade.data.update()
    bevel(facade, 0.006)
    paint_mesh(facade, "stone", "stone", "stone_mid")
    return facade


def join_clean(objects, name):
    joined = join_objects(objects, name)
    joined.data.validate(verbose=False, clean_customdata=False)
    joined.data.update()
    return joined


main_parts = []
fire_parts = []
prop_parts = []

# Square two-course stone plinth.
base_front = -1.48
base_depth = 4.55
base_center_y = base_front + base_depth * 0.5
main_parts.append(make_box(
    "V3_BaseCore", (0.0, base_center_y, 0.78), (4.78, base_depth, 1.56),
    "stone_mid", "stone", "stone_dark", 0.035,
))

# Three continuous masonry skins with staggered running-bond joints.
front_total = 4.66
front_start = -front_total * 0.5
main_parts.append(make_running_bond_facade(
    "V3_FrontMasonryUnified", "Y",
    front_start, -front_start, 0.04, 1.51,
    -1.533, -1.478, -1.0,
))

side_panel_length = 1.10
side_total = side_panel_length * 4 + 0.025 * 3
side_start = base_center_y - side_total * 0.5
side_end = side_start + side_total
main_parts.append(make_running_bond_facade(
    "V3_LeftMasonryUnified", "X",
    side_start, side_end, 0.04, 1.51,
    -2.443, -2.388, -1.0,
))
main_parts.append(make_running_bond_facade(
    "V3_RightMasonryUnified", "X",
    side_start, side_end, 0.04, 1.51,
    2.443, 2.388, 1.0,
))

# Lower wood niche: a single clean arch with integrated radial joints.
main_parts.extend(make_segmented_arch(
    "V3_WoodNiche", 0.0, 0.06, 0.57, 0.72, 0.25,
    -1.65, 0.22, segments=3, gap_degrees=1.6,
))

for index, (x, z, radius) in enumerate([
    (-0.44, 0.27, 0.18), (0.0, 0.26, 0.19), (0.44, 0.28, 0.18),
    (-0.23, 0.56, 0.18), (0.23, 0.56, 0.18), (0.0, 0.84, 0.16),
]):
    main_parts.append(make_cylinder_between(
        f"V3_StoredLog_{index}", (x, -1.80, z), (x, -0.92, z), radius, 8,
        "wood_dark", cap="wood_light", light="wood", dark="wood_dark", bevel_width=0.008,
    ))

# Heavy shelf and restrained terracotta belt.
slab_front = -1.76
slab_depth = 4.86
slab_center_y = slab_front + slab_depth * 0.5
main_parts.append(make_box(
    "V3_HearthSlab", (0.0, slab_center_y, 1.63), (5.08, slab_depth, 0.24),
    "stone", "stone_light", "stone_dark", 0.055,
))
main_parts.append(make_box(
    "V3_TerracottaBelt", (0.0, 0.72, 1.79), (4.72, 4.33, 0.16),
    "brick", "brick_light", "brick_dark", 0.028,
))

# Rounded-square, visibly faceted shell. The front stays fixed while the rear remains deep.
upper_back_shift = 0.40
dome_rings = [
    (1.88, 4.36, 4.16, 0.54 + upper_back_shift, 5.0),
    (2.28, 4.36, 4.16, 0.54 + upper_back_shift, 5.0),
    (3.18, 4.28, 4.08, 0.54 + upper_back_shift, 4.7),
    (3.92, 3.92, 3.76, 0.52 + upper_back_shift, 4.2),
    (4.48, 3.28, 3.14, 0.48 + upper_back_shift, 3.8),
    (4.77, 2.24, 2.12, 0.44 + upper_back_shift, 3.6),
]
main_parts.append(make_faceted_dome("V3_FacetedDome", dome_rings, sides=16))

# Short, weighty chimney like the selected visual concept.
main_parts.append(make_box(
    "V3_ChimneyNeck", (0.0, 0.44 + upper_back_shift, 4.99), (1.68, 1.60, 0.44),
    "cream_mid", "cream_light", "cream_dark", 0.035,
))
main_parts.append(make_box(
    "V3_ChimneyCap", (0.0, 0.44 + upper_back_shift, 5.29), (2.06, 1.98, 0.28),
    "brick", "brick_light", "brick_dark", 0.06,
))

# Large five-piece cooking arch, the main visual feature.
main_parts.extend(make_segmented_arch(
    "V3_Firebox", 0.0, 1.87, 2.58, 1.02, 0.34,
    -1.64 + upper_back_shift, 0.28, segments=5, gap_degrees=1.2,
))
main_parts.append(make_box(
    "V3_FireboxFloor", (0.0, -1.52 + upper_back_shift, 1.92), (1.98, 1.00, 0.10),
    "stone_mid", "stone_light", "stone_dark", 0.018,
))

# Fire and cooking logs.
for index, (start, end, radius) in enumerate([
    ((-0.58, -1.76, 2.05), (0.38, -1.68, 2.12), 0.105),
    ((-0.36, -1.72, 2.13), (0.56, -1.75, 2.04), 0.10),
    ((-0.25, -1.77, 2.15), (0.28, -1.72, 1.99), 0.08),
]):
    start = (start[0], start[1] + upper_back_shift, start[2])
    end = (end[0], end[1] + upper_back_shift, end[2])
    fire_parts.append(make_cylinder_between(
        f"V3_FireLog_{index}", start, end, radius, 8,
        "wood_dark", cap="wood_light", light="wood", dark="wood_dark", bevel_width=0.007,
    ))

outer_flame = [
    (-0.38, 2.03), (-0.28, 2.48), (-0.10, 2.30), (0.0, 2.88),
    (0.16, 2.43), (0.30, 2.66), (0.39, 2.08), (0.0, 1.98),
]
inner_flame = [
    (-0.18, 2.04), (-0.10, 2.34), (0.0, 2.21),
    (0.10, 2.53), (0.20, 2.08), (0.0, 2.00),
]
fire_parts.append(make_xz_prism(
    "V3_FlameOuter", outer_flame, -1.79 + upper_back_shift, 0.032,
    "orange", "yellow", "brick",
))
fire_parts.append(make_xz_prism(
    "V3_FlameInner", inner_flame, -1.82 + upper_back_shift, 0.022,
    "yellow", "cream_light", "orange",
))

# Clay pot with small angular handles.
pot_profile = [
    (0.20, 0.00), (0.29, 0.06), (0.36, 0.27), (0.33, 0.45),
    (0.25, 0.55), (0.31, 0.61), (0.31, 0.67), (0.22, 0.70),
]
pot_x, pot_y, pot_z = -1.66, -1.64, 1.73
prop_parts.append(make_lathe(
    "V3_ClayPot", (pot_x, pot_y, pot_z), pot_profile, 10,
    "clay", "clay_light", "clay_dark",
))
prop_parts.append(make_cylinder_between(
    "V3_PotOpening", (pot_x, pot_y, pot_z + 0.69), (pot_x, pot_y, pot_z + 0.71),
    0.215, 10, "black", cap="black", light="black", dark="black",
))
for side_index, side in enumerate((-1.0, 1.0)):
    hx = pot_x + side * 0.37
    prop_parts.append(make_cylinder_between(
        f"V3_PotHandleA_{side_index}", (pot_x + side * 0.27, pot_y, pot_z + 0.48),
        (hx, pot_y, pot_z + 0.38), 0.035, 6,
        "clay", cap="clay_light", light="clay_light", dark="clay_dark",
    ))
    prop_parts.append(make_cylinder_between(
        f"V3_PotHandleB_{side_index}", (hx, pot_y, pot_z + 0.38),
        (pot_x + side * 0.29, pot_y, pot_z + 0.26), 0.035, 6,
        "clay", cap="clay_light", light="clay_light", dark="clay_dark",
    ))

# Compact bread crate on the right.
crate_x, crate_y, crate_z = 1.68, -1.56, 1.72
prop_parts.append(make_box(
    "V3_CrateBottom", (crate_x, crate_y, crate_z + 0.05),
    (1.06, 0.72, 0.10), "wood", "wood_light", "wood_dark", 0.02,
))
for side_index, x in enumerate((crate_x - 0.52, crate_x + 0.52)):
    prop_parts.append(make_box(
        f"V3_CrateSide_{side_index}", (x, crate_y, crate_z + 0.31),
        (0.09, 0.68, 0.52), "wood", "wood_light", "wood_dark", 0.02,
    ))
for board_index, z in enumerate((crate_z + 0.18, crate_z + 0.40)):
    prop_parts.append(make_box(
        f"V3_CrateFront_{board_index}", (crate_x, crate_y - 0.37, z),
        (1.02, 0.08, 0.17), "wood", "wood_light", "wood_dark", 0.02,
    ))
prop_parts.append(make_icosphere(
    "V3_BreadA", (crate_x - 0.22, crate_y, crate_z + 0.63),
    (0.31, 0.25, 0.19), "bread", "cream_light", "wood", 2,
))
prop_parts.append(make_icosphere(
    "V3_BreadB", (crate_x + 0.20, crate_y + 0.02, crate_z + 0.61),
    (0.29, 0.24, 0.18), "bread", "cream_light", "wood", 2,
))

# One readable shovel on the right side.
shovel_start = (2.12, -1.70, 0.55)
shovel_end = (1.67, -1.62, 2.74)
prop_parts.append(make_cylinder_between(
    "V3_ShovelHandle", shovel_start, shovel_end, 0.052, 8,
    "wood", cap="wood_light", light="wood_light", dark="wood_dark", bevel_width=0.007,
))
blade_points = [(1.84, 0.06), (2.37, 0.12), (2.30, 0.72), (2.02, 0.70)]
prop_parts.append(make_xz_prism(
    "V3_ShovelBlade", blade_points, -1.75, 0.11,
    "metal", "stone", "black", 0.024,
))
prop_parts.append(make_cylinder_between(
    "V3_ShovelCollar", (2.08, -1.72, 0.66), (2.00, -1.70, 0.98),
    0.069, 8, "metal", cap="stone_light", light="stone", dark="black", bevel_width=0.006,
))

main_obj = join_clean(main_parts, "OutdoorOvenV3_Main")
fire_obj = join_clean(fire_parts, "OutdoorOvenV3_Fire")
props_obj = join_clean(prop_parts, "OutdoorOvenV3_Props")

root = bpy.data.objects.new("OutdoorOvenV3_ROOT", None)
generated.objects.link(root)
root.empty_display_type = "PLAIN_AXES"
root.empty_display_size = 0.65
root["asset_type"] = "low_poly_outdoor_oven"
root["design_version"] = 3
root["upper_back_shift"] = upper_back_shift
root["design_revision"] = "3.5_unified_running_bond_base"
root["concept"] = "recommended_hypercasual_square_dome"
root["target_tris_min"] = 2000
root["target_tris_max"] = 10000

bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
for obj in (main_obj, fire_obj, props_obj):
    obj.parent = root
    activate(obj)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR", center="MEDIAN")
    obj.rotation_mode = "XYZ"
    obj["uses_palette_atlas"] = True

depsgraph = bpy.context.evaluated_depsgraph_get()
triangle_report = {}
total_tris = 0
for obj in (main_obj, fire_obj, props_obj):
    evaluated = obj.evaluated_get(depsgraph)
    evaluated_mesh = evaluated.to_mesh()
    evaluated_mesh.calc_loop_triangles()
    triangle_report[obj.name] = len(evaluated_mesh.loop_triangles)
    total_tris += triangle_report[obj.name]
    evaluated.to_mesh_clear()
root["triangle_count"] = total_tris
root["triangle_report"] = str(triangle_report)

for area in bpy.context.screen.areas if bpy.context.screen else []:
    if area.type == "VIEW_3D":
        area.spaces.active.shading.type = "MATERIAL"
        area.spaces.active.shading.show_shadows = True
        area.spaces.active.shading.show_cavity = True
        area.spaces.active.shading.cavity_type = "BOTH"

if not bpy.data.filepath:
    raise RuntimeError("The .blend file must be saved before generation")
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)


def look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


# Temporary preview setup; all non-generated objects are hidden only during rendering.
scene = bpy.context.scene
hidden_states = {}
for obj in scene.objects:
    if obj.name not in generated.objects and not obj.name.startswith("__V3Preview"):
        hidden_states[obj.name] = obj.hide_render
        obj.hide_render = True

preview_objects = []
camera_data = bpy.data.cameras.new("__V3PreviewCameraData")
camera = bpy.data.objects.new("__V3PreviewCamera", camera_data)
scene.collection.objects.link(camera)
preview_objects.append(camera)
scene.camera = camera

for name, location, energy, size in [
    ("Key", (-5.5, -6.5, 8.5), 1100.0, 5.0),
    ("Fill", (5.5, -3.5, 6.0), 700.0, 4.0),
    ("Rim", (1.0, 6.0, 7.5), 900.0, 4.0),
]:
    light_data = bpy.data.lights.new("__V3Preview" + name + "Data", type="AREA")
    light_data.energy = energy
    light_data.shape = "DISK"
    light_data.size = size
    light = bpy.data.objects.new("__V3Preview" + name, light_data)
    scene.collection.objects.link(light)
    preview_objects.append(light)
    light.location = location
    look_at(light, (0.0, 0.55, 2.35))

ground_mat = bpy.data.materials.new("__V3PreviewGroundMat")
ground_mat.use_nodes = True
ground_bsdf = ground_mat.node_tree.nodes.get("Principled BSDF")
if ground_bsdf:
    ground_bsdf.inputs["Base Color"].default_value = (0.12, 0.14, 0.11, 1.0)
    ground_bsdf.inputs["Roughness"].default_value = 0.95
bpy.ops.mesh.primitive_plane_add(size=30.0, location=(0.0, 0.65, -0.035))
ground = bpy.context.object
ground.name = "__V3PreviewGround"
ground.data.materials.append(ground_mat)
preview_objects.append(ground)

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

render_dir = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "Renders"))
os.makedirs(render_dir, exist_ok=True)

camera.data.type = "PERSP"
camera.data.lens = 58
camera.location = (8.3, -10.8, 6.4)
look_at(camera, (0.0, 0.55, 2.35))
preview_path = os.path.join(render_dir, "outdoorOven_v3_preview.png")
scene.render.filepath = preview_path
bpy.ops.render.render(write_still=True)

camera.data.type = "ORTHO"
camera.data.ortho_scale = 6.4
camera.location = (0.0, 0.72, 11.5)
look_at(camera, (0.0, 0.72, 0.0))
top_path = os.path.join(render_dir, "outdoorOven_v3_top.png")
scene.render.filepath = top_path
bpy.ops.render.render(write_still=True)

camera.data.type = "ORTHO"
camera.data.ortho_scale = 6.2
camera.location = (10.0, 0.72, 3.0)
look_at(camera, (0.0, 0.72, 2.55))
side_path = os.path.join(render_dir, "outdoorOven_v3_side.png")
scene.render.filepath = side_path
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

for name, state in hidden_states.items():
    obj = bpy.data.objects.get(name)
    if obj:
        obj.hide_render = state

scene.camera = None
activate(root)
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)

print({
    "status": "generated_v3",
    "file": bpy.data.filepath,
    "preview": preview_path,
    "top_preview": top_path,
    "side_preview": side_path,
    "triangles": total_tris,
    "triangle_report": triangle_report,
    "material": palette.name,
})
