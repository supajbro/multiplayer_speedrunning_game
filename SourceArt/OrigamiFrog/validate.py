import bpy as b,json,math,sys
from pathlib import Path
src=Path(__file__).parent.resolve()
out=Path.cwd()/'Assets/_Project/Models/Characters/OrigamiFrog'
clips=json.loads((src/'Clips.json').read_text())
import numpy as np
b.ops.wm.open_mainfile(filepath=str(src/'OrigamiFrog.blend'))
r=b.data.objects['Armature']
names=sorted(p.name for p in r.pose.bones if p.bone.use_deform)
def sample(rig,count):
 frames=[]
 for i in range(1,count+1):
  b.context.scene.frame_set(i)
  frames.append([tuple(x for row in rig.pose.bones[k].matrix for x in row) for k in names])
 return np.array(frames)
original={}
for action in b.data.actions:
 r.animation_data.action=action
 original[action.name]=sample(r,clips[action.name]['frames'])
assert set(original)==set(clips)
results=[]
def load(path):
 b.ops.wm.read_factory_settings(use_empty=True)
 b.context.scene.render.fps=30
 b.ops.import_scene.fbx(filepath=str(out/path),anim_offset=0,use_image_search=False)
 return list(b.context.scene.objects)
def skeleton(obs):
 rig,=[o for o in obs if o.type=='ARMATURE']
 return rig,{p.name:(p.parent.name if p.parent else None,p.matrix_local.copy()) for p in rig.data.bones}
obs=load('OrigamiFrog.fbx')
rig,bind=skeleton(obs)
print('MODEL',list(bind),[(o.name,tuple(o.dimensions),tuple(o.scale)) for o in obs])
print('materials',[(m.name,[x.image.filepath for x in m.node_tree.nodes if x.type=='TEX_IMAGE' and x.image]) for m in b.data.materials if m.node_tree])
print('shapes',[k.name for m in b.data.shape_keys for k in m.key_blocks])
for m in b.data.meshes:print(m.name,len(m.loop_triangles),len(m.uv_layers),min(len(v.groups) for v in m.vertices),max(len(v.groups) for v in m.vertices),min(p.area for p in m.polygons))
assert len(bind)==53 and {'Balloon1','Balloon2','Balloon3','Weapon.L','Weapon.R','Pack'}<=bind.keys()
assert len(b.data.shape_keys[0].key_blocks)==9
assert abs(b.data.objects['Body'].dimensions.z-1.5)<.003
for m in b.data.meshes:
 assert not m.validate() and len(m.uv_layers)==1 and min(p.area for p in m.polygons)>0
 assert all(1<=len(v.groups)<=4 and abs(sum(g.weight for g in v.groups)-1)<.00001 for v in m.vertices)
 assert len({tuple(sorted(p.vertices)) for p in m.polygons})==len(m.polygons)
for file in ['Balloon','DartPistol']:
 obs=load('Props/'+file+'.fbx');print(file,[(o.name,tuple(o.location)) for o in obs])
 assert all(not m.validate() and len(m.uv_layers)==1 for m in b.data.meshes)
 if file=='DartPistol':assert b.data.objects['Muzzle'].parent.name=='Dart'
for n,meta in clips.items():
 obs=load('Animations/'+n+'.fbx')
 rig,bones=skeleton(obs)
 if n=='Idle':print('animation',list(bones),len(obs),[(a.name,list(a.frame_range)) for a in b.data.actions])
 assert len(obs)==1 and len(b.data.actions)==1
 assert bind.keys()==bones.keys()
 for k,(p,m) in bones.items():
  assert bind[k][0]==p and max(abs(x-y) for a,c in zip(m,bind[k][1]) for x,y in zip(a,c))<.0001,(n,k,m,bind[k][1])
 a=rig.animation_data.action
 assert round(a.frame_range[1]-a.frame_range[0])+1==meta['frames'],(n,a.frame_range)
 curves=a.layers[0].strips[0].channelbags[0].fcurves
 assert all(len(fc.keyframe_points)>=2 and all(math.isfinite(pt.co.y) for pt in fc.keyframe_points) for fc in curves)
 for fc in curves:
  vals=[pt.co.y for pt in fc.keyframe_points]
  if '["Root"]' in fc.data_path or not fc.data_path.startswith('pose.'):assert max(vals)-min(vals)<1e-5
  if meta['loop'] and abs(vals[0]-vals[-1])>.001 and 'rotation' not in fc.data_path:raise ValueError((n,fc.data_path))
 frames=sample(rig,meta['frames'])
 err=float(np.max(np.abs(original[n]-frames)))
 assert np.max(np.abs(frames[:,names.index('Root')]-frames[0,names.index('Root')]))<.00001
 if meta['loop']:assert np.max(np.abs(frames[0]-frames[-1]))<.0001
 assert err<.0001,(n,err)
 results.append([n,meta['frames'],meta['loop'],round(err,7)])
 print('PASS',n,meta['frames'],len(curves),err,flush=True)
import csv
with (src/'Verification.csv').open('w',newline='') as f:
 w=csv.writer(f);w.writerow(['Action','Samples at 30 fps','Loop','Max absolute matrix element error']);w.writerows(results)
print('maximum',max(x[-1] for x in results))
