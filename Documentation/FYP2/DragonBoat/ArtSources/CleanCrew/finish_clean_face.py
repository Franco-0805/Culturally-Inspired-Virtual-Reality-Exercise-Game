import bpy,bmesh,math,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
out=Path(r'D:\Bussiness\unity\.lantern-work\BaldCrew')
bpy.ops.wm.open_mainfile(filepath=str(out/'DragonCleanCrew.blend'))
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH');rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
scalp=next(i for i,m in enumerate(mesh.data.materials) if 'Scalp' in m.name)
im=bpy.data.images['03_-_Default_baseColor.png'];px=list(im.pixels);w,h=im.size
def linear(c):return Vector([v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in c])
def rgb(uv):k=(int((uv.y%1)*h)*w+int((uv.x%1)*w))*4;return Vector(px[k:k+3])
head_index=mesh.vertex_groups['Head'].index
head_ids={i for p in mesh.data.polygons if p.material_index!=1 and all(mesh.data.vertices[j].co.z>1.39 for j in p.vertices) for i in p.vertices}
uv=mesh.data.uv_layers.active.data;colors=mesh.data.color_attributes['ScalpColor'].data
points=[];triangles=[];shades=[]
mesh.data.calc_loop_triangles()
for t in mesh.data.loop_triangles:
    if not all(i in head_ids for i in t.vertices):continue
    base=len(points);c=[]
    for vi,li in zip(t.vertices,t.loops):
        p=mesh.data.vertices[vi].co.copy();points.append(p)
        shade=Vector(colors[li].color[:3]) if t.material_index==scalp else linear(rgb(uv[li].uv))
        # Source skin retained above the jaw; remove stray beard texels along the seam.
        if p.z<1.565 and p.y<-.13 and max(shade)-min(shade)<.14:shade=linear((.72,.52,.45))
        c.append(shade)
    triangles.append((base,base+1,base+2));shades.append(c)
bvh=BVHTree.FromPolygons(points,triangles,all_triangles=True)
# A voxel union closes the original mouth-beard seams and welds the new anatomical chin.
data=bpy.data.meshes.new('Continuous clean head');data.from_pydata(points,[],triangles);head=bpy.data.objects.new('Continuous clean head',data);bpy.context.collection.objects.link(head)
bm=bmesh.new();bm.from_mesh(data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00015)
bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(data);bm.free();data.update()
bpy.ops.object.select_all(action='DESELECT');head.select_set(True);bpy.context.view_layer.objects.active=head
mod=head.modifiers.new('Weld facial seams','REMESH');mod.mode='VOXEL';mod.voxel_size=.0009;mod.use_smooth_shade=True;mod.use_remove_disconnected=False;bpy.ops.object.modifier_apply(modifier=mod.name)
mod=head.modifiers.new('Relax jaw transitions','SMOOTH');mod.factor=.65;mod.iterations=2;bpy.ops.object.modifier_apply(modifier=mod.name)
repair=head.vertex_groups.new(name='Neck transition')
for v in head.data.vertices:
    weight=max(0,min(1,(1.53-v.co.z)/.025))
    if weight:repair.add([v.index],weight,'REPLACE')
mod=head.modifiers.new('Relax neck seams','SMOOTH');mod.vertex_group=repair.name;mod.factor=.65;mod.iterations=10;bpy.ops.object.modifier_apply(modifier=mod.name)
mod=head.modifiers.new('Game mesh','DECIMATE');mod.ratio=min(.12,7000/len(head.data.polygons));bpy.ops.object.modifier_apply(modifier=mod.name)
head.data.materials.append(mesh.data.materials[scalp]);ca=head.data.color_attributes.new(name='ScalpColor',type='FLOAT_COLOR',domain='CORNER')
for p in head.data.polygons:
    p.use_smooth=True
    for li in p.loop_indices:
        pos=head.data.vertices[head.data.loops[li].vertex_index].co;nearest,normal,index,distance=bvh.find_nearest(pos)
        tri=triangles[index];c=shades[index];color=barycentric_transform(nearest,points[tri[0]],points[tri[1]],points[tri[2]],*c)
        ca.data[li].color=(*color,1)
head_group=head.vertex_groups.new(name='Head');neck_group=head.vertex_groups.new(name='Neck')
for v in head.data.vertices:
    weight=max(0,min(1,(v.co.z-1.445)/.06))
    if weight:head_group.add([v.index],weight,'REPLACE')
    if weight<1:neck_group.add([v.index],1-weight,'REPLACE')
head.vertex_groups.remove(head.vertex_groups['Neck transition'])
bm=bmesh.new();bm.from_mesh(mesh.data);bm.verts.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.verts[i] for i in head_ids],context='VERTS');bm.to_mesh(mesh.data);bm.free()
bpy.ops.object.select_all(action='DESELECT');mesh.select_set(True);head.select_set(True);bpy.context.view_layer.objects.active=mesh;bpy.ops.object.join()
if mesh.data.has_custom_normals:mesh.data.normals_split_custom_set([(0,0,0)]*len(mesh.data.loops))
bpy.ops.object.select_all(action='DESELECT');mesh.select_set(True);rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(out/'DragonBaldCrew.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE',use_armature_deform_only=True,colors_type='LINEAR')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'DragonCrewFinal.blend'))
print('FINAL VERTICES',len(mesh.data.vertices),'BONES',len(rig.data.bones),'UNWEIGHTED',sum(not v.groups for v in mesh.data.vertices))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.render.resolution_x=900;scene.render.resolution_y=900;scene.render.resolution_percentage=100;scene.view_settings.view_transform='Standard'
scene.world=bpy.data.worlds.new('Clean crew studio');scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.24,.27,.28,1)
for pos,energy in [((-2,-3,3),350),((2,1,2.5),230)]:
    bpy.ops.object.light_add(type='AREA',location=pos);light=bpy.context.object;light.data.energy=energy;light.data.size=4;light.rotation_euler=(Vector((0,-.12,1.6))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add();camera=bpy.context.object;scene.camera=camera;camera.data.type='ORTHO';camera.data.ortho_scale=.40
for name,pos in [('beardless-front.png',(.10,-2,1.65)),('beardless-side.png',(.8,-1,1.65))]:
    camera.location=pos;camera.rotation_euler=(Vector((0,-.12,1.59))-camera.location).to_track_quat('-Z','Y').to_euler();scene.render.filepath=str(out/name);bpy.ops.render.render(write_still=True)
