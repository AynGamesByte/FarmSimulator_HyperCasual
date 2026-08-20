"""Build a clean, rigid Roblox-style animation set for MIXAMO_ROBLOX_CHAR_V6.

Run inside Blender with MIXAMO_ROBLOX_CHAR_V6_RBX_ANIMATIONS.blend open.
The source character geometry and skin weights are left untouched. Only armature
Actions and the animation preview state are changed.
"""

import math
from pathlib import Path

import bpy
from mathutils import Matrix, Vector


ARMATURE_NAME = "Armature"
PREFIX = "mixamorig:"
FPS = 30

OUTPUT_BLEND = Path(
    r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource\Models"
) / "MIXAMO_ROBLOX_CHAR_V6_RBX_ANIMATIONS.blend"

OUTPUT_FBX = Path(
    r"C:\Users\user\FarmSimulator_HyperCasual\Assets\FarmingIsland\Models\Characters"
) / "MIXAMO_ROBLOX_CHAR_V6_RBX.fbx"

GENERATED_ACTIONS = (
    "RBX_Idle",
    "RBX_Run",
    "RBX_Jump",
    "RBX_Swim",
    "RBX_CutGrass",
    "RBX_ChopTree",
    "RBX_MineStone",
    "RBX_Fishing",
    "RBX_ShakeTree",
)

LEGACY_ACTIONS = ("IDLE", "RUN", "JUMP")


def bn(short_name):
    return PREFIX + short_name


def deg(values):
    return tuple(math.radians(value) for value in values)


def P(rot=None, loc=None, arms=None):
    """Compact pose declaration."""
    return {
        "rot": rot or {},
        "loc": loc or {},
        "arms": arms or {},
    }


def tool_stance(
    *,
    twist=0,
    lean=8,
    side=0,
    crouch=-0.08,
    left_hand,
    right_hand,
    left_hint=(1.45, -0.35, 3.75),
    right_hint=(-1.45, -0.35, 3.45),
):
    return P(
        rot={
            "Hips": (lean * 0.35, twist * 0.45, side),
            "Spine": (lean, twist * 0.35, side * 0.35),
            "Spine1": (lean * 0.35, twist * 0.25, side * 0.2),
            "Spine2": (lean * 0.25, twist * 0.15, side * 0.15),
            "Neck": (-lean * 0.25, -twist * 0.12, -side * 0.1),
            "Head": (-lean * 0.25, -twist * 0.18, -side * 0.2),
            "LeftUpLeg": (10, 0, 8),
            "LeftLeg": (-18, 0, 0),
            "LeftFoot": (6, 0, 0),
            "RightUpLeg": (10, 0, -8),
            "RightLeg": (-18, 0, 0),
            "RightFoot": (6, 0, 0),
        },
        loc={"Hips": (0, crouch, 0)},
        arms={
            "left": {"hand": left_hand, "hint": left_hint},
            "right": {"hand": right_hand, "hint": right_hint},
            "grip": True,
        },
    )


IDLE = [
    (
        1,
        P(
            rot={
                "Spine": (1.5, 0, 0),
                "Spine1": (0.5, 0, 0),
                "LeftArm": (0, 0, -1.5),
                "RightArm": (0, 0, 1.5),
                "LeftForeArm": (-8, 0, 0),
                "RightForeArm": (-8, 0, 0),
            }
        ),
    ),
    (
        16,
        P(
            rot={
                "Hips": (0, -1.5, -0.5),
                "Spine": (2.5, 1.5, 0.5),
                "Spine1": (1, 0.5, 0.2),
                "Head": (-1.5, 2, 0.5),
                "LeftArm": (0, 0, -3),
                "RightArm": (0, 0, 2),
                "LeftForeArm": (-9, 0, 0),
                "RightForeArm": (-7, 0, 0),
            },
            loc={"Hips": (0, 0.035, 0)},
        ),
    ),
    (
        31,
        P(
            rot={
                "Spine": (1, 0, 0),
                "Spine1": (0.5, 0, 0),
                "Head": (0.5, 0, 0),
                "LeftArm": (0, 0, -1),
                "RightArm": (0, 0, 1),
                "LeftForeArm": (-8, 0, 0),
                "RightForeArm": (-8, 0, 0),
            },
            loc={"Hips": (0, 0.065, 0)},
        ),
    ),
    (
        46,
        P(
            rot={
                "Hips": (0, 1.5, 0.5),
                "Spine": (2.5, -1.5, -0.5),
                "Spine1": (1, -0.5, -0.2),
                "Head": (-1.5, -2, -0.5),
                "LeftArm": (0, 0, -2),
                "RightArm": (0, 0, 3),
                "LeftForeArm": (-7, 0, 0),
                "RightForeArm": (-9, 0, 0),
            },
            loc={"Hips": (0, 0.035, 0)},
        ),
    ),
    (61, None),
]
IDLE[-1] = (61, IDLE[0][1])


