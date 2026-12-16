# Progression spec Part VIII, section 39: the starter weapons, the Wooden Shield and arrows. Run:
#   blender -b --factory-startup -P starter_arms.py -- <output folder>
# Writes StarterArms.fbx, StarterArms.blend and review renders (Arms.png, one sheet; <Name>.png close-ups).
# Common iron and wood: used, plain, practical, no gilding or glow. True scale in metres.
# Conventions shared with every held item in the game (WeaponHold, MeleeContact): the weapon stands along +Z with the
# middle of the main grip at the origin and its edge or face toward +X; a grip is 15 to 19 mm in radius so the
# hand closes on it. The shield's board faces -Y with its handle at the origin.
import bpy as b,bmesh,os,sys,math,random
from mathutils import Vector as V,Quaternion as Q,Matrix
from math import sin,cos,pi,radians
b.ops.wm.read_factory_settings(use_empty=True)
out=os.path.abspath(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else os.path.join(os.path.dirname(os.path.abspath(__file__)),'Out')
os.makedirs(out,exist_ok=True)
sc=b.context.scene
rng=random.Random(7)

def mat(label,h,metal=0.,rough=.6):
    m=b.data.materials.new(label)
    c=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))
    m.diffuse_color=c+(1,);m.metallic=metal;m.roughness=rough
    m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF')
    if p:
        p.inputs['Base Color'].default_value=c+(1,);p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough
    return m
IRON=mat('StarterIron','8a8d92',.75,.42)      # worked iron, dulled
DARK=mat('StarterDarkIron','4d4f54',.6,.55)   # blackened fittings
OAK=mat('StarterOak','5c4128',0,.7)
ASH=mat('StarterAsh','8f7150',0,.65)
LEATHER=mat('StarterLeather','4a2f20',0,.75)
CORD=mat('StarterCord','a89a7c',0,.9)
PLANK=mat('StarterPlank','6e5034',0,.75)
STONE=mat('StarterStone','6f7f86',.1,.35)     # a dull, cloudy focus stone; no glow
BRONZE=mat('StarterBronze','86683f',.7,.5)    # used sparingly: a pilgrim's cheap cast fittings

parts=[]
def geo(verts,faces,m,smooth=True):
    me=b.data.meshes.new('p');me.from_pydata([V(v) for v in verts],[],faces);me.update()
    me.materials.append(m)
    for p in me.polygons:p.use_smooth=smooth
    o=b.data.objects.new('p',me);sc.collection.objects.link(o);parts.append(o);return o

def ring_faces(rings,n,cap0=True,cap1=True):
    f=[]
    for i in range(rings-1):
        for k in range(n):
            a=i*n+k;c=i*n+(k+1)%n
            f.append((a,c,c+n,a+n))
    if cap0:f.append(tuple(reversed(range(n))))
    if cap1:f.append(tuple(range((rings-1)*n,rings*n)))
    return f

# A turned part: stations of (z, radius) or (z, rx, ry), about an axis at (x, y) along +Z.
def rev(path,m,n=16,x=0.,y=0.,smooth=True,caps=True):
    verts=[]
    for s in path:
        z=s[0];rx=s[1];ry=s[2] if len(s)>2 else s[1]
        for k in range(n):
            t=2*pi*k/n;verts.append((x+rx*cos(t),y+ry*sin(t),z))
    return geo(verts,ring_faces(len(path),n,caps and path[0][1]>0,caps and path[-1][1]>0),m,smooth)

# A leather-wrapped grip: slight ridges where each turn overlaps the last.
def wrap(z0,z1,r,m=LEATHER,turns=None,n=16):
    turns=turns or max(3,int((z1-z0)/.017))
    path=[]
    for i in range(turns):
        a=z0+(z1-z0)*i/turns;c=z0+(z1-z0)*(i+1)/turns
        path+=[(a+.0005,r*.985),(a+(c-a)*.35,r*1.03),(c-.0005,r*.985)]
    return rev(path,m,n)

