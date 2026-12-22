# The clipping audit: where the outer face of one plate comes up through the outer face of another, away from both their
# edges, and can be seen from outside. (An edge resting on its neighbour is how armour lies; that is not counted.)
#   blender -b --python clash.py -- [least number of crossing faces]
import bpy,sys,os,json
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));sys.dont_write_bytecode=True
import numpy as np,time
from mathutils import Vector as V3
from mathutils.bvhtree import BVHTree
# Set into or laid on another plate on purpose.
LAID=('rivet','rib','leaf','crisp','stone','gem','lathe','signs','setting','strap','forged')
ON=('border','sweep','lay','blade','heart','cords');OWN=({'cape','lay'},{'tabard','lay'},{'heart','<module>'})
UNDER=('Royal Dark','Royal Visor','Royal Lining')
g_=(1+5**.5)/2;DIRS=[V3(x).normalized() for x in[(a,b*g_,0) for a in(-1,1) for b in(-1,1)]+[(0,a,b*g_) for a in(-1,1) for b in(-1,1)]+[(b*g_,0,a) for a in(-1,1) for b in(-1,1)]+[(a,b,c) for a in(-1,1) for b in(-1,1) for c in(-1,1)]]
class Look:
    """Reads the plates once; at(deps) then judges any pose of them."""
    def __init__(s,objs):
        s.o=[];s.bones={}
        for o in objs:
            me=o.data;n=len(me.vertices);g=np.empty(n,np.int32);me.attributes['plate'].data.foreach_get('value',g);c=np.empty(n*4,np.float32);me.color_attributes['Wear'].data.foreach_get('color',c);rim=c.reshape(-1,4)[:,0]>.55
            kind={int(k):v for k,v in json.loads(me['plates']).items()};under=[m.name in UNDER for m in me.materials];F={};every=[]
            for p in me.polygons:
                q=tuple(p.vertices);every.append(q)
                if under[p.material_index] or any(rim[i] for i in q):continue
                F.setdefault(int(g[q[0]]),[]).append(q)
            plates=[]
            for k,f in F.items():
                name=kind.get(k,'?')
                if name.split()[0] in LAID:continue
                ix=sorted({i for q in f for i in q});at={i:j for j,i in enumerate(ix)};label=o.name[:3]+' '+name;s.bones.setdefault(label,set()).update(o.vertex_groups[g_.group].name for i in ix[::max(1,len(ix)//60)] for g_ in me.vertices[i].groups if g_.weight>.04);plates.append((label,np.array(ix),[tuple(at[i] for i in q) for q in f]))
            s.o.append((o,n,plates,every))
    def at(s,deps=None,least=3,want=None):
        P=[];VV=[];FF=[];k=0
        for o,n,plates,every in s.o:
            e=o.evaluated_get(deps) if deps else o;me=e.data;v=np.empty(n*3,np.float32);me.vertices.foreach_get('co',v);v=v.reshape(-1,3).astype(float);VV.append(v);FF+=[tuple(i+k for i in q) for q in every];k+=n
            for name,ix,f in plates:
                w=v[ix];P.append((name,w.min(0),w.max(0),w,f))
        T=[None]*len(P);tree=None;out=[]
        def t(i):
            if T[i] is None:T[i]=BVHTree.FromPolygons(P[i][3].tolist(),P[i][4])
            return T[i]
        for i in range(len(P)):
            for j in range(i+1,len(P)):
                if (P[i][1]>P[j][2]).any() or (P[j][1]>P[i][2]).any():continue
                a,b=P[i][0].split(),P[j][0].split();x,y=a[2].split(':')[0],b[2].split(':')[0]
                # A border, a cord or a crown's moulding lies on its own plate.
                if (x==y and (a[1] in ON or b[1] in ON)) or {x,y} in OWN:continue
                if want and not want(P[i][0],P[j][0]):continue
                h=t(i).overlap(t(j))
                if len(h)<least:continue
                if tree is None:tree=BVHTree.FromPolygons(np.concatenate(VV).tolist(),FF)
                seen=[]
                for a,b in h[::max(1,len(h)//40)]:
                    p=P[i][3][list(P[i][4][a])];q=P[j][3][list(P[j][4][b])];c=V3(((p.mean(0)+q.mean(0))/2).tolist());free=0
                    for d in DIRS:
                        if tree.ray_cast(c+d*.022,d,3.)[0] is None:free+=1
                    if free>=3:seen.append((free,tuple(c)))
                if seen:
                    c=np.array([x[1] for x in seen]);out.append((len(h)*len(seen)//len(h[::max(1,len(h)//40)]),P[i][0],P[j][0],c.min(0).round(2).tolist(),c.max(0).round(2).tolist()))
        return sorted(out,reverse=True,key=lambda x:x[0])
def moves(folder,king,solver,every=.25):
    """Every movement, a few frames a second: what crosses there that does not cross at rest. Plates carried by the same single
    bone are left out (they cannot move against each other), and so is the cape, which the game hangs live."""
    os.makedirs(folder,exist_ok=True);objs=[o for o in bpy.data.objects if o.type=='MESH' and o.name in('Harness','Cloth','Greatsword')];L=Look(objs)
    fixed=lambda a,b:len(L.bones[a])==1 and L.bones[a]==L.bones[b];deps=bpy.context.evaluated_depsgraph_get();rest={}
    for c,a,b,lo,hi in L.at(deps,1,lambda a,b:not fixed(a,b)):rest[a,b]=rest.get((a,b),0)+c
    seen={};t0=time.time()
    for n,c,sol,T in solver:
        king.last={};last=len(sol)-1;k=max(1,round(every*45));hits=0
        for i in sorted(set(list(range(0,last+1,k))+[last])):
            king.show(*sol[i]);bpy.context.view_layer.update();got={}
            for c_,a,b,lo,hi in L.at(bpy.context.evaluated_depsgraph_get(),4,lambda a,b:not fixed(a,b)):
                x=got.setdefault((a,b),[0,lo,hi]);x[0]+=c_
            for q,(c_,lo,hi) in got.items():
                w=c_-rest.get(q,0)
                if w>=6:seen.setdefault(q,[]).append((w,n,i/45,lo,hi));hits+=w
        print('CLIP %-14s %4d  %.0fs'%(n,hits,time.time()-t0),flush=True)
    out=[]
    for q,v in seen.items():
        v.sort(key=lambda x:-x[0]);clips=sorted({x[1] for x in v});out.append((sum(x[0] for x in v),q,v,clips))
    out.sort(key=lambda x:-x[0])
    for s_,(a,b),v,clips in out:print('CROSS %5d  %-32s %-32s in %2d clips, %3d frames, worst %s'%(s_,a,b,len(clips),len(v),', '.join('%s@%.2f %d'%(x[1],x[2],x[0]) for x in v[:3])))
if __name__=='__main__':
    import forge,armour,head,blade,cloth
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    made=armour.make(skip=('edge','socket','ember'));a=sys.argv[sys.argv.index('--')+1:]
    for x in Look(made).at(None,int(a[0]) if a else 3):
        if x[1].endswith(' R') and x[2].endswith(' R'):continue
        print('CLASH %4d  %-34s %-34s %s %s'%(x[0],x[1],x[2],[round(k,2) for k in x[3]],[round(k,2) for k in x[4]]))

class Steel:
    """His own sword against his own plates: how much of its length lies inside them, frame by frame."""
    def __init__(self,king):
        import bpy,rig
        from mathutils import Vector as V
        from mathutils.bvhtree import BVHTree
        o=bpy.data.objects['Harness'];me=o.data;names={g.index:g.name for g in o.vertex_groups};top=[]
        for v in me.vertices:
            g=max(v.groups,key=lambda g:g.weight,default=None);top.append(names[g.group] if g else 'Root')
        co=[v.co.copy() for v in me.vertices];by={};self.trees={}
        for f in me.polygons:by.setdefault(top[f.vertices[0]],[]).append(tuple(f.vertices))
        for b,fs in by.items():
            ix={};pts=[]
            for f in fs:
                for i in f:
                    if i not in ix:ix[i]=len(pts);pts.append(co[i])
            self.trees[b]=BVHTree.FromPolygons(pts,[[ix[i] for i in f] for f in fs])
        self.head={b.name:b.head_local.copy() for b in king.arm.data.bones};E=V(rig.J.EDGE);d=(rig.TIP-rig.GUARD).normalized()
        self.lines=[('steel',rig.GUARD+d*.16+E*k,rig.TIP-d*(.0 if not k else .75)+E*k*(1 if not k else .85)) for k in(0,.13,-.13)]+[('hilt',V(rig.J.POMMEL),rig.GUARD-d*.02)]
    def frame(self,W,P,skin=.012):
        out=[];h=self.head;q=W['Sword']
        for kind,a,b in self.lines:
            A=q@(a-h['Sword'])+P['Sword'];Z=q@(b-h['Sword'])+P['Sword']
            for k,t in self.trees.items():
                if kind=='hilt' and k[:4] in('Hand','Cuff','Fing','Thum'):continue
                r=W[k].conjugated();x=r@(A-P[k])+h[k];y=r@(Z-P[k])+h[k];w=y-x;L=w.length;w.normalize();s=0;hits=[]
                while s<L:
                    c=t.ray_cast(x+w*s,w,L-s)
                    if c[0] is None:break
                    s+=c[3]+1e-4;hits.append(s)
                if hits:
                    long=(hits[-1]-hits[0]) if len(hits)>1 else skin*2
                    if long>skin:out.append((kind,k,long))
        return out
def blade(king,clips):
    """Every frame of every clip: how much of the steel lies inside his own plates, and which."""
    S=Steel(king);n_=0;worst=0
    for n,c,sol,T in clips:
        bad={}
        for i,(W,P) in enumerate(sol):
            for kind,k,long in S.frame(W,P):
                z=bad.setdefault((kind,k),[0,0,0,i,i]);z[4]=i;z[0]+=1
                if long>z[1]:z[1]=long;z[2]=i
        for (kind,k),(m,w,at,a,b) in sorted(bad.items(),key=lambda x:-x[1][1]):n_+=1;worst=max(w,worst);print('CUT %-13s %-5s %-8s %.2f m inside at %.2f, %d frames %.2f..%.2f'%(n,kind,k,w,at/45,m,a/45,b/45),flush=True)
    print('CUTS',n_,'worst %.2f'%worst)
