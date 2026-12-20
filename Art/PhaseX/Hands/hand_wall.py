"""The palm and every finger are hard walls (the person): measures how far each digit's skin goes into the palm or
into another digit for a hand style of fist_pose.py on the game body, and searches the fist for a shape with none.
  blender -b -P Art/PhaseX/Hands/hand_wall.py -- measure Fist Rest Loose ...
  blender -b -P Art/PhaseX/Hands/hand_wall.py -- search      (prints "WALL best ..." for STYLES['Fist'])
A point counts as inside only when it sits behind a face's middle (not past an open edge of the patch) by over 1 mm.
"""
import bpy,os,sys,random,importlib.util,numpy as np
from mathutils import Vector as V,Quaternion as Q
from mathutils.bvhtree import BVHTree
SIDE=os.environ.get('HAND_SIDE','Right')
here=os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.environ.get('FIST_BODY') or os.path.join(here,'../../../Assets/CharacterValidation/DungeonMotion.fbx'))
rig=[o for o in bpy.data.objects if o.type=='ARMATURE'][0];mesh=[o for o in bpy.data.objects if o.type=='MESH'][0]
spec=importlib.util.spec_from_file_location('pose',os.path.join(here,'fist_pose.py'));pose=importlib.util.module_from_spec(spec);spec.loader.exec_module(pose)
B=rig.data.bones
def apply(D):
    R={}
    def arm(b):
        if b.name not in R:R[b.name]=D.get(b.name,Q())@b.matrix_local.to_quaternion()
        return R[b.name]
    for pb in rig.pose.bones:
        b=pb.bone
        if not b.name.startswith(SIDE) or (b.name not in D and (not b.parent or b.parent.name not in D)):continue
        rest=b.matrix_local.to_quaternion();prest=b.parent.matrix_local.to_quaternion() if b.parent else Q()
        pb.rotation_mode='QUATERNION';pb.rotation_quaternion=(prest.inverted()@rest).inverted()@((arm(b.parent).inverted() if b.parent else Q())@arm(b))
    bpy.context.view_layer.update()
g={vg.index:vg.name for vg in mesh.vertex_groups}
W={}
for v in mesh.data.vertices:
    for e in v.groups:W.setdefault(g[e.group],{})[v.index]=e.weight
def ids(names,w):
    s=set()
    for n in names:s|={i for i,a in W.get(n,{}).items() if a>w}
    return s
DIG=('Thumb','Index','Middle','Ring','Little')
own={d:ids([SIDE+d+str(j) for j in (1,2,3)],.12) for d in DIG}
mine={d:sorted(ids([SIDE+d+'2',SIDE+d+'3'],.5)) for d in DIG}
def patch(s):return [p.vertices[:] for p in mesh.data.polygons if all(i in s for i in p.vertices)]
palm_all=ids([SIDE+'Hand'],.5)
targets={}
for d in DIG:
    t={'palm':patch(palm_all-own[d])}
    for e in DIG:
        if e!=d:t[e]=patch(ids([SIDE+e+str(j) for j in (1,2,3)],.5)-own[d])
    targets[d]=t
