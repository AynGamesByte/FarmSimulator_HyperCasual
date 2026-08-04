import bpy
import math
import os
from mathutils import Vector


# Reuse the tested palette/mesh helpers from V1 without executing its build section.
helper_path = os.path.join(os.path.dirname(__file__), "generate_outdoor_oven.py")
with open(helper_path, "r", encoding="utf-8") as helper_file:
    helper_source = helper_file.read().split("main_parts = []", 1)[0]
exec(compile(helper_source, helper_path + "::<helpers>", "exec"), globals())


def make_offset_frustum(name, z_bottom, z_top, bottom_xy, top_xy,
                        bottom_y, top_y, base, light, dark, bevel_width=0.04):
    bx, by = bottom_xy[0] * 0.5, bottom_xy[1] * 0.5
    tx, ty = top_xy[0] * 0.5, top_xy[1] * 0.5
    verts = [
        (-bx, bottom_y - by, z_bottom), (bx, bottom_y - by, z_bottom),
        (bx, bottom_y + by, z_bottom), (-bx, bottom_y + by, z_bottom),
        (-tx, top_y - ty, z_top), (tx, top_y - ty, z_top),
        (tx, top_y + ty, z_top), (-tx, top_y + ty, z_top),
    ]
    faces = [
        (0, 3, 2, 1), (4, 5, 6, 7),
        (0, 1, 5, 4), (1, 2, 6, 5),
        (2, 3, 7, 6), (3, 0, 4, 7),
    ]
    return mesh_object(name, verts, faces, base, light, dark, bevel_width)


def make_clean_arch(name, x, bottom, spring, radius, thickness, y, depth, segments=10):
    parts = [make_arch_panel(name + "_Cavity", x, bottom, spring, radius, y + 0.055, depth * 0.48)]

    jamb_height = spring - bottom
    for side_index, side in enumerate((-1.0, 1.0)):
        parts.append(make_box(
            f"{name}_Jamb_{side_index}",
            (x + side * (radius + thickness * 0.5), y, bottom + jamb_height * 0.5),
            (thickness, depth, jamb_height),
            "brick", "brick_light", "brick_dark", 0.025,
        ))

    inner = radius
    outer = radius + thickness
    yf = y - depth * 0.5
    yb = y + depth * 0.5
    verts = []
    for front_back_y in (yf, yb):
        for i in range(segments + 1):
            angle = i * math.pi / segments
            verts.append((x + inner * math.cos(angle), front_back_y, spring + inner * math.sin(angle)))
            verts.append((x + outer * math.cos(angle), front_back_y, spring + outer * math.sin(angle)))

    strip = (segments + 1) * 2
    faces = []
    for i in range(segments):
        a = i * 2
        b = (i + 1) * 2
        faces.append((a, b, b + 1, a + 1))
        faces.append((a + strip + 1, b + strip + 1, b + strip, a + strip))
        faces.append((a + 1, b + 1, b + strip + 1, a + strip + 1))
        faces.append((b, a, a + strip, b + strip))
    faces.append((0, 1, strip + 1, strip))
    end = segments * 2
    faces.append((end + 1, end, end + strip, end + strip + 1))
    parts.append(mesh_object(name + "_ContinuousRing", verts, faces,
                             "brick", "brick_light", "brick_dark", 0.018))

    # A single clean keystone gives the arch character without noisy brick seams.
    key_points = [
        (x - thickness * 0.48, spring + outer - 0.04),
        (x + thickness * 0.48, spring + outer - 0.04),
        (x + thickness * 0.38, spring + outer + thickness * 0.48),
        (x - thickness * 0.38, spring + outer + thickness * 0.48),
    ]
    parts.append(make_xz_prism(name + "_Keystone", key_points, y - 0.018, depth + 0.035,
                               "brick_light", "brick_light", "brick_mid", 0.012))
    return parts


def join_objects_clean(objects, name):
    joined = join_objects(objects, name)
    if joined:
        joined.data.validate(verbose=False, clean_customdata=False)
        joined.data.update()
    return joined


main_parts = []
prop_parts = []
fire_parts = []

