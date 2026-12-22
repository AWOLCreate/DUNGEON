# The braziers of the hall: a bowl of bronze held in leaves, under a ring of crown points, on three lion's feet and a stone
# foot. Its solid in the game is .94 m square and 1.38 m high; the flame is born at 1.40, among the coals.
import numpy as np,math
from masonry import *
from piers import octagon
B='Bronze'
def point(y,o,s,up,h,w,t=.020):
    """One point of a crown: a leaf-shaped blade with a ridge down both faces. s: across it, up: the way it stands."""
    s=unit(s);up=unit(up);d=np.cross(s,up);z=A([0,.10,.26,.44,.66,.86,1.]);a=A([.62,.90,1.,.86,.52,.20,.0])*w;b=A([1.,1.1,1.,.86,.62,.36,.05])*t
    for f in(1,-1):
        for e in(1,-1):
            V=np.stack([A(o)+up*(z*h)[:,None]+d*f*b[:,None],A(o)+up*(z*h)[:,None]+s*e*a[:,None]],1);n=unit(np.cross(V[2,1]-V[2,0],V[3,0]-V[2,0]));n=n if n@(d*f)>0 else -n;F=np.cross(V[0,1]-V[0,0],V[1,1]-V[0,0])@n;I=np.arange(14).reshape(7,2);T=np.concatenate([np.stack([I[:-1,0],I[:-1,1],I[1:,1]],1),np.stack([I[:-1,0],I[1:,1],I[1:,0]],1)]);T=T if F>0 else T[:,::-1]
            U=np.stack([np.tile([0.,w],7),np.repeat(z*h,2)],1)+y.home()[0];y.add(V.reshape(-1,3),n,U,np.stack([np.tile([.75,1.],7),np.full(14,.55)],1),T,B)
def ball(y,o,r,seg=10,mat=B,wear=1.,flat=1.):
    t=np.radians(np.linspace(-88,88,7 if r>.03 else 5));turned(y,A(o),[(r*math.cos(a),r*math.sin(a)*flat) for a in t],seg,mat,wear=wear,sharp=60)
