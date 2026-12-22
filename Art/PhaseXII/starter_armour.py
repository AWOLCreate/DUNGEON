# Progression spec Part VIII, sections 33, 34 and 40: the six starter armour sets as separate pieces (head, chest,
# arms, legs, feet), modelled on the player's own body and skinned to its own skeleton. Run:
#   blender -b -P starter_armour.py -- <DungeonMotion.fbx> <output folder>
# Writes StarterArmour.fbx (the body's armature and one mesh per piece, in the body mesh's own space so the game can
# give each piece the body's bones and bind poses), StarterArmour.json (pieces, triangles, materials) and review
# renders <Set>.png (front, back, side, three-quarter).
#
# How a piece is made (tools in ../PhaseX/Appearance/tailor.py): cloth and mail are the body's own surface, cut along clean
# lines and lifted off the skin, so they bend exactly as it does. Plates, straps and cuffs are lofted over the limb they sit
# on and ride one bone. Everything is measured from the body, so a change to the body is taken up by running this again.
#
# Pieces of different sets are worn together, so where two meet the same one is always on top: the chest over the sleeves
# at the shoulder and over the trousers at the waist, boots over the trousers, cuffs over the sleeves. Sleeves lie within .022 of
# the skin as far as .15 down the arm (full, below) and trousers end within .022 of it; whatever laps over them stands .035 or more off.
# What is worn over armour (cloaks, hoods, scarves, bags: cosmetics.py) counts on this: nothing more than .10 off the skin of the back
# inside |x| .36 above z 1.6, shoulder guards only outside |x| .38, and a neck opening no narrower than .24 at z 2.44.
import sys,os,json,math
import bpy                                                          # first: tailor needs the mathutils that come with it
import numpy as np
here=os.path.dirname(os.path.abspath(__file__)) if '__file__' in globals() else os.getcwd()
sys.path.insert(0,os.path.join(here,'../PhaseX/Appearance'))
import tailor as T
from tailor import part,both,solid,trim,trimmed,shell,strap,cord,stud,disc,buckle,block,curve,plate,sleeve,Tube,mixed,ease,bump,unit

COLOURS=dict(ArmourLinen=('b9ab8a',0,.7),ArmourWool=('5b5446',0,.7),ArmourLeather=('6b4529',0,.7),ArmourDarkLeather=('3b281b',0,.7),
    ArmourRobe=('4d5a6e',0,.7),ArmourRobeTrim=('8b7f62',0,.7),ArmourRope=('a08f6a',0,.7),ArmourPadded=('a89a78',0,.7),ArmourPaddedSeam=('7d715a',0,.7),
    ArmourChain=('6b6e73',.8,.5),ArmourPlate=('8d9095',.8,.35),ArmourPlateEdge=('5a5c61',.7,.45),ArmourIron=('4d4f54',.6,.5))
LIN,WOOL,LEA,DARK,ROBE,RTRIM,ROPE,PAD,SEAM,CHAIN,PLATE,EDGE,IRON=COLOURS

class Fit:
    """The body's limbs laid out, and the measures every set uses."""
    def __init__(s,B):
        J=B.J;s.B=B
        s.arm=Tube(B,[J['LeftUpperArm'],J['LeftLowerArm'],J['LeftHand'],J['LeftHand']+J['LeftHand>']*.25],['LeftUpperArm','LeftLowerArm','LeftHand'],(.9,0,.42),(0,-1,0))
        s.leg=Tube(B,[J['LeftUpperLeg'],J['LeftLowerLeg'],J['LeftFoot']],['LeftUpperLeg','LeftLowerLeg'],(1,0,0),(0,-1,0))
        s.trunk=Tube(B,[(0,0,1.30),(0,0,2.46)],['Hips','Spine','Chest','Neck','Shoulder'],(1,0,0),(0,-1,0),ns=60,na=60)
        s.elbow,s.wrist=s.arm.S[1],s.arm.S[2];s.knee,s.ankle=s.leg.S[1],s.leg.S[2]
        s.C=np.array([0,-.033,2.939]);s.R=np.array([.4575,.439,.521])
        s.ua,s.ud=J['LeftUpperArm'],J['LeftUpperArm>']
    # Heights on the trunk are given as z.
    def on(s,z,a,h=0.,r=0.):return s.trunk.at(z-1.30,a,h,r)
    def ring(s,z,h,n=48,a0=0,a1=360,r=0.):
        """Points round the trunk at height z (a number or z(angle)), h off the skin."""
        A=np.linspace(a0,a1,n,endpoint=a1-a0<359.9);f=lambda q,a:q(a) if callable(q) else q
        return np.array([s.on(f(z,a),a,f(h,a),r) for a in A]),np.array([s.outw(a) for a in A])
    def outw(s,a):a=math.radians(a);return np.array([math.cos(a),-math.sin(a),0.])
    def share(s,W,*b):return s.B.share(b,W)
    def side(s,W):return s.B.share(['Left'+x for x in ('Shoulder','UpperArm','LowerArm','Hand','UpperLeg','LowerLeg','Foot','Toes')],W)
    def arms(s,W):return s.B.share(['UpperArm','LowerArm','Hand'],W)
    def trunkw(s,P):return s.B.weights(P,['Hips','Spine','Chest','Neck','Shoulder'])
    def head(s,d,h=0.):
        """A point on the head's egg in direction d, h off it."""
        d=unit(d);k=1/np.linalg.norm(d/s.R);return s.C+d*(k+h)
    def over(s,z,a,h=0.):
        """A point h off the outline of the hips and legs at height z and angle a: the way cloth hangs from the waist, round both thighs
        as one, and never nearer the middle than it hangs higher up."""
        if not hasattr(s,'_out'):
            V,F,W=s.B.sub(1);P=V[s.B.share(['Hips','Spine','UpperLeg','LowerLeg'],W)>.5];s._z=np.arange(1.62,.70,-.04);s._a=np.arange(0,360,5.);A=np.radians(s._a);D=np.stack([np.cos(A),-np.sin(A)],0);R=np.array([(P[np.abs(P[:,2]-q)<.035][:,:2]@D).max(0) for q in s._z]);R=np.maximum.accumulate(R)
            for _ in range(3):R=R*.5+(np.roll(R,1,1)+np.roll(R,-1,1))*.15+(np.vstack([R[1:],R[-1:]])+np.vstack([R[:1],R[:-1]]))*.1
            s._out=R
        j=np.clip((s._z[0]-z)/.04,0,len(s._z)-1.001);j0=int(j);S=s._out[j0]*(1-j+j0)+s._out[j0+1]*(j-j0);d=np.abs((s._a-a+180)%360-180);k=d<80;r=((S[k]+h)/np.cos(np.radians(d[k]))).min();t=math.radians(a);return np.array([math.cos(t)*r,-math.sin(t)*r,z])

# ---------------------------------------------------------------- pieces several sets share
def vest(f,m,lift,low=1.30,high=2.40,neck=None,hole=.35,level=1,flare=0.,relax=4,throat=None):
    """The trunk from low (a height or low(points)) to the neck, open at the arms. neck(points): the height the front is cut to."""
    def field(P,W):
        z=P[:,2];lo=low(P) if callable(low) else low;v=np.minimum(z-lo,(high if neck is None else neck(P))-z);return np.minimum(v,(f.share(W,'Hips','Spine','Chest','Neck','Shoulder')-hole)*.5)
    return shell(f.B,field,lambda P:mixed(lift,lift if throat is None else throat,ease((P[:,2]-2.30)/.10))+flare*ease((1.5-P[:,2])/.2),level=level,m=m,relax=relax)
def sleeves(f,m,lift,s0=.12,s1=None,level=1,hem=None,relax=4,pit=None):
    """Both arms from under the chest piece to s1 along the arm. lift: a number or lift(distance down the arm); hem(q): how much longer the
    sleeve is at q (0 to 1) of the way round. s0: the least share of the arm's bones a place on the skin has to have to be covered; pit: the
    same on the inside of the arm, where a sleeve that stands off must not run on over the ribs."""
    s1=f.wrist-.02 if s1 is None else s1;left=lambda P:P*np.where(P[:,:1]<0,-1,1)*(1,0,0)+P*(0,1,1);d=lambda P:along(f.arm,left(P));c,_,x,y=f.arm.frame(.2);q=lambda P:np.arctan2((left(P)-c)@y,(left(P)-c)@x)/(2*math.pi)%1
    pit=s0 if pit is None else pit
    return shell(f.B,lambda P,W:np.minimum((f.arms(W)-s0-(pit-s0)*ease(-1.3*np.cos(2*math.pi*q(P))+.2))*.5,s1+(hem(q(P)) if hem else 0)-d(P)),lambda P:lift(d(P)) if callable(lift) else lift,level=level,m=m,relax=relax)
def along(tube,P):
    """How far along a limb each point lies."""
    C,S=tube.C,tube.S;best=np.full(len(P),1e9);out=np.zeros(len(P))
    for a,b,u in zip(C,C[1:],S):
        d=b-a;l=np.linalg.norm(d);t=(P-a)@d/l**2;tt=np.clip(t,-1 if u==0 else 0,2 if b is C[-1] else 1);q=np.linalg.norm(P-(a+tt[:,None]*d),axis=1);k=q<best;best[k]=q[k];out[k]=u+tt[k]*l
    return out
def trousers(f,m,lift,top=1.53,foot=.36,level=1,bag=0.):
    """Hips and legs. Close to the skin where a boot or a chest piece may lap over it, bagged a little above the boot. The sets end theirs at
    .27, inside the lowest shoe any of them has (.30), so that no skin shows between any two."""
    return shell(f.B,lambda P,W:np.minimum(np.minimum(top-P[:,2],P[:,2]-foot),(f.share(W,'Hips','Spine','UpperLeg','LowerLeg','Foot')-.5)*.5),lambda P:mixed(min(lift,.013),lift,ease((P[:,2]-.64)/.12))*mixed(1,min(1,.018/lift),ease((P[:,2]-1.36)/.08))+bag*bump(P[:,2],.80,.10),level=level,m=m)
def boots(f,m,lift,top,sole=DARK,level=0,toe=None,soles=.02):
    """A pair of boots to height top, with a sole that stands a little proud of them."""
    fl=lambda P,n:lift*(1-.8*np.clip(-n[:,2],0,1))+(toe(P) if toe else 0)
    up=shell(f.B,lambda P,W:np.minimum(top-P[:,2],(f.share(W,'LowerLeg','Foot','Toes')-.5)*.5),fl,level=level,m=m,soft=8)
    so=shell(f.B,lambda P,W:np.minimum(.085+.05*ease((P[:,1]+.02)/.16)-P[:,2],(f.share(W,'Foot','Toes')-.5)*.5),lambda P,n:(lift+soles)*(1-.75*np.clip(-n[:,2],0,1))+(toe(P) if toe else 0),level=level,m=sole,soft=8)
    for p in (up,so):p['v'][:,2]=np.maximum(p['v'][:,2],-.012)
    return [up,solid(so,.03,inside=False,tuck=.02)]
def full(u):
    """How far a sleeve has come to its full thickness, u down the arm. Every set's sleeves lie close (.020 off the skin) as far as .15, where the
    shoulder guard, cape or short sleeve of any chest piece may lie over them, and are full from .24 on."""
    return ease((u-.15)/.09)