RUN = [
    (
        1,
        P(
            rot={
                "Hips": (6, -5, 0),
                "Spine": (10, 5, 0),
                "Spine1": (3, 3, 0),
                "Head": (-5, -3, 0),
                "LeftUpLeg": (48, 0, 2),
                "LeftLeg": (-28, 0, 0),
                "LeftFoot": (-6, 0, 0),
                "RightUpLeg": (-38, 0, -2),
                "RightLeg": (-55, 0, 0),
                "RightFoot": (18, 0, 0),
                "LeftArm": (-6, 0, -38),
                "LeftForeArm": (-30, 0, 0),
                "RightArm": (-6, 0, -38),
                "RightForeArm": (-48, 0, 0),
            },
        ),
    ),
    (
        5,
        P(
            rot={
                "Hips": (7, 0, 1.5),
                "Spine": (11, 0, -1),
                "Spine1": (3, 0, 0),
                "Head": (-5, 0, 1),
                "LeftUpLeg": (12, 0, 1),
                "LeftLeg": (-66, 0, 0),
                "LeftFoot": (15, 0, 0),
                "RightUpLeg": (4, 0, -1),
                "RightLeg": (-12, 0, 0),
                "RightFoot": (-4, 0, 0),
                "LeftArm": (-5, 0, -7),
                "LeftForeArm": (-35, 0, 0),
                "RightArm": (-5, 0, -7),
                "RightForeArm": (-38, 0, 0),
            },
            loc={"Hips": (0, 0.13, 0)},
        ),
    ),
    (
        9,
        P(
            rot={
                "Hips": (6, 5, 0),
                "Spine": (10, -5, 0),
                "Spine1": (3, -3, 0),
                "Head": (-5, 3, 0),
                "LeftUpLeg": (-38, 0, 2),
                "LeftLeg": (-55, 0, 0),
                "LeftFoot": (18, 0, 0),
                "RightUpLeg": (48, 0, -2),
                "RightLeg": (-28, 0, 0),
                "RightFoot": (-6, 0, 0),
                "LeftArm": (-6, 0, 38),
                "LeftForeArm": (-48, 0, 0),
                "RightArm": (-6, 0, 38),
                "RightForeArm": (-30, 0, 0),
            },
        ),
    ),
    (
        13,
        P(
            rot={
                "Hips": (7, 0, -1.5),
                "Spine": (11, 0, 1),
                "Spine1": (3, 0, 0),
                "Head": (-5, 0, -1),
                "LeftUpLeg": (4, 0, 1),
                "LeftLeg": (-12, 0, 0),
                "LeftFoot": (-4, 0, 0),
                "RightUpLeg": (12, 0, -1),
                "RightLeg": (-66, 0, 0),
                "RightFoot": (15, 0, 0),
                "LeftArm": (-5, 0, 7),
                "LeftForeArm": (-38, 0, 0),
                "RightArm": (-5, 0, 7),
                "RightForeArm": (-35, 0, 0),
            },
            loc={"Hips": (0, 0.13, 0)},
        ),
    ),
    (17, None),
]
RUN[-1] = (17, RUN[0][1])


