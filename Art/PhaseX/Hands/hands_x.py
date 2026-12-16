"""Fuller hands for the player body (person's playtest: the hands looked wrong, fists read as claws).

  blender -b <copy of Art/PhaseVII/KistaHands.blend> --python Art/QA/Tools/shoulder_probe.py -- <out> fix
  ... then this script in the same session (see build_body.py), which exports <out>/DungeonMotion.fbx.

The fingers were thin, short and set apart, so a closed hand showed four separate knobs with gaps. Bones, weights,
UVs and topology stay as they are; only finger and thumb skin moves:
  - each finger is widened across the palm until it meets its neighbours, and thickened a little;
  - each finger tip is drawn out past the last joint, so the closed fingers reach into the palm;
  - the thumb is made fuller and a little longer.
"""
import bpy,bmesh,math,os,sys
from mathutils import Vector as V
def ease(x):
    x=max(0,min(1,x));return x*x*(3-2*x)
WIDE={'Index':1.21,'Middle':1.2,'Ring':1.2,'Little':1.18,'Thumb':1.09}
THICK={'Index':1.0,'Middle':1.0,'Ring':1.0,'Little':1.0,'Thumb':1.0}
LONG={'Index':.026,'Middle':.026,'Ring':.026,'Little':.022,'Thumb':.016}
# Review only: HX="wide,thick,long" scales how much wider, thicker and longer the digits are made (1,1,1 as above).
if os.environ.get('HX'):
    _w,_t,_l=(float(v) for v in os.environ['HX'].split(','))
    WIDE={k:1+(v-1)*_w for k,v in WIDE.items()};THICK={k:1+(v-1)*_t for k,v in THICK.items()};LONG={k:v*_l for k,v in LONG.items()}
def reshape(rig,mesh):
    groups=[g.name for g in mesh.vertex_groups]
    bm=bmesh.new();bm.from_mesh(mesh.data);layer=bm.verts.layers.deform.active
    moves=[]
    for side in ('Left','Right'):
        hand=rig.data.bones[side+'Hand']
        palm_up=(hand.head_local-hand.tail_local).normalized()
        K=(rig.data.bones[side+'Index1'].head_local-rig.data.bones[side+'Little1'].head_local).normalized()
        for v in bm.verts:
            inf={groups[i]:a for i,a in v[layer].items()}
            # Every digit that pulls on this vertex moves it by its own share, so the webs between digits stay smooth.
            shift=V();hit=False
            for d in WIDE:
                a=sum(inf.get(side+d+str(j),0) for j in (1,2,3))
                if a<.02:continue
                J=[rig.data.bones[side+d+str(j)] for j in (1,2,3)]
                axis=(J[2].tail_local-J[0].head_local).normalized()
                u=(v.co-J[0].head_local).dot(axis)
                if u<-.015:continue
                c=V()
                for b in J:
                    k=b.vector.normalized();t=max(0,min(b.length,(v.co-b.head_local).dot(k)));c+=(b.head_local+t*k)*inf.get(b.name,0)
                c/=a
                r=v.co-c;along=axis*r.dot(axis);r-=along
                if r.length>.08:continue
                across=K if d!='Thumb' else axis.cross(palm_up).normalized()
                ra=across*r.dot(across);rb=r-ra
                f=ease((u+.015)/.05)
                tip=ease((u-(J[2].head_local-J[0].head_local).dot(axis))/.03)
                shift+=a*(ra*(WIDE[d]-1)*f+rb*(THICK[d]-1)*f+axis*LONG[d]*tip);hit=True
            if hit:moves.append((v,v.co+shift))
    for v,co in moves:v.co=co
    bm.normal_update();bm.to_mesh(mesh.data);bm.free();mesh.data.update()
    return len(moves)

# The person's hand rig spec: rigid palm and finger segments, bending only at the joints, no finger pulling on its
# neighbour, the thumb's base keeping its volume. The imported weights were long smooth gradients (a segment's own
# bone reached 0.84 at most, the palm was 15% rigid, a finger's skin was pulled by the next finger), so every hand
# vertex is weighted again from where it sits on the hand:
#   - the digit it belongs to is the one whose bone chain it is nearest (webs a few mm from two chains are shared);
#   - along that chain it belongs to one segment, blended with the next only inside a joint zone around each pivot
#     (knuckle zone JOINT x the shorter segment's length; the thumb's base over a wider zone, its fleshy base);
#   - everything before the knuckles is the palm, all on the hand bone; skin shared with the forearm keeps the
#     forearm's share and gives the rest to the hand.
JOINT={'Index':.32,'Middle':.32,'Ring':.32,'Little':.32,'Thumb':.32}
KNUCKLE=.018
THENAR=.45
WEB=.004
def _closest(p,a,b):
    ab=b-a;t=max(0.0,min(1.0,(p-a).dot(ab)/max(1e-12,ab.length_squared)));return a+ab*t,t
