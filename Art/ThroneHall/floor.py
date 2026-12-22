# The floor of the throne hall: a processional way of dark basalt between pale borders and a brass line, the royal seal
# where it crosses the middle of the hall, broad flagstones to either side, bands of cut stone from pier to pier, and
# smaller flags in the aisles. Every top lies within six millimetres of the level the feet are given.
import numpy as np,math
from masonry import *
WAY=3.15;LINE=.07;BORDER=.62;EDGE=WAY+LINE+BORDER          # half the way, the brass, the pale border
STEPS=14.25;SEAL=(0.,-1.5);R=4.35
def cracked(y,u,F,**k):
    """A slab that has broken across: two or three pieces, a little out of level with one another."""
    r=y.r;Q=A(u,float);c=Q.mean(0)+r.uniform(-.12,.12,2);t=r.uniform(0,PI);n=v3(math.cos(t),math.sin(t),0)[:2];parts=[clip(Q,c+n*.006,n),clip(Q,c-n*.006,-n)]
    if r.random()<.55:
        i=int(r.integers(2));p=parts[i]
        if p is not None:
            m=p.mean(0);w=A((-n[1],n[0]));parts[i:i+1]=[clip(p,m+w*.006,w),clip(p,m-w*.006,-w)]
    tone=k.pop('tone',None);tone=y.tone() if tone is None else tone;lift=k.pop('lift',0.)
    for p in parts:
        if p is not None and area(p)>.01:stone(y,p,F,tone=tone,lift=lift+r.uniform(-.006,.002),chip=.16,jag=.7,**k)
def field(y,F,x0,x1,y0,y1,row,long,along='x',joint=.022,bevel=.016,mat='Slab',crack=.05,**k):
    """Flagstones in rows of uneven depth, broken joints; cut round what is already laid."""
    r=y.r;a0,a1,b0,b1=(x0,x1,y0,y1) if along=='x' else (y0,y1,x0,x1);n=max(1,int(round((b1-b0)/row)));w=r.uniform(.82,1.2,n);cut=b0+np.concatenate([[0],np.cumsum(w/w.sum())])*(b1-b0)
    for i in range(n):
        p=a0;ends=[a0]
        while True:
            p+=long*r.uniform(.72,1.35)*(.55 if len(ends)==1 and i%2 else 1)
            if a1-p<long*.45:break
            ends.append(p)
        ends.append(a1)
        for s,t in zip(ends[:-1],ends[1:]):
            u=rect(s+joint/2,t-joint/2,cut[i]+joint/2,cut[i+1]-joint/2)
            if along!='x':u=u[:,::-1][::-1]
            left=kept(u)
            tone=y.tone();up=r.uniform(-.005,.004)
            for v in left:
                if area(v)<.02:continue
                if len(left)==1 and r.random()<crack:cracked(y,v,F,bevel=bevel,mat=mat,tone=tone,lift=up,seg=.38,**k)
                else:stone(y,v,F,bevel=bevel,mat=mat,tone=tone,lift=up,tilt=.0022,seg=.38,chip=.07,dish=r.uniform(.001,.005),**k)
def kept(u):
    """What lies wholly under the seal is not laid."""
    return [] if np.linalg.norm(A(u)-A(SEAL),axis=1).max()<R-.05 else [u]
def disc(c,rad,n,phase=0.):t=np.arange(n)*2*PI/n+phase;return A(c)+rad*np.stack([np.cos(t),np.sin(t)],1)
def sector(c,r0,r1,a0,a1,joint,n=4):
    """One stone of a ring: its long sides follow the circle."""
    d0,d1=joint/2/max(r0,.05),joint/2/r1;o=np.linspace(a0+d1,a1-d1,n);i=np.linspace(a1-d0,a0+d0,n);c=A(c)
    return np.concatenate([c+r1*np.stack([np.cos(o),np.sin(o)],1),c+r0*np.stack([np.cos(i),np.sin(i)],1)])