# A blade, stations along +Z: (z, half width toward +X, half width toward -X, half thickness[, fuller 0..1]).
# Double-edged: diamond section with a central fuller. Single-edged (back>0): a flat spine on the -X side.
# bend(z) offsets the blade toward +X (curved swords). Edges get a little uneven wear.
def blade(st,m=IRON,single=False,bend=None,wear=.04):
    verts=[]
    for s in st:
        z,w,l,t=s[:4];fu=s[4] if len(s)>4 else 0
        dx=bend(z) if bend else 0
        if w>.004:w*=1+rng.uniform(-wear,0)
        tf=t*(1-.45*fu)
        if not single:
            sec=[(w,0),(w*.5,t),(0,tf),(-l*.5,t),(-l,0),(-l*.5,-t),(0,-tf),(w*.5,-t)]
        else:
            sec=[(w,0),(w*.35,t),(-l*.3,tf),(-l,t*.85),(-l-t*.15,0),(-l,-t*.85),(-l*.3,-tf),(w*.35,-t)]
        verts+=[(x+dx,y,z) for x,y in sec]
    return geo(verts,ring_faces(len(st),8),m,False)

# A crossguard or bar along X through (0,y,z): stations (x, half height, half depth).
def bar(st,z,m=DARK,y=0.,n=8):
    verts=[]
    for x,h,d in st:
        for k in range(n):
            t=2*pi*k/n;verts.append((x,y+d*cos(t),z+h*sin(t)))
    return geo(verts,ring_faces(len(st),n),m)

def box(c,size,m,rot=None):
    x,y,z=c;w,d,h=size
    vs=[V((sx*w/2,sy*d/2,sz*h/2)) for sz in (-1,1) for sx,sy in ((-1,-1),(1,-1),(1,1),(-1,1))]
    if rot:vs=[rot@v for v in vs]
    return geo([(v.x+x,v.y+y,v.z+z) for v in vs],[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m,False)

# A flat plate cut from an outline in the XZ plane, thick at the eye and thin at the edge: thickness(x, z).
def plate(outline,thick,m=IRON):
    n=len(outline);verts=[]
    for x,z in outline:
        t=thick(x,z);verts+=[(x,t,z),(x,-t,z)]
    f=[(i*2,((i+1)%n)*2,((i+1)%n)*2+1,i*2+1) for i in range(n)]
    f.append(tuple(i*2 for i in reversed(range(n))));f.append(tuple(i*2+1 for i in range(n)))
    o=geo(verts,f,m,False)
    # Fill the faces as triangles so the taper shades evenly.
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]);bm.to_mesh(o.data);bm.free()
    return o

def rotz(o,a):
    for v in o.data.vertices:v.co=Q((0,0,1),a)@v.co
def move(o,d):
    for v in o.data.vertices:v.co+=V(d)

models=[];spec={}
def done(name,grip,bevel=.0012,note=''):
    b.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    b.context.view_layer.objects.active=parts[0]
    b.ops.object.join()
    o=b.context.object;parts.clear()
    o.name=name;o.data.name=name
    if bevel:
        md=o.modifiers.new('Edge','BEVEL');md.width=bevel;md.segments=2;md.limit_method='ANGLE';md.angle_limit=radians(40);md.harden_normals=True
    b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.remove_doubles(threshold=.00005)
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.uv.smart_project(angle_limit=radians(60),island_margin=.01)
    b.ops.object.mode_set(mode='OBJECT')
    try:b.ops.object.shade_smooth_by_angle(angle=radians(38),keep_sharp_edges=True)
    except Exception:pass
    models.append(o);spec[name]=dict(grip=grip,note=note)
    return o

# ---------------------------------------------------------------------------------------------------- swords
def pommel(z,r,m=DARK,kind='wheel'):
    if kind=='wheel':rev([(z-.012,r*.4),(z-.008,r*.85),(z,r),(z+.008,r*.85),(z+.012,r*.4)],m,16,0,0)
    elif kind=='pear':rev([(z-.03,0.002),(z-.026,r*.55),(z-.014,r),(z,r*.8),(z+.008,r*.45)],m,14)
    elif kind=='cap':rev([(z-.01,.002),(z-.008,r*.8),(z,r),(z+.006,r*.6)],m,12)
    for v in parts[-1].data.vertices:
        if kind=='wheel':v.co.y*=.55   # a flattened wheel

