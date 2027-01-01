import bpy as b
from mathutils import Vector as V
import numpy as np
r=b.data.objects['Armature'];sc=b.context.scene
o=b.data.objects['Body']
pts=np.zeros(len(o.data.vertices)*3,dtype='f')
for a in b.data.actions:
 r.animation_data.action=a
 heights=[]
 for i in range(1,int(a.frame_range[1])+1):
  sc.frame_set(i)
  ob=o.evaluated_get(b.context.evaluated_depsgraph_get())
  ob.data.vertices.foreach_get('co',pts)
  heights.append((min(pts[2::3]),max(pts[2::3])))
 print(a.name,*[round(float(v),3) for v in (min(x for x,y in heights),max(x for x,y in heights),max(y for x,y in heights))])