def make():
    y=Yard('Brazier',95);r=y.r
    skirt(y,octagon(.45),[(0,0),(0,.15),(-.012,.165),(-.03,.20),(-.045,.235),(-.055,.24),(-.055,.265),(-.065,.275),(-.30,.28)],0,blocks=9,wear=1.)
    # The stem: a turned foot, a knop with beads, a neck that opens into the bowl.
    turned(y,(0,0,.275),[(.205,0),(.205,.018)]+arc((.185,.035),.022,-50,110,5)+[(.150,.070),(.098,.135),(.076,.215),(.072,.275)]+arc((.082,.300),.020,-90,90,5)+[(.085,.330)]+arc((.095,.385),.052,-75,75,7)+[(.082,.440)]+arc((.076,.458),.017,-90,90,5)+[(.064,.485),(.060,.560),(.074,.640),(.110,.715)],24,B,wear=1.,uv=1)
    for k in range(12):
        a=k*PI/6;ball(y,v3(.145*math.cos(a),.145*math.sin(a),.660),.017,7)
    # Three legs that sweep out to lion's feet, a leaf on the knee of each.
    for k in range(3):
        a=k*2*PI/3+PI/2;d=v3(math.cos(a),math.sin(a),0);t=np.linspace(0,1,11);R=.105+.055*np.sin(t*PI*.9)*(1-t)+.225*t**1.25;z=.725-.10*np.sin(t*PI)*(1-t)*.6-(.725-.335)*t**1.15+.045*np.sin(t*PI)**2;P=d*R[:,None]+v3(0,0,1)*z[:,None];tt=unit(np.gradient(P,axis=0));s=np.cross(d,v3(0,0,1.));up=np.cross(s,tt);up=np.where(up[:,2:]<0,-up,up)
        mould(y,P,s,up,[(-.030,-.026),(.030,-.026),(.040,-.006),(.034,.020),(.014,.030),(0,.046),(-.014,.030),(-.034,.020),(-.040,-.006),(-.030,-.026)],length=9,bevel=.003,mat=B,wear=1.,ends=False)
        ball(y,P[0]+d*.012+v3(0,0,.006),.040,12)
        f=d*.345+v3(0,0,.298);ball(y,f,.052,12,flat=.72);
        for e in(-1,0,1):q=d*(.052 if e==0 else .042)+s*e*.034;ball(y,f+q+v3(0,0,-.010),.022,7);point(y,f+q*1.35+v3(0,0,-.006),s,d-v3(0,0,.55),.030,.009,.007)
    # The bowl: flutes below, held in eight leaves; a smooth band with roundels between two rolls; a heavy rim.
    flute=lambda th:1+.052*np.abs(np.cos(th*12))**.55-.030
    turned(y,(0,0,.985),[(.112,0),(.150,.006),(.235,.040),(.335,.100),(.420,.180),(.470,.255)],96,B,wear=1.,shape=flute,sharp=60)
    for k in range(8):
        a=(k+.5)*PI/4;d=v3(math.cos(a),math.sin(a),0);t=np.linspace(0,1,9);c=t<.72;x=np.interp(np.minimum(t,.72)/.72,[0,.35,.7,1.],[.125,.262,.375,.445]);z=np.interp(np.minimum(t,.72)/.72,[0,.35,.7,1.],[.965,1.018,1.098,1.180]);q=np.clip((t-.72)/.28,0,1);x=x+.075*np.sin(q*PI*.62)+.012;z=z+.045*np.sin(q*PI);w=np.interp(t,[0,.25,.55,.72,.88,1.],[.040,.075,.090,.070,.036,.004]);s=v3(-d[1],d[0],0);u=A([-1,-.6,-.12,.12,.6,1.]);rib=A([-.10,.02,.12,.12,.02,-.10]);N=unit(np.stack([np.gradient(z),-np.gradient(x)],1));V=(d*x[:,None])[:,None]+v3(0,0,1)*z[:,None,None]+s*(u[None,:]*w[:,None])[...,None]+((d*N[:,:1]+v3(0,0,1)*N[:,1:])[:,None]*(rib[None]*.13*(.4+w[:,None]*7))[...,None]);grid(y,V,B,.55,np.broadcast_to(A([1,.4,.8,.8,.4,1.]),(9,6)));grid(y,V-(d*N[:,:1]+v3(0,0,1)*N[:,1:])[:,None]*.006,B,.4,.4,flip=True)
    turned(y,(0,0,1.240),[(.470,-.004)]+arc((.485,.014),.020,-90,90,6)+[(.488,.036),(.500,.040),(.506,.118),(.496,.122)]+arc((.500,.142),.021,-90,90,6)+[(.505,.166)],48,B,wear=1.)
    for k in range(24):
        a=(k+.5)*PI/12;d=v3(math.cos(a),math.sin(a),0)
        if k%2==0:turned(y,d*.501+v3(0,0,1.319),[(.034,0),(.034,.010),(.026,.014),(.022,.008),(.014,.008),(.010,.016),(0,.019)],10,B,axis=d,right=(0,0,1),wear=1.)
        else:ball(y,d*.505+v3(0,0,1.319),.013,6)
    turned(y,(0,0,1.40),[(.505,.0),(.545,.004),(.572,.016)]+arc((.566,.040),.024,-70,100,7)+[(.545,.070),(.525,.074),(.505,.060),(.500,.030),(.482,-.020),(.42,-.12),(.30,-.185)],48,B,wear=1.)
    # Twelve points for twelve kings.
    for k in range(12):
        a=k*PI/6;d=v3(math.cos(a),math.sin(a),0);s=v3(-d[1],d[0],0);h=.235 if k%2==0 else .135;w=.044 if k%2==0 else .034;point(y,d*.545+v3(0,0,1.452),s,v3(0,0,1.)+d*.20,h,w,.016);ball(y,d*.548+v3(0,0,1.474),.020,7)
        e=a+PI/12;ball(y,v3(.548*math.cos(e),.548*math.sin(e),1.478),.015,6)
    # Coals: a heap of broken lumps, highest in the middle.
    lump=A([(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1),(.62,.62,.62),(-.62,.62,.62),(.62,-.62,.62),(-.62,-.62,.62),(.62,.62,-.62),(-.62,.62,-.62),(.62,-.62,-.62),(-.62,-.62,-.62)],float)
    tri=[]
    for f in((0,2,4,6),(2,1,4,7),(1,3,4,9),(3,0,4,8),(2,0,5,10),(1,2,5,11),(3,1,5,13),(0,3,5,12)):
        # Only the upper half is ever seen; below, one face does.
        if f[2]==5:tri.append(f[:3])
        else:
            for i in range(3):tri.append((f[i],f[(i+1)%3],f[3]))
    for i in range(100):
        a=i*2.39996+r.uniform(-.3,.3);q=.455*math.sqrt((i+.5)/100);z=1.325+.115*(1-(q/.47)**2)+r.uniform(-.018,.018);c=v3(q*math.cos(a),q*math.sin(a),z);s=r.uniform(.030,.062)*(1.15-.3*q);D=lump*r.uniform(.62,1.25,(14,1))*s*A([1.,.8,.7]);R=np.linalg.qr(r.normal(size=(3,3)))[0];P=c+D@R.T;t0=r.uniform(.2,1)
        for f in tri:
            t=P[list(f)];n=np.cross(t[1]-t[0],t[2]-t[0]);l=np.linalg.norm(n)
            if l<1e-9:continue
            g=n@(t.mean(0)-c)>0;y.add(t,n if g else -n,t[:,:2]*4+i,(.4,float(np.clip((z-1.31)/.14,0,1))),[(0,1,2)] if g else [(0,2,1)],'Coal')
    turned(y,(0,0,1.30),[(.47,0),(.36,.05),(.18,.085),(0,.095)],24,'Coal',tone=.55);return y
