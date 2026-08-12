import bpy
import bmesh
import hashlib
import json
import math
import os
import shutil
from datetime import datetime
from mathutils import Vector


BLEND_PATH = r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource\Models\NewBuildings.blend"
BACKUP_DIR = r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource\Models\Backups"
RENDER_DIR = r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource\Renders\Cleanup"
REPORT_PATH = r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource\Renders\Cleanup\cleanup_report.json"

# Component indices are deterministic for the current meshes: connected components
# are collected starting from the lowest unvisited vertex index.
TARGETS = {
    "sawmill": {
        "circles": [
            (2, "X", 0.035),   # saw blade
            (9, "Y", 0.035),   # front log
            (10, "Y", 0.035),  # front log
            (13, "X", 0.030),  # blade hardware
            (14, "X", 0.030),
        ],
        "equalize": [],
        "boxes": [],
    },
    "stoneCutter": {
        "circles": [
            (17, "Y", 0.035),  # small hub
            (32, "Y", 0.040),  # blade hub
            (37, "Y", 0.050),  # main cutting wheel
            (40, "Y", 0.040),  # blade hub
            (41, "Y", 0.035),  # axle cap
        ],
        "equalize": [
            (34, "Z"),         # wooden pillar square section
            (35, "Z"),
        ],
        "boxes": [
            (4, ("X", "Z"), 0.018),
            (5, ("X", "Z"), 0.018),
            (34, ("X", "Y", "Z"), 0.018),
            (35, ("X", "Y", "Z"), 0.018),
        ],
    },
    "workbench": {
        "circles": [
            (0, "Y", 0.035),   # grinder guard/hub
            (27, "Y", 0.045),  # grinding wheel
            (30, "Y", 0.040),  # grinder guard/hub
            (37, "Y", 0.035),  # top fastener
            (38, "Y", 0.035),
        ],
        "equalize": [],
        "boxes": [
            (8, ("X", "Y", "Z"), 0.014),
            (9, ("X", "Y", "Z"), 0.014),
            (22, ("X", "Y", "Z"), 0.012),  # tabletop
            (40, ("X", "Y", "Z"), 0.014),
            (41, ("X", "Y", "Z"), 0.012),
            (42, ("X", "Y", "Z"), 0.012),
            (44, ("X", "Y", "Z"), 0.014),
            (46, ("X", "Y", "Z"), 0.012),  # rear board
            (50, ("X", "Y", "Z"), 0.012),  # lower shelf
        ],
    },
    "windmill": {
        "circles": [
            (1, "Z", 0.035),   # barrel
            (3, "Z", 0.035),   # barrel hoop
            (4, "Z", 0.035),
        ],
        "equalize": [
            (0, "Z"),           # tower/roof footprint
            (6, "Z"),           # octagonal foundation
            (7, "Y"),           # blade span in XZ
        ],
        "boxes": [],
    },
    "jamStation": {
        "circles": [
            (2, "Z", 0.045),
            (3, "Z", 0.035),
            (4, "Z", 0.045),   # funnel
            (5, "Z", 0.035),   # main tank
            (6, "Z", 0.035),
            (9, "Z", 0.035),
            (10, "Z", 0.035),
            (11, "Z", 0.035),
            (12, "Z", 0.035),
            (13, "Z", 0.035),
            (14, "X", 0.040),  # crank round parts
            (15, "X", 0.040),
        ],
        "equalize": [],
        "boxes": [],
    },
    "pickleStation": {
        "circles": [
            (0, "Z", 0.040),   # lid
            (1, "Z", 0.040),   # upper vessel
            (3, "Z", 0.040),   # lower body
            (5, "Z", 0.035),   # jar
        ],
        "equalize": [],
        "boxes": [],
    },
}

EXCLUDED_OBJECTS = ("house", "Kitchen")
AXIS = {"X": 0, "Y": 1, "Z": 2}


