"""Keyed Shaolin choreography: weight transfer, planted stance and short strikes.
Blender rig/skin are authored and baked here; Unity only plays the resulting clips.
"""
import bpy, math
from mathutils import Vector, Quaternion, Matrix, Euler
from pathlib import Path
ROOT=Path('/Users/wangyuechen/Documents/UM Y3S2/vr_game/My_project_PICO')
import importlib.util
_thumb_spec=importlib.util.spec_from_file_location('guardian_hand_pose',ROOT/'Tools/GuardianAuthoring/guardian_hand_pose.py')
_thumb_module=importlib.util.module_from_spec(_thumb_spec);_thumb_spec.loader.exec_module(_thumb_module)
pose_thumb=_thumb_module.pose_thumb
scene=bpy.context.scene;rig=bpy.data.objects['ShaolinGuardian'];bones=rig.data.bones
for act in list(bpy.data.actions):
 if act.name.startswith('SG_'):bpy.data.actions.remove(act)
rig.animation_data_clear()
rest={b.name:b.matrix_local.copy() for b in bones}
def v(x,h,f):return Vector((x,-f,h))
def q(pitch=0,yaw=0,roll=0):return Euler(tuple(math.radians(x) for x in (pitch,roll,-yaw)),'XYZ').to_quaternion()
def ease(t):t=max(0,min(1,t));return t*t*(3-2*t)
def guard():return dict(hip=v(0,.93,0),angle=Vector((5,-9,-1)),pelvis=Vector((1,-4,0)),lh=v(.22,1.40,.32),rh=v(-.24,1.30,.27),lf=v(.23,.082,.19),rf=v(-.23,.082,-.18),lheel=0.,rheel=0.,lyaw=0.,ryaw=0.,lpitch=0.,rpitch=0.,fist_bend=18.,lextend=0.,rextend=0.,lg=1.,rg=1.,ld=v(0,.85,.3),rd=v(0,.6,.6),lp=v(-1,0,0),rp=v(1,0,0),head=0.)
exec(compile((ROOT/'Tools/GuardianAuthoring/guardian_evade.py').read_text(),'guardian_evade.py','exec'))
def mix(a,b,t):
 result={k:(a[k].lerp(b[k],t) if isinstance(a[k],Vector) else a[k]*(1-t)+b[k]*t) for k in a}
 # Interpolate the entire palm frame. Independent normal/direction lerps can
 # become parallel mid-transition and flip a wrist as the character rises.
 for side in ['l','r']:
  orientation=frame(a[side+'d'],a[side+'p']).slerp(frame(b[side+'d'],b[side+'p']),t)
  result[side+'d']=orientation@Vector((0,1,0));result[side+'p']=orientation@Vector((0,0,1))
 return result
def change(a,**kw):return dict(a,**kw)
def keys(frames,t):
 for i in range(len(frames)-1):
  a,pa=frames[i];b,pb=frames[i+1]
  if t<=b:return mix(pa,pb,ease((t-a)/(b-a)))
 return frames[-1][1]