def bared(f,p,least=.003):
    """The part cut where it goes into the body: the top of a sleeve would otherwise run on through the shoulder and the armpit."""
    return trimmed(p,f.B.near(p['v'])[2]-least)
def slanted(tube,u0,u1,rows,h,m,n,w,top=0.,foot=0.,at=90,low=None,round_=0.):
    """A closed tube round a limb whose upper end is cut back by top and lower end by foot on the side the joint folds to (at degrees round; low:
    the same for the lower end), so that a stiff plate clears the crook of the elbow, the hollow of the knee or the instep."""
    A=np.arange(n)*360./n;c=lambda a,x:max(0,math.cos(math.radians(a-x)))**1.5;low=at if low is None else low;U=[[mixed(u0+top*c(a,at),u1-foot*c(a,low),t) for a in A] for t in np.linspace(0,1,rows)];P=np.array([[tube.at(u,a,h(u,a),round_) for u,a in zip(r,A)] for r in U]);v,g=T.grid(P,True);return T.outwards(part(v,g,m,tube.w(v) if w is None else w),tube)
def cuffed(f,u0,u1,h0,h1,m,thick=.03,rim=None,n=28,us=None,bow=0.,w='LeftLowerLeg'):
    """A turned-down cuff round the left leg (mirrored after): h0 off the skin at u0, h1 at u1. w: a bone, or None to bend as the skin does."""
    us=np.linspace(u0,u1,5);p=sleeve(f.leg,us,lambda u,a:mixed(h0,h1,(u-u0)/(u1-u0))+bow*math.sin(math.pi*(u-u0)/(u1-u0)),m,n,w=w);return solid(p,thick,rim=rim)
def belt(f,z,h,wide,m,thick=.034,tilt=0.,w=None,n=44):
    """A band round the waist. The sets give it to the hips alone: then it stays a flat ring in every pose, as its buckle does, and the
    skin comes no nearer to it than with the skin's own weights, which kink it by up to 30 mm."""
    P,U=f.ring(lambda a:z+tilt*math.sin(math.radians(a)),h,n);W=f.trunkw(P);return strap(P,U,wide,thick,m,W if w is None else w,closed=True)
def round_limb(tube,u,h,wide,m,w,thick=.024,n=24,skew=0.,phase=0.):
    """A strap buckled round a limb. w: a bone, or None to bend as the skin does (near a joint)."""
    A=np.arange(n)*360./n;P=np.array([tube.at(u+skew*math.sin(math.radians(a+phase)),a,h) for a in A]);C=np.array([tube.frame(u)[0]]*n);return strap(P,unit(P-C),wide,thick,m,tube.w(P) if w is None else w,closed=True)
def pouch(f,z,a,h,size,m,flap,w='Hips',lean=0.):
    """lean: degrees its foot stands out from the belt, to lie on a skirt."""
    q=f.outw(a);x=np.cross((0,0,1.),q);t=math.radians(lean);o=q*math.cos(t)+np.array([0,0,math.sin(t)]);u=np.array([0,0,math.cos(t)])-q*math.sin(t);c=f.on(z,a,h)+o*size[1]*.42;R=np.stack([x,o,u],1);p=[block(size,min(size)*.3,c,R,m,w,3)]
    p.append(block((size[0]*1.08,size[1]*1.12,size[2]*.42),min(size)*.17,c+u*size[2]*.36+o*.004,R,flap,w,2));p.append(stud(c+o*(size[1]*.56+.004)+u*size[2]*.2,o,size[0]*.1,.016,IRON,w));return p
def flap(f,z0,z1,a0,a1,h0,h1,m,rim,thick=.028,rows=7,cols=9,point=0.,follow=.92,lift=0.,side='Left',edge=.045,round_=.4,trimh=.016,tilt=0.):
    """A plate or leather flap hung from the waist over one thigh: it rides the hips at the top and the thigh below. point:
    how far its middle hangs below its corners; lift: how far the outer corner is raised."""
    P=[]
    for j in range(rows):
        t=j/(rows-1);row=[]
        for i in range(cols):
            q=i/(cols-1);a=mixed(a0,a1,q);z=mixed(z0+tilt*(q-.5),z1+lift*q-point*(1-abs(2*q-1)),t);b=f.on(max(z,1.42),a,mixed(h0,h1,ease(t*1.2)),round_);b[2]=z;b[0]*=1+.0*t;row.append(b)
        P.append(row)
    v,g=T.grid(np.array(P));p=part(v,T.facing(v,g,np.array([0,0,v[:,2].mean()])),m,'Hips');t=np.clip((z0-.05-v[:,2])/(z0-z1-.05),0,1);k=ease(t*1.7)*follow;w=np.zeros((len(v),len(f.B.names)));w[:,f.B.names.index('Hips')]=1-k;w[:,f.B.names.index(side+'UpperLeg')]=k;p['w']=w;s=solid(p,thick);out=[s]
    if rim:out+=trim(p,edge,trimh,rim,thick+.004)
    return out
def cap_at(f,at,r,h,dome,m,rim,thick=.02,bones=('Left',),width=.03,high=.012):
    """A round pad on the skin about a point (an elbow, a knee): the body's own surface, so it bends with the joint and never stands off."""
    at=np.asarray(at,float);D=lambda P:np.linalg.norm(P-at,axis=1);p=shell(f.B,lambda P,W:np.minimum(r-D(P),(f.B.share(bones,W)-.5)*.5),lambda P:h+dome*(1-np.clip(D(P)/r,0,1)**2),level=1,m=m,soft=8,relax=3);return [solid(p,thick,inside=False,rim=rim)]+trim(p,width,high,rim,thick+.004)
def hangs(f,v,leg,belt=1.50,follow=1.):
    """The weights of cloth hung from the waist over one thigh. A raised thigh folds the hip along a slanting line, 1.56 high at the side and
    1.20 at the middle of the front (1.40 behind): the half-way bone carries the cloth there, the hips above it and the thigh below it,
    and whatever lies under the belt, whose lower edge is at the height given, stays with the hips. Behind, the cloth takes only part of
    the thigh's swing, or a folded calf would come through it. The line was found by trying about 80 of them over the game's own moves:
    the thigh then stands through the cloth a tenth as deep as with weights that go by height alone."""
    B=f.B;z=v[:,2];a=np.degrees(np.arctan2(-v[:,1],np.abs(v[:,0])+1e-9));s=ease(-a/45);c=np.where(a>0,1.20+.36*np.cos(np.radians(np.clip(a,0,90)))**1.4,mixed(1.56,1.40,s));t=np.clip((c-z)/np.where(a>0,.24,mixed(.24,.16,s)),-1,1);u=ease(np.abs(t));k=ease((z-belt+.03)/.06)
    w=np.zeros((len(v),len(B.names)));up=np.where(t<0,u,0);dn=np.where(t>0,u,0)*follow*mixed(1,.3,ease((10-a)/40));h=B.names.index(B.bone(leg[:-len('UpperLeg')]+'HipHelp'));w[:,B.names.index('Hips')]=up*(1-k)+k;w[:,h]+=(1-up-dn)*(1-k);w[:,B.names.index(leg)]+=dn*(1-k);return w
def thins(v,thick,low=1.20,high=1.32):
    """The thickness of cloth or plate that hangs over the hip: next to none where a raised thigh crushes the front of it, so that its two faces
    never pass through each other there."""
    return .003+(thick-.003)*ease((high-v[:,2])/(high-low))
def drape(f,z0,z1,m,h0,h1,rows=9,n=24,lap=7,thick=.02,rim=None,edge=.05,hem=None,trimh=.014,puff=None,belt=1.50):
    """A skirt in two halves from the waist, split front and back with the left lapping over the right. It lies h0 (at the waist) to h1
    (at the hem) off the outline of the hips and both thighs, so no leg stands out of it at rest; each half goes with its own thigh.
    belt: the height of the belt's lower edge."""
    out=[]
    for s in (1,-1):
        P=[]
        for r in range(rows+1):
            t=r/rows;row=[]
            for j in range(n+1):
                a=-90-lap+(180+2*lap)*j/n;z=mixed(z0,z1+(hem(j/n) if hem else 0),t);h=mixed(h0,h1,ease(t*1.3)**.5)-(0 if s>0 else (thick+trimh+.004 if rim else thick)*ease(t*4)*abs(math.sin(math.radians(a)))**3)+(puff(j/n,t) if puff else 0);q=f.over(z,a,h);q[0]*=s;row.append(q)
            P.append(row)
        v,g=T.grid(np.array(P));p=part(v,T.facing(v,g,np.array([0,0,v[:,2].mean()])),m,'Hips');p['w']=hangs(f,v,'LeftUpperLeg' if s>0 else 'RightUpperLeg',belt);out.append(solid(p,thins(v,thick),rim=rim))
        if rim:out+=trim(p,edge,trimh,rim,thick+.004)
    return out
def tasset(f,z0,z1,a0,a1,h0,h1,m,rim,thick=.028,rows=8,cols=11,point=0.,lift=0.,follow=.94,edge=.045,trimh=.016,bulge=0.,side='Left',belt=1.50):
    """A flap or plate hung from the waist over one thigh, h0 (top) to h1 (bottom) off the outline of the hips and legs. point: how far
    its middle hangs below its corners; lift: how far its outer corner is raised; bulge: how far its middle stands out."""
    P=[]
    for t in np.linspace(0,1,rows):
        row=[]
        for q in np.linspace(0,1,cols):
            z=mixed(z0,z1+lift*(1-q)-point*(1-abs(2*q-1)),t);row.append(f.over(z,mixed(a0,a1,q),mixed(h0,h1,ease(t*1.1))+bulge*math.sin(math.pi*q)*ease(t*2)))
        P.append(row)
    v,g=T.grid(np.array(P));p=part(v,T.facing(v,g,np.array([0,0,v[:,2].mean()])),m,'Hips');p['w']=hangs(f,v,side+'UpperLeg',belt,follow);out=[solid(p,thins(v,thick))]
    if rim:out+=trim(p,edge,trimh,rim,thick+.004)
    return out
def lame(f,s0,s1,reach,h,m,w='LeftShoulderHelp',rise=.03,drop=0.,rows=7,cols=19):
    """One plate of a shoulder guard over the left arm. The guard is a ball round the shoulder joint that runs on as a tube down the
    arm, so it stays the same distance off the shoulder however the arm turns. s0 to s1 is how far down the outside of it the plate
    goes (0 where the arm leaves the ball, below 0 over the top toward the neck; -.24 is as near the neck as a cloak allows), reach
    how many degrees round to the front and the back. Toward those ends its lower edge comes up by rise and its upper edge down by
    drop. h(s,q) is its height off the arm, q running from -1 in front to 1 behind."""
    c,u=f.ua,f.ud;o=unit(np.array([-u[2],0,u[0]]));up=unit(np.array([-u[0],0,-u[2]]));H=h if callable(h) else (lambda s_,q:h);P=[]
    for t in np.linspace(0,1,rows):
        row=[]
        for q in np.linspace(-1,1,cols):
            e=abs(q)**2.6;s_=mixed(s0+drop*e,s1-rise*e,t);k=H(s_,q);b=math.radians(reach*q);r=.12+.015*math.sin(b)**2+k;g=max(0,-s_)/.19;d=o*math.cos(g)+up*math.sin(g);row.append(c+u*max(0,s_)+(d*math.cos(b)+np.array([0,math.sin(b),0]))*r)
        P.append(row)
    v,g=T.grid(np.array(P));return part(v,T.facing(v,g,c+u*max(0,(s0+s1)/2)),m,w)
