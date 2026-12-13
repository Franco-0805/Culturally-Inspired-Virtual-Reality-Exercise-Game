import bpy,math,random
from pathlib import Path
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True);rand=random.Random(27);parts=[]
material=bpy.data.materials.new('Weathered timber shingles');material.diffuse_color=(.42,.23,.12,1)
def box(name,location,size,rotation=(0,0,0),bevel=.005):
 bpy.ops.mesh.primitive_cube_add(size=1,location=location,rotation=rotation);obj=bpy.context.object;obj.name=name;obj.dimensions=size;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);obj.data.materials.append(material)
 if bevel:
  mod=obj.modifiers.new('Worn shingle edges','BEVEL');mod.width=bevel;mod.segments=1;bpy.context.view_layer.objects.active=obj;bpy.ops.object.modifier_apply(modifier=mod.name)
 # Vary the existing CC0 wood-map region per tile, keeping the source texture untouched.
 if obj.data.uv_layers.active:
  u,v=rand.random(),rand.random()
  for loop in obj.data.uv_layers.active.data:loop.uv.x=loop.uv.x*.38+u;loop.uv.y=loop.uv.y*.62+v
 parts.append(obj);return obj
pitch=math.atan2(1.65,3.3)
for side in [-1,1]:
 box('Continuous weatherproof roof underlay',(0,side*1.65,.825),(8.9,math.hypot(3.3,1.65),.045),(-side*pitch,0,0))
 for row in range(9):
  y=(row+.5)*3.3/9;z=1.65*(1-y/3.3)+.035+(9-row)*.002
  for col in range(23):
   x=-4.4+(col+.5)*8.8/23
   box('Individual cedar roof shingle',(x,side*y,z),(8.8/23-.008,.50,.026),(-side*pitch,0,0),.004)
for side in [-1,1]:box('Deep timber eave fascia',(0,side*3.32,.015),(9.1,.10,.20),bevel=.012)
box('Raised timber ridge',(0,0,1.70),(9.25,.16,.17),bevel=.025)
for side in [-1,1]:
 for roofside in [-1,1]:box('Gable rake carved edging',(side*4.45,roofside*1.65,.85),(.13,math.hypot(3.3,1.65)+.1,.15),(-roofside*pitch,0,0),.012)
bpy.ops.object.select_all(action='DESELECT')
for obj in parts:obj.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();obj=bpy.context.object;obj.name='DetailedTimberGableRoof'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
# FBX itself is a source model; the Unity builder bakes its import transform before sizing variants.
out=Path(r'D:\Bussiness\unity\.lantern-work\ForestRefinement\TimberGableRoof');out.mkdir(exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'DetailedTimberGableRoof.blend'))
bpy.ops.export_scene.fbx(filepath=str(out/'DetailedTimberGableRoof.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False)
print('TIMBER ROOF TRIANGLES',sum(len(p.vertices)-2 for p in obj.data.polygons))