def sword(name,blade_len,grip_len,w,t,guard=.09,kind='wheel',fuller=.7,pom=.024,grip_r=.0165,tip=.12,base_w=None,note=''):
    base_w=base_w or w*1.08
    g0=-grip_len/2;g1=grip_len/2
    wrap(g0,g1,grip_r)
    rev([(g0-.004,grip_r*1.1),(g0,grip_r*1.15),(g0+.004,grip_r*1.05)],DARK,14)
    pommel(g0-.012-pom*.4,pom,DARK,kind)
    # Guard: a plain iron bar, a touch thicker at the middle, flattened ends.
    bar([(-guard,.007,.009),(-guard+.012,.009,.011),(0,.011,.016),(guard-.012,.009,.011),(guard,.007,.009)],g1+.011)
    rev([(g1+.002,.019),(g1+.02,.019)],DARK,10)
    z0=g1+.022;L=blade_len
    st=[(z0,base_w,base_w,t,0),(z0+.03,base_w*.99,base_w*.99,t,fuller),(z0+L*.5,w,w,t*.92,fuller),(z0+L*(1-tip*1.4),w*.92,w*.92,t*.8,fuller*.3),
        (z0+L*(1-tip*.6),w*.6,w*.6,t*.6,0),(z0+L,.0015,.0015,.0012,0)]
    blade(st)
    return done(name,(g0,g1),note=note)

sword('IronSword',.72,.1,.022,.0042,note='Arming sword: one hand, straight double edge')
sword('IronBroadsword',.76,.105,.03,.0048,guard=.1,kind='pear',fuller=.85,tip=.08,note='Broad blade, rounder point, heavier')
sword('IronLongsword',.9,.2,.023,.0045,guard=.11,kind='pear',pom=.026,note='Hand-and-a-half grip')
sword('IronShortsword',.5,.095,.024,.0045,guard=.075,kind='cap',fuller=.5,tip=.16,note='Short, stiff, a stabbing point')

# Greatsword: long two-hand grip, broad cross with short langets, a ricasso then a wide fullered blade.
g0,g1=-.16,.16
wrap(g0,g1,.0185);rev([(g0-.006,.021),(g0,.022),(g0+.006,.02)],DARK,14);pommel(g0-.03,.033,DARK,'pear')
bar([(-.17,.009,.011),(-.15,.011,.013),(0,.014,.02),(.15,.011,.013),(.17,.009,.011)],g1+.013)
box((0,0,g1+.04),(.03,.026,.04),DARK)
z0=g1+.03
blade([(z0,.032,.032,.0075,0),(z0+.1,.032,.032,.0075,0),(z0+.11,.04,.04,.0068,.8),(z0+.7,.038,.038,.0062,.8),(z0+1.02,.034,.034,.0055,.3),(z0+1.12,.02,.02,.004,0),(z0+1.2,.0015,.0015,.0012,0)])
done('IronGreatsword',(g0,g1),note='Two hands; ricasso above the cross')

# Katana: oval wrapped tsuka, a plain round iron tsuba, single edge with a gentle curve.
g0,g1=-.12,.12
rev([(g0,.0145,.012),(g1,.0155,.0125)],LEATHER,16)
for i in range(9):  # diamond wrap of cord
    z=g0+.01+i*(g1-g0-.02)/8;rev([(z-.006,.0152,.0128),(z,.0162,.0136),(z+.006,.0152,.0128)],CORD,16)
