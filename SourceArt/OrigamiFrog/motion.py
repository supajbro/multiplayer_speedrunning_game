clips={}
def add(n,length,loop=False):clips[n]=(length,loop)
def pack(names,times,loop=False):
 for n,t in zip(names.split(),times):add(n,t,loop)
pack('Idle Idle_LookAround Idle_Stretch RaceReady',[108,116,92,38],True)
add('RaceStart',12)
gaits='Walk Jog Run Sprint Sprint_Fast Run_TurnLeft Run_TurnRight Run_Backwards Strafe_Left Strafe_Right Strafe_ForwardLeft Strafe_ForwardRight Strafe_BackwardLeft Strafe_BackwardRight'.split()
pack(' '.join(gaits),[32,22,18,16,12,18,18,22]+[20]*6,True)
pack('Run_Start Run_Stop Jump_Start Jump_Rise Jump_Apex',[10,14,7,13,10])
pack('Fall Fall_Fast Fall_Float Fall_NoBalloons',[30,20,54,16],True)
pack('Land_Light Land_Heavy Land_Running Slide_Enter Slide_Loop Slide_Exit Slide_Jump Slide_Downhill Dive_Start Dive_Loop Dive_Land Dive_ToSlide',[8,15,9,9,24,10,9,28,10,20,12,12])
for d in ['Left','Right']:
 add('WallContact_'+d,9);add('WallJump_'+d,12)
pack('Weapon_Idle Weapon_Aim Weapon_Fire Weapon_FireBackwards Weapon_Equip Weapon_Unequip Weapon_Reload Weapon_AimUp Weapon_AimDown',[60,45,8,16,16,15,38,34,34])
pack('BalloonPop_Reaction Hit_Front Hit_Back Hit_Left Hit_Right Stumble Knockdown GetUp Respawn Victory Defeat',[17,11,11,11,11,22,19,31,26,78,57])
for n in ['Dive_Loop','Slide_Loop','Slide_Downhill','Weapon_Idle','Weapon_Aim','Weapon_AimUp','Weapon_AimDown']:add(n,clips[n][0],True)
def blend(t,*keys):
 t=clamp(t)*(len(keys)-1);i=min(int(t),len(keys)-2);u=t-i;u=u*u*(3-2*u)
 return keys[i]*(1-u)+keys[i+1]*u