JUMP = [
    (1, P(rot={"Spine": (3, 0, 0), "LeftForeArm": (-10, 0, 0), "RightForeArm": (-10, 0, 0)})),
    (
        5,
        P(
            rot={
                "Hips": (10, 0, 0),
                "Spine": (12, 0, 0),
                "LeftUpLeg": (24, 0, 6),
                "LeftLeg": (-58, 0, 0),
                "RightUpLeg": (24, 0, -6),
                "RightLeg": (-58, 0, 0),
            },
            loc={"Hips": (0, -0.34, 0)},
            arms={
                "left": {"hand": (0.75, 0.28, 3.35), "hint": (1.55, 0.1, 3.65)},
                "right": {"hand": (-0.75, 0.28, 3.35), "hint": (-1.55, 0.1, 3.65)},
            },
        ),
    ),
    (
        9,
        P(
            rot={
                "Hips": (-3, 0, 0),
                "Spine": (-3, 0, 0),
                "LeftUpLeg": (-5, 0, 4),
                "LeftLeg": (-8, 0, 0),
                "RightUpLeg": (-5, 0, -4),
                "RightLeg": (-8, 0, 0),
            },
            loc={"Hips": (0, 0.12, 0)},
            arms={
                "left": {"hand": (1.05, -0.18, 5.45), "hint": (1.65, -0.05, 5.08)},
                "right": {"hand": (-1.05, -0.18, 5.45), "hint": (-1.65, -0.05, 5.08)},
            },
        ),
    ),
    (
        14,
        P(
            rot={
                "Hips": (-5, 0, 0),
                "Spine": (-2, 0, 0),
                "Head": (3, 0, 0),
                "LeftUpLeg": (24, 0, 5),
                "LeftLeg": (-42, 0, 0),
                "RightUpLeg": (24, 0, -5),
                "RightLeg": (-42, 0, 0),
            },
            loc={"Hips": (0, 0.38, 0)},
            arms={
                "left": {"hand": (1.2, -0.25, 5.55), "hint": (1.65, -0.05, 5.18)},
                "right": {"hand": (-1.2, -0.25, 5.55), "hint": (-1.65, -0.05, 5.18)},
            },
        ),
    ),
    (
        20,
        P(
            rot={
                "Hips": (4, 0, 0),
                "Spine": (5, 0, 0),
                "LeftUpLeg": (10, 0, 4),
                "LeftLeg": (-26, 0, 0),
                "RightUpLeg": (10, 0, -4),
                "RightLeg": (-26, 0, 0),
            },
            loc={"Hips": (0, 0.08, 0)},
            arms={
                "left": {"hand": (1.15, -0.62, 4.1), "hint": (1.55, -0.15, 4.05)},
                "right": {"hand": (-1.15, -0.62, 4.1), "hint": (-1.55, -0.15, 4.05)},
            },
        ),
    ),
    (
        25,
        P(
            rot={
                "Hips": (12, 0, 0),
                "Spine": (13, 0, 0),
                "LeftUpLeg": (27, 0, 6),
                "LeftLeg": (-60, 0, 0),
                "RightUpLeg": (27, 0, -6),
                "RightLeg": (-60, 0, 0),
            },
            loc={"Hips": (0, -0.28, 0)},
            arms={
                "left": {"hand": (0.7, -0.72, 3.45), "hint": (1.45, -0.2, 3.65)},
                "right": {"hand": (-0.7, -0.72, 3.45), "hint": (-1.45, -0.2, 3.65)},
            },
        ),
    ),
    (31, P(rot={"Spine": (3, 0, 0), "LeftForeArm": (-10, 0, 0), "RightForeArm": (-10, 0, 0)})),
]