rev([(g0-.012,.0015),(g0-.01,.014,.0115),(g0,.0148,.0122)],DARK,16)
rev([(g1,.0165,.0135),(g1+.006,.0165,.0135)],DARK,16)
rev([(g1+.006,.035,.031),(g1+.012,.035,.031)],DARK,24)
rev([(g1+.012,.015,.011),(g1+.03,.0145,.0105)],DARK,14)
bend=lambda z:-.06*max(0,z-g1)**2
z0=g1+.03
blade([(z0,.014,.012,.0036),(z0+.3,.0135,.0115,.0034),(z0+.58,.012,.01,.003),(z0+.66,.009,.008,.0026),(z0+.7,.0015,.004,.0015)],single=True,bend=bend)
done('IronKatana',(g0,g1),note='Two-hand grip possible; single edge, curve toward the edge side')

# Scimitar: a short grip with a down-turned pommel, a short cross, a blade that widens toward a clipped point.
g0,g1=-.055,.055
wrap(g0,g1,.0155);rev([(g0-.004,.018),(g0,.0175)],DARK,12)
o=rev([(g0-.04,.002),(g0-.036,.012),(g0-.02,.017),(g0-.004,.014)],DARK,12);move(o,(-.006,0,0))
bar([(-.06,.008,.008),(0,.01,.012),(.06,.008,.008)],g1+.01)
bend=lambda z:-.16*max(0,z-g1)**2
z0=g1+.02
blade([(z0,.016,.01,.004),(z0+.3,.022,.009,.0038),(z0+.55,.028,.008,.0034),(z0+.64,.02,.007,.003),(z0+.7,.0015,.003,.0015)],single=True,bend=bend)
done('IronScimitar',(g0,g1),note='One hand; strong curve, widening toward the point')

# Sabre: a cavalry sabre with a simple knuckle bow from the guard to the pommel, a gently curved single edge.
g0,g1=-.055,.06
wrap(g0,g1,.0155);pommel(g0-.012,.019,DARK,'cap')
bar([(-.035,.006,.007),(0,.009,.011),(.05,.008,.008)],g1+.008)
pts=[];n=10
for i in range(n+1):
    a=i/n;pts.append(((.05+.012*sin(a*pi))*1.0,0,g1+.008-(g1-g0+.02)*a,.0045))
for (x0,_,z0_,r0),(x1,_,z1_,r1) in zip(pts,pts[1:]):
    seg=rev([(0,r0),(1,r1)],DARK,8)
    # aim the segment from p0 to p1
    p0=V((x0,0,z0_));p1=V((x1,0,z1_));d=p1-p0;q=V((0,0,1)).rotation_difference(d.normalized())
    for v in seg.data.vertices:v.co=p0+q@V((v.co.x,v.co.y,v.co.z*d.length))
bend=lambda z:-.07*max(0,z-g1)**2
z0=g1+.016
blade([(z0,.016,.006,.004,0),(z0+.4,.016,.006,.0036,.5),(z0+.68,.013,.005,.003,0),(z0+.75,.0015,.002,.0014,0)],single=True,bend=bend)
done('IronSabre',(g0,g1),note='One hand; knuckle bow on the edge side')

# Rapier: thin stiff blade of diamond section, wire grip, a cup of two rings and a knuckle bow, long quillons.
g0,g1=-.05,.05
rev([(g0,.0135),(0,.0148),(g1,.0135)],DARK,14)
for i in range(12):
    z=g0+.004+i*(g1-g0-.008)/11;rev([(z-.002,.014),(z,.0152),(z+.002,.014)],IRON,14)
pommel(g0-.018,.021,DARK,'pear')
bar([(-.11,.004,.004),(-.1,.006,.006),(0,.008,.009),(.1,.006,.006),(.11,.004,.004)],g1+.01)
for s in (1,-1):
    pts=[(s*.038*sin(a),.038*cos(a)*.0+0,g1+.02-.03*(1-cos(a))) for a in [i*pi/10 for i in range(11)]]
    for p0,p1 in zip(pts,pts[1:]):
        seg=rev([(0,.0035),(1,.0035)],DARK,6);p0=V(p0);p1=V(p1);d=p1-p0;q=V((0,0,1)).rotation_difference(d.normalized())
        for v in seg.data.vertices:v.co=p0+q@V((v.co.x,v.co.y,v.co.z*d.length))
