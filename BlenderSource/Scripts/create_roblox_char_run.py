"""Rigid hierarchical armature and authored in-place run for ROBLOX_CHAR_SOURCE.

Run in the open source file. Meshes, materials and the hidden hairstyle are
preserved. Re-running in this script's output updates only its rig and Action.
"""

import json
import math
from pathlib import Path

import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

BASE = Path(r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource")
OUTPUT = BASE / "Models/ROBLOX_CHAR_RUN.blend"
RIG_NAME = "ROBLOX_Rig"
ACTION = "RBX_Run"
FPS = 30
PERIOD = 20
PELVIS = Vector((0.0, -0.02, 2.57))
NECK = Vector((0.024, 0.015, 4.56))
HEAD = Vector((0.024, 0.015, 4.85))
PARTS = {
    "Body": "Torso", "Neck": "Neck", "Head": "Head", "Hair": "Head",
    **{side + part: bone + suffix
       for side, suffix in (("Left", ".L"), ("Right", ".R"))
       for part, bone in (("Arm", "UpperArm"), ("ForeArm", "ForeArm"),
                          ("Hand", "Hand"), ("UpLeg", "Thigh"),
                          ("Leg", "Shin"), ("Foot", "Foot"))},
}


def rot(x=0, y=0, z=0):
    return Euler(tuple(math.radians(v) for v in (x, y, z)), "XYZ").to_matrix()


def point(x, y, z):
    return Vector((x, y, z))


def joints(sign):
    return {
        "hip": point(sign * 0.46, -0.02, 2.57),
        # Anterior hinge keeps the visible kneecap seam close on rigid blocks.
        "knee": point(sign * 0.623109, -0.32, 1.261041),
        "ankle": point(sign * 0.706547, -0.019331, 0.519769),
        "toe": point(sign * 0.706547, -0.84, 0.20),
        "shoulder": point(sign * 1.18, 0.075, 4.30),
        "elbow": point(sign * 1.579667, 0.125377, 3.539682),
        "wrist": point(sign * 1.79, -0.16, 2.81),
        "hand": point(sign * 1.86, -0.37, 2.28),
    }


def create_rig():
    data = bpy.data.armatures.new(RIG_NAME)
    rig = bpy.data.objects.new(RIG_NAME, data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    rig.show_in_front = False
    data.display_type = "STICK"
    bpy.ops.object.mode_set(mode="EDIT")

    def add(name, head, tail, parent=None, connect=False, deform=True):
        b = data.edit_bones.new(name)
        b.head, b.tail = head, tail
        b.use_deform = deform
        if parent:
            b.parent = data.edit_bones[parent]
            b.use_connect = connect
        b.align_roll(Vector((0, 1, 0)))

    add("Root", (0, 0, 0), (0, 0, .5), deform=False)
    add("Hips", PELVIS, PELVIS + point(0, 0, .35), "Root", deform=False)
    add("Torso", PELVIS, NECK, "Hips")
    add("Neck", NECK, HEAD, "Torso", True)
    add("Head", HEAD, (HEAD.x, HEAD.y, 5.95), "Neck", True)
    for sign, suffix in ((1, ".L"), (-1, ".R")):
        j = joints(sign)
        add("UpperArm" + suffix, j["shoulder"], j["elbow"], "Torso")
        add("ForeArm" + suffix, j["elbow"], j["wrist"], "UpperArm" + suffix, True)
        add("Hand" + suffix, j["wrist"], j["hand"], "ForeArm" + suffix, True)
        add("Thigh" + suffix, j["hip"], j["knee"], "Hips")
        add("Shin" + suffix, j["knee"], j["ankle"], "Thigh" + suffix, True)
        add("Foot" + suffix, j["ankle"], j["toe"], "Shin" + suffix, True)
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.lock_scale = (True, True, True)
        if pb.name not in ("Hips", "Root"):
            pb.lock_location = (True, True, True)
    rig["description"] = "Rigid segmented character. One bone per mesh; no blended weights."
    rig["forward"] = "-Y; Z up"
    rig["run_period_seconds"] = PERIOD / FPS
    return rig


def bind(rig):
    for name, bone in PARTS.items():
        obj = bpy.data.objects[name]
        world = obj.matrix_world.copy()
        obj.parent = rig
        obj.matrix_parent_inverse = Matrix.Identity(4)
        obj.matrix_world = world
        obj.vertex_groups.clear()
        vg = obj.vertex_groups.new(name=bone)
        vg.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
        for modifier in list(obj.modifiers):
            if modifier.type == "ARMATURE" and modifier.name == "Rigid Skin":
                obj.modifiers.remove(modifier)
        mod = obj.modifiers.new("Rigid Skin", "ARMATURE")
        mod.object = rig
        mod.use_deform_preserve_volume = False


# A foot's contact, recoil, push-off, heel recovery, passing and next reach.
# Columns: normalized phase, fore/aft position, sole clearance, foot pitch.
FOOT_KEYS = [
    (0.00, -.92, .012, -7),
    (0.12, -.46, .000, 0),
    (0.30, .30, .000, 8),
    (0.40, .72, .060, 23),
    (0.52, .90, .460, 32),
    (0.65, .25, .760, 12),
    (0.78, -.65, .640, -10),
    (0.89, -1.08, .290, -12),
    (1.00, -.92, .012, -7),
]
HIP_KEYS = [(0, 2.39), (.12, 2.29), (.30, 2.43), (.40, 2.50), (.50, 2.39)]


def sample(keys, t):
    """Periodic cubic Hermite. Limit overshoot for foot height separately."""
    period = keys[-1][0]
    t %= period
    values = keys[:-1]
    n = len(values)
    for i in range(n):
        a, b = keys[i], keys[i + 1]
        if a[0] <= t < b[0]:
            prev = values[(i - 1) % n]
            after = values[(i + 2) % n]
            xp = prev[0] if i > 0 else prev[0] - period
            xn = after[0]
            while xn <= b[0]:
                xn += period
            dt = b[0] - a[0]
            u = (t - a[0]) / dt
            out = []
            for k in range(1, len(a)):
                m0 = (b[k] - prev[k]) / (b[0] - xp)
                m1 = (after[k] - a[k]) / (xn - a[0])
                out.append((2*u**3-3*u**2+1)*a[k] + (u**3-2*u**2+u)*dt*m0
                           + (-2*u**3+3*u**2)*b[k] + (u**3-u**2)*dt*m1)
            return out
    raise ValueError(t)


def solve_leg(start, target, a, b):
    d = target - start
    distance = d.length
    maximum = a + b - .0001
    if distance > maximum:
        # Shortening the target horizontally keeps the authored sole height.
        dz = d.z
        horizontal = Vector((d.x, d.y, 0))
        reach = math.sqrt(max(.00001, maximum**2 - dz**2))
        if horizontal.length:
            d = horizontal.normalized() * reach + Vector((0, 0, dz))
        target = start + d
        distance = d.length
    direction = d.normalized()
    hint = Vector((0, -1, 0))
    bend = (hint - direction * hint.dot(direction)).normalized()
    along = (a*a - b*b + distance*distance)/(2*distance)
    h = math.sqrt(max(0, a*a - along*along))
    return start + direction*along + bend*h, target


def bone_matrix(bone, position, delta):
    m = (delta @ bone.matrix_local.to_3x3()).to_4x4()
    m.translation = position
    return m


def aim_delta(rest_vector, posed_vector):
    return rest_vector.normalized().rotation_difference(posed_vector.normalized()).to_matrix()


def calculate_pose(rig, t, foot_vertices):
    theta = 2*math.pi*t
    torso_rot = rot(18 + 1.5*math.sin(2*theta), 1.4*math.sin(theta), 3.5*math.cos(theta))
    hips_rot = rot(1, .7*math.sin(theta), -2*math.cos(theta))
    pelvis = Vector((.025*math.sin(theta), -.02, sample(HIP_KEYS, t)[0]))
    targets = {}

    def set_target(name, position, delta):
        targets[name] = bone_matrix(rig.data.bones[name], position, delta)

    set_target("Root", Vector((0, 0, 0)), Matrix.Identity(3))
    set_target("Hips", pelvis, hips_rot)
    set_target("Torso", pelvis, torso_rot)
    neck_pos = pelvis + torso_rot @ (NECK - PELVIS)
    neck_rot = torso_rot @ rot(-3, 0, 0)
    set_target("Neck", neck_pos, neck_rot)
    head_pos = neck_pos + neck_rot @ (HEAD - NECK)
    set_target("Head", head_pos, rot(5, .5*math.sin(theta), math.cos(theta)))

    for sign, suffix in ((1, ".L"), (-1, ".R")):
        j = joints(sign)
        phase = (t + (0 if sign == 1 else .5)) % 1
        y, clearance, pitch = sample(FOOT_KEYS, phase)
        clearance = max(0, clearance)
        foot_rot = rot(pitch, 0, -sign*1.5)
        min_offset = min((foot_rot @ (v-j["ankle"])).z for v in foot_vertices[suffix])
        hip = pelvis + hips_rot @ (j["hip"] - PELVIS)
        ankle = Vector((sign*.66, y, -min_offset + clearance))
        knee, ankle = solve_leg(hip, ankle, (j["knee"]-j["hip"]).length,
                               (j["ankle"]-j["knee"]).length)
        set_target("Thigh"+suffix, hip, aim_delta(j["knee"]-j["hip"], knee-hip))
        set_target("Shin"+suffix, knee, aim_delta(j["ankle"]-j["knee"], ankle-knee))
        set_target("Foot"+suffix, ankle, foot_rot)

        # Counter-swing: the arm opposite the reaching leg is forward.
        swing = 42*math.cos(2*math.pi*phase)-7
        flex = 75 - 8*math.cos(2*math.pi*phase)
        shoulder = pelvis + torso_rot @ (j["shoulder"]-PELVIS)
        upper_dir = torso_rot @ rot(swing) @ Vector((sign*.18, 0, -1)).normalized()
        lower_dir = torso_rot @ rot(swing-flex) @ Vector((sign*.06, 0, -1)).normalized()
        elbow = shoulder + upper_dir*(j["elbow"]-j["shoulder"]).length
        wrist = elbow + lower_dir*(j["wrist"]-j["elbow"]).length
        upper_delta = aim_delta(j["elbow"]-j["shoulder"], upper_dir)
        lower_delta = aim_delta(j["wrist"]-j["elbow"], lower_dir)
        set_target("UpperArm"+suffix, shoulder, upper_delta)
        set_target("ForeArm"+suffix, elbow, lower_delta)
        set_target("Hand"+suffix, wrist, lower_delta)
    return targets


def curves(action):
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                yield from bag.fcurves


def animate(rig):
    foot_vertices = {}
    for side, suffix in (("Left", ".L"), ("Right", ".R")):
        obj = bpy.data.objects[side+"Foot"]
        foot_vertices[suffix] = [obj.matrix_world@v.co for v in obj.data.vertices]
    rig.animation_data_create()
    rig.animation_data.action = None
    old = bpy.data.actions.get(ACTION)
    if old and old.get("roblox_char_run_generator"):
        bpy.data.actions.remove(old)
    action = bpy.data.actions.new(ACTION)
    action["roblox_char_run_generator"] = True
    action["loop"] = True
    action["in_place"] = True
    action["notes"] = "Frames 1-20 playback; frame 21 repeats frame 1 for loop export. 30 FPS."
    action.use_fake_user = True
    rig.animation_data.action = action
    previous = {}
    # Bake at half-frames for faithful foot contact with quaternion interpolation.
    for step in range(PERIOD*2 + 1):
        frame = 1 + step*.5
        targets = calculate_pose(rig, (frame-1)/PERIOD, foot_vertices)
        for pb in rig.pose.bones:
            rest = pb.bone.matrix_local
            if pb.parent:
                inherited = targets[pb.parent.name] @ pb.parent.bone.matrix_local.inverted() @ rest
            else:
                inherited = rest
            local = inherited.inverted() @ targets[pb.name]
            location, q, scale = local.decompose()
            if pb.name in previous and q.dot(previous[pb.name]) < 0:
                q.negate()
            previous[pb.name] = q.copy()
            pb.location = location if pb.name == "Hips" else (0, 0, 0)
            pb.rotation_quaternion = q
            pb.scale = (1, 1, 1)
            pb.keyframe_insert("rotation_quaternion", frame=frame, group=pb.name)
            if pb.name == "Hips":
                pb.keyframe_insert("location", frame=frame, group=pb.name)
    action.use_frame_range = True
    action.frame_start, action.frame_end = 1, 21
    for fc in curves(action):
        for kp in fc.keyframe_points:
            kp.interpolation = "LINEAR"
        fc.modifiers.new("CYCLES")
    return action


def validate(rig):
    scene = bpy.context.scene
    bad_weights = []
    for name, bone in PARTS.items():
        o = bpy.data.objects[name]
        for v in o.data.vertices:
            if len(v.groups) != 1 or abs(v.groups[0].weight - 1) > 1e-7:
                bad_weights.append([name, v.index])
    gap = 0
    min_sole = 100
    max_rigid_error = 0
    endpoints = []
    for step in range(81):
        frame = 1 + step*.25
        scene.frame_set(int(frame), subframe=frame % 1)
        bpy.context.view_layer.update()
        dg = bpy.context.evaluated_depsgraph_get()
        for pb in rig.pose.bones:
            if pb.bone.use_connect:
                gap = max(gap, (pb.head - pb.parent.tail).length)
        for side in ("Left", "Right"):
            obj = bpy.data.objects[side+"Foot"]
            evaluated = obj.evaluated_get(dg)
            min_sole = min(min_sole, min((evaluated.matrix_world@v.co).z for v in evaluated.data.vertices))
        if step in (0, 80):
            endpoints.append({pb.name: pb.matrix.copy() for pb in rig.pose.bones})
        if step in (0, 20, 40, 60):
            for name, bone in PARTS.items():
                obj = bpy.data.objects[name]
                ev = obj.evaluated_get(dg)
                # Pair distances must survive skinning unchanged.
                rest = [obj.matrix_world@v.co for v in obj.data.vertices]
                posed = [ev.matrix_world@v.co for v in ev.data.vertices]
                for i in range(1, len(rest), max(1, len(rest)//16)):
                    max_rigid_error = max(max_rigid_error, abs((rest[i]-rest[0]).length-(posed[i]-posed[0]).length))
    loop_error = max(abs(endpoints[0][name][r][c]-endpoints[1][name][r][c])
                     for name in endpoints[0] for r in range(4) for c in range(4))
    assert not bad_weights, bad_weights[:5]
    assert gap < 1e-4, gap
    assert loop_error < 1e-4, loop_error
    assert max_rigid_error < 1e-4, max_rigid_error
    assert min_sole > -.015, min_sole
    report = {"bones": len(rig.data.bones), "mesh_parts": len(PARTS),
              "action": rig.animation_data.action.name, "period_seconds": PERIOD/FPS,
              "joint_gap_max": gap, "loop_error": loop_error,
              "rigid_distance_error": max_rigid_error, "min_sole_z": min_sole}
    rig["validation"] = json.dumps(report)
    print(json.dumps(report))


def main():
    scene = bpy.context.scene
    if Path(bpy.data.filepath).name not in ("ROBLOX_CHAR_SOURCE.blend", OUTPUT.name):
        raise RuntimeError("Open ROBLOX_CHAR_SOURCE.blend first; refusing unrelated scene.")
    missing = set(PARTS)-set(bpy.data.objects.keys())
    if missing:
        raise RuntimeError(f"Missing source pieces: {missing}")
    if bpy.context.object and bpy.context.object.mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")
    rig = bpy.data.objects.get(RIG_NAME)
    if rig is not None:
        assert rig.get("description", "").startswith("Rigid segmented character")
        for name in PARTS:
            obj = bpy.data.objects[name]
            world = obj.matrix_world.copy()
            obj.parent = None
            obj.matrix_world = world
        old_data = rig.data
        bpy.data.objects.remove(rig, do_unlink=True)
        if old_data.users == 0:
            bpy.data.armatures.remove(old_data)
    rig = create_rig()
    bind(rig)
    animate(rig)
    scene.render.fps = FPS
    scene.render.fps_base = 1
    scene.frame_start, scene.frame_end = 1, 20
    scene.use_preview_range = False
    scene.sync_mode = "FRAME_DROP"
    for marker in list(scene.timeline_markers):
        if marker.name.startswith("RUN "):
            scene.timeline_markers.remove(marker)
    for name, frame in (("RUN L contact", 1), ("RUN down", 3), ("RUN flight", 9),
                        ("RUN R contact", 11), ("RUN loop boundary", 21)):
        scene.timeline_markers.new(name, frame=frame)
    validate(rig)
    scene.frame_set(1)
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                space = area.spaces.active
                space.overlay.show_extras = False
                space.region_3d.view_location = (0, -.25, 2.95)
                space.region_3d.view_distance = 10.5
                space.region_3d.view_rotation = point(8, -14, 5).to_track_quat("Z", "Y")
                space.region_3d.view_perspective = "ORTHO"
    bpy.ops.wm.save_as_mainfile(filepath=str(OUTPUT))
    print("SAVED", OUTPUT)


if __name__ == "__main__":
    main()
