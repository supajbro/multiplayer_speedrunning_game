import bpy as b,bmesh,numpy as np,sys,os,json
from mathutils import Vector as V,Matrix as M,Euler,Quaternion as Q
from math import *
from pathlib import Path
src=Path(__file__).parent.resolve()
out=Path.cwd()/'Assets/_Project/Models/Characters/OrigamiFrog'
for d in ('Textures','Animations','Props'): (out/d).mkdir(parents=True,exist_ok=True)
stage=sys.argv[-1]
b.ops.wm.read_factory_settings(use_empty=True)
sc=b.context.scene
sc.render.fps=30
S=1.5/794
palette='67da77 91ef8e 41b566 097258 015550 2b9659 fff2d8 101923 f44036 c42527 ff6352 192c46 293f60 ff7716 f8eee3 057477 064955 ffb02f d8c7b8 72ee83 40d761'.split()
def rgb(i):return tuple((int(palette[i][j:j+2],16)/255)**2.2 for j in (0,2,4))+(1,)
mats=[]
for i,h in enumerate(palette):
 m=b.data.materials.new('Fold%02d'%i);m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF')
 bs.inputs['Base Color'].default_value=rgb(i);bs.inputs['Roughness'].default_value=.16 if i==20 else .68
 mats.append(m)
part='Body';bone='Head';pieces={};bones={}
def joint(n,p,a,c):
 bones[n]=(p,V(a),V(c))
def mesh(v,f,k,be=0,smooth=False):
 bm=bmesh.new();vs=[bm.verts.new(V(x)*S) for x in v]
 for j,ids in enumerate(f):
  face=bm.faces.new([vs[i] for i in ids]);face.material_index=k[j] if type(k)==list else k
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
 if be and stage!='1':
  bm.normal_update()
  bmesh.ops.bevel(bm,geom=list(bm.edges),offset=be*S,segments=2 if be>=2 else 1,material=k if type(k)==int else k[0],affect='EDGES',clamp_overlap=True)
 bmesh.ops.triangulate(bm,faces=[x for x in bm.faces if len(x.verts)>4 or len(x.verts)==4 and not be])
 bm.verts.index_update()
 a,fs,cs,groups,sm=pieces.setdefault(part,([],[],[],{},[]))
 base=len(a);a.extend(x.co.copy() for x in bm.verts);groups.setdefault(bone,[]).extend(range(base,len(a)))
 for x in bm.faces:
  fs.append([base+i.index for i in x.verts]);cs.append(x.material_index);sm.append(smooth)
 bm.free()
def loft(rows,k,be=0,smooth=False):
 n=len(rows[0]);f=[list(range(n)),list(range(-n,0))]
 for j in range(len(rows)-1):
  for i in range(n):
   a=j*n+i;c=j*n+(i+1)%n;f.append([a,c,c+n,a+n])
 mesh(sum(rows,[]),f,k,be,smooth)
def leaf(points,k,t=2,be=.6):loft([points,[V(p)+V((0,t,0)) for p in points]],k,be)
def box(p,d,k,be=1,rot=(0,0,0)):
 r=Euler(tuple(radians(x) for x in rot)).to_matrix()
 loft([[V(p)+r@V((x*d[0]/2,y*d[1]/2,z*d[2]/2)) for x,y in ((1,1),(-1,1),(-1,-1),(1,-1))] for z in (-1,1)],k,be)
def tube(a,c,r,k,n=8,end=None,be=0,smooth=False):
 a=V(a);c=V(c);q=(c-a).to_track_quat('Z','Y')
 loft([[p+q@V((w*cos(i*tau/n),w*sin(i*tau/n),0)) for i in range(n)] for p,w in ((a,r),(c,end or r))],k,be,smooth)
def ring(x,y,z,w,d,n=8):return [(x+w*cos(i*tau/n),y+d*sin(i*tau/n),z) for i in range(n)]
def oval(rows,k,be=0,n=8):loft([ring(*row,n) for row in rows],k,be)
def strap(path,w,d,k,be=1):
 rows=[]
 for i,p in enumerate(path):
  v=V(path[min(i+1,len(path)-1)])-V(path[max(0,i-1)])
  u=V((1,0,0));a=v.cross(u).normalized()
  rows.append([V(p)+u*x*w/2+a*y*d/2 for x,y in ((1,1),(-1,1),(-1,-1),(1,-1))])
 loft(rows,k,be)
