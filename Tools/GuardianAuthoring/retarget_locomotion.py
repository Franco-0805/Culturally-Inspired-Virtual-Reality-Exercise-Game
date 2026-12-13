"""Bake Starter Assets locomotion onto the authored 49-bone guardian.

Run AFTER build_guardian.py and animate_guardian.py and BEFORE export_guardian.py.
This changes only SG_Run / SG_Walk actions, never the armature rest/bind pose.
It uses anatomical joint directions and palm landmarks rather than copying Euler
angles between the FBX's different bone axes. The result remains a Legacy clip.

From an existing Blender session:
    exec(compile(open(path).read(), path, 'exec'))
Or independently (saving is opt-in):
    blender --background --factory-startup --python retarget_locomotion.py -- \
        --input /path/to/guardian.blend --output /private/tmp/retargeted.blend \
        --report /private/tmp/retarget-report.json

No source FBX or main .blend is written by default. Set
GUARDIAN_RETARGET_NO_AUTORUN=True before exec to import the functions only.
"""
import argparse
import json
import math
import statistics
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

ROOT = Path(__file__).resolve().parents[2] if '__file__' in globals() else Path(
    '/Users/wangyuechen/Documents/UM Y3S2/vr_game/My_project_PICO')
SOURCE = ROOT / 'Assets/Starter Assets/Runtime/ThirdPersonController/Character'
UP = Vector((0, 0, 1))
FORWARD = Vector((0, -1, 0))


def _matrix_error(a, b):
    return max(abs(a[r][c] - b[r][c]) for r in range(4) for c in range(4))


def _frame(direction, normal):
    """Right-handed anatomical frame with longitudinal axis Y."""
    y = direction.normalized()
    z = normal - y * normal.dot(y)
    if z.length < 1e-6:
        z = UP - y * y.z
    if z.length < 1e-6:
        z = Vector((1, 0, 0)) - y * y.x
    z.normalize()
    return Matrix((y.cross(z).normalized(), y, z)).transposed().to_quaternion()


def _snapshot(rig, bind=False):
    result = {}
    for bone in rig.data.bones:
        pb = rig.pose.bones[bone.name]
        matrix = rig.matrix_world @ (bone.matrix_local if bind else pb.matrix)
        result[bone.name] = {
            'p': matrix.translation.copy(), 'q': matrix.to_quaternion(),
            'tail': rig.matrix_world @ (bone.tail_local if bind else pb.tail),
        }
    return result


def _import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(path), use_anim=True,
                             automatic_bone_orientation=False)
    created = set(bpy.data.objects) - before
    rigs = [o for o in created if o.type == 'ARMATURE']
    if len(rigs) != 1:
        raise RuntimeError('Expected one armature in ' + str(path))
    return rigs[0]


def _source_samples(name, target_fps):
    """Import privately, sample, and remove every temporary imported object."""
    scene = bpy.context.scene
    before_objects = set(bpy.data.objects)
    before_actions = set(bpy.data.actions)
    before_meshes = set(bpy.data.meshes)
    before_armatures = set(bpy.data.armatures)
    old_fps, old_base = scene.render.fps, scene.render.fps_base
    old_frame, old_subframe = scene.frame_current, scene.frame_subframe
    try:
        neutral_rig = _import_fbx(SOURCE / 'Models/Armature.fbx')
        neutral = _snapshot(neutral_rig, bind=True)
        source = _import_fbx(SOURCE / ('Animations/Locomotion--' + name + '.anim.fbx'))
        action = source.animation_data.action
        start, end = action.frame_range
        source_fps = scene.render.fps / scene.render.fps_base
        seconds = (end - start) / source_fps
        count = round(seconds * target_fps)
        samples = []
        for i in range(count + 1):
            frame = start + (end - start) * i / count
            scene.frame_set(math.floor(frame), subframe=frame % 1)
            bpy.context.view_layer.update()
            samples.append(_snapshot(source))
        return neutral, samples, seconds, {'path': str(SOURCE / (
            'Animations/Locomotion--' + name + '.anim.fbx')),
            'fps': source_fps, 'frames': [float(start), float(end)]}
    finally:
        for obj in set(bpy.data.objects) - before_objects:
            bpy.data.objects.remove(obj, do_unlink=True)
        for action in set(bpy.data.actions) - before_actions:
            bpy.data.actions.remove(action)
        for mesh in set(bpy.data.meshes) - before_meshes:
            if mesh.users == 0:
                bpy.data.meshes.remove(mesh)
        for armature in set(bpy.data.armatures) - before_armatures:
            if armature.users == 0:
                bpy.data.armatures.remove(armature)
        scene.render.fps, scene.render.fps_base = old_fps, old_base
        scene.frame_set(old_frame, subframe=old_subframe)