# V2 footprint: front stays in place while the rear extends to roughly square proportions.
base_front = -1.46
base_depth = 4.50
base_y = base_front + base_depth * 0.5
main_parts.append(make_box("BaseCore_V2", (0.0, base_y, 0.82), (4.72, base_depth, 1.64),
                           "stone_mid", "stone_light", "stone_dark", 0.05))

# Clean, regular masonry: four large blocks per course, with an orderly half-step offset.
row_z = [0.27, 0.80, 1.33]
for row, z in enumerate(row_z):
    if row % 2 == 0:
        blocks = [(-1.77, 1.10), (-0.59, 1.10), (0.59, 1.10), (1.77, 1.10)]
    else:
        blocks = [(-2.06, 0.52), (-1.17, 1.12), (0.0, 1.12), (1.17, 1.12), (2.06, 0.52)]
    for col, (x, width) in enumerate(blocks):
        color = "stone" if (row + col) % 2 == 0 else "stone_mid"
        main_parts.append(make_box(
            f"V2_FrontStone_{row}_{col}", (x, base_front - 0.055, z), (width, 0.16, 0.46),
            color, "stone_light", "stone_dark", 0.025,
        ))

# Side panels follow the same grid and make the added depth intentional from every angle.
side_y_positions = [-0.88, 0.19, 1.26, 2.33]
for side_index, x in enumerate((-2.415, 2.415)):
    for row, z in enumerate(row_z):
        positions = side_y_positions if row % 2 == 0 else [-1.15, -0.35, 0.72, 1.79, 2.60]
        lengths = [0.98] * len(positions)
        if row % 2:
            lengths[0] = lengths[-1] = 0.48
        for col, (y, length) in enumerate(zip(positions, lengths)):
            color = "stone_mid" if (row + col + side_index) % 2 else "stone"
            main_parts.append(make_box(
                f"V2_SideStone_{side_index}_{row}_{col}", (x, y, z), (0.16, length, 0.46),
                color, "stone_light", "stone_dark", 0.025,
            ))

main_parts.extend(make_clean_arch("V2_WoodStorage", 0.0, 0.08, 0.66, 0.64, 0.22,
                                  -1.585, 0.18, segments=9))

storage_logs = [
    (-0.39, 0.27, 0.17), (0.0, 0.26, 0.18), (0.39, 0.27, 0.17),
    (-0.20, 0.54, 0.17), (0.20, 0.54, 0.17), (0.0, 0.79, 0.15),
]
for index, (x, z, radius) in enumerate(storage_logs):
    main_parts.append(make_cylinder_between(
        f"V2_StoredLog_{index}", (x, -1.72, z), (x, -0.98, z), radius, 8,
        "wood_dark", cap="wood_light", light="wood", dark="wood_dark", bevel_width=0.008,
    ))

slab_depth = 4.82
slab_y = -1.66 + slab_depth * 0.5
main_parts.append(make_box("V2_HearthSlab", (0.0, slab_y, 1.78), (5.05, slab_depth, 0.26),
                           "stone", "stone_light", "stone_dark", 0.055))
main_parts.append(make_box("V2_LowerAccent", (0.0, 0.73, 1.98), (4.56, 4.18, 0.16),
                           "brick", "brick_light", "brick_dark", 0.03))

main_parts.append(make_offset_frustum(
    "V2_StuccoBody", 2.06, 4.49, (4.34, 4.10), (3.22, 3.10),
    0.67, 0.50, "cream", "cream_light", "cream_dark", 0.055,
))
main_parts.append(make_box("V2_UpperAccent", (0.0, 0.50, 4.54), (3.56, 3.40, 0.18),
                           "brick", "brick_light", "brick_dark", 0.03))
main_parts.append(make_offset_frustum(
    "V2_ChimneyShoulder", 4.63, 4.96, (2.60, 2.48), (1.76, 1.70),
    0.47, 0.42, "cream", "cream_light", "cream_dark", 0.03,
))
main_parts.append(make_box("V2_ChimneyNeck", (0.0, 0.42, 5.40), (1.72, 1.68, 0.88),
                           "cream", "cream_light", "cream_dark", 0.04))
