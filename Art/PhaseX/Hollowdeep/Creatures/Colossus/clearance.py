# Which of his parts pass into which, over every frame of every clip: the deepest corner, in game metres. Boots are taken as domes and the
# hammer head as a cylinder, a little larger than they are. blender -b ColossusForged.blend --python clearance.py
import bpy,sys,os,numpy as np
HERE=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,HERE)
import rigmath as R,clips as C
from mathutils import Matrix,Vector
from mathutils.bvhtree import BVHTree
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE');body=next(o for o in bpy.data.objects if o.type=='MESH');me=body.data
book=R.load(os.path.join(HERE,'key_poses.json'));make=C.Maker(arm,book);cl=make.everything();rig=make.rig
names=[g.name for g in body.vertex_groups];lead=np.array([max(v.groups,key=lambda g:g.weight).group for v in me.vertices]);co=np.array([v.co for v in me.vertices])
GR=dict(hammer=['Hammer']+['Petal%d'%i for i in range(8)],haft=[],body=['Chest','PlateC','PlateB','Core','Waist','Pelvis','GateL','GateR'],head=['Head','Neck'],stacks=['StackL','StackR'],bootL=['FootL'],bootR=['FootR'],shinL=['ShinL','CollarL'],shinR=['ShinR','CollarR'],thighL=['ThighL'],thighR=['ThighR'],padL=['PlateL'],padR=['PlateR'],foreR=['ForeR'],foreL=['ForeL'],handL=['HandL']+['Claw%d%s'%(i,j) for i in range(4) for j in 'ABC'],handR=['HandR'])
rest={b.name:b.matrix_local.copy() for b in arm.data.bones}
T=np.array(rest['HammerTip'].translation);J=np.array(rest['HammerJet'].translation);A=(T-J)/np.linalg.norm(T-J);ax=(co-T)@A;rad=np.linalg.norm(co-T-np.outer(ax,A),axis=1)
rng=np.random.default_rng(1);bone=np.array(names)[lead]
# sample points (outer verts) per bone, and the hammer head as a capped cylinder: exact and quick
pts={}
for b in set(bone):
    i=np.nonzero(bone==b)[0]
    if b=='Hammer':i=i[rad[i]<1.3]
    pts[b]=co[rng.choice(i,min(len(i),500),replace=False)]
def show(b):return rest.get(b)
M=lambda m:np.array(m)
print('AXES hammer r1.05 len3.4');worst={}
import fix,grip;fix.apply(cl,make)
if "old" not in sys.argv:grip.apply(cl,make)
for n,(poses,_) in cl.items():
    for f,p in enumerate(poses[::2]):
        w=rig.world(p);D={}
        def mat(b):
            # new bones ride on their parents
            q=b;off=None
            while q not in w:q=arm.data.bones[q].parent.name
            return M(w[q])@np.linalg.inv(M(rest[q]))
        H=mat('Hammer');Hi=np.linalg.inv(H)
        for g,bs in GR.items():
            if g in('hammer','haft','handR','foreR'):continue
            for b in bs:
                if b not in pts:continue
                v=pts[b]@(m:=Hi@mat(b))[:3,:3].T+m[:3,3];a=(v-T)@A;r=np.linalg.norm(v-T-np.outer(a,A),axis=1)
                d=np.minimum(1.04-r,np.minimum(.1-a,a+3.35));k=d.max()
                if k>.05:
                    key=(n,'hammer',g);
                    if k>worst.get(key,(0,))[0]:worst[key]=(k,f*2,(d>.05).mean())
        for L in 'LR':
            # boots against each other and the claw against boots: boot as a dome
            c=mat('Foot'+L);ci=np.linalg.inv(c);cx=2.08*(1 if L=='L' else -1)
            for g in('handL','foreL','handR','foreR','boot'+('R' if L=='L' else 'L'),'shin'+('R' if L=='L' else 'L')):
                for b in GR[g]:
                    if b not in pts:continue
                    v=pts[b]@(m:=ci@mat(b))[:3,:3].T+m[:3,3];r=np.hypot(v[:,0]-cx,v[:,1]+.22);R_=np.interp(v[:,2],[0,.35,1.14,1.85,2.0],[1.7,1.7,1.5,1.05,0]);d=np.minimum(R_-r,v[:,2]);k=d.max()
                    if k>.05:
                        key=(n,'boot'+L,g)
                        if k>worst.get(key,(0,))[0]:worst[key]=(k,f*2,(d>.05).mean())
for k,v in sorted(worst.items(),key=lambda x:-x[1][0]):
    if v[0]*C.K>.08:print('CL %-24s %-7s in %-7s %.2f m frame %d of %d, %.0f%%'%(k[0],k[1],k[2],v[0]*C.K,v[1],len(cl[k[0]][0]),v[2]*100))
