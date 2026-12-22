# What his cloth lies on and is held off by (SovereignCape.cs): every plated part of him as a small block of distances, taken
# from the harness itself as he stands in the rest pose. Negative inside. The mail between the plates gives with every
# joint, so it is no part of any block (the skirt between his thighs is measured in the game). Written in the game's own frame: x to his right as
# Unity sees it (-x here), y up, z the way he faces.
import bpy,struct,os,sys
import numpy as np
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
SIDES=dict(Pauld=.06,Arm=.05,Elbow=.05,Fore=.05,Cuff=.05,Hand=.05,Thigh=.055,Tasset=.05,Knee=.05,Shin=.05,Foot=.05)
MORE=dict(Hand=['FingA1','FingA2','FingB1','FingB2','Thumb1','Thumb2'],Foot=['Toe'])
PARTS=[('Chest',.06,['Chest']),('Spine',.06,['Spine']),('Root',.06,['Root']),('Mask',.06,['Mask'])]+[(n+s,c,[k+s for k in[n]+MORE.get(n,[])]) for n,c in SIDES.items() for s in'LR']
ROOM=.11
def sphere(n=54):
    i=np.arange(n)+.5;z=1-2*i/n;a=np.pi*(1+5**.5)*i;r=np.sqrt(1-z*z);return [V(x) for x in np.stack([r*np.cos(a),r*np.sin(a),z],1).tolist()]
def mesh(o):
    me=o.data;me.calc_loop_triangles();mail={i for i,m in enumerate(me.materials) if m.name.endswith('Mail')};P=np.empty(len(me.vertices)*3);me.vertices.foreach_get('co',P);P=P.reshape(-1,3);T=np.empty(len(me.loop_triangles)*3,int);me.loop_triangles.foreach_get('vertices',T);T=T.reshape(-1,3)[[t.material_index not in mail for t in me.loop_triangles]]
    names=[g.name for g in o.vertex_groups];return P,T,np.array([names[max(v.groups,key=lambda k:k.weight).group] for v in me.vertices])
def grid(P,cell):
    lo=P.min(0)-ROOM;n=np.ceil((P.max(0)+ROOM-lo)/cell).astype(int)+1;g=np.stack(np.meshgrid(*[np.arange(k) for k in n],indexing='ij'),-1).reshape(-1,3)*cell+lo;return lo,n,g
def hull(P):
    """The part with its open ends closed: half spaces all round it."""
    r=np.array([tuple(v) for v in sphere(500)]);return np.concatenate([r,(P@r.T).max(0)[:,None]],1)
def solids():
    P,T,who=mesh(bpy.data.objects['Harness']);all_=BVHTree.FromPolygons(P.tolist(),T.tolist());rays=sphere();out=[]
    for name,cell,bones in PARTS:
        t=T[np.isin(who[T[:,0]],bones)];ids=np.unique(t);own=P[ids];tree=BVHTree.FromPolygons(P.tolist(),t.tolist());lo,n,g=grid(own,cell);d=np.array([tree.find_nearest(V(q))[3] for q in g.tolist()])
        H=hull(own);inn=np.flatnonzero((g@H[:,:3].T<=H[:,3]+1e-6).all(1))
        for i in inn:
            q=V(g[i].tolist())
            if sum(all_.ray_cast(q,r)[0] is not None for r in rays)>=.68*len(rays):d[i]=-d[i]
        out.append((name,lo,cell,n,d.reshape(n)))
    # The greatsword is thin: a skin round its steel.
    P,T,_=mesh(bpy.data.objects['Greatsword']);tree=BVHTree.FromPolygons(P.tolist(),T.tolist());lo,n,g=grid(P,.07);out.append(('Sword',lo,.07,n,np.array([tree.find_nearest(V(q))[3] for q in g.tolist()]).reshape(n)-.015));return out
def write(path):
    arm=bpy.data.objects.get('Sovereign');S=solids();o=[struct.pack('<i',len(S))];data=[];at=0
    for name,lo,cell,n,d in S:
        # (x,y,z) here is (-x,z,-y) there: the block is turned with it.
        d=d[::-1,::-1,:].transpose(0,2,1);m=(-(lo[0]+(n[0]-1)*cell),lo[2],-(lo[1]+(n[1]-1)*cell));h=arm.data.bones[name].head_local
        o.append(name.encode().ljust(16,b'\0')+struct.pack('<3f',-h[0],h[2],-h[1])+struct.pack('<3f',*m)+struct.pack('<f',cell)+struct.pack('<4i',d.shape[0],d.shape[1],d.shape[2],at));q=np.clip(np.round(d*1e4),-32000,32000).astype('<i2');data.append(q.tobytes());at+=q.size
        print('SOLID %-8s %-14s inside %4d of %5d  deepest %.3f'%(name,d.shape,(d<0).sum(),d.size,d.min()))
    open(path,'wb').write(b''.join(o)+struct.pack('<i',at)+b''.join(data));print('SOLIDS',len(S),at,os.path.getsize(path))
if __name__=='__main__':
    sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));sys.dont_write_bytecode=True
    import rig;rig.build(shaded=False);write(sys.argv[sys.argv.index('--')+1])
