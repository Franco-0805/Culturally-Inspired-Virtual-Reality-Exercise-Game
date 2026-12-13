"""Offline, anatomical thumb opposition for the authored guardian skeleton.

Call pose_thumb after constructing Hand and the four fingers in `desired`.
Only Finger1_1/2/3 on the requested side are written. Rest/bind data, the wrist,
and all other bones are untouched. This helper requires Blender's mathutils;
it is an authoring dependency, never a Unity/runtime dependency.
"""
import math

from mathutils import Matrix, Vector


def _chain_endpoint(lengths, mcp):
    """Planar three-link thumb with separate MCP and IP flexion."""
    ip = mcp * .65
    along = lengths[0] + lengths[1] * math.cos(mcp) + lengths[2] * math.cos(mcp + ip)
    across = lengths[1] * math.sin(mcp) + lengths[2] * math.sin(mcp + ip)
    return along, across, ip


def pose_thumb(bones, rest, desired, side, grip):
    """Write a connected three-segment thumb, blending from unchanged rest.

    `bones` is an Armature.bones mapping, `rest` contains armature-space bind
    matrices, and `desired` contains the current armature-space pose matrices.
    `side` is 'L' or 'R'; `grip` is clamped to [0, 1]. Returned diagnostics are
    optional. The closed target lies on the outside of the already posed middle
    and ring proximal knuckles. MCP/IP share flexion rather than collapsing one
    joint to 115 degrees while leaving the distal two segments as a straight rod.
    """
    if side not in ('L', 'R'):
        raise ValueError("side must be 'L' or 'R'")
    grip = max(0.0, min(1.0, float(grip)))
    names = [f'Finger1_{i}.{side}' for i in (1, 2, 3)]
    hand = 'Hand.' + side
    hand_delta = desired[hand] @ rest[hand].inverted()
    long = (bones['Finger3_1.' + side].head_local - bones[hand].head_local).normalized()
    across = bones['Finger2_1.' + side].head_local - bones['Finger5_1.' + side].head_local
    palm = long.cross(across).normalized() * (1 if side == 'L' else -1)
    palm = (hand_delta.to_quaternion() @ palm).normalized()

    # The target uses the bent four-finger pose, with the thumb pad outside it.
    # Both signs are obtained from anatomy; no side-specific Euler-axis guesses.
    index_pip = desired['Finger2_2.' + side].translation
    middle_pip = desired['Finger3_2.' + side].translation
    ring_pip = desired['Finger4_2.' + side].translation
    hand_scale = (bones['Finger3_1.' + side].head_local - bones[hand].head_local).length / .124
    target = middle_pip.lerp(ring_pip, .15) + palm * (.024 * hand_scale)
    root = hand_delta @ bones[names[0]].head_local
    lengths = [bones[n].length for n in names]
    target_vector = target - root
    if target_vector.length < 1e-5:
        raise ValueError('Degenerate thumb target')
    axis = target_vector.normalized()
    opposition = middle_pip - index_pip
    opposition -= axis * opposition.dot(axis)
    if opposition.length < 1e-5:
        opposition = palm - axis * palm.dot(axis)
    opposition.normalize()

    # Choose a moderate joint bend from the target distance. If a changed model
    # puts the target outside that range, preserve joint limits and bone lengths
    # instead of forcing an acute fold or scaling any bone.
    low, high = math.radians(20), math.radians(65)
    for _ in range(24):
        middle = (low + high) * .5
        along, outward, _ = _chain_endpoint(lengths, middle)
        if math.hypot(along, outward) > target_vector.length:
            low = middle
        else:
            high = middle
    mcp = (low + high) * .5
    along, outward, ip = _chain_endpoint(lengths, mcp)
    offset = math.atan2(outward, along)
    directions = [axis * math.cos(a - offset) + opposition * math.sin(a - offset)
                  for a in (0, mcp, mcp + ip)]

    closed = {hand: desired[hand].copy()}
    for i, name in enumerate(names):
        parent = bones[name].parent.name
        rest_local = rest[parent].inverted() @ rest[name]
        position = closed[parent] @ rest_local.translation
        neutral = hand_delta @ rest[name]
        neutral_axis = (hand_delta.to_quaternion() @
                        (bones[name].tail_local - bones[name].head_local)).normalized()
        rotation = neutral_axis.rotation_difference(directions[i]) @ neutral.to_quaternion()
        closed[name] = Matrix.LocRotScale(position, rotation, Vector((1, 1, 1)))

    # Blend local rotations, never world positions: attachment and lengths hold
    # through every intermediate grip value, while grip=0 is exactly rest-local.
    for name in names:
        parent = bones[name].parent.name
        rest_local = rest[parent].inverted() @ rest[name]
        if grip == 0:
            desired[name] = desired[parent] @ rest_local
            continue
        closed_local = closed[parent].inverted() @ closed[name]
        rotation = rest_local.to_quaternion().slerp(closed_local.to_quaternion(), grip)
        desired[name] = desired[parent] @ Matrix.LocRotScale(
            rest_local.translation, rotation, Vector((1, 1, 1)))

    points = [desired[n].translation for n in names]
    tip_offset = rest[names[-1]].inverted() @ bones[names[-1]].tail_local
    points.append(desired[names[-1]] @ tip_offset)
    return {
        'mcp_degrees': math.degrees((points[1] - points[0]).angle(points[2] - points[1])),
        'ip_degrees': math.degrees((points[2] - points[1]).angle(points[3] - points[2])),
        'closed_target_error_m': (points[-1] - target).length if grip == 1 else None,
    }
