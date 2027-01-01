def fbx(file,items,anim=False):
 activate(items[0])
 for o in items:o.select_set(True)
 assert b.ops.export_scene.fbx(filepath=str(out/file),use_selection=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',use_mesh_modifiers=False,use_armature_deform_only=True,add_leaf_bones=False,bake_anim=anim,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,bake_anim_simplify_factor=0,path_mode='RELATIVE')=={'FINISHED'}
dart=objects['Dart'];ball=objects['Balloon']
muzzle=b.data.objects.new('Muzzle',None);sc.collection.objects.link(muzzle);muzzle.parent=dart;muzzle.location=V((0,-158,65))*S;muzzle.empty_display_size=.035
fbx('Props/DartPistol.fbx',[dart,muzzle]);fbx('Props/Balloon.fbx',[ball])
fbx('OrigamiFrog.fbx',[rig,objects['Body'],face])
for ob in [dart,muzzle,ball]:ob.hide_set(True);ob.hide_render=True
manifest={}
for n,(length,loop) in clips.items():
 sc.frame_start=1;sc.frame_end=1+length
 act=b.data.actions.new(n);act.use_fake_user=True;rig.animation_data.action=act
 prev={}
 for i in range(length+1):
  off,local=pose(n,i/length)
  if loop and i in (1,length-1):
   # Equal incoming and outgoing tangents in rotation space.
   baseO,baseR=pose(n,0);nextO,nextR=pose(n,1/length);lastO,lastR=pose(n,1-1/length)
   sign=1 if i==1 else -1
   off=baseO+(nextO-lastO)*(.5*sign) if n not in gaits else off
   for k,r in baseR.items():
    if n in gaits and k.startswith(("Thigh","Shin","Foot","Toe")):continue
    d1=(r.inverted()@nextR[k]);d2=(r.inverted()@lastR[k])
    if d1.w<0:d1.negate()
    if d2.w<0:d2.negate()
    v=(d1.to_exponential_map()-d2.to_exponential_map())*(.5*sign)
    local[k]=r@Q(v)
  pb['Pelvis'].location=off;pb['Pelvis'].keyframe_insert('location',frame=i+1,group='Pelvis')
  for k,q in local.items():
   if k in prev and q.dot(prev[k])<0:q.negate()
   prev[k]=q
   p=pb[k];p.rotation_quaternion=q;p.keyframe_insert('rotation_quaternion',frame=i+1,group=k)
   if k.startswith('Lid'):
    p.scale.y=1-.9*exp(-((i-64)/1.32)**2) if n=='Idle' else 1
    p.keyframe_insert('scale',frame=i+1,group=k)
 act.use_frame_range=True;act.frame_start=1;act.frame_end=length+1;act.use_cyclic=loop
 sc.name=n
 for p in pb:
  if p.name not in bones:continue
  p.matrix_basis=M.Identity(4)
  p.keyframe_insert('rotation_quaternion',frame=0,group=p.name)
  if p.name=='Pelvis':p.keyframe_insert('location',frame=0,group=p.name)
  if p.name.startswith('Lid'):p.keyframe_insert('scale',frame=0,group=p.name)
 sc.frame_set(0)
 fbx('Animations/'+n+'.fbx',[rig],True)
 for fc in act.layers[0].strips[0].channelbags[0].fcurves:
  if fc.keyframe_points[0].co.x==0:fc.keyframe_points.remove(fc.keyframe_points[0])
  if loop:
   for point in [fc.keyframe_points[0],fc.keyframe_points[-1]]:
    point.handle_left_type=point.handle_right_type='FREE'
    point.handle_left=(point.co.x-1/3,point.co.y);point.handle_right=(point.co.x+1/3,point.co.y)
 manifest[n]=dict(frames=length+1,loop=loop)
 print('FINISHED',n,flush=True)
sc.name='OrigamiFrog'
rig.animation_data.action=None
for p in pb:p.matrix_basis=M.Identity(4)
sc.frame_start=1;sc.frame_end=109;sc.frame_set(1);activate(rig)
for im in images:im.pack()
for screen in b.data.screens:
 for area in screen.areas:
  if area.type=='VIEW_3D':
   sp=area.spaces.active;sp.region_3d.view_distance=2.55;sp.region_3d.view_location=(0,0,.76);sp.region_3d.view_rotation=rot(84,0,-12);sp.shading.color_type='TEXTURE';sp.overlay.show_floor=False
sc.world=b.data.worlds.new('Studio');sc.world.color=(.6,.68,.77)
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(src/'OrigamiFrog.blend'))
(src/'Clips.json').write_text(json.dumps(manifest,indent=2))
