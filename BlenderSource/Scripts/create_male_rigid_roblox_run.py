"""Create a rigid R15-inspired run cycle for MALE_SOURCE_BKP.blend.

The character is rebuilt as hard mesh segments. Every segment has weight 1.0
to exactly one bone, so elbows and knees can articulate without soft skinning.
"""

import math
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector


OUTPUT_BLEND = Path(
    r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource\Models"
) / "MALE_SOURCE_RBX_RUN.blend"

FPS = 30
ACTION_NAME = "RBX_Run_Rigid"
PREFIX = "ObbyGame_Characters_main_m_"


REST_PELVIS = Vector((0.014, 0.119, 2.90))
REST_HIP_L = Vector((0.514, 0.00, 2.92))
REST_HIP_R = Vector((-0.486, 0.00, 2.92))
REST_KNEE_L = Vector((0.514, 0.00, 1.54))
REST_KNEE_R = Vector((-0.486, 0.00, 1.54))
REST_ANKLE_L = Vector((0.514, -0.02, 0.49))
REST_ANKLE_R = Vector((-0.486, -0.02, 0.49))
REST_TOE_L = Vector((0.514, -0.76, 0.16))
REST_TOE_R = Vector((-0.486, -0.76, 0.16))

REST_SHOULDER_L = Vector((1.05, 0.12, 4.34))
REST_SHOULDER_R = Vector((-1.02, 0.12, 4.34))
REST_ELBOW_L = Vector((2.18, 0.12, 4.20))
REST_ELBOW_R = Vector((-2.18, 0.12, 4.20))
REST_WRIST_L = Vector((3.15, 0.12, 4.16))
REST_WRIST_R = Vector((-3.15, 0.12, 4.16))
REST_HAND_L = Vector((3.78, 0.12, 4.16))
REST_HAND_R = Vector((-3.78, 0.12, 4.16))

REST_HEAD = Vector((0.014, 0.119, 4.76))
REST_HEAD_TOP = Vector((0.014, 0.119, 5.85))
REST_TORSO_TOP = Vector((0.014, 0.119, 4.72))


def radians3(values):
    return tuple(math.radians(v) for v in values)


def apply_world_transform(obj):
    world = obj.matrix_world.copy()
    obj.data.transform(world)
    obj.data.update()
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)


def create_face_segment(source, name, predicate):
    mesh = source.data.copy()
    mesh.name = name + "_Mesh"
    obj = source.copy()
    obj.name = name
    obj.data = mesh
    obj.animation_data_clear()
    source.users_collection[0].objects.link(obj)
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)

    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.faces.ensure_lookup_table()
    rejected = [face for face in bm.faces if not predicate(face.calc_center_median())]
    if rejected:
        bmesh.ops.delete(bm, geom=rejected, context="FACES")
    loose = [v for v in bm.verts if not v.link_faces]
    if loose:
        bmesh.ops.delete(bm, geom=loose, context="VERTS")

    # Splitting the generated mesh by face ownership leaves open loops at the
    # elbow, wrist, knee and ankle. Cap those loops so the Roblox-style rigid
    # parts read as solid blocks instead of hollow sliced shells.
    boundary_edges = [edge for edge in bm.edges if edge.is_boundary]
    if boundary_edges:
        bmesh.ops.holes_fill(bm, edges=boundary_edges, sides=0)

    bm.to_mesh(mesh)
    bm.free()
    mesh.update()

    if len(mesh.polygons) == 0:
        raise RuntimeError(f"Segment {name} has no faces")
    return obj


