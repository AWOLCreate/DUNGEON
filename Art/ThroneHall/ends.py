# The two ends of the hall: behind the throne three tall lights over a panelled wall; at the door a deep portal, a band of
# blind arches and a wheel window; and the end walls of the aisles.
import numpy as np,math
from masonry import *
from bays import *
from floor import crown
Z=29.655
def blind(y,F,x,half,sill,spring,apex,depth=.16,mat='Stone',ledge=True):
    """A shallow lancet with a moulded edge."""
    G=Plane(F.at(A([x,0.])),F.x,F.y);frame(y,G,half,sill,spring,apex,[(-depth-.03,0),(-depth*.7,0)]+arc((-depth*.4,.05),.055,-130,90,4)+[(.015,.125),(.015,.195),(-.03,.20)],.95,n=6);plain(y,opening(half+.015,sill-.02,spring,apex+.02,6),G,-depth,mat,.45,rim=.06)
    if ledge:mould(y,G.at(A([(-half-.16,sill),(half+.16,sill)])),G.n,G.y,[(-.12,-.12),(0,-.12)]+arc((.03,-.06),.04,-90,40,3)+[(.09,-.02),(.09,.02),(-.12,.05)],length=2,step=.6,caps=(1,1))
    return coarse(half+.10,sill-.05,spring,apex+.10,0)+A([x,0.])
def make_north():
    y=Yard('North',71);F=Plane((0,Z,0),(1,0,0),(0,0,1));top=lunette(NAVE,HIGH);holes=[]
    W=[dict(half=1.55,sill=9.6,spring=17.4,apex=21.0,at=0.),dict(half=1.22,sill=9.6,spring=15.0,apex=18.0,at=-4.7),dict(half=1.22,sill=9.6,spring=15.0,apex=18.0,at=4.7)]
    for w in W:window(y,F,depth=.62,lights=2,**w);holes.append(coarse(w['half']+.32,w['sill']-.30,w['spring'],w['apex']+.34,.05)+A([w['at'],0.]))
    # The wall behind the dais: eight tall panels either side of the throne's back.
    for s in(-1,1):
        for i in range(4):holes.append(blind(y,F,s*(3.35+i*2.15),.72,3.5,6.3,7.35))
        holes.append(blind(y,F,s*10.35,.62,11.2,13.6,14.5))
    wall(y,F,-NAVE,NAVE,2.95,8.55,holes,rise=.62,long=1.25);wall(y,F,-NAVE,NAVE,8.65,23.4,holes,top,rise=.66,long=1.35);string(y,F,-NAVE,NAVE,8.60,1.2)
    # Beside the dais the wall goes down to the floor of the hall.
    for s in(-1,1):
        a,b=sorted((s*9.9,s*NAVE));wall(y,F,a,b,.98,2.02,[],rise=.52,long=1.1);mould(y,F.at(A([(a,0.),(b,0.)])),F.n,F.y,[(.30,0),(.30,.50)]+arc((.26,.50),.04,0,90,3)+[(.16,.56),(.13,.62),(.13,.86),(.05,.95),(-.07,1.02)],length=1.25,step=.6,wear=.9)
    mould(y,F.at(A([(-NAVE,2.),(NAVE,2.)])),F.n,F.y,[(.26,0),(.26,.45)]+arc((.22,.45),.04,0,90,3)+[(.13,.52),(.11,.80),(.05,.90),(-.07,1.0)],length=1.25,step=.7,wear=.9)
    return y
def make_aisleend():
    """The end of an aisle, right-hand side, at the throne's end (turned about for the other corners)."""
    y=Yard('AisleEnd',72);F=Plane((16.6,Z,0),(1,0,0),(0,0,1));low=lunette(AISLE+.05,LOW);w=dict(half=1.05,sill=8.75,spring=12.4,apex=14.5)
    window(y,F,**w);holes=[coarse(w['half']+.32,w['sill']-.30,w['spring'],w['apex']+.34,.05),blind(y,F,0,1.05,1.25,4.6,6.3,.24),blind(y,F,-2.25,.44,1.25,4.4,5.2),blind(y,F,2.25,.44,1.25,4.4,5.2)]
    wall(y,F,-3.1,3.06,.98,7.55,holes,rise=.6,long=1.1);wall(y,F,-3.1,3.06,7.80,SPRING+LOW,holes,low,rise=.58,long=1.1);string(y,F,-3.1,3.06,7.70,1.1)
    mould(y,F.at(A([(-3.1,0.),(3.06,0.)])),F.n,F.y,[(.30,0),(.30,.50)]+arc((.26,.50),.04,0,90,3)+[(.16,.56),(.13,.62),(.13,.86),(.05,.95),(-.07,1.02)],length=1.25,step=.6,wear=.9);return y
