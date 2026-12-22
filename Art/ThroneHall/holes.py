# Looks for holes: a hundred thousand glances from where a man can stand (and a few from higher up). A glance that leaves the
# hall, or lands on the back of a stone, has gone through something it should not have.
#   blender -b --factory-startup --python holes.py -- [glances=200000] [open]      open: with the great doors open
import sys,os,math,collections
import numpy as np
HERE=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,HERE);sys.dont_write_bytecode=True
from masonry import *
import light,hall
from mathutils.bvhtree import BVHTree
from mathutils import Vector
def main():
    a=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [];n=int(a[0]) if a else 200000
    made,big,at=light.gather('open' in a);P=np.concatenate(big.P);F=np.concatenate(big.F);M=np.concatenate(big.M);k=np.linalg.norm(np.cross(P[F[:,1]]-P[F[:,0]],P[F[:,2]]-P[F[:,0]]),axis=1)>1e-9;F=F[k];M=M[k];G=np.cross(P[F[:,1]]-P[F[:,0]],P[F[:,2]]-P[F[:,0]]);G/=np.linalg.norm(G,axis=1,keepdims=True)
    N=np.concatenate(big.N);flip=np.sum(G*N[F].mean(1),1)<0;tree=BVHTree.FromPolygons([tuple(x) for x in P.tolist()],[tuple(x) for x in F.tolist()],all_triangles=True);r=np.random.default_rng(5)
    starts=np.array([s for _,s,_ in at]);names=[x[0] for x in at];bad=collections.Counter();where={};lost=0;seen=0
    for i in range(n):
        while True:
            o=np.array([r.uniform(-18.6,18.6),r.uniform(-28.9,29.),0.]);h=2.*(abs(o[0])<9.8 and o[1]>20) or (max(0,(o[1]-14)//.5+1)/6 if abs(o[0])<6 and 14<o[1]<=20 else 0);o[2]=h+(r.uniform(.4,2.2) if i%5 else r.uniform(2.2,9))
            # Not inside a pier, the throne or a statue's foot.
            if abs(abs(o[0])-13)<1.75 and abs(o[1]/10-round(o[1]/10))*10<1.75:continue
            if 9.8<abs(o[0])<10.3 and o[1]>19.7 or min(math.hypot(abs(o[0])-x,o[1]-w) for x,w,_ in hall.FIRES)<.85 or abs(o[0])<6.3 and 13.7<o[1]<20.3 and o[2]<h+.5:continue
            if abs(o[0])<2.3 and o[1]>23 or abs(o[1])>27.3 and (abs(o[0])>5.8) or abs(o[0])<(9 if 'open' not in a else 0) and o[1]<-28 or 'open' in a and o[1]<-28 and abs(o[0])>2.2:continue
            break
        d=r.normal(size=3);d/=np.linalg.norm(d);hit,nn,f,L=tree.ray_cast(Vector(o),Vector(d));seen+=1
        if hit is None:lost+=1;w=np.where(d>0,A([19.7,29.7,24.])-o,A([-19.7,-29.7,0.])-o)/np.where(np.abs(d)<1e-9,1e-9,d);key=('sky','',tuple(np.round((o+d*w.min())*2)/2));bad[key]+=1;where.setdefault(key,(o,d));continue
        g=G[f]*(-1 if flip[f] else 1)
        if d@g>.02:
            p=int(np.searchsorted(starts,F[f][0],side='right')-1);key=(names[p],MATS[M[f]] if M[f]<100 else 'Glass',tuple(np.round(A(hit)*2)/2));bad[key]+=1;where.setdefault(key,(o,d))
    print('GLANCES %d: %d left the hall, %d met the back of something'%(seen,lost,sum(bad.values())-lost))
    by=collections.Counter()
    for k,c in bad.items():by[(k[0],k[1] if k[0]!='sky' else '')]+=c
    for k,c in by.most_common(30):print('HOLE %-14s %-8s %d'%(*k,c))
    for k,c in [x for x in bad.most_common() if x[0][0]=='sky'][:40]:print('  out at',[float(v) for v in k[2]],c,'seen from',np.round(where[k][0],1).tolist())
    for k,c in bad.most_common(40):o,d=where[k];print('  at',k,c,'seen from',np.round(o,2).tolist(),'towards',np.round(d,2).tolist())
main()