def split_character_meshes():
    root = bpy.data.objects.get(PREFIX + "no_rig_")
    body = bpy.data.objects[PREFIX + "body_"]
    head = bpy.data.objects[PREFIX + "head_"]
    arm_l = bpy.data.objects[PREFIX + "arm_l_"]
    arm_r = bpy.data.objects[PREFIX + "arm_r_"]
    leg_l = bpy.data.objects[PREFIX + "leg_l_"]
    leg_r = bpy.data.objects[PREFIX + "leg_r_"]

    for obj in (body, head, arm_l, arm_r, leg_l, leg_r):
        apply_world_transform(obj)

    body.name = "Body_Rigid"
    head.name = "Head_Rigid"

    pieces = {
        "Torso": body,
        "Head": head,
        "UpperArm.L": create_face_segment(arm_l, "UpperArm.L_Rigid", lambda c: c.x < 2.18),
        "ForeArm.L": create_face_segment(arm_l, "ForeArm.L_Rigid", lambda c: 2.18 <= c.x < 3.16),
        "Hand.L": create_face_segment(arm_l, "Hand.L_Rigid", lambda c: c.x >= 3.16),
        "UpperArm.R": create_face_segment(arm_r, "UpperArm.R_Rigid", lambda c: c.x > -2.18),
        "ForeArm.R": create_face_segment(arm_r, "ForeArm.R_Rigid", lambda c: -3.16 < c.x <= -2.18),
        "Hand.R": create_face_segment(arm_r, "Hand.R_Rigid", lambda c: c.x <= -3.16),
        "UpperLeg.L": create_face_segment(leg_l, "UpperLeg.L_Rigid", lambda c: c.z >= 1.56),
        "Leg.L": create_face_segment(leg_l, "Leg.L_Rigid", lambda c: 0.56 < c.z < 1.56),
        "Foot.L": create_face_segment(leg_l, "Foot.L_Rigid", lambda c: c.z <= 0.56),
        "UpperLeg.R": create_face_segment(leg_r, "UpperLeg.R_Rigid", lambda c: c.z >= 1.56),
        "Leg.R": create_face_segment(leg_r, "Leg.R_Rigid", lambda c: 0.56 < c.z < 1.56),
        "Foot.R": create_face_segment(leg_r, "Foot.R_Rigid", lambda c: c.z <= 0.56),
    }

    for obj in (arm_l, arm_r, leg_l, leg_r):
        mesh = obj.data
        bpy.data.objects.remove(obj, do_unlink=True)
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)

    if root is not None:
        bpy.data.objects.remove(root, do_unlink=True)

    return pieces


def create_rig():
    armature_data = bpy.data.armatures.new("RBX_RigidRig")
    armature = bpy.data.objects.new("RBX_RigidRig", armature_data)
    bpy.context.scene.collection.objects.link(armature)
    armature.show_in_front = True
    armature.display_type = "WIRE"
    armature.data.display_type = "OCTAHEDRAL"

    bpy.context.view_layer.objects.active = armature
    armature.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")

    bones = {}

    def add(name, head, tail, parent=None):
        bone = armature_data.edit_bones.new(name)
        bone.head = head
        bone.tail = tail
        bone.parent = bones.get(parent)
        bone.use_connect = False
        bones[name] = bone
        return bone

    add("Root", (0, 0, 0), (0, 0, 0.55))
    add("Hips", REST_PELVIS, REST_PELVIS + Vector((0, 0, 0.42)), "Root")
    # Every driven bone is parented directly to the static Root. This keeps the
    # authored joint positions absolute while still storing the whole cycle in
    # one Action. The visible meshes remain a rigid articulated hierarchy, but
    # no parent rotation is evaluated twice through Blender pose space.
    add("Torso", REST_PELVIS, REST_TORSO_TOP, "Root")
    add("Head", REST_HEAD, REST_HEAD_TOP, "Root")

    add("UpperArm.L", REST_SHOULDER_L, REST_ELBOW_L, "Root")
    add("ForeArm.L", REST_ELBOW_L, REST_WRIST_L, "Root")
    add("Hand.L", REST_WRIST_L, REST_HAND_L, "Root")
    add("UpperArm.R", REST_SHOULDER_R, REST_ELBOW_R, "Root")
    add("ForeArm.R", REST_ELBOW_R, REST_WRIST_R, "Root")
    add("Hand.R", REST_WRIST_R, REST_HAND_R, "Root")

    add("UpperLeg.L", REST_HIP_L, REST_KNEE_L, "Root")
    add("Leg.L", REST_KNEE_L, REST_ANKLE_L, "Root")
    add("Foot.L", REST_ANKLE_L, REST_TOE_L, "Root")
    add("UpperLeg.R", REST_HIP_R, REST_KNEE_R, "Root")
    add("Leg.R", REST_KNEE_R, REST_ANKLE_R, "Root")
    add("Foot.R", REST_ANKLE_R, REST_TOE_R, "Root")

    bpy.ops.object.mode_set(mode="OBJECT")
    return armature


