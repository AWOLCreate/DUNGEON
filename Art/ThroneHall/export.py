# The hall for the game: every piece as numbers, where each one stands, and the light measured on it (light.py).
#   blender -b --factory-startup --python export.py -- <folder of light.py> <file.bytes>
# Unity's room: x right, y up, z towards the throne. Assets/Editor/ThroneHallImport.cs reads the file.
import sys,os,struct,math
import numpy as np
HERE=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,HERE);sys.dont_write_bytecode=True
from masonry import *
import hall,light,statues,dressing
BEAM=1.2                                            # how strongly the moon's beam lights a stone it meets squarely (ThroneHall.Beam)
RANGE=16.                                           # how far a brazier's lamp reaches in the game (ThroneHall.Reach)
def swap(v):return v[:,[0,2,1]]
def window(P,N,lamps):
    """Unshadowed light of the lamps, and the part of it the game's lamps still give (URP lets a lamp fade to nothing at its range)."""
    e=np.zeros(len(P));w=np.zeros(len(P))
    for l in lamps:
        d=l-P;q=np.maximum((d*d).sum(1),.05);c=np.maximum((d*N).sum(1),0)/q**1.5;e+=c;w+=c*np.clip(1-(q/RANGE**2)**2,0,1)**2
    return e,w
def spread(v,good,F,n,turns=12):
    """Fill what could not be measured from its neighbours."""
    v=np.where(good,v,0.);k=good.astype(float)
    for _ in range(turns):
        if good.all():break
        s=np.zeros(n);m=np.zeros(n)
        for a,b in((0,1),(1,2),(2,0),(1,0),(2,1),(0,2)):np.add.at(s,F[:,a],v[F[:,b]]*k[F[:,b]]);np.add.at(m,F[:,a],k[F[:,b]])
        new=(~good)&(m>0);v[new]=s[new]/m[new];k[new]=1;good=good|new
    v[~good]=1.;return v
def pairs(F,n):
    """Every edge of a piece, both ways round."""
    e=np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]);e=np.concatenate([e,e[:,::-1]]);k=np.unique(e[:,0].astype(np.int64)*n+e[:,1]);return k//n,k%n
def heal(V,buried,E,wide,turns=8):
    """Points that lie under another piece (the end of a stone behind a moulding) see no light at all, and would draw a black
    smear over the part of their stone that is seen: they take what the most open of their neighbours has."""
    a,b=E;V=V.copy();n=len(V);good=~buried;score=wide.copy()
    for _ in range(turns):
        k=good[b]&~good[a]
        if not k.any():break
        p,q=a[k],b[k];o=np.argsort(score[q],kind='stable');best=np.full(n,-1);best[p[o]]=q[o];new=best>=0;V[new]=V[best[new]];score[new]=score[best[new]]*.98;good=good|new
    return V
def cube(folder,size=128):
    """The hall all round as six pictures with ever softer copies: red the fires' light, green the windows' and the beam's."""
    import bpy
    def read(f):
        im=bpy.data.images.load(folder+'/'+f);w,h=im.size;q=np.empty(w*h*4,np.float32);im.pixels.foreach_get(q);bpy.data.images.remove(im);return q.reshape(h,w,4)[...,:3].mean(-1)
    fire,sky,beam=read('round_fire.exr'),read('round_sky.exr'),read('round_beam.exr');return np.stack([fire,sky,beam],-1)
def cookie(folder,size=512,soft=5.):
    import bpy
    im=bpy.data.images.load(folder+'/stencil.exr');w,h=im.size;q=np.empty(w*h*4,np.float32);im.pixels.foreach_get(q);bpy.data.images.remove(im);q=np.clip(q.reshape(h,w,4)[...,0],0,1).astype(float)
    f=np.fft.fftfreq(w);q=np.real(np.fft.ifft2(np.fft.fft2(q)*np.exp(-2*(PI*soft)**2*(f[:,None]**2+f[None]**2))));k=w//size;q=q.reshape(size,k,size,k).mean((1,3));e=(np.arange(size)+.5)/size;e=np.clip(np.minimum(e,1-e)*30,0,1);return q*e[:,None]*e[None]
def faces(size):
    """Directions through every texel of a Unity cube map: +X -X +Y -Y +Z -Z, rows from the top."""
    t=(np.arange(size)+.5)/size*2-1;u,v=np.meshgrid(t,-t);o=np.ones_like(u);d=[(o,v,-u),(-o,v,u),(u,o,-v),(u,-o,v),(u,v,o),(-u,v,-o)];return unit(np.stack([np.stack(x,-1) for x in d]))
