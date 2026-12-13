import bpy, bmesh, math, json, statistics
from pathlib import Path
from mathutils import Vector

base=Path(r'D:\Bussiness\unity\.lantern-work\ArtSources\VillageHead')
out=Path(r'D:\Bussiness\unity\.lantern-work\BaldCrew')
bpy.ops.wm.open_mainfile(filepath=str(base/'WhiteMaster/TaiChiMasterWhite.blend'))
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
for bone in rig.pose.bones:bone.matrix_basis.identity()
for image in bpy.data.images:
    path=base/'textures'/image.name
    if path.is_file():image.filepath=str(path);image.reload()
bpy.context.view_layer.update()
image=bpy.data.images['03_-_Default_baseColor.png'];pixels=list(image.pixels);w,h=image.size
uvs=mesh.data.uv_layers.active.data
def rgb(uv):
    x=int((uv.x%1)*w)%w;y=int((uv.y%1)*h)%h;k=(y*w+x)*4
    return Vector(pixels[k:k+3])
def linear(v):return Vector([c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in v])

forehead=[]
for p in mesh.data.polygons:
    co=p.center
    uv=sum((uvs[i].uv for i in p.loop_indices),Vector((0,0)))/len(p.loop_indices)
    color=rgb(uv)
    if 1.620<co.z<1.643 and co.y<-.193 and abs(co.x)<.045 and color.x>color.y*1.15:
        forehead.append(color)
skin=Vector([statistics.median(c[i] for c in forehead) for i in range(3)])
scalp=next(i for i,m in enumerate(mesh.data.materials) if 'Scalp' in m.name)
mesh.data.materials[scalp]=mesh.data.materials[scalp].copy();mesh.data.materials[scalp].name='Dragon Bald Scalp'
colors=mesh.data.color_attributes.get('ScalpColor')
assert colors and colors.domain=='CORNER'
head_faces=0;recolored_hair=0;hair_vertices=set()
before=[tuple(v.co) for v in mesh.data.vertices]
for p in mesh.data.polygons:
    co=p.center
    uv=sum((uvs[i].uv for i in p.loop_indices),Vector((0,0)))/len(p.loop_indices)
    c=rgb(uv)
    neutral=max(c)-min(c)<.105 or max(c)<.43
    side_back=co.y>-.182 or (abs(co.x)>.05 and co.y>-.202)
    hair=((co.z>1.575 and side_back) or (co.z>1.46 and co.y>-.12)) and neutral and p.material_index==0
    # Eyebrows are separate front islands below 1.608m; face, eyes and beard retain the source material.
    forehead_seam=co.z>1.633 and p.material_index==0
    if p.material_index==scalp or hair or forehead_seam:
        if hair:recolored_hair+=1;hair_vertices.update(p.vertices)
        p.material_index=scalp;p.use_smooth=True;head_faces+=1
        for li in p.loop_indices:
            v=mesh.data.vertices[mesh.data.loops[li].vertex_index].co
            tone=skin*(1-.025*min(1,abs(v.x)/.09))
            colors.data[li].color=(*linear(tone),1)

# Replace the old cap and side-hair silhouette with one continuous closed skull.
# The forehead cut stays above eyebrows; the rear cut drops below the former hair band.
def cut_height(p):
    front=max(0,min(1,(-p.y-.14)/.065));front=front*front*(3-2*front)
    ear=max(0,min(1,(abs(p.x)-.072)/.012))
    return 1.584+.049*front+.024*ear*(1-front)
lower_before=sorted(tuple(v.co) for v in mesh.data.vertices if v.co.z<1.55)
bm=bmesh.new();bm.from_mesh(mesh.data);original={v:v.co.copy() for v in bm.verts}
for v in bm.verts:v.co.z-=cut_height(v.co)
bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=1e-7,plane_co=(0,0,0),plane_no=(0,0,1),clear_outer=True,clear_inner=False)
edges=[e for e in bm.edges if e.is_boundary and all(abs(v.co.z)<1e-5 for v in e.verts)]
neighbors={}
for e in edges:
    a,b=e.verts;neighbors.setdefault(a,[]).append(b);neighbors.setdefault(b,[]).append(a)
loops=[];seen=set()
for start in neighbors:
    if start in seen:continue
    chain=[];current=start;previous=None
    while current not in seen:
        chain.append(current);seen.add(current);nexts=[v for v in neighbors[current] if v!=previous]
        if not nexts:break
        previous,current=current,nexts[0]
    if len(chain)>4:loops.append(chain)