SWIM = [
    (
        1,
        P(
            rot={
                "Hips": (5, -3, 0),
                "Spine": (11, 3, 0),
                "Head": (-8, -2, 0),
                "LeftUpLeg": (15, 0, 2),
                "LeftLeg": (-22, 0, 0),
                "RightUpLeg": (-12, 0, -2),
                "RightLeg": (-8, 0, 0),
            },
            arms={
                "left": {"hand": (0.42, -1.25, 4.12), "hint": (1.15, -0.55, 4.35)},
                "right": {"hand": (-1.05, 0.28, 3.6), "hint": (-1.55, 0.15, 3.95)},
            },
        ),
    ),
    (
        11,
        P(
            rot={
                "Hips": (6, 0, 1),
                "Spine": (12, 0, -1),
                "Head": (-8, 0, 1),
                "LeftUpLeg": (-5, 0, 1),
                "LeftLeg": (-8, 0, 0),
                "RightUpLeg": (12, 0, -1),
                "RightLeg": (-24, 0, 0),
            },
            loc={"Hips": (0, 0.055, 0)},
            arms={
                "left": {"hand": (0.95, -0.35, 3.25), "hint": (1.55, -0.25, 3.55)},
                "right": {"hand": (-0.5, -0.65, 4.25), "hint": (-1.2, -0.2, 4.45)},
            },
        ),
    ),
    (
        21,
        P(
            rot={
                "Hips": (5, 3, 0),
                "Spine": (11, -3, 0),
                "Head": (-8, 2, 0),
                "LeftUpLeg": (-12, 0, 2),
                "LeftLeg": (-8, 0, 0),
                "RightUpLeg": (15, 0, -2),
                "RightLeg": (-22, 0, 0),
            },
            arms={
                "left": {"hand": (1.05, 0.28, 3.6), "hint": (1.55, 0.15, 3.95)},
                "right": {"hand": (-0.42, -1.25, 4.12), "hint": (-1.15, -0.55, 4.35)},
            },
        ),
    ),
    (
        31,
        P(
            rot={
                "Hips": (6, 0, -1),
                "Spine": (12, 0, 1),
                "Head": (-8, 0, -1),
                "LeftUpLeg": (12, 0, 1),
                "LeftLeg": (-24, 0, 0),
                "RightUpLeg": (-5, 0, -1),
                "RightLeg": (-8, 0, 0),
            },
            loc={"Hips": (0, 0.055, 0)},
            arms={
                "left": {"hand": (0.5, -0.65, 4.25), "hint": (1.2, -0.2, 4.45)},
                "right": {"hand": (-0.95, -0.35, 3.25), "hint": (-1.55, -0.25, 3.55)},
            },
        ),
    ),
    (41, None),
]
SWIM[-1] = (41, SWIM[0][1])


CUT_GRASS = [
    (1, tool_stance(left_hand=(0.18, -1.0, 3.72), right_hand=(-0.25, -0.95, 3.18))),
    (
        8,
        tool_stance(
            twist=-28,
            lean=6,
            side=-4,
            left_hand=(-0.18, -0.72, 3.9),
            right_hand=(-0.78, -0.65, 3.24),
            left_hint=(1.2, -0.25, 4.05),
            right_hint=(-1.5, -0.15, 3.55),
        ),
    ),
    (
        13,
        tool_stance(
            twist=30,
            lean=13,
            side=5,
            crouch=-0.14,
            left_hand=(0.72, -1.05, 3.28),
            right_hand=(0.02, -1.02, 2.92),
            left_hint=(1.55, -0.25, 3.45),
            right_hint=(-1.25, -0.25, 3.2),
        ),
    ),
    (
        18,
        tool_stance(
            twist=19,
            lean=10,
            side=3,
            crouch=-0.1,
            left_hand=(0.58, -0.95, 3.4),
            right_hand=(-0.02, -0.92, 3.0),
        ),
    ),
    (25, tool_stance(twist=-5, left_hand=(0.12, -0.95, 3.72), right_hand=(-0.32, -0.9, 3.2))),
    (31, None),
]
CUT_GRASS[-1] = (31, CUT_GRASS[0][1])


CHOP_TREE = [
    (1, tool_stance(left_hand=(0.2, -0.92, 3.7), right_hand=(-0.2, -0.9, 3.2))),
    (
        7,
        tool_stance(
            twist=-8,
            lean=-6,
            crouch=0,
            left_hand=(0.58, -0.32, 5.38),
            right_hand=(0.2, -0.32, 4.87),
            left_hint=(1.62, -0.05, 5.08),
            right_hint=(-1.18, -0.02, 4.88),
        ),
    ),
    (
        11,
        tool_stance(
            twist=-5,
            lean=-9,
            crouch=0.03,
            left_hand=(0.56, -0.38, 5.48),
            right_hand=(0.2, -0.34, 4.97),
            left_hint=(1.62, 0.0, 5.13),
            right_hint=(-1.18, 0.0, 4.93),
        ),
    ),
    (
        15,
        tool_stance(
            twist=4,
            lean=22,
            crouch=-0.2,
            left_hand=(0.22, -1.08, 3.25),
            right_hand=(-0.16, -1.04, 2.78),
            left_hint=(1.38, -0.4, 3.5),
            right_hint=(-1.35, -0.35, 3.1),
        ),
    ),
    (
        19,
        tool_stance(
            twist=3,
            lean=16,
            crouch=-0.14,
            left_hand=(0.22, -1.0, 3.42),
            right_hand=(-0.16, -0.98, 2.95),
        ),
    ),
    (27, tool_stance(left_hand=(0.2, -0.92, 3.7), right_hand=(-0.2, -0.9, 3.2))),
]


