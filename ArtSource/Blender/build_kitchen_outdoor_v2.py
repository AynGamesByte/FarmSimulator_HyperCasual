import math
import os

import bpy
from mathutils import Vector


SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
PALETTE_PATH = os.path.join(
    REPO_ROOT, "Assets", "FarmingIsland", "Textures", "Palette.png"
)
FBX_PATH = os.path.join(
    REPO_ROOT,
    "Assets",
    "FarmingIsland",
    "Models",
    "MyBuildings",
    "Kitchen_Outdoor_v2.fbx",
)
BLEND_PATH = os.path.join(SCRIPT_DIR, "Kitchen_Outdoor_v2.blend")
PREVIEW_PATH = os.path.join(SCRIPT_DIR, "Kitchen_Outdoor_v2_preview.png")

PALETTE_WIDTH = 64
PALETTE_HEIGHT = 16

# Coordinates point at stable pixels inside the existing Palette.png color bands.
STONE_LIGHT = (43, 1)
STONE_MID = (43, 3)
STONE_SHADOW = (43, 5)
STONE_BLUE = (19, 3)
STONE_BLUE_DARK = (19, 6)
BRICK = (21, 3)
BRICK_DARK = (21, 6)
BRICK_HIGHLIGHT = (21, 1)
WOOD = (23, 4)
WOOD_DARK = (23, 7)
GOLD = (11, 3)
GOLD_BRIGHT = (11, 1)
GREEN = (49, 4)
DARK = (39, 8)
CAP_BLUE = (15, 7)

created_meshes = []


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)

    for datablocks in (
        bpy.data.meshes,
        bpy.data.curves,
        bpy.data.materials,
        bpy.data.cameras,
        bpy.data.lights,
    ):
        for datablock in list(datablocks):
            if datablock.users == 0:
                datablocks.remove(datablock)


def create_palette_material():
    material = bpy.data.materials.new("Palette")
    material.use_nodes = True

    nodes = material.node_tree.nodes
    links = material.node_tree.links
    for node in list(nodes):
        nodes.remove(node)

    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = bpy.data.images.load(PALETTE_PATH)
    texture.interpolation = "Closest"

    shader.inputs["Roughness"].default_value = 0.88
    shader.inputs["Metallic"].default_value = 0.0

    links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])
    return material


def palette_uv(pixel):
    x, y_from_top = pixel
    return (
        (x + 0.5) / PALETTE_WIDTH,
        1.0 - ((y_from_top + 0.5) / PALETTE_HEIGHT),
    )


def apply_palette_uv(obj, pixel):
    mesh = obj.data
    uv_layer = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    uv = palette_uv(pixel)

    for loop in uv_layer.data:
        loop.uv = uv


def finalize_mesh(obj, pixel, bevel=0.0):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)

    if bevel > 0.0:
        modifier = obj.modifiers.new("Soft low-poly bevel", "BEVEL")
        modifier.width = bevel
        modifier.segments = 1
        bpy.ops.object.modifier_apply(modifier=modifier.name)

    for polygon in obj.data.polygons:
        polygon.use_smooth = False

    if len(obj.data.materials) == 0:
        obj.data.materials.append(palette_material)

    apply_palette_uv(obj, pixel)
    created_meshes.append(obj)
    obj.select_set(False)
    return obj