def between(f,p,a,b,k=.5):
    """The part carried by two bones at once, k (one number, or one a point) of the way to b: a plate that takes its share of a joint's turn."""
    w=np.zeros((len(p['v']),len(f.B.names)));w[:,f.B.names.index(f.B.bone(a))]+=1-k;w[:,f.B.names.index(f.B.bone(b))]+=k;q=dict(p);q['w']=w;return q
def falls(f,v,z0,z1,leg):
    """The weights a skirt has at these points (see skirt)."""
    B=f.B;t=np.clip((z0-v[:,2])/(z0-z1),0,1);k=ease(np.minimum(1,t*2.4));w=np.zeros((len(v),len(B.names)));w[:,B.names.index('Hips')]=1-k;w[:,B.names.index(leg)]=k;return w
def skirt(f,z0,z1,m,flare,h0=.05,front=0.,back=0.,rows=8,n=22,lap=6,thick=.02,rim=None,edge=.05,hem=None,trimh=.014,puff=None,sweep=0.):
    """A skirt in two halves from the waist, split front and back with the left lapping over the right as a wrapped robe does. Each
    half rides the hips at the waist and its own thigh below, so a leg stepping out or folding carries its half with it."""
    out=[];B=f.B
    for s in (1,-1):
        P=[]
        for r in range(rows+1):
            t=r/rows;row=[]
            for j in range(n+1):
                a=-90-lap+(180+2*lap)*j/n;a_=math.radians(a);z=mixed(z0,z1+(hem(j/n) if hem else 0),t);b=f.on(max(z,1.40),-a if s>0 else 180+a,h0,.35);q=max(0,z0-z);k=flare*q*(1+.35*max(0,math.cos(a_)))+(0 if s>0 else -.012*ease(t*4));d=unit(np.array([b[0],b[1]*1.25,0]));c=b+d*k;c[1]+=sweep*q*(c[1]>0);c[2]=z
                if puff:c+=d*puff(j/n,t)
                row.append(c)
            P.append(row)
        v,g=T.grid(np.array(P));p=part(v,T.facing(v,g,np.array([0,0,v[:,2].mean()])),m,'Hips');p['w']=falls(f,v,z0,z1,'LeftUpperLeg' if s>0 else 'RightUpperLeg');out.append(solid(p,thick,rim=rim))
        if rim:out+=trim(p,edge,trimh,rim,thick+.004)
    return out
def rings(tube,u0,u1,step,h,m,w,size=.022,rows=None,every=1,flat=.5,a0=0,a1=360,wide=None):
    """Mail drawn as an artist draws it: staggered rows of small hoops standing off a plain sheet."""
    out=[];u=u0;j=0
    while u<u1:
        c,t,x,y=tube.frame(u);girth=2*math.pi*np.mean([tube.skin(u,a) for a in range(0,360,45)])+.2;n=max(5,int(round(girth/step)));
        for i in range(n):
            a=(i+(j%2)*.5)*360/n
            if not a0<=a<=a1:continue
            hoop(out,lambda du,da:tube.at(u+du,a+da/girth*360,h),size,m,w)
        u+=step*.8;j+=1
    return out
def hoop(out,at,size,m,w,k=5):
    p=[at(size*(.55-1.0*math.sin(q)) *-1,size*math.cos(q)) for q in np.linspace(0,math.pi,k)];n=at(0,0);out.append((p,m,w))

# ================================================================ the sets
def vee(high,deep,half,x0=0.):
    """A neckline: high all round, cut down in front to a point."""
    return lambda P:high-np.where(P[:,1]<.0,np.maximum(0,1-np.abs(P[:,0]-x0)/half),0)*deep*ease(-P[:,1]/.14)
def toggles(f,zs,h,m,w='Chest',wide=.16,a=90):
    out=[]
    for z in zs:
        P=np.array([f.on(z,a+da,h+.012) for da in np.linspace(-wide*60,wide*60,7)]);U=np.array([f.outw(a+da) for da in np.linspace(-wide*60,wide*60,7)]);out.append(cord(P,.014,m,w,6,up=U));out.append(stud(P[3],U[3],.03,.03,DARK if m!=DARK else IRON,w,10))
    return out

def traveler(f):
    """Linen tunic with a laced neck, a kerchief, a belt with a pouch; full sleeves rolled above the elbow; wrapped wrists; wool
    trousers with a patched knee; soft boots with turned-down tops."""
    c=vest(f,LIN,.036,low=lambda P:1.30+.03*np.cos(P[:,0]*7),neck=vee(2.385,.20,.13),flare=.03,hole=.17)
    chest=[solid(c,.022,inside=False)]+trim(c,.05,.014,WOOL,pick=lambda q:q[:,2].max()<1.6)+trim(c,.04,.014,WOOL,pick=lambda q:q[:,2].max()>1.6 and abs(q[:,0].mean())<.1)
    # the lacing: three crosses and the loose ends
    for z in (2.215,2.265,2.315):
        w=.035+(z-2.18)*.33
        for s in (1,-1):
            a,b=f.on(z,90-s*w*120,.062),f.on(z+.045,90+s*(w+.014)*120,.062);chest.append(cord([a,(a+b)/2+(0,-.012,0),b],.009,DARK,'Chest',6,up=(0,-1,0)))
    for s in (1,-1):chest.append(cord(curve([f.on(2.21,90-s*3,.062),f.on(2.16,90-s*6,.075),f.on(2.08,90-s*7,.066),f.on(2.02,90-s*9,.062)],8),.009,DARK,'Chest',6,up=(0,-1,0)))
    # the kerchief: a soft roll round the neck, low in front, knotted at one side
    n=36;P=np.array([[.285*math.cos(a),-.01-.265*math.sin(a),2.375-.075*max(0,math.sin(a))**2+.02*math.cos(2*a)] for a in np.arange(n)*2*math.pi/n]);r=.055+.012*np.sin(np.arange(n)*2*math.pi/n*3)
    w=f.trunkw(P*(1,1,1)-(0,0,.05));chest.append(cord(P,r,WOOL,w,10,True))
    k=P[5]+(0,-.05,-.01);chest.append(block((.11,.09,.1),.04,k,None,WOOL,'Chest',3));chest+= [T.lock(curve([k,k+(.02,-.045,-.09),k+(.045,-.04,-.2)],8),.1,.03,WOOL,'Chest',up=(0,-1,.2),tip=.75,root=.5),T.lock(curve([k,k+(-.04,-.05,-.07),k+(-.055,-.05,-.15)],8),.085,.03,WOOL,'Chest',up=(0,-1,.2),tip=.75,root=.5)]
    chest.append(belt(f,1.56,.054,.10,LEA,w='Hips'));o=f.on(1.56,82,.075);chest+=buckle(o,f.outw(82),(0,0,1),.15,.135,IRON,'Hips',.014)
    P=curve([f.on(1.56,70,.086),f.over(1.53,63,.066),f.over(1.47,60,.056),f.over(1.40,59,.058)],9);chest.append(strap(P,[f.outw(62)]*9,.07,.022,LEA,hangs(f,P,'LeftUpperLeg',1.52)))
    chest+=pouch(f,1.45,-32,.106,(.19,.12,.19),LEA,DARK,lean=20)       # the wardrobe's second bag hangs in the same place, and goes inside this one
    # sleeves: full, gathered into a thick roll above the elbow
    e=f.elbow;puffed=solid(sleeves(f,LIN,lambda u:.018+.056*np.sin(math.pi*np.clip((u-.13)/(e-.19),0,1))**.8,s0=.10,s1=e-.075,pit=.80),.016);arms=[]
    arms+= [solid(sleeve(f.arm,np.linspace(e-.115,e-.03,5),lambda u,a:.032+.030*math.sin(math.pi*np.clip((u-e+.115)/.085,0,1)),WOOL,24),.034)]
    # wrapped wrists: three turns of leather, each lapping over the one above, and a cord round the last
    for u,h in ((e+.190,.013),(e+.242,.019),(e+.294,.025)):arms.append(round_limb(f.arm,u,h,.078,LEA,'LeftLowerArm',.018,skew=.012,phase=40*(u-e)/.052))
    arms.append(round_limb(f.arm,f.wrist-.045,.024,.04,DARK,'LeftLowerArm',.018))
    l=trousers(f,WOOL,.026,foot=.27,bag=.02);legs=[solid(l,.018,inside=False)]
    P=f.leg.sheet(np.linspace(f.knee-.11,f.knee+.10,5),np.linspace(58,122,5),.046);v,g=T.grid(P);p=part(v,T.facing(v,g,f.leg.frame(f.knee)[0]),LEA,f.leg.w(v));patch=[solid(p,.02)]
    for a_,b_ in ((f.knee-.095,65),(f.knee-.095,115),(f.knee+.085,65),(f.knee+.085,115),(f.knee-.005,62),(f.knee-.005,118)):
        z=f.leg.at(a_,b_,.052);d=f.leg.at(a_+.03,b_+(3 if b_<90 else -3),.052);patch.append(cord([z,d],.007,DARK,f.leg.w(np.array([z,z])),5))
    b=boots(f,LEA,.03,.60);feet=b+both([cuffed(f,f.leg.S[1]+.31,f.leg.S[1]+.43,.068,.050,DARK,.03,w=None),round_limb(f.leg,f.ankle-.11,.045,.05,DARK,None,.022)],f.B)
    feet+=both(buckle(f.leg.at(f.ankle-.11,25,.062),f.leg.at(f.ankle-.11,25,1)-f.leg.at(f.ankle-.11,25,0),(0,0,1),.075,.08,IRON,'LeftLowerLeg',.009),f.B)
    return dict(Chest=chest,Arms=[puffed]+both(arms,f.B),Legs=legs+patch,Feet=feet)

