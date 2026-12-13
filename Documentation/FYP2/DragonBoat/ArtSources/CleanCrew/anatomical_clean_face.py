import bpy,bmesh,math,json
from pathlib import Path
from mathutils import Vector
from mathutils.kdtree import KDTree
out=Path(r'D:\Bussiness\unity\.lantern-work\BaldCrew')
bpy.ops.wm.open_mainfile(filepath=str(out/'DragonBaldCrew.blend1'))
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH');rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
scalp=next(i for i,m in enumerate(mesh.data.materials) if 'Scalp' in m.name)
skin=Vector((.749,.557,.490));im=bpy.data.images['03_-_Default_baseColor.png'];px=list(im.pixels);w,h=im.size
def rgb(uv):k=(int((uv.y%1)*h)*w+int((uv.x%1)*w))*4;return Vector(px[k:k+3])
def linear(c):return tuple(v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in c)
def smooth(t):t=max(0,min(1,t));return t*t*(3-2*t)
def height(p):return 1.49+.070*smooth((-p.y-.12)/.055)-.021*math.exp(-(p.x/.018)**2)*smooth((-p.y-.20)/.015)
bm=bmesh.new();bm.from_mesh(mesh.data);uv=bm.loops.layers.uv.active;cl=bm.loops.layers.float_color.get('ScalpColor');deform=bm.verts.layers.deform.verify();head=mesh.vertex_groups['Head'].index
samples=[]
for f in bm.faces:
    p=f.calc_center_median()
    if f.material_index==0 and p.y<-.16 and 1.568<p.z<1.59 and .023<abs(p.x)<.07:
        for l in f.loops:
            c=rgb(l[uv].uv)
            if c.x>c.y*1.18:samples.append((l.vert.co.copy(),c))
seed=min(bm.verts,key=lambda v:(v.co-Vector((0,-.225,1.48))).length)
component={seed};pending=[seed]
while pending:
    v=pending.pop()
    for e in v.link_edges:
        q=e.other_vert(v)
        if q not in component:component.add(q);pending.append(q)
faces={f for v in component for f in v.link_faces};edges={e for v in component for e in v.link_edges};original={v:v.co.copy() for v in component}
def white_beard(f):
    p=f.calc_center_median()
    if f.material_index!=0 or p.y>-.12 or p.z>1.565 or p.z<1.39:return False
    c=sum((rgb(l[uv].uv) for l in f.loops),Vector())/len(f.loops)
    return max(c)-min(c)<.16
bad=[f for f in bm.faces if f not in faces and white_beard(f)]
if bad:bmesh.ops.delete(bm,geom=bad,context='FACES')
for v in component:v.co.z-=height(v.co)
cut_result=bmesh.ops.bisect_plane(bm,geom=list(component)+list(edges)+list(faces),dist=1e-7,plane_co=(0,0,0),plane_no=(0,0,1),clear_inner=True,clear_outer=False)
boundary=set(q for q in cut_result['geom_cut'] if isinstance(q,bmesh.types.BMVert))
for e in cut_result['geom_cut']:
    if isinstance(e,bmesh.types.BMEdge):boundary.update(e.verts)
for v in bm.verts:
    if v in original:v.co=original[v]
    elif v in boundary:v.co.z+=height(v.co)
# Remove the separate beard ribbons as well as the main beard envelope.
for f in bm.faces:
    p=f.calc_center_median()
    if f.material_index==0 and p.y<-.13 and 1.46<p.z<1.565 and abs(p.x)<.09:
        c=sum((rgb(l[uv].uv) for l in f.loops),Vector())/len(f.loops)
        if max(c)-min(c)<.25:
            f.material_index=scalp
            for l in f.loops:l[cl]=(*linear(skin),1)
boundary=[v.co.copy() for v in boundary if v.is_valid]
bm.to_mesh(mesh.data);bm.free();mesh.data.update()
# CC0 MakeHuman anatomical lower-face topology supplies an actual mouth and chin.
vertices=[];polys=[];group=''
for line in (out/'MakeHuman/base.obj').read_text().splitlines():
    if line.startswith('v '):
        x,y,z=map(float,line.split()[1:]);vertices.append((x*.1,-z*.1-.055,y*.1+.871))
    elif line.startswith('g '):group=line[2:]
    elif line.startswith('f ') and group=='body':polys.append(tuple(int(q.split('/')[0])-1 for q in line.split()[1:]))
data=bpy.data.meshes.new('Clean anatomical jaw');data.from_pydata(vertices,[],polys);data.materials.append(mesh.data.materials[scalp]);jaw=bpy.data.objects.new('Clean anatomical jaw',data);bpy.context.collection.objects.link(jaw)
from mathutils.bvhtree import BVHTree
reference=BVHTree.FromPolygons(vertices,polys)
def align(p):
    if p.y>-.13:return p
    hit,normal,index,distance=reference.ray_cast(Vector((p.x,-1,p.z)),Vector((0,1,0)))
    return hit if hit is not None and hit.y<-.12 else p
# Match the retained cheek rim to the same anatomical surface before joining it.
for v in mesh.data.vertices:
    p=v.co.copy();delta=p.z-height(p)
    if -.002<delta<.022 and p.y<-.13 and any(g.group==head and g.weight>.15 for g in v.groups):
        if abs(p.x)<.022 and p.y<-.205:continue
        v.co=p.lerp(align(p),smooth(1-delta/.022))
