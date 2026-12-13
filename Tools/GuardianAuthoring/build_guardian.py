"""Original Shaolin costume/rig built on CC0 MakeHuman anatomical topology.
Run in Blender. This file is the reproducible modelling source, not a runtime generator.
"""
import bpy, math, json
from pathlib import Path
from mathutils import Vector, Matrix, Quaternion
from mathutils.kdtree import KDTree
from mathutils.bvhtree import BVHTree
ROOT=Path('/Users/wangyuechen/Documents/UM Y3S2/vr_game/My_project_PICO')
SRC=ROOT/'Tools/GuardianAuthoring/source'
OUT=ROOT/'Tools/GuardianAuthoring/output';OUT.mkdir(exist_ok=True)
scene=bpy.data.scenes.get('Shaolin Guardian Workshop') or bpy.data.scenes.new('Shaolin Guardian Workshop')
bpy.context.window.scene=scene
for o in list(scene.objects):bpy.data.objects.remove(o,do_unlink=True)
verts=[];groups={};group='body'
for line in (SRC/'base.obj').read_text().splitlines():
 t=line.split()
 if not t:continue
 if t[0]=='v':verts.append(Vector(tuple(map(float,t[1:4]))))
 elif t[0]=='g':group=t[1]
 elif t[0]=='f':groups.setdefault(group,[]).append([int(x.split('/')[0])-1 for x in t[1:]])
for n,amount in [('asian-male-young.target',1),('male-athletic.target',.40),('head-age.target',.28),('chin-width.target',.12)]:
 for line in (SRC/n).read_text().splitlines():
  if not line or line.startswith('#'):continue
  t=line.split();verts[int(t[0])]+=Vector(tuple(map(float,t[1:4])))*amount
bodyids=sorted(set(i for f in groups['body'] for i in f));bottom=min(verts[i].y for i in bodyids)
scale=1.9/(max(verts[i].y for i in bodyids)-bottom)
verts=[Vector((v.x*scale,-v.z*scale,(v.y-bottom)*scale)) for v in verts]
skel=json.loads((SRC/'default.mhskel').read_text());sourceweights=json.loads((SRC/'default_weights.mhw').read_text())['weights']
def J(key):return sum((verts[i] for i in skel['joints'][key]),Vector())/len(skel['joints'][key])
def H(n):return J(skel['bones'][n]['head'])
def T(n):return J(skel['bones'][n]['tail'])
spec={
 'Hips':(H('root'),T('root'),None),
 'Spine':(H('spine05'),T('spine04'),'Hips'),
 'Chest':(H('spine03'),T('spine01'),'Spine'),
 'Neck':(H('neck01'),T('neck03'),'Chest'),
 'Head':(H('head'),T('head'),'Neck')}
remap={'root':'Hips','spine05':'Spine','spine04':'Spine','spine03':'Chest','spine02':'Chest','spine01':'Chest','neck01':'Neck','neck02':'Neck','neck03':'Neck','head':'Head'}
for side in ['L','R']:
 for name,start,end,parent in [('Shoulder','clavicle','shoulder01','Chest'),('UpperArm','upperarm01','upperarm02','Shoulder.'+side),('Forearm','lowerarm01','lowerarm02','UpperArm.'+side),('Hand','wrist','wrist','Forearm.'+side),('Thigh','upperleg01','upperleg02','Hips'),('Shin','lowerleg01','lowerleg02','Thigh.'+side),('Foot','foot','foot','Shin.'+side)]:
  spec[name+'.'+side]=(H(start+'.'+side),T(end+'.'+side),parent)
  remap[start+'.'+side]=name+'.'+side;remap[end+'.'+side]=name+'.'+side
 for finger in range(1,6):
  for part in range(1,4):
   n=f'finger{finger}-{part}.{side}';key=f'Finger{finger}_{part}.{side}'
   spec[key]=(H(n),T(n),('Hand.'+side if part==1 else f'Finger{finger}_{part-1}.{side}'));remap[n]=key
 remap['pelvis.'+side]='Hips'
 for i in range(1,5):remap[f'metacarpal{i}.{side}']='Hand.'+side
 for n in sourceweights:
  if n.startswith('toe') and n.endswith('.'+side):remap[n]='Foot.'+side