def apprentice(f):
    """A robe crossed left over right with a broad trim, a short shoulder cape, a knotted rope; wide bell sleeves; plain trousers;
    cloth shoes with turned-up toes."""
    c=vest(f,ROBE,.034,low=1.46,neck=vee(2.40,.27,.17))
    chest=[solid(c,.022,inside=False)]
    # the crossing trim: from behind the neck, down over the breast, under the rope and on to the hem
    def edge(s,to,h):
        z=np.linspace(0,1,15);A=[90+s*mixed(48,-to,ease(q*.9)) for q in z];Z=[mixed(2.40,1.50,q) for q in z];P=np.array([f.on(a_,b_,mixed(h,.022,ease((a_-1.83)/.08))) for a_,b_ in zip(Z,A)]);back=np.array([f.on(2.415,90+s*(48+k),.030) for k in (95,62,30)]);P=np.vstack([back,P]);return curve(P,30),[f.outw(x) for x in np.interp(np.linspace(0,1,30),np.linspace(0,1,18),[90+s*(48+k) for k in (95,62,30)]+A)]
    for s,to,h in ((1,34,.058),(-1,28,.044)):P,U=edge(s,to,h);chest.append(strap(P,U,.085,.03,RTRIM,f.trunkw(P)))
    # skirt: long, open in front
    chest+=drape(f,1.545,.93,ROBE,.036,.135,rim=RTRIM,lap=9,rows=11,n=26,thick=.02,edge=.06)
    # cape over the tops of the shoulders, dipping to a point before and behind
    n=48;R=[]
    for t in np.linspace(0,1,8):
        row=[]
        for a in np.arange(n)*2*math.pi/n:
            x,y=math.cos(a),-math.sin(a);wide=mixed(.27,.575,ease(t*.95)**.8);deep=mixed(.245,.340,ease(t));z=mixed(2.435,2.075,t**1.35)-(.03+.125*(1-abs(x))**2)*t**2;row.append((x*wide,y*deep-.005,z))
        R.append(row)
    v,g=T.grid(np.array(R),True);p=part(v,T.facing(v,g,np.array([0,0,1.9])),ROBE,'Chest')
    for _ in range(3):q,nn,d,w=f.B.near(p['v']);p['v']=p['v']+nn*np.maximum(.062-d,0)[:,None];p['w']=w;p=T.smoothed(p,2)
    # its hem flares at the outside of the arms, over the full sleeves of the other sets
    t=np.repeat(np.linspace(0,1,8),n);x=np.abs(np.cos(np.tile(np.arange(n)*2*math.pi/n,8)));q,nn,d,w=f.B.near(p['v']);p['v']=p['v']+nn*(.036*ease((t-.40)/.55)*ease((x-.55)/.35))[:,None]
    p['w']=f.B.weights(p['v']);chest+=[solid(p,.022,inside=True)]+trim(p,.05,.014,RTRIM,.026)
    chest.append(cord(np.array([[.275*math.cos(a),-.005-.25*math.sin(a),2.435-.02*math.sin(a)] for a in np.arange(32)*2*math.pi/32]),.034,RTRIM,'Chest',8,True))
    # the rope: twice round, a knot, two tasselled ends
    for z,k in ((1.565,0),(1.525,.004)):P,U=f.ring(lambda a:z+.012*math.sin(math.radians(a*2)),.075+k,44);chest.append(cord(P,.026,ROPE,'Hips',8,True))
    k=f.on(1.545,66,.105);chest.append(block((.10,.08,.10),.036,k,None,ROPE,'Hips',3))
    for a_,l in ((57,.36),(76,.27)):
        P=curve([k,f.over(1.485,mixed(66,a_,.6),.110),f.over(1.545-l*.55,a_,.142),f.over(1.545-l,a_,.158)],10);W=hangs(f,P,'LeftUpperLeg');chest.append(cord(P,.02,ROPE,W,7,up=(0,-1,0)));t_=T.turned([(.02,.02),(.036,-.005),(.042,-.05),(.05,-.115),(.03,-.12)],P[-1],(0,0,1),ROPE,'Hips',10);t_['w']=np.repeat(W[-1:],len(t_['v']),0);chest.append(t_)
    e,w_=f.elbow,f.wrist
    # wide sleeves: close on top of the wrist and hanging open below it. Below is the side of the elbow, 272 degrees round the arm: that is
    # where down is, within 25 degrees or so, in nine of ten poses the arms are ever in
    def h(u,a):t=np.clip((u-.02)/(w_-.07),0,1);return .018+.032*ease(t*1.8)+.016*ease((t-.5)/.5)+.125*ease((t-.38)/.62)*max(0,math.cos(math.radians(a-272)))**1.25
    s=sleeve(f.arm,np.linspace(.0,w_-.05,13),h,ROBE,30);W=s['w'];hand=f.B.ids(['LeftHand']+['Left'+x for x in FINGERS]);W[:,f.B.names.index('LeftLowerArm')]+=W[:,hand].sum(1);W[:,hand]=0;arms=[solid(s,.02,inside=True)]+trim(s,.06,.015,RTRIM,.024,pick=lambda q:q[:,2].mean()<1.9)
    u=sleeve(f.arm,np.linspace(e+.05,w_-.01,6),.016,WOOL,20);arms.append(solid(u,.014,inside=False))
    legs=[solid(trousers(f,WOOL,.022,foot=.27,bag=.018),.016,inside=False)]
    toe=lambda P:.05*ease((-.30-P[:,1])/.18)
    feet=boots(f,ROBE,.026,.30,sole=DARK,toe=toe)
    for p in feet:q=p['v'];t=ease((-.36-q[:,1])/.18);q[:,1]-=.10*t;q[:,2]+=.10*t**2
    feet+=trim(feet[0] if 0 else shell(f.B,lambda P,W:np.minimum(.30-P[:,2],(f.share(W,'LowerLeg','Foot','Toes')-.5)*.5),lambda P:.03,m=ROBE,soft=8),.05,.018,RTRIM,.03,pick=lambda q:q[:,2].mean()>.2)
    return dict(Chest=chest,Arms=both(arms,f.B),Legs=legs,Feet=feet)

def leather(f):
    """A riveted leather cap with ear flaps; a thick jerkin buckled down the front, with a stand-up collar, lapped shoulder caps and
    four flaps from the belt; strapped bracers; leggings with knee pads; tall cuffed boots."""
    B=f.B
    # cap: the head's own egg, cut above the eyes, round the ears and across the nape
    cap,brow=skull(f,.040,LEA,lambda x,y,z:capline(x,y,z,front=3.13,ear=2.70,nape=2.72));head=[solid(cap,.03,rim=DARK)]+trim(cap,.055,.018,DARK,.032)
    for ax in (0,1):
        P=[];U=[]
        for a in np.linspace(12,168,23):
            d=np.array([math.cos(math.radians(a)),0,math.sin(math.radians(a))]) if ax==0 else np.array([0,-math.cos(math.radians(a)),math.sin(math.radians(a))])
            q=f.head(d,.042);
            if (ax==0 and q[2]<2.98) or (ax==1 and q[2]<(3.16 if q[1]<0 else 2.98)):continue
            P.append(q);U.append(unit((q-f.C)/f.R**2))
        head.append(strap(P,U,.075,.028,DARK,'Head'));head+=[stud(p+u*.012,u,.018,.016,IRON,'Head',7) for p,u in list(zip(P,U))[2::4]]
    head.append(stud(f.head((0,0,1),.055),(0,0,1),.05,.04,IRON,'Head',12))
    for s in (1,-1):head.append(stud(f.head((s*.98,-.02,-.30),.062),(s,0,0),.026,.018,IRON,'Head',8))
    c=vest(f,LEA,.042,low=1.475,neck=vee(2.41,.15,.125))
    chest=[solid(c,.034,inside=False,rim=DARK)]+trim(c,.05,.016,DARK,.036)
    # a soft dark sleeve under each shoulder guard, so no skin shows between it and the jerkin when an arm goes up
    chest.append(solid(sleeves(f,DARK,.018,s0=.10,s1=.19,level=0,relax=0),.012,inside=False))
    # placket and three buckled straps
    P=np.array([f.on(z,90,.05) for z in np.linspace(2.24,1.60,14)]);chest.append(strap(P,[(0,-1,0)]*14,.09,.03,DARK,f.trunkw(P)))
    for z in (2.13,1.95,1.77):
        A=np.linspace(66,114,9);P=np.array([f.on(z,a,.064) for a in A]);chest.append(strap(P,[f.outw(a) for a in A],.062,.024,DARK,'Chest'));chest+=buckle(f.on(z,96,.082),f.outw(96),(0,0,1),.085,.095,IRON,'Chest',.011)
    # collar: it comes up out of the neck of the jerkin
    n=30;R=[]
    for t in np.linspace(0,1,4):R.append([[(.292+.030*t)*math.cos(a),-.0-(.240+.052*t)*math.sin(a),2.330+.122*t-.035*max(0,math.sin(a))] for a in np.radians(np.linspace(118,422,n))])
    v,g=T.grid(np.array(R));p=part(v,T.facing(v,g,np.array([0,0,2.4])),LEA,'Chest');chest+=[solid(p,.03,rim=DARK)]
    # shoulder guards: a cap that goes half way with the arm and, coming out from under it, a plate that goes with the arm
    low=lame(f,.0,.170,71,lambda u,q:.032+.045*ease(u/.16),LEA,rise=.05,rows=5,cols=15);low=between(f,low,'LeftShoulderHelp','LeftArmTwist',.7);cap=lame(f,-.235,.055,72,lambda u,q:.060+.008*ease((u+.05)/.1),LEA,rise=.03,drop=.05,rows=8,cols=15)
    caps=[solid(low,.022,rim=DARK)]+trim(low,.034,.013,DARK,.024)+[solid(cap,.024,rim=DARK)]+trim(cap,.036,.013,DARK,.026)
    for b in (-46,0,46):
        q=lame(f,-.02,.0,b if b else 1,.066,'x',rows=2,cols=3)['v'][3+(2 if b>0 else 0 if b<0 else 1)];caps.append(stud(q,q-f.ua,.022,.018,IRON,'LeftShoulderHelp',7))
    chest+=both(caps,B)
    chest.append(belt(f,1.555,.062,.125,DARK,.036,w='Hips'));o=f.on(1.555,90,.088);chest+=buckle(o,(0,-1,0),(0,0,1),.18,.165,IRON,'Hips',.017)
    for a0,a1,z1,pt in ((8,80,1.16,.035),(-80,-10,1.20,.03)):chest+=both(tasset(f,1.54,z1,a0,a1,.044,.082,LEA,DARK,point=pt,lift=.03 if a0>0 else 0,thick=.026,belt=1.49),B)
    # bracers close to the arm, two buckled straps on each, and a soft round guard over the point of the elbow that goes in under them
    e,w_=f.elbow,f.wrist;p=sleeve(f.arm,np.linspace(e+.10,w_-.02,8),lambda u,a:.040-.010*ease((u-e-.10)/(w_-e-.13))+.012*ease((u-w_+.08)/.06),LEA,24,w='LeftLowerArm');arms=[solid(p,.028,rim=DARK)]+trim(p,.036,.013,DARK,.03)
    for u,h in ((e+.175,.042),(w_-.10,.038)):arms.append(round_limb(f.arm,u,h,.05,DARK,'LeftLowerArm'));d=f.arm.at(u,30,1)-f.arm.at(u,30,0);arms+=buckle(f.arm.at(u,30,h+.018),d,unit(f.arm.frame(u)[1]),.06,.075,IRON,'LeftLowerArm',.009)
    arms+=cap_at(f,f.arm.at(e-.01,280),.125,.020,.012,LEA,DARK,bones=['LeftUpperArm','LeftLowerArm'])
    legs=[solid(trousers(f,LEA,.026,foot=.27),.02,inside=False)]
    k=f.knee;kn=cap_at(f,f.leg.at(k,90),.140,.034,.020,DARK,LEA,bones=['LeftUpperLeg','LeftLowerLeg'],thick=.024,width=.032,high=.016)
    kn+=[round_limb(f.leg,k+.150,.036,.04,DARK,'LeftLowerLeg',.02),round_limb(f.leg,k-.165,.036,.04,DARK,'LeftUpperLeg',.02)]
    # a laced seam down the outside of each thigh
    for u in np.linspace(.16,k-.18,5):a,b=f.leg.at(u,-9,.034),f.leg.at(u+.045,9,.034);c_,d_=f.leg.at(u,9,.034),f.leg.at(u+.045,-9,.034);kn+=[cord([a,b],.008,DARK,'LeftUpperLeg',5),cord([c_,d_],.008,DARK,'LeftUpperLeg',5)]
    legs+=both(kn,B)
    feet=boots(f,DARK,.036,.66)+both([cuffed(f,k+.21,k+.36,.070,.052,LEA,.032,rim=DARK,w=None)],B)
    for u,h in ((f.ankle-.045,.052),(f.ankle-.20,.046)):feet+=both([round_limb(f.leg,u,h,.055,LEA,None,.024)]+buckle(f.leg.at(u,20,h+.02),f.leg.at(u,20,1)-f.leg.at(u,20,0),(0,0,1),.08,.085,IRON,'LeftLowerLeg',.01),B)
    return dict(Head=head,Chest=chest,Arms=both(arms,B),Legs=legs,Feet=feet)

