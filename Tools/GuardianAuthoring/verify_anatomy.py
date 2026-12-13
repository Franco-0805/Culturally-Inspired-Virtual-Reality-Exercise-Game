"""Read-only Blender pose checks for the authored ShaolinGuardian.

Run in a separate/background Blender process with the .blend already loaded:
  blender -b output/ShaolinGuardian.blend --python verify_anatomy.py -- \
      --output /private/tmp/guardian-anatomy.json

The blend is never saved. All bones are sampled at integer frames by default;
evaluated skin/clothing geometry is sampled only at choreography landmarks.
PASS means the listed numerical checks passed, NOT that movement is natural,
anatomically certified, free of self-intersection, or verified in Unity/VR.
"""

import argparse
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector


LANDMARKS = {
    "Guard": (0, .25, .5, .75, 1),
    "Run": (0, .125, .25, .375, .5, .625, .75, .875, 1),
    "Salute": (0, .22, .48, .72, 1),
    "Mountain": (0, .25, .34, .45, .5, .72, 1),
    "Wind": (0, .25, .34, .45, .5, .72, 1),
    "Awakened": (0, .25, .34, .45, .5, .72, 1),
    "Recoil": (0, .24, 1),
    "Fall": (0, .19, .39, .60, 1),
    "Rise": (0, .18, .31, .45, .59, .81, 1),
}


def arguments():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=Path(__file__).resolve().parent / "output/guardian-anatomy.json")
    parser.add_argument("--rig", default="ShaolinGuardian")
    parser.add_argument("--action-prefix", default="SG_")
    parser.add_argument("--actions", help="Optional comma-separated exact action names; default: all matching the prefix")
    parser.add_argument("--loop-actions", default="SG_Guard,SG_Run")
    parser.add_argument("--frame-step", type=float, default=1.0)
    parser.add_argument("--position-tolerance", type=float, default=.0002, help="Rig-space Blender units")
    parser.add_argument("--length-relative-tolerance", type=float, default=.0002)
    parser.add_argument("--continuity-position-tolerance", type=float, default=.002)
    parser.add_argument("--continuity-angle-tolerance", type=float, default=.75, help="Degrees")
    parser.add_argument("--ground-z", type=float, default=0.0, help="World-space Blender units")
    parser.add_argument("--ground-warning-depth", type=float, default=.02)
    parser.add_argument("--skip-mesh", action="store_true")
    parser.add_argument("--fail-on-error", action="store_true")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    if not math.isfinite(args.frame_step) or args.frame_step <= 0:
        parser.error("--frame-step must be finite and positive")
    for key, value in vars(args).items():
        if "tolerance" in key and (not math.isfinite(value) or value <= 0):
            parser.error("--" + key.replace("_", "-") + " must be finite and positive")
    return args


def set_frame(scene, value):
    whole = math.floor(value)
    scene.frame_set(whole, subframe=value - whole)
    bpy.context.view_layer.update()


def select_action(rig, action):
    rig.animation_data.action = action
    # Blender 4.4+ layered actions can have slots; each authored clip uses one.
    slots = getattr(action, "slots", ())
    if slots and hasattr(rig.animation_data, "action_slot"):
        rig.animation_data.action_slot = slots[0]


def sampled_frames(start, end, step):
    count = math.floor((end - start) / step)
    values = [start + index * step for index in range(count + 1)]
    if not values or abs(values[-1] - end) > 1e-7:
        values.append(end)
    return values


def finite_vector(vector):
    return all(math.isfinite(float(value)) for value in vector)


def quaternion_angle(a, b):
    dot = abs(a.normalized().dot(b.normalized()))
    return math.degrees(2 * math.acos(max(-1.0, min(1.0, dot))))


def angle(a, b):
    if not finite_vector(a) or not finite_vector(b) or min(a.length, b.length) < 1e-9:
        return None
    return math.degrees(a.angle(b))


def update_max(record, key, value, frame):
    if value is not None and math.isfinite(value) and value > record[key]["value"]:
        record[key] = {"value": float(value), "frame": float(frame)}


def new_max():
    return {"value": 0.0, "frame": None}


def update_range(record, value, frame):
    if value is None or not math.isfinite(value):
        record["invalid_sample_count"] += 1
        return
    if record["min_deg"] is None or value < record["min_deg"]:
        record["min_deg"], record["min_frame"] = float(value), float(frame)
    if record["max_deg"] is None or value > record["max_deg"]:
        record["max_deg"], record["max_frame"] = float(value), float(frame)