def _palm(points, side, guardian=False):
    prefix = side + '_' if not guardian else ''
    suffix = '.' + side if guardian else ''
    hand = points['Hand' + suffix]['p'] if guardian else points[prefix + 'Hand']['p']
    names = ['Finger3_1', 'Finger2_1', 'Finger5_1'] if guardian else [
        'MiddleProximal', 'IndexProximal', 'PinkyProximal']
    middle, index, pinky = [points[n + suffix]['p'] if guardian else
                            points[prefix + n]['p'] for n in names]
    longitudinal = (middle - hand).normalized()
    normal = longitudinal.cross(index - pinky).normalized()
    # Same anatomical convention on both skeletons, even for mirrored FBX axes.
    normal *= 1 if side in ('L', 'Left') else -1
    return longitudinal, normal


def _sole_points(rig, side):
    """Use the actual authored shoe, represented in its rigid foot's bind space."""
    points = []
    inverse = rig.matrix_world.inverted()
    old_pose = rig.data.pose_position
    rig.data.pose_position = 'REST'
    bpy.context.view_layer.update()
    try:
        depsgraph = bpy.context.evaluated_depsgraph_get()
        for obj in bpy.data.objects:
            if obj.type != 'MESH' or obj.parent != rig:
                continue
            if 'shoe' not in obj.name.lower() or not obj.name.endswith(side):
                continue
            evaluated = obj.evaluated_get(depsgraph)
            mesh = evaluated.to_mesh()
            points.extend(inverse @ evaluated.matrix_world @ v.co for v in mesh.vertices)
            evaluated.to_mesh_clear()
    finally:
        rig.data.pose_position = old_pose
        bpy.context.view_layer.update()
    if not points:
        ankle = rig.data.bones['Foot.' + side].head_local
        # Conservative shoe dimensions, only for models without separate shoe meshes.
        points = [ankle + Vector((x, y, z)) for x in (-.047, .047)
                  for y in (-.16, .065) for z in (-ankle.z + .006, .025)]
    return points