# ---------------------------------------------------------------- headgear cut from the head's own egg
def skull(f,h,m,keep,n=64,rows=36,scale=(1,1,1),top=0.):
    """The part of the head's egg, h off the skin, where keep(x,y,z) > 0. Returns it and its height function."""
    V=[]
    for t in np.linspace(-math.pi/2+.02,math.pi/2-.02,rows):
        V.append([f.head((math.cos(t)*math.cos(a),-math.cos(t)*math.sin(a),math.sin(t)),h) for a in np.arange(n)*2*math.pi/n])
    v,g=T.grid(np.array(V),True);c=(rows-1)*n;v=np.vstack([v,f.head((0,0,1),h)]);g+=[(c+i,c+(i+1)%n,len(v)-1) for i in range(n)];g=T.facing(v,g,f.C);val=keep(v[:,0],v[:,1],v[:,2]);w,g,_=T.cut(v,g,val)
    if top:w=w+np.outer(top*ease((w[:,2]-3.1)/.4),(0,0,1))
    return part((w-f.C)*scale+f.C,g,m,'Head'),val
def capline(x,y,z,front,ear,nape,side=.30,wide=.17):
    """Where a cap ends: above the brow in front, down over the ears, up a little behind them and across the nape."""
    a=np.degrees(np.arctan2(-y-.033,np.abs(x)));line=np.where(a>0,mixed(ear,front,ease((a-14)/30)),mixed(ear,nape,ease(-a/60)));return z-line


def padded(f):
    """Quilted linen, stitched in thick channels: an arming cap tied under the chin, a gambeson with a high collar and toggles, sleeves
    and chausses in fat rolls, wrapped ankle boots."""
    B=f.B
    def cq(k):return lambda x,y,z:0
    # cap: eight channels from the crown, round the face and down to the jaw
    cap,_=skull(f,.030,PAD,lambda x,y,z:faceline(x,y,z,.355,3.10,2.60));d=cap['v']-f.C;a=np.arctan2(d[:,1],d[:,0]);cap['v']=cap['v']+unit(d/f.R**2)*(.036*np.abs(np.cos(a*5))**.6*ease((3.50-cap['v'][:,2])/.22)+.012)[:,None]
    head=[solid(cap,.022)]+trim(cap,.055,.026,SEAM,.03)+[T.turned([(.0,0),(.075,.0),(.085,.022),(.05,.045),(.0,.05)],f.head((0,0,1),.036),(0,0,1),SEAM,'Head',14)]
    for s in (1,-1):   # its ties lie on the cheeks and under the chin
        P=curve([(s*.43,-.07,2.72),(s*.37,-.15,2.60),(s*.22,-.25,2.49),(0,-.30,2.43)],14);q,nn,dd,w=B.near(P,['Head']);head.append(strap(q+nn*.016,nn,.055,.022,SEAM,'Head'))
    k=q[-1]+nn[-1]*.03;head+=[block((.07,.05,.055),.02,k,None,SEAM,'Head',2),cord(curve([k,k+(.07,-.02,.02),k+(.10,-.01,-.03),k+(.02,-.02,-.01)],10),.012,SEAM,'Head',6),cord(curve([k,k+(-.07,-.02,.02),k+(-.10,-.01,-.03),k+(-.02,-.02,-.01)],10),.012,SEAM,'Head',6)]
    # gambeson: vertical channels, each a soft roll, drawn in under the belt, over a plain lining
    ch=18;per=4;A=np.arange(ch*per)*360./(ch*per);Z=np.r_[np.linspace(1.47,2.10,8),np.linspace(2.16,2.40,6)]
    puff=lambda a:.034*abs(math.sin(math.radians(a*ch/2)))**.65
    P=np.array([[f.on(z,a,.030+puff(a)*(1-.75*ease((z-2.2)/.2))*(1-.85*bump(z,1.545,.075))) for a in A] for z in Z]);v,g=T.grid(P,True);p=part(v,T.facing(v,g,np.array([0,0,1.9])),PAD,'Chest');w=f.trunkw(v);p['w']=w
    hole=lambda q:np.linalg.norm(np.cross(np.abs(q-(0,0,0))*(1,0,0)+q*(0,1,1)-f.ua,f.ud),axis=1)-.185+.6*np.maximum(0,.30-np.abs(q[:,0]))
    p=T.trimmed(p,hole);chest=[solid(p,.026,inside=False)]+trim(p,.05,.024,SEAM,.03,pick=lambda q:abs(q[:,0]).min()>.1)
    lining=vest(f,SEAM,.024,low=1.46,neck=lambda P:2.40+0*P[:,0]);chest.append(lining)
    # collar: a fat ring, open in front
    n=33;R=[]
    for t in np.linspace(0,1,5):R.append([[(.272+.03*t+.024*math.sin(math.pi*t))*math.cos(a),-(.245+.03*t+.024*math.sin(math.pi*t))*math.sin(a),2.335+.12*t-.035*max(0,math.sin(a))] for a in np.radians(np.linspace(104,436,n))])
    v,g=T.grid(np.array(R));c=part(v,T.facing(v,g,np.array([0,0,2.4])),PAD,'Chest');chest+=[solid(c,.045,rim=SEAM)]
    P=np.array([f.on(z,90,.052) for z in np.linspace(2.30,1.60,14)]);chest.append(strap(P,[(0,-1,0)]*14,.075,.03,SEAM,f.trunkw(P)));chest+=toggles(f,(2.22,2.06,1.90,1.74),.07,SEAM)
    chest+=drape(f,1.56,1.13,PAD,.034,.105,rim=SEAM,lap=7,rows=8,n=36,thick=.026,edge=.05,trimh=.02,puff=lambda q,t:.03*abs(math.sin(math.pi*q*9))**.65*ease((t-.14)*3.2),belt=1.495)
    chest.append(belt(f,1.545,.066,.10,DARK,.034,w='Hips'));chest+=buckle(f.on(1.545,90,.094),(0,-1,0),(0,0,1),.14,.13,IRON,'Hips',.014)
    # sleeves in rolls, thinner toward the wrist
    e,w_=f.elbow,f.wrist;N=9;us=np.linspace(-.01,w_-.02,N*4+1)
    def roll(u,a):q=(u+.01)/(w_-.01);return .017+full(u)*(.018+.036*(1-.35*q)*abs(math.sin(math.pi*q*N))**.62)
    arms=[solid(bared(f,sleeve(f.arm,us,roll,PAD,24),.009),.014,inside=False),solid(sleeve(f.arm,np.linspace(w_-.055,w_-.005,3),.045,SEAM,24,w='LeftLowerArm'),.026)]
    # shoulders: a quilted cap over the top of the sleeve, going over from the turn of the shoulder to the arm's
    p=lame(f,-.240,.150,76,lambda u,q:.076+.026*abs(math.sin(math.pi*(u+.24)/.39*3))**.7,PAD,rise=.045,drop=.06,rows=16,cols=21);p=between(f,p,'LeftShoulderHelp','LeftArmTwist',.75*ease(((p['v']-f.ua)@f.ud+.03)/.17));chest+=both([solid(p,.028,rim=SEAM)]+trim(p,.03,.016,SEAM,.032),B)
    legs=[trousers(f,SEAM,.018,foot=.27)]
    k,an=f.knee,f.ankle;N2=8;us=np.linspace(.17,an-.06,N2*4+1)
    def rol(u,a):q=(u-.17)/(an-.23);t=1-ease((u-k-.13)/.09);return .021+t*(.050*(1-.35*q)*abs(math.sin(math.pi*q*N2))**.62*mixed(.35,1,ease(q/.35)))
    q=sleeve(f.leg,us,rol,PAD,26);legs+=both([solid(q,.018,inside=False)],B)
    feet=boots(f,DARK,.034,.42)
    # wrappings from the ankle to the calf
    q=np.linspace(0,1,64);u=mixed(an-.045,an-.27,q);A=q*360*3.2;P=np.array([f.leg.at(a_,b_,.044+.004*math.sin(b_/57)) for a_,b_ in zip(u,A)]);C=np.array([f.leg.frame(a_)[0] for a_ in u]);feet+=both([strap(P,unit(P-C),.085,.024,LEA,f.leg.w(P)),round_limb(f.leg,an-.290,.060,.055,DARK,None,.026)],B)
    return dict(Head=head,Chest=chest,Arms=both(arms,B),Legs=legs,Feet=feet)
def faceline(x,y,z,half,top,low):
    """An opening for the face: straight sides at half, a round arch up to top; closed behind and above, open under the chin."""
    up=np.maximum(0,(z-2.80)/(top-2.80));d=((np.abs(x)/half)**2.8+up**2.8)**(1/2.8)-1;return np.where(y<-.02,d*half,np.minimum(.3,np.where(y<-.02,.3,z-low)))
def onto(p,axis=(0,-.02)):
    """A sheet seen from the upright line through axis: at(z, angle) is the point of it that way, a little above its face."""
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    t=BVHTree.FromPolygons([Vector(v) for v in p['v']],p['f']);last=[None]
    def at(z,a):
        o=np.array([axis[0],axis[1],z]);d=np.array([math.cos(math.radians(a)),-math.sin(math.radians(a)),0.]);h=t.ray_cast(Vector(o+d*1.5),Vector(-d));q=o+d*.5 if h[0] is None else np.array(h[0])+d*.004;return q
    return at
def laid(p,cols):
    """A sheet made by grid, closed round: at(u,a) is the point u down it at angle a, w(u,a) its weights there, girth(u) how far round it is."""
    P=p['v'].reshape(-1,cols,3);W=p['w'].reshape(-1,cols,p['w'].shape[1]);n=len(P);d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=2).mean(1))];g=np.linalg.norm(P-np.roll(P,1,1),axis=2).sum(1)
    def pick(X,u,a):j=min(np.interp(u,d,np.arange(n)),n-1.001);i=(a%360)/360*cols;j0,i0=int(j),int(i)%cols;q,r=j-j0,i-int(i);i1=(i0+1)%cols;return (X[j0,i0]*(1-r)+X[j0,i1]*r)*(1-q)+(X[j0+1,i0]*(1-r)+X[j0+1,i1]*r)*q
    return (lambda u,a:pick(P,u,a)),(lambda u,a:pick(W,u,a)),(lambda u:np.interp(u,d,g)),d[-1]