def rigid_bind(obj, armature, bone_name):
    obj.parent = armature
    obj.matrix_parent_inverse = armature.matrix_world.inverted()

    obj.vertex_groups.clear()
    group = obj.vertex_groups.new(name=bone_name)
    group.add(range(len(obj.data.vertices)), 1.0, "REPLACE")

    for modifier in list(obj.modifiers):
        if modifier.type == "ARMATURE":
            obj.modifiers.remove(modifier)
    modifier = obj.modifiers.new(name="Rigid Armature", type="ARMATURE")
    modifier.object = armature
    modifier.use_deform_preserve_volume = False


def solve_two_bone(start, target, length_a, length_b, hint):
    start = Vector(start)
    target = Vector(target)
    hint = Vector(hint)
    direction = target - start
    distance = direction.length
    if distance < 1e-5:
        direction = Vector((0, 0, -1))
        distance = 1e-5
    else:
        direction.normalize()

    distance = max(abs(length_a - length_b) + 1e-4, min(length_a + length_b - 1e-4, distance))
    target = start + direction * distance

    hint_vector = hint - start
    perpendicular = hint_vector - direction * hint_vector.dot(direction)
    if perpendicular.length < 1e-5:
        perpendicular = direction.cross(Vector((1, 0, 0)))
    if perpendicular.length < 1e-5:
        perpendicular = direction.cross(Vector((0, 1, 0)))
    perpendicular.normalize()

    along = (length_a * length_a - length_b * length_b + distance * distance) / (2 * distance)
    height = math.sqrt(max(0.0, length_a * length_a - along * along))
    middle = start + direction * along + perpendicular * height
    return middle, target


def set_bone_matrix(pose_bone, start, target_direction):
    direction = Vector(target_direction)
    if direction.length < 1e-6:
        return
    direction.normalize()

    rest = pose_bone.bone
    rest_direction = (rest.tail_local - rest.head_local).normalized()
    delta = rest_direction.rotation_difference(direction)
    rotation = delta.to_matrix() @ rest.matrix_local.to_3x3()

    matrix = rotation.to_4x4()
    matrix.translation = Vector(start)
    pose_bone.matrix = matrix


def transformed_point(origin, rotation, rest_point):
    return Vector(origin) + rotation @ (Vector(rest_point) - REST_PELVIS)


def arm_offsets(side_sign, phase):
    # phase +1 = forward swing, -1 = backward swing.
    inward = -side_sign * 0.27
    outward = side_sign * 0.17
    if phase >= 0:
        wrist = Vector((inward, -0.52 - 0.48 * phase, -0.62 + 0.35 * phase))
        hint = Vector((outward, -0.28 - 0.34 * phase, -0.76))
    else:
        amount = -phase
        wrist = Vector((inward, 0.30 + 0.58 * amount, -0.68 + 0.27 * amount))
        hint = Vector((outward, 0.18 + 0.38 * amount, -0.78))
    return wrist, hint


POSES = [
    # frame, hip height, lean, roll, yaw, arm phase for right,
    # L ankle(y,z), L knee hint(y,z), L foot pitch,
    # R ankle(y,z), R knee hint(y,z), R foot pitch
    (1, 3.02, 19, -2.5, 6, 1.0,  (-1.42, 0.35), (-0.60, 1.65), 2,   (0.82, 0.63), (0.56, 1.72), -18),
    (3, 2.84, 23, -3.5, 3, 0.55, (-0.68, 0.28), (-0.38, 1.38), 0,   (0.92, 0.98), (0.62, 1.72), -28),
    (6, 3.04, 17, 1.0, -3, -0.55,(-0.05, 0.38), (0.10, 1.48), -5,  (-0.38, 1.12), (-0.98, 2.12), -32),
    (8, 3.16, 21, 2.8, -6, -1.0, (0.92, 0.82), (0.60, 1.75), -25, (-1.28, 0.72), (-0.92, 2.08), 8),
    (11,3.02, 19, 2.5, -6, -1.0, (0.82, 0.63), (0.56, 1.72), -18, (-1.42, 0.35), (-0.60, 1.65), 2),
    (13,2.84, 23, 3.5, -3, -0.55,(0.92, 0.98), (0.62, 1.72), -28, (-0.68, 0.28), (-0.38, 1.38), 0),
    (16,3.04, 17, -1.0, 3, 0.55,(-0.38, 1.12), (-0.98, 2.12), -32, (-0.05, 0.38), (0.10, 1.48), -5),
    (18,3.16, 21, -2.8, 6, 1.0, (-1.28, 0.72), (-0.92, 2.08), 8,  (0.92, 0.82), (0.60, 1.75), -25),
    (21,3.02, 19, -2.5, 6, 1.0,  (-1.42, 0.35), (-0.60, 1.65), 2,   (0.82, 0.63), (0.56, 1.72), -18),
]


