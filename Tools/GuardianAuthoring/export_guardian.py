import bpy
from pathlib import Path
ROOT=Path('/Users/wangyuechen/Documents/UM Y3S2/vr_game/My_project_PICO')
scene=bpy.context.scene;rig=bpy.data.objects['ShaolinGuardian']
# Preserve the detailed authoring file; export a separate skinned game mesh.
rig.animation_data.action=bpy.data.actions['SG_Guard'];scene.frame_set(0)
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Tools/GuardianAuthoring/output/ShaolinGuardian.blend'))
bpy.ops.object.select_all(action='DESELECT')
clones=[]
for obj in list(scene.objects):
 if obj.type!='MESH' or obj.parent!=rig:continue
 copy=obj.copy();copy.data=obj.data.copy();scene.collection.objects.link(copy);clones.append(copy)
 for mod in list(copy.modifiers):copy.modifiers.remove(mod)
 bpy.context.view_layer.objects.active=copy;copy.select_set(True)
 dec=copy.modifiers.new('Quest surface budget','DECIMATE');dec.ratio=.48 if len(copy.data.polygons)>2000 else .8
 bpy.ops.object.modifier_apply(modifier=dec.name);copy.select_set(False)
for obj in clones:obj.select_set(True)
bpy.context.view_layer.objects.active=clones[0];bpy.ops.object.join();skin=bpy.context.object;skin.name='Shaolin Guardian game skin'
# Semantic vertex colours retain bronze / linen / wrap distinctions in one material.
skin.data.materials.clear();skin.data.materials.append(bpy.data.materials.new('Guardian surface'))
for p in skin.data.polygons:p.material_index=0;p.use_smooth=True
mod=skin.modifiers.new('Skin','ARMATURE');mod.object=rig
rig.select_set(True);rig.data.pose_position='POSE'
path=ROOT/'Assets/Resources/ArenaCombat/ShaolinGuardian.fbx';path.parent.mkdir(exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'ARMATURE','MESH'},use_mesh_modifiers=True,add_leaf_bones=False,
 bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.0,bake_anim_step=1.0,
 axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',colors_type='LINEAR')
rig.data.pose_position='POSE';bpy.data.objects.remove(skin,do_unlink=True)
print('EXPORTED',str(path),path.stat().st_size)