# Solid shapes, measured once on the bind: each finger segment (2 and 3, and the thumb's) is a capsule along its bone
# with the skin's radius, and the palm is the convex hull of the skin that moves only with the hand. A capsule into
# the palm hull, or two digits' capsules overlapping by more than TOL of their radii, is a hand going through itself.
TOL=float(os.environ.get('WALL_TOL','.25'))
def heads(name):pb=rig.pose.bones[name];return rig.matrix_world@pb.head,rig.matrix_world@pb.tail
bind_co=[mesh.matrix_world@v.co for v in mesh.data.vertices]
def segment_shape(d,j):
    a,b=heads(SIDE+d+str(j));ax=(b-a);L=ax.length;ax.normalize()
    vs=[bind_co[i] for i,w in W.get(SIDE+d+str(j),{}).items() if w>.5]
    rr=sorted(((v-a)-(v-a).dot(ax)*ax).length for v in vs);r=rr[len(rr)//2] if rr else .008
    if j==3 and vs:L=max(L,max((v-a).dot(ax) for v in vs)-r)
    return r,L
SHAPE={(d,j):segment_shape(d,j) for d in DIG for j in (1,2,3)}
# The first segment's skin runs into the palm and the webs, so its own median overstates it: use the next one's.
for d in DIG:SHAPE[(d,1)]=(min(SHAPE[(d,1)][0],SHAPE[(d,2)][0]),SHAPE[(d,1)][1])
hb=rig.pose.bones[SIDE+'Hand'];hinv=(rig.matrix_world@hb.matrix).inverted()
palm_local=[hinv@bind_co[i] for i,w in W.get(SIDE+'Hand',{}).items() if w>.85]
import numpy as _np
def hull_planes(pts):
    P=_np.array([tuple(p) for p in pts]);c=P.mean(0);planes=[]
    rng=_np.random.default_rng(1)
    for n in rng.normal(size=(400,3)):
        n/=_np.linalg.norm(n);planes.append((n,(P@n).max()))
    return planes
# The palm is its own skin: the faces that move only with the hand bone (weight over .99), in the hand's frame. A point
# is inside when the nearest palm face is straight behind it (not past an open edge of the patch) on its inner side.
# Depth is how far inside; negative is the gap outside.
_pv=[hinv@bind_co[i] for i in range(len(bind_co))]
_rigid={i for i,w in W.get(SIDE+'Hand',{}).items() if w>.99}
_pf=[p.vertices[:] for p in mesh.data.polygons if all(i in _rigid for i in p.vertices)]
PALM_TREE=BVHTree.FromPolygons(_pv,_pf)
def palm_depth(p_local):
    hit,n,_,d=PALM_TREE.find_nearest(p_local)
    if hit is None:return -1
    v=p_local-hit
    if v.dot(n)<0 and -v.dot(n)>.8*v.length:return d
    return -d
def capsule(d,j):
    a,b=heads(SIDE+d+str(j));r,L=SHAPE[(d,j)];ax=(b-a).normalized();return a,a+ax*L,r
def seg_dist(p1,q1,p2,q2):
    import mathutils.geometry as G
    best=1e9
    for t in [i/8 for i in range(9)]:
        x=p1.lerp(q1,t);y,f=G.intersect_point_line(x,p2,q2);f=min(1,max(0,f));best=min(best,(x-p2.lerp(q2,f)).length)
    for t in [i/8 for i in range(9)]:
        x=p2.lerp(q2,t);y,f=G.intersect_point_line(x,p1,q1);f=min(1,max(0,f));best=min(best,(x-p1.lerp(q1,f)).length)
    return best
def measure(D,detail=False):
    apply(D)
    hinv=(rig.matrix_world@rig.pose.bones[SIDE+'Hand'].matrix).inverted()
    total=0;worst=0;rep=[]
    caps={(d,j):capsule(d,j) for d in DIG for j in (1,2,3)}
    for d in DIG:
        for j in (2,3):
            a,b,r=caps[(d,j)]
            # Into the palm.
            deep=max(palm_depth(hinv@a.lerp(b,t)) for t in (.3,.5,.75,1))+r
            if deep>r*TOL*2:total+=1;worst=max(worst,deep);rep.append(f'{d}{j}>palm {deep*1000:.1f}mm')
            for e in DIG:
                if e<=d and (e,2) in caps and e!=d:pass
                if e==d:continue
                for k in (1,2,3):
                    if (d,j,e,k)<(e,k,d,j) or k==1:
                        a2,b2,r2=caps[(e,k)];over=r+r2-seg_dist(a,b,a2,b2)
                        if over>TOL*(r+r2):total+=1;worst=max(worst,over);rep.append(f'{d}{j}>{e}{k} {over*1000:.1f}mm')
    return total,worst,rep
if os.environ.get("WALL_SHAPES"):print("SHAPES",{k:(round(v[0]*1000,1),round(v[1]*1000,1)) for k,v in SHAPE.items()})
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['measure','Fist']
if args[0] in ('thumb','close','tip'):pass
elif args[0]=='measure':
    for s in args[1:]:
        t,w,r=measure(pose.table(B,s));print('WALL',s,t,'worst %.1fmm'%(w*1000),' | '.join(r))
else:
    name=args[1] if len(args)>1 else 'Fist'
    base=pose.STYLES[name]
    keys=('Index','Middle','Ring','Little')
    cur={k:list(base['flex'][k]) for k in keys};gat={k:base.get('gather',{}).get(k,0) for k in keys}
    amt=[base['thumb'][0]];th=[list(r) for r in base['thumb'][1]];start=sum(sum(cur[k]) for k in keys)
    def build():
        S=dict(base);S['flex']={k:pose.clamp_flex(tuple(cur[k])) for k in keys};S['gather']=dict(gat);S['thumb']=(amt[0],tuple(tuple(r) for r in th));pose.STYLES['W']=S;return pose.table(B,'W')
    # The game blends every hand toward the relaxed one: the half-way hand must hold to the walls too.
    relaxed=pose.table(B,'Rest')
    def both(D):
        a=measure(D);m=measure({k:D[k].slerp(relaxed.get(k,Q()),.5) for k in D})
        return a[0]+m[0],max(a[1],m[1]),a[2]+['half-way '+x for x in m[2]]
    # Keep the shape as near as the walls allow to the one designed: each degree of curl lost costs a little.
    def cost(m):return m[0]+m[1]*2000+abs(start-sum(sum(cur[k]) for k in keys))*.02+abs(amt[0]-base['thumb'][0])*.05/max(.02,abs(base['thumb'][0])/50)
    m=both(build());best=cost(m);print('WALL start',name,m[0],'%.1fmm'%(m[1]*1000),' | '.join(m[2]))
    random.seed(5)
    for it in range(int(os.environ.get('WALL_ITER','300'))):
        save=({k:list(v) for k,v in cur.items()},dict(gat),list(amt),[list(r) for r in th])
        r=random.random()
        if r<.12:amt[0]*=random.uniform(.8,1.1)
        elif r<.3:i,j=random.randrange(3),random.randrange(3);th[i][j]+=random.uniform(-.25,.25)
        else:
            k=random.choice(keys);j=random.randrange(4)
            if j<3:cur[k][j]=max(0,cur[k][j]+random.uniform(-14,8))
            else:gat[k]+=random.uniform(-5,5)
        m2=both(build());c=cost(m2)
        if c<best:best=c;m=m2;print('WALL better',it,m[0],'%.1fmm'%(m[1]*1000),flush=True)
        else:cur,gat,amt,th=save
    print('WALL best',name,'curl',{k:tuple(round(v) for v in cur[k]) for k in keys},'gather',{k:round(v,1) for k,v in gat.items()},'thumb %.3g'%amt[0],tuple(tuple(round(v,2) for v in r) for r in th),m[0],'%.1fmm'%(m[1]*1000),' | '.join(m[2]))
# Thumb search: blender -b -P hand_wall.py -- thumb <Style>. The thumb as an opposing digit: its three joints within
# THUMB_LIMIT, nothing into the palm or fingers (alone and half-way to the relaxed hand), and for a closed hand the
# thumb's last segment lying against the outside of the curled index and middle fingers' middle segments (a pinch for
# Pickup: against the index tip). Prints "THUMB best <style> (...)" in fist_pose's per-joint (swing, fold, roll) degrees.
if args[0]=='thumb':
    name=args[1];base=pose.STYLES[name];a0,t0=base['thumb']
    th=[[a0*t0[k][j] for k in range(3)] for j in range(3)]
    relaxed=pose.table(B,'Rest')
    def build():
        S=dict(base);S['thumb']=(1,tuple(tuple(th[j][k] for j in range(3)) for k in range(3)));pose.STYLES['W']=S;return pose.table(B,'W')
    def limits(D):
        T=[D[SIDE+'Thumb'+str(j)] for j in (1,2,3)];lim=pose.THUMB_LIMIT
        over=max(0,abs(__import__('math').degrees(T[0].angle))-lim[0])
        for j in (1,2):
            r=T[j-1].inverted()@T[j];over+=max(0,__import__('math').degrees(r.angle)-lim[j])
        return over
    grasp=name in ('Fist','Grip','Support','Carry','Loose')
    def contact(D):
        apply(D)
        a,b,r=capsule('Thumb',3)
        if name=='Pickup':
            a2,b2,r2=capsule('Index',3);return abs(seg_dist(a,b,a2,b2)-(r+r2))
        if not grasp:return 0
        g=[seg_dist(a,b,*capsule(f,2)[:2])-(r+capsule(f,2)[2]) for f in ('Index','Middle')]
        return abs(min(g))+.3*abs(max(g))
    start=[list(r) for r in th]
    def cost():
        D=build();m=measure(D);h=measure({k:D[k].slerp(relaxed.get(k,Q()),.5) for k in D})
        dev=sum(abs(th[j][k]-start[j][k]) for j in range(3) for k in range(3))
        return (m[0]+h[0])*5+(m[1]+h[1])*500+limits(D)*.5+contact(D)*400+dev*(.002 if grasp or name=='Pickup' else .02),m,h
    best,m,h=cost();print('THUMB start',name,'walls',m[0],h[0],flush=True)
    random.seed(7)
    for it in range(int(os.environ.get('WALL_ITER','600'))):
        save=[list(r) for r in th]
        j=random.randrange(3);k=random.randrange(3);th[j][k]+=random.uniform(-1,1)*(18 if it<300 else 7)
        if random.random()<.3:j=random.randrange(3);k=random.randrange(3);th[j][k]+=random.uniform(-1,1)*10
        c,m2,h2=cost()
        if c<best:best,m,h=c,m2,h2
        else:th=save
    D=build()
    print('THUMB best',name,tuple(tuple(round(th[j][k],1) for j in range(3)) for k in range(3)),'walls',m[0],h[0],'limit over %.1f'%limits(D),'contact %.1fmm'%(contact(D)*1000),' | '.join(m[2]+h[2]))
# Closing: blender -b -P hand_wall.py -- close <Style>. Each finger closes along its style's joint profile until it
# would go into the palm or another finger (thumb aside): prints how far (0..1) each can close, and for each the most
# the tip joint can bend with the knuckle and middle joint at the profile's full values.
if args[0]=='close':
    name=args[1];base=pose.STYLES[name]
    def walls_for(D,d):
        _,_,rep=measure(D);return [x for x in rep if x.startswith(d) and 'Thumb' not in x.split('>')[1]]
    out={}
    for d in ('Index','Middle','Ring','Little'):
        lo,hi=0.0,1.0
        for _ in range(9):
            c=(lo+hi)/2;S=dict(base);S['flex']=dict(base['flex']);S['flex'][d]=tuple(v*c for v in base['flex'][d]);pose.STYLES['W']=S
            if walls_for(pose.table(B,'W'),d):hi=c
            else:lo=c
        m,p,t=base['flex'][d];lo2,hi2=0.0,t
        for _ in range(8):
            x=(lo2+hi2)/2;S=dict(base);S['flex']=dict(base['flex']);S['flex'][d]=(m,p,x);pose.STYLES['W']=S
            if walls_for(pose.table(B,'W'),d):hi2=x
            else:lo2=x
        out[d]=(round(lo,3),round(lo2,1))
        print('CLOSE',name,d,'closes to %.2f of'%lo,base['flex'][d],'or tip joint %.0f with the others full'%lo2,flush=True)

# Tip hinge: blender -b -P hand_wall.py -- tip <Style> ...  The thumb's base and middle joint stay as the style has them;
# the tip joint closes only about its hinge (fist_pose.tip_hinge). For each flexion 0..80 prints the walls broken (alone
# and half-way to the relaxed hand), and for a grasp how far the tip's pad is from the fingers it rests on; then
# "TIP best <style> <degrees>": no walls first, then the pad resting on the fingers, then nearest the old tip's own flexion.
if args[0]=='tip':
    relaxed=pose.table(B,'Rest')
    for name in args[1:]:
        base=pose.STYLES[name];was,off=pose.tip_now(B,name,SIDE)
        grasp=name in ('Fist','Grip','Support','Carry','Loose')
        os.environ['HAND_TIP_OFF']='1';m0=measure(pose.table(B,name));del os.environ['HAND_TIP_OFF']
        rows=[]
        for flex in range(0,81,4):
            S=dict(base);S['tip']=flex;pose.STYLES['W']=S;D=pose.table(B,'W')
            m=measure(D);h=measure({k:D[k].slerp(relaxed.get(k,Q()),.5) for k in D})
            apply(D);a,b,r=capsule('Thumb',3);gap=0
            if name=='Pickup':
                a2,b2,r2=capsule('Index',3);gap=seg_dist(a,b,a2,b2)-(r+r2)
            elif grasp:
                gap=min(seg_dist(a,b,*capsule(f,2)[:2])-(r+capsule(f,2)[2]) for f in ('Index','Middle'))
            rows.append((flex,m[0]+h[0],max(m[1],h[1]),gap,m[2]+h[2]))
        for r in rows:print('TIP',name,'flex %2d walls %d worst %.1fmm pad gap %.1fmm'%(r[0],r[1],r[2]*1000,r[3]*1000),' | '.join(r[4]))
        want=max(0,min(80,was))
        best=min(rows,key=lambda r:(r[1],round(max(0,abs(r[3])-.002)*400) if (grasp or name=='Pickup') else 0,abs(r[0]-want)))
        print('TIP best',name,best[0],'(was %.0f closed, %.0f off the hinge; walls before %d, now %d; pad gap %.1fmm)'%(was,off,m0[0],best[1],best[3]*1000))
# Thumb search with a hinged tip: blender -b -P hand_wall.py -- thumbtip <Style>. As 'thumb', but the tip joint only
# closes about its hinge (one number, 0..80) while the base and middle joint are searched; the base is held closest to
# what the style has (it reads correctly: section 3 keeps it). Prints "THUMBTIP best <style> thumb (...) tip <deg>".
if args[0]=='thumbtip':
    import math
    name=args[1];base=pose.STYLES[name];a0,t0=base['thumb']
    th=[[a0*t0[k][j] for k in range(3)] for j in range(2)];tip=[max(0,min(80,pose.tip_now(B,name,SIDE)[0]))]
    relaxed=pose.table(B,'Rest')
    # TIP_MID=1: the middle joint is a hinge as well (one number, 0..65, carried by the base); only the base is searched freely.
    hinged=bool(os.environ.get('TIP_MID'));mid=[float(os.environ.get('TIP_MID_START','30'))]
    def build():
        S=dict(base);S['thumb']=(1,tuple(tuple(th[j][k] if j<2 else 0 for j in range(3)) for k in range(3)));S['tip']=tip[0]
        if hinged:S['mid']=mid[0]
        pose.STYLES['W']=S;return pose.table(B,'W')
    def limits(D):
        T=[D[SIDE+'Thumb'+str(j)] for j in (1,2,3)];lim=pose.THUMB_LIMIT
        over=max(0,abs(math.degrees(T[0].angle))-lim[0])
        r=T[0].inverted()@T[1];over+=max(0,math.degrees(r.angle)-lim[1])
        return over
    grasp=name in ('Fist','Grip','Support','Carry','Loose')
    def contact(D):
        apply(D)
        a,b,r=capsule('Thumb',3)
        if name=='Pickup':
            a2,b2,r2=capsule('Index',3);return abs(seg_dist(a,b,a2,b2)-(r+r2))
        if not grasp:return 0
        g=[seg_dist(a,b,*capsule(f,2)[:2])-(r+capsule(f,2)[2]) for f in ('Index','Middle')]
        return abs(min(g))+.3*abs(max(g))
    start=[list(r) for r in th]
    def cost():
        D=build();m=measure(D);h=measure({k:D[k].slerp(relaxed.get(k,Q()),.5) for k in D})
        dev=sum(abs(th[0][k]-start[0][k]) for k in range(3))*.03+sum(abs(th[1][k]-start[1][k]) for k in range(3))*.006
        return (m[0]+h[0])*5+(m[1]+h[1])*500+limits(D)*3+contact(D)*(400 if os.environ.get('TIP_CONTACT','1')=='1' else 0)+dev,m,h
    best,m,h=cost();print('THUMBTIP start',name,'cost %.2f walls'%best,m[0],h[0],flush=True)
    random.seed(int(os.environ.get('WALL_SEED','7')))
    for it in range(int(os.environ.get('WALL_ITER','700'))):
        save=([list(r) for r in th],tip[0],mid[0])
        r=random.random();k=18 if it<300 else 7
        if hinged and r>.65:mid[0]=max(0,min(65,mid[0]+random.uniform(-1,1)*k))
        elif r<.3:tip[0]=max(0,min(float(os.environ.get('TIP_MOST','80')),tip[0]+random.uniform(-1,1)*k))
        else:
            j=0 if hinged else 1 if random.random()<.7 or os.environ.get('TIP_BASE_FIXED') else 0;q=random.randrange(3)
            if hinged and os.environ.get('TIP_BASE_FIXED'):continue;th[j][q]+=random.uniform(-1,1)*(k if j else k*.5)
            if random.random()<.3:tip[0]=max(0,min(80,tip[0]+random.uniform(-1,1)*k*.5))
        c,m2,h2=cost()
        if c<best:best,m,h=c,m2,h2
        else:th,tip[0],mid[0]=save[0],save[1],save[2]
    D=build()
    if hinged:print('THUMBTIP mid hinge',name,'mid %.0f'%mid[0])
    print('THUMBTIP best',name,'thumb',tuple(tuple(round(th[j][k],1) if j<2 else 0 for j in range(3)) for k in range(3)),'tip %.0f'%tip[0],'walls',m[0],h[0],'limit over %.1f'%limits(D),'contact %.1fmm'%(contact(D)*1000),'base moved',[round(th[0][k]-start[0][k],1) for k in range(3)],'middle moved',[round(th[1][k]-start[1][k],1) for k in range(3)],' | '.join(m[2]+h[2]))