def band(y,F,c,r0,r1,count,mat,phase=0.,joint=.014,**k):
    for i in range(count):
        a=phase+i*2*PI/count;stone(y,sector(c,r0+joint/2,r1-joint/2,a,a+2*PI/count,joint,max(3,int((r1*2*PI/count)/.30)+2)),F,mat=mat,seg=.6,lift=y.r.uniform(-.003,.003),**k)
def crown(c,s):
    """The crown of Kista in cut stone, flat: a band and five points. Pieces are convex."""
    c=A(c,float);q=[]
    q.append(rect(-1.0,1.0,-.62,-.36))
    for i,(h,w) in enumerate(((.62,.17),(.74,.17),(1.02,.21),(.74,.17),(.62,.17))):
        x=-.83+i*.415;q.append(A([(x-w,-.32),(x+w,-.32),(x+w*.55,h*.30),(x,h),(x-w*.55,h*.30)],float))
        q.append(A([(x+.085*math.cos(t),h+.13+.085*math.sin(t)) for t in np.arange(6)*PI/3],float))
    return [c+p*s for p in q]
def seal(y,F):
    F=ground(.009);c=SEAL;band(y,F,c,R-.34,R,28,'Stone',bevel=.012,tilt=.001);band(y,F,c,R-.42,R-.355,20,'Bronze',bevel=.006,tilt=0,wear=1)
    band(y,F,c,R-1.30,R-.435,20,'Basalt',phase=.16,bevel=.013,tilt=.001,mid=True);band(y,F,c,R-1.42,R-1.315,16,'Bronze',phase=.1,bevel=.006,tilt=0,wear=1)
    # Twelve rays for twelve sovereigns, pale between dark; the crown in brass at the heart.
    r0,r1=1.62,R-1.44
    for i in range(24):
        a=i*2*PI/24;stone(y,sector(c,r0+.008,r1-.006,a,a+2*PI/24,.012,3),F,mat='Stone' if i%2 else 'Basalt',bevel=.010,tilt=.001,seg=.5,mid=True,lift=y.r.uniform(-.003,.003))
    band(y,F,c,r0-.10,r0-.006,12,'Bronze',bevel=.006,tilt=0,wear=1)
    stone(y,disc(c,r0-.112,28),F,mat='Basalt',bevel=.006,tilt=0,seg=.5,tone=.42,chip=0,mid=True)
    for g in crown((c[0],c[1]-.10),1.02):stone(y,g,F,mat='Bronze',bevel=.007,tilt=0,seg=.4,lift=.006,sink=.01,wear=1,chip=0)
def way(y,F):
    """The processional way, broken by the seal."""
    for y0,y1 in((-29.9,SEAL[1]-R+.25),(SEAL[1]+R-.25,STEPS)):
        # Three slabs abreast, the middle one broad.
        L=y1-y0;n=int(round(L/1.55));e=y0+L*np.arange(n+1)/n;e[1:-1]+=y.r.uniform(-.10,.10,n-1)
        for x0,x1 in((-WAY,-1.25),(-1.25,1.25),(1.25,WAY)):
            s=y.r.uniform(-.2,.2)
            for a,b in zip(e[:-1],e[1:]):
                u=rect(x0+.009,x1-.009,a+.009,b-.009);k=dict(bevel=.014,mat='Basalt',tilt=.0018)
                if y.r.random()<.10:cracked(y,u,F,seg=.4,**k)
                else:stone(y,u,F,seg=.4,dish=y.r.uniform(.002,.007),chip=.05,**k)
    for s in(-1,1):
        for y0,y1 in((-29.9,SEAL[1]-R*.72),(SEAL[1]+R*.72,STEPS)):
            L=y1-y0;n=int(round(L/1.9))
            for i in range(n):
                a,b=y0+L*i/n,y0+L*(i+1)/n
                for u in kept(rect(*sorted((s*(WAY+.006),s*(WAY+LINE-.004))),a+.004,b-.004)):
                    if area(u)>.004:stone(y,u,F,mat='Bronze',bevel=.006,tilt=0,seg=.9,wear=1,chip=.02)
            n=int(round(L/.98))
            for i in range(n):
                a,b=y0+L*i/n,y0+L*(i+1)/n
                for u in kept(rect(*sorted((s*(WAY+LINE+.004),s*(EDGE-.008))),a+.008,b-.008)):
                    if area(u)>.02:stone(y,u,F,mat='Stone',bevel=.014,seg=.4,tilt=.0016,chip=.06,lift=y.r.uniform(-.003,.003))
        # The corners between the way and the ring.
        for e in(-1,1):
            q=rect(*sorted((s*.01,s*(EDGE-.008))),*sorted((SEAL[1]+e*(R-.25),SEAL[1]+e*(R*.43))));stone(y,q,F,mat='Stone',bevel=.012,seg=.5,tilt=.001,chip=.05)