def _retarget_frame(rig, rest, target_bind, neutral, sample, leg_scale, finger_shapes=None):
    desired = {}
    bones = rig.data.bones

    def child_position(n):
        parent = bones[n].parent.name
        return desired[parent] @ rest[parent].inverted() @ rest[n].translation

    def place(n, rotation, position=None):
        if position is None:
            position = child_position(n)
        desired[n] = Matrix.LocRotScale(position, rotation, Vector((1, 1, 1)))

    def source_delta(n):
        return sample[n]['q'] @ neutral[n]['q'].inverted()

    def fk(n, source_name):
        place(n, source_delta(source_name) @ rest[n].to_quaternion())

    def aim(n, direction, normal, reference_axis=None, reference_normal=None):
        if reference_axis is None:
            reference_axis = bones[n].tail_local - bones[n].head_local
        if reference_normal is None:
            reference_normal = FORWARD
        delta = _frame(direction, normal) @ _frame(reference_axis, reference_normal).inverted()
        place(n, delta @ rest[n].to_quaternion())

    root_position = rest['Hips'].translation + (
        sample['Hips']['p'] - neutral['Hips']['p']) * leg_scale
    # Source running clips are in place; retain lateral weight transfer and bob.
    place('Hips', source_delta('Hips') @ rest['Hips'].to_quaternion(), root_position)
    fk('Spine', 'Spine')
    fk('Chest', 'UpperChest')
    fk('Neck', 'Neck')
    fk('Head', 'Head')
    for side, source_side in [('L', 'Left'), ('R', 'Right')]:
        prefix = source_side + '_'
        fk('Shoulder.' + side, prefix + 'Shoulder')
        for target_names, source_names in [
            (['UpperArm', 'Forearm', 'Hand'], ['UpperArm', 'LowerArm', 'Hand']),
            (['Thigh', 'Shin', 'Foot'], ['UpperLeg', 'LowerLeg', 'Foot']),
        ]:
            tn = [n + '.' + side for n in target_names]
            sn = [prefix + n for n in source_names]
            current_upper = sample[sn[1]]['p'] - sample[sn[0]]['p']
            current_lower = sample[sn[2]]['p'] - sample[sn[1]]['p']
            rest_upper = rest[tn[1]].translation - rest[tn[0]].translation
            rest_lower = rest[tn[2]].translation - rest[tn[1]].translation
            current_normal = current_upper.cross(current_lower)
            rest_normal = rest_upper.cross(rest_lower)
            neutral_upper = neutral[sn[1]]['p'] - neutral[sn[0]]['p']
            neutral_lower = neutral[sn[2]]['p'] - neutral[sn[1]]['p']
            expected_normal = source_delta(sn[0]) @ neutral_upper.cross(neutral_lower).normalized()
            # A fully extended knee has no geometric bend plane. Carry the
            # calibrated femur plane through that instant instead of flipping
            # its roll by 180 degrees when the tiny cross product changes sign.
            if current_normal.length < current_upper.length * current_lower.length * .025:
                current_normal = expected_normal
            elif current_normal.dot(expected_normal) < 0:
                current_normal.negate()
            if rest_normal.length < 1e-6:
                raise RuntimeError('Degenerate target limb plane: ' + tn[0])
            aim(tn[0], current_upper, current_normal, rest_upper, rest_normal)
            aim(tn[1], current_lower, current_normal, rest_lower, rest_normal)
        # Feet use a calibrated neutral reference; this preserves heel/toe pitch.
        fk('Foot.' + side, prefix + 'Foot')
        axis, normal = _palm(sample, source_side)
        bind_axis, bind_normal = _palm(target_bind, side, guardian=True)
        aim('Hand.' + side, axis, normal, bind_axis, bind_normal)
        forearm = 'Forearm.' + side
        longitudinal = (desired['Hand.' + side].translation - desired[forearm].translation).normalized()
        present_normal = (desired[forearm].to_quaternion() @ rest[forearm].to_quaternion().inverted()) @ bind_normal
        present_normal = (present_normal - longitudinal * present_normal.dot(longitudinal)).normalized()
        wanted_normal = (normal - longitudinal * normal.dot(longitudinal)).normalized()
        twist = math.atan2(longitudinal.dot(present_normal.cross(wanted_normal)),
                           present_normal.dot(wanted_normal))
        twist = max(-math.radians(85), min(math.radians(85), twist)) * .7
        place(forearm, Quaternion(longitudinal, twist) @ desired[forearm].to_quaternion(),
              desired[forearm].translation)
        # Preserve the authored guard's relaxed fist. Source Run_N has a 19-degree
        # finger-only discontinuity at the loop boundary; its hands/wrists and all
        # major limbs do loop. Copying those finger curves creates visible pops.
        for number, finger in enumerate(['Thumb', 'Index', 'Middle', 'Ring', 'Pinky'], 1):
            suffixes = ['Proximal', 'Intermediate', 'Distal', 'DistalEnd']
            for part in range(1, 4):
                target = f'Finger{number}_{part}.{side}'
                if finger_shapes is not None:
                    parent = bones[target].parent.name
                    desired[target] = (desired[parent] @ rest[parent].inverted() @
                                       rest[target] @ finger_shapes[target].to_matrix().to_4x4())
                    continue
                current = prefix + finger + suffixes[part - 1]
                following = prefix + finger + suffixes[part]
                direction = sample[following]['p'] - sample[current]['p']
                aim(target, direction, normal, reference_normal=bind_normal)
    return desired


def _compress_stride(rig, rest, frames, factor):
    """Shorten the source run with analytic two-bone IK, never bone scaling.

    The full source run covers nearly four metres per cycle. Its shortened gait
    retains the original cadence at this arena's 2.65--3.6 m/s chase speeds.
    """
    corrections = []
    for desired in frames:
        center = desired['Hips'].translation
        for side in ('L', 'R'):
            upper, lower, end = ['%s.%s' % (n, side) for n in ('Thigh', 'Shin', 'Foot')]
            hip, old_knee, old_foot = [desired[n].translation.copy() for n in (upper, lower, end)]
            target = old_foot.copy()
            target.y = center.y + (target.y - center.y) * factor
            length_a = (rest[lower].translation - rest[upper].translation).length
            length_b = (rest[end].translation - rest[lower].translation).length
            delta = target - hip
            length = max(.01, min(delta.length, length_a + length_b - .0001))
            axis = delta.normalized()
            actual = hip + axis * length
            corrections.append((actual - target).length)
            ru = rest[lower].translation - rest[upper].translation
            rl = rest[end].translation - rest[lower].translation
            rn = ru.cross(rl).normalized()
            # Carry the femur's calibrated plane through full knee extension.
            # A position cross product approaches zero there and can invert IK.
            plane = desired[upper].to_quaternion() @ rest[upper].to_quaternion().inverted() @ rn
            bend = axis.cross(plane).normalized()
            along = (length_a * length_a - length_b * length_b + length * length) / (2 * length)
            knee = hip + axis * along + bend * math.sqrt(max(0, length_a * length_a - along * along))
            pn = (knee - hip).cross(actual - knee).normalized()
            qu = _frame(knee - hip, pn) @ _frame(ru, rn).inverted() @ rest[upper].to_quaternion()
            ql = _frame(actual - knee, pn) @ _frame(rl, rn).inverted() @ rest[lower].to_quaternion()
            desired[upper] = Matrix.LocRotScale(hip, qu, Vector((1, 1, 1)))
            desired[lower] = Matrix.LocRotScale(knee, ql, Vector((1, 1, 1)))
            desired[end].translation = actual
    return max(corrections)


