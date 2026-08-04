import bpy
import bmesh
import datetime
import json
import math
import os


MAIN_OBJECT = "OutdoorOvenV3_Main"
ROOT_OBJECT = "OutdoorOvenV3_ROOT"
PALETTE_MATERIAL = "Material.001"


def connected_components(mesh):
    adjacency = [set() for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        adjacency[a].add(b)
        adjacency[b].add(a)

    unseen = set(range(len(mesh.vertices)))
    components = []
    while unseen:
        start = unseen.pop()
        stack = [start]
        vertices = [start]
        while stack:
            current = stack.pop()
            for neighbor in adjacency[current]:
                if neighbor in unseen:
                    unseen.remove(neighbor)
                    stack.append(neighbor)
                    vertices.append(neighbor)

        coordinates = [mesh.vertices[index].co for index in vertices]
        minimum = tuple(min(co[axis] for co in coordinates) for axis in range(3))
        maximum = tuple(max(co[axis] for co in coordinates) for axis in range(3))
        dimensions = tuple(maximum[axis] - minimum[axis] for axis in range(3))
        components.append({
            "vertices": vertices,
            "minimum": minimum,
            "maximum": maximum,
            "dimensions": dimensions,
        })
    return components


def find_masonry_walls(mesh):
    walls = []
    for component in connected_components(mesh):
        minimum = component["minimum"]
        maximum = component["maximum"]
        dimensions = component["dimensions"]
        thin_horizontal_axis = min(dimensions[0], dimensions[1]) < 0.075
        masonry_height = 1.40 < dimensions[2] < 1.55
        low_foundation = minimum[2] > -0.05 and maximum[2] < 1.60
        dense_surface = len(component["vertices"]) > 350
        if thin_horizontal_axis and masonry_height and low_foundation and dense_surface:
            walls.append(component)
    if len(walls) != 4:
        raise RuntimeError(
            f"Expected four masonry wall islands, found {len(walls)}. "
            "The current mesh was left unchanged."
        )
    return walls


def classify_walls(walls):
    x_thin = [wall for wall in walls if wall["dimensions"][0] < 0.075]
    y_thin = [wall for wall in walls if wall["dimensions"][1] < 0.075]
    if len(x_thin) != 2 or len(y_thin) != 2:
        raise RuntimeError("Could not classify the four masonry wall directions")
    left = min(x_thin, key=lambda wall: sum((wall["minimum"][0], wall["maximum"][0])))
    right = max(x_thin, key=lambda wall: sum((wall["minimum"][0], wall["maximum"][0])))
    front = min(y_thin, key=lambda wall: sum((wall["minimum"][1], wall["maximum"][1])))
    back = max(y_thin, key=lambda wall: sum((wall["minimum"][1], wall["maximum"][1])))
    return front, right, back, left


def running_bond_parameters(length, seam_half_width):
    brick_width = length / 4.0
    joints_by_row = [
        [0.5 * brick_width + index * brick_width for index in range(4)],
        [brick_width + index * brick_width for index in range(3)],
    ]
    parameters = {0.0, 1.0}
    for joints in joints_by_row:
        for joint in joints:
            center = joint / length
            half = seam_half_width / length
            parameters.update((center - half, center, center + half))
    return sorted(max(0.0, min(1.0, value)) for value in parameters), joints_by_row


def lerp2(start, end, factor):
    return (
        start[0] + (end[0] - start[0]) * factor,
        start[1] + (end[1] - start[1]) * factor,
    )


def normalized2(vector):
    length = math.hypot(vector[0], vector[1])
    return (vector[0] / length, vector[1] / length)


def make_ring_geometry(bounds, z_min, z_max,
                       seam_half_width=0.027, groove_depth=0.020):
    left_outer, left_inner = bounds["left"]
    right_inner, right_outer = bounds["right"]
    front_outer, front_inner = bounds["front"]
    back_inner, back_outer = bounds["back"]

    # The wall order follows the outer perimeter. Corresponding inner endpoints
    # form a true miter at every corner, so no filler blocks or overlaps remain.
    sides = [
        ((left_outer, front_outer), (right_outer, front_outer),
         (left_inner, front_inner), (right_inner, front_inner)),
        ((right_outer, front_outer), (right_outer, back_outer),
         (right_inner, front_inner), (right_inner, back_inner)),
        ((right_outer, back_outer), (left_outer, back_outer),
         (right_inner, back_inner), (left_inner, back_inner)),
        ((left_outer, back_outer), (left_outer, front_outer),
         (left_inner, back_inner), (left_inner, front_inner)),
    ]

    course_height = (z_max - z_min) * 0.5
    horizontal_joint = z_min + course_height
    z_values = [
        z_min,
        horizontal_joint - seam_half_width,
        horizontal_joint,
        horizontal_joint + seam_half_width,
        z_max,
    ]

    def triangular_groove(distance):
        if distance >= seam_half_width:
            return 0.0
        return groove_depth * (1.0 - distance / seam_half_width)

    vertices = []
    faces = []
    side_records = []

    for side_index, (outer_start, outer_end, inner_start, inner_end) in enumerate(sides):
        side_length = math.dist(outer_start, outer_end)
        parameters, joints_by_row = running_bond_parameters(
            side_length, seam_half_width,
        )
        columns = len(parameters)
        rows = len(z_values)
        outer_indices = []
        inner_indices = []

        for z in z_values:
            outer_row = []
            inner_row = []
            for parameter in parameters:
                outer_point = lerp2(outer_start, outer_end, parameter)
                inner_point = lerp2(inner_start, inner_end, parameter)
                inward = normalized2((
                    inner_point[0] - outer_point[0],
                    inner_point[1] - outer_point[1],
                ))

                recess = triangular_groove(abs(z - horizontal_joint))
                row = 0 if z <= horizontal_joint else 1
                distance_along = parameter * side_length
                for joint in joints_by_row[row]:
                    recess = max(
                        recess,
                        triangular_groove(abs(distance_along - joint)),
                    )

                outer_index = len(vertices)
                vertices.append((
                    outer_point[0] + inward[0] * recess,
                    outer_point[1] + inward[1] * recess,
                    z,
                ))
                inner_index = len(vertices)
                vertices.append((inner_point[0], inner_point[1], z))
                outer_row.append(outer_index)
                inner_row.append(inner_index)
            outer_indices.append(outer_row)
            inner_indices.append(inner_row)

        for row in range(rows - 1):
            for column in range(columns - 1):
                outer_face = (
                    outer_indices[row][column],
                    outer_indices[row][column + 1],
                    outer_indices[row + 1][column + 1],
                    outer_indices[row + 1][column],
                )
                faces.append(outer_face)
                faces.append((
                    inner_indices[row][column],
                    inner_indices[row + 1][column],
                    inner_indices[row + 1][column + 1],
                    inner_indices[row][column + 1],
                ))

        top_row = rows - 1
        for column in range(columns - 1):
            faces.append((
                outer_indices[top_row][column],
                inner_indices[top_row][column],
                inner_indices[top_row][column + 1],
                outer_indices[top_row][column + 1],
            ))
            faces.append((
                outer_indices[0][column + 1],
                inner_indices[0][column + 1],
                inner_indices[0][column],
                outer_indices[0][column],
            ))

        side_records.append((outer_indices, inner_indices))

    mesh = bpy.data.meshes.new("UnifiedMasonryRing_Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.validate(verbose=False)
    mesh.update()

    # Neighboring sides intentionally share identical miter endpoints. Weld them
    # into one connected ring and let Blender orient the closed surface.
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.validate(verbose=False)
    mesh.update()
    return mesh


def assign_palette_and_uv(obj, material):
    obj.data.materials.clear()
    obj.data.materials.append(material)
    uv_layer = obj.data.uv_layers.get("UVMap") or obj.data.uv_layers.new(name="UVMap")
    stone = (45 / 64.0, 11 / 16.0)
    stone_mid = (45 / 64.0, 9 / 16.0)
    for polygon in obj.data.polygons:
        normal = polygon.normal.normalized()
        uv = stone_mid if (
            normal.z < -0.45 or normal.y > 0.65 or normal.x < -0.65
        ) else stone
        polygon.material_index = 0
        for loop_index in polygon.loop_indices:
            uv_layer.data[loop_index].uv = uv


def activate_only(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


main = bpy.data.objects.get(MAIN_OBJECT)
root = bpy.data.objects.get(ROOT_OBJECT)
palette = bpy.data.materials.get(PALETTE_MATERIAL)
if main is None or main.type != "MESH":
    raise RuntimeError(f"Required mesh '{MAIN_OBJECT}' was not found")
if palette is None:
    raise RuntimeError(f"Required material '{PALETTE_MATERIAL}' was not found")

walls = find_masonry_walls(main.data)
front, right, back, left = classify_walls(walls)

bounds = {
    "left": (left["minimum"][0], left["maximum"][0]),
    "right": (right["minimum"][0], right["maximum"][0]),
    "front": (front["minimum"][1], front["maximum"][1]),
    "back": (back["minimum"][1], back["maximum"][1]),
}
z_mins = sorted(wall["minimum"][2] for wall in walls)
z_maxs = sorted(wall["maximum"][2] for wall in walls)
z_min = 0.5 * (z_mins[1] + z_mins[2])
z_max = 0.5 * (z_maxs[1] + z_maxs[2])

backup_directory = os.path.join(os.path.dirname(bpy.data.filepath), "Backups")
os.makedirs(backup_directory, exist_ok=True)
timestamp = datetime.datetime.now().strftime("%Y%m%d_%H%M%S")
backup_path = os.path.join(
    backup_directory, f"outdoorOven_before_masonry_ring_{timestamp}.blend",
)
bpy.ops.wm.save_as_mainfile(filepath=backup_path, copy=True)

# Remove only the four detected masonry islands from the user's edited Main mesh.
indices_to_remove = {index for wall in walls for index in wall["vertices"]}
bm = bmesh.new()
bm.from_mesh(main.data)
bm.verts.ensure_lookup_table()
remove_vertices = [vertex for vertex in bm.verts if vertex.index in indices_to_remove]
bmesh.ops.delete(bm, geom=remove_vertices, context="VERTS")
bm.to_mesh(main.data)
bm.free()
main.data.validate(verbose=False, clean_customdata=False)
main.data.update()

ring_mesh = make_ring_geometry(bounds, z_min, z_max)
ring = bpy.data.objects.new("UnifiedMasonryRing", ring_mesh)
main.users_collection[0].objects.link(ring)
ring.parent = main.parent

assign_palette_and_uv(ring, palette)
activate_only(ring)
bevel = ring.modifiers.new(name="MasonryGrooveBevel", type="BEVEL")
bevel.width = 0.006
bevel.segments = 1
bevel.limit_method = "ANGLE"
bevel.angle_limit = 0.45
bpy.ops.object.modifier_apply(modifier=bevel.name)
assign_palette_and_uv(ring, palette)

# Join the connected ring into the existing Main object without touching any
# other manually edited island.
bpy.ops.object.select_all(action="DESELECT")
main.select_set(True)
ring.select_set(True)
bpy.context.view_layer.objects.active = main
bpy.ops.object.join()
main.data.materials.clear()
main.data.materials.append(palette)
for polygon in main.data.polygons:
    polygon.material_index = 0
main.data.validate(verbose=False, clean_customdata=False)
main.data.update()

if root:
    root["design_revision"] = "manual_3.6_unified_masonry_ring"
    root["masonry_backup"] = backup_path

activate_only(main)
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)

bm = bmesh.new()
bm.from_mesh(main.data)
report = {
    "status": "unified_masonry_ring",
    "file": bpy.data.filepath,
    "backup": backup_path,
    "bounds": bounds,
    "z_range": [z_min, z_max],
    "main_vertices": len(main.data.vertices),
    "main_faces": len(main.data.polygons),
    "main_triangles": sum(max(0, len(face.vertices) - 2) for face in main.data.polygons),
    "non_manifold_edges": sum(1 for edge in bm.edges if not edge.is_manifold),
    "zero_area_faces": sum(1 for face in bm.faces if face.calc_area() < 1e-10),
}
bm.free()
print(json.dumps(report, indent=2))
