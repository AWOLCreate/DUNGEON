import bpy,numpy as np
a=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
m=next(o for o in bpy.context.scene.objects if o.type=='MESH')
v=np.array([x.co[:] for x in m.data.vertices])
print(v.min(0),v.max(0),m.matrix_world,a.matrix_world)
names=[g.name for g in m.vertex_groups]
w=np.zeros((len(v),len(names)))
for x in m.data.vertices:
    for g in x.groups:w[x.index,g.group]=g.weight
print('max', (w>0).sum(1).max(),'error',abs(w.sum(1)-1).max(),'empty',[names[i] for i in np.where(w.sum(0)==0)[0]])
for z in [.06,.16,.22,.3,.55,.76,.85,.91,1.,1.15,1.25,1.35,1.45,1.5,1.62,1.8,1.9,1.98,2.1,2.2,2.28,2.36,2.44,2.55]:
    ids=np.where((abs(v[:,2]-z)<.019)&(v[:,0]>0))[0]
    ids=ids[v[ids,0].argsort()]
    for i in np.split(ids,np.where(np.diff(v[ids,0])>.06)[0]+1):
        if not len(i):continue
        q=v[i,:2];r=w[i].mean(0)
        print(z,len(i),np.round(q.min(0),3),np.round(q.max(0),3),' '.join(names[k]+':'+str(round(float(r[k]),2)) for k in np.where(r>.015)[0]))
for j,b in enumerate(names):
    if b.startswith('Right'):continue
    q=v[w[:,j]>.05]
    if len(q):print(b,len(q),np.round(q.min(0),2),np.round(q.max(0),2))
