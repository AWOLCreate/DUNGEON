import bpy,numpy as np,os
sc=bpy.context.scene
m=next(o for o in sc.objects if o.type=='MESH')
a=bpy.data.objects['DUNGEON_Humanoid']
v=np.array([q.co[:] for q in m.data.vertices])
w=[sum(g.weight for g in q.groups) for q in m.data.vertices]
rows=['verts %d, UV %d, max weights %d, normalization %.9g'%(len(v),len(m.data.uv_layers),max(len(q.groups) for q in m.data.vertices),max(abs(x-1) for x in w))]
out=os.path.dirname(os.path.abspath(__file__))
import json
with open(out+'/timing.json') as f:cycles=json.load(f)
for kind,count,stride,stance in cycles:
    a.animation_data.action=bpy.data.actions['AN_'+kind]
    start=None
    contacts=[]
    for i in range(count+1):
        sc.frame_set(1+i)
        skin=m.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
        points=np.empty(len(v)*3,dtype=np.float32)
        skin.vertices.foreach_get('co',points)
        points=points.reshape(-1,3)
        if i==0:start=points
        for s,name in [(1,'Left'),(-1,'Right')]:
            foot=points[(s*v[:,0]>0)&(v[:,2]<.23)]
            phase=(i/count+(0 if s==1 else .5))%1
            ankle=a.pose.bones[name+'Foot'].head
            if (stride and phase<=stance) or kind in ['Idle','Land']:
                contacts.append((phase,name,round(float(foot[:,2].min()-.035)*500,2)))
    err=[h for _,_,h in contacts]
    rows.append('%s loop %.4fmm; contact samples %d; height error %.2f..%.2f mm'%(kind,abs(start-points).max()*500,len(err),min(err or [0]),max(err or [0])))
    if any(abs(e)>12 for e in err):rows.append(str([(round(t,2),n,h) for t,n,h in contacts if abs(h)>12][:12]))
print(*rows,sep='\n')
open(out+'/contact.txt','w').write('\n'.join(rows))
