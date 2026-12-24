# Does the wing's skin stay on its arm? Skin points lying on arm, trunk or finger at rest, and how far each has left it, every frame of every clip.
import os, sys, pickle; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import numpy as np, whole
from scipy.spatial import cKDTree
b=pickle.load(open(os.path.join(os.environ.get('BESTIARY_WORK', '/tmp'), 'bat.pkl'), 'rb')); R,m=whole.body('bat',None,b)
names=[(p.name if hasattr(p,'name') else p) for p in b.pieces]; own=np.zeros(len(b.v),int); own[b.f.ravel()]=np.repeat(b.own,3)
sk=np.array([str(n).startswith('skin') for n in names]); isk=sk[own]; fur=np.array([n=='fur' for n in map(str,names)])[own]
A=np.flatnonzero(isk); Bd=np.flatnonzero(fur); d,i=cKDTree(b.v[Bd]).query(b.v[A]); k=d<.007; A,Bn,d=A[k],Bd[i[k]],d[k]
w=np.asarray(b.w.todense() if hasattr(b.w,'todense') else b.w,float); ix=[list(b.names).index(n) for n in R.names]; w=w[:,ix]; rest=np.stack([R.B[n][0] for n in R.names])
def pose(v,w,Rm,T): return np.einsum('ni,nix->nx',w,np.einsum('nix,ixy->niy',v[:,None]-rest[None],np.swapaxes(Rm,1,2))+T[None])
for sg,q in ((1,'L'),(-1,'R')):
    s=b.v[A][:,0]*sg>.01; a,c=A[s],Bn[s]; worst=[]
    for n,(L,Rs,Ts,_) in R.clips.items():
        g=max((float(np.percentile(np.linalg.norm(pose(b.v[a],w[a],r,t)-pose(b.v[c],w[c],r,t),axis=1),99)) for r,t in zip(Rs[::2],Ts[::2]))); worst.append((round(g*100,1),n))
    worst.sort(reverse=True); print(q,s.sum(),'points on the arm; 99 of 100 stay within (cm):',worst[:6],flush=True)