def make_doorway():
    """Behind the great leaves, where the passage comes in: a wall with a smaller arch in it, the threshold they run on, and the
    pocket they slide into. The hall sees it only with its doors open (light.py measures it so)."""
    y=Yard('Doorway',74);H=Plane((0,-29.88,0),(-1,0,0),(0,0,1));M=Plane((0,-30.10,0),(1,0,0),(0,0,1));half,spring,apex=2.42,3.55,5.70
    frame(y,H,half,0.,spring,apex,[(-.13,0),(-.10,0)]+arc((-.075,.055),.042,-150,70,5)+[(-.05,.125),(-.05,.17)]+arc((-.035,.235),.042,-120,70,5)+[(-.015,.31),(0,.33),(0,.41),(-.03,.415)],.85,n=12)
    frame(y,M,half,0.,spring,apex,[(-.09,0),(-.055,0),(-.015,.05),(0,.065),(0,.165),(-.03,.17)],.85,n=12)
    wall(y,H,-4.7,4.7,0,8.95,[coarse(half+.40,-1,spring,apex+.40,0)],rise=.62,long=1.2);wall(y,M,-3.3,3.3,-.05,6.4,[coarse(half+.155,-1,spring,apex+.155,0)],rise=.52,long=.95)
    for s in(-1,1):
        plain(y,rect(*sorted((s*4.7,s*8.4)),0,8.95),H,-.004,'Stone',.25);plain(y,rect(*sorted((s*29.0,s*29.9)),0,8.95),Plane((s*8.35,0,0),(0,-s,0),(0,0,1)),0,'Stone',.25)
    plain(y,rect(-8.4,8.4,29.0,29.9),Plane((0,0,8.87),(1,0,0),(0,-1,0)),0,'Stone',.25)
    # His crown again, for whoever leaves alive.
    for g in crown((0,7.12),.95):stone(y,g,H,mat='Bronze',bevel=.022,lift=.055,sink=.07,tilt=0,seg=.4,jag=.1,chip=0,wear=1)
    # The threshold: basalt, with two bronze rails worn bright.
    G=ground();e=np.linspace(-3.93,3.93,6)
    for a,b in zip(e[:-1],e[1:]):
        for c,d in((-29.99,-29.515),(-29.325,-29.00)):stone(y,rect(a+.005,b-.005,c,d),G,mat='Basalt',bevel=.012,lift=.013,sink=.05,tilt=0,seg=.4,chip=.05,dish=.004)
        for c,d in((-29.505,-29.445),(-29.395,-29.335)):stone(y,rect(a+.002,b-.002,c,d),G,mat='Bronze',bevel=.008,lift=.017,sink=.05,tilt=0,seg=.8,chip=.01,jag=.1,wear=1)
    plain(y,rect(-3.93,3.93,-29.45,-29.39),G,-.012,'Iron',.3);return y
DOOR=4.04;FRONT=1.10;BACK=.545                                 # half the opening; how far the portal stands out, and where its innermost order ends (before the leaves)
def ringwork(y,F,c,r,section,n=36,length=1.,mat='Stone',wear=.6):
    """A moulding round a wheel."""
    t=np.arange(n)*2*PI/n;d=np.stack([np.cos(t),np.sin(t)],1);mould(y,F.at(A(c)+d*r),F.n,F.way(d),section,length=length,close=True,mat=mat,wear=wear)
