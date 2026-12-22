# The clustered piers: twelve shafts about a core on an eight-sided plinth, bound in bronze at half their height, under a
# capital of two tiers of leaves. They stand inside the solid the game already has there (3.45 m square).
import numpy as np,math
from masonry import *
SPRING=10.2;SHAFTS=[(.94,k*90,.43) for k in range(4)]+[(1.02,45+k*90,.27) for k in range(4)]+[(1.03,k*45+22.5,.10) for k in range(8)]
def octagon(a,turn=0.):t=np.radians(22.5+45*np.arange(8)+turn);r=a/math.cos(PI/8);return np.stack([r*np.cos(t),r*np.sin(t)],1)
BASE=[(.25,0),(.25,.05)]+arc((.205,.115),.085,-40,140,5)+[(.13,.195)]+arc((.17,.262),.062,225,135,3)+[(.12,.33)]+arc((.075,.378),.045,-55,100,4)+[(.03,.43),(.03,.46),(0,.475),(-.08,.478)]
def capital(y,arcs,z0,h,top,mat='Stone'):
    """Bell and leaves: from the plan of the shafts to eight sides."""
    n=6;t=np.linspace(0,1,n);f=.05*t+.95*t**2.6;tone=.55;h0,_=y.home();run=0
    for p,m in arcs:
        th=np.arctan2(p[:,1],p[:,0]);q=(th+PI/8)%(PI/4)-PI/8;r=top/np.cos(q);e=np.stack([r*np.cos(th),r*np.sin(th)],1);V=np.zeros((n,len(p),3))
        for i in range(n):V[i,:,:2]=p+(e-p)*f[i]*.92;V[i,:,2]=z0+h*t[i]
        grid(y,V,mat,tone,.12)
    for tier,(at,hh,ww,k,ph) in enumerate(((.02,.56,.21,16,0),(.30,.62,.24,16,11.25))):
        for i in range(k):
            a=math.radians(i*360/k+ph);d=v3(math.cos(a),math.sin(a),0);R=[]
            for p,m in arcs:
                th=np.arctan2(p[:,1],p[:,0]);j=np.abs((th-a+PI)%(2*PI)-PI);b=int(np.argmin(j));R.append((j[b],np.hypot(*p[b])))
            r=min(R)[1];g=.05*at+.95*at**2.6;s=at+hh/h*.6;gs=.05*s+.95*s**2.6;q=(a+PI/8)%(PI/4)-PI/8;E=top/math.cos(q);r0=r+(E-r)*g*.92+.015;r1=r+(E-r)*gs*.92
            leaf(y,d*r0+v3(0,0,z0+at*h),d,(d*(r1-r0)+v3(0,0,hh*.6)),hh*h/.95,ww*.62,curl=.45,mat=mat,tone=tone+y.r.uniform(-.05,.05))
def make(broken=False):
    y=Yard('Pier',21);arcs=cluster(.90,SHAFTS,.075);o=v3(0,0,0);SQ=1.68
    # Plinth: two steps, the lower with its corners cut.
    c=.52;foot=A([(-SQ+c,-SQ),(SQ-c,-SQ),(SQ,-SQ+c),(SQ,SQ-c),(SQ-c,SQ),(-SQ+c,SQ),(-SQ,SQ-c),(-SQ,-SQ+c)])
    skirt(y,foot,[(0,0),(0,.345)]+arc((-.03,.345),.03,0,90,3)+[(-.60,.378)],blocks=1.3,bevel=.018,wear=.9)
    skirt(y,octagon(1.50),[(.02,.36),(.02,.62),(-.015,.66)]+[(-.05,.70),(-.05,.74)]+arc((-.09,.775),.04,-40,90,4)+[(-.22,.815),(-.60,.82)],blocks=1.3,bevel=.014,wear=.8)
    ringed(y,o,cluster(.90,SHAFTS,.065),BASE,.815,wear=.8)
    zs=[1.29]+[1.29+(4.86-1.29)*i/5 for i in range(1,6)];drums(y,o,arcs,zs)
    # Bronze at half height: two rolls and a plain band with studs.
    ringed(y,o,arcs,[(-.06,-.001),(.0,0),(.035,.0)]+arc((.045,.045),.045,-90,90,4)+[(.030,.09),(.030,.27)]+arc((.045,.315),.045,-90,90,4)+[(.0,.36),(-.06,.361)],4.86,'Bronze',wear=1,tone=.5)
    zs=[5.22]+[5.22+(8.98-5.22)*i/5 for i in range(1,6)];drums(y,o,arcs,zs)
    ringed(y,o,arcs,[(-.06,-.001),(0,0),(.03,.01)]+arc((.04,.06),.05,-80,80,6)+[(.03,.11),(0,.12),(-.06,.121)],8.98,wear=.8)
    capital(y,arcs,9.08,.80,1.50)
    skirt(y,octagon(1.50),[(-.30,9.86),(.02,9.86),(.02,9.90)]+[(.09,9.93),(.13,9.99)]+[(.13,10.01)]+[(.22,10.01),(.22,10.12)]+arc((.19,10.12),.03,0,80,3)+[(-.5,10.15)],blocks=1.4,bevel=.012,wear=.8)
    return y
def make_pierend():
    """Half a pier, where the arcade meets the end of the hall. The other half would stand outside."""
    y=make();y.name='PierEnd';return y.keep(lambda P:P[:,1]>.22)