def _clear_arm_swing(rig, rest, frames, clearance=.03):
    """Give the closed thumb room beside the wrap hem without changing gait.

    Swing the connected arm a few degrees out from its shoulder, in the chest's
    lateral direction. Rotating the entire branch preserves elbow/wrist/finger
    relationships and all bone lengths. Legs, shoulders, torso, timing and the
    forward/back arm swing remain unchanged; there is no per-frame IK snap.
    """
    maximum_shift = maximum_angle = 0.0
    for desired in frames:
        chest_turn = desired['Chest'].to_quaternion() @ rest['Chest'].to_quaternion().inverted()
        for side, sign in (('L', 1), ('R', -1)):
            root_name, hand_name = 'UpperArm.' + side, 'Hand.' + side
            pivot = desired[root_name].translation.copy()
            wrist = desired[hand_name].translation.copy()
            arm = wrist - pivot
            lateral = chest_turn @ Vector((sign * clearance, 0, 0))
            turn = arm.rotation_difference(arm + lateral)
            transform = Matrix.Translation(pivot) @ turn.to_matrix().to_4x4() @ Matrix.Translation(-pivot)
            branch = [rig.data.bones[root_name]] + list(rig.data.bones[root_name].children_recursive)
            for bone in branch:
                desired[bone.name] = transform @ desired[bone.name]
            maximum_shift = max(maximum_shift, (desired[hand_name].translation - wrist).length)
            maximum_angle = max(maximum_angle, math.degrees(turn.angle))
    return {'requested_lateral_clearance_m': clearance,
            'maximum_wrist_shift_m': maximum_shift,
            'maximum_upper_arm_outward_rotation_degrees': maximum_angle}


def _ground_frames(rig, rest, frames, samples, leg_scale, air_scale=1):
    soles = {side: _sole_points(rig, side) for side in ('L', 'R')}
    inverse = {side: rest['Foot.' + side].inverted() for side in soles}
    local_soles = {side: [inverse[side] @ v for v in points] for side, points in soles.items()}
    source_low = [min(s[n]['p'].z for n in ('Left_ToesEnd', 'Right_ToesEnd',
                                          'Left_Foot', 'Right_Foot')) for s in samples]
    source_floor = min(source_low)
    corrections, contacts = [], []
    for i, desired in enumerate(frames):
        foot_points = {side: [desired['Foot.' + side] @ v for v in local_soles[side]]
                       for side in soles}
        current_low = min(v.z for points in foot_points.values() for v in points)
        desired_low = .006 + max(0, source_low[i] - source_floor) * leg_scale * air_scale
        correction = desired_low - current_low
        corrections.append(correction)
        for matrix in desired.values():
            matrix.translation += Vector((0, 0, correction))
        contacts.append({side: min((v + Vector((0, 0, correction)) for v in foot_points[side]),
                                  key=lambda v: v.z) for side in soles})
    return contacts, corrections


