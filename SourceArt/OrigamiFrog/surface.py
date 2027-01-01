def texture(name,arr,non=False):
 h,w=arr.shape[:2];im=b.data.images.new(name,w,h,alpha=False)
 if non:im.colorspace_settings.name='Non-Color'
 im.pixels.foreach_set(np.concatenate([arr,np.ones((h,w,1))],2).astype('f').flatten())
 im.filepath_raw=str(out/'Textures'/(name+'.png'));im.file_format='PNG';im.save()
 return im
rng=np.random.default_rng(92)
n=1024;Y,X=np.indices((n,n));idx=np.minimum(20,Y//128*4+X//256)
grain=rng.normal(0,.032,(n,n))+rng.normal(0,.012,(n//4,n//4)).repeat(4,0).repeat(4,1)
cloth=(idx==11)|(idx==12)
grain[cloth]+=.055*np.cos(X[cloth]*2)*np.sin(Y[cloth]*2)
grain[idx>=13]*=.23
base=np.array([[int(c[i:i+2],16)/255 for i in (0,2,4)] for c in palette])[idx]*(1+grain[:,:,None])
rough=np.array([.74]*6+[.69,.53,.76,.76,.76,.85,.84,.37,.55,.52,.6,.4,.62,.25,.145])[idx]+grain*.6
images=[texture('Kite_Albedo',base.clip(0,1)),texture('Kite_Roughness',np.repeat(rough[:,:,None],3,2),True)]
for i,name in enumerate(['Leaf paper','Trims and lining','Lacquer']):
 m=mats[i];m.name=name;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
 for j,img in enumerate(images):
  nd=nt.nodes.new('ShaderNodeTexImage');nd.image=img;nd.location=(-550,270-315*j)
  nt.links.new(nd.outputs[0],bs.inputs[['Base Color','Roughness'][j]])
for ob in objects.values():
 me=ob.data;uv=me.uv_layers.new(name='Palette')
 me.materials.clear()
 for m in (mats[:2] if ob.name=='Body' else [mats[2 if ob.name=='Balloon' else 1]]):me.materials.append(m)
 for p,k in zip(me.polygons,pieces[ob.name][2]):
  p.material_index=int(k>2) if ob.name=='Body' else 0
  normal=p.normal;u=normal.orthogonal().normalized();v=normal.cross(u)
  pts=[me.vertices[i].co-p.center for i in p.vertices]
  factor=min(480,54/max(.00001,max(x.length for x in pts)))
  for li,x in zip(p.loop_indices,pts):
   uv.data[li].uv=((128+k%4*256+x.dot(u)*factor)/1024,(64+k//4*128+x.dot(v)*factor)/1024)
 print(ob.name,len(me.loop_triangles))

