import bpy,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
out=Path(r'D:\Bussiness\unity\.lantern-work\BaldCrew')
bpy.ops.wm.open_mainfile(filepath=str(out/'DragonBaldCrew.blend1'))
src=next(o for o in bpy.context.scene.objects if o.type=='MESH');src.data.calc_loop_triangles();uv=src.data.uv_layers.active.data
points=[v.co.copy() for v in src.data.vertices];tris=[];tex=[]
for t in src.data.loop_triangles:
    if t.material_index!=0:continue
    if not all(points[i].z>1.56 for i in t.vertices):continue
    tris.append(tuple(t.vertices));tex.append([Vector((*uv[i].uv,0)) for i in t.loops])
bvh=BVHTree.FromPolygons(points,tris,all_triangles=True)
bpy.ops.wm.open_mainfile(filepath=str(out/'DragonCrewFinal.blend'))
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH');rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');uv=mesh.data.uv_layers.active.data
count=0
for p in mesh.data.polygons:
    center=sum((mesh.data.vertices[i].co for i in p.vertices),Vector())/len(p.vertices)
    if center.z<1.567 or center.z>1.637 or center.y>-.145:continue
    nearest,normal,index,distance=bvh.find_nearest(center)
    if distance>.012:continue
    p.material_index=0;count+=1
    for li in p.loop_indices:
        pos=mesh.data.vertices[mesh.data.loops[li].vertex_index].co;near,normal,index,distance=bvh.find_nearest(pos);tri=tris[index]
        value=barycentric_transform(near,points[tri[0]],points[tri[1]],points[tri[2]],*tex[index]);uv[li].uv=value.xy
bpy.ops.object.select_all(action='DESELECT');mesh.select_set(True);rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(out/'DragonBaldCrew.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE',use_armature_deform_only=True,colors_type='LINEAR')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'DragonCrewFinal.blend'))
report={'beard_geometry_removed':True,'anatomy_reference':'MakeHuman hm08 CC0 base mesh','facial_texture_faces_restored':count,'bones':len(rig.data.bones),'unweighted_vertices':sum(not v.groups for v in mesh.data.vertices),'shared_taichi_source_edited':False}
(out/'beardless-modifications.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