joint('Root',None,(0,0,0),(0,-65,0))
for name,parent,z,end in [('Pelvis','Root',431,468),('Spine','Pelvis',468,520),('Chest','Spine',520,578),('Neck','Chest',578,620),('Head','Neck',620,740)]:joint(name,parent,(0,0,z),(0,0,end))
# crown and jaw
A=(0,-113,697);B=(0,-62,601);C=(0,92,701);D=(0,54,629);E=(0,-5,739)
brows=[]
for s,side in [(1,'.L'),(-1,'.R')]:
 def P(x,y,z):return (s*x,y,z)
 F=P(138,-10,681);G=P(69,-21,794);H=P(96,51,680);I=P(47,21,613)
 mesh([A,B,C,D,E,F,G,H,I,(0,44,749)],[(0,1,5),(1,8,5),(8,7,5),(3,7,8),(1,3,8),(2,7,3),(2,5,7),(2,5,9),(9,5,6),(6,4,9),(6,4,0),(0,5,6)],[0,3,4,3,4,2,0,0,0,2,1,2],1)
 def eye(x,z,off=0):
  # plane through nose, temple, apex
  return P(x,-113+.792*x+.386*(z-697)-off,z)
 leaf([eye(9,699,4),eye(69,787,4),eye(98,708,4)],6,4)
 leaf([A,P(69,-27,794),eye(17,715,10)],1)
 leaf([P(69,-27,794),F,eye(103,714,6)],0)
 leaf([(0,-117,697),eye(85,703,8),P(138,-13,681)],1,3)
 leaf([eye(85,703,8),eye(104,722,5),P(138,-13,681)],0)

 part='Expression'
 bone='Lid'+side
 joint(bone,'Head',eye(48,730,7),eye(48,748,7))
 leaf([eye(48+16*cos(i*tau/28),min(717+12*cos(i*tau/28)+17,730+17*sin(i*tau/28)),7) for i in range(28)],7,1,.22)
 bone='Head';start=len(pieces[part][0]);leaf([eye(x,z,10) for x,z in [(16,713),(76,760),(78,753),(20,709)]],7,2)
 brows.extend(range(start,len(pieces[part][0])))
 part='Body'
part='Expression'
def lip(x,z):return (x,-116+.65*abs(x)-.54*(z-697),z)
for j in range(-16,16):
 def L(i,low):
  t=i/16;return lip(t*36,666+14*t*t-low*(8-6*t*t))
 leaf([L(j,0),L(j+1,0),L(j+1,1),L(j,1)],7,1,0)
part='Body'
bone='Pelvis';oval([(0,0,385,3,6),(0,0,460,56,46),(0,0,487,49,43)],3,1)
bone='Spine';oval([(0,0,446,45,39),(0,0,529,62,49)],2)
bone='Chest';oval([(0,0,501,54,44),(0,0,574,78,56),(0,0,601,46,40)],2,1)
bone='Neck';tube((0,0,570),(0,0,639),39,3)
oval([(0,0,583,66,60),(0,0,606,69,63),(0,0,613,59,52)],8,2,12)
bone='Chest'
for z,w,k in [(555,73,9),(565,75,8),(585,76,8)]:
 loft([[(x,y,z+dz-29*max(0,-y/60)**2) for x,y,_ in ring(0,0,0,w+dw,63+dw,12)] for dz,dw in [(0,-6),(23,0)]],k,1.5)
joint('Pack','Chest',(0,49,505),(0,49,569))
bone='Pack'
box((0,78,504),(111,66,144),11,14)
box((0,111,504),(91,20,125),12,9)
box((0,122,538),(14,5,54),13)
box((0,125,487),(76,18,66),11,6)
leaf([(-39,133,519),(39,133,519),(0,134,490)],12,3,1)
for i in [-1,0,1]:
 joint('Balloon'+str(i+2),'Pack',(i*21,78,592),(i*21,78,613))
 box((i*21,78,580),(12,12,24),13,3,(0,i*15,0))
def buckle(x,y,z,w,h):
 for a in (-1,1):
  box((x+a*(w-6)/2,y,z),(6,10,h),13,1.6)
  box((x,y,z+a*(h-6)/2),(w-6,10,6),13,1.6)