main_parts.append(make_box("V2_ChimneyAccent", (0.0, 0.42, 5.82), (1.94, 1.88, 0.16),
                           "brick", "brick_light", "brick_dark", 0.025))
main_parts.append(make_box("V2_ChimneyCap", (0.0, 0.42, 6.01), (2.18, 2.10, 0.26),
                           "cream_mid", "cream_light", "cream_dark", 0.055))

# The firebox keeps the successful silhouette but uses one continuous surround.
main_parts.extend(make_clean_arch("V2_Firebox", 0.0, 2.06, 2.82, 0.78, 0.25,
                                  -1.45, 0.22, segments=11))
main_parts.append(make_box("V2_FireboxFloor", (0.0, -1.45, 2.10), (1.50, 0.82, 0.09),
                           "stone_dark", "stone", "black", 0.018))

for index, (start, end, radius) in enumerate([
    ((-0.47, -1.66, 2.25), (0.38, -1.61, 2.30), 0.10),
    ((-0.34, -1.65, 2.31), (0.48, -1.68, 2.24), 0.095),
]):
    fire_parts.append(make_cylinder_between(
        f"V2_FireLog_{index}", start, end, radius, 8,
        "wood_dark", cap="wood_light", light="wood", dark="wood_dark", bevel_width=0.007,
    ))

outer_flame = [(-0.34, 2.22), (-0.25, 2.59), (-0.09, 2.44), (0.0, 3.02),
               (0.14, 2.60), (0.28, 2.82), (0.34, 2.27), (0.0, 2.18)]
inner_flame = [(-0.17, 2.24), (-0.10, 2.53), (0.0, 2.38), (0.09, 2.72),
               (0.19, 2.29), (0.0, 2.20)]
fire_parts.append(make_xz_prism("V2_FlameOuter", outer_flame, -1.665, 0.03,
                                "orange", "yellow", "brick"))
fire_parts.append(make_xz_prism("V2_FlameInner", inner_flame, -1.69, 0.022,
                                "yellow", "cream_light", "orange"))

main_parts.append(make_box("V2_Plaque", (0.0, -1.095, 3.94), (0.56, 0.07, 0.22),
                           "stone_mid", "stone_light", "stone_dark", 0.03))

# Smaller, better organised props keep the model readable.
pot_profile = [
    (0.19, 0.00), (0.29, 0.06), (0.35, 0.27), (0.32, 0.43),
    (0.25, 0.53), (0.31, 0.59), (0.31, 0.64), (0.22, 0.67),
]
prop_parts.append(make_lathe("V2_ClayPot", (-1.43, -1.48, 1.92), pot_profile, 10,
                             "clay", "clay_light", "clay_dark"))
prop_parts.append(make_cylinder_between("V2_PotOpening", (-1.43, -1.48, 2.58),
                                        (-1.43, -1.48, 2.60), 0.215, 10,
                                        "black", cap="black", light="black", dark="black"))

crate_x, crate_y, crate_z = 1.48, -1.39, 1.91
prop_parts.append(make_box("V2_CrateBottom", (crate_x, crate_y, crate_z + 0.05),
                           (1.00, 0.68, 0.10), "wood", "wood_light", "wood_dark", 0.02))
for side, x in enumerate((crate_x - 0.49, crate_x + 0.49)):
    prop_parts.append(make_box(f"V2_CrateSide_{side}", (x, crate_y, crate_z + 0.30),
                               (0.09, 0.64, 0.50), "wood", "wood_light", "wood_dark", 0.02))
for index, z in enumerate((crate_z + 0.18, crate_z + 0.39)):
    prop_parts.append(make_box(f"V2_CrateFront_{index}", (crate_x, crate_y - 0.35, z),
                               (0.96, 0.08, 0.16), "wood", "wood_light", "wood_dark", 0.02))
prop_parts.append(make_icosphere("V2_Bread", (crate_x, crate_y, crate_z + 0.62),
                                 (0.42, 0.28, 0.20), "bread", "cream_light", "wood", 2))

shovel_start = (-2.08, -1.68, 0.55)
shovel_end = (-1.58, -1.61, 2.80)
prop_parts.append(make_cylinder_between("V2_ShovelHandle", shovel_start, shovel_end, 0.05, 8,
                                        "wood", cap="wood_light", light="wood_light", dark="wood_dark", bevel_width=0.007))