def hoops(at,us,girth,step,size,m,w,a0=0,a1=360,off=0,mid=None,high=.30,each=None,way=1):
    """Loops of mail standing off a sheet. at(u,a): a point on it. Rows at us; every other row is shifted half a step. mid(u): the middle of what
    the sheet goes round (the upright middle line if none is given). w: a bone, or weights by points; each(u,a): the weights at a place on the sheet. A loop
    has the weights of its middle throughout, so it keeps its shape where the sheet stretches. way: -1 where u runs downward, so that every loop hangs the same way up."""
    V=[];F=[];W=[];C=[];n0=0
    for j,u in enumerate(us):
        n=max(4,int(round(girth(u)/step)))
        for i in range(n):
            a=(i+(j%2)*.5+off)*360./n
            if not a0<=a%360<=a1:continue
            k=360./girth(u);P=np.array([at(u+way*size*(.5-1.05*math.sin(q)),a+k*size*math.cos(q)) for q in np.linspace(0,math.pi,5)]);c=at(u,a);nrm=unit(np.cross(P[-1]-P[0],at(u+size,a)-at(u-size,a)));nrm=nrm*(np.sign(nrm@(c-(np.array([0,0,c[2]]) if mid is None else mid(u)))) or 1);r=np.array([.35,.85,1,.85,.35])[:,None]*size*.30
            sd=unit(np.cross(unit(np.gradient(P,axis=0)),nrm));top=P+nrm*size*high;L=P+sd*r;R=P-sd*r;X=np.vstack([L,top,R]);G=[(q,q+1,5+q+1,5+q) for q in range(4)]+[(5+q,5+q+1,10+q+1,10+q) for q in range(4)]
            if sum(np.cross(X[t[1]]-X[t[0]],X[t[2]]-X[t[0]])@nrm for t in G)<0:G=[t[::-1] for t in G]
            V.append(X);F+=[tuple(b+n0 for b in t) for t in G];n0+=15
            C.append(c);W+=[each(u,a)] if each else []
    return part(np.vstack(V),F,m,w if isinstance(w,str) else np.repeat(np.array(W) if each else w(np.array(C)),15,0))

def chainmail(f):
    """A mail coif over the shoulders under an iron circlet; a hauberk with a dagged hem and a broad belt; mail to the elbow over leather
    vambraces; mail chausses with knee cops; iron-capped boots."""
    B=f.B;zig=lambda q,k,h:h*(1-abs(2*((q*k)%1)-1))
    cap,_=skull(f,.034,CHAIN,lambda x,y,z:faceline(x,y,z,.35,3.09,2.56),n=52,rows=30);head=[solid(cap,.024)]+trim(cap,.04,.018,IRON,.03)
    # the coif's skirt lies on the shoulders and moves with them
    n=48;R=[]
    for t in np.linspace(0,1,7):
        row=[]
        for i in range(n):
            a=i*2*math.pi/n;x,y=math.cos(a),-math.sin(a);z=mixed(2.60,2.13,t**1.2)-(.03*(1-abs(x)))*t+(zig(i/n,12,.05)-.025 if t==1 else 0);row.append((x*mixed(.36,.56,ease(t)**.8),y*mixed(.31,.335,t)-.012,z))
        R.append(row)
    v,g=T.grid(np.array(R),True);p=part(v,T.facing(v,g,np.array([0,0,2.2])),CHAIN,'Chest');q,nn,d,w=B.near(v);p['v']=v+nn*np.maximum(.075-d,0)[:,None];hs=ease((p['v'][:,2]-2.42)/.14)[:,None];hw=np.zeros_like(w);hw[:,B.names.index('Head')]=1;p['w']=w*(1-hs)+hw*hs;head+=[solid(p,.024,inside=True)]
    at,wt,girth,long=laid(p,n);head.append(hoops(at,np.arange(.165,long-.085,.082),girth,.135,.034,IRON,None,mid=lambda u:np.array([0,0,1.9]),high=.24,each=wt,way=-1));head.append(hoops(onto(cap,(0,-.033)),np.arange(2.72,3.09,.085),lambda u:2.7,.14,.036,IRON,'Head',200,340));head.append(hoops(onto(cap,(0,-.033)),(3.24,3.32),lambda u:1.9,.14,.036,IRON,'Head',0,360))
    band=[];U=[]
    for a in np.arange(40)*9.:d=np.array([math.cos(math.radians(a)),-math.sin(math.radians(a)),0]);z=3.155+.02*math.sin(math.radians(a));k=(z-f.C[2])/f.R[2];q=f.C+np.array([d[0]*f.R[0],d[1]*f.R[1],0])*math.sqrt(1-k*k)+(0,0,z-f.C[2]);u=unit((q-f.C)/f.R**2);band.append(q+u*.052);U.append(u)
    head.append(strap(np.array(band),U,.085,.028,IRON,'Head',closed=True));head+=[stud(band[i]+U[i]*.016,U[i],.02,.016,PLATE,'Head',7) for i in range(0,40,5)]
    c=vest(f,CHAIN,.044,low=1.46,high=2.40,hole=.17);chest=[solid(c,.026,inside=False)]+trim(c,.035,.014,IRON,.03,pick=lambda q:abs(q[:,0]).min()>.1)
    sk=drape(f,1.56,1.13,CHAIN,.040,.098,rim=None,lap=7,rows=8,n=30,thick=.026,hem=lambda q:zig(q,5,.075)-.035,belt=1.478);chest+=sk
    for q,leg,spans in ((sk[0],'LeftUpperLeg',((0,84),(276,360))),(sk[1],'RightUpperLeg',((96,264),))):
        for a0,a1 in spans:chest.append(hoops(onto(q),(1.24,1.325,1.41),lambda u:3.0,.14,.036,IRON,lambda v,leg=leg:hangs(f,v,leg,1.478),a0,a1))
    chest.append(belt(f,1.545,.07,.135,DARK,.038,w='Hips'));chest+=disc(f.on(1.545,90,.10),(0,-1,0),.095,.035,IRON,'Hips',rim=PLATE,thick=.03,n=16)
    for a in (28,58,122,152,208,238,302,332):chest.append(stud(f.on(1.545,a,.096),f.outw(a),.026,.02,IRON,'Hips',8))
    # iron rounds buckled to the front of each shoulder
    chest+=both(disc((.335,-.262,2.175),(.35,-1,.18),.105,.045,IRON,'Chest',rim=PLATE,thick=.05,n=18,boss=.02),B)
    G=lambda u:2*math.pi*.33+.3;up=lambda z,a:f.on(z,a,.050);chest.append(hoops(up,np.arange(1.70,2.12,.082),lambda u:2.35,.125,.034,IRON,f.trunkw,0,360))
    e,w_=f.elbow,f.wrist;h=lambda u,a:.018+.046*full(u);mail=solid(sleeves(f,CHAIN,lambda u:h(u,0),s0=.10,s1=e-.085,hem=lambda q:np.array(zig(q,7,.055))-.027,relax=2,pit=.80),.018);arms=[]
    at=lambda u,a:f.arm.at(u,a,h(u,a)+.006);arms.append(hoops(at,np.arange(.200,e-.105,.070),lambda u:1.15,.118,.032,IRON,f.arm.w,-1,361,mid=lambda u:f.arm.frame(u)[0],way=-1))
    v_=sleeve(f.arm,np.linspace(e+.085,w_-.01,8),lambda u,a:.044-.016*ease((u-e-.085)/(w_-e-.12)),DARK,24,w='LeftLowerArm');arms+=[solid(v_,.026,rim=LEA)]
    for a in (-60,-30,0,30,60):P=np.array([f.arm.at(u,a,.050-.014*ease((u-e-.085)/(w_-e-.12))+.006) for u in np.linspace(e+.11,w_-.065,5)]);arms.append(strap(P,[f.arm.at(u,a,1)-f.arm.at(u,a,0) for u in np.linspace(e+.11,w_-.065,5)],.042,.018,IRON,'LeftLowerArm'))
    arms.append(round_limb(f.arm,w_-.05,.046,.045,LEA,'LeftLowerArm'))
    k,an=f.knee,f.ankle;legs=[solid(trousers(f,CHAIN,.030,foot=.27),.018,inside=False)];lg=[hoops(lambda u,a:f.leg.at(u,a,.036),list(np.arange(.20,k-.22,.082))+list(np.arange(k+.235,k+.30,.082)),lambda u:1.36,.122,.034,IRON,f.leg.w,-1,361,mid=lambda u:f.leg.frame(u)[0],way=-1)]
    lg+=cap_at(f,f.leg.at(k,90),.150,.038,.040,IRON,PLATE,bones=['LeftUpperLeg','LeftLowerLeg'],thick=.028,width=.030,high=.018)   # a cop that goes round with the knee: a stiff one stood off it like a cork
    lg+=[round_limb(f.leg,k+.175,.038,.045,DARK,'LeftLowerLeg',.022),round_limb(f.leg,k-.180,.042,.045,DARK,'LeftUpperLeg',.022)];legs+=both(lg,B)
    feet=boots(f,DARK,.036,.56)+both([cuffed(f,an-.36,an-.27,.062,.055,LEA,.03)],B);cp=shell(B,lambda P,W:np.minimum(-.285-P[:,1],.4+0*P[:,0])-.25*np.maximum(0,P[:,2]-.13),lambda P,n:.056*(1-.8*np.clip(-n[:,2],0,1)),m=IRON,soft=8);cp['v'][:,2]=np.maximum(cp['v'][:,2],-.014);feet+=[solid(cp,.026,inside=False,rim=PLATE)]+trim(cp,.035,.014,PLATE,.03)
    for u in (an-.03,an-.15):feet+=both([round_limb(f.leg,u,.05,.055,LEA,None,.024)]+buckle(f.leg.at(u,20,.07),f.leg.at(u,20,1)-f.leg.at(u,20,0),(0,0,1),.08,.085,IRON,'LeftLowerLeg',.01),B)
    return dict(Head=head,Chest=chest,Arms=[mail]+both(arms,B),Legs=legs,Feet=feet)


FINGERS=[a+str(b) for a in ('Thumb','Index','Middle','Ring','Little') for b in (1,2,3)]
def gloves(f,m,lift=.010,level=0,inn=.55):
    """The hands in close leather: thin, so the grip on a haft is the bare hand's own."""
    V0=f.B;hand=['Hand']+FINGERS;return shell(V0,lambda P,W:(f.share(W,*hand)-inn)*.5,lambda P:lift,level=level,m=m,soft=2,relax=0)
def plan(z,xs,xf,yf,yb,n=3):
    """One level of the helm: a ten-sided outline from the front round the left to the back, each side cut in n."""
    c=-.033;q=[(0,-yf),(xf,-yf*.95),(xs,-yf*.30),(xs*.93,yb*.42),(xs*.55,yb*.93),(0,yb)];q=q+[(-x,y) for x,y in q[-2:0:-1]];out=[]
    for (x0,y0),(x1,y1) in zip(q,q[1:]+q[:1]):
        for k in range(n):t=k/n;out.append((mixed(x0,x1,t),c+mixed(y0,y1,t),z))
    return out