def new_range():
    return {"min_deg": None, "max_deg": None, "min_frame": None, "max_frame": None, "invalid_sample_count": 0}


def snapshot(rig):
    return {bone.name: {"head": bone.head.copy(), "tail": bone.tail.copy(),
                        "rotation": bone.matrix.to_quaternion(), "scale": bone.matrix.to_scale()}
            for bone in rig.pose.bones}


def compare_poses(first, last, args):
    rows = []
    for name in first:
        a, b = first[name], last[name]
        rows.append({"bone": name, "head_distance": float((a["head"] - b["head"]).length),
                     "tail_distance": float((a["tail"] - b["tail"]).length),
                     "rotation_deg": quaternion_angle(a["rotation"], b["rotation"]),
                     "scale_distance": float((a["scale"] - b["scale"]).length)})
    maximum_position = max((max(row["head_distance"], row["tail_distance"]) for row in rows), default=0)
    maximum_rotation = max((row["rotation_deg"] for row in rows), default=0)
    maximum_scale = max((row["scale_distance"] for row in rows), default=0)
    rows.sort(key=lambda row: max(row["head_distance"], row["tail_distance"]) / args.continuity_position_tolerance
              + row["rotation_deg"] / args.continuity_angle_tolerance, reverse=True)
    return {"max_position_distance": maximum_position, "max_rotation_deg": maximum_rotation,
            "max_scale_distance": maximum_scale,
            "within_tolerance": maximum_position <= args.continuity_position_tolerance
            and maximum_rotation <= args.continuity_angle_tolerance and maximum_scale <= .001,
            "largest_differences": rows[:10]}


def arm_angles(rig, side):
    names = ["UpperArm." + side, "Forearm." + side, "Hand." + side, "Finger3_1." + side]
    if not all(name in rig.pose.bones for name in names):
        return None
    upper, forearm, hand, middle = [rig.pose.bones[name] for name in names]
    internal = angle(upper.head - forearm.head, hand.head - forearm.head)
    wrist = angle(hand.head - forearm.head, middle.head - hand.head)
    local = hand.matrix_basis.to_quaternion().normalized()
    # This is a rig-local Y-axis twist diagnostic, not measured anatomical pronation.
    denominator = math.hypot(local.w, local.y)
    twist = None if denominator < 1e-9 else (math.degrees(2 * math.atan2(local.y, local.w)) + 180) % 360 - 180
    return {"elbow_flexion": None if internal is None else 180 - internal,
            "wrist_bend": wrist, "wrist_local_y_twist": twist}


def guardian_meshes(rig):
    result = []
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH":
            continue
        ancestor = obj.parent
        descendant = False
        while ancestor:
            if ancestor == rig:
                descendant = True
                break
            ancestor = ancestor.parent
        skinned = any(mod.type == "ARMATURE" and mod.object == rig for mod in obj.modifiers)
        if descendant or skinned:
            result.append(obj)
    return sorted(result, key=lambda obj: obj.name)


def mesh_category(obj):
    code = obj.get("material_code")
    if code is not None:
        return "skin" if float(code) < 100 else "clothing"
    return "mixed_or_unclassified"


def ground_sample(meshes, args):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    rows = []
    for obj in meshes:
        evaluated = obj.evaluated_get(depsgraph)
        mesh = evaluated.to_mesh()
        try:
            if not mesh or not mesh.vertices:
                continue
            # Exact min over evaluated vertices, including armature/modifiers.
            # foreach_get avoids millions of Python Vector multiplications.
            positions = np.empty(len(mesh.vertices) * 3, dtype=np.float64)
            mesh.vertices.foreach_get("co", positions)
            positions = positions.reshape((-1, 3))
            matrix = evaluated.matrix_world
            heights = positions @ np.array(matrix[2][:3]) + matrix[2][3]
            finite = bool(np.isfinite(heights).all())
            index = int(np.argmin(heights)) if finite else None
            point = matrix @ Vector(positions[index]) if index is not None else None
            rows.append({"object": obj.name, "category": mesh_category(obj), "vertex_count": len(mesh.vertices),
                         "finite": finite, "min_world_z": float(heights[index]) if finite else None,
                         "clearance": float(heights[index] - args.ground_z) if finite else None,
                         "lowest_world_point": list(point) if point is not None else None})
        finally:
            evaluated.to_mesh_clear()
    groups = {}
    for category in ("all", "skin", "clothing", "mixed_or_unclassified"):
        candidates = [row for row in rows if row["finite"] and (category == "all" or row["category"] == category)]
        groups[category] = min(candidates, key=lambda row: row["min_world_z"]) if candidates else None
    return {"minimum_by_category": groups, "objects": rows}