def mesh_components(mesh):
    adjacency = [set() for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        adjacency[a].add(b)
        adjacency[b].add(a)

    unseen = set(range(len(mesh.vertices)))
    result = []
    while unseen:
        seed = min(unseen)
        stack = [seed]
        unseen.remove(seed)
        component = []
        while stack:
            current = stack.pop()
            component.append(current)
            for neighbor in adjacency[current]:
                if neighbor in unseen:
                    unseen.remove(neighbor)
                    stack.append(neighbor)
        result.append(sorted(component))
    return result


def cluster_values(items, tolerance):
    """Cluster (value, vertex_index) pairs without single-link chaining."""
    if not items:
        return []
    ordered = sorted(items, key=lambda item: item[0])
    groups = []
    current = [ordered[0]]
    running_sum = ordered[0][0]
    for item in ordered[1:]:
        mean = running_sum / len(current)
        if abs(item[0] - mean) <= tolerance:
            current.append(item)
            running_sum += item[0]
        else:
            groups.append(current)
            current = [item]
            running_sum = item[0]
    groups.append(current)
    return groups


def component_bounds(mesh, vertex_ids):
    mins = [float("inf")] * 3
    maxs = [float("-inf")] * 3
    for index in vertex_ids:
        co = mesh.vertices[index].co
        for axis in range(3):
            mins[axis] = min(mins[axis], co[axis])
            maxs[axis] = max(maxs[axis], co[axis])
    return mins, maxs


def equalize_cross_section(mesh, vertex_ids, longitudinal_axis):
    axis = AXIS[longitudinal_axis]
    radial_axes = [i for i in range(3) if i != axis]
    mins, maxs = component_bounds(mesh, vertex_ids)
    center = [(mins[i] + maxs[i]) * 0.5 for i in range(3)]
    diameters = [maxs[i] - mins[i] for i in radial_axes]
    if min(diameters) <= 1e-8:
        return 0.0
    target = sum(diameters) * 0.5
    scales = [target / diameters[0], target / diameters[1]]
    maximum_move = 0.0
    for index in vertex_ids:
        vertex = mesh.vertices[index]
        old = vertex.co.copy()
        for radial_axis, scale in zip(radial_axes, scales):
            vertex.co[radial_axis] = center[radial_axis] + (
                vertex.co[radial_axis] - center[radial_axis]
            ) * scale
        maximum_move = max(maximum_move, (vertex.co - old).length)
    return maximum_move


def circularize_component(mesh, vertex_ids, longitudinal_axis, radial_tolerance_ratio):
    axis = AXIS[longitudinal_axis]
    radial_axes = [i for i in range(3) if i != axis]
    max_move = equalize_cross_section(mesh, vertex_ids, longitudinal_axis)

    mins, maxs = component_bounds(mesh, vertex_ids)
    center = [(mins[i] + maxs[i]) * 0.5 for i in range(3)]
    radius = 0.25 * sum(maxs[i] - mins[i] for i in radial_axes)
    depth = maxs[axis] - mins[axis]

    # Flatten noisy front/back/slice planes first.
    axial_tolerance = max(depth * 0.025, radius * 0.003, 1e-6)
    axial_groups = cluster_values(
        [(mesh.vertices[i].co[axis], i) for i in vertex_ids],
        axial_tolerance,
    )
    for group in axial_groups:
        if len(group) < 2:
            continue
        target_axis = sum(item[0] for item in group) / len(group)
        for _, index in group:
            old = mesh.vertices[index].co.copy()
            mesh.vertices[index].co[axis] = target_axis
            max_move = max(max_move, (mesh.vertices[index].co - old).length)

    # Within each thickness slice, make concentric rings genuinely circular.
    # Small groups are left alone so spokes, handles and non-ring details survive.
    radial_tolerance = max(radius * radial_tolerance_ratio, 1e-6)
    for axial_group in axial_groups:
        radial_items = []
        for _, index in axial_group:
            co = mesh.vertices[index].co
            du = co[radial_axes[0]] - center[radial_axes[0]]
            dv = co[radial_axes[1]] - center[radial_axes[1]]
            radial_items.append((math.hypot(du, dv), index))
        for radial_group in cluster_values(radial_items, radial_tolerance):
            if len(radial_group) < 4:
                continue
            target_radius = sum(item[0] for item in radial_group) / len(radial_group)
            for old_radius, index in radial_group:
                if old_radius <= 1e-8:
                    continue
                vertex = mesh.vertices[index]
                old = vertex.co.copy()
                scale = target_radius / old_radius
                for radial_axis in radial_axes:
                    vertex.co[radial_axis] = center[radial_axis] + (
                        vertex.co[radial_axis] - center[radial_axis]
                    ) * scale
                max_move = max(max_move, (vertex.co - old).length)

    return max_move


def snap_component_layers(mesh, vertex_ids, axes, tolerance_ratio):
    mins, maxs = component_bounds(mesh, vertex_ids)
    largest_extent = max(maxs[i] - mins[i] for i in range(3))
    max_move = 0.0
    for axis_name in axes:
        axis = AXIS[axis_name]
        extent = maxs[axis] - mins[axis]
        tolerance = max(min(extent * tolerance_ratio, largest_extent * 0.004), 1e-6)
        groups = cluster_values(
            [(mesh.vertices[i].co[axis], i) for i in vertex_ids],
            tolerance,
        )
        for group in groups:
            if len(group) < 2:
                continue
            target = sum(item[0] for item in group) / len(group)
            for _, index in group:
                old = mesh.vertices[index].co.copy()
                mesh.vertices[index].co[axis] = target
                max_move = max(max_move, (mesh.vertices[index].co - old).length)
    return max_move


def topology_fingerprint(obj):
    mesh = obj.data
    payload = {
        "vertices": len(mesh.vertices),
        "edges": [tuple(edge.vertices) for edge in mesh.edges],
        "polygons": [tuple(poly.vertices) for poly in mesh.polygons],
        "materials": [slot.material.name if slot.material else None for slot in obj.material_slots],
        "material_indices": [poly.material_index for poly in mesh.polygons],
        "uv_layers": [],
    }
    for layer in mesh.uv_layers:
        payload["uv_layers"].append(
            (layer.name, [(round(loop.uv.x, 7), round(loop.uv.y, 7)) for loop in layer.data])
        )
    encoded = repr(payload).encode("utf-8")
    return hashlib.sha256(encoded).hexdigest()


def full_geometry_fingerprint(obj):
    mesh = obj.data
    payload = [
        obj.name,
        tuple(round(v, 7) for row in obj.matrix_world for v in row),
        [(round(v.co.x, 7), round(v.co.y, 7), round(v.co.z, 7)) for v in mesh.vertices],
        topology_fingerprint(obj),
    ]
    return hashlib.sha256(repr(payload).encode("utf-8")).hexdigest()


def collection_objects(collection_name):
    collection = bpy.data.collections.get(collection_name)
    if not collection:
        return []
    return [obj for obj in collection.all_objects if obj.type == "MESH"]


def backup_file():
    os.makedirs(BACKUP_DIR, exist_ok=True)
    timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
    backup_path = os.path.join(
        BACKUP_DIR,
        f"NewBuildings_before_hardsurface_cleanup_{timestamp}.blend",
    )
    bpy.ops.wm.save_as_mainfile(filepath=backup_path, copy=True)
    return backup_path


def ensure_render_rig():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 700
    scene.render.resolution_y = 700
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    scene.render.image_settings.color_mode = "RGBA"
    scene.world.color = (0.055, 0.055, 0.055)

    camera = bpy.data.objects.get("__CleanupCamera")
    if camera is None:
        camera_data = bpy.data.cameras.new("__CleanupCamera")
        camera = bpy.data.objects.new("__CleanupCamera", camera_data)
        scene.collection.objects.link(camera)
    camera.data.type = "ORTHO"
    scene.camera = camera

    key = bpy.data.objects.get("__CleanupKey")
    if key is None:
        light_data = bpy.data.lights.new("__CleanupKey", type="AREA")
        key = bpy.data.objects.new("__CleanupKey", light_data)
        scene.collection.objects.link(key)
    key.data.energy = 1100
    key.data.shape = "DISK"
    key.data.size = 5.0

    fill = bpy.data.objects.get("__CleanupFill")
    if fill is None:
        light_data = bpy.data.lights.new("__CleanupFill", type="AREA")
        fill = bpy.data.objects.new("__CleanupFill", light_data)
        scene.collection.objects.link(fill)
    fill.data.energy = 650
    fill.data.size = 4.0
    return camera, key, fill


def look_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def set_collection_visibility(target_collection):
    saved = {"collections": {}, "objects": {}, "layer_collections": []}

    def expose_layer_collection(layer_collection):
        saved["layer_collections"].append(
            (layer_collection, layer_collection.exclude, layer_collection.hide_viewport)
        )
        layer_collection.exclude = False
        layer_collection.hide_viewport = False
        for child in layer_collection.children:
            expose_layer_collection(child)

    expose_layer_collection(bpy.context.view_layer.layer_collection)
    for collection in bpy.data.collections:
        saved["collections"][collection.name] = (collection.hide_render, collection.hide_viewport)
        collection.hide_render = False
        collection.hide_viewport = False
    target_objects = set(collection_objects(target_collection))
    for obj in bpy.context.scene.objects:
        saved["objects"][obj.name] = obj.hide_render
        if obj.type == "MESH":
            obj.hide_render = obj not in target_objects
        else:
            obj.hide_render = False
    return saved


def restore_collection_visibility(saved):
    for name, state in saved["collections"].items():
        collection = bpy.data.collections.get(name)
        if collection:
            collection.hide_render, collection.hide_viewport = state
    for name, hide_render in saved["objects"].items():
        obj = bpy.data.objects.get(name)
        if obj:
            obj.hide_render = hide_render
    for layer_collection, exclude, hide_viewport in saved["layer_collections"]:
        layer_collection.exclude = exclude
        layer_collection.hide_viewport = hide_viewport


def render_collection(collection_name, suffix):
    objects = collection_objects(collection_name)
    if not objects:
        return None

    world_corners = []
    for obj in objects:
        for corner in obj.bound_box:
            world_corners.append(obj.matrix_world @ Vector(corner))
    mins = Vector((min(v.x for v in world_corners), min(v.y for v in world_corners), min(v.z for v in world_corners)))
    maxs = Vector((max(v.x for v in world_corners), max(v.y for v in world_corners), max(v.z for v in world_corners)))
    center = (mins + maxs) * 0.5
    size = maxs - mins
    radius = max(size.x, size.y, size.z)

    camera, key, fill = ensure_render_rig()
    camera.location = center + Vector((radius * 1.55, -radius * 1.75, radius * 1.25))
    camera.data.ortho_scale = radius * 1.45
    look_at(camera, center + Vector((0, 0, size.z * 0.03)))
    key.location = center + Vector((-radius * 1.4, -radius * 1.4, radius * 2.0))
    fill.location = center + Vector((radius * 1.8, radius * 0.8, radius * 0.8))
    look_at(key, center)
    look_at(fill, center)

    saved = set_collection_visibility(collection_name)
    os.makedirs(RENDER_DIR, exist_ok=True)
    path = os.path.join(RENDER_DIR, f"{collection_name}_{suffix}.png")
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    restore_collection_visibility(saved)
    return path


def main():
    if os.path.normcase(bpy.data.filepath) != os.path.normcase(BLEND_PATH):
        raise RuntimeError(f"Wrong Blender file open: {bpy.data.filepath}")

    backup_path = backup_file()
    excluded_before = {
        name: full_geometry_fingerprint(bpy.data.objects[name])
        for name in EXCLUDED_OBJECTS
        if name in bpy.data.objects and bpy.data.objects[name].type == "MESH"
    }

    report = {
        "blend": BLEND_PATH,
        "backup": backup_path,
        "objects": {},
        "renders": {},
    }

    for object_name, operations in TARGETS.items():
        obj = bpy.data.objects.get(object_name)
        if obj is None or obj.type != "MESH":
            raise RuntimeError(f"Missing mesh object: {object_name}")
        mesh = obj.data
        components = mesh_components(mesh)
        topology_before = topology_fingerprint(obj)
        positions_before = [v.co.copy() for v in mesh.vertices]

        op_log = []
        for component_index, axis, tolerance in operations["circles"]:
            if component_index >= len(components):
                raise RuntimeError(f"{object_name}: component {component_index} missing")
            movement = circularize_component(
                mesh,
                components[component_index],
                axis,
                tolerance,
            )
            op_log.append({"type": "circle", "component": component_index, "axis": axis, "max_local_move": movement})

        for component_index, axis in operations["equalize"]:
            if component_index >= len(components):
                raise RuntimeError(f"{object_name}: component {component_index} missing")
            movement = equalize_cross_section(mesh, components[component_index], axis)
            op_log.append({"type": "equalize", "component": component_index, "axis": axis, "max_local_move": movement})

        for component_index, axes, tolerance in operations["boxes"]:
            if component_index >= len(components):
                raise RuntimeError(f"{object_name}: component {component_index} missing")
            movement = snap_component_layers(
                mesh,
                components[component_index],
                axes,
                tolerance,
            )
            op_log.append({"type": "planarize", "component": component_index, "axes": axes, "max_local_move": movement})

        mesh.update()
        if topology_fingerprint(obj) != topology_before:
            raise RuntimeError(f"Topology/UV/material changed unexpectedly for {object_name}")

        local_moves = [(mesh.vertices[i].co - positions_before[i]).length for i in range(len(mesh.vertices))]
        world_scale = max(abs(value) for value in obj.scale)
        report["objects"][object_name] = {
            "vertices": len(mesh.vertices),
            "faces": len(mesh.polygons),
            "moved_vertices": sum(1 for value in local_moves if value > 1e-8),
            "max_local_move": max(local_moves, default=0.0),
            "max_world_move": max(local_moves, default=0.0) * world_scale,
            "operations": op_log,
        }

    excluded_after = {
        name: full_geometry_fingerprint(bpy.data.objects[name])
        for name in excluded_before
    }
    if excluded_after != excluded_before:
        raise RuntimeError("Excluded object geometry changed unexpectedly")

    for object_name in TARGETS:
        obj = bpy.data.objects[object_name]
        collection_name = obj.users_collection[0].name
        report["renders"][object_name] = render_collection(collection_name, "cleaned")

    # Remove temporary render rig from the saved production file.
    for object_name in ("__CleanupCamera", "__CleanupKey", "__CleanupFill"):
        obj = bpy.data.objects.get(object_name)
        if obj:
            data = obj.data
            bpy.data.objects.remove(obj, do_unlink=True)
            if data and data.users == 0:
                if isinstance(data, bpy.types.Camera):
                    bpy.data.cameras.remove(data)
                elif isinstance(data, bpy.types.Light):
                    bpy.data.lights.remove(data)

    os.makedirs(os.path.dirname(REPORT_PATH), exist_ok=True)
    with open(REPORT_PATH, "w", encoding="utf-8") as handle:
        json.dump(report, handle, ensure_ascii=False, indent=2)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("CLEANUP_REPORT=" + json.dumps(report, ensure_ascii=False))


main()