# knuckle bow on the edge (+X) side
pts=[(.012+.045*sin(a*pi),0,g1+.01-(g1-g0+.02)*a) for a in [i/10 for i in range(11)]]
for p0,p1 in zip(pts,pts[1:]):
    seg=rev([(0,.004),(1,.004)],DARK,6);p0=V(p0);p1=V(p1);d=p1-p0;q=V((0,0,1)).rotation_difference(d.normalized())
    for v in seg.data.vertices:v.co=p0+q@V((v.co.x,v.co.y,v.co.z*d.length))
z0=g1+.02
blade([(z0,.011,.011,.0055),(z0+.06,.009,.009,.005),(z0+.5,.007,.007,.0042),(z0+.9,.004,.004,.0028),(z0+.97,.001,.001,.001)])
done('IronRapier',(g0,g1),note='One hand; thrusting blade, ring guard')

# Dagger: a short double-edged blade with a midrib, small cross, wooden grip with an iron cap.
g0,g1=-.045,.045
rev([(g0,.0145),(0,.0158),(g1,.0145)],OAK,14)
rev([(g0-.012,.002),(g0-.009,.015),(g0,.016)],DARK,14)
bar([(-.04,.006,.007),(0,.008,.011),(.04,.006,.007)],g1+.007)
z0=g1+.014
blade([(z0,.017,.017,.005),(z0+.05,.019,.019,.0048),(z0+.17,.011,.011,.0036),(z0+.23,.0012,.0012,.001)],wear=.02)
done('IronDagger',(g0,g1),bevel=.0008,note='One of a pair')

# ---------------------------------------------------------------------------------------------------- hafted
def haft(z0,z1,r,m=ASH,shoe=True,grips=()):
    rev([(z0,r*1.02),(z1,r*.96)],m,14)
    if shoe:rev([(z0-.03,.003),(z0-.024,r*.9),(z0-.006,r*1.12),(z0+.01,r*1.1)],DARK,14)
    for a,c in grips:wrap(a,c,r*1.07)

# Battleaxe: a long haft, one bearded blade, a small back spur, langets down the haft.
haft(-.3,.98,.017,grips=((-.13,.12),))
box((0,0,.82),(.042,.042,.13),DARK)
for s in (1,-1):box((0,s*.0175,.7),(.012,.003,.2),DARK)
plate([(.02,.88),(.1,.93),(.2,.95),(.25,.9),(.27,.82),(.26,.72),(.21,.62),(.15,.58),(.12,.64),(.08,.74),(.02,.76)],
      lambda x,z:.018 if x<.04 else (.01 if x<.12 else max(.0018,.01-(x-.12)*.07)))
plate([(-.02,.85),(-.1,.83),(-.13,.82),(-.1,.8),(-.02,.78)],lambda x,z:.012 if x>-.04 else .003,DARK)
rev([(.98,.017),(1.0,.02),(1.016,.004)],DARK,12)
done('IronBattleaxe',(-.13,.12),note='Long haft; bit toward +X')

# Greataxe: a longer haft and a broad crescent bit; heavier eye and a socket band.
haft(-.42,1.1,.019,grips=((-.16,.14),(.42,.56)))
box((0,0,.96),(.05,.05,.17),DARK)
plate([(.02,1.04),(.12,1.13),(.24,1.19),(.31,1.16),(.34,1.04),(.34,.92),(.31,.8),(.24,.74),(.12,.78),(.02,.88)],
      lambda x,z:.022 if x<.05 else (.012 if x<.16 else max(.002,.012-(x-.16)*.06)))
plate([(-.02,1.0),(-.07,.99),(-.09,.96),(-.07,.93),(-.02,.92)],lambda x,z:.016 if x>-.05 else .008,DARK)
rev([(1.1,.019),(1.12,.023),(1.14,.004)],DARK,12)
done('IronGreataxe',(-.16,.14),note='Two hands; second grip high on the haft')