def ironplate(f):
    """The knight of the drawing: a peaked, wide-browed helm with brows of its own; breast and back plates with a keel over a mail shirt;
    lapped pauldrons with round guards before the armpits; flared gauntlets; two broad tassets; cuisses, knees, greaves and pointed
    sabatons. Every plate rides one bone; the mail beneath bends with the skin."""
    B=f.B
    # ---- helm
    L=[(2.50,.455,.30,.47,.39),(2.78,.51,.345,.505,.435),(3.09,.605,.355,.535,.455),(3.36,.455,.29,.485,.40),(3.57,.235,.17,.33,.27),(3.655,.085,.07,.19,.15)];rows=[]
    for (z0,*a),(z1,*b) in zip(L,L[1:]):
        for k in range(4):t=k/4;rows.append(plan(mixed(z0,z1,t),*[mixed(x,y,t) for x,y in zip(a,b)]))
    rows.append(plan(L[-1][0],*L[-1][1:]));P=np.array(rows);n=P.shape[1];v,g=T.grid(P,True);c=len(v);v=np.vstack([v,P[-1].mean(0)+(0,0,.012)]);b0=(len(P)-1)*n;g+=[(b0+i,b0+(i+1)%n,c) for i in range(n)];g=T.facing(v,g,np.array([0,0,3.0]));x,y,z=v.T
    brow=3.092-.105*np.maximum(0,1-np.abs(x)/.095)-.05*ease((np.abs(x)-.285)/.075);opening=np.minimum(brow-z,(.394-.010*np.clip((2.8-z)/.3,0,1))-np.abs(x));keep=np.where(y<-.18,-opening,.2);keep=np.minimum(keep,np.where(y>.1,z-2.54,1.))
    w,g,_=T.cut(v,g,keep);h=part(w,g,PLATE,'Head');head=[dict(solid(h,.034,rim=EDGE),crease=11)]+trim(h,.045,.02,EDGE,.036)
    lid=np.array([(0,-.033-.505,3.225),(0,-.033-.475,3.36),(0,-.033-.32,3.575),(0,-.033-.17,3.668),(0,-.033,3.678),(0,-.033+.14,3.665),(0,-.033+.27,3.57),(0,-.033+.405,3.36),(0,-.033+.46,3.09),(0,-.033+.435,2.80)]);U=[unit(q-(0,-.033,3.0)) for q in lid];head.append(strap(lid,U,.075,.03,EDGE,'Head'))
    head.append(T.turned([(0,-.02),(.05,-.02),(.055,.015),(.03,.045),(0,.055)],(0,-.05,3.685),(0,0,1),EDGE,'Head',10))
    for s in (1,-1):
        # the brow plate's own face: out along it, up it, and off it
        o=np.array([s*.185,-.033-.505,3.225]);ex=unit(np.array([s*.345,.0267,0]));ez=unit(np.array([-s*.055*0,.045,.27]));nn=unit(np.cross(ex,ez)*(-s if np.cross(ex,ez)[1]*s>0 else s));nn=nn if nn[1]<0 else -nn
        tilt=T.about(nn,-s*.24);R=np.stack([tilt@ex,nn,tilt@np.cross(nn,ex)],1);head.append(block((.205,.03,.062),.012,o+ez*.075+nn*.012,R,DARK,'Head',2))
        q=o+ez*-.045+nn*.012+ex*-.0
        for sz in ((.085,.016,.02),(.02,.016,.085)):head.append(block(sz,.006,q,np.stack([ex,nn,ez],1),IRON,'Head',1))
        for dx,dz in ((-.075,.035),(.075,.03),(0,.075)):head.append(stud(q+ex*dx+ez*dz,nn,.009,.009,IRON,'Head',6))
        t=np.array([s*.60,-.033-.535*.30,3.09]);head.append(T.turned([(0,-.03),(.05,-.03),(.045,.01),(.022,.045),(0,.055)],t,(s,-.15,0),EDGE,'Head',10))
        for zz in (2.62,2.86):
            k=np.interp(zz,[l[0] for l in L],[l[1] for l in L]);head.append(stud((s*k*.985,.03,zz),(s,0,0),.022,.018,IRON,'Head',8))
    # ---- breast and back, over a mail shirt that closes round the neck up to the chin
    chest=[solid(vest(f,CHAIN,.026,low=1.36,high=2.52,throat=.012),.010,inside=False)]
    def plates(A,lo,hi,h,m=PLATE,w='Chest',rows=12):
        G=np.array([[f.on(mixed(lo(a),hi(a),t),a,h(mixed(lo(a),hi(a),t),a)) for a in A] for t in np.linspace(0,1,rows)]);v,g=T.grid(G);p=between(f,part(v,T.facing(v,g,np.array([0,0,1.95])),m,w),w,'Spine',.6*ease((1.90-v[:,2])/.32));return [solid(p,.03,rim=EDGE)]+trim(p,.042,.018,EDGE,.034)
    d=lambda a:abs(((a-90)+180)%360-180);keel=lambda z,a:.075*max(0,1-d(a)/40)*(.25+.75*bump(z,1.86,.26))
    top=lambda a:2.292+.085*ease(d(a)/42)-.30*ease((d(a)-46)/44);bot=lambda a:1.545+.125*min(1,d(a)/85)
    chest+=plates(np.r_[np.linspace(-6,62,10),np.linspace(70,90,4),np.linspace(97,118,3),np.linspace(126,186,9)] if 0 else np.linspace(-6,186,33),bot,top,lambda z,a:.062+keel(z,a)+.012*bump(z,2.10,.12))
    e_=lambda a:abs(((a-270)+180)%360-180);chest+=plates(np.linspace(190,350,25),lambda a:1.60+.05*e_(a)/80,lambda a:2.375-.02*ease(1-e_(a)/40)-.30*ease((e_(a)-46)/36),lambda z,a:.058+.03*max(0,1-e_(a)/25)*bump(z,1.95,.3))
    # waist: two hoops over the hips, the lower a little wider, arched over the thighs and dipping in front
    for z0,z1,h0,h1 in ((1.385,1.50,.078,.066),(1.475,1.60,.070,.054)):
        A=np.arange(48)*360/48;up=lambda a:.050*bump(d(a),62,24) if z0<1.4 else 0.;G=np.array([[f.over(mixed(z0+up(a),z1,t)-.045*max(0,1-d(a)/60),a,mixed(h0,h1,t)+.03*max(0,1-d(a)/35)) for a in A] for t in np.linspace(0,1,5)]);v,g=T.grid(G,True);p=part(v,T.facing(v,g,np.array([0,0,1.45])),PLATE,'Hips')
        if z0<1.4:x=ease((v[:,0:1]+.14)/.28);p['w']=hangs(f,v,'LeftUpperLeg',1.53,0)*x+hangs(f,v,'RightUpperLeg',1.53,0)*(1-x)
        chest+=[solid(p,.028,rim=EDGE)]+trim(p,.03,.014,EDGE,.03,pick=lambda q,z0=z0:q[:,2].mean()<z0+.05)
    # tassets: one broad plate over each thigh, its outer corner swept up, and a smaller behind; they hang from under the hoops and
    # a hand's breadth of mail shows between the two at the side
    chest+=both(tasset(f,1.475,1.04,11,86,.030,.165,PLATE,EDGE,point=.035,lift=.07,thick=.030,rows=9,edge=.048,trimh=.018,bulge=.012,belt=1.44)+tasset(f,1.475,1.13,-80,-8,.030,.135,PLATE,EDGE,point=.03,thick=.030,edge=.045,trimh=.018,belt=1.44),B)
    # gorget: two lames, coming to a point in front
    for z0,z1,r0,r1,m in ((2.30,2.43,.40,.30,PLATE),(2.385,2.485,.315,.285,PLATE)):
        n=40;G=[]
        for t in np.linspace(0,1,5):G.append([(mixed(r0,r1,t)*math.cos(a),-.01-mixed(r0*.86,r1*.93,t)*math.sin(a),mixed(z0,z1,t)-(.085*(1-t)+.03*t)*max(0,math.sin(a))**3) for a in np.arange(n)*2*math.pi/n])
        v,g=T.grid(np.array(G),True);p=part(v,T.facing(v,g,np.array([0,0,2.38])),m,'Chest');chest+=[solid(p,.026,rim=EDGE)]+trim(p,.032,.015,EDGE,.028)
    # shoulders: a cap that goes half way with the arm and two plates lapped under it, the middle one taking the rest of the turn by
    # halves and the lowest, flared to a corner, going with the arm itself
    low=lame(f,.115,.305,76,lambda u,q:.048+.046*ease((u-.13)/.16)+.050*max(0,1-abs(q)/.42)*ease((u-.17)/.13),PLATE,'LeftArmTwist',rise=.045,drop=.0,rows=7,cols=21)
    mid=between(f,lame(f,.0,.180,77,lambda u,q:.052+.032*ease(u/.17),PLATE,rise=.05,rows=6,cols=21),'LeftShoulderHelp','LeftArmTwist')
    cap=lame(f,-.240,.062,78,lambda u,q:.080+.018*ease((u+.06)/.11)+.010*max(0,1-abs(q)/.3)*ease((u+.12)/.14),PLATE,rise=.035,drop=.055,rows=9,cols=21);sh=[]
    for p in (low,mid,cap):sh+=[solid(p,.026,rim=EDGE)]+trim(p,.034,.015,EDGE,.028)
    chest+=both(sh,B)
    g_=disc((.315,-.318,2.135),(.30,-1,.16),.135,.05,PLATE,'Chest',rim=EDGE,thick=.05,n=22,boss=.022);g_+=[T.turned([(.082,.030),(.088,.044),(.096,.040),(.098,.024)],(.315,-.318,2.135),(.30,-1,.16),EDGE,'Chest',22)];chest+=both(g_,B)
    # ---- arms
    e,w_=f.elbow,f.wrist;arms=[bared(f,sleeve(f.arm,np.linspace(.0,w_-.01,22),.017,CHAIN,24))]
    p=slanted(f.arm,.27,e-.045,6,lambda u,a:.052+.01*math.sin(math.pi*np.clip((u-.27)/(e-.33),0,1)),PLATE,24,'LeftArmTwist',foot=.072);arms+=[solid(p,.026,rim=EDGE)]+trim(p,.026,.013,EDGE,.028)
    # the elbow: a cap over the point of it and a round wing outside
    ec=f.arm.frame(e)[0];bk=unit(f.arm.at(e,280,1)-f.arm.at(e,280,0));arms+=[T.turned([(.128,-.115),(.128,-.05),(.115,.0),(.085,.045),(.045,.078),(.012,.092)],ec+bk*(f.arm.skin(e,280)+.0),bk,PLATE,'LeftElbowHelp',16)]+[T.turned([(.120,-.12),(.142,-.115),(.142,-.075),(.126,-.066)],ec+bk*f.arm.skin(e,280),bk,EDGE,'LeftElbowHelp',16)]
    ou=unit(f.arm.at(e,-15,1)-f.arm.at(e,-15,0));arms+=disc(ec+ou*(f.arm.skin(e,345)+.045),ou,.115,.035,PLATE,'LeftElbowHelp',rim=EDGE,thick=.045,n=18)
    # the gauntlet: a deep flared cuff, a back plate in three lames, a plate on each finger, all over a close glove
    q=lambda u:np.clip((u-e-.10)/(w_-e-.10),0,1);p=slanted(f.arm,e+.10,w_+.012,8,lambda u,a:.122-.084*ease(q(u)**.75),PLATE,26,'LeftLowerArm',top=.035,round_=.3);arms+=[solid(p,.028,rim=EDGE)]+trim(p,.04,.017,EDGE,.03);arms.append(round_limb(f.arm,w_-.075,.052,.03,EDGE,'LeftLowerArm',.016))
    glove=gloves(f,DARK);arms_=[glove]
    hx=lambda t,h:f.arm.at(w_+t,HB,h)
    for t0,t1,h in ((-.03,.06,.040),(.045,.115,.034),(.10,.175,.030)):p=plate(f.arm,np.linspace(w_+t0,w_+t1,4),np.linspace(-58,58,9),h,PLATE,'LeftHand',round_=.1);arms+=[solid(p,.02,rim=EDGE)]
    J=B.J
    for k in ('Index','Middle','Ring','Little'):
        for b,l,wd in ((1,.075,.062),(2,.055,.056)):
            n_='Left%s%d'%(k,b);h_=J[n_];d_=unit(J[n_+'>']);o=unit(f.arm.at(w_+.1,0,1)-f.arm.at(w_+.1,0,0));o=unit(o-d_*(o@d_));c=h_+d_*l*.55;hit=B.cast(c+o*.2,-o,None);c=hit[0] if hit else c+o*.03;arms.append(block((wd,.022,l),.009,c+o*.008,np.stack([np.cross(o,d_),o,d_],1),PLATE,n_,1))
    # ---- legs
    k,an=f.knee,f.ankle;legs=[solid(trousers(f,CHAIN,.022,foot=.27),.012,inside=False)];lg=[]
    for u0,u1,h0,h1,dip in ((k-.24,k-.075,.052,.058,0),(.20,k-.20,.036,.070,.055)):
        A=np.linspace(-75,163,20);H=lambda u,a:mixed(h0,h1,np.clip((u-u0)/(u1-u0),0,1))+.018*max(0,1-abs(a-90)/30)*ease((u-.20)/.12);v,g=T.grid(np.array([[f.leg.at(mixed(u0+dip*max(0,math.sin(math.radians(a))),u1,t),a,H(mixed(u0+dip*max(0,math.sin(math.radians(a))),u1,t),a),.3) for a in A] for t in np.linspace(0,1,7)]));p=T.outwards(part(v,g,PLATE,'LeftUpperLeg'),f.leg);lg+=[solid(p,.028,rim=EDGE)]+trim(p,.032,.015,EDGE,.03)
    fr=f.leg.at(k,90,1)-f.leg.at(k,90,0);kc=f.leg.at(k,90,.018);lg+=[T.turned([(.165,-.10),(.165,-.035),(.150,.005),(.115,.038),(.06,.058),(.012,.064)],kc,fr,PLATE,'LeftKneeHelp',18),T.turned([(.152,-.105),(.180,-.10),(.180,-.055),(.160,-.043)],kc,fr,EDGE,'LeftKneeHelp',18)];ou=f.leg.at(k,8,1)-f.leg.at(k,8,0);lg+=disc(f.leg.at(k,2,.040),ou,.085,.018,PLATE,'LeftKneeHelp',rim=EDGE,thick=.05,n=14,boss=.014)
    # greaves wide enough to close over any boot: the thickest strap or cuff of one stands .070 off the skin
    s_=lambda u:(u-k-.115)/(an-.02-k-.115);G_=lambda u:.072+.010*bump(s_(u),.28,.25)+.020*ease((s_(u)-.78)/.22);p=slanted(f.leg,k+.115,an-.02,11,lambda u,a:G_(u)+.012*max(0,1-abs(a-90)/30),PLATE,28,'LeftLowerLeg',top=.075,foot=.060,at=270,low=90,round_=.25);lg+=[solid(p,.028,rim=EDGE)]+trim(p,.034,.016,EDGE,.03)
    for t in (.36,.62):u=mixed(k+.115,an-.02,t);lg.append(round_limb(f.leg,u,G_(u)+.016,.032,EDGE,'LeftLowerLeg',.016,phase=90,skew=.0))
    legs+=both(lg,B)
    # ---- feet: lames down the foot to a point
    toe=lambda P:0*P[:,0]
    feet=[p for p in boots(f,DARK,.030,.36,sole=IRON,soles=.004)];fy=lambda P,n:(.050+.0*P[:,0])*(1-.8*np.clip(-n[:,2],0,1))
    def beak(v):t=ease((-.33-v[:,1])/.20);cx=np.sign(v[:,0])*.385;v[:,0]=cx+(v[:,0]-cx)*(1-.52*t);v[:,1]-=.085*t;v[:,2]=np.where(v[:,2]>.03,v[:,2]-.0*t,v[:,2]);return v
    for y0,y1,h in ((-.20,.40,.058),(-.30,-.17,.053),(-.395,-.27,.048),(-.90,-.365,.043)):
        sb=shell(B,lambda P,W,y0=y0,y1=y1:np.minimum(np.minimum(np.minimum(P[:,1]-y0,y1-P[:,1]),P[:,2]-.028),np.minimum(.30+.10*np.clip(-P[:,1],-.2,.0)-P[:,2],(f.share(W,'LowerLeg','Foot','Toes')-.5)*.5)),lambda P,n,h=h:h*(1-.8*np.clip(-n[:,2],0,1)),m=PLATE,soft=8,relax=3);sb['v']=beak(sb['v']);x=sb['v'][:,0]>0;w=np.zeros_like(sb['w']);bn='Foot' if y0>-.35 else 'Toes';w[x,B.names.index('Left'+bn)]=1;w[~x,B.names.index('Right'+bn)]=1;sb['w']=w;sb.pop('n',None);feet+=[solid(sb,.026,inside=False,rim=EDGE)]+trim(sb,.026,.012,EDGE,.028)
    for p in feet[:2]:p['v']=beak(p['v'])
    return dict(Head=head,Chest=chest,Arms=both(arms,B)+arms_,Legs=legs,Feet=feet)
