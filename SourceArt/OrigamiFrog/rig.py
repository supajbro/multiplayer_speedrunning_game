ad=b.data.armatures.new('Frog')
rig=b.data.objects.new('Armature',ad);sc.collection.objects.link(rig)
def activate(o):
 b.ops.object.select_all(action='DESELECT');o.select_set(True);b.context.view_layer.objects.active=o
activate(rig);b.ops.object.mode_set(mode='EDIT')
controls={}
for s,d in [(1,'.L'),(-1,'.R')]:
 for limb,end in [('Arm','Forearm'),('Leg','Shin')]:
  _,a,c=bones[end+d]
  target=limb+'IK'+d
  controls[target]=(None,c,c+V((0,-60,0)))
  p=a+V((s*32,250 if limb=='Arm' else -250,0))
  controls[limb+'Pole'+d]=(None,p,p+V((0,0,47)))
 for name,ref in [('FootRoll','Foot'),('Grip','Hand')]:
  _,a,c=bones[ref+d];p=a+V((s*80,0,0));controls[name+d]=(None,p,p+V((0,-55,0)))
for n,(parent,a,c) in {**bones,**controls}.items():
 e=ad.edit_bones.new(n);e.head=a*S;e.tail=c*S;e.use_deform=n in bones
 if parent:e.parent=ad.edit_bones[parent]
b.ops.object.mode_set(mode='OBJECT');ad.display_type='STICK'
pb=rig.pose.bones
for n in controls:ad.bones[n].color.palette='THEME04'
for d in ['.L','.R']:
 for limb,end,upper in [('Arm','Forearm','UpperArm'),('Leg','Shin','Thigh')]:
  c=pb[end+d].constraints.new('IK');c.target=rig;c.subtarget=limb+'IK'+d;c.chain_count=2;c.use_stretch=False
  c.pole_target=rig;c.pole_subtarget=limb+'Pole'+d
  a=ad.bones[upper+d];axis=ad.bones[end+d].tail_local-a.head_local
  normal=axis.cross(ad.bones[c.pole_subtarget].head_local-a.head_local)
  direction=normal.cross(a.tail_local-a.head_local)
  c.pole_angle=a.x_axis.angle(direction)*(-1 if a.x_axis.cross(direction).dot(a.y_axis)>0 else 1)
  c.influence=0;c.name='Switch FK to IK'
 for n in ['Foot','Thumb','Index','Middle','Ring','Tip0','Tip1','Tip2','Tip3']:
  c=pb[n+d].constraints.new('COPY_ROTATION');c.target=rig;c.subtarget=('FootRoll' if n=='Foot' else 'Grip')+d;c.target_space=c.owner_space='LOCAL';c.mix_mode='AFTER'
# Match each IK chain to its FK hinge before storing the switch at zero.
for name in ('Shin.L','Shin.R','Forearm.L','Forearm.R'):
 c=pb[name].constraints[0];c.influence=1
 def cost(angle):
  c.pole_angle=angle;b.context.view_layer.update()
  return (pb[name].head/S-bones[name][1]).length
 best=min([i*pi/18 for i in range(-18,19)],key=cost)
 for step in [.02,.002,.0002]:
  best=min([best+i*step for i in range(-9,10)],key=cost)
 print('IK bind residual',name,cost(best));c.influence=0
# Shared crease weights hold the scarf seams together.
body=objects['Body']
for j,count in enumerate([4,3]):
 for i in range(1,count):
  left=f'Tail{j+1}_{i}';right=f'Tail{j+1}_{i+1}'
  a=bones[left][2]
  ids=[idx for g in (left,right) for idx in pieces['Body'][3][g] if (body.data.vertices[idx].co/S-a).length<20]
  for g in [left,right]:body.vertex_groups[g].add(ids,.5,'REPLACE')
for name in ('Body','Expression'):
 o=objects[name];o.parent=rig;o.modifiers.new('Paper hinges','ARMATURE').object=rig
face=objects['Expression'];face.shape_key_add(name='Basis')
expressions=['Blink','Happy','Angry','Surprised','Worried','Smirk','Hurt','Dizzy']
for i,n in enumerate(expressions):
 key=face.shape_key_add(name=n,from_mix=False);key.value=0
 for j,pt in enumerate(key.data):
  x,y,z=pt.co/S;s=1 if x>0 else -1;u=abs(x)
  if z<690:
   v=x/36;z+= [0,9*v*v-3,9-26*v*v,0,3-19*v*v,10*v,6*sin(v*6)-12*v*v,5*sin(v*8)][i]
   if i==3:z=668+(z-665-14*v*v)*2.8+9*v*v;x*=.4
   pt.co=V(lip(x,z))*S
  else:
   brow=j in brows
   if brow:z=734+(z-(711+.762*(u-18)))+[.18,.29,1.02,.05,-.55,.58,.07,-.22][i]*(u-47)+[0,10,-6,17,9,4*s,0,14][i]
   else:
    if i==7:
     ang=atan2(z-730,u-48);u=48+16*cos(ang);z=728+11*sin(ang*3)
    else:z=728+(z-730)*[.14,.18,.75,1.17,.79,1 if s>0 else .48,.19,.7][i]+[0,5,0,0,0,0,-3,0][i]+[.25,-.021,.24,0,0,0,-.33,0][i]*(u-48)
    if i==3:u=48+(u-48)*.72
    if i==1:z-=.037*(u-48)**2
   pt.co=V((s*u,-113+.792*u+.386*(z-697)-(11 if brow else 8)-(j%2)*.08,z))*S
# bind frames
rest={n:ad.bones[n].matrix_local.to_quaternion() for n in bones}
rig.animation_data_create()
def rot(x=0,y=0,z=0):return Euler(tuple(radians(t) for t in (x,y,z))).to_quaternion()
def parallel(a,v):return V(a).rotation_difference(V(v))
def clamp(x):return max(0,min(1,x))
def solve(a,b,c,target,pole):
 v=target-a;d=v.length;u=v.normalized();r=(b-a).length;l=(c-b).length
 x=min(r,(r*r-l*l+d*d)/(2*max(1,d)))
 w=(pole-u*pole.dot(u)).normalized()
 elbow=a+x*u+sqrt(max(0,r*r-x*x))*w
 return parallel(b-a,elbow-a),parallel(c-b,a+min(d,r+l)*u-elbow)
