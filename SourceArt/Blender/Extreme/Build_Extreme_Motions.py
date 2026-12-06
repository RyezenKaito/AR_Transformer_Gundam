import bpy, math, json
from pathlib import Path
from mathutils import Vector, Quaternion, Matrix
ROOT=Path('G:/MotChutVibe/Unity/AR_Transformer_Gundam')
OUT=ROOT/'SourceArt/Blender/Extreme'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=str(ROOT/'Assets/Models/EXtreme-Application-ONEXtreme-GUNDAM/source/extreme-application_onextreme_gundam.glb'))
scene=bpy.context.scene
scene.render.fps=30
arm=next(o for o in scene.objects if o.type=='ARMATURE')
idle=next(a for a in bpy.data.actions if a.name=='Idle')
arm.animation_data.action=idle
if len(idle.slots):arm.animation_data.action_slot=idle.slots[0]
scene.frame_set(0)
bpy.context.view_layer.update()
bones=list(arm.pose.bones)
names=[b.name for b in bones]
base_basis={b.name:b.matrix_basis.copy() for b in bones}
base_world={b.name:b.matrix.copy() for b in bones}
base_heads={b.name:b.head.copy() for b in bones}
mesh=next(o for o in scene.objects if o.type=='MESH')
arm.animation_data.action=None
for track in list(arm.animation_data.nla_tracks):arm.animation_data.nla_tracks.remove(track)
def smooth(a,b,t):
 if b==a:return 0
 v=max(0,min(1,(t-a)/(b-a)))
 return v*v*(3-2*v)
def pulse(a,b,c,t):return smooth(a,b,t)*(1-smooth(b,c,t))
def rotate(b,axis,deg):
 if abs(deg)<.00001:return
 m=b.matrix.copy()
 rot=Quaternion(Vector(axis),math.radians(deg)).to_matrix().to_4x4()
 b.matrix=Matrix.Translation(m.translation)@rot@Matrix.Translation(-m.translation)@m
 bpy.context.view_layer.update()
def ik(upper,lower,hand,target,pole):
 u,l,h=bones[upper],bones[lower],bones[hand]
 s=u.head.copy();target=Vector(target)
 l1=(l.head-s).length;l2=(h.head-l.head).length
 direction=target-s
 distance=min(direction.length,l1+l2-.002)
 direction.normalize()
 target=s+direction*distance
 pole=Vector(pole);pole-=direction*pole.dot(direction)
 if pole.length<.001:pole=Vector((1,0,0))
 pole.normalize()
 along=(l1*l1-l2*l2+distance*distance)/(2*distance)
 elbow=s+direction*along+pole*math.sqrt(max(.00001,l1*l1-along*along))
 delta=(l.head-s).rotation_difference(elbow-s)
 m=u.matrix.copy()
 u.matrix=Matrix.Translation(s)@delta.to_matrix().to_4x4()@Matrix.Translation(-s)@m
 bpy.context.view_layer.update()
 start=l.head.copy()
 delta=(h.head-start).rotation_difference(target-start)
 l.matrix=Matrix.Translation(start)@delta.to_matrix().to_4x4()@Matrix.Translation(-start)@l.matrix
 bpy.context.view_layer.update()
def hand_targets(left,right):
 ik(14,15,16,left,(1,.1,-.7))
 ik(36,37,38,right,(-1,.1,-.7))
def authored_pose(kind,time,length):
 for b in bones:b.matrix_basis=base_basis[b.name].copy()
 bpy.context.view_layer.update()
 fade=smooth(0,.22,time)*(1-smooth(length-.45,length,time))
 if kind=='EXA_Resonance_Guard':
  load=pulse(.10,.60,1.10,time)
  release=pulse(.65,.95,1.55,time)
  rotate(bones[3],(1,0,0),0)
  rotate(bones[4],(0,0,1),0)
  L=Vector((.13,-.27,1.46));R=Vector((-.13,-.27,1.46))
  L+=Vector((.14,-.19,0))*release;R+=Vector((-.14,-.19,0))*release
 elif kind=='EXA_Prism_Crossfire':
  push=smooth(1.08,1.50,time)
  recoil=pulse(1.50,1.62,1.85,time)
  L=Vector((.18,-.13,1.39)).lerp(Vector((.17,-.57,1.54)),push)
  R=Vector((-.18,-.13,1.39)).lerp(Vector((-.17,-.57,1.54)),push)
  L.y+=.018*recoil;R.y+=.018*recoil
 L=base_heads[names[16]].lerp(L,fade)
 R=base_heads[names[38]].lerp(R,fade)
 hand_targets(L,R)
 if kind=='EXA_Prism_Crossfire':
  for wrist,first,last in [(16,17,19),(38,39,41)]:
   b=bones[wrist];point=b.head.copy()
   direction=bones[last].head-bones[first].head
   delta=direction.rotation_difference(Vector((0,0,1)))
   b.matrix=Matrix.Translation(point)@delta.to_matrix().to_4x4()@Matrix.Translation(-point)@b.matrix
   bpy.context.view_layer.update()
 # Curl finger chains to make a mechanically readable fist.
 for i in list(range(17,29))+list(range(39,51)):
  b=bones[i]
  b.rotation_mode='QUATERNION'
  curl=0 if kind=='EXA_Prism_Crossfire' else 24*fade
  b.rotation_quaternion=b.rotation_quaternion@Quaternion((1,0,0),math.radians(curl))
 bpy.context.view_layer.update()
clips=[]
for kind,length in [('EXA_Resonance_Guard',1.8),('EXA_Prism_Crossfire',2.5)]:
 action=bpy.data.actions.new(kind)
 arm.animation_data_create();arm.animation_data.action=action
 frames=[]
 for frame in range(round(length*30)+1):
  scene.frame_set(frame)
  time=frame/30
  authored_pose(kind,time,length)
  rotations=[]
  for b in bones:
   q=b.matrix.to_quaternion()@base_world[b.name].to_quaternion().inverted()
   rotations.extend([q.x,q.y,q.z,q.w])
   b.rotation_mode='QUATERNION'
   b.keyframe_insert(data_path='location',frame=frame,group=b.name)
   b.keyframe_insert(data_path='rotation_quaternion',frame=frame,group=b.name)
   b.keyframe_insert(data_path='scale',frame=frame,group=b.name)
  translation=bones[0].matrix.translation-base_world[names[0]].translation
  frames.append({'rotations':rotations,'rootOffset':list(translation)})
 clips.append({'name':kind,'duration':length,'frames':frames})
 action.use_fake_user=True
 arm.animation_data.action=None
manifest={'fps':30,'bones':names,'clips':clips}
(OUT/'Extreme_MotionBake.json').write_text(json.dumps(manifest,separators=(',',':'),ensure_ascii=True))
scene.frame_start=0;scene.frame_end=180
arm.animation_data.action=bpy.data.actions.get('EXA_Prism_Crossfire')
if arm.animation_data.action and len(arm.animation_data.action.slots):arm.animation_data.action_slot=arm.animation_data.action.slots[0]
scene.frame_set(30)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Extreme_Combat_v02.blend'))
# Keep a baked interchange copy for hand editing or re-export.
bpy.ops.object.select_all(action='DESELECT');arm.select_set(True);mesh.select_set(True);bpy.context.view_layer.objects.active=arm
bpy.ops.export_scene.fbx(filepath=str(OUT/'Extreme_Combat_v02.fbx'),use_selection=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
print('EXA_BAKE_OK',[(c['name'],len(c['frames'])) for c in clips])