# Warhammer: a long two-hand haft with langets, a square face, a back beak and a short top spike.
haft(-.3,.92,.018,grips=((-.14,.12),(.38,.5)))
for s in (1,-1):box((0,s*.0185,.78),(.012,.003,.22),DARK)
box((0,0,.97),(.11,.075,.1),DARK)
o=rev([(0,.044),(.03,.046),(.034,.042)],IRON,4);rotz(o,pi/4)
for v in o.data.vertices:v.co=V((.055+v.co.z,v.co.y,.97+v.co.x))
o=rev([(0,.034),(.03,.012),(.12,.002)],IRON,6)
for v in o.data.vertices:v.co=V((-.055-v.co.z,v.co.y,.97+v.co.x))
rev([(1.02,.016),(1.06,.012),(1.12,.0015)],IRON,6)
done('IronWarhammer',(-.14,.12),note='Two hands; face toward +X')

# Mace: an iron-shod wooden haft and a head of six plain flanges.
haft(-.2,.4,.0165,shoe=False,grips=((-.08,.08),))
rev([(-.2,.017),(-.215,.02),(-.23,.003)],DARK,12)
rev([(.36,.019),(.4,.022),(.53,.022),(.56,.012),(.575,.002)],DARK,12)
for k in range(6):
    a=k*pi/3
    o=plate([(0,.39),(.04,.42),(.055,.47),(.05,.53),(.02,.56),(0,.56)],lambda x,z:.0045 if x>.03 else .007,IRON)
    rotz(o,a)
done('IronMace',(-.08,.08),note='One hand')

# Spear: a long ash shaft, a leaf head with a midrib on a long socket, an iron butt.
haft(-.78,1.2,.0155,grips=((-.12,.12),(.42,.56)))
rev([(1.17,.017),(1.2,.0185),(1.31,.012)],DARK,12)
blade([(1.31,.012,.012,.011),(1.36,.04,.04,.008),(1.47,.034,.034,.0065),(1.58,.0015,.0015,.0015)])
done('IronSpear',(-.12,.12),note='Two hands, or one with the bearer\'s guard')

# Halberd: an axe blade, a back hook and a long top spike on a long haft with langets.
haft(-.62,1.36,.0165,grips=((-.14,.12),(.5,.64)))
for s in (1,-1):box((0,s*.017,1.22),(.012,.003,.26),DARK)
box((0,0,1.4),(.04,.036,.14),DARK)
plate([(.02,1.47),(.12,1.48),(.2,1.5),(.22,1.42),(.21,1.32),(.17,1.3),(.1,1.36),(.02,1.35)],
      lambda x,z:.014 if x<.04 else max(.002,.009-(x-.04)*.04))
plate([(-.02,1.44),(-.08,1.43),(-.15,1.47),(-.12,1.41),(-.02,1.37)],lambda x,z:.01 if x>-.05 else .004,DARK)
blade([(1.47,.012,.012,.008),(1.5,.016,.016,.0075),(1.7,.0015,.0015,.0015)])
done('IronHalberd',(-.14,.12),note='Two hands; long reach')

# Glaive: a long single-edged blade on a haft, a small back fluke.
haft(-.6,1.18,.0165,grips=((-.14,.12),(.46,.6)))
rev([(1.14,.0175),(1.18,.0195),(1.24,.017)],DARK,12)
bend=lambda z:-.3*max(0,z-1.4)**2
blade([(1.24,.016,.012,.0052),(1.4,.028,.012,.0048),(1.62,.03,.011,.0042),(1.72,.018,.01,.0036),(1.78,.0015,.004,.0015)],single=True,bend=bend)
plate([(-.012,1.3),(-.045,1.32),(-.05,1.29),(-.012,1.26)],lambda x,z:.004,IRON)
done('IronGlaive',(-.14,.12),note='Two hands; edge toward +X')

# ---------------------------------------------------------------------------------------------------- ranged and casting
# Wooden Bow: a plain self bow, shorter and lighter than a war longbow; the string is drawn in the game between
# the ends of the stave. Bowed toward +X, grip at the origin.
pts=[]
for i in range(-14,15):
    z=i/14*.78;s=abs(z)/.78
    pts.append((.085*(1-s*s)-.085,z,.0185-.009*s,.012-.005*s))