HB=0

SLOTS=('Head','Chest','Arms','Legs','Feet')
SETS=(('Traveler',traveler),('Apprentice',apprentice),('Leather',leather),('Padded',padded),('Chainmail',chainmail),('IronPlate',ironplate))
def wardrobe(B,only=None):
    """Every piece of every set: [(set, {piece: parts})]."""
    f=Fit(B);out=[]
    for name,make in SETS:
        if only and name not in only:continue
        d=make(f);out.append((name,{name+k:d[k] for k in SLOTS if k in d}))
    return out

# ================================================================ the file for the game
def build(src,out):
    import bpy
    from mathutils import Vector as V
    os.makedirs(out,exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)
    sc=bpy.context.scene
    body=[o for o in sc.objects if o.type=='MESH'][0];rig=[o for o in sc.objects if o.type=='ARMATURE'][0]
    names=[g.name for g in body.vertex_groups];MW=body.matrix_world.copy();MWI=MW.inverted();me=body.data
    # Everything is worked in world space (z up, the body facing -Y); each piece goes back into the body mesh's own
    # space at the end, so its vertices sit in the same frame as the body's in the game.
    W=np.zeros((len(me.vertices),len(names)))
    for v in me.vertices:
        for g in v.groups:W[v.index,g.group]=g.weight
    J={}
    for b in rig.data.bones:M=rig.matrix_world@b.matrix_local;J[b.name]=np.array(M.to_translation());J[b.name+'>']=np.array(M.to_3x3().col[1].normalized())
    B=T.Body([(MW@v.co)[:] for v in me.vertices],[p.vertices[:] for p in me.polygons],W,names,J)
    mats={}
    def mat(k):
        if k not in mats:h,metal,rough=COLOURS[k];m=bpy.data.materials.new(k);m.diffuse_color=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,);m.metallic=metal;m.roughness=rough;mats[k]=m
        return mats[k]
    made={};sets=[]
    for sname,ps in wardrobe(B):
        sets.append((sname,list(ps)))
        for name,parts in ps.items():
            v,F,m,w=T.weld(parts,B);w=T.few(w);d=bpy.data.meshes.new(name);d.from_pydata([tuple(MWI@V(p)) for p in v],[],F);order=list(dict.fromkeys(m))   # the slots in the order the faces come to them, which is how the game's prefabs list them
            for k in order:d.materials.append(mat(k))
            for p,k in zip(d.polygons,m):p.material_index=order.index(k);p.use_smooth=True
            d.set_sharp_from_angle(angle=math.radians(38));o=bpy.data.objects.new(name,d);sc.collection.objects.link(o)
            for g in names:o.vertex_groups.new(name=g)
            for i,j in zip(*np.nonzero(w)):o.vertex_groups[names[j]].add([int(i)],float(w[i,j]),'REPLACE')
            o.parent=rig;o.matrix_parent_inverse=rig.matrix_world.inverted();o.matrix_world=MW;o.modifiers.new('Armature','ARMATURE').object=rig
            made[name]=dict(tris=T.triangles(F),materials=order);print('ARMOUR',name,json.dumps(made[name]),flush=True)
    # ---- export
    pieces=[n for _,ps in sets for n in ps]
    bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
    for n in pieces:bpy.data.objects[n].select_set(True)
    body.hide_set(False);bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,'StarterArmour.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
    json.dump(dict(sets=sets,pieces=made),open(os.path.join(out,'StarterArmour.json'),'w'),indent=1)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'StarterArmour.blend'))
    return sc,sets,pieces
if __name__=='__main__':
    argv=sys.argv[sys.argv.index('--')+1:]
    sc,sets,pieces=build(argv[0],os.path.abspath(argv[1]));out=os.path.abspath(argv[1])
    import bpy
    from mathutils import Vector as V

# ---- review: each set on the body from four sides
    sc.render.engine='BLENDER_WORKBENCH';sc.display.shading.light='STUDIO';sc.display.shading.color_type='MATERIAL'
    sc.display.shading.show_cavity=True
    cam=bpy.data.cameras.new('c');cam.type='ORTHO';cam.ortho_scale=3.9;co=bpy.data.objects.new('c',cam);sc.collection.objects.link(co);sc.camera=co
    sc.render.resolution_x=700;sc.render.resolution_y=1000
    views=(('front',V((0,-1,0))),('back',V((0,1,0))),('side',V((1,0,0))),('three',V((.7,-.7,.25)).normalized()))
    for sname,ps in sets:
        for n in pieces:bpy.data.objects[n].hide_render=n not in ps
        for vname,d in views:
            c=V((0,0,1.8));co.location=c+d*8;co.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
            sc.render.filepath=os.path.join(out,'%s_%s.png'%(sname,vname));bpy.ops.render.render(write_still=True)
    print('ARMOUR done',len(pieces),'pieces')