def inspect_action(rig, action, meshes, args, issues, warnings):
    scene = bpy.context.scene
    select_action(rig, action)
    start, end = map(float, action.frame_range)
    frames = sampled_frames(start, end, args.frame_step)
    per_bone = {bone.name: {"parent": bone.parent.name if bone.parent else None,
                            "rest_length": float(bone.length), "max_nonroot_local_location": new_max(),
                            "max_length_error": new_max(), "max_relative_length_error": new_max(),
                            "max_attachment_error": new_max(), "invalid_sample_count": 0}
                for bone in rig.data.bones}
    arms = {side: {key: new_range() for key in ("elbow_flexion", "wrist_bend", "wrist_local_y_twist")}
            for side in ("L", "R")}
    first = last = None
    for index, frame in enumerate(frames):
        set_frame(scene, frame)
        for bone in rig.pose.bones:
            row = per_bone[bone.name]
            if not all(finite_vector(value) for value in (bone.location, bone.head, bone.tail, bone.matrix.to_quaternion())):
                row["invalid_sample_count"] += 1
                continue
            length_error = abs((bone.tail - bone.head).length - row["rest_length"])
            update_max(row, "max_length_error", length_error, frame)
            update_max(row, "max_relative_length_error", length_error / max(row["rest_length"], 1e-9), frame)
            if bone.parent:
                update_max(row, "max_nonroot_local_location", bone.location.length, frame)
                expected_head = bone.parent.matrix @ (bone.parent.bone.matrix_local.inverted() @ bone.bone.head_local)
                update_max(row, "max_attachment_error", (bone.head - expected_head).length, frame)
        for side in arms:
            values = arm_angles(rig, side)
            for key in arms[side]:
                update_range(arms[side][key], values[key] if values else None, frame)
        if index == 0:
            first = snapshot(rig)
        if index == len(frames) - 1:
            last = snapshot(rig)
    for name, row in per_bone.items():
        failed = []
        if row["invalid_sample_count"]:
            failed.append("nonfinite_pose")
        for key in ("max_nonroot_local_location", "max_attachment_error"):
            if row[key]["value"] > args.position_tolerance:
                failed.append(key)
        if row["max_length_error"]["value"] > args.position_tolerance and row["max_relative_length_error"]["value"] > args.length_relative_tolerance:
            failed.append("bone_length_changed")
        if failed:
            issues.append({"action": action.name, "bone": name, "checks": failed})
    for side, ranges in arms.items():
        if any(value["invalid_sample_count"] for value in ranges.values()):
            issues.append({"action": action.name, "side": side, "checks": ["missing_or_degenerate_joint_sample"]})
    endpoint = compare_poses(first, last, args)
    endpoint["expected_loop"] = action.name in set(args.loop_actions.split(","))
    if endpoint["expected_loop"] and not endpoint["within_tolerance"]:
        issues.append({"action": action.name, "checks": ["loop_endpoint_discontinuity"]})
    ground = []
    if not args.skip_mesh:
        short_name = action.name.removeprefix(args.action_prefix)
        for phase in LANDMARKS.get(short_name, (0, .25, .5, .75, 1)):
            frame = start + phase * (end - start)
            set_frame(scene, frame)
            sample = ground_sample(meshes, args)
            sample.update({"phase": phase, "frame": frame})
            ground.append(sample)
            worst = sample["minimum_by_category"]["all"]
            if worst and worst["clearance"] < -args.ground_warning_depth:
                warnings.append({"action": action.name, "frame": frame, "check": "mesh_below_ground",
                                 "object": worst["object"], "clearance": worst["clearance"]})
            if any(not row["finite"] for row in sample["objects"]):
                issues.append({"action": action.name, "frame": frame, "checks": ["nonfinite_evaluated_mesh"]})
    return {"frame_range": [start, end], "skeleton_samples": len(frames), "bones": per_bone,
            "joint_angle_ranges": arms, "start_to_end": endpoint, "ground_landmarks": ground}, first, last