def ground():return change(guard(),hip=v(.025,.17,-.02),pelvis=Vector((-76,0,8)),angle=Vector((-84,0,8)),lh=v(.35,.13,-.36),rh=v(-.32,.11,-.41),lf=v(.23,.095,.66),rf=v(-.24,.095,.71),lg=0.,rg=0.,ld=v(0,0,-1),rd=v(0,0,-1),lp=v(0,-1,0),rp=v(0,-1,0),head=0)
def choreo(name,t):
 g=guard()
 if name in ('StepLeft','StepRight'):return evade_step(name,t)
 if name=='Guard':
  g['hip'].z+=.004*math.sin(t*math.tau);return g
 if name=='Run':
  a=math.sin(t*math.tau)
  g.update(hip=v(.015*a,.84+.032*abs(a),.025),angle=Vector((10,-8*a,3*a)),lh=v(.24,1.25,.29+.12*a),rh=v(-.24,1.25,.29-.12*a))
  def foot(x,ph):
   if ph<.60:return v(x,.082,.365-.73*ph/.60)
   f=(ph-.60)/.4;return v(x,.082+.15*math.sin(math.pi*f),-.365+.73*ease(f))
  g['lf']=foot(.19,t%1);g['rf']=foot(-.19,(t+.5)%1);return g
 if name=='Salute':
  sal=change(g,hip=v(0,.97,0),pelvis=Vector((0,0,0)),angle=Vector((4,0,0)),lh=v(.045,1.35,.39),rh=v(-.07,1.32,.36),lf=v(.16,.082,.015),rf=v(-.16,.082,-.015),lg=0,rg=1,ld=v(-.1,1,.1),rd=v(.8,.4,.2),lp=v(-1,0,0),rp=v(0,0,1))
  bow=change(sal,angle=Vector((14,0,0)),head=8)
  return keys([(0,g),(.22,sal),(.48,bow),(.72,sal),(1,g)],t)
 if name in ['Mountain','Wind','Awakened']:
  if name=='Mountain':
   # Positive yaw sends the right shoulder BACK in this coordinate system.
   # Load only slightly, then bring the rear hip/shoulder forward together.
   pre=change(g,hip=v(-.012,.92,-.012),pelvis=Vector((1,3,0)),angle=Vector((5,7,0)),rh=v(-.23,1.32,.26),lh=v(.20,1.47,.36),fist_bend=8.)
   hit=change(g,hip=v(.018,.92,.065),pelvis=Vector((3,-18,0)),angle=Vector((7,-27,0)),rh=v(-.10,1.43,.67),lh=v(.20,1.52,.38),rd=v(0,0,1),rp=v(0,-1,0),rpitch=12.,ryaw=-18.,fist_bend=5.,rextend=1.)
  elif name=='Wind':
   pre=change(g,hip=v(.01,.92,-.008),pelvis=Vector((1,-7,0)),angle=Vector((5,-13,0)),lh=v(.20,1.42,.30),rh=v(-.20,1.48,.35),fist_bend=8.)
   hit=change(g,hip=v(-.012,.92,.055),pelvis=Vector((2,10,0)),angle=Vector((6,19,0)),lh=v(.10,1.43,.66),rh=v(-.20,1.50,.37),ld=v(0,0,1),lp=v(0,-1,0),lpitch=4.,lyaw=8.,fist_bend=5.,lextend=1.)
  else:
   pre=change(g,hip=v(0,.90,-.015),pelvis=Vector((1,0,0)),angle=Vector((5,0,0)),lh=v(.19,1.35,.27),rh=v(-.19,1.35,.27),lg=0,rg=0,ld=v(0,1,.15),rd=v(0,1,.15),lp=v(0,0,1),rp=v(0,0,1))
   hit=change(g,hip=v(0,.93,.10),pelvis=Vector((4,0,0)),angle=Vector((9,0,0)),lh=v(.20,1.38,.64),rh=v(-.20,1.38,.64),ld=v(0,1,.15),rd=v(0,1,.15),lg=0,rg=0,lp=v(0,0,1),rp=v(0,0,1),rpitch=10.,lextend=1.,rextend=1.)
  # The hip leads one continuous acceleration; no zero-velocity
  # intermediate key halfway through extending the fist.
  if t<=.20:return mix(g,pre,ease(t/.20))
  if t<=.45:
   u=(t-.20)/.25;result=mix(pre,hit,ease(u))
   result['pelvis']=pre['pelvis'].lerp(hit['pelvis'],ease(min(1,u*1.4)))
   result['angle']=pre['angle'].lerp(hit['angle'],ease(min(1,u*1.12)))
   return result
  if t<=.76:return mix(hit,g,ease((t-.45)/.31))
  return g
 if name=='Palm':
  # Sink and open one hand low, then transfer the weight forward and up.
  # Interpolate the wrist limit along with the fingers, so opening the hand
  # cannot switch the wrist from the closed-fist limit in a single frame.
  g=change(g,rbend=18.)
  coil=change(g,hip=v(-.045,.83,-.035),pelvis=Vector((4,5,-3)),angle=Vector((10,10,-4)),
    rh=v(-.315,1.04,.26),lh=v(.17,1.46,.40),rg=0.,rd=v(.12,.94,.30),rp=v(.28,0,1),rbend=55.)
  press=change(g,hip=v(.035,.89,.105),pelvis=Vector((4,-15,1)),angle=Vector((11,-22,2)),
    rh=v(-.095,1.32,.825),lh=v(.23,1.53,.39),rg=0.,rd=v(.06,1,.27),rp=v(.1,0,1),
    rpitch=14.,ryaw=-15.,rbend=65.,fist_bend=9.)
  recover=change(g,hip=v(.01,.89,.035),pelvis=Vector((2,-8,0)),angle=Vector((7,-12,1)),
    rh=v(-.235,1.42,.43),lh=v(.22,1.49,.36),rg=.12,rd=v(.07,1,.2),rp=v(.6,0,1),rbend=53.)
  if t<=.24:return mix(g,coil,ease(t/.24))
  if t<=.48:
   u=(t-.24)/.24;result=mix(coil,press,ease(u))
   result['pelvis']=coil['pelvis'].lerp(press['pelvis'],ease(min(1,u*1.28)))
   result['angle']=coil['angle'].lerp(press['angle'],ease(min(1,u*1.12)))
   return result
  return keys([(.48,press),(.74,recover),(.94,g)],t)
 if name=='Cross':
  # Two opposing rotations in one continuous phrase. The leading hand is
  # already returning to guard before the other hand finishes extending.
  load=choreo('Wind',.20)
  first=choreo('Wind',.45)
  second=choreo('Mountain',.45)
  if t<=.13:return mix(g,load,ease(t/.13))
  if t<=.30:return mix(load,first,ease((t-.13)/.17))
  if t<=.59:
   u=(t-.30)/.29
   result=mix(first,second,ease(u))
   result['pelvis']=first['pelvis'].lerp(second['pelvis'],ease(min(1,u*1.18)))
   for tag,fraction in [('l',u/.78),('r',(u-.19)/.81)]:
    arm=mix(first,second,ease(fraction))
    for attr in ['h','d','p','extend']:result[tag+attr]=arm[tag+attr]
   return result
  return mix(second,g,ease((t-.59)/.29))
 if name=='Sweep':
  # The left arm opens wide and travels across the front on a continuous
  # curved path. Keep the elbow clear of the ribs as the palm crosses.
  g=change(g,lbend=18.,lpole=v(.55,-.8,-.12))
  open_side=change(g,hip=v(.045,.87,-.035),pelvis=Vector((3,-13,2)),angle=Vector((8,-19,4)),
    lh=v(.54,1.33,.30),rh=v(-.20,1.46,.37),lg=0.,ld=v(.05,1,.22),lp=v(-1,0,.45),
    lbend=54.,lpole=v(.82,-.55,-.10),rpitch=5.,ryaw=-5.)
  across=change(g,hip=v(-.045,.90,.085),pelvis=Vector((4,17,-2)),angle=Vector((9,30,-3)),
    lh=v(-.18,1.36,.67),rh=v(-.30,1.51,.36),lg=0.,ld=v(-.32,.9,.19),lp=v(-.9,-.14,.62),
    lbend=61.,lpole=v(.96,-.32,-.16),lpitch=9.,lyaw=13.)
  if t<=.26:return mix(g,open_side,ease(t/.26))
  if t<=.64:
   u=ease((t-.26)/.38);result=mix(open_side,across,u)
   result['lh']+=v(0,.048,.276)*math.sin(math.pi*u)
   return result
  return mix(across,g,ease((t-.64)/.31))
 if name=='Kick':
  # Balance on the planted lead sole before the rear shoe leaves the floor.
  # Fold the knee again before placing the foot back in its original stance.
  g=change(g,rfree=0.,rknee=v(-.08,0,1))
  shift=change(g,hip=v(.115,.85,.075),angle=Vector((6,-11,5)),pelvis=Vector((2,-9,2)),
    lh=v(.30,1.45,.41),rh=v(-.115,1.40,.34),fist_bend=12.)
  chamber=change(g,hip=v(.185,.91,.155),angle=Vector((-5,-8,4)),pelvis=Vector((-5,-8,3)),
    lh=v(.375,1.47,.40),rh=v(-.115,1.38,.35),head=5.,rf=v(.015,.555,.39),
    rfree=1.,rknee=v(-.10,.60,.8),fist_bend=10.)
  extend=change(g,hip=v(.194,.925,.15),angle=Vector((-14,-6,5)),pelvis=Vector((-10,-14,4)),
    lh=v(.39,1.47,.365),rh=v(-.235,1.29,.22),head=11.,rf=v(.025,.875,1.12),
    rfree=1.,rknee=v(-.10,1.,.18),fist_bend=10.)
  plant=change(shift,hip=v(.10,.84,.065),angle=Vector((6,-6,3)),pelvis=Vector((2,-6,2)))
  return keys([(0,g),(.145,shift),(.335,chamber),(.49,extend),(.65,chamber),(.855,plant),(.98,g)],t)
 if name=='Shift':
  # Step outside the starting stance and compress into a wide low guard.
  # The step is an arc between two fixed plants, including on recovery.
  g=change(g,lbend=18.)
  gather=change(g,hip=v(.065,.84,.015),angle=Vector((8,-13,3)),pelvis=Vector((3,-9,2)),
    lh=v(.345,1.26,.34),rh=v(-.15,1.39,.42),lg=.35,ld=v(.1,.8,.35),lp=v(-1,0,.5),lbend=32.)
  wide=change(g,hip=v(-.185,.665,.025),angle=Vector((15,-17,-10)),pelvis=Vector((5,-10,-3)),
    lh=v(.195,.89,.385),rh=v(-.45,1.28,.45),lg=0.,ld=v(.10,.58,.75),lp=v(-.55,.78,-.2),lbend=53.)
  rise=change(g,hip=v(-.135,.815,.105),angle=Vector((10,22,-4)),pelvis=Vector((4,16,-2)),
    lh=v(.035,1.455,.80),rh=v(-.54,1.12,.29),lg=0.,ld=v(.20,.92,.35),lp=v(.08,-.12,1),lbend=60.)
  brace=change(g,hip=v(-.10,.75,.05),angle=Vector((8,9,-4)),pelvis=Vector((3,6,-1)),
    lh=v(.115,1.365,.48),rh=v(-.32,1.435,.385),lg=.12,ld=v(.14,1,.18),lp=v(-.75,0,.8),lbend=46.)
  result=keys([(0,g),(.125,gather),(.325,wide),(.535,rise),(.70,brace),(.87,gather),(1,g)],t)
  progress=max(0,min(1,(t-.07)/.22,(.90-t)/.23))
  result['rf']+=v(-.325*ease(progress),.074*math.sin(math.pi*progress)**2,.27*ease(progress))
  return result
 if name=='Recoil':
  fl=change(g,hip=v(0,.84,-.065),angle=Vector((-10,-14,-7)),lh=v(.25,1.32,.23),rh=v(-.22,1.31,.14))
  return keys([(0,g),(.24,fl),(1,g)],t)
 if name=='Fall':
  stumble=change(g,hip=v(.01,.66,-.04),pelvis=Vector((-14,0,3)),angle=Vector((-24,0,7)),lh=v(.32,1.17,.15),rh=v(-.32,1.13,.06),lg=.4,rg=.4)
  catch=change(ground(),hip=v(.02,.40,-.02),pelvis=Vector((-30,0,6)),angle=Vector((-38,0,7)),lh=v(.50,.55,-.10),rh=v(-.50,.53,-.15),ld=v(.4,0,1),rd=v(-.4,0,1))
  seated=change(ground(),hip=v(.025,.22,-.02),pelvis=Vector((-52,0,8)),angle=Vector((-55,0,8)),lh=v(.43,.20,-.28),rh=v(-.43,.18,-.35))
  return keys([(0,g),(.19,stumble),(.30,catch),(.42,seated),(.60,ground()),(1,ground())],t)
 if name=='Rise':
  roll=change(ground(),hip=v(-.035,.25,-.005),pelvis=Vector((-43,0,-25)),angle=Vector((-55,0,-30)),lh=v(.48,.36,-.29),rh=v(-.35,.12,-.30),lf=v(.17,.09,.44),rf=v(-.29,.09,.52),ld=v(.4,0,1))
  seated=change(g,hip=v(-.02,.25,.0),pelvis=Vector((-35,0,-8)),angle=Vector((-57,0,-12)),lh=v(.48,.50,-.05),rh=v(-.35,.12,-.30),lf=v(.22,.082,.35),rf=v(-.22,.09,.28),lg=0,rg=0,ld=v(.3,.3,1),lp=v(0,-1,0),rd=v(0,0,-1),rp=v(0,-1,0))
  transfer=change(g,hip=v(.015,.38,.035),pelvis=Vector((10,-6,0)),angle=Vector((22,-8,0)),lh=v(.40,.42,.40),rh=v(-.40,.35,.10),lf=v(.24,.082,.35),rf=v(-.22,.082,-.07),rheel=.8,lg=0,rg=0,ld=v(.2,0,1),rd=v(-.3,0,1),lp=v(0,-1,0),rp=v(0,-1,0))
  kneel=change(g,hip=v(.015,.40,.035),pelvis=Vector((20,-6,0)),angle=Vector((68,-8,0)),lh=v(.35,.125,.57),rh=v(-.30,.115,.55),lf=v(.24,.082,.35),rf=v(-.22,.082,-.07),rheel=1.,lg=0,rg=0,ld=v(0,0,1),rd=v(0,0,1),lp=v(0,-1,0),rp=v(0,-1,0))
  push=change(g,hip=v(.01,.73,.065),pelvis=Vector((7,-5,0)),angle=Vector((15,-9,-1)),lh=v(.30,.90,.42),rh=v(-.26,.94,.36),lf=kneel['lf'],rf=kneel['rf'],rheel=.5,lg=.4,rg=.4)
  result=keys([(0,ground()),(.18,roll),(.31,seated),(.45,transfer),(.59,kneel),(.81,push),(1,g)],t)
  # Keep the established body/feet timing. Only the hand paths detour around
  # the moving cloth: right hand outside the hem before planting, left hand
  # outside the raised knee before lifting back into the guard.
  def hand_path(nodes):
   for (ta,pa),(tb,pb) in zip(nodes,nodes[1:]):
    if t<=tb:return pa.lerp(pb,ease((t-ta)/(tb-ta)))
   return nodes[-1][1]
  result['rh']=hand_path([(0,ground()['rh']),(.18,roll['rh']),(.31,seated['rh']),(.45,transfer['rh']),
    (.49,v(-.48,.32,.32)),(.53,v(-.46,.29,.50)),(.59,kneel['rh']),(.81,push['rh']),(1,g['rh'])])
  result['lh']=hand_path([(0,ground()['lh']),(.18,roll['lh']),(.31,seated['lh']),(.45,transfer['lh']),
    (.59,kneel['lh']),(.65,v(.50,.35,.59)),(.73,v(.50,.73,.53)),(.81,push['lh']),(1,g['lh'])])
  return result
 return g