MINE_STONE = [
    (1, tool_stance(left_hand=(0.2, -0.9, 3.7), right_hand=(-0.22, -0.88, 3.18))),
    (
        8,
        tool_stance(
            twist=-24,
            lean=-3,
            side=-4,
            crouch=-0.03,
            left_hand=(-0.08, -0.32, 5.35),
            right_hand=(-0.72, -0.3, 4.67),
            left_hint=(1.35, 0.0, 5.08),
            right_hint=(-1.55, 0.05, 4.72),
        ),
    ),
    (
        12,
        tool_stance(
            twist=-16,
            lean=-7,
            side=-2,
            crouch=0.02,
            left_hand=(0.05, -0.35, 5.45),
            right_hand=(-0.58, -0.3, 4.76),
            left_hint=(1.4, 0.0, 5.12),
            right_hint=(-1.5, 0.05, 4.78),
        ),
    ),
    (
        16,
        tool_stance(
            twist=18,
            lean=26,
            side=4,
            crouch=-0.24,
            left_hand=(0.45, -1.08, 3.05),
            right_hand=(-0.06, -1.05, 2.62),
            left_hint=(1.48, -0.4, 3.3),
            right_hint=(-1.25, -0.4, 2.98),
        ),
    ),
    (
        20,
        tool_stance(
            twist=12,
            lean=18,
            side=2,
            crouch=-0.16,
            left_hand=(0.38, -1.0, 3.23),
            right_hand=(-0.1, -0.98, 2.82),
        ),
    ),
    (28, tool_stance(left_hand=(0.2, -0.9, 3.7), right_hand=(-0.22, -0.88, 3.18))),
]


FISHING = [
    (1, tool_stance(lean=3, crouch=0, left_hand=(0.25, -0.85, 3.8), right_hand=(-0.2, -0.82, 3.35))),
    (
        10,
        tool_stance(
            twist=-20,
            lean=-4,
            crouch=0,
            left_hand=(-0.02, -0.28, 5.25),
            right_hand=(-0.58, -0.25, 4.7),
            left_hint=(1.35, 0.02, 4.98),
            right_hint=(-1.5, 0.05, 4.72),
        ),
    ),
    (
        16,
        tool_stance(
            twist=5,
            lean=2,
            crouch=0.02,
            left_hand=(0.2, -0.7, 5.02),
            right_hand=(-0.2, -0.62, 4.48),
            left_hint=(1.38, -0.18, 4.86),
            right_hint=(-1.38, -0.12, 4.58),
        ),
    ),
    (
        22,
        tool_stance(
            twist=4,
            lean=9,
            crouch=-0.04,
            left_hand=(0.28, -1.08, 4.03),
            right_hand=(-0.18, -1.02, 3.55),
        ),
    ),
    (38, tool_stance(lean=5, crouch=0, left_hand=(0.26, -0.92, 3.92), right_hand=(-0.18, -0.88, 3.48))),
    (
        55,
        tool_stance(
            lean=-8,
            side=-2,
            crouch=0.04,
            left_hand=(0.18, -0.52, 4.12),
            right_hand=(-0.18, -0.5, 3.65),
            left_hint=(1.42, -0.1, 4.15),
            right_hint=(-1.42, -0.1, 3.82),
        ),
    ),
    (68, tool_stance(lean=4, crouch=0, left_hand=(0.24, -0.88, 3.96), right_hand=(-0.18, -0.84, 3.5))),
    (81, tool_stance(lean=3, crouch=0, left_hand=(0.25, -0.85, 3.8), right_hand=(-0.2, -0.82, 3.35))),
]


def shake_pose(twist, side, frame_bias=0):
    return P(
        rot={
            "Hips": (4, twist * 0.55, side),
            "Spine": (7, twist, side * 0.5),
            "Spine1": (2, twist * 0.45, side * 0.3),
            "Spine2": (1, twist * 0.25, side * 0.2),
            "Head": (-4, -twist * 0.55, -side * 0.6),
            "LeftUpLeg": (9, 0, 10),
            "LeftLeg": (-19, 0, 0),
            "RightUpLeg": (9, 0, -10),
            "RightLeg": (-19, 0, 0),
        },
        loc={"Hips": (side * 0.012, -0.1 + abs(side) * 0.004, 0)},
        arms={
            "left": {"hand": (0.34, -1.14, 3.82), "hint": (1.42, -0.38, 3.95)},
            "right": {"hand": (-0.34, -1.14, 3.82), "hint": (-1.42, -0.38, 3.95)},
        },
    )