def apply_run_pose(armature, pose):
    (
        _frame, hip_height, lean, roll, yaw, right_arm_phase,
        left_ankle_yz, left_hint_yz, left_foot_pitch,
        right_ankle_yz, right_hint_yz, right_foot_pitch,
    ) = pose

    for pose_bone in armature.pose.bones:
        pose_bone.rotation_mode = "QUATERNION"
        pose_bone.location = (0, 0, 0)
        pose_bone.rotation_quaternion = (1, 0, 0, 0)
        pose_bone.scale = (1, 1, 1)
    bpy.context.view_layer.update()

    side_shift = -0.045 if yaw > 0 else 0.045
    pelvis = Vector((REST_PELVIS.x + side_shift, REST_PELVIS.y, hip_height))
    hips_rotation = Euler(radians3((2.5, roll * 0.35, yaw * 0.45)), "XYZ").to_quaternion()
    torso_rotation = Euler(radians3((lean, roll, yaw)), "XYZ").to_quaternion()
    head_rotation = torso_rotation @ Euler(radians3((-7, -roll * 0.35, -yaw * 0.45)), "XYZ").to_quaternion()

    set_bone_matrix(armature.pose.bones["Hips"], pelvis, hips_rotation @ Vector((0, 0, 1)))
    set_bone_matrix(armature.pose.bones["Torso"], pelvis, torso_rotation @ Vector((0, 0, 1)))
    head_start = transformed_point(pelvis, torso_rotation, REST_HEAD)
    set_bone_matrix(armature.pose.bones["Head"], head_start, head_rotation @ Vector((0, 0, 1)))
    bpy.context.view_layer.update()

    hip_l = transformed_point(pelvis, hips_rotation, REST_HIP_L)
    hip_r = transformed_point(pelvis, hips_rotation, REST_HIP_R)
    ankle_l = Vector((hip_l.x, left_ankle_yz[0], left_ankle_yz[1]))
    ankle_r = Vector((hip_r.x, right_ankle_yz[0], right_ankle_yz[1]))
    hint_l = Vector((hip_l.x, left_hint_yz[0], left_hint_yz[1]))
    hint_r = Vector((hip_r.x, right_hint_yz[0], right_hint_yz[1]))

    upper_leg_l = (REST_KNEE_L - REST_HIP_L).length
    lower_leg_l = (REST_ANKLE_L - REST_KNEE_L).length
    upper_leg_r = (REST_KNEE_R - REST_HIP_R).length
    lower_leg_r = (REST_ANKLE_R - REST_KNEE_R).length
    knee_l, ankle_l = solve_two_bone(hip_l, ankle_l, upper_leg_l, lower_leg_l, hint_l)
    knee_r, ankle_r = solve_two_bone(hip_r, ankle_r, upper_leg_r, lower_leg_r, hint_r)

    set_bone_matrix(armature.pose.bones["UpperLeg.L"], hip_l, knee_l - hip_l)
    set_bone_matrix(armature.pose.bones["Leg.L"], knee_l, ankle_l - knee_l)
    foot_l_dir = Euler((math.radians(left_foot_pitch), 0, 0), "XYZ").to_quaternion() @ Vector((0, -1, 0))
    set_bone_matrix(armature.pose.bones["Foot.L"], ankle_l, foot_l_dir)

    set_bone_matrix(armature.pose.bones["UpperLeg.R"], hip_r, knee_r - hip_r)
    set_bone_matrix(armature.pose.bones["Leg.R"], knee_r, ankle_r - knee_r)
    foot_r_dir = Euler((math.radians(right_foot_pitch), 0, 0), "XYZ").to_quaternion() @ Vector((0, -1, 0))
    set_bone_matrix(armature.pose.bones["Foot.R"], ankle_r, foot_r_dir)
    bpy.context.view_layer.update()

    shoulder_l = transformed_point(pelvis, torso_rotation, REST_SHOULDER_L)
    shoulder_r = transformed_point(pelvis, torso_rotation, REST_SHOULDER_R)

    left_wrist_offset, left_elbow_offset = arm_offsets(1, -right_arm_phase)
    right_wrist_offset, right_elbow_offset = arm_offsets(-1, right_arm_phase)
    wrist_l = shoulder_l + torso_rotation @ left_wrist_offset
    wrist_r = shoulder_r + torso_rotation @ right_wrist_offset
    elbow_hint_l = shoulder_l + torso_rotation @ left_elbow_offset
    elbow_hint_r = shoulder_r + torso_rotation @ right_elbow_offset

    upper_arm_l = (REST_ELBOW_L - REST_SHOULDER_L).length
    fore_arm_l = (REST_WRIST_L - REST_ELBOW_L).length
    upper_arm_r = (REST_ELBOW_R - REST_SHOULDER_R).length
    fore_arm_r = (REST_WRIST_R - REST_ELBOW_R).length
    elbow_l, wrist_l = solve_two_bone(shoulder_l, wrist_l, upper_arm_l, fore_arm_l, elbow_hint_l)
    elbow_r, wrist_r = solve_two_bone(shoulder_r, wrist_r, upper_arm_r, fore_arm_r, elbow_hint_r)

    set_bone_matrix(armature.pose.bones["UpperArm.L"], shoulder_l, elbow_l - shoulder_l)
    set_bone_matrix(armature.pose.bones["ForeArm.L"], elbow_l, wrist_l - elbow_l)
    set_bone_matrix(armature.pose.bones["Hand.L"], wrist_l, wrist_l - elbow_l)
    set_bone_matrix(armature.pose.bones["UpperArm.R"], shoulder_r, elbow_r - shoulder_r)
    set_bone_matrix(armature.pose.bones["ForeArm.R"], elbow_r, wrist_r - elbow_r)
    set_bone_matrix(armature.pose.bones["Hand.R"], wrist_r, wrist_r - elbow_r)
    bpy.context.view_layer.update()