def add_box(name, location, dimensions, pixel, bevel=0.0, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cube_add(location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finalize_mesh(obj, pixel, bevel)


def add_cylinder(
    name,
    location,
    radius,
    depth,
    pixel,
    vertices=8,
    rotation=(0.0, 0.0, 0.0),
    bevel=0.0,
):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=vertices,
        radius=radius,
        depth=depth,
        end_fill_type="NGON",
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.object
    obj.name = name
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finalize_mesh(obj, pixel, bevel)


def add_frustum(name, location, bottom_size, top_size, height, pixel, bevel=0.0):
    bottom_x, bottom_y = bottom_size
    top_x, top_y = top_size
    z_bottom = location[2] - height * 0.5
    z_top = location[2] + height * 0.5

    vertices = [
        (-bottom_x * 0.5, -bottom_y * 0.5, z_bottom),
        (bottom_x * 0.5, -bottom_y * 0.5, z_bottom),
        (bottom_x * 0.5, bottom_y * 0.5, z_bottom),
        (-bottom_x * 0.5, bottom_y * 0.5, z_bottom),
        (-top_x * 0.5, -top_y * 0.5, z_top),
        (top_x * 0.5, -top_y * 0.5, z_top),
        (top_x * 0.5, top_y * 0.5, z_top),
        (-top_x * 0.5, top_y * 0.5, z_top),
    ]
    vertices = [(x + location[0], y + location[1], z) for x, y, z in vertices]
    faces = [
        (0, 3, 2, 1),
        (4, 5, 6, 7),
        (0, 1, 5, 4),
        (1, 2, 6, 5),
        (2, 3, 7, 6),
        (3, 0, 4, 7),
    ]

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return finalize_mesh(obj, pixel, bevel)


def add_profile_prism(name, profile_xz, y_center, depth, pixel, bevel=0.0):
    count = len(profile_xz)
    front_y = y_center - depth * 0.5
    back_y = y_center + depth * 0.5

    vertices = [(x, front_y, z) for x, z in profile_xz]
    vertices.extend((x, back_y, z) for x, z in profile_xz)

    faces = [tuple(range(count - 1, -1, -1)), tuple(range(count, count * 2))]
    for index in range(count):
        next_index = (index + 1) % count
        faces.append((index, next_index, count + next_index, count + index))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return finalize_mesh(obj, pixel, bevel)


def arch_profile(center_x, bottom_z, center_z, radius, segments=12):
    points = [(center_x - radius, bottom_z)]
    for step in range(segments + 1):
        angle = math.pi - math.pi * step / segments
        points.append(
            (
                center_x + math.cos(angle) * radius,
                center_z + math.sin(angle) * radius,
            )
        )
    points.append((center_x + radius, bottom_z))
    return points


def add_arch_opening(
    prefix,
    center_x,
    bottom_z,
    center_z,
    radius,
    facade_y,
    dark_pixel=DARK,
    brick_pixel=BRICK,
    outer_radius_delta=0.18,
    segments=9,
):
    add_profile_prism(
        f"{prefix}_DarkRecess",
        arch_profile(center_x, bottom_z, center_z, radius, 14),
        facade_y + 0.055,
        0.04,
        dark_pixel,
    )

    brick_height = max((center_z - bottom_z) / 3.0, 0.18)
    for side in (-1.0, 1.0):
        x = center_x + side * (radius + outer_radius_delta * 0.5)
        for index in range(3):
            z = bottom_z + brick_height * (index + 0.5)
            add_box(
                f"{prefix}_SideBrick_{'L' if side < 0 else 'R'}_{index + 1}",
                (x, facade_y - 0.035, z),
                (outer_radius_delta, 0.18, brick_height - 0.035),
                brick_pixel if index % 2 == 0 else BRICK_DARK,
                0.025,
            )

    inner_radius = radius
    outer_radius = radius + outer_radius_delta
    gap = math.radians(1.4)

    for index in range(segments):
        angle_a = math.pi - math.pi * index / segments - gap
        angle_b = math.pi - math.pi * (index + 1) / segments + gap
        profile = [
            (
                center_x + math.cos(angle_a) * inner_radius,
                center_z + math.sin(angle_a) * inner_radius,
            ),
            (
                center_x + math.cos(angle_b) * inner_radius,
                center_z + math.sin(angle_b) * inner_radius,
            ),
            (
                center_x + math.cos(angle_b) * outer_radius,
                center_z + math.sin(angle_b) * outer_radius,
            ),
            (
                center_x + math.cos(angle_a) * outer_radius,
                center_z + math.sin(angle_a) * outer_radius,
            ),
        ]
        pixel = brick_pixel if index % 2 == 0 else BRICK_DARK
        add_profile_prism(
            f"{prefix}_ArchBrick_{index + 1:02d}",
            profile,
            facade_y - 0.035,
            0.18,
            pixel,
            0.018,
        )


def add_log(name, location, length, radius=0.12):
    add_cylinder(
        name,
        location,
        radius,
        length,
        WOOD_DARK,
        vertices=8,
        rotation=(0.0, math.pi * 0.5, 0.0),
        bevel=0.02,
    )
    end_x = length * 0.5 + location[0]
    add_cylinder(
        f"{name}_End",
        (end_x + 0.006, location[1], location[2]),
        radius * 0.72,
        0.025,
        WOOD,
        vertices=8,
        rotation=(0.0, math.pi * 0.5, 0.0),
    )


def add_fire():
    outer_flame = [
        (-0.40, 2.43),
        (-0.28, 2.78),
        (-0.12, 2.62),
        (0.02, 3.15),
        (0.18, 2.80),
        (0.34, 2.97),
        (0.42, 2.43),
    ]
    inner_flame = [
        (-0.20, 2.42),
        (-0.08, 2.70),
        (0.04, 2.58),
        (0.14, 2.88),
        (0.24, 2.42),
    ]
    add_profile_prism("Fire_Outer", outer_flame, -1.585, 0.045, BRICK_HIGHLIGHT)
    add_profile_prism("Fire_Inner", inner_flame, -1.615, 0.048, GOLD_BRIGHT)


def build_kitchen():
    # Foundation and lower masonry.
    add_box("Foundation", (0.0, 0.0, 0.16), (5.05, 3.75, 0.32), STONE_BLUE_DARK, 0.12)
    add_box("FoundationTop", (0.0, 0.0, 0.40), (4.76, 3.52, 0.18), STONE_BLUE, 0.07)
    add_box("LowerBody", (0.0, 0.06, 1.26), (4.34, 3.18, 1.62), STONE_BLUE, 0.08)
    add_box("LowerBottomBand", (0.0, -0.01, 0.61), (4.52, 3.34, 0.18), STONE_BLUE_DARK, 0.045)
    add_box("LowerTopBand", (0.0, -0.01, 2.00), (4.56, 3.38, 0.22), STONE_BLUE_DARK, 0.055)

    # Subtle masonry seams and corner anchors keep the large base readable.
    add_box("BaseFrontSeam", (0.0, -1.555, 1.25), (4.06, 0.035, 0.055), STONE_BLUE_DARK, 0.012)
    for side in (-1.0, 1.0):
        add_box(
            f"FrontCorner_{'L' if side < 0 else 'R'}",
            (side * 1.91, -1.57, 1.24),
            (0.28, 0.14, 1.22),
            STONE_BLUE_DARK,
            0.035,
        )

    # Wood storage niche.
    add_arch_opening(
        "WoodStorage",
        center_x=-0.38,
        bottom_z=0.58,
        center_z=1.24,
        radius=0.72,
        facade_y=-1.635,
        outer_radius_delta=0.17,
        segments=9,
    )
    add_log("StoredLog_A", (-0.45, -1.705, 0.79), 0.92, 0.115)
    add_log("StoredLog_B", (-0.28, -1.72, 1.00), 1.02, 0.12)
    add_log("StoredLog_C", (-0.55, -1.735, 1.17), 0.76, 0.105)

    # Hearth slab and tapered oven chamber.
    add_box("HearthSlab", (0.0, -0.10, 2.17), (4.72, 3.48, 0.28), STONE_LIGHT, 0.065)
    add_box("HearthFrontLip", (0.0, -1.88, 2.17), (2.55, 0.38, 0.24), STONE_MID, 0.055)
    add_frustum(
        "OvenChamber",
        (0.0, 0.03, 3.03),
        (4.18, 3.10),
        (3.72, 2.76),
        1.62,
        STONE_LIGHT,
        0.07,
    )
    add_box("OvenBottomBrickBand", (0.0, -0.02, 2.35), (4.22, 3.13, 0.16), BRICK_DARK, 0.035)
    add_box("OvenTopBrickBand", (0.0, 0.01, 3.78), (3.88, 2.91, 0.18), BRICK, 0.04)

    # Main firebox opening, logs and stylized flame.
    add_arch_opening(
        "Firebox",
        center_x=0.0,
        bottom_z=2.29,
        center_z=2.88,
        radius=0.82,
        facade_y=-1.515,
        outer_radius_delta=0.20,
        segments=11,
    )
    add_log("FireLog_A", (-0.10, -1.57, 2.48), 1.12, 0.105)
    add_log("FireLog_B", (0.02, -1.59, 2.56), 0.92, 0.10)
    add_fire()

    # Hood, chimney and oversized cap make the silhouette recognizable at gameplay distance.
    add_frustum(
        "Hood",
        (0.0, 0.06, 4.42),
        (3.82, 2.84),
        (2.05, 1.66),
        1.32,
        STONE_LIGHT,
        0.07,
    )
    add_box("HoodLowerTrim", (0.0, 0.0, 3.82), (3.94, 2.95, 0.18), BRICK, 0.035)
    add_box("HoodUpperTrim", (0.0, 0.05, 5.06), (2.18, 1.78, 0.18), BRICK_DARK, 0.035)
    add_box("Chimney", (0.0, 0.08, 5.65), (1.42, 1.34, 1.08), STONE_MID, 0.055)
    add_box("ChimneyBrickBand", (0.0, 0.08, 5.34), (1.54, 1.45, 0.22), BRICK, 0.035)
    add_box("ChimneyCapLower", (0.0, 0.08, 6.23), (1.74, 1.62, 0.22), CAP_BLUE, 0.065)
    add_box("ChimneyCapUpper", (0.0, 0.08, 6.43), (2.02, 1.86, 0.22), CAP_BLUE, 0.07)

    # Compact side prep shelf with supports, jars and a herb bundle.
    add_box("SideShelf", (2.31, 0.17, 1.92), (0.72, 2.42, 0.18), WOOD, 0.045)
    for y in (-0.72, 0.70):
        add_box(
            f"ShelfBrace_{'Front' if y < 0 else 'Back'}",
            (2.17, y, 1.56),
            (0.16, 0.19, 0.78),
            WOOD_DARK,
            0.025,
            rotation=(0.0, math.radians(-24.0), 0.0),
        )

    jar_specs = [
        (-0.62, 0.13, BRICK),
        (-0.18, 0.16, GOLD),
        (0.28, 0.12, GREEN),
        (0.68, 0.15, BRICK_DARK),
    ]
    for index, (y, radius, pixel) in enumerate(jar_specs, 1):
        add_cylinder(
            f"SpiceJar_{index}",
            (2.35, y, 2.12 + radius),
            radius,
            radius * 2.0,
            pixel,
            vertices=8,
            bevel=0.018,
        )
        add_cylinder(
            f"SpiceJarLid_{index}",
            (2.35, y, 2.26 + radius),
            radius * 0.82,
            0.055,
            CAP_BLUE,
            vertices=8,
        )


def join_model():
    bpy.ops.object.select_all(action="DESELECT")
    for obj in created_meshes:
        obj.select_set(True)

    bpy.context.view_layer.objects.active = created_meshes[0]
    bpy.ops.object.join()
    model = bpy.context.object
    model.name = "Kitchen_Outdoor_v2"
    model.data.name = "Kitchen_Outdoor_v2_Mesh"

    bpy.ops.object.origin_set(type="ORIGIN_CURSOR", center="MEDIAN")
    model.location = (0.0, 0.0, 0.0)

    # Remove accidental duplicate material slots after joining.
    while len(model.data.materials) > 1:
        model.data.materials.pop(index=len(model.data.materials) - 1)
    for polygon in model.data.polygons:
        polygon.material_index = 0

    return model


def setup_preview(model):
    bpy.ops.mesh.primitive_plane_add(size=30.0, location=(0.0, 0.0, -0.02))
    ground = bpy.context.object
    ground.name = "PreviewGround"

    ground_material = bpy.data.materials.new("PreviewGround")
    ground_material.diffuse_color = (0.19, 0.42, 0.23, 1.0)
    ground.data.materials.append(ground_material)

    bpy.ops.object.light_add(type="AREA", location=(-4.0, -6.0, 10.0))
    key_light = bpy.context.object
    key_light.data.energy = 1250.0
    key_light.data.shape = "DISK"
    key_light.data.size = 7.0

    bpy.ops.object.light_add(type="AREA", location=(6.0, -1.0, 5.5))
    fill_light = bpy.context.object
    fill_light.data.energy = 650.0
    fill_light.data.size = 5.0

    bpy.ops.object.light_add(type="AREA", location=(-3.0, 5.0, 7.0))
    rim_light = bpy.context.object
    rim_light.data.energy = 850.0
    rim_light.data.size = 4.0

    bpy.ops.object.camera_add(location=(9.2, -11.2, 8.1))
    camera = bpy.context.object
    camera.name = "PreviewCamera"
    target = Vector((0.0, 0.0, 3.0))
    camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 8.2
    bpy.context.scene.camera = camera

    world = bpy.context.scene.world
    world.color = (0.10, 0.18, 0.27)
    world.use_nodes = True
    background = world.node_tree.nodes.get("Background")
    background.inputs["Color"].default_value = (0.12, 0.28, 0.43, 1.0)
    background.inputs["Strength"].default_value = 0.65

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 760
    scene.render.resolution_y = 760
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = PREVIEW_PATH
    scene.render.film_transparent = False
    scene.view_settings.look = "AgX - Medium High Contrast"
    bpy.ops.render.render(write_still=True)

    # Preview-only objects are not part of the exported FBX.
    model.select_set(True)
    ground.select_set(False)
    key_light.select_set(False)
    fill_light.select_set(False)
    rim_light.select_set(False)
    camera.select_set(False)


def save_and_export(model):
    os.makedirs(os.path.dirname(FBX_PATH), exist_ok=True)
    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)

    bpy.ops.object.select_all(action="DESELECT")
    model.select_set(True)
    bpy.context.view_layer.objects.active = model
    bpy.ops.export_scene.fbx(
        filepath=FBX_PATH,
        use_selection=True,
        object_types={"MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="AUTO",
        embed_textures=False,
    )


clear_scene()
palette_material = create_palette_material()
build_kitchen()
kitchen_model = join_model()
setup_preview(kitchen_model)
save_and_export(kitchen_model)

dimensions = tuple(round(value, 3) for value in kitchen_model.dimensions)
print(f"KITCHEN_BUILD_COMPLETE dimensions={dimensions}")
print(f"FBX={FBX_PATH}")
print(f"BLEND={BLEND_PATH}")
print(f"PREVIEW={PREVIEW_PATH}")
