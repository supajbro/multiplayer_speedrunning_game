def setpose(n,t):
 off,local=pose(n,t)
 pb['Pelvis'].location=off
 for k,q in local.items():pb[k].rotation_quaternion=q
 b.context.view_layer.update()
def pistol(d):
 p=pb['Weapon'+d].matrix
 return M.Translation(p.translation)@(p.to_quaternion()@rest['Weapon'+d].inverted()).to_matrix().to_4x4()
def freeze(n,t,dx,az,dy=0):
 setpose(n,t)
 deps=b.context.evaluated_depsgraph_get()
 for ob in [objects['Body'],face]+([objects['Dart']] if n.startswith('Weapon') or n=='Poster' else []):
  me=b.data.meshes.new_from_object(ob.evaluated_get(deps))
  o=b.data.objects.new('Pose',me);sc.collection.objects.link(o)
  o.matrix_world=M.Translation((dx,0,dy))@M.Rotation(az,4,'Z')@(pistol('.L' if n=='Poster' else '.R') if ob.name=='Dart' else M.Identity(4))
def hide():
 for o in objects.values():o.hide_render=True
if stage=='4':
 for i,(n,t,r) in enumerate([('RaceReady',.2,-.92),('Sprint',.22,1.09),('Dive_Loop',.12,1.25),('WallJump_Left',.28,-.63),('Weapon_Aim',0,-.97),('Slide_Loop',0,1.09),('Poster',0,.57),('Land_Heavy',.33,-.3)]):
  freeze(n,t,(i%4-1.5)*1.85,r,1.72 if i<4 else 0)
 hide();render('Pass4',1640,800,(0,0,1.61),7.44,0,.08)

if stage in ('5','hero'):
 freeze('Poster',0,0,.62)
 for i in [-1,0,1]:
  a=M.Rotation(.62,4,'Z')@pb['Balloon'+str(i+2)].head
  end=V((-.22+.32*i,.12,1.29+.19*(i==0)))
  v=end-a
  o=objects['Balloon'].copy();sc.collection.objects.link(o)
  o.location=end;o.rotation_euler=v.to_track_quat('Z','Y').to_euler();o.scale=(1.02,)*3
  b.ops.mesh.primitive_cylinder_add(vertices=10,radius=.003,depth=v.length+.01,location=(end+a)*.5,rotation=o.rotation_euler)
  cord=b.context.object;cord.data.materials.append(mats[7])
 hide()
 b.ops.mesh.primitive_plane_add(size=200)
 ground=b.context.object;ground.data.materials.append(mats[6]);mats[6].node_tree.nodes.get('Principled BSDF').inputs[0].default_value=(.35,.69,.96,1)
 render('Pass5' if stage=='5' else 'Launch',720 if stage=='5' else 1500,880 if stage=='5' else 1800,(-.06,0,.96),2.12,0,.055,6 if stage=='5' else 12)
if stage=='export':include('export')
if stage=='views':
 for label,angle in [('Front',0),('Side',pi/2),('Rear',pi),('Quarter',-.7)]:
  for o in list(sc.objects):
   if o.type in ['CAMERA','LIGHT']:b.data.objects.remove(o,do_unlink=True)
  objects['Dart'].hide_render=objects['Balloon'].hide_render=True
  render(label,1000,1200,(0,0,.75),1.68,angle,.04,6)
if stage=='faces':
 for i,n in enumerate(expressions):
  key=face.data.shape_keys.key_blocks[n];key.value=1
  before=set(sc.objects)
  freeze('Weapon_Aim',0,(i%4-1.5)*.61,0,(.5 if i<4 else 0))
  for o in set(sc.objects)-before:
   if len(o.data.vertices)==len(objects['Dart'].data.vertices):o.hide_render=True
   elif len(o.data.vertices)>1000:
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z<1.13],context='VERTS');bm.to_mesh(o.data);bm.free()
  key.value=0
 hide();render('Faces',1350,555,(0,0,1.56),2.46)

if stage.startswith('page'):
 page=int(stage[-1])
 names=list(clips)[16*page:16*page+16]
 for i,n in enumerate(names):
  t=.08 if n in gaits else .25 if clips[n][1] else .3
  if n=='Knockdown':t=.9
  if n=='Weapon_Reload':t=.5
  if n=='Weapon_FireBackwards':t=.5
  if n.startswith('Wall'):t=.57
  az=(-.9 if n.startswith('Weapon') else .72 if n in gaits or n.startswith(('Dive','Slide')) else -.32)
  if n.startswith('Weapon'):az=1.06
  freeze(n,t,(i%4-1.5)*1.86,az,(3-i//4)*1.8)
 hide();render('Sheet'+str(page+1),1320,1280,(0,0,3.51),7.48,0,.08)
if stage=='audit':
 for n,(l,loop) in clips.items():
  pp=[pose(n,i/l)[1] for i in range(l+1)]
  m=max((degrees(2*acos(min(1,abs(q.dot(pp[i+1][k]))))),k,i) for i,row in enumerate(pp[:-1]) for k,q in row.items())
  if m[0]>68:print(n,m)
if stage=='low':
 o=objects['Body'];pts=np.zeros(len(o.data.vertices)*3,dtype='f')
 for n in ['Dive_Start','Dive_Loop','Dive_Land','Dive_ToSlide','Slide_Loop','Slide_Downhill','Knockdown','GetUp','Slide_Enter','Slide_Exit','Poster']:
  h=[]
  for t in np.linspace(0,1,13):
   setpose(n,t);ob=o.evaluated_get(b.context.evaluated_depsgraph_get());ob.data.vertices.foreach_get('co',pts)
   h.append((min(pts[2::3]),max(pts[2::3]),o.vertex_groups[o.data.vertices[int(pts[2::3].argmin())].groups[0].group].name))
  print(n,min(h),max(a for a,c,k in h),max(c for a,c,k in h))