def _metrics(rig, rest, frames, contacts, corrections, seconds):
    fps = (len(frames) - 1) / seconds
    translation_error = 0.0
    segment_error = 0.0
    speeds = []
    for i, desired in enumerate(frames):
        for bone in rig.data.bones:
            if not bone.parent:
                continue
            n, parent = bone.name, bone.parent.name
            local = desired[parent].inverted() @ desired[n]
            reference = rest[parent].inverted() @ rest[n]
            translation_error = max(translation_error, (local.translation - reference.translation).length)
            segment_error = max(segment_error, abs((desired[n].translation - desired[parent].translation).length -
                                (rest[n].translation - rest[parent].translation).length))
        if i == 0:
            continue
        for side in ('L', 'R'):
            a, b = contacts[i - 1][side], contacts[i][side]
            if a.z < .045 and b.z < .045:
                speed = (b.y - a.y) * fps
                if speed > .10:
                    speeds.append(speed)
    def angle(a, b):
        q = a.rotation_difference(b)
        return math.degrees(2 * math.acos(min(1, abs(q.w))))
    seam_angle = max(angle(frames[0][n].to_quaternion(),
                           frames[-1][n].to_quaternion()) for n in rest)
    peak_step = max(angle(a[n].to_quaternion(), b[n].to_quaternion())
                    for a, b in zip(frames, frames[1:]) for n in rest)
    seam_position = max((frames[0][n].translation - frames[-1][n].translation).length for n in rest)
    speed = statistics.median(speeds) if speeds else 0
    return {
        'duration_seconds': seconds, 'baked_frames': len(frames), 'fps': fps,
        'recommended_cycle_distance_m': speed * seconds,
        'stance_speed_m_per_s': speed,
        'stance_samples': len(speeds),
        'max_local_translation_error_m': translation_error,
        'max_parent_segment_length_error_m': segment_error,
        'loop_seam_max_rotation_degrees': seam_angle,
        'largest_rotation_step_degrees_at_60fps': peak_step,
        'loop_seam_max_position_m': seam_position,
        'minimum_shoe_clearance_m': min(v.z for frame in contacts for v in frame.values()),
        'grounding_root_correction_range_m': [min(corrections), max(corrections)],
        'hips_height_range_m': [min(f['Hips'].translation.z for f in frames),
                                max(f['Hips'].translation.z for f in frames)],
        'notes': ['No target rest/bind matrices or bone lengths were changed.',
                  'Target has no toe bones: pitch is transferred to the whole cloth shoe.',
                  'The authored guard fist replaces discontinuous source finger curves.',
                  'Cycle distance is measured from low stance contact motion, not hand-tuned.'],
    }


def _curves(action):
    if hasattr(action, 'fcurves'):
        return list(action.fcurves)
    result = []
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                result.extend(bag.fcurves)
    return result


def _write_action(rig, rest, name, frames):
    old = bpy.data.actions.get(name)
    if old:
        # Other SG actions are intentionally neither recreated nor modified.
        bpy.data.actions.remove(old)
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = action
    previous = {}
    for frame_number, desired in enumerate(frames):
        for bone in rig.data.bones:
            n = bone.name
            parent = bone.parent
            basis = bone.convert_local_to_pose(desired[n], bone.matrix_local,
                parent_matrix=desired[parent.name] if parent else Matrix.Identity(4),
                parent_matrix_local=parent.matrix_local if parent else Matrix.Identity(4), invert=True)
            pb = rig.pose.bones[n]
            pb.rotation_mode = 'QUATERNION'
            pb.location = basis.translation if not parent else Vector((0, 0, 0))
            rotation = basis.to_quaternion()
            if n in previous:
                rotation.make_compatible(previous[n])
            previous[n] = rotation.copy()
            pb.rotation_quaternion = rotation
            pb.scale = (1, 1, 1)
            pb.keyframe_insert(data_path='location', frame=frame_number)
            pb.keyframe_insert(data_path='rotation_quaternion', frame=frame_number)
            pb.keyframe_insert(data_path='scale', frame=frame_number)
    for curve in _curves(action):
        for key in curve.keyframe_points:
            key.interpolation = 'LINEAR'
    return action