bone='Spine';oval([(0,0,z,63,52) for z in [461,486]],11,2,12);buckle(0,-55,473,44,33)
def blade(a,c,w,d,side=1):
 a=V(a);c=V(c);v=(c-a).normalized();u=v.cross(V((0,1,0))).normalized()*side
 rows=[]
 for t,r in [(-.045,.58),(.33,1),(.96,.59),(1.04,.43)]:
  p=a.lerp(c,t)
  rows.append([p+u*x*w*r+V((0,y*d*r,0)) for x,y in [(1,0),(.23,-1),(-1,-.12),(-.64,.76),(.38,.94)]])
 loft(rows,[3,3]+[0,3,4,3,2]*3,1)
 leaf([rows[0][0],rows[1][0],rows[2][0],rows[1][1]+V((0,-3,0))],0,2)
 leaf([rows[0][0],rows[1][1]+V((0,-3,0)),rows[0][2]],1,2)
for s,side in [(1,'.L'),(-1,'.R')]:
 def P(x,y,z):return (s*x,y,z)
 bone='Chest'
 strap([P(x,y,z) for x,y,z in [(32,-44,479),(40,-51,536),(59,-35,578),(59,0,589),(57,41,578),(44,68,541)]],26,13,11,2)
 buckle(39*s,-62,528,40,31)
 leaf([P(1,-52,482),P(1,-56,562),P(60,-34,571)],0,5)
 bone='Pelvis';leaf([P(0,-2,383),P(0,-49,467),P(53,-14,456)],2,5)
 bone='Pack';box(P(55,79,501),(11,44,56),12,4)
 shoulder=P(62,0,567);elbow=P(137,1,496);wrist=P(208,-10,414)
 hip=P(33,0,436);knee=P(117,-36,280);ankle=P(108,0,100)
 for n,par,a,c,w,d in [('Clavicle','Chest',P(9,0,564),shoulder,0,0),('UpperArm','Clavicle',shoulder,elbow,23,21),('Forearm','UpperArm',elbow,wrist,29,24),('Thigh','Pelvis',hip,knee,42,40),('Shin','Thigh',knee,ankle,33,37)]:
  bone=n+side;joint(bone,par if par in ['Chest','Pelvis'] else par+side,a,c)
  if w:
   if n in ['Thigh','Shin']:
    # Cross sections from medial return across the illuminated fold to the outer seam.
    rows=([(24,-30,440),(55,-22,447),(64,0,433),(46,30,427),(15,24,422),(10,-3,418)],
          [(36,-41,370),(43,-54,361),(102,-30,363),(103,10,352),(57,27,347),(35,-3,352)],
          [(91,-56,270),(121,-61,279),(122,-40,282),(117,-11,284),(94,-10,271),(89,-32,265)]) if n=='Thigh' else (
          [(94,-54,268),(116,-61,281),(124,-40,280),(122,-9,276),(97,-11,262),(90,-31,264)],
          [(70,-46,213),(78,-61,213),(129,-31,225),(127,13,216),(88,16,207),(68,-12,209)],
          [(88,-21,93),(113,-24,91),(126,0,98),(119,21,98),(94,24,98),(85,-1,96)])
    verts=[P(*pt) for row in rows for pt in row]
    faces=[list(range(6)),list(range(12,18))];cols=[3,3]
    for h in (0,6):
     for ix in range(6):
      a0=h+ix;a1=h+(ix+1)%6
      faces.extend([(a0,a1,a0+6),(a1,a1+6,a0+6)])
      col=[3,0,2,0,3,4][ix]
      cols.extend([col,col])
    if n=='Thigh':
     verts[7]=P(42,-52,359)
     cols[4]=0;cols[5]=0;cols[16]=0;cols[17]=0
    cols[0]=2;mesh(verts,faces,cols,.48)
   else:blade(a,c,w,d,s)
   if n=="Shin":a=P(110,-36,275);w=26;d=34
   oval([(a[0],a[1],a[2]+z,w*.53*r,d*.58*r) for z,r in [(-w*.55,.5),(0,1),(w*.55,.5)]],3)
 bone='Hand'+side;joint(bone,'Forearm'+side,wrist,P(231,-14,371))
 loft([[P(x+dx,-12+y,z) for dx,y in [(w,0),(0,-15),(-w,0),(0,13)]] for x,z,w in [(205,420,10),(224,392,25),(232,369,30)]],0,1)
 for j,(x,z,dx,dz) in enumerate([(212,379,-29,-29),(215,372,-3,-56),(232,372,12,-62),(250,376,28,-47)]):
  a=P(x,-14,z);c=P(x+dx,-17,z+dz);mid=V(a).lerp(V(c),.49)
  bone=['Thumb','Index','Middle','Ring'][j]+side;joint(bone,'Hand'+side,a,mid)
  tube(a,mid,11,0,5,10,1)
  parent=bone;bone='Tip'+str(j)+side;joint(bone,parent,mid,c);tube(mid,c,10,0,5,9,1)
 joint('Weapon'+side,'Hand'+side,P(231,12,373),P(231,47,373))
 bone='Foot'+side;joint(bone,'Shin'+side,ankle,P(110,-83,39));joint('Toe'+side,bone,P(110,-83,39),P(110,-146,36))
 def shoe(rows,k,be=2):
  loft([[P(108+x*w-y*.085,y,z) for x,y in [(1,h-25),(.65,h),(-.65,h),(-1,h-25),(-1,f+30),(-.75,f),(.75,f),(1,f+30)]] for z,w,f,h in rows],k,be)
 shoe([(0,62,-155,60),(9,66,-160,65),(39,59,-149,56)],14,3)
 shoe([(32,57,-148,57),(52,54,-141,52),(76,47,-70,48),(105,43,-36,44)],15,3)
 shoe([(81,46,-45,49),(111,46,-39,50)],16)
 shoe([(51,43,-139,-57),(64,40,-122,-50),(83,32,-62,-39)],14)
 box(P(111,-41,93),(61,21,58),14,5,(-16,0,0))
 loft([[P(115+x,y,z-21*(x/51)**2) for y,z in [(-46,97),(-92,73),(-92,82),(-46,106)]] for x in [-52,-33,0,33,52]],13,2)
 for sign in [-1,1]:
  leaf([P(108+sign*43,23,89),P(112+sign*54,-49,43),P(113+sign*49,-61,71)],14,4)