def key_pose(armature, frame):
    for pose_bone in armature.pose.bones:
        pose_bone.keyframe_insert("location", frame=frame, group=pose_bone.name)
        pose_bone.keyframe_insert("rotation_quaternion", frame=frame, group=pose_bone.name)
        pose_bone.keyframe_insert("scale", frame=frame, group=pose_bone.name)


def iter_fcurves(action):
    for layer in action.layers:
        for strip in layer.strips:
            for channelbag in strip.channelbags:
                yield from channelbag.fcurves


def create_animation(armature):
    if armature.animation_data is None:
        armature.animation_data_create()
    armature.animation_data.action = None

    old = bpy.data.actions.get(ACTION_NAME)
    if old is not None:
        bpy.data.actions.remove(old)

    action = bpy.data.actions.new(ACTION_NAME)
    action.use_fake_user = True
    action["unity_loop"] = True
    action["reference"] = "https://www.youtube.com/watch?v=uw1YKqAmqNE"
    armature.animation_data.action = action

    for pose in POSES:
        frame = pose[0]
        apply_run_pose(armature, pose)
        key_pose(armature, frame)

    if hasattr(action, "use_frame_range"):
        action.use_frame_range = True
        action.frame_start = 1
        action.frame_end = 21

    for fcurve in iter_fcurves(action):
        for keyframe in fcurve.keyframe_points:
            keyframe.interpolation = "BEZIER"
            keyframe.handle_left_type = "AUTO_CLAMPED"
            keyframe.handle_right_type = "AUTO_CLAMPED"

    return action


def main():
    active_object = getattr(bpy.context, "object", None)
    if active_object and active_object.mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")

    bpy.ops.wm.save_as_mainfile(filepath=str(OUTPUT_BLEND))
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.frame_start = 1
    scene.frame_end = 21

    pieces = split_character_meshes()
    armature = create_rig()
    for bone_name, obj in pieces.items():
        rigid_bind(obj, armature, bone_name)

    action = create_animation(armature)
    armature.animation_data.action = action
    scene.frame_set(1)

    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.wm.save_as_mainfile(filepath=str(OUTPUT_BLEND))

    print("Created:", OUTPUT_BLEND)
    print("Action:", ACTION_NAME, "frames 1-21 @ 30 fps")
    print("Rigid pieces:", ", ".join(sorted(obj.name for obj in pieces.values())))


if __name__ == "__main__":
    main()