def look(E,d):
    """An all-round picture (longitude from -x round by +y, latitude up) looked at along d (Unity's axes)."""
    h,w=E.shape[:2];lon=np.arctan2(d[...,0],d[...,2]);lat=np.arcsin(np.clip(d[...,1],-1,1));x=(lon/(2*PI)+.5)*w-.5;y=(lat/PI+.5)*h-.5
    x0=np.floor(x).astype(int);y0=np.clip(np.floor(y).astype(int),0,h-1);fx=(x-x0)[...,None];fy=np.clip(y-y0,0,1)[...,None];y1=np.minimum(y0+1,h-1);x1=(x0+1)%w;x0=x0%w
    return (E[y0,x0]*(1-fx)+E[y0,x1]*fx)*(1-fy)+(E[y1,x0]*(1-fx)+E[y1,x1]*fx)*fy
def soften(E,rough,size,n=512):
    """GGX, as Unity's own filtering does it: many rays about the mirrored one, the softer the rougher."""
    D=faces(size).reshape(-1,3)
    if rough<=.001:return look(E,D).reshape(6,size,size,-1)
    i=np.arange(n);u=(i+.5)/n;v=A([int('{:09b}'.format(k)[::-1],2)/512 for k in i]);a=rough*rough;ct=np.sqrt((1-v)/(1+(a*a-1)*v));st=np.sqrt(1-ct*ct);H=np.stack([st*np.cos(2*PI*u),st*np.sin(2*PI*u),ct],-1);L=2*H[:,2:]*H-A([0,0,1.]);nl=L[:,2];k=nl>0;L=L[k];nl=nl[k]
    up=np.where(np.abs(D[:,1:2])<.99,A([[0,1.,0]]),A([[1.,0,0]]));X=unit(np.cross(up,D));Y=np.cross(D,X);out=np.zeros((len(D),E.shape[2]))
    # A smaller picture for rough lobes, so that single bright points do not sparkle.
    S=E;m=max(0,int(round(math.log2(max(1,E.shape[1]*rough/18)))))
    for _ in range(m):
        if S.shape[0]>8:S=(S[::2,::2]+S[1::2,::2]+S[::2,1::2]+S[1::2,1::2])/4
    for l,w in zip(L,nl):out+=look(S,X*l[0]+Y*l[1]+D*l[2])*w
    return (out/nl.sum()).reshape(6,size,size,-1)