verts=[]
for x,z,rx,ry in pts:
    for k in range(10):
        t=2*pi*k/10;verts.append((x+rx*cos(t),ry*sin(t),z))
geo(verts,ring_faces(len(pts),10),ASH)
wrap(-.06,.06,.022,LEATHER)
for s in (1,-1):rev([(s*.78-.012,.008),(s*.78,.0085),(s*.78+.012,.006)],DARK,8,x=-.085)
done('WoodenBow',(-.06,.06),bevel=0,note='Left hand holds; string between the stave ends')

# Arrow: ash shaft, small iron bodkin, three cut feathers. Flies along +Z; the origin is its middle.
rev([(-.36,.0045),(.33,.0045)],ASH,8)
rev([(.33,.006),(.345,.0065),(.41,.0008)],DARK,6)
rev([(-.375,.005),(-.36,.006),(-.35,.005)],DARK,8)
for k in range(3):
    o=plate([(0,-.34),(.016,-.31),(.016,-.24),(0,-.22)],lambda x,z:.0006,CORD);move(o,(.004,0,0));rotz(o,k*2*pi/3)
done('IronArrow',(0,0),bevel=0,note='Six to a sheaf')

# Apprentice Staff: an oak staff, an iron ferrule, a knotted head where iron bands hold a dull grey-blue stone.
rev([(-.82,.015),(-.5,.019),(0,.02),(.5,.0185),(.86,.02),(.92,.026),(.96,.022)],OAK,12)
rev([(-.86,.003),(-.84,.013),(-.82,.0165),(-.78,.0165)],DARK,12)
wrap(-.1,.12,.022)
for z in (.9,.97):rev([(z-.005,.027),(z+.005,.027)],DARK,12)
for k in range(3):
    a=k*2*pi/3
    o=rev([(0,.008),(.1,.006),(.13,.003)],OAK,6)
    for v in o.data.vertices:v.co=V((v.co.x+cos(a)*.018*(1+v.co.z*6),v.co.y+sin(a)*.018*(1+v.co.z*6),.94+v.co.z))
rev([(1.0,.002),(1.012,.024),(1.035,.03),(1.06,.026),(1.08,.004)],STONE,14)
done('ApprenticeStaff',(-.1,.12),note='Two hands or one; catalyst')

# Pilgrim's Scepter: a short iron-shod rod with a cord grip and a plain disc head with a simple pierced sun.
rev([(-.14,.013),(.32,.012)],OAK,12)
rev([(-.17,.003),(-.155,.016),(-.14,.0155),(-.12,.014)],BRONZE,12)
wrap(-.07,.07,.0145,CORD)
rev([(.3,.014),(.33,.018),(.35,.012)],BRONZE,12)
o=rev([(0,.004),(.008,.05),(.014,.05),(.02,.004)],BRONZE,20)
for v in o.data.vertices:v.co=V((v.co.x,v.co.z-.01,.41+v.co.y))
for k in range(8):
    a=k*pi/4
    box((cos(a)*.064,0,.41+sin(a)*.064),(.026,.01,.009),BRONZE,Q((0,1,0),-a))
done('PilgrimsScepter',(-.07,.07),note='One hand; catalyst')

# Wooden Shield: a round board of planks, iron rim and boss, a hand grip across the back.
R=.27;planks=6
for i in range(planks):
    x0=-R+2*R*i/planks;x1=-R+2*R*(i+1)/planks;ol=[]
    for k in range(9):
        x=x0+(x1-x0)*k/8;ol.append((x,-math.sqrt(max(0,R*R-x*x))))
    for k in range(9):
        x=x1-(x1-x0)*k/8;ol.append((x,math.sqrt(max(0,R*R-x*x))))
    o=plate([(x*.995,z*.995) for x,z in ol],lambda x,z:.007,PLANK)
    for v in o.data.vertices:v.co=V((v.co.x,v.co.y-.06,v.co.z+rng.uniform(-.0004,.0004)))