for n in skel['bones']:
 if n in remap:continue
 p=n
 while p and p not in remap:p=skel['bones'][p]['parent']
 remap[n]=remap.get(p,'Head')
weights=[{} for _ in verts]
for n,entries in sourceweights.items():
 for idx,w in entries:
  dst=remap[n];weights[idx][dst]=weights[idx].get(dst,0)+w
for i,w in enumerate(weights):
 top=sorted(w.items(),key=lambda x:-x[1])[:4];total=sum(x[1] for x in top)
 weights[i]={n:v/total for n,v in top} if total else {'Hips':1}
kd=KDTree(len(bodyids))
for i in bodyids:kd.insert(verts[i],i)
kd.balance()

def material(name,col,metal,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True
 bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
 bs.inputs['Base Color'].default_value=(*col,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
 # Subtle cast grain and woven textile, without adding geometry.
 noise=m.node_tree.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=145 if metal else 210;noise.inputs['Detail'].default_value=2
 bump=m.node_tree.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.12 if metal else .17;bump.inputs['Distance'].default_value=.001
 m.node_tree.links.new(noise.outputs['Fac'],bump.inputs['Height']);m.node_tree.links.new(bump.outputs['Normal'],bs.inputs['Normal'])
 return m
mats={50:material('Antique bronze — skin',(.38,.205,.075),.82,.34),76:material('Engraved bronze',(.12,.065,.028),.78,.48),96:material('Dark bronze eyes',(.065,.033,.018),.65,.35),120:material('Shaolin ochre woven linen',(.34,.22,.075),0,.88),146:material('Dark ochre collar',(.13,.055,.020),0,.86),173:material('Warm ivory cotton bindings',(.38,.32,.22),0,.9),197:material('Charcoal brown sash and cloth shoes',(.032,.021,.014),0,.83),222:material('Old gold stitching',(.38,.23,.07),.55,.5)}
objects=[]
def mesh(name,vs,fs,code,body_map=None):
 data=bpy.data.meshes.new(name);data.from_pydata(vs,[],fs);data.update();o=bpy.data.objects.new(name,data);scene.collection.objects.link(o);objects.append(o);o.data.materials.append(mats[code]);o['material_code']=code
 for p in data.polygons:p.use_smooth=True
 if body_map is not None:
  for new,old in enumerate(body_map):
   for n,w in weights[old].items():
    g=o.vertex_groups.get(n) or o.vertex_groups.new(name=n);g.add([new],w,'REPLACE')
 return o

def extracted(name,predicate,code):
 fs=[f for f in groups['body'] if predicate(f)];ids=sorted(set(i for f in fs for i in f));index={i:j for j,i in enumerate(ids)}
 return mesh(name,[verts[i] for i in ids],[[index[i] for i in f] for f in fs],code,ids)

def normalized_weights(values,fallback='Hips'):
 """Keep the same four-influence limit as the exported anatomical body."""
 top=sorted(((n,w) for n,w in values.items() if w>1e-8),key=lambda item:-item[1])[:4]
 total=sum(w for _,w in top)
 return {n:w/total for n,w in top} if total else {fallback:1.0}

def set_vertex_weights(obj,index,values):
 for name,weight in normalized_weights(values).items():
  group=obj.vertex_groups.get(name) or obj.vertex_groups.new(name=name)
  group.add([index],weight,'REPLACE')

def vertex_weights(obj,vertex):
 return {obj.vertex_groups[g.group].name:g.weight for g in vertex.groups}

def clipped_body_data(planes):
 """Cut continuous anatomical topology, interpolating vertices and skin weights.

 Weight thresholds must never define a garment boundary: they leave holes in
 the shoulder/armpit and turn the remaining sleeve into a hanging triangle.
 Each plane keeps dot(normal, position) <= offset. Boundary vertices are shared
 between adjacent polygons, so the torso and sleeve remain one sewn surface.
 """
 positions=[];faces=[];skin_weights=[];lookup={}
 for source_face in groups['body']:
  polygon=[(verts[i],weights[i]) for i in source_face]
  for normal,offset in planes:
   if not polygon:break
   clipped=[];previous=polygon[-1];previous_distance=normal.dot(previous[0])-offset
   for current in polygon:
    distance=normal.dot(current[0])-offset
    if (previous_distance<=0)!=(distance<=0):
     t=previous_distance/(previous_distance-distance)
     point=previous[0].lerp(current[0],t);values={}
     for name,value in previous[1].items():values[name]=values.get(name,0.0)+value*(1-t)
     for name,value in current[1].items():values[name]=values.get(name,0.0)+value*t
     clipped.append((point,normalized_weights(values)))
    if distance<=0:clipped.append(current)
    previous=current;previous_distance=distance
   polygon=clipped
  face=[]
  for point,values in polygon:
   key=tuple(round(value*10000000) for value in point)
   if key not in lookup:
    lookup[key]=len(positions);positions.append(point.copy());skin_weights.append(values)
   index=lookup[key]
   if not face or face[-1]!=index:face.append(index)
  if len(face)>1 and face[0]==face[-1]:face.pop()
  if len(set(face))>=3:faces.append(face)
 return positions,faces,skin_weights

def clipped_garment(name,planes,code):
 positions,faces,skin_weights=clipped_body_data(planes)
 obj=mesh(name,positions,faces,code)
 for index,values in enumerate(skin_weights):set_vertex_weights(obj,index,values)
 return obj

def relax_cloth_surface(obj,passes=10):
 """Remove muscle-scale surface bumps without shrinking the cloth silhouette."""
 adjacency=[set() for _ in obj.data.vertices];counts={}
 for polygon in obj.data.polygons:
  ids=list(polygon.vertices)
  for a,b in zip(ids,ids[1:]+ids[:1]):
   adjacency[a].add(b);adjacency[b].add(a)
   key=tuple(sorted((a,b)));counts[key]=counts.get(key,0)+1
 boundary={i for edge,count in counts.items() if count==1 for i in edge}
 positions=[vertex.co.copy() for vertex in obj.data.vertices]
 # Paired positive/negative Laplacian steps suppress detail while retaining
 # volume. Cuffs, neckline and trouser hems retain their authored openings.
 for _ in range(passes):
  for factor in (.50,-.53):
   previous=positions;positions=[]
   for index,point in enumerate(previous):
    neighbours=adjacency[index]
    if index in boundary or not neighbours:positions.append(point);continue
    average=sum((previous[i] for i in neighbours),Vector())/len(neighbours)
    positions.append(point+(average-point)*factor)
 for vertex,position in zip(obj.data.vertices,positions):vertex.co=position
 obj.data.update()

def barycentric_weights(point,a,b,c):
 ab=b-a;ac=c-a;ap=point-a
 d00=ab.dot(ab);d01=ab.dot(ac);d11=ac.dot(ac)
 denominator=d00*d11-d01*d01
 if abs(denominator)<1e-14:return (1.0,0.0,0.0)
 v=(d11*ap.dot(ab)-d01*ap.dot(ac))/denominator
 w=(d00*ap.dot(ac)-d01*ap.dot(ab))/denominator
 # The BVH returns a point on the triangle; trim only numerical edge errors.
 result=[max(0.0,1.0-v-w),max(0.0,v),max(0.0,w)];total=sum(result)
 return tuple(value/total for value in result)

def surface_weight_sampler(obj):
 """Bind sewn details to their garment's triangles, not to nearby limbs."""
 obj.data.calc_loop_triangles()
 positions=[v.co.copy() for v in obj.data.vertices]
 triangles=[tuple(t.vertices) for t in obj.data.loop_triangles]
 source=[vertex_weights(obj,v) for v in obj.data.vertices]
 surface=BVHTree.FromPolygons(positions,triangles,all_triangles=True)
 def sample(point):
  nearest,_,index,_=surface.find_nearest(point)
  if nearest is None:raise RuntimeError('Cannot bind cloth detail to '+obj.name)
  triangle=triangles[index]
  factors=barycentric_weights(nearest,*(positions[i] for i in triangle));result={}
  for i,factor in zip(triangle,factors):
   for name,weight in source[i].items():result[name]=result.get(name,0.0)+factor*weight
  return normalized_weights(result)
 return surface,sample

def bind_surface(obj,sample):
 for vertex in obj.data.vertices:set_vertex_weights(obj,vertex.index,sample(obj.matrix_world@vertex.co))

def garment_edge_rims(obj,thickness=.004):
 """Give the open neck, sleeves and hem thickness without doubling the whole shirt."""
 counts={};directions={}
 for polygon in obj.data.polygons:
  indices=list(polygon.vertices)
  for a,b in zip(indices,indices[1:]+indices[:1]):
   key=tuple(sorted((a,b)));counts[key]=counts.get(key,0)+1;directions[key]=(a,b)
 edges=[directions[edge] for edge,count in counts.items() if count==1]
 ids=sorted({index for edge in edges for index in edge});lookup={old:i for i,old in enumerate(ids)}
 if not ids:return
 positions=[]
 for old in ids:
  vertex=obj.data.vertices[old]
  positions.extend((vertex.co.copy(),vertex.co-vertex.normal*thickness))
 faces=[(lookup[a]*2,lookup[b]*2,lookup[b]*2+1,lookup[a]*2+1) for a,b in edges]
 rim=mesh('Turned tunic sleeve, neck and hem edges',positions,faces,120)
 for i,old in enumerate(ids):
  values=vertex_weights(obj,obj.data.vertices[old]);set_vertex_weights(rim,i*2,values);set_vertex_weights(rim,i*2+1,values)

def waist_weights(height):
 t=max(0.0,min(1.0,(height-H('root').z-.015)/.20));t=t*t*(3-2*t)
 return {'Hips':1.0-.8*t,'Spine':.8*t}

headbase=H('neck01').z-.035
def exposed_skin_face(face):
 centre=sum((verts[i] for i in face),Vector())/len(face)
 if centre.z>headbase:return True
 # Retain the small chest triangle inside the open crossing collar, but no
 # buried shoulder/pectoral patches that can poke through during punches.
 if centre.z>H('neck01').z-.17 and abs(centre.x)<.095 and centre.y<.02:return True
 return abs(centre.x)>.260 and sum(sum(w for n,w in weights[i].items() if n.startswith(('UpperArm','Forearm','Hand','Finger'))) for i in face)/len(face)>.20
skin=extracted('Sculpted face, neck and anatomical hands',exposed_skin_face,50)
sub=skin.modifiers.new('Face and finger surface refinement','SUBSURF');sub.levels=1
bpy.context.view_layer.objects.active=skin;skin.select_set(True);bpy.ops.object.modifier_apply(modifier=sub.name);skin.select_set(False)

def tube(name,points,rx,ry,code,rings=42,sides=48,fold=.006,caps=True):
 vs=[];fs=[]
 for j in range(rings):
  q=j/(rings-1)*(len(points)-1);seg=min(len(points)-2,int(q));t=q-seg
  c=Vector(points[seg]).lerp(Vector(points[seg+1]),t);axis=(Vector(points[seg+1])-Vector(points[seg])).normalized()
  u=axis.cross(Vector((0,1,0))).normalized();v=axis.cross(u).normalized()
  a=rx[seg]*(1-t)+rx[seg+1]*t;b=ry[seg]*(1-t)+ry[seg+1]*t
  for k in range(sides):
   angle=k*math.tau/sides;crease=fold*(.65*math.sin(7*angle+q*1.4)+.3*math.sin(13*angle-q*3))*min(1,6*j/(rings-1),6*(1-j/(rings-1)))
   vs.append(c+u*math.cos(angle)*(a+crease)+v*math.sin(angle)*(b+crease))
   if j: A=(j-1)*sides+k;B=(j-1)*sides+(k+1)%sides;fs.append((A,B,B+sides,A+sides))
 if caps:fs += [tuple(range(sides-1,-1,-1)),tuple((rings-1)*sides+k for k in range(sides))]
 return mesh(name,vs,fs,code)

hip=H('root').z;chest=H('spine01').z;neck=H('neck01').z
# One continuous bodice/shoulder/short-sleeve surface with clean cuff openings.
# The cuff plane lies partway along the A-pose upper arm; unlike a skin-weight
# mask it does not cut holes wherever the shoulder blends into the chest.
cuff_x=H('upperarm01.L').x+.72*(H('lowerarm01.L').x-H('upperarm01.L').x)
tunic=clipped_garment('Cross collar tunic',[(Vector((0,0,-1)),-(hip-.045)),(Vector((0,0,1)),neck-.025),(Vector((1,0,0)),cuff_x),(Vector((-1,0,0)),cuff_x)],120)
relax_cloth_surface(tunic,16)
# Snapshot normals BEFORE modifying any coordinates: Blender recalculates lazy
# normals after edits. Reading them mid-loop makes each following vertex inflate
# from an already deformed neighbour, creating the observed ball-like bumps.
tunic_rest=[(vertex.co.copy(),vertex.normal.copy(),vertex_weights(tunic,vertex)) for vertex in tunic.data.vertices]
for vertex,(co,normal,values) in zip(tunic.data.vertices,tunic_rest):
 torso=min(1.0,sum(values.get(name,0.0) for name in ['Hips','Spine','Chest']))
 # Ease the fabric away from the body without forcing the armpit/sleeve onto
 # a separate elliptical cylinder. The same continuous topology bends together.
 co+=normal*(.022+.007*torso)
 co.x*=1+.035*torso;co.y*=1+.05*torso
 # A tailored cloth envelope suppresses pectoral/abdominal outlines. Fade by
 # torso weights and height so the continuous shoulder/armpit is never cut.
 height=max(0,min(1,(co.z-hip)/.43));rx=.202+.014*height;ry=.125+.008*height
 theta=math.atan2((co.y-.018)/ry,co.x/rx)
 envelope=Vector((rx*math.cos(theta),.018+ry*math.sin(theta),co.z))
 top=max(0,min(1,(1.52-co.z)/.13));top=top*top*(3-2*top)
 co=co.lerp(envelope,.90*torso*torso*top)
 # Shape an actual V opening rather than leaving a wide crew-neck behind a
 # decorative diagonal strip. The height mapping stays monotone (no folds).
 front=max(0,min(1,(.025-co.y)/.06))
 notch=max(0,1-abs(co.x-.012)/.108)*front
 neck_band=max(0,min(1,(co.z-(neck-.20))/.175))
 co.z-=.135*notch*neck_band
 co.y+=.0025*torso*math.sin(co.x*34+co.z*18)
 vertex.co=co
 if values.get('Neck',0)+values.get('Head',0)>0:
  collar_values=dict(values);collar_values['Chest']=collar_values.get('Chest',0)+collar_values.pop('Neck',0)+collar_values.pop('Head',0)
  for index in [assignment.group for assignment in vertex.groups]:tunic.vertex_groups[index].remove([vertex.index])
  set_vertex_weights(tunic,vertex.index,collar_values)
 # Turn the A-pose vertical cuts into round sleeve openings perpendicular to
 # the upper arm. A graded transition keeps the shoulder sewn to the bodice.
for vertex,(original,_,_) in zip(tunic.data.vertices,tunic_rest):
 if abs(original.x)<=cuff_x-.065:continue
 side='L' if original.x>0 else 'R';shoulder=H('upperarm01.'+side)
 axis=H('lowerarm01.'+side)-shoulder;end=shoulder+axis*.72;axis.normalize()
 radial=vertex.co-end;radial-=axis*radial.dot(axis)
 if radial.length<.0001:continue
 target=end+radial.normalized()*.079
 t=max(0,min(1,(abs(original.x)-(cuff_x-.065))/.065));t=t*t*(3-2*t)
 vertex.co=vertex.co.lerp(target,t)
relax_cloth_surface(tunic,6)
sub=tunic.modifiers.new('Tailored smooth cloth','SUBSURF');sub.levels=2
bpy.context.view_layer.objects.active=tunic;tunic.select_set(True);bpy.ops.object.modifier_apply(modifier=sub.name);tunic.select_set(False)
# Subdivision interpolates the original anatomical weights. Keep them: replacing
# them with nearest-body weights lets an inflated sleeve attach to the chest.
garment_edge_rims(tunic)
for side in ['L','R']:
 a=H('upperleg01.'+side);k=H('lowerleg01.'+side);f=H('foot.'+side)
 # Continuous calf wraps, following the tapered shin.
 start=k.lerp(f,.48);end=f+Vector((0,0,.015))
 wrap=tube('Calf wrapping '+side,[start,end],[.097,.078],[.091,.073],173,20,40,.0015)
 for vertex in wrap.data.vertices:set_vertex_weights(wrap,vertex.index,{'Shin.'+side:1.0})
 # Rounded stitched cloth shoes, with a separate sole and no exposed toe shapes.
 centre=H('foot.'+side)+Vector((0,-.065,-.020))
 vs=[];fs=[];nr=20;ns=40
 for row in range(nr+1):
  lat=-math.pi/2+math.pi*row/nr
  for col in range(ns):
   a=math.tau*col/ns
   vs.append((centre.x+.063*math.cos(lat)*math.cos(a),centre.y+.139*math.cos(lat)*math.sin(a),max(.019,centre.z+.054*math.sin(lat))))
   if row:
    k0=(row-1)*ns+col;k1=(row-1)*ns+(col+1)%ns;fs.append((k0,k1,k1+ns,k0+ns))
 shoe=mesh('Rounded cloth shoe '+side,vs,fs,197)
 for vertex in shoe.data.vertices:set_vertex_weights(shoe,vertex.index,{'Foot.'+side:1.0})
 # The closed fist will be an animated hand, not a cylinder at the wrist.

def curve(name,points,radius,code):
 cu=bpy.data.curves.new(name,'CURVE');cu.dimensions='3D';cu.resolution_u=2;cu.bevel_depth=radius;cu.bevel_resolution=3
 sp=cu.splines.new('POLY');sp.points.add(len(points)-1)
 for p,co in zip(sp.points,points):p.co=(*co,1)
 o=bpy.data.objects.new(name,cu);scene.collection.objects.link(o);o.data.materials.append(mats[code]);o['material_code']=code
 bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.convert(target='MESH');o.select_set(False);objects.append(o)
 return o
# The trousers are an open-waisted continuous pelvis/crotch/two-leg garment.
# Intersecting capped tubes left horizontal lid faces and a flat seat panel that
# folded out of the waistband when the hips bent. No caps or rigid cover panels.
hem_height=H('lowerleg01.L').lerp(H('foot.L'),.50).z
pants=clipped_garment('Pleated trousers — continuous crotch',[(Vector((0,0,-1)),-hem_height),(Vector((0,0,1)),hip+.10),(Vector((1,0,0)),.35),(Vector((-1,0,0)),.35)],120)
relax_cloth_surface(pants,16)
pants_rest=[(vertex.co.copy(),vertex.normal.copy(),vertex_weights(pants,vertex)) for vertex in pants.data.vertices]
for vertex,(co,normal,values) in zip(pants.data.vertices,pants_rest):
 original_x=co.x
 leg=min(1.0,sum(weight for name,weight in values.items() if name.startswith(('Thigh.','Shin.'))))
 co+=normal*(.023+.012*leg)
 # Preserve space between the thighs instead of inflating both inner panels
 # through the centre plane. The existing anatomical crotch stays connected.
 if co.z<hip-.10 and abs(original_x)>.008:
  co.x=max(.008,co.x) if original_x>0 else min(-.008,co.x)
 co.y+=.0035*leg*math.sin(co.x*38+co.z*12)
 vertex.co=co
 # Original body weights already follow the correct hip/knee; trim stray
 # opposite-leg influences only outside the actual central crotch seam.
 if abs(original_x)>.035:
  other='.R' if original_x>0 else '.L'
  trimmed={name:weight for name,weight in values.items() if not (name.startswith(('Thigh.','Shin.','Foot.')) and name.endswith(other))}
  for group_index in [assignment.group for assignment in vertex.groups]:pants.vertex_groups[group_index].remove([vertex.index])
  set_vertex_weights(pants,vertex.index,trimmed)
relax_cloth_surface(pants,10)
sub=pants.modifiers.new('Continuous cloth knee and crotch loops','SUBSURF');sub.levels=1
bpy.context.view_layer.objects.active=pants;pants.select_set(True);bpy.ops.object.modifier_apply(modifier=sub.name);pants.select_set(False)
# A hip-length wrap hem matching the approved Shaolin uniform. Four overlapping
# flexible quarters leave movement vents; each lower quarter follows its thigh,
# so the garment bends with a kneeling leg instead of behaving as a rigid plate.
skirt_panels=[]
for quarter in range(4):
 vs=[];fs=[];rows=17;columns=19;side='L' if quarter<2 else 'R'
 for row in range(rows):
  t=row/(rows-1);z=hip+.065-.31*t;rx=.216+.055*t;ry=.146+.036*t
  for col in range(columns):
   angle=quarter*math.pi/2-.025+(math.pi/2+.05)*col/(columns-1)
   fold=.0025*math.sin(angle*9)*math.sin(math.pi*t)
   vs.append(((rx+fold)*math.sin(angle),-(ry+fold)*math.cos(angle),z+.009*math.cos(angle)*t))
   if row and col:n=row*columns+col;fs.append((n-columns-1,n-1,n,n-columns))
 panel=mesh('Flexible wrap hem '+str(quarter+1),vs,fs,120);skirt_panels.append(panel)
 for vertex in panel.data.vertices:
  t=max(0,min(1,((hip+.065-vertex.co.z)/.31-.05)/.55));t=t*t*(3-2*t)
  set_vertex_weights(panel,vertex.index,{'Hips':1-t,'Thigh.'+side:t})
# A broad diagonal lapel and a shorter underlap; sampled on the garment surface.
bvh,tunic_weights=surface_weight_sampler(tunic)
waist_surfaces=[(bvh,tunic_weights),surface_weight_sampler(pants)]+[surface_weight_sampler(panel) for panel in skirt_panels]
for side in [-1,1]:
 pts=[]
 for i in range(40):
  t=i/39;end=.94 if side==-1 else .30
  z=neck-.045-(neck-hip-.14)*t*end
  x=(-.082+.28*t*end) if side==-1 else (.082-.19*t*end)
  hit=bvh.ray_cast(Vector((x,-.8,z)),Vector((0,1,0)))
  y=hit[0].y-.008 if hit[0] is not None else -.13
  pts.append((x,y,z))
 # Flat ribbon with a rolled edge, rather than a tube crossing through the cloth.
 vs=[];fs=[]
 for i,(x,y,z) in enumerate(pts):
  for edge in range(5):
   dx=(edge/4-.5)*.05
   hit=bvh.ray_cast(Vector((x+dx,-.8,z)),Vector((0,1,0)))
   yy=hit[0].y-.009-.003*math.sin(edge/4*math.pi) if hit[0] is not None else y
   vs.append((x+dx,yy,z))
   if i and edge: n=i*5+edge;fs.append((n-6,n-5,n,n-1))
 lapel=mesh('Folded cross collar '+str(side),vs,fs,146);bind_surface(lapel,tunic_weights)
 piping=curve('Collar stitched piping '+str(side),[(x,y-.004,z) for x,y,z in pts],.002,173);bind_surface(piping,tunic_weights)
def fitted_waist_point(point,offset=.010):
 radial=Vector((point.x,point.y,0)).normalized();origin=Vector((0,0,point.z))+radial*.8
 hits=[surface.ray_cast(origin,-radial) for surface,_ in waist_surfaces]
 hits=[hit for hit in hits if hit[0] is not None]
 hit=min(hits,key=lambda hit:hit[3]) if hits else None
 return hit[0]+radial*offset if hit else point.copy()

def fitted_waist_weights(point):
 surface,sample=min(waist_surfaces,key=lambda entry:entry[0].find_nearest(point)[3])
 values=sample(point);values={name:weight for name,weight in values.items() if name in {'Hips','Spine'}}
 return values or waist_weights(point.z)

sash=tube('Wrapped waist sash',[(0,0,hip+.03),(0,0,hip+.10),(0,0,hip+.16)],[.265,.260,.254],[.195,.190,.185],197,16,64,.003,caps=False)
for vertex in sash.data.vertices:
 vertex.co=fitted_waist_point(vertex.co)
 set_vertex_weights(sash,vertex.index,fitted_waist_weights(vertex.co))
for row in range(3):
 height=hip+.045+row*.045;u=(height-hip-.03)/.13
 piping=curve('Sash folded edge '+str(row),[fitted_waist_point(Vector(((.265-.011*u)*math.sin(i*math.tau/96),(.195-.010*u)*math.cos(i*math.tau/96),height)),.013) for i in range(97)],.003,146)
 for vertex in piping.data.vertices:
  set_vertex_weights(piping,vertex.index,fitted_waist_weights(vertex.co))
# Flat double-sided cloth ties, attached to the sash rather than either thigh.
# They have a shallow fold and tapered tips; no runtime cloth solver is required.
for side in [-1,1]:
 vs=[];fs=[];rows=25
 anchor=fitted_waist_point(Vector((-.14,-.176,hip+.10)),.025)
 for i in range(rows):
  t=i/(rows-1);x=anchor.x+side*(.016+.034*t);y=anchor.y-.035*t-.014*math.sin(math.pi*t);z=anchor.z-.28*t
  width=.034*(1-.30*t)
  for edge in range(3):
   across=edge/2-.5;vs.append((x+across*width,y-.003*math.cos(across*math.pi)*math.sin(math.pi*t),z+side*across*.006))
   if i and edge:n=i*3+edge;fs.append((n-4,n-3,n,n-1))
 tie=mesh('Sash hanging tie '+str(side),vs,fs,197)
 for vertex in tie.data.vertices:set_vertex_weights(tie,vertex.index,waist_weights(hip+.10))
 thickness=tie.modifiers.new('Folded ribbon thickness','SOLIDIFY');thickness.thickness=.003;thickness.offset=0
 bpy.context.view_layer.objects.active=tie;tie.select_set(True);bpy.ops.object.modifier_apply(modifier=thickness.name);tie.select_set(False)
# Add small sculpted bronze eyes seated inside the anatomical sockets.
for side in ['l','r']:
 ids=sorted(set(i for f in groups['joint-'+side+'-eye'] for i in f));c=sum((verts[i] for i in ids),Vector())/len(ids)
 bpy.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=16,radius=1,location=c)
 o=bpy.context.object;o.name='Cast eye '+side;o.scale=(.0125,.013,.0125);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(mats[96]);o['material_code']=96;objects.append(o)
 for p in o.data.polygons:p.use_smooth=True

armdata=bpy.data.armatures.new('Shaolin anatomical skeleton');rig=bpy.data.objects.new('ShaolinGuardian',armdata);scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
for n,(head,tail,parent) in spec.items():
 b=armdata.edit_bones.new(n);b.head=head;b.tail=tail
 if (tail-head).length<.008:b.tail=head+Vector((0,0,.025))
 b.align_roll(Vector((0,-1,0)))
for n,(_,_,parent) in spec.items():
 if parent:armdata.edit_bones[n].parent=armdata.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT');rig.select_set(False)
for obj in objects:
 if not obj.vertex_groups:
  for vertex in obj.data.vertices:
   co=obj.matrix_world@vertex.co;near=kd.find_n(co,3);acc={}
   for _,idx,dist in near:
    fac=1/max(.003,dist)**3
    for n,w in weights[idx].items():acc[n]=acc.get(n,0)+fac*w
   top=sorted(acc.items(),key=lambda x:-x[1])[:4];total=sum(w for n,w in top)
   for n,w in top:
    g=obj.vertex_groups.get(n) or obj.vertex_groups.new(name=n);g.add([vertex.index],w/total,'REPLACE')
 mod=obj.modifiers.new('Anatomical skinning','ARMATURE');mod.object=rig;obj.parent=rig
 # Store semantic material indices for the single-material Unity shader.
 color=obj.data.color_attributes.new(name='MaterialCode',type='FLOAT_COLOR',domain='CORNER')
 for c in color.data:c.color=(obj['material_code']/255,0,0,1)
# Studio lighting for actual model review.
world=bpy.data.worlds.new('Guardian studio');world.use_nodes=True
next(n for n in world.node_tree.nodes if n.type=='BACKGROUND').inputs[0].default_value=(.10,.115,.14,1);scene.world=world
for name,loc,power,size in [('Key',(3,-4,5),550,4),('Fill',(-3,-2,3),300,3),('Rim',(2,3,4),650,3)]:
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
camd=bpy.data.cameras.new('Review');cam=bpy.data.objects.new('Review',camd);scene.collection.objects.link(cam);cam.location=(2.7,-4.5,2.1);cam.rotation_euler=(Vector((0,0,1))-cam.location).to_track_quat('-Z','Y').to_euler();camd.lens=64;scene.camera=cam
scene.render.resolution_x=800;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.fps=60
scene.view_settings.view_transform='AgX'
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'ShaolinGuardian.blend'))
print('MODEL',len(objects),'pieces',sum(len(o.data.polygons) for o in objects),'faces',len(spec),'bones')
print('JOINTS',[(n,tuple(round(v,3) for v in a)) for n,(a,b,p) in spec.items() if n in ['Hips','Chest','Head','UpperArm.L','Forearm.L','Hand.L','Thigh.L','Shin.L','Foot.L']])