def reweight(rig,mesh):
    def ss(e0,e1,x):
        t=max(0,min(1,(x-e0)/(e1-e0)));return t*t*(3-2*t)
    groups={g.name:g for g in mesh.vertex_groups}
    changed=0
    for side in ('Left','Right'):
        B=rig.data.bones
        names=[side+'Hand']+[side+d+str(j) for d in WIDE for j in (1,2,3)]
        for n in names:
            if n not in groups:groups[n]=mesh.vertex_groups.new(name=n)
        idx={groups[n].index:n for n in names}
        chains={}
        for d in WIDE:
            P=[B[side+d+str(j)].head_local.copy() for j in (1,2,3)]+[B[side+d+'3'].tail_local.copy()]
            L=[(P[k+1]-P[k]).length for k in range(3)]
            chains[d]=(P,L)
        for v in mesh.data.vertices:
            own=sum(e.weight for e in v.groups if e.group in idx)
            if own<.02:continue
            rest={e.group:e.weight for e in v.groups if e.group not in idx and e.weight>0}
            # Nearest chain points per digit, with arc length from the knuckle (negative before it).
            best=[]
            for d,(P,L) in chains.items():
                dmin=1e9;sbest=0;s0=0
                for k in range(3):
                    c,t=_closest(v.co,P[k],P[k+1])
                    if k==0:
                        ax=(P[1]-P[0]).normalized();tt=(v.co-P[0]).dot(ax)
                        if tt<0:c=P[0]+ax*tt;t=tt/L[0]
                    dist=(v.co-c).length
                    if dist<dmin:dmin,sbest=dist,s0+t*L[k]
                    s0+=L[k]
                best.append((dmin,d,sbest))
            best.sort()
            w={n:0.0 for n in names}
            def digit(d,s,share):
                P,L=chains[d]
                zone0=THENAR*L[0] if d=='Thumb' else KNUCKLE
                on=ss(-zone0,zone0 if d!='Thumb' else zone0*.4,s)
                w[side+'Hand']+=share*(1-on)
                j1=L[0];j2=L[0]+L[1];h1=JOINT[d]*min(L[0],L[1]);h2=JOINT[d]*min(L[1],L[2])
                b2=ss(j1-h1,j1+h1,s);b3=ss(j2-h2,j2+h2,s)
                w[side+d+'1']+=share*on*(1-b2);w[side+d+'2']+=share*on*(b2-b3);w[side+d+'3']+=share*on*b3
            (d1,n1,s1)=best[0];(d2,n2,s2)=best[1]
            if d2-d1<WEB and s1>0 and s2>0:
                a=.5+.5*(d2-d1)/WEB;digit(n1,s1,a);digit(n2,s2,1-a)
            else:digit(n1,s1,1.0)
            # Keep whatever the forearm held; the hand's share is what the hand group had.
            for g in list(v.groups):
                if g.group in idx:groups[idx[g.group]].remove([v.index])
            for n,a in w.items():
                if a*own>1e-4:groups[n].add([v.index],a*own,'REPLACE')
            changed+=1
    return changed

# The palm was twice as thick for its fingers as a hand's (12-15 cm through at the knuckles against fingers 18 cm long),
# so no fist could close without the fingers sinking into it. The palm's front half (the side the fingers fold to) is
# brought in toward the knuckle plane by PALM_FRONT, fading out toward the wrist and into the thumb's fleshy base and the
# fingers, so the back of the hand, the wrist and the thumb keep their shape.
PALM_FRONT=float(os.environ.get('PALM_FRONT','.5'))
def thin_palm(rig,mesh):
    def ss(e0,e1,x):
        t=max(0,min(1,(x-e0)/(e1-e0)));return t*t*(3-2*t)
    groups={g.index:g.name for g in mesh.vertex_groups}
    moved=0
    for side in ('Left','Right'):
        B=rig.data.bones;h=B[side+'Hand'].head_local
        m1=B[side+'Middle1'].head_local;F=(m1-h).normalized();Lp=(m1-h).length
        K=B[side+'Index1'].head_local-B[side+'Little1'].head_local;K=(K-K.dot(F)*F).normalized()
        N=K.cross(F).normalized()
        # Toward the palm: the right hand's palm faces +N, the left's -N (mirror).
        if side=='Left':N=-N
        for v in mesh.data.vertices:
            inf={groups[e.group]:e.weight for e in v.groups}
            wh=inf.get(side+'Hand',0)+sum(inf.get(side+d+str(j),0) for d in ('Index','Middle','Ring','Little') for j in (1,2,3))
            if wh<.3:continue
            thumb=sum(inf.get(side+'Thumb'+str(j),0) for j in (1,2,3))
            rel=v.co-h;f=rel.dot(F);n=rel.dot(N)
            if n<=0:continue
            # Full effect from a third of the way down the palm to the knuckles, fading out along the first finger
            # segments; none at the wrist.
            k=(1-PALM_FRONT)*min(1,wh)*(1-ss(.15,.45,thumb))*ss(.3*Lp,.6*Lp,f)*(1-ss(1.02*Lp,1.25*Lp,f))
            if k<=0:continue
            v.co-=N*(n*k);moved+=1
    return moved