# scarf
for j,path in enumerate([[(53,34,577),(143,65,597),(180,87,648),(241,109,664),(298,132,643)],[(52,39,572),(153,83,561),(227,117,595),(281,151,554)]]):
 par='Chest'
 for i,(a,c) in enumerate(zip(path,path[1:])):
  a=V((-a[0],a[1],a[2]));c=V((-c[0],c[1],c[2]))
  bone=f'Tail{j+1}_{i+1}';joint(bone,par,a,c);par=bone
  offset=[(0,10),(9,16),(-7,18),(0,27),(12,33)] if not j else [(0,12),(0,16),(-4,17),(14,30)]
  u,v=[V((x,0,z)) for x,z in offset[i:i+2]]
  leaf([a-u,c-v,c+v],9 if i%2 else 8,4,1);leaf([a-u,c+v,a+u],8,4,1)

# triangular front returns
for s,side in [(1,'.L'),(-1,'.R')]:
 bone='Thigh'+side

 bone='Chest'
 leaf([P(0,-75,550),P(68,-33,584),P(0,-76,590)],8,8,1)
 leaf([P(0,-72,541),P(71,-29,587),P(0,-74,565)],8,6,1)
# segmented heel and toe guards
for s,side in [(1,'.L'),(-1,'.R')]:
 bone='Foot'+side
 for k in [-1,1]:
  for y0,y1 in [(-133,-69),(-64,-16),(-11,40)]:
   loft([[(s*(108-y*.085+k*w),y+dy,z) for w,z,dy in [(55,4,0),(65,4,0),(60,40,4),(54,40,4)]] for y in (y0,y1)],14,1.6)
 
 bone='Toe'+side
 loft([[(s*(121+dx),y,z) for dx,y in [(-w,-161),(w,-161),(w+12,-142),(-w-12,-142)]] for w,z in [(35,2),(22,43)]],14,2)
 bone='Pack'
 box((s*21,81,583),(11,11,33),11,2,(0,-s*9,0))
 if s==1:box((0,81,598),(40,11,10),11,2)
 box((s*17,81,598),(12,16,14),13,3)
 bone='Chest'
 strap([(s*40,-50,500),(s*41,-58,545),(s*58,-37,578)],19,5,12)
