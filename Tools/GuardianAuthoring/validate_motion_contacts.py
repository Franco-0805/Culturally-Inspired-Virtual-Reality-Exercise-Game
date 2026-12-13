"""Read-only geometric review of authored guardian actions in Blender.

Example independent use:
  blender --background --factory-startup --python validate_motion_contacts.py -- \
      --input /private/tmp/guardian.blend --report /private/tmp/contacts.json

The nearest-surface normal test reports *candidates*, not a watertight-solid
collision proof: clothes have open collars/hems, normals can fold, and contact
with a cuff may be intentional. Deep negative-normal candidates inside a garment
bounding box are reported separately rather than silently excluded. Finger/palm
points are tested against the tunic, waist sash, trousers and wrap hem, not
against the other hand, weapons, or the game environment. Shoe heights are world Z and
assume the authoring ground plane is Z=0. No animation or asset is saved/changed.
"""
import argparse
import json
import sys
from pathlib import Path

import bpy
from mathutils.bvhtree import BVHTree


def _hand_indices(skin, rig):
    groups = {g.index: g.name for g in skin.vertex_groups}
    inverse = rig.matrix_world.inverted()
    result = []
    for vertex in skin.data.vertices:
        values = {groups[g.group]: g.weight for g in vertex.groups}
        if sum(w for n, w in values.items() if n.startswith('Finger')) > .65:
            result.append(vertex.index)
            continue
        rest_position = inverse @ skin.matrix_world @ vertex.co
        for side in ('L', 'R'):
            name = 'Hand.' + side
            if values.get(name, 0) > .7 and (rest_position - rig.data.bones[name].head_local).length > .045:
                result.append(vertex.index)
                break
    return result