def make_south():
    y=Yard('South',73);F=Plane((0,-Z,0),(-1,0,0),(0,0,1));top=lunette(NAVE,HIGH);spring,apex=5.15,8.75
    # Portal: three orders, each with a shaft, stepping back to the leaves.
    S=[(BACK,0),(BACK+.06,0),(BACK+.10,.05)]+arc((BACK+.17,.17),.095,-150,80,6)+[(BACK+.27,.26),(BACK+.27,.34)]+arc((BACK+.36,.46),.105,-150,80,6)+[(FRONT-.10,.58),(FRONT-.06,.66)]+arc((FRONT-.05,.78),.10,-110,90,5)+[(FRONT-.05,.90),(FRONT,.94),(FRONT,1.06)]+arc((FRONT+.05,1.13),.07,-80,80,4)+[(FRONT+.016,1.215),(FRONT+.016,1.30),(FRONT-.03,1.305)]
    q=pointed(DOOR,apex-spring,12,spring);q=np.concatenate([np.stack([np.full(5,DOOR),np.linspace(1.22,spring,6)[:-1]],1),q,np.stack([np.full(5,-DOOR),np.linspace(spring,1.22,6)[1:]],1)]);t=unit(np.gradient(q,axis=0));o=np.stack([t[:,1],-t[:,0]],1);mould(y,F.at(q),F.n,F.way(o),S,length=.80,bevel=.014,wear=.8,ends=False)
    # The jambs stand on a stepped plinth; a band of leaves runs where the arch springs.
    for s in(-1,1):
        P=[(BACK,0),(BACK+.30,0),(BACK+.30,.32),(FRONT-.04,.32),(FRONT-.04,.62),(FRONT+.10,.62),(FRONT+.10,1.40)];X=A([(s*(DOOR+b),-Z+a) for a,b in P]);X=X if s<0 else X[::-1]
        skirt(y,X,[(.10,0),(.10,.70)]+arc((.05,.72),.05,0,80,3)+[(.03,.80),(.03,1.0)]+arc((.0,1.06),.06,-60,90,4)+[(-.06,1.18),(-.20,1.24)],close=False,blocks=1.4,wear=.9)
        skirt(y,X,[(-.02,-.24),(.02,-.22),(.05,-.12),(.13,-.02),(.13,.06),(.06,.12),(-.06,.14)],spring,close=False,blocks=1.4,wear=.8)
        # The block it is cut into: outer face, returned to the wall.
        E=A([(s*(DOOR+1.30),-Z+FRONT),(s*8.55,-Z+FRONT),(s*8.55,-Z)]);E=E if s<0 else E[::-1];skirt(y,E,[(.14,0),(.14,.85),(.08,.95),(.08,1.12),(0,1.20)],close=False,blocks=1.3,wear=.9)
        R=Plane((s*8.55,0,0),(0,s,0),(0,0,1));a,b=sorted((s*-Z,s*(-Z+FRONT)));wall(y,R,a,b,1.2,10.6,[],rise=.60,long=1.1)
    G=Plane((0,-Z+FRONT,0),(-1,0,0),(0,0,1));hole=coarse(DOOR+1.15,-1,spring,apex+1.15,0);holes=[hole]+[blind(y,G,s*7.05,.62,2.0,5.4,6.6) for s in(-1,1)];wall(y,G,-8.55,8.55,1.2,10.6,holes,rise=.60,long=1.2)
    # Its cornice, with a frieze of small arches under it.
    C=A([(8.55,-Z),(8.55,-Z+FRONT),(-8.55,-Z+FRONT),(-8.55,-Z)]);skirt(y,C,[(-.05,-.10),(.04,-.10),(.06,-.02),(.14,.06),(.20,.10),(.20,.26),(.12,.32),(.02,.40),(-.62,.52),(-1.2,.60)],10.6,close=False,blocks=1.4,wear=.9)
    # Over the opening the crown of Kista in bronze, on a shield of dark stone.
    K=Plane((0,-Z+FRONT,9.98-.55),(-1,0,0),(0,0,1))
    # Above: blind arches, then the wheel.
    hs=[blind(y,F,-10.6+i*2.12 if i<11 else 0,.70,12.0,13.6,14.6) for i in range(11)] if False else []
    c=(0.,17.3);R0=2.75;t=np.arange(16)*2*PI/16;hs+=[A(c)+(R0+.42)*np.stack([np.cos(t),np.sin(t)],1)];ringwork(y,F,c,R0,[(-.55,0),(-.42,0),(-.30,.10)]+arc((-.20,.20),.09,-140,100,5)+[(-.06,.34),(0,.38),(0,.46)]+arc((.05,.54),.06,-70,70,3)+[(.016,.615),(.016,.70),(-.03,.705)],30)
    plain(y,A(c)+(R0+.02)*np.stack([np.cos(np.arange(32)*PI/16),np.sin(np.arange(32)*PI/16)],1),F,-.52,'Glass',.5);B=Plane(F.at(A([0.,0.]),-.42),F.x,F.y)
    for r in(.62,1.62):
        tt=np.linspace(0,2*PI,25);bar(y,B,A(c)+r*np.stack([np.cos(tt),np.sin(tt)],1),.06,.12)
    for i in range(12):
        a=i*PI/6;d=A([math.cos(a),math.sin(a)]);bar(y,B,[A(c)+d*.62,A(c)+d*1.62],.05,.11);bar(y,B,[A(c)+d*1.62,A(c)+d*R0],.045,.10);e=a+PI/12;u=A([math.cos(e),math.sin(e)]);z=np.linspace(e-1.75,e+1.75,7);bar(y,B,A(c)+u*2.20+.42*np.stack([np.cos(z),np.sin(z)],1),.04,.09)
    for s in(-1,1):
        for x,h in((5.0,2.2),(7.5,1.2)):hs.append(blind(y,F,s*x,.80,12.6,14.2+h,15.4+h))
    wall(y,F,-NAVE,NAVE,.98,23.4,hs+[rect(-8.45,8.45,-1,10.9)],top,rise=.66,long=1.35);string(y,F,-NAVE,NAVE,11.9,1.2)
    for a,b in((-NAVE,-8.6),(8.6,NAVE)):mould(y,F.at(A([(a,0.),(b,0.)])),F.n,F.y,[(.30,0),(.30,.50)]+arc((.26,.50),.04,0,90,3)+[(.16,.56),(.13,.62),(.13,.86),(.05,.95),(-.07,1.02)],length=1.25,step=.6,wear=.9)
    return y
