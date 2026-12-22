"""The three plain faces: two dark eyes, with brows, with a beard. They stand still; the drawn face (Face_Drawn) is the one that moves."""
from wear_outfits import *
def dots():
    q=[]
    for s in(1,-1):
        c0=head(np.array([s*.172/.4575,-1.,(2.869-2.939)/.521])*np.array([1,.905,1]),0.);n=out(c0);x=unit(np.cross((0,0,1.),n));z=np.cross(n,x)
        def dome_(at,rx,rz,h,m,k=5,N=24,sink=.030):
            P=[]
            for t in np.linspace(0,1,k+1)[1:]:r=math.sin(t*math.pi/2);P.append([at+x*rx*r*math.cos(a)+z*rz*r*math.sin(a)+n*(h*math.cos(t*math.pi/2)) for a in np.linspace(0,2*math.pi,N,endpoint=False)])
            P.append([p-n*sink for p in P[-1]]);v,f=grid(np.array(P),True);v=np.vstack([v,at+n*h]);f+=[((i+1)%N,i,len(v)-1) for i in range(N)];return part(v,T.facing(v,f,at-n*.2),m,'Head',smooth=60)
        q.append(dome_(c0+n*.004,.074,.092,.030,'Ink'));q.append(dome_(c0+n*.030+x*(.020)+z*.034,.021,.025,.011,'EyeWhite',3,12,.012))
    return q
def brows():
    """The drawn face's own brows, standing still."""
    V_,t=brow_mesh();q=[]
    for s in(1,-1):
        k=t[(V_[t][:,:,0].mean(1)*s)>0];u=np.unique(k);at={i:j for j,i in enumerate(u)};v=V_[u].astype(float);f=[tuple(at[i] for i in r) for r in k]
        # points the file holds more than once are joined, and both brows turned the same way out
        r=np.round(v/1e-4).astype(int);_,first,inv=np.unique(r,axis=0,return_index=True,return_inverse=True);inv=inv.ravel();v=v[first];f=[tuple(int(inv[i]) for i in x) for x in f];f=[x for x in f if len(set(x))==3];q.append(part(v,T._signed(v,f),'Hair','Head',smooth=50))
    return q
FACES=dict(Face_Eyes=lambda:dots(),Face_Brows=lambda:dots()+brows(),Face_Beard=lambda:dots()+full())