def solve(origin,target,bend,upper,lower,min_distance=.02):
 delta=target-origin;d=max(min_distance,min(delta.length,upper+lower-.001));axis=delta.normalized();target=origin+axis*d
 a=(upper*upper-lower*lower+d*d)/(2*d);perp=bend-axis*bend.dot(axis)
 if perp.length<.0001:perp=Vector((1,0,0))-axis*axis.x
 return origin+axis*a+perp.normalized()*math.sqrt(max(0,upper*upper-a*a)),target

def frame(direction,normal):
 y=direction.normalized();z=normal-y*normal.dot(y)
 if z.length<.001:z=Vector((0,0,1))-y*y.z
 z.normalize();x=y.cross(z).normalized()
 return Matrix((x,y,z)).transposed().to_quaternion()

def palm_basis(side):
 h=bones['Hand.'+side].head_local
 longitudinal=(bones['Finger3_1.'+side].head_local-h).normalized()
 across=bones['Finger2_1.'+side].head_local-bones['Finger5_1.'+side].head_local
 normal=longitudinal.cross(across).normalized()*(1 if side=='L' else -1)
 return longitudinal,normal

pose_metrics={'max_wrist_bend':0.,'max_reach_correction':0.,'max_local_translation_error':0.}
def apply_pose(p):
 desired={};angles=p['angle'];pelvis=q(*p['pelvis']);torso=q(*angles)
 def matrix(n,position,turn):desired[n]=Matrix.LocRotScale(position,turn,Vector((1,1,1)))
 def child_position(n):
  b=bones[n];parent=b.parent.name
  return desired[parent]@(rest[parent].inverted()@b.head_local)
 def fk(n,turn):matrix(n,child_position(n),turn@rest[n].to_quaternion())
 def aim(n,start,end,normal=None,reference=None):
  b=bones[n];axis=b.tail_local-b.head_local
  if normal is None:delta=axis.rotation_difference(end-start)
  else:delta=frame(end-start,normal)@frame(axis,reference).inverted()
  matrix(n,start,delta@rest[n].to_quaternion())
 # FK keeps every spinal and clavicle attachment connected. Pelvis, lumbar
 # spine and chest have separate rotations, rather than one rigid torso.
 matrix('Hips',p['hip'],pelvis@rest['Hips'].to_quaternion())
 spine=pelvis.slerp(torso,.48)
 fk('Spine',spine);fk('Chest',torso)
 head=q(angles.x*.70+p['head'],angles.y*.35,angles.z*.7)
 fk('Neck',torso.slerp(head,.55));fk('Head',head)
 for side,sign in [('L',1),('R',-1)]:
  tag='l' if side=='L' else 'r';sn='Shoulder.'+side
  shoulder=child_position(sn)
  reach=max(0,min(1,(p[tag+'h'].y*-1-.32)/.30))
  # Scapula protraction contributes to reach; the shoulder is never detached.
  clavicle=torso@q(0,sign*10*reach,0)
  matrix(sn,shoulder,clavicle@rest[sn].to_quaternion())
  un='UpperArm.'+side;ln='Forearm.'+side;hn='Hand.'+side
  sh=child_position(un);wanted=p[tag+'h']
  up=(bones[ln].head_local-bones[un].head_local).length
  lo=(bones[hn].head_local-bones[ln].head_local).length
  # Measure a punch from the moving shoulder. A fixed world-space wrist
  # target folds the elbow again when the hip and shoulder advance.
  extension=p.get(tag+'extend',0)
  if extension:wanted=wanted.lerp(sh+v(0,0,(up+lo)*.98),extension)
  pole=torso@p.get(tag+'pole',v(sign*.55,-.8,-.12))
  closest=math.sqrt(up*up+lo*lo+2*up*lo*math.cos(math.radians(150)))
  elbow,hand=solve(sh,wanted,pole,up,lo,closest)
  pose_metrics['max_reach_correction']=max(pose_metrics['max_reach_correction'],(hand-wanted).length)
  a0=bones[ln].head_local-bones[un].head_local
  b0=bones[hn].head_local-bones[ln].head_local
  rest_normal=a0.cross(b0).normalized()
  normal=(elbow-sh).cross(hand-elbow).normalized()
  aim(un,sh,elbow,normal,rest_normal)
  aim(ln,elbow,hand,normal,rest_normal)
  # Orient the palm from anatomical metacarpals, not arbitrary 180-degree
  # roll values. Closed fists stay nearly in line with the forearm.
  bind_long,bind_palm=palm_basis(side)
  axis=(hand-elbow).normalized();direction=p[tag+'d'].normalized()
  max_bend=math.radians(p.get(tag+'bend',p.get('fist_bend',18) if p[tag+'g']>.5 else 68))
  angle=axis.angle(direction)
  if angle>max_bend:direction=axis.rotation_difference(direction).slerp(Quaternion(),1-max_bend/angle)@axis
  pose_metrics['max_wrist_bend']=max(pose_metrics['max_wrist_bend'],math.degrees(axis.angle(direction)))
  palm=p[tag+'p'].normalized()
  turn=frame(direction,palm)@frame(bind_long,bind_palm).inverted()
  matrix(hn,hand,turn@rest[hn].to_quaternion())
  # Share pronation with the forearm, instead of corkscrewing the wrist.
  lower_turn=desired[ln].to_quaternion()@rest[ln].to_quaternion().inverted()
  present=lower_turn@bind_palm;target=turn@bind_palm
  present=(present-axis*present.dot(axis)).normalized();target=(target-axis*target.dot(axis)).normalized()
  twist=math.atan2(axis.dot(present.cross(target)),present.dot(target))
  twist=max(-math.radians(80),min(math.radians(80),twist))*.7
  matrix(ln,elbow,Quaternion(axis,twist)@desired[ln].to_quaternion())
  tn='Thigh.'+side;kn='Shin.'+side;fn='Foot.'+side
  hh=child_position(tn)
  upper=(bones[kn].head_local-bones[tn].head_local).length
  lower=(bones[fn].head_local-bones[kn].head_local).length
  heel=p[tag+'heel']
  pitch,yaw=p.get(tag+'pitch',0),p.get(tag+'yaw',0)
  pivoting=abs(pitch)+abs(yaw)>.00001
  if pivoting:
   # Hold the ball of the foot on the floor while rotating the shoe.
   # Rise's existing heel path is unchanged when attack pivot values are zero.
   foot_turn=q(pitch,yaw)
   ankle_to_ball=v(0,-.071,.14)
   ankle=p[tag+'f']+ankle_to_ball-foot_turn@ankle_to_ball
  else:ankle=p[tag+'f']+v(0,.045*heel,0)
  knee,foot=solve(hh,ankle,p.get(tag+'knee',v(sign*.08,0,1)),upper,lower)
  rest_normal=(bones[kn].head_local-bones[tn].head_local).cross(bones[fn].head_local-bones[kn].head_local).normalized()
  normal=(knee-hh).cross(foot-knee).normalized()
  aim(tn,hh,knee,normal,rest_normal);aim(kn,knee,foot,normal,rest_normal)
  old=bones[fn].tail_local-bones[fn].head_local
  free=p.get(tag+'free',0)
  if free:
   # Let the airborne shoe follow the shin, maintaining gentle dorsiflexion.
   # This avoids a flat, floor-parallel shoe at the top of the kick.
   shin=foot-knee
   pitch=math.degrees(math.atan2(shin.y,-shin.z))-6
   matrix(fn,foot,q(pitch*free)@rest[fn].to_quaternion())
  elif pivoting:matrix(fn,foot,foot_turn@rest[fn].to_quaternion())
  else:aim(fn,foot,foot+q(16*heel)@old)
 # Curl about each anatomical hinge; thumb opposition is independent.
 for side in ['L','R']:
  grip=p['lg' if side=='L' else 'rg'];long,normal=palm_basis(side)
  for finger in range(2,6):
   for part in range(1,4):
    n=f'Finger{finger}_{part}.{side}';b=bones[n];parent=b.parent.name
    local=rest[parent].inverted()@rest[n]
    longitudinal=(b.tail_local-b.head_local).normalized()
    hinge=longitudinal.cross(normal).normalized()
    local_axis=rest[n].to_quaternion().inverted()@hinge
    curl=math.radians((70 if part==1 else 88 if part==2 else 52)*grip)
    desired[n]=desired[parent]@local@Matrix.Rotation(curl,4,local_axis)
  # Thumb opposition distributes the bend across all three segments.
  pose_thumb(bones,rest,desired,side,grip)

 for n,b in bones.items():
  par=b.parent
  basis=b.convert_local_to_pose(desired[n],b.matrix_local,parent_matrix=desired[par.name] if par else Matrix.Identity(4),parent_matrix_local=par.matrix_local if par else Matrix.Identity(4),invert=True)
  pb=rig.pose.bones[n];pb.rotation_mode='QUATERNION';pb.matrix_basis=basis
  if par:pose_metrics['max_local_translation_error']=max(pose_metrics['max_local_translation_error'],pb.location.length)

