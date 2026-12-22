# One leaf of the great door (4 x 8.8 m, .5 thick; the other is its mirror): bronze over oak, three panels wide and six high,
# half of the crown on each leaf, studs, a ring to pull. Both faces are dressed: one is met from the hall before.
import numpy as np,math
from masonry import *
from floor import crown
W,H,T=4.,8.8,.25
EDGE=W/2+.12                                                                     # the outer edge runs on behind the jamb: no light passes it
def make():
    y=Yard('Leaf',97);B='Bronze';y.sink=0
    for f in(-1,1):
        F=Plane((0,f*T,0),(-f,0,0),(0,0,1));m=lambda x:-f*x                       # from the leaf's own x to the plane's
        plain(y,rect(*sorted((m(-W/2),m(EDGE))),0,H),F,-.02,'Iron',.4)
        R=lambda a,b,c,d,l,**k:stone(y,rect(*sorted((m(a),m(b))),c,d),F,mat=B,lift=l,sink=.05,tilt=0,jag=.15,chip=.02,seg=1.2,wear=1,**k)
        xs=np.linspace(-W/2+.20,W/2-.20,4);zs=np.concatenate([[.62],np.linspace(.62,H-.22,7)[1:]])
        # Stiles and rails, then the sunk panels between them.
        for x in xs:R(x-.12,x+.12,.02,H-.02,.05,bevel=.018)
        R(xs[-1]+.125,EDGE,.02,H-.02,.045,bevel=.015)
        for z in zs:R(-W/2+.02,W/2-.02,z-.11,z+.11,.062,bevel=.018)
        R(-W/2+.02,W/2-.02,.03,.42,.07,bevel=.02)
        for i in range(3):
            for j in range(6):
                a,b,c,d=xs[i]+.13,xs[i+1]-.13,zs[j]+.12,zs[j+1]-.12;u=sorted((m(a),m(b)));q=rect(u[0],u[1],c,d);cen=q.mean(0)
                mould(y,F.at(np.concatenate([q,q[:1]])[::1]),F.n,np.repeat(F.way(A([(0,0.)]))+0,5,0) if False else F.way(unit(np.concatenate([q,q[:1]])-cen)),[(-.02,-.10),(.0,-.085),(.018,-.06),(.018,-.03),(.03,-.01),(.03,.02)],length=99,bevel=.001,mat=B,wear=1.,close=False)
                if not(i==0 and j in(3,4)):
                    # A boss of four petals on every panel.
                    for k in range(4):
                        e=k*PI/2;p=cen+A([math.cos(e)*.20,math.sin(e)*.24]);t=np.arange(8)*PI/4;stone(y,p+np.stack([.145*np.cos(t),.175*np.sin(t)],1),F,mat=B,bevel=.035,lift=.028,sink=.04,tilt=0,jag=.1,chip=0,wear=1)
                    turned(y,F.at(cen,.0),[(.10,0),(.09,.03),(.05,.05),(0,.055)],10,B,axis=F.n,right=F.x,wear=1)
        for x in xs:
            for z in zs:turned(y,F.at(A([m(x),z]),.06),[(.062,0),(.058,.02),(.035,.042),(0,.050)],8,B,axis=F.n,right=F.x,wear=1)
        # Half of the crown where the leaves meet, chest high to a giant.
        c=(m(-W/2),5.62)
        for g in crown(c,1.22):
            n=A((float(m(1)),0.));g=clip(g,(m(-W/2)+.012*m(1),0),n)
            if g is not None and area(g)>.004:stone(y,g,F,mat=B,bevel=.03,lift=.13,sink=.12,tilt=0,seg=.4,jag=.1,chip=0,wear=1)
        # The ring.
        o=F.at(A([m(-W/2+.55),2.35]),.10);turned(y,o-F.n*.04,[(.13,0),(.12,.03),(.05,.06),(0,.065)],10,B,axis=F.n,right=F.x,wear=1);t=np.linspace(0,2*PI,17);P=o+F.x*(.21*np.sin(t))[:,None]+F.y*(-.20-.21*np.cos(t)+.0)[:,None]+F.n*.05;d=unit(P-(o-F.y*.20+F.n*.05));mould(y,P,F.n,d,arc((0,0),.028,0,360,7),length=9,bevel=.001,mat=B,wear=1)
    for e,a,b in(((1,0,0),EDGE,T),((-1,0,0),W/2,T)):
        n=A(e,float);plain(y,rect(-T-.04,T+.04,0,H),Plane(n*a,np.cross((0,0,1.),n),(0,0,1)),0,B,.4,.5)
    plain(y,rect(-W/2,EDGE,-T,T),ground(H),0,B,.4);return y