# toy, barrel toward -Y, origin in palm
part='Dart';bone='Prop'
box((0,0,0),(32,42,109),13,5,(17,0,0))
box((0,10,-4),(35,30,83),15,4,(17,0,0))
box((0,-21,65),(46,161,56),14,7,(0,0,0))
box((0,62,64),(45,39,55),13,5)
box((0,-52,40),(51,79,23),15,4)
box((0,-55,94),(15,41,6),16,2)
for s in (-1,1):
 for y in (-7,20):box((23*s,y,66),(4,15,26),13,1.3,(28,0,0))
tube((0,-92,65),(0,-112,65),18,7,24,be=2)
tube((0,-110,65),(0,-129,65),14,13,24,20,2)
tube((0,-26,34),(0,-29,12),6,13,10)
tube((0,-29,12),(0,-37,8),6,13)
loft([[(r*cos(i*tau/40),y,65+r*sin(i*tau/40)) for i in range(40)] for r,y in [(15,-121),(41,-153),(42,-157),(38,-158),(34,-153),(12,-129)]],13,1,True)
part='Balloon'
loft([ring(0,0,z,r,r,40) for z,r in [(19,5),(27,9),(36,22),(54,49),(77,70),(102,85),(131,91),(159,89),(183,81),(206,65),(223,43),(232,21),(234,3)]],20,0,True)
oval([(0,0,z,r,r) for z,r in [(0,12),(4,13),(16,6),(23,9)]],19,1,20)
oval([(0,0,z,9,9) for z in (16,21)],11,1,20)
objects={}
for name,(v,f,cs,groups,sm) in pieces.items():
 me=b.data.meshes.new(name);me.from_pydata(v,[],f);me.update()
 ob=b.data.objects.new(name,me);sc.collection.objects.link(ob);objects[name]=ob
 for m in mats:me.materials.append(m)
 for p,k,h in zip(me.polygons,cs,sm):p.material_index=k;p.use_smooth=h
 for g,ids in groups.items():ob.vertex_groups.new(name=g).add(ids,1,'REPLACE')
def render(name,w,h,target,scale,az=0,elev=0,samples=4):
 sc.render.engine='CYCLES';sc.cycles.samples=samples;sc.cycles.use_denoising=True
 sc.render.resolution_x=w;sc.render.resolution_y=h;sc.render.resolution_percentage=100
 sc.world=b.data.worlds.new('Porcelain');sc.world.use_nodes=True;sc.world.node_tree.nodes['Background'].inputs[0].default_value=( .49,.56,.69,1)
 sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - High Contrast'
 def place(ob,x,y,z):
  sc.collection.objects.link(ob);ob.location=V(target)+V((x,y,z));ob.rotation_euler=(V(target)-ob.location).to_track_quat('-Z','Y').to_euler()
 for x,y,z,p in [(-3,-4,4,470),(4,-2,2,260),(0,3,4,590)]:
  l=b.data.lights.new('Softbox','AREA');l.energy=p;l.shape='DISK';l.size=3
  place(b.data.objects.new('Light',l),x,y,z)
 cam=b.data.cameras.new('Lens');sc.camera=b.data.objects.new('Camera',cam);cam.type='ORTHO';cam.ortho_scale=scale
 place(sc.camera,6*sin(az),-6*cos(az),6*tan(elev))
 sc.render.filepath=str(src/(name+'.png'));b.ops.render.render(write_still=True)
def lineup(label,w=1400):
 for j,az in enumerate([0,pi/2,pi,-.72]):
  for ob in objects.values():
   if ob.name in ['Body','Expression']:
    o=ob.copy();sc.collection.objects.link(o);o.location.x=(j-1.5)*1.16;o.rotation_euler.z=az
 for ob in objects.values():ob.hide_render=True
 render(label,w,int(w*.357),(0,0,.753),4.68)
def include(f):exec((src/(f+'.py')).read_text(encoding='utf-8-sig'),globals())
if stage not in ('1','2'):include('surface')
if stage in ('1','2','3','design'):lineup('Pass'+stage,1650)
else:
 include('rig')
 include('motion')
 include('publish')