def main():
    args = arguments()
    rig = bpy.data.objects.get(args.rig)
    if rig is None or rig.type != "ARMATURE":
        raise RuntimeError("Expected armature: " + args.rig)
    names = set(args.actions.split(",")) if args.actions else None
    actions = sorted((action for action in bpy.data.actions
                      if (action.name in names if names else action.name.startswith(args.action_prefix))),
                     key=lambda action: action.name)
    if not actions:
        raise RuntimeError("No matching guardian actions")
    if names and names.difference(action.name for action in actions):
        raise RuntimeError("Missing requested actions: " + ", ".join(sorted(names.difference(action.name for action in actions))))
    scene = bpy.context.scene
    had_animation_data = rig.animation_data is not None
    rig.animation_data_create()
    data = rig.animation_data
    saved_action, saved_slot = data.action, getattr(data, "action_slot", None)
    saved_nla, saved_pose = data.use_nla, rig.data.pose_position
    saved_frame = scene.frame_current + scene.frame_subframe
    saved_basis = {bone.name: bone.matrix_basis.copy() for bone in rig.pose.bones}
    report = {"schema_version": 1, "source_blend": bpy.data.filepath, "blender_version": bpy.app.version_string,
              "rig": rig.name, "rig_bone_count": len(rig.data.bones), "coordinate_units": "Blender units; skeleton in rig space, ground in world space",
              "meters_per_blender_unit": scene.unit_settings.scale_length,
              "skeleton_frame_step": args.frame_step, "mesh_sampling_enabled": not args.skip_mesh,
              "limits": {key: value for key, value in vars(args).items() if "tolerance" in key or "ground" in key},
              "limitations": ["Numerical checks do not certify visual naturalness or human joint safety.",
                              "Elbow flexion is 0 degrees when straight; wrist bend uses wrist-to-middle-metacarpal direction.",
                              "Wrist local Y twist is a rig diagnostic, not anatomical pronation. Angle ranges are descriptive, not pass/fail limits.",
                              "Only designated loops must match their own endpoints. Fall and Rise intentionally have different endpoints.",
                              "Continuity checks compare poses, not velocity or acceleration. Mesh ground samples are sparse, not swept collision or self-intersection tests.",
                              "Unity retargeting, exported mesh, real-time collisions and headset appearance require separate verification."],
              "actions": {}, "issues": [], "warnings": []}
    endpoints = {}
    try:
        data.use_nla = False
        rig.data.pose_position = "POSE"
        meshes = guardian_meshes(rig)
        report["sampled_meshes"] = [obj.name for obj in meshes]
        if not args.skip_mesh and not meshes:
            report["issues"].append({"checks": ["no_guardian_meshes_found"]})
        for action in actions:
            result, first, last = inspect_action(rig, action, meshes, args, report["issues"], report["warnings"])
            report["actions"][action.name] = result
            endpoints[action.name] = (first, last)
            print("ANATOMY_CHECKED", action.name, result["skeleton_samples"], "frames", flush=True)
        fall, rise = args.action_prefix + "Fall", args.action_prefix + "Rise"
        if fall in endpoints and rise in endpoints:
            transition = compare_poses(endpoints[fall][1], endpoints[rise][0], args)
            report["fall_end_to_rise_start"] = transition
            if not transition["within_tolerance"]:
                report["issues"].append({"checks": ["fall_to_rise_discontinuity"]})
        else:
            report["fall_end_to_rise_start"] = {"status": "NOT_CHECKED", "reason": "Both Fall and Rise must be included"}
            report["warnings"].append({"check": "fall_to_rise_not_checked"})
    finally:
        data.action = saved_action
        if saved_action is not None and saved_slot is not None and hasattr(data, "action_slot"):
            data.action_slot = saved_slot
        data.use_nla = saved_nla
        rig.data.pose_position = saved_pose
        if saved_action is None:
            for bone in rig.pose.bones:
                bone.matrix_basis = saved_basis[bone.name]
        set_frame(scene, saved_frame)
        if not had_animation_data:
            rig.animation_data_clear()
    report["technical_status"] = "FAIL" if report["issues"] else "PASS_WITH_WARNINGS" if report["warnings"] else "PASS"
    report["visual_naturalness"] = "NOT_ASSESSED"
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, indent=2, ensure_ascii=False, allow_nan=False) + "\n", encoding="utf-8")
    print("ANATOMY_REPORT", args.output, report["technical_status"], "issues", len(report["issues"]), "warnings", len(report["warnings"]), flush=True)
    if args.fail_on_error and report["issues"]:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