SHAKE_TREE = [
    (1, shake_pose(0, 0)),
    (6, shake_pose(-19, -5)),
    (12, shake_pose(19, 5)),
    (18, shake_pose(-21, -6)),
    (24, shake_pose(21, 6)),
    (30, shake_pose(-17, -4)),
    (36, shake_pose(0, 0)),
]


ACTION_SPECS = (
    ("RBX_Idle", 1, 61, True, IDLE),
    ("RBX_Run", 1, 17, True, RUN),
    ("RBX_Jump", 1, 31, False, JUMP),
    ("RBX_Swim", 1, 41, True, SWIM),
    ("RBX_CutGrass", 1, 31, True, CUT_GRASS),
    ("RBX_ChopTree", 1, 27, False, CHOP_TREE),
    ("RBX_MineStone", 1, 28, False, MINE_STONE),
    ("RBX_Fishing", 1, 81, False, FISHING),
    ("RBX_ShakeTree", 1, 36, True, SHAKE_TREE),
)


def reset_pose(armature):
    for pose_bone in armature.pose.bones:
        pose_bone.rotation_mode = "XYZ"
        pose_bone.location = (0, 0, 0)
        pose_bone.rotation_euler = (0, 0, 0)
        pose_bone.scale = (1, 1, 1)


def aim_bone(pose_bone, target):
    """Rotate a pose bone toward a target in armature space, preserving its roll."""
    target = Vector(target)
    head = pose_bone.head.copy()
    current_direction = pose_bone.tail - head
    target_direction = target - head
    if current_direction.length < 1e-6 or target_direction.length < 1e-6:
        return

    delta = current_direction.normalized().rotation_difference(target_direction.normalized())
    new_rotation = delta.to_matrix() @ pose_bone.matrix.to_3x3()
    pose_bone.matrix = Matrix.Translation(head) @ new_rotation.to_4x4()


def solve_arm(armature, side, hand_target, elbow_hint):
    upper = armature.pose.bones[bn(side + "Arm")]
    forearm = armature.pose.bones[bn(side + "ForeArm")]

    shoulder = upper.head.copy()
    target = Vector(hand_target)
    hint = Vector(elbow_hint)
    length_upper = upper.length
    length_forearm = forearm.length

    direction = target - shoulder
    distance = direction.length
    if distance < 1e-6:
        return

    direction.normalize()
    min_reach = abs(length_upper - length_forearm) + 1e-4
    max_reach = length_upper + length_forearm - 1e-4
    clamped_distance = max(min_reach, min(max_reach, distance))
    reachable_target = shoulder + direction * clamped_distance

    hint_direction = hint - shoulder
    perpendicular = hint_direction - direction * hint_direction.dot(direction)
    if perpendicular.length < 1e-5:
        perpendicular = direction.cross(Vector((0, 0, 1)))
    if perpendicular.length < 1e-5:
        perpendicular = direction.cross(Vector((1, 0, 0)))
    perpendicular.normalize()

    along = (
        length_upper * length_upper
        - length_forearm * length_forearm
        + clamped_distance * clamped_distance
    ) / (2.0 * clamped_distance)
    height_sq = max(0.0, length_upper * length_upper - along * along)
    elbow = shoulder + direction * along + perpendicular * math.sqrt(height_sq)

    aim_bone(upper, elbow)
    bpy.context.view_layer.update()
    aim_bone(forearm, reachable_target)
    bpy.context.view_layer.update()


def orient_grip_hands(armature, left_target, right_target):
    left = armature.pose.bones[bn("LeftHand")]
    right = armature.pose.bones[bn("RightHand")]
    handle = Vector(left_target) - Vector(right_target)
    if handle.length < 1e-6:
        return
    handle.normalize()
    aim_bone(left, left.head + handle * left.length)
    bpy.context.view_layer.update()
    aim_bone(right, right.head - handle * right.length)
    bpy.context.view_layer.update()