boundary=[align(p) if not(abs(p.x)<.022 and p.y<-.205) else p for p in boundary]
mesh.data.update()
bm=bmesh.new();bm.from_mesh(data)
outside=[v for v in bm.verts if v.co.z<1.465 or v.co.z>1.59 or v.co.y>-.045 or abs(v.co.x)>.09]
bmesh.ops.delete(bm,geom=outside,context='VERTS')
for v in bm.verts:v.co.z-=height(v.co)
bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=1e-7,plane_co=(0,0,0),plane_no=(0,0,1),clear_outer=True,clear_inner=False)
for v in bm.verts:v.co.z+=height(v.co)
# Blend the top rim onto the retained elderly face, avoiding a visible geometric step.
kd=KDTree(len(boundary))
for i,v in enumerate(boundary):kd.insert(v,i)
kd.balance()
upper_rim=[]
for v in bm.verts:
    delta=height(v.co)-v.co.z
    if abs(delta)<.0001:upper_rim.append(v)
    if delta<.012:
        co,index,d=kd.find(v.co)
        if d<.04:v.co=v.co.lerp(co,smooth(1-delta/.012)*.75)
cl=bm.loops.layers.float_color.new('ScalpColor')
for f in bm.faces:
    f.smooth=True
    for l in f.loops:
        p=l.vert.co;probe=Vector((p.x,p.y,1.577));near=sorted(samples,key=lambda q:(q[0]-probe).length_squared)[:4]
        tone=skin.lerp(sum((c for _,c in near),Vector())/len(near),.55) if near else skin
        if abs(p.x)<.026 and 1.516<p.z<1.538 and p.y<-.18:
            tone=tone.lerp(Vector((.58,.36,.32)),.45)
        l[cl]=(*linear(tone),1)
rim_coordinates=[v.co.copy() for v in upper_rim]
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(data);bm.free();data.update()
jaw.vertex_groups.new(name='Head').add(list(range(len(data.vertices))),1,'REPLACE')
bpy.ops.object.select_all(action='DESELECT');mesh.select_set(True);jaw.select_set(True);bpy.context.view_layer.objects.active=mesh;bpy.ops.object.join()
bm=bmesh.new();bm.from_mesh(mesh.data);kd=KDTree(len(bm.verts));bm.verts.ensure_lookup_table()
for i,v in enumerate(bm.verts):kd.insert(v.co,i)
kd.balance()
angle=lambda p:math.atan2((p.y+.118)/.081,p.x/.067)
oldring=sorted({kd.find(p)[1] for p in boundary},key=lambda i:angle(bm.verts[i].co))
newring=sorted({kd.find(p)[1] for p in rim_coordinates},key=lambda i:angle(bm.verts[i].co))
print('BRIDGE RINGS',len(oldring),len(newring))
uv=bm.loops.layers.uv.active;cl=bm.loops.layers.float_color.get('ScalpColor');i=j=0
while i<len(oldring) or j<len(newring):
    a=oldring[i%len(oldring)];b=newring[j%len(newring)]
    advance_old=j==len(newring) or (i<len(oldring) and angle(bm.verts[oldring[(i+1)%len(oldring)]].co)+(math.tau if i+1==len(oldring) else 0)<angle(bm.verts[newring[(j+1)%len(newring)]].co)+(math.tau if j+1==len(newring) else 0))
    if advance_old:c=oldring[(i+1)%len(oldring)];i+=1;indices=(a,c,b)
    else:c=newring[(j+1)%len(newring)];j+=1;indices=(a,c,b)
    if len(set(indices))<3:continue
    try:f=bm.faces.new([bm.verts[k] for k in indices])
    except ValueError:continue
    f.material_index=scalp;f.smooth=True
    for l in f.loops:l[cl]=(*linear(skin*.96),1)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh.data);bm.free();mesh.data.update()
if mesh.data.has_custom_normals:mesh.data.normals_split_custom_set([(0,0,0)]*len(mesh.data.loops))
bpy.ops.object.select_all(action='DESELECT');mesh.select_set(True);rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(out/'DragonBaldCrew.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE',use_armature_deform_only=True,colors_type='LINEAR')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'DragonCleanCrew.blend'))
print('CREW VERTICES',len(mesh.data.vertices))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.render.resolution_x=900;scene.render.resolution_y=900;scene.render.resolution_percentage=100;scene.view_settings.view_transform='Standard'
scene.world=bpy.data.worlds.new('Clean crew studio');scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.24,.27,.28,1)
for pos,energy in [((-2,-3,3),350),((2,1,2.5),230)]:
    bpy.ops.object.light_add(type='AREA',location=pos);light=bpy.context.object;light.data.energy=energy;light.data.size=4;light.rotation_euler=(Vector((0,-.12,1.6))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add();camera=bpy.context.object;scene.camera=camera;camera.data.type='ORTHO';camera.data.ortho_scale=.40
for name,pos in [('beardless-front.png',(.10,-2,1.65)),('beardless-side.png',(.8,-1,1.65))]:
    camera.location=pos;camera.rotation_euler=(Vector((0,-.12,1.59))-camera.location).to_track_quat('-Z','Y').to_euler();scene.render.filepath=str(out/name);bpy.ops.render.render(write_still=True)