blade_points = [(-2.34, 0.06), (-1.83, 0.12), (-1.89, 0.73), (-2.17, 0.70)]
prop_parts.append(make_xz_prism("V2_ShovelBlade", blade_points, -1.72, 0.10,
                                "wood", "wood_light", "wood_dark", 0.02))

poker_start = (-1.66, -1.77, 0.20)
poker_end = (-1.40, -1.72, 2.19)
prop_parts.append(make_cylinder_between("V2_Poker", poker_start, poker_end, 0.022, 8,
                                        "metal", cap="stone_light", light="stone", dark="black"))
prop_parts.append(make_cylinder_between("V2_PokerHook", poker_end, (-1.52, -1.72, 2.33), 0.022, 8,
                                        "metal", cap="stone_light", light="stone", dark="black"))

main_obj = join_objects_clean(main_parts, "OutdoorOvenV2_Main")
fire_obj = join_objects_clean(fire_parts, "OutdoorOvenV2_Fire")
props_obj = join_objects_clean(prop_parts, "OutdoorOvenV2_Props")

root = bpy.data.objects.new("OutdoorOvenV2_ROOT", None)
generated.objects.link(root)
root.empty_display_type = "PLAIN_AXES"
root.empty_display_size = 0.65
root["asset_type"] = "low_poly_outdoor_oven"
root["design_version"] = 2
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


scene = bpy.context.scene
hidden_states = {}
for obj in scene.objects:
    if obj.name not in generated.objects and not obj.name.startswith("__V2Preview"):
        hidden_states[obj.name] = obj.hide_render
        obj.hide_render = True

preview_objects = []
camera_data = bpy.data.cameras.new("__V2PreviewCameraData")
camera = bpy.data.objects.new("__V2PreviewCamera", camera_data)
scene.collection.objects.link(camera)
preview_objects.append(camera)
scene.camera = camera

for name, location, energy, size in [
    ("Key", (-5.5, -6.5, 9.0), 1100.0, 5.0),
    ("Fill", (5.5, -3.5, 6.0), 700.0, 4.0),
    ("Rim", (1.0, 6.0, 8.0), 950.0, 4.0),
]:
    light_data = bpy.data.lights.new("__V2Preview" + name + "Data", type="AREA")
    light_data.energy = energy
    light_data.shape = "DISK"
    light_data.size = size
    light = bpy.data.objects.new("__V2Preview" + name, light_data)
    scene.collection.objects.link(light)
    preview_objects.append(light)
    light.location = location
    look_at(light, (0.0, 0.65, 2.5))

ground_mat = bpy.data.materials.new("__V2PreviewGroundMat")
ground_mat.use_nodes = True
ground_bsdf = ground_mat.node_tree.nodes.get("Principled BSDF")
if ground_bsdf:
    ground_bsdf.inputs["Base Color"].default_value = (0.12, 0.14, 0.11, 1.0)
    ground_bsdf.inputs["Roughness"].default_value = 0.95
bpy.ops.mesh.primitive_plane_add(size=30.0, location=(0.0, 0.7, -0.035))
ground = bpy.context.object
ground.name = "__V2PreviewGround"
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
camera.location = (8.8, -11.5, 7.2)
look_at(camera, (0.0, 0.65, 2.75))
preview_path = os.path.join(render_dir, "outdoorOven_v2_preview.png")
scene.render.filepath = preview_path
bpy.ops.render.render(write_still=True)

camera.data.type = "ORTHO"
camera.data.ortho_scale = 6.7
camera.location = (0.0, 0.75, 12.5)
look_at(camera, (0.0, 0.75, 0.0))
top_path = os.path.join(render_dir, "outdoorOven_v2_top.png")
scene.render.filepath = top_path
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
    "status": "generated_v2",
    "file": bpy.data.filepath,
    "preview": preview_path,
    "top_preview": top_path,
    "triangles": total_tris,
    "triangle_report": triangle_report,
    "footprint_target": [5.05, 4.82],
    "material": palette.name,
})
