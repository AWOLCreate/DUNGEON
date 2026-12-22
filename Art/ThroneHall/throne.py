# The throne of Kista. Its measures come from the king who sits in it (his feet at the origin, facing -y): the seat's top at
# 1.39, the arms' at 2.15 between x .84 and 1.57, the back behind y 1.42. Basalt and bronze, blue velvet; behind his head the
# swords of the twelve who sat here before him stand in a fan.
import numpy as np,math
from masonry import *
from bays import frame,opening,bar
from floor import crown
import statues
from brazier import point,ball
def cushion(y,x0,x1,y0,y1,z,h,mat='Velvet',n=9,puff=.035,axis='z'):
    """A pad: round at its edges, fuller in the middle."""
    u=np.linspace(-1,1,n);X,Y=np.meshgrid(u,u);k=lambda t:np.sign(t)*np.abs(t)**.72;r=np.maximum(np.abs(X),np.abs(Y));H=h*np.sqrt(np.maximum(1-r**5,0))+puff*(1-X**2)*(1-Y**2);V=np.stack([(x0+x1)/2+k(X)*(x1-x0)/2,(y0+y1)/2+k(Y)*(y1-y0)/2,z+H],-1);e=np.where(r>.85,.45,.05);grid(y,V,mat,.5,e)
def slab(y,x0,x1,y0,y1,section,z,mat='Basalt',blocks=2.4,**k):skirt(y,[(x0,y0),(x1,y0),(x1,y1),(x0,y1)],section,z,blocks=blocks,mat=mat,**k)
def lid(y,x0,x1,y0,y1,z,mat='Basalt'):plain(y,rect(x0,x1,y0,y1),ground(z),0,mat,.45,.1)
def sword(y,o,d,l,w,side=(1,0,0)):
    """An old king's sword standing point upward along d, set in the back of the throne."""
    o=A(o,float);d=unit(A(d,float));f=v3(0,-1,0);s=unit(np.cross(f,d));t=A([0,.12,.72,.90,1.]);b=A([1,.96,.80,.52,.02])*w;V=np.stack([o+d*(l*a)+s*x+f*q for a,c in zip(t,b) for x,q in((-c,0),(-c*.34,.030*c/w+.004),(0,.016*c/w+.004),(c*.34,.030*c/w+.004),(c,0))]).reshape(5,5,3)
    grid(y,V,'Iron',y.tone(),A([1,.2,.1,.2,1.])[None]*np.ones((5,1)),flip=True);grid(y,V*A([1,1,1.])+A([0,.035,0]),'Iron',.4,.3)
    g=lambda a,r,m:turned(y,o+d*a,r,8,m,axis=d,right=s,wear=1)
    g(-.10,[(0,-.05),(.035,-.05),(.030,.0),(.034,.05),(.030,.10),(0,.10)],'Bronze')
    q=np.linspace(-1,1,9);P=o+s[None]*(q*w*2.7)[:,None]+d[None]*(-.02+.07*np.abs(q)**2.2)[:,None];mould(y,P,f,d,[(0,-.028),(.034,-.016),(.042,0),(.034,.016),(0,.028)],length=9,bevel=.002,mat='Bronze',wear=1)