def text(s):b=s.encode();return struct.pack('<i',len(b))+b
def main():
    a=sys.argv[sys.argv.index('--')+1:];folder,out=a[0],a[1];Z=dict(np.load(folder+'/raw.npz'));made=hall.make();K=light.scales(Z);names=[str(x) for x in Z['names']];S=Z['spans'];P=Z['P'].astype(float);N=Z['N'].astype(float);lamps=Z['at'].astype(float)
    places=[p for p in hall.PLACES if p[0] in made];assert [p[0] for p in places]==names
    # Is the light still that of these stones?
    for (n,p,t,f),(i,j) in zip(places,S):
        assert j-i==made[n].n,('measured before the last change, run light.py again',n,j-i,made[n].n)
    parts={}
    for n,y in made.items():
        F=np.concatenate(y.F);q=np.concatenate(y.P);k=np.linalg.norm(np.cross(q[F[:,1]]-q[F[:,0]],q[F[:,2]]-q[F[:,0]]),axis=1)>1e-9;parts[n]=(q,np.concatenate(y.N),np.concatenate(y.U),np.concatenate(y.C).copy(),F[k],np.concatenate(y.M)[k])
    # What lies buried is seen nowhere, but its neighbours are.
    E={n:pairs(q[4],len(q[0])) for n,q in parts.items()};wide,near=(Z[k]*(PI if Z[k].max()<.4 else 1.) for k in('wide','near'));under=(near<.12)|(wide<.03);print('BURIED',int(under.sum()))
    for n,(i,j) in zip(names,S):
        q=heal(np.stack([wide[i:j],near[i:j]],1),under[i:j],E[n],wide[i:j]);k=under[i:j];wide[i:j]=np.where(k,q[:,0]*.92,wide[i:j]);near[i:j]=np.where(k,q[:,1]*.85,near[i:j])
    Z['wide'],Z['near']=wide,near
    # Openness belongs to the piece: the mean over all the places it stands in.
    for n in made:
        w=[Z['wide'][i:j] for m,(i,j) in zip(names,S) if m==n];q=[Z['near'][i:j] for m,(i,j) in zip(names,S) if m==n];C=parts[n][3];C[:,1]=np.clip(np.mean(w,0),0,1);C[:,3]=np.clip(np.mean(q,0),0,1)
    e,w=window(P,N,lamps);F=Z['fire']*K['fire'];R=np.ones(len(P));G=np.zeros(len(P))
    for n,(i,j) in zip(names,S):
        s=slice(i,j);good=e[s]>.004;R[s]=np.clip(spread(np.where(good,F[s]/np.maximum(e[s],1e-6),1.),good,parts[n][4],j-i),0,1);G[s]=Z['fired'][s]*K['fire']+F[s]*(1-w[s]/np.maximum(e[s],1e-6))
    B=Z['sky']+Z['beamed']*K['beam']*BEAM;D=Z['candle']*K['fire']
    for n,(i,j) in zip(names,S):q=heal(np.stack([R[i:j],G[i:j],B[i:j],D[i:j]],1),under[i:j],E[n],wide[i:j]);R[i:j],G[i:j],B[i:j],D[i:j]=q.T
    top=[1.]+[float(np.percentile(x,99.95))*1.05 for x in(G,B)]+[2.];code=np.stack([R]+[np.sqrt(np.clip(x/t,0,1)) for x,t in zip((G,B,D),top[1:])],-1);code=(code*255+.5).astype(np.uint8)
    print('LIGHT',len(P),'points; tops',[round(t,4) for t in top],'means',[round(float(x.mean()),4) for x in(R,G,B,D)])
    b=open(out,'wb');b.write(b'HALL3');b.write(struct.pack('<4f',*top));b.write(struct.pack('<i',len(made)))
    for n,(q,m,u,c,f,k) in parts.items():
        # Which stuff a point is of travels with its normal. A point belongs to one piece of work, so to one stuff.
        kind=np.zeros(len(q),int);kind[f.ravel()]=np.repeat(k,3)
        if n in light.GLASS:g=kind==MATS.index('Glass');c[g,0]=light.GLASS[n]
        nn=np.concatenate([unit(swap(m)),kind[:,None]/100.],1);f=f[np.argsort(k,kind='stable')][:,::-1]
        b.write(text(n));b.write(struct.pack('<ii',len(q),f.size));b.write(swap(q).astype('<f4').tobytes());b.write(np.round(nn*32767).astype('<i2').tobytes());b.write((np.clip(c,0,1)*255+.5).astype(np.uint8).tobytes());b.write(u.astype('<f4').tobytes());b.write(f.astype('<i4').tobytes());print('PART %-12s %7d points %7d faces  kinds %s'%(n,len(q),len(f),sorted(set(MATS[x] for x in kind.tolist()))))
    b.write(struct.pack('<i',len(places)))
    for (n,p,t,f),(i,j) in zip(places,S):b.write(text(n));b.write(struct.pack('<5fi',p[0],p[2],p[1],-math.degrees(t),-1. if f else 1.,int(i)))
    b.write(struct.pack('<i',len(code)));b.write(code.tobytes())
    # Fires, and small flames on candles (piece, foot in the room).
    fires=[(s*x,z,y) for x,y,z in hall.FIRES for s in(-1,1)];b.write(struct.pack('<i',len(fires)));[b.write(struct.pack('<3f',*x)) for x in fires]
    tips=[]
    for n,p,t,f in places:
        for i,q in enumerate(statues.TIPS.get(n,[]) if n in('Ward','Judge','Broken','Throne') else dressing.LIGHTS[:12] if n=='Chandelier' else []):
            if n=='Chandelier' and i%3:continue
            q=A(q,float)*(A([-1.,1,1]) if f else 1);c,s=math.cos(t),math.sin(t);tips.append((q[0]*c-q[1]*s+p[0],q[2]+p[2],q[0]*s+q[1]*c+p[1]))
    b.write(struct.pack('<i',len(tips)));[b.write(struct.pack('<3f',*x)) for x in tips]
    # Reflections.
    E=cube(folder);E=E*A([K['fire'],1.,K['beam']]);E=np.stack([E[...,0],E[...,1]+E[...,2]*BEAM],-1);size,mips=128,6;b.write(struct.pack('<ii',size,mips));tops=[float(np.percentile(E[...,i],99.9)) for i in(0,1)]
    for m in range(mips):
        r=m/(mips-1);C=soften(np.minimum(E,A(tops)*1.5),r*(1.7-.7*r)*1. if False else r,size>>m);b.write(C.astype('<f2').tobytes())
    # What the moon sees of the windows, a little out of focus: the edge of its light is as soft as the way is long.
    M=cookie(folder);b.write(struct.pack('<i',M.shape[0]));b.write((np.clip(M,0,1)*255+.5).astype(np.uint8).tobytes())
    b.close();print('ROUND tops',tops,'FILE %.1f MB'%(os.path.getsize(out)/1e6),'candles',len(tips))
if __name__=='__main__':main()
