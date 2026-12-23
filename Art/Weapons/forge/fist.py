"""The player's own closed right fist, in the hand bone's frame (+y to the knuckles, +x out of the back of the hand, -z to the thumb),
bent from the first-person arms: what is worn on the fist is fitted over it. Run once; writes arms/fist.npz."""
import os, numpy as np
import fbx, held
top=fbx.read(held.ROOT + '/Assets/Resources/FirstPerson/Arms.fbx'); top=top[0] if isinstance(top,tuple) else top; top=top if isinstance(top,list) else top.kids
O=next(k for k in top if k.name=='Objects'); C=[k.props for k in next(k for k in top if k.name=='Connections').kids]
geo=next(k for k in O.kids if k.name=='Geometry'); V=np.array(geo.get('Vertices').props[0],float).reshape(-1,3); I=np.array(geo.get('PolygonVertexIndex').props[0]); T=[];f=[]
for i in I:
    f.append(i if i>=0 else ~i)
    if i<0:
        for k in range(1,len(f)-1): T.append((f[0],f[k],f[k+1]))
        f=[]
T=np.array(T); nm={k.props[0]:k.props[1].split('\x00')[0] for k in O.kids if k.name=='Model'}; names=[];W=[];L={};TR={}
for k in O.kids:
    if k.name=='Deformer' and k.props[2]=='Cluster':
        b=next(nm[c[1]] for c in C if c[2]==k.props[0] and c[1] in nm); w=np.zeros(len(V))
        if k.get('Indexes'): w[np.array(k.get('Indexes').props[0])]=k.get('Weights').props[0]
        names.append(b); W.append(w); L[b]=np.array(k.get('TransformLink').props[0]).reshape(4,4).T; TR[b]=np.array(k.get('Transform').props[0]).reshape(4,4).T
W=np.array(W); W/=np.maximum(W.sum(0,keepdims=True),1e-9); hand=L['RightHand']; print(hand.round(3)); mw=hand@TR['RightHand']; print(mw.round(3))
Vw=np.c_[V,np.ones(len(V))]@mw.T; F=np.diag([-1,1,1,1.]); sc=np.linalg.norm(hand[:3,0]); toh=F@np.linalg.inv(hand); P={b:(toh@L[b])[:3,3] for b in names}; X=Vw@toh.T; print(sc,P['RightMiddleProximal'],P['RightIndexProximal'])
def about(c,axis,deg):
    a=np.array(axis,float); a/=np.linalg.norm(a); t=np.radians(deg); K=np.array([[0,-a[2],a[1]],[a[2],0,-a[0]],[-a[1],a[0],0]]); R=np.eye(3)+np.sin(t)*K+(1-np.cos(t))*K@K; m=np.eye(4); m[:3,:3]=R; m[:3,3]=c-R@c; return m
B={b:np.eye(4) for b in names}
for g in ('Index','Middle','Ring','Little'):
    acc=np.eye(4)
    for j,d in (('Proximal',72),('Intermediate',88),('Distal',62)): acc=acc@about(P['Right'+g+j],(1,0,0),d); B['Right'+g+j]=acc
acc=np.eye(4)
for j,ax,d in (('Proximal',(.5,1,.2),30),('Intermediate',(.6,1,0),35),('Distal',(.6,1,0),45)): acc=acc@about(P['RightThumb'+j],ax,d); B['RightThumb'+j]=acc
Y=sum(w[:,None]*(X@B[b].T) for b,w in zip(names,W))[:,:3]
right=sum(w for b,w in zip(names,W) if b.startswith('Right'))>.5; keep=(X[:,2]>-.10)&right; r=-np.ones(len(Y),int); r[keep]=np.arange(keep.sum()); T=T[keep[T].all(1)]; T=r[T]; Y=Y[keep][:,[1,2,0]]; np.savez_compressed(os.path.dirname(os.path.abspath(__file__)) + '/arms/fist.npz', v=Y.astype(np.float32), f=T.astype(np.int32))