def retarget_locomotion(rig=None, include_walk=True, report_path=None):
    rig = rig or bpy.data.objects.get('ShaolinGuardian')
    if not rig or rig.type != 'ARMATURE':
        raise RuntimeError('Run build_guardian and animate_guardian first.')
    if len(rig.data.bones) != 49:
        raise RuntimeError('Expected the unchanged 49-bone guardian skeleton.')
    if _matrix_error(rig.matrix_world, Matrix.Identity(4)) > 1e-5:
        raise RuntimeError('Authoring rig must retain its identity object transform.')
    scene = bpy.context.scene
    old_frame = scene.frame_current
    old_action_name = rig.animation_data.action.name if rig.animation_data and rig.animation_data.action else None
    rest = {b.name: b.matrix_local.copy() for b in rig.data.bones}
    target_bind = _snapshot(rig, bind=True)
    guard = bpy.data.actions.get('SG_Guard')
    if not guard:
        raise RuntimeError('SG_Guard is required as the authored natural hand pose.')
    rig.animation_data.action = guard
    scene.frame_set(0)
    bpy.context.view_layer.update()
    finger_shapes = {b.name: b.rotation_quaternion.copy() for b in rig.pose.bones
                     if b.name.startswith('Finger')}
    fps = 60
    scene.render.fps = fps
    scene.render.fps_base = 1
    results = {}
    for source_name, target_name in [('Run_N', 'SG_Run')] + ([('Walk_N', 'SG_Walk')] if include_walk else []):
        neutral, samples, seconds, source_info = _source_samples(source_name, fps)
        target_leg = sum((rest[a].translation - rest[b].translation).length for a, b in
                         [('Thigh.L', 'Shin.L'), ('Shin.L', 'Foot.L')])
        source_leg = sum((neutral[a]['p'] - neutral[b]['p']).length for a, b in
                         [('Left_UpperLeg', 'Left_LowerLeg'), ('Left_LowerLeg', 'Left_Foot')])
        scale = target_leg / source_leg
        full_frames = [_retarget_frame(rig, rest, target_bind, neutral, sample, scale, finger_shapes)
                       for sample in samples]
        arm_clearance = _clear_arm_swing(rig, rest, full_frames)
        stride_factor = .50 if target_name == 'SG_Run' else 1
        for iteration in range(3 if target_name == 'SG_Run' else 1):
            frames = [{n: matrix.copy() for n, matrix in frame.items()} for frame in full_frames]
            ik_correction = _compress_stride(rig, rest, frames, stride_factor) if stride_factor < 1 else 0
            contacts, corrections = _ground_frames(rig, rest, frames, samples, scale,
                                                   air_scale=.55 if target_name == 'SG_Run' else 1)
            metrics = _metrics(rig, rest, frames, contacts, corrections, seconds)
            if target_name != 'SG_Run' or iteration == 2:
                break
            measured = metrics['recommended_cycle_distance_m']
            if measured > .5:
                stride_factor = max(.32, min(.75, stride_factor * 2.0 / measured))
        metrics['stride_fore_aft_factor'] = stride_factor
        metrics['max_short_stride_ik_reach_correction_m'] = ik_correction
        metrics['source'] = source_info
        metrics['leg_length_ratio'] = scale
        metrics['arm_clearance'] = arm_clearance
        if metrics['max_local_translation_error_m'] > 1e-4:
            raise RuntimeError('Retarget detached a joint: ' + json.dumps(metrics))
        if metrics['loop_seam_max_rotation_degrees'] > 8 or metrics['loop_seam_max_position_m'] > .035:
            raise RuntimeError('Source loop is not continuous enough: ' + json.dumps(metrics))
        if metrics['largest_rotation_step_degrees_at_60fps'] > 45:
            raise RuntimeError('Retarget contains an abrupt joint rotation: ' + json.dumps(metrics))
        action = _write_action(rig, rest, target_name, frames)
        action['cycle_distance_m'] = metrics['recommended_cycle_distance_m']
        action['source_clip'] = source_info['path']
        results[target_name] = metrics
    if old_action_name and old_action_name in bpy.data.actions:
        rig.animation_data.action = bpy.data.actions[old_action_name]
    else:
        rig.animation_data.action = bpy.data.actions.get('SG_Guard')
    scene.frame_set(old_frame)
    bpy.context.view_layer.update()
    if any(_matrix_error(bone.matrix_local, rest[bone.name]) > 1e-6 for bone in rig.data.bones):
        raise RuntimeError('Unexpected change to target bind pose.')
    if report_path:
        Path(report_path).write_text(json.dumps(results, indent=2))
    print('GUARDIAN_RETARGET', json.dumps(results, indent=2))
    return results


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--input', help='Optional .blend to open in this independent process')
    parser.add_argument('--output', help='Optional output .blend; omitted means no file is saved')
    parser.add_argument('--report', help='Optional JSON verification report')
    parser.add_argument('--run-only', action='store_true')
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])
    if args.input:
        bpy.ops.wm.open_mainfile(filepath=args.input)
    retarget_locomotion(include_walk=not args.run_only, report_path=args.report)
    if args.output:
        bpy.ops.wm.save_as_mainfile(filepath=args.output)


if not globals().get('GUARDIAN_RETARGET_NO_AUTORUN', False):
    main()