def apply_pose(armature, pose):
    reset_pose(armature)

    for short_name, values in pose.get("loc", {}).items():
        armature.pose.bones[bn(short_name)].location = values

    for short_name, values in pose.get("rot", {}).items():
        pose_bone = armature.pose.bones[bn(short_name)]
        pose_bone.rotation_mode = "XYZ"
        pose_bone.rotation_euler = deg(values)

    bpy.context.view_layer.update()

    arms = pose.get("arms", {})
    for side_key, side_name in (("left", "Left"), ("right", "Right")):
        settings = arms.get(side_key)
        if settings:
            solve_arm(
                armature,
                side_name,
                settings["hand"],
                settings["hint"],
            )

    if arms.get("grip") and arms.get("left") and arms.get("right"):
        orient_grip_hands(
            armature,
            arms["left"]["hand"],
            arms["right"]["hand"],
        )


def key_pose(armature, frame):
    for pose_bone in armature.pose.bones:
        group = pose_bone.name
        pose_bone.keyframe_insert("location", frame=frame, group=group)
        pose_bone.keyframe_insert("rotation_euler", frame=frame, group=group)
        pose_bone.keyframe_insert("scale", frame=frame, group=group)


def iter_fcurves(action):
    for layer in action.layers:
        for strip in layer.strips:
            for channelbag in strip.channelbags:
                yield from channelbag.fcurves


def tune_curves(action, interpolation="BEZIER"):
    for fcurve in iter_fcurves(action):
        for keyframe in fcurve.keyframe_points:
            keyframe.interpolation = interpolation
            if interpolation == "BEZIER":
                keyframe.handle_left_type = "AUTO_CLAMPED"
                keyframe.handle_right_type = "AUTO_CLAMPED"


def remove_nla_tracks(animation_data):
    for track in list(animation_data.nla_tracks):
        animation_data.nla_tracks.remove(track)


def build_action(armature, name, start, end, loop, poses):
    existing = bpy.data.actions.get(name)
    if existing is not None:
        bpy.data.actions.remove(existing)

    action = bpy.data.actions.new(name=name)
    action.use_fake_user = True
    action["unity_clip_start"] = start
    action["unity_clip_end"] = end
    action["unity_loop"] = loop
    action["style"] = "Rigid Roblox / hypercasual"

    armature.animation_data.action = action
    for frame, pose in poses:
        apply_pose(armature, pose)
        key_pose(armature, frame)

    if hasattr(action, "use_frame_range"):
        action.use_frame_range = True
        action.frame_start = start
        action.frame_end = end

    tune_curves(action, "BEZIER")
    return action


def export_fbx(armature):
    OUTPUT_FBX.parent.mkdir(parents=True, exist_ok=True)

    bpy.ops.object.mode_set(mode="OBJECT") if bpy.context.object and bpy.context.object.mode != "OBJECT" else None
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    for obj in bpy.context.scene.objects:
        if obj.type == "MESH" and (
            obj.parent == armature
            or any(mod.type == "ARMATURE" and mod.object == armature for mod in obj.modifiers)
        ):
            obj.select_set(True)
    bpy.context.view_layer.objects.active = armature

    bpy.ops.export_scene.fbx(
        filepath=str(OUTPUT_FBX),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        path_mode="AUTO",
        embed_textures=False,
    )


def main():
    scene = bpy.context.scene
    scene.render.fps = FPS

    armature = bpy.data.objects.get(ARMATURE_NAME)
    if armature is None or armature.type != "ARMATURE":
        raise RuntimeError(f"Armature '{ARMATURE_NAME}' was not found")

    if armature.animation_data is None:
        armature.animation_data_create()

    armature.animation_data.action = None
    remove_nla_tracks(armature.animation_data)

    # The three old Mixamo-derived clips remain safe in the original .blend.
    # Removing them here prevents accidental export alongside the new set.
    for name in LEGACY_ACTIONS:
        action = bpy.data.actions.get(name)
        if action is not None:
            bpy.data.actions.remove(action)

    created = []
    for spec in ACTION_SPECS:
        created.append(build_action(armature, *spec))

    idle = bpy.data.actions["RBX_Idle"]
    armature.animation_data.action = idle
    scene.frame_start = 1
    scene.frame_end = 61
    scene.frame_set(1)
    apply_pose(armature, IDLE[0][1])

    bpy.ops.wm.save_as_mainfile(filepath=str(OUTPUT_BLEND))
    export_fbx(armature)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUTPUT_BLEND))

    print("Created actions:", ", ".join(action.name for action in created))
    print("Blend:", OUTPUT_BLEND)
    print("FBX:", OUTPUT_FBX)


if __name__ == "__main__":
    main()