def pose(n,t):
 a=t*tau;wave=sin(a);bob=1-cos(a);pulse=sin(pi*t)**2
 R={};x=y=lean=roll=turn=look=tilt=nod=0
 z=-6+3*wave;spread=0;speed=0;arms=0;fold=0;panic=0
 race=n in ['RaceReady','RaceStart'];slide=n.startswith('Slide') or n=='Dive_ToSlide';dive=n.startswith('Dive')
 gun=n.startswith('Weapon');run=n in gaits or n in ['Run_Start','Run_Stop','Land_Running','RaceStart','Stumble']
 wall=n.startswith('Wall');jump=n.startswith('Jump') or n=='Slide_Jump'
 hit=n.startswith('Hit');hero=n=='Poster'
 phase=a;stride=0;sideways=0;back=1;thrust=0;duck=0;fall=n.startswith('Fall')
 if n.startswith('Idle'):
  x=7*wave;roll=2*wave;lean=4+1.7*wave;nod=-2*wave;arms=3*cos(a)
  if n=='Idle_LookAround':look=blend(t,0,48,43,-57,-45,0);tilt=10*sin(2*a);nod+=8*sin(3*a)
  if n=='Idle_Stretch':arms=108*pulse;lean-=16*pulse;roll+=15*sin(2*a)*pulse;z-=14*sin(2*a)**2
 if run:
  speed={'Walk':.25,'Jog':.5,'Sprint':1.22,'Sprint_Fast':1.45,'Run_Backwards':.63}.get(n,.72 if 'Strafe' in n else 1)
  if n not in gaits:
   phase=t*pi
   speed*=blend(t,1,.7,0) if n=='Run_Stop' else blend(t,0,.85,1) if n in ('Run_Start','RaceStart') else 1
  if 'Strafe' in n:sideways=(1 if 'Left' in n else -1)*(.68 if 'ward' in n else 1)
  if 'Back' in n:back=-1
  stride=(95+73*speed)*(1-.45*abs(sideways));z=-39-24*speed-13*speed*cos(2*phase);lean=6+19*speed*back;turn=10*sin(phase+.9)*speed
  roll=3*cos(phase)+13*sideways;x=11*cos(phase)+14*sideways;turn+=14*sideways
  if 'Turn' in n:
   sign=1 if 'Left' in n else -1;roll+=sign*17;look=sign*26;turn+=sign*15;x+=sign*24
  if n=='Run_Stop':lean-=31*pulse;z-=47*pulse
  if n=='Stumble':lean+=38*pulse;z-=104*pulse;roll+=21*sin(a)*pulse;panic=pulse
 if race:
  duck=1 if n=='RaceReady' else blend(t,1,1,0,0)
  z=z*(1-duck)+duck*(-166+wave*6);lean=lean*(1-duck)+duck*(48+3*wave);turn+=17*duck;nod=-20*duck
 if jump:
  q=blend(t,0,-1,1) if n=='Jump_Start' else 1-t if n=='Jump_Rise' else .15*wave
  z=blend(t,-6,-97,6) if n=='Jump_Start' else 6
  lean=14-10*q;arms=77*q;fold=(t if n=='Jump_Rise' else 1 if n=='Jump_Apex' else 0)
  nod=-12+10*t
 if fall:
  fold=.37+.12*wave;lean=19+6*wave;arms=94+11*wave
  if n=='Fall_Fast':lean=44+4*wave;arms=46+7*wave;fold=.18
  if n=='Fall_Float':lean=-12+5*wave;arms=67+10*wave;fold=.49;roll=9*wave;look=14*sin(a+.8);z+=12*wave
  if n=='Fall_NoBalloons':panic=1;arms=94;roll=16*wave;lean=-16+9*cos(a);nod=-18
 if n.startswith('Land'):
  power={'Land_Heavy':1,'Land_Light':.45,'Land_Running':.57}[n];p=blend(t,0,1,.25,0)*power
  z-=155*p;lean+=39*p;arms=55*p;spread=53*p
 if slide or dive:
  f=blend(t,0,1,1) if n=='Slide_Enter' else 1-blend(t,0,.35,1) if n in ['Slide_Exit','Slide_Jump'] else 1
  if dive:f=0
  if n=='Dive_ToSlide':f=blend(t,0,.44,1)
  g=1-f if n=='Dive_ToSlide' else blend(t,0,.63,1) if n=='Dive_Start' else 1 if dive else 0
  z=-6-305*f-191*g;lean=-54*f+83*g;nod=42*f-64*g;turn=9*f;roll=3*wave
  if n=='Slide_Jump':arms=108*(1-f)
  if n=='Slide_Downhill':lean+=7;roll+=11*cos(a);arms=17
  if n=='Dive_Land':z-=105*blend(t,0,1,.88);lean+=7*pulse
 if wall:
  sign=1 if n.endswith('Left') else -1
  thrust=blend(t,0,-.2,1,1) if 'Jump' in n else blend(t,-.5,0,0)
  roll=-sign*(12+28*thrust);turn=sign*(30-64*thrust);look=-sign*(34+6*thrust);lean=17;z=-72+48*thrust
 if gun:z=0;lean=0;turn=0;nod=1.5*wave;look=0
 if hit or n=='BalloonPop_Reaction':
  p=blend(t,0,1,.3,-.09,0);z-=50*p;arms=44*p
  if hit:
   lean=p*{'Hit_Front':-26,'Hit_Back':38}.get(n,8);roll=p*{'Hit_Left':-28,'Hit_Right':28}.get(n,0);tilt=roll*.5
  else:nod=-42*p;roll=15*p;look=32*p;arms=111*p
 if n in ['Knockdown','GetUp']:
  f=blend(t,0,.2,1,.93,1) if n=='Knockdown' else blend(t,1,.82,.53,.25,0)
  z=-6-295*f;lean=-86*f;arms=65*f;nod=17*f
  if n=='GetUp':lean+=63*pulse;z-=45*pulse
 if n=='Victory':
  arms=blend(t,0,111,94,114,96,112,84);roll=12*sin(a*3)*pulse;z+=55*max(0,sin(a*3))**3*pulse;look=32*wave;nod=-19*pulse
 if n=='Defeat':
  p=blend(t,0,.75,.63,1);z-=114*p;lean=29*p;nod=27*p;look=21*sin(a*2)*p;arms=-13*p
 if n=='Respawn':
  z=blend(t,88,-143,-25,-6);arms=blend(t,123,53,30,0);lean=blend(t,0,34,9,0);look=32*wave
 if hero:z=-276;lean=53;roll=-21;turn=9;nod=-35;look=-25;tilt=9
 off=V((x,y,z));pel=V((0,0,431))+off
 R['Pelvis']=rot();R['Spine']=rot(lean*.38,roll*.44,turn*.4);ch=R['Chest']=rot(lean,roll,turn)
 chest=pel+V((0,0,37))+R['Spine']@V((0,0,52))
 R['Neck']=rot(lean*.7+nod*.5,roll*.6,turn+look*.36)
 R['Head']=rot(lean*.5+nod*.64,roll*.55+tilt,turn+look)
 if slide or dive:R['Head']=rot(lean+nod,roll,turn)
 for s,d in [(1,'.L'),(-1,'.R')]:
  hip,knee=bones['Thigh'+d][1:];ank=bones['Shin'+d][2];hip=hip+off
  foot=ank.copy();toe=lift=0;pole=V((s*.6,-1,0));q=phase+(0 if s>0 else pi);swing=cos(q);up=max(0,-sin(q))
  if run:
   vec=V((sideways,-back*sqrt(1-sideways**2),0));foot+=vec*stride*(swing if sin(q)<0 else 1-2*(q%tau)/pi)
   foot.x+=s*(abs(sideways)*93-37);foot.z+=up**2*(27+speed*114);toe=up*max(0,-swing)*69*speed
   if n=='Run_Stop':foot=foot.lerp(ank,t)
   if n=='Run_Start':foot=foot.lerp(ank,(1-t)**3)
  if race:
   foot=foot.lerp(ank+V((-s*31,s*156,38 if s>0 else 0)),duck);toe+=duck*(34 if s>0 else 0)
  if jump or fall:
   foot+=V((s*47*fold,(74+139*s)*fold,(145+66*s)*fold));toe=fold*32+panic*32;pole.x*=2
   if panic:foot.z+=75+s*65*wave;foot.y+=s*75*cos(a)
  if slide or dive:
   foot+=V((-s*19*f,(-298+38*s)*f+340*g,(4+5*s)*f+(122+s*18*wave)*g));toe=-36*f+124*g
   if n=='Dive_ToSlide':
    foot.x+=s*202*sin(pi*f);pole=V((s*1.4,-.68,1.2))
   if n=='Dive_Land':foot.z-=97*blend(t,0,1,.9)
  if n in ['Knockdown','GetUp']:foot+=V((s*32,-309*f,14*f));toe=-48*f
  if wall:
   if s==sign:foot=hip+V((s*(166+140*thrust),74,-120+93*thrust));pole=V((s,-1,.3));toe=25
   else:foot=hip+V((s*63,-145, -102-156*thrust));toe=31
  if hero:foot=V((s*300,20+s*13,100));pole=V((s,0,1))
  foot.x+=s*spread
  if n=='Victory':foot.z+=max(0,z+6)*(1.25+s*.2)
  if run or race or slide or dive or n in ['Knockdown','GetUp']:
   foot.z=max(foot.z,(7*sin(pi*f) if slide else 0)+100*cos(radians(toe))+max(58*sin(-radians(toe)),161*sin(radians(toe))))
  R['Thigh'+d],R['Shin'+d]=solve(hip,knee+off,ank+off,foot,pole)
  R['Foot'+d]=rot(toe,-s*(83*(1-max(0,thrust)) if wall and s==sign else 0),s*(30 if hero else 3))
  R['Toe'+d]=R['Foot'+d]@rot(-max(0,toe)*.18)
  if gun:
   for j in ['Thigh','Shin','Foot','Toe']:R[j+d]=rot()
  _,sh,el=bones['UpperArm'+d];wr=bones['Forearm'+d][2]
  org=ch@(sh-V((0,0,520)))+chest
  u=V((s*59,5,-85));v=V((s*63,-24,-84))
  if run:
   u=V((s*35,swing*(47+46*speed)+26,-76+speed*33));v=V((s*19,-100+swing*21,29-89*swing))
  if race:u=u.lerp(V((s*41,s*98,-48)),duck);v=v.lerp(V((s*14,-65,-90*s)),duck)
  if slide or dive:
   u=u.lerp(V((s*76,63,-49)),f).lerp(V((s*43,-99,3)),g);v=v.lerp(V((s*22,94,-33)),f).lerp(V((s*6,-105,8)),g)
  if wall:
   u=V((s*80,-48,34 if s==sign else -65));v=V((s*80,-15,81)) if s==sign else V((0,-98,46))
   u=u.lerp(V((s*82,s*sign*80,46)),clamp(thrust));v=v.lerp(u,clamp(thrust))
  if panic:
   u.y+=81*panic*sin(q);v.y+=100*panic*cos(q)
  swingarm=rot(0,-s*(arms+panic*24*sin(q)),0)
  u=swingarm@u;v=swingarm@v
  if jump:u.y-=79;v.y-=76
  if n=='Fall_Fast':u.y+=130;v.y+=146
  if n=='Victory' and s<0:u.y-=47;v.y-=71
  hand=parallel(wr-el,v)
  if (gun and s<0) or (hero and s>0):
   aim=0;recoil=0;yaw=0;reach=1;drop=0
   if n=='Weapon_Idle':aim=-42+3*wave;reach=.69
   if n=='Weapon_AimUp':aim=41+wave
   if n=='Weapon_AimDown':aim=-38+wave
   if 'Fire' in n:recoil=blend(t,0,1,.25,0,0);aim+=recoil*17
   if 'Backwards' in n:yaw=-163*blend(t,0,.49,1,1,1,.49,0);recoil=blend(t,0,0,1,0,0);aim=21*recoil
   if n in ['Weapon_Equip','Weapon_Unequip']:
    p=blend(t if n=='Weapon_Equip' else 1-t,0,.46,1);aim=-78*(1-p);yaw=-29*(1-p);reach=.87+.13*p
   if n=='Weapon_Reload':reach=1-.38*pulse;aim=14*pulse;yaw=26*pulse
   if hero:aim=10;reach=.72;yaw=17
   aimR=rot(-aim,0,yaw)
   dest=org+V((s*55,0,0))+aimR@V((0,-(189*reach-41*recoil),-14+3*wave))
   r1,r2=solve(sh,el,wr,sh+dest-org,V((s*.6,.25,-1)))
   hand=aimR@M(((0,-s,0),(0,0,1),(-s,0,0))).to_quaternion()
   R['Weapon'+d]=aimR
   for j,k in enumerate(['Thumb','Index','Middle','Ring']):
    m,tip=bones[k+d][1:];end=bones['Tip'+str(j)+d][2]
    R[k+d]=aimR@parallel(tip-m,V((-s*9,-21,3 if j==1 else 0) if j else (s*24,-8,12)))
    R['Tip'+str(j)+d]=aimR@parallel(end-tip,V((-s*29,3,0) if j else (0,-19,-12)))
  elif hero:
   r1,r2=solve(sh,el,wr,sh+V((-65,-159,49))-org,V((-1,0,-1)));hand=rot(-60,0,-12)
  else:
   if gun:
    u=V((51,5,-91));v=V((26,-49,-86))
    if n=='Weapon_Reload':u=u.lerp(V((-49,-86,-40)),pulse);v=v.lerp(V((-93,-48,5)),pulse)
    hand=parallel(wr-el,v)
   r1=parallel(el-sh,u);r2=parallel(wr-el,v)
  R['UpperArm'+d]=r1;R['Forearm'+d]=r2;R['Hand'+d]=hand
 for j in range(2):
  for i in range(4-j):
   p=a*(2 if run else 1)-i*.73+j*1.6
   R[f'Tail{j+1}_{i+1}']=rot(lean*.25,roll*.4+sin(p)*(6+i*2+speed*5)+12*speed,turn-14-23*speed+cos(p)*7)
   if hero:R[f'Tail{j+1}_{i+1}']=rot(7,9-14*j,-22+6*i)
 local={}
 for k,(par,_,_) in bones.items():
  prev=R.get(par,rot());R.setdefault(k,prev)
  local[k]=rest[k].inverted()@prev.inverted()@R[k]@rest[k]
 return rest['Pelvis'].inverted()@(off*S),local