def make():
    y=Yard('Floor',7);F=ground();y.sink=0.;r=y.r;hole=None;way(y,F);seal(y,F)
    PIERS=[-20,-10,0,10,20]
    for s in(-1,1):
        X=lambda a,b:tuple(sorted((s*a,s*b)))
        # Bands of pale stone with dark squares, pier to pier across the hall.
        for k in PIERS[:4]:
            for u0,u1 in((EDGE+.01,11.35),):
                n=8;e=np.linspace(u0,u1,n+1)
                for i in range(n):
                    a,b=X(e[i]+.008,e[i+1]-.008);left=kept(rect(a,b,k-.33,k+.33))
                    for u in left:
                        if area(u)>.02:stone(y,u,F,mat='Stone' if i%2 else 'Basalt',bevel=.013,seg=.4,tilt=.0016,chip=.07)
        # Broad flags of the nave between the bands.
        for a,b in zip([-29.9]+PIERS[:4],PIERS[:4]+[20.2]):
            field(y,F,*X(EDGE+.01,11.35),a+(.345 if a>-29 else 0),b-(.345 if b<20.1 else 0),1.06,1.34,crack=.07)
        # The pier line: long kerbs, and a field of small squares between the piers.
        for k0,k1 in zip([-29.9]+PIERS,PIERS+[29.9]):
            a=k0+(1.70 if k0>-29 else 1.35);b=k1-(1.70 if k1<29 else 1.35)
            for u0,u1 in((11.37,11.72),(14.28,14.63)):
                n=max(1,int(round((b-a)/1.2)))
                for i in range(n):stone(y,rect(*X(u0,u1),a+(b-a)*i/n+.008,a+(b-a)*(i+1)/n-.008),F,mat='Stone',bevel=.014,seg=.4,tilt=.0016)
            w=.84;n=max(1,int(round((b-a)/w)))
            for i in range(n):
                for j in range(3):
                    u0=11.74+j*.846;t=(i+j)%2;stone(y,rect(*X(u0+.007,u0+.839),a+(b-a)*i/n+.007,a+(b-a)*(i+1)/n-.007),F,mat='Basalt' if t else 'Slab',bevel=.012,seg=.42,tilt=.0022,chip=.09,lift=r.uniform(-.005,.003))
            for c in(k0,k1):
                if abs(c)<29:continue
            # Round the foot of a pier the joints close.
        for k in PIERS:
            for u0,u1 in((11.37,14.63),):
                plain(y,rect(*X(u0,u1),k-1.70,k+1.70),F,-.02,'Slab',.3)
        for e in(-1,1):plain(y,rect(*X(11.37,14.63),*sorted((e*28.5,e*29.9))),F,-.02,'Slab',.3)
        field(y,F,*X(14.65,19.75),-29.9,29.9,.86,1.02,along='y',crack=.09,joint=.026,bevel=.018)
    # The bed under the joints.
    plain(y,rect(-20,20,-30,30),F,-.019,'Slab',.12);return y