o=rev([(-.012,R-.004),(-.012,R+.006),(.012,R+.006),(.012,R-.004),(-.012,R-.004)],DARK,48,caps=False)
for v in o.data.vertices:v.co=V((v.co.x,v.co.z-.06,v.co.y))
o=rev([(0,.075),(.012,.072),(.03,.055),(.042,.03),(.046,.0015)],IRON,20)
for v in o.data.vertices:v.co=V((v.co.x,-.067-v.co.z,v.co.y))
box((0,-.045,0),(.05,.03,.012),DARK);box((0,-.018,0),(.13,.012,.032),LEATHER)
for s in (1,-1):box((s*.12,-.04,0),(.03,.03,.04),DARK)
done('WoodenShield',(0,0),note='Board faces -Y; fist on the grip at the origin')

# ---------------------------------------------------------------------------------------------------- export and review
b.ops.object.select_all(action='SELECT')
b.ops.wm.save_as_mainfile(filepath=os.path.join(out,'StarterArms.blend'))
b.ops.export_scene.fbx(filepath=os.path.join(out,'StarterArms.fbx'),object_types={'MESH'},use_mesh_modifiers=True,bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE')
import json
for o in models:
    dg=b.context.evaluated_depsgraph_get();ev=o.evaluated_get(dg);me=ev.to_mesh()
    xs=[v.co.x for v in me.vertices];zs=[v.co.z for v in me.vertices];ys=[v.co.y for v in me.vertices]
    spec[o.name].update(tris=sum(len(p.vertices)-2 for p in me.polygons),z=(round(min(zs),3),round(max(zs),3)),x=(round(min(xs),3),round(max(xs),3)),y=(round(min(ys),3),round(max(ys),3)))
    ev.to_mesh_clear()
    print('STARTER',o.name,json.dumps(spec[o.name]))
json.dump(spec,open(os.path.join(out,'StarterArms.json'),'w'),indent=1)

# Review: every piece side by side, then close-ups of each.
sc.render.engine='BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in b.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_WORKBENCH'
w=b.data.worlds.new('W');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.16,.17,.19,1);w.node_tree.nodes['Background'].inputs[1].default_value=.8
sun=b.data.objects.new('Sun',b.data.lights.new('Sun','SUN'));sc.collection.objects.link(sun);sun.rotation_euler=(.8,.2,.6);sun.data.energy=3.5
fill=b.data.objects.new('Fill',b.data.lights.new('Fill','SUN'));sc.collection.objects.link(fill);fill.rotation_euler=(1.2,0,-2.4);fill.data.energy=1.2
cam=b.data.cameras.new('C');cam.type='ORTHO';co=b.data.objects.new('C',cam);sc.collection.objects.link(co);sc.camera=co
sc.render.film_transparent=False
for i,o in enumerate(models):o.location=(i*.38,0,0)
cam.ortho_scale=len(models)*.38+.2;co.location=(len(models)*.19-.19,-8,.55);co.rotation_euler=(pi/2,0,0)
sc.render.resolution_x=2600;sc.render.resolution_y=int(2600*2.3/cam.ortho_scale)
sc.render.filepath=os.path.join(out,'Arms.png');b.ops.render.render(write_still=True)
sc.render.resolution_x=sc.render.resolution_y=900
for i,o in enumerate(models):
    for other in models:other.hide_render=other is not o
    bb=[o.matrix_world@V(c) for c in o.bound_box];lo=V((min(v.x for v in bb),min(v.y for v in bb),min(v.z for v in bb)));hi=V((max(v.x for v in bb),max(v.y for v in bb),max(v.z for v in bb)))
    c=(lo+hi)/2;size=max(hi-lo)
    cam.ortho_scale=size*1.1
    d=V((.55,-1,.35)).normalized() if o.name!='WoodenShield' else V((.4,-1,.25)).normalized()
    co.location=c+d*5;co.rotation_euler=(-d).to_track_quat('-Z','Z').to_euler()
    sc.render.filepath=os.path.join(out,o.name+'.png');b.ops.render.render(write_still=True)