def make():
    y=Yard('Throne',91);y.sink=0;B='Basalt'
    # Two footpaces; the king's boots stand before them.
    slab(y,-2.15,2.15,.28,3.35,[(.02,0),(.02,.12),(-.01,.15),(-.30,.155)],0,'Slab',1.4,wear=1.)
    # Seat block with a moulded front, and the bronze rail his cloak lies over.
    slab(y,-.86,.86,-.05,2.2,[(.03,.0),(.03,.16),(0,.20),(0,.98),(.03,1.02),(.05,1.06),(.05,1.20),(.02,1.24),(-.2,1.25)],.0,B,2.,wear=.9);lid(y,-.86,.86,-.05,2.2,1.25)
    for x in(-.42,.42):
        G=Plane((x,-.05,0),(1,0,0),(0,0,1));frame(y,G,.27,.30,.64,.90,[(-.07,0),(-.02,.0),(.012,.03),(.012,.055),(0,.07)],1.5,n=4,mat='Bronze',wear=1.);plain(y,opening(.278,.292,.64,.91,4),G,-.045,B,.3)
    cushion(y,-.80,.80,-.02,1.50,1.25,.115,puff=.035)
    for s in(-1,1):
        X=lambda a,b:tuple(sorted((s*a,s*b)))
        # Arms: a solid cheek, its front a post with a roll of leaves, a velvet pad on top.
        slab(y,*X(.86,1.55),-.30,2.50,[(.04,0),(.04,.22),(.0,.27),(0,1.70),(.02,1.74),(.05,1.80),(.05,1.98),(.01,2.03),(-.2,2.04)],.0,B,1.6,wear=.9);lid(y,*X(.86,1.55),-.30,2.50,2.04)
        cushion(y,*X(.90,1.51),-.18,1.42,2.035,.085,puff=.02,n=7)
        G=Plane((s*1.205,-.30,0),(1,0,0),(0,0,1));frame(y,G,.21,.42,1.22,1.55,[(-.08,0),(-.02,.0),(.015,.03),(.015,.06),(0,.075)],1.5,n=4,mat='Bronze',wear=1.);plain(y,opening(.218,.412,1.22,1.56,4),G,-.05,B,.3)
        G=Plane((s*1.55,0,0),(0,s,0),(0,0,1))
        for i in range(3):
            c=s*(.22+i*.88);H=Plane(G.at(A([c,0.])),G.x,G.y);frame(y,H,.30,.42,1.18,1.56,[(-.09,0),(-.02,.0),(.015,.035),(.015,.07),(0,.09)],1.5,n=4,wear=1.,mat=B);plain(y,opening(.308,.412,1.18,1.57,4),H,-.06,B,.3)
        # The great posts of the back: four-sided, in stages, to a spire.
        x=s*1.52;w=.235;zs=[(.05,0),(.05,.30),(.0,.36),(.0,3.30),(.05,3.36),(.05,3.52),(-.03,3.58),(-.03,5.70),(.03,5.76),(.03,5.95),(-.06,6.02),(-.06,6.75),(-.01,6.80),(-.01,6.92),(-.09,6.97)]
        slab(y,x-w,x+w,1.78,1.78+2*w,zs,0,B,9,step=None,wear=1.)
        turned(y,(x,1.78+w,6.95),[(.19,0),(.17,.05),(.10,.45),(.045,1.05),(.045,1.08),(.085,1.12),(.10,1.18),(.075,1.25),(.03,1.29),(.012,1.42),(0,1.55)],4,B,right=(1,1,0),wear=1)
        for z in(7.15,7.42,7.70):
            for k in range(4):
                a=PI/4*0+k*PI/2;d=v3(math.cos(a),math.sin(a),0);r=.17*(1-(z-6.95)/1.25);leaf(y,v3(x,1.78+w,z)+d*(r*.75),d,(0,0,1),.17,.045,mat='Bronze',n=6,curl=.4)
        for z0,z1 in((.62,3.1),(3.75,5.5),(6.12,6.65)):
            for (n,r) in(((0,-1,0),(1,0,0)),((s,0,0),(0,s,0))):
                G=Plane(v3(x,1.78+w,0)+A(n)*(w-(.03 if z0>3.5 else 0)-(.03 if z0>6 else 0)),r,(0,0,1));h=.105;frame(y,G,h,z0,z1-.22,z1,[(-.055,0),(0,.0),(.012,.018),(.012,.034),(0,.045)],2,n=4,mat='Bronze' if z0>3.5 else B,wear=1.);plain(y,opening(h+.006,z0-.006,z1-.22,z1+.008,4),G,-.03,B,.25)
    # The back: a tall panel under a pointed head, velvet between bronze.
    P=Plane((0,1.78,0),(1,0,0),(0,0,1));plain(y,rect(-1.30,1.30,1.2,3.3),P,.0,B,.4)
    H=1.18;SP,AP=5.05,6.55;hole=opening(H,1.35,SP,AP,9);y0=1.46
    frame(y,Plane((0,1.78,0),(1,0,0),(0,0,1)),H,1.30,SP,AP,[(.20,0),(.24,.0)]+arc((.25,.05),.05,-90,90,5)+[(.18,.12),(.16,.18)]+arc((.12,.23),.05,-60,100,4)+[(.05,.30),(.0,.33)],9,n=10,mat='Bronze',wear=1.)
    n=11;m=17;u=np.linspace(-1,1,n);t=np.linspace(0,1,m);z=1.34+(AP-.02-1.34)*t;top=pointed(H,AP-SP,40,SP);half=np.where(z<=SP,H,np.interp(z,top[:40,1],top[:40,0]));X=u[None]*half[:,None]*.995;puff=.20+.075*(1-np.abs(u[None])**4)*np.minimum(1,np.minimum((z-1.3)/.3,(AP-z)/.5))[:,None]
    # Buttoned: a lattice of tufts drawn into it.
    q=np.minimum(((X/.46+z[:,None]/.52)%1-.5)**2,1)+np.minimum(((X/.46-z[:,None]/.52)%1-.5)**2,1);V=np.stack([X,1.78-puff,np.broadcast_to(z[:,None],X.shape)],-1);grid(y,V,'Velvet',.5,np.where(np.abs(u)[None]>.95,.5,.05)*np.ones((m,1)),np.stack([X,np.broadcast_to(z[:,None],X.shape)],-1)+7)
    # The solid behind it, its shoulders sloping up to the point.
    E=A([(-1.30,1.25),(1.30,1.25),(1.30,5.30),(1.22,5.75),(.90,6.40),(.34,7.02),(0,7.30),(-.34,7.02),(-.90,6.40),(-1.22,5.75),(-1.30,5.30)]);
    for i in range(1,len(E)-1):pass
    c=E.mean(0);N=len(E)
    for face,yy,nn in((0,1.80,-1),(1,2.20,1)):
        W=np.concatenate([[[c[0],yy,c[1]]],np.stack([E[:,0],np.full(N,yy),E[:,1]],1)]);I=np.arange(N);F=np.stack([np.zeros(N,int),I+1,(I+1)%N+1],1);F=F if nn<0 else F[:,::-1];y.add(W,(0,nn,0),np.concatenate([[c],E]),(.05,.45),F,B)
    q=E[1:];q=np.concatenate([q,E[:1]]);t2=unit(np.gradient(q,axis=0));o=np.stack([t2[:,1],-t2[:,0]],1);mould(y,np.stack([q[:,0],np.full(N,2.0),q[:,1]],1),(0,-1,0),np.stack([o[:,0],np.zeros(N),o[:,1]],1),[(-.22,-.02),(-.22,.03),(-.10,.07),(.10,.07),(.24,.04),(.26,-.02),(.22,-.05)],length=1.3,bevel=.008,mat=B,wear=1.)
    # Leaves climb the shoulders.
    s0=np.linspace(.18,.92,6)
    for s in(-1,1):
        for k in s0:
            a=A([1.26-(1.26)*k,5.55+1.72*k]);a[0]=np.interp(a[1],[5.30,5.75,6.40,7.02,7.30],[1.30,1.22,.90,.34,0]);d=unit(v3(s*.75,0,.66));leaf(y,(s*(a[0]+.03),1.99,a[1]+.05),d,unit(v3(-s*.5,0,.86)),.24,.075,mat='Bronze',n=7,curl=.5)
    # Twelve swords in a fan behind the head of the throne.
    for i in range(12):
        a=math.radians(-75+i*150/11);d=v3(math.sin(a),0,math.cos(a));l=1.75 if i%2 else 1.35;l*=1.12-.22*abs(math.sin(a));r=1.22+.28*math.cos(a);o=v3(0,2.32,5.72)+d*r;sword(y,o,d,l,.072)
    # The crown that no head has worn since, at the point of the back.
    c=v3(0,1.98,7.20);turned(y,c,[(.30,0),(.30,.05),(.20,.10),(.16,.17),(.22,.24),(.36,.27),(.40,.29)]+arc((.40,.315),.025,-80,80,5)+[(.385,.345),(.395,.36),(.395,.47),(.385,.485)]+arc((.40,.515),.025,-80,80,5)+[(.375,.545),(.36,.53),(.36,.33),(0,.31)],36,'Bronze',wear=1.)
    for k in range(12):
        a=k*PI/6+PI/12;d=v3(math.cos(a),math.sin(a),0);s=v3(-d[1],d[0],0);h=(.44,.27)[k%2];point(y,c+d*.378+v3(0,0,.52),s,v3(0,0,1.)+d*.16,h,(.075,.055)[k%2],.022);ball(y,c+d*(.378+.16*h)+v3(0,0,.53+h),.030 if k%2==0 else .022,8);ball(y,c+d*.40+v3(0,0,.415),.024 if k%2 else .032,8)
    # Candles for him too, on the floor to either side, where neither his boots nor his cloak come.
    statues.TIPS['Throne']=statues.candles(y,(-1.98,-.72,0),7,(.17,.12),low=.07,high=.34)+statues.candles(y,(1.98,-.72,0),6,(.17,.12),low=.07,high=.34)
    return y