durations={'Guard':2.0,'Salute':1.55,'Run':.56,'Mountain':.85,'Wind':.78,'Awakened':.82,
 'Palm':1.0,'Cross':1.20,'Sweep':1.10,'Kick':1.30,'Shift':1.25,
 'StepLeft':.50,'StepRight':.50,'Recoil':.28,'Fall':1.65,'Rise':2.25}
rig.animation_data_create()
for name,seconds in durations.items():
 action=bpy.data.actions.new('SG_'+name);rig.animation_data.action=action
 count=round(seconds*60);previous={}
 for f in range(count+1):
  apply_pose(choreo(name,f/count))
  for pb in rig.pose.bones:
   if pb.parent:pb.location=(0,0,0)
   if pb.name in previous:pb.rotation_quaternion.make_compatible(previous[pb.name])
   previous[pb.name]=pb.rotation_quaternion.copy()
   pb.keyframe_insert(data_path='location',frame=f)
   pb.keyframe_insert(data_path='rotation_quaternion',frame=f)
   pb.keyframe_insert(data_path='scale',frame=f)
 action.use_fake_user=True
 curves=list(action.fcurves) if hasattr(action,'fcurves') else [c for layer in action.layers for strip in layer.strips for bag in strip.channelbags for c in bag.fcurves]
 for curve in curves:
  for key in curve.keyframe_points:key.interpolation='LINEAR'
print('ANATOMY_METRICS',pose_metrics)
print('ACTIONS',[(a.name,tuple(a.frame_range)) for a in bpy.data.actions if a.name.startswith('SG_')])
rig.animation_data.action=bpy.data.actions['SG_Guard'];scene.frame_start=0;scene.frame_end=120;scene.frame_set(0)
scene.camera.location=(2.3,-4.2,2.1);scene.camera.rotation_euler=(Vector((0,0,1))-scene.camera.location).to_track_quat('-Z','Y').to_euler();scene.camera.data.lens=58
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Tools/GuardianAuthoring/output/ShaolinGuardian.blend'))