assert len(loops)==1, 'Expected one scalp cut loop, found '+str([len(l) for l in loops])
for v in bm.verts:
    if v in original:v.co=original[v]
    else:v.co.z+=cut_height(v.co)
loop=loops[0];cx=statistics.mean(v.co.x for v in loop);cy=statistics.mean(v.co.y for v in loop)
rx=.084;ry=.094
uv_layer=bm.loops.layers.uv.active;cl=bm.loops.layers.float_color.get('ScalpColor');deform=bm.verts.layers.deform.verify();head_index=mesh.vertex_groups['Head'].index
skin_uv=Vector((1.969171762,.81926763));color=linear(skin);top=1.721;previous=loop
for level in range(1,12):
    theta=level/12*math.pi/2;ring=[]
    for v in loop:
        angle=math.atan2((v.co.y-cy)/ry,(v.co.x-cx)/rx);blend=min(1,math.sin(theta)*3)
        smooth_x=cx+rx*math.cos(angle)*math.cos(theta);smooth_y=cy+ry*math.sin(angle)*math.cos(theta)
        p=Vector(((1-blend)*(cx+(v.co.x-cx)*math.cos(theta))+blend*smooth_x,(1-blend)*(cy+(v.co.y-cy)*math.cos(theta))+blend*smooth_y,v.co.z+(top-v.co.z)*math.sin(theta)))
        nv=bm.verts.new(p);nv[deform][head_index]=1;ring.append(nv)
    for i in range(len(loop)):
        face=bm.faces.new((previous[i],previous[(i+1)%len(loop)],ring[(i+1)%len(loop)],ring[i]));face.material_index=scalp;face.smooth=True
        for l in face.loops:l[uv_layer].uv=skin_uv;l[cl]=(*color,1)
    previous=ring
tip=bm.verts.new((cx,cy,top));tip[deform][head_index]=1
for i in range(len(loop)):
    face=bm.faces.new((previous[i],previous[(i+1)%len(loop)],tip));face.material_index=scalp;face.smooth=True
    for l in face.loops:l[uv_layer].uv=skin_uv;l[cl]=(*color,1)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh.data);bm.free();mesh.data.update()
if mesh.data.has_custom_normals:mesh.data.normals_split_custom_set([(0,0,0)]*len(mesh.data.loops))
assert sorted(tuple(v.co) for v in mesh.data.vertices if v.co.z<1.55)==lower_before, 'Lower body geometry changed'
mesh.name='DragonBaldCrewMesh';rig.name='DragonBaldCrewRig'
bpy.ops.object.select_all(action='DESELECT');mesh.select_set(True);rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(out/'DragonBaldCrew.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE',use_armature_deform_only=True,colors_type='LINEAR')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'DragonBaldCrew.blend'))
report={'source':'Hipuff Village head, CC BY 4.0; derived from project WhiteMaster','skin_srgb':list(skin),'side_back_hair_faces_replaced':recolored_hair,'total_bald_scalp_faces':sum(p.material_index==scalp for p in mesh.data.polygons),'bones':len(rig.data.bones),'unweighted_vertices':sum(not v.groups for v in mesh.data.vertices),'lower_body_geometry_unchanged':True,'shared_taichi_source_edited':False}
(out/'bald-crew-modifications.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.render.resolution_x=900;scene.render.resolution_y=900;scene.render.resolution_percentage=100;scene.view_settings.view_transform='Standard'
scene.world=bpy.data.worlds.new('Bald crew studio');scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.24,.27,.28,1)
for position,energy in [((-2,-3,3),350),((2,1,2.5),230)]:
    bpy.ops.object.light_add(type='AREA',location=position);light=bpy.context.object;light.data.energy=energy;light.data.size=4;light.rotation_euler=(Vector((0,-.12,1.6))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add();camera=bpy.context.object;scene.camera=camera;camera.data.type='ORTHO';camera.data.ortho_scale=.45
def shot(name,position):
    camera.location=position;camera.rotation_euler=(Vector((0,-.12,1.605))-camera.location).to_track_quat('-Z','Y').to_euler();scene.render.filepath=str(out/name);bpy.ops.render.render(write_still=True)
shot('bald-head-front.png',(.24,-2,1.70))
shot('bald-head-back.png',(.25,2,1.70))
print(json.dumps(report,indent=2))