def validate_motion_contacts(rig=None, actions=None, frame_step=1, report_path=None):
    rig = rig or bpy.data.objects.get('ShaolinGuardian')
    if rig is None:
        raise RuntimeError('ShaolinGuardian is not loaded')
    skin = bpy.data.objects.get('Sculpted face, neck and anatomical hands')
    garment_names = ('Cross collar tunic', 'Wrapped waist sash',
                     'Pleated trousers — continuous crotch', 'Flexible wrap hem')
    garments = [o for o in bpy.data.objects if o.type == 'MESH' and
                any(o.name == n or o.name.startswith(n + ' ') for n in garment_names)]
    if skin is None or not garments:
        raise RuntimeError('Expected separate authoring skin and garment meshes')
    hand_indices = _hand_indices(skin, rig)
    scene = bpy.context.scene
    old_action = rig.animation_data.action
    old_frame, old_subframe = scene.frame_current, scene.frame_subframe
    names = actions or sorted(a.name for a in bpy.data.actions if a.name.startswith('SG_'))
    report = {
        'hand_vertices_per_frame': len(hand_indices),
        'garments': [o.name for o in garments],
        'frame_step': frame_step,
        'limitations': __doc__.split('The nearest-surface')[1].strip(),
        'actions': {},
    }
    try:
        for name in names:
            action = bpy.data.actions.get(name)
            if action is None:
                raise RuntimeError('Missing action: ' + name)
            rig.animation_data.action = action
            start, end = map(int, action.frame_range)
            samples = sorted(set(range(start, end + 1, max(1, frame_step))) | {end})
            lowest, flight, nearest, penetration = float('inf'), -float('inf'), float('inf'), 0
            near_count, deep_count, tested, bad_frames = 0, 0, 0, []
            per_garment = {o.name: {'near': 0, 'deep': 0, 'max_near_penetration_m': 0,
                                  'nearest_distance_m': float('inf')} for o in garments}
            for frame in samples:
                scene.frame_set(frame)
                bpy.context.view_layer.update()
                depsgraph = bpy.context.evaluated_depsgraph_get()
                shoe_heights = []
                for obj in rig.children:
                    if obj.type != 'MESH' or 'shoe' not in obj.name.lower():
                        continue
                    evaluated = obj.evaluated_get(depsgraph)
                    mesh = evaluated.to_mesh()
                    shoe_heights.append(min((evaluated.matrix_world @ v.co).z for v in mesh.vertices))
                    evaluated.to_mesh_clear()
                if shoe_heights:
                    lowest = min(lowest, min(shoe_heights))
                    flight = max(flight, min(shoe_heights))
                trees = []
                for obj in garments:
                    evaluated = obj.evaluated_get(depsgraph)
                    mesh = evaluated.to_mesh()
                    points = [evaluated.matrix_world @ v.co for v in mesh.vertices]
                    polygons = [tuple(p.vertices) for p in mesh.polygons]
                    bounds = [(min(v[i] for v in points), max(v[i] for v in points)) for i in range(3)]
                    trees.append((obj.name, BVHTree.FromPolygons(points, polygons), bounds))
                    evaluated.to_mesh_clear()
                evaluated = skin.evaluated_get(depsgraph)
                mesh = evaluated.to_mesh()
                if len(mesh.vertices) != len(skin.data.vertices):
                    evaluated.to_mesh_clear()
                    raise RuntimeError('Skin topology changed; hand vertex correspondence needs rebaking')
                frame_near, frame_deep, frame_penetration = 0, 0, 0
                frame_garments = {}
                for index in hand_indices:
                    point = evaluated.matrix_world @ mesh.vertices[index].co
                    tested += 1
                    for garment_name, tree, bounds in trees:
                        hit, normal, polygon, distance = tree.find_nearest(point)
                        if hit is None:
                            continue
                        nearest = min(nearest, distance)
                        per_garment[garment_name]['nearest_distance_m'] = min(
                            per_garment[garment_name]['nearest_distance_m'], distance)
                        signed = (point - hit).dot(normal)
                        if signed >= -.001:
                            continue
                        if distance < .06:
                            frame_near += 1
                            frame_penetration = max(frame_penetration, -signed)
                            per_garment[garment_name]['near'] += 1
                            per_garment[garment_name]['max_near_penetration_m'] = max(
                                per_garment[garment_name]['max_near_penetration_m'], -signed)
                            frame_garments[garment_name] = frame_garments.get(garment_name, 0) + 1
                        elif all(a <= point[i] <= b for i, (a, b) in enumerate(bounds)):
                            frame_deep += 1
                            per_garment[garment_name]['deep'] += 1
                            frame_garments[garment_name] = frame_garments.get(garment_name, 0) + 1
                evaluated.to_mesh_clear()
                near_count += frame_near
                deep_count += frame_deep
                penetration = max(penetration, frame_penetration)
                if frame_near or frame_deep:
                    bad_frames.append({'frame': frame, 'near_candidates': frame_near,
                                       'deep_candidates': frame_deep,
                                       'garments': frame_garments,
                                       'max_near_penetration_m': frame_penetration})
            report['actions'][name] = {
                'frames_checked': len(samples), 'hand_points_checked': tested,
                'minimum_evaluated_shoe_z_m': lowest,
                'maximum_both_feet_clearance_m': flight,
                'nearest_hand_garment_distance_m': nearest,
                'near_negative_normal_candidates': near_count,
                'deep_negative_normal_candidates': deep_count,
                'max_near_penetration_m': penetration, 'candidate_frames': bad_frames,
                'per_garment': per_garment,
            }
            print('CONTACT_REVIEW', name, json.dumps(report['actions'][name]))
    finally:
        rig.animation_data.action = old_action
        scene.frame_set(old_frame, subframe=old_subframe)
        bpy.context.view_layer.update()
    if report_path:
        Path(report_path).write_text(json.dumps(report, indent=2))
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--input')
    parser.add_argument('--report')
    parser.add_argument('--actions', help='Comma-separated SG_ action names, default all')
    parser.add_argument('--step', type=int, default=1)
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])
    if args.input:
        bpy.ops.wm.open_mainfile(filepath=args.input)
    validate_motion_contacts(actions=args.actions.split(',') if args.actions else None,
                             frame_step=args.step, report_path=args.report)


if not globals().get('GUARDIAN_CONTACT_NO_AUTORUN', False):
    main()
