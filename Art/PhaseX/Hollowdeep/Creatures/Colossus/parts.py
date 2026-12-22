# New parts of the Iron Colossus, modelled in the rest pose of IronColossus.blend: the hammer's striking face, the furnace's
# inside, and what carries his weight at the ankle. Each part knows its bone and what it is made of; forge.py paints them.
import bpy,math,random
import numpy as np
from mathutils import Vector,Matrix,noise
TAU=math.tau
# What a thing is made of: colour, metal, smoothness, rust kept, bright edges | soot, heat, grease, dust | scratches, grain, glow, stone
STUFF=dict(
 plate=((.25,.245,.24),1,.60,.25,1.0,(.12,0,0,0),(1.6,.8,0,0)),      # the struck face: hardened, worn bright
 ring=((.085,.085,.09),1,.45,.2,1.0,(.1,0,.05,0),(.5,.5,0,0)),     # forged retaining ring
 steel=((.13,.13,.135),1,.48,.25,.9,(.15,0,.15,0),(.4,.4,0,0)),
 bolt=((.045,.045,.052),1,.4,.15,.8,(.1,0,.2,0),(.1,.2,0,0)),
 chrome=((.55,.54,.52),1,.86,0,.2,(0,0,.35,0),(.25,0,0,0)),       # piston rods: polished, oily
 barrel=((.04,.043,.05),1,.55,.1,.9,(0,0,.55,.1),(.2,.3,0,0)),
 spring=((.10,.04,.028),1,.5,.3,.7,(0,0,.4,.15),(.2,.2,0,0)),      # oxide-red coils
 brass=((.42,.27,.09),1,.6,0,.7,(.2,0,.25,0),(.3,.2,0,0)),
 copper=((.40,.16,.08),1,.58,0,.6,(.25,.3,.1,0),(.2,.2,0,0)),
 iron=((.055,.052,.05),1,.3,.5,1.0,(.1,0,0,.75),(.9,1,0,0)),       # boots: beaten, dusty
 tread=((.075,.07,.065),1,.35,.5,1.2,(0,0,0,1.0),(1.2,1,0,0)),
 patch=((.17,.175,.18),1,.42,.5,.8,(.1,0,0,.3),(.6,.4,0,0)),       # a replacement: another steel altogether
 brick=((.15,.075,.045),0,.12,0,.35,(.55,0,0,0),(0,1.4,.10,1)),
 grate=((.03,.028,.028),1,.25,.2,.5,(.4,.75,0,0),(0,.8,.18,0)),
 coal=((.012,.011,.011),0,.32,0,.1,(0,0,0,0),(0,1.2,1,0)),
 slag=((.03,.015,.01),0,.5,0,0,(0,0,0,0),(0,0,1,0)))
class Kit:
    def __init__(s):s.v=[];s.f=[];s.bone=[];s.stuff=[];s.extra=[];s.slot=[];s.groups=[]
    def add(s,vs,fs,bone,stuff,slot='Forge',glow=None,heat=None,seed=0,size=1):
        o=len(s.v);s.v+= [Vector(v) for v in vs]
        for f in fs:s.f.append([i+o for i in f]);s.slot.append(slot);s.groups.append(size)
        s.bone+=[bone]*len(vs);s.stuff+=[stuff]*len(vs);s.extra+=[(glow,heat,seed)]*len(vs)
K=Kit()
def frame(at,z,x=None):
    z=Vector(z).normalized();x=Vector(x) if x else (Vector((1,0,0)) if abs(z.x)<.9 else Vector((0,1,0)))
    y=z.cross(x).normalized();x=y.cross(z).normalized();m=Matrix((x,y,z)).transposed().to_4x4();m.translation=Vector(at);return m
def lathe(m,profile,n,cap0=False,cap1=False,wob=None,a0=0,a1=TAU):
    full=a1-a0>TAU-.001;vs=[];fs=[];c=n if full else n+1
    for r,z in profile:
        for i in range(c):
            a=a0+(a1-a0)*i/n;p=Vector((r*math.cos(a),r*math.sin(a),z))
            if wob:p=wob(p,r,a)
            vs.append(m@p)
    for k in range(len(profile)-1):
        for i in range(n):
            j=(i+1)%c if full else i+1;fs.append([k*c+i,k*c+j,(k+1)*c+j,(k+1)*c+i])
    if cap0:fs.append(list(range(c))[::-1])
    if cap1:fs.append([(len(profile)-1)*c+i for i in range(c)])
    return vs,fs
def cyl(m,r,z0,z1,n=16,b=.015):
    b=min(b,r*.4,abs(z1-z0)*.4);return lathe(m,[(r-b,z0),(r,z0+b),(r,z1-b),(r-b,z1)],n,True,True)
def box(m,sx,sy,sz,b=.03,jit=0,rnd=random):
    # A chamfered block, 24 corners: three to each corner of the box.
    vs=[];ids={}
    for X in(-1,1):
        for Y in(-1,1):
            for Z in(-1,1):
                j=Vector([rnd.uniform(-jit,jit) for _ in range(3)])
                for ax in range(3):
                    p=Vector((X*sx/2,Y*sy/2,Z*sz/2));s=(X,Y,Z)
                    for o in range(3):
                        if o!=ax:p[o]-=s[o]*min(b,[sx,sy,sz][o]*.45)
                    ids[(X,Y,Z,ax)]=len(vs);vs.append(m@(p+j))
    fs=[]
    for ax in range(3):
        o,q=(ax+1)%3,(ax+2)%3
        for s in(-1,1):
            c=[]
            for a,b2 in((-1,-1),(1,-1),(1,1),(-1,1)):
                k=[0,0,0];k[ax]=s;k[o]=a;k[q]=b2;c.append(ids[(*k,ax)])
            fs.append(c if s>0 else c[::-1])
    for ax in range(3):            # edges along ax
        o,q=(ax+1)%3,(ax+2)%3
        for a in(-1,1):
            for b2 in(-1,1):
                def g(s,w):
                    k=[0,0,0];k[ax]=s;k[o]=a;k[q]=b2;return ids[(*k,w)]
                c=[g(-1,o),g(1,o),g(1,q),g(-1,q)];fs.append(c if a*b2<0 else c[::-1])
    for X in(-1,1):
        for Y in(-1,1):
            for Z in(-1,1):
                c=[ids[(X,Y,Z,i)] for i in range(3)];fs.append(c if X*Y*Z>0 else c[::-1])
    return vs,fs
def hexbolt(at,z,r,h,bone,stuff='bolt',washer=True,rot=0):
    m=frame(at,z)@Matrix.Rotation(rot,4,'Z')
    if washer:K.add(*lathe(m,[(r*1.35,0),(r*1.35,h*.22),(r*1.25,h*.3),(0.001+r*.9,h*.3)],14),bone,stuff)
    K.add(*lathe(m,[(r,0),(r,h*.82),(r*.86,h)],6,False,True),bone,stuff)
def pocketbolt(at,z,r,bone,ring='ring'):
    # A bolt sunk in a counterbored boss.
    m=frame(at,z);K.add(*lathe(m,[(r*1.75,-.02),(r*1.7,.035),(r*1.6,.045),(r*1.32,.045),(r*1.25,.035),(r*1.25,-.045),(0.001,-.045)],20),bone,ring)
    K.add(*lathe(m@Matrix.Rotation(random.random(),4,'Z'),[(r*.95,-.045),(r*.95,.0),(r*.8,.018)],6,False,True),bone,'bolt')
def tube(pts,r,bone,stuff,n=10,slot='Forge',**k):
    pts=[Vector(p) for p in pts];vs=[];fs=[];x=None
    for i,p in enumerate(pts):
        d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        m=frame(p,d,x);x=m.to_3x3().col[0].copy()
        vs+=[m@Vector((r*math.cos(TAU*j/n),r*math.sin(TAU*j/n),0)) for j in range(n)]
    for i in range(len(pts)-1):
        for j in range(n):fs.append([i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j])
    fs.append(list(range(n))[::-1]);fs.append([(len(pts)-1)*n+j for j in range(n)]);K.add(vs,fs,bone,stuff,slot,**k)
def curve(a,b,c,d,n=12):
    a,b,c,d=map(Vector,(a,b,c,d));return [(1-t)**3*a+3*(1-t)**2*t*b+3*(1-t)*t*t*c+t**3*d for t in [i/n for i in range(n+1)]]
def shell(cx,cy,prof,thick,a0,a1,n,bone,stuff,jag=0,seed=0):
    # A curved plate: profile [(radius,z)] bottom to top, swept from a0 to a1, with thickness and a rolled lip.
    rnd=random.Random(seed);m=Matrix.Translation((cx,cy,0));k=len(prof);vs=[];chip=[rnd.uniform(0,jag) for _ in range(n+1)]
    for side in(1,0):
        for j,(r,z) in enumerate(prof):
            for i in range(n+1):
                a=a0+(a1-a0)*i/n;q=r-(0 if side else thick)
                if side and (i in(0,n) or j in(0,k-1)):q-=thick*.3
                vs.append(m@Vector((q*math.cos(a),q*math.sin(a),z+(chip[i] if j==0 else 0))))
    fs=[];w=n+1
    for j in range(k-1):
        for i in range(n):
            a=j*w+i;fs.append([a,a+1,a+w+1,a+w]);b=k*w+a;fs.append([b,b+w,b+w+1,b+1])
    t=k*w
    for i in range(n):fs.append([i,t+i,t+i+1,i+1]);a=(k-1)*w+i;fs.append([a,a+1,t+a+1,t+a])
    for j in range(k-1):a=j*w;fs.append([a,a+w,t+a+w,t+a]);a=j*w+n;fs.append([a,t+a,t+a+w,a+w])
    K.add(vs,fs,bone,stuff)

# ---- The striking face ----
def hammer(T,A):
    rnd=random.Random(5);m=frame(T,A);dents=[]
    for _ in range(26):
        a=rnd.uniform(0,TAU);r=.86*math.sqrt(rnd.uniform(.02,1));dents.append((Vector((r*math.cos(a),r*math.sin(a),0)),rnd.uniform(.05,.19),rnd.uniform(.012,.045)))
    def beat(p,r,a):
        if p.z<.05:return p
        d=sum(h*max(0,1-((Vector((p.x,p.y,0))-c).length/w)**2)**2 for c,w,h in dents)
        q=p.copy();q.z-=d+.01*noise.noise(Vector((p.x*2.2,p.y*2.2,3)))
        if r>.80:q.z-=max(0,noise.noise(Vector((p.x*5,p.y*5,9))))*.05     # the rim has been hammered over
        return q
    # A thick plate with machined steps, close rings so that the dents are real; no vertex at the middle but a small flat.
    prof=[(.90,-.10),(.90,.02),(.885,.075),(.86,.10)]
    rr=.86
    while rr>.10:
        rr-=.034
        g=.012 if abs(rr-.62)<.018 or abs(rr-.36)<.018 else 0
        prof.append((max(rr,.075),.10+.03*(1-(rr/.86)**2)-g))
    n=72;vs,fs=lathe(m,prof,n,wob=beat);c=(len(prof)-1)*n
    # the middle: a grid of quads, not a fan
    inner=[c+i for i in range(n)]
    o=len(vs);k=n//4;R=prof[-1][0];z=prof[-1][1]
    grid={}
    for i in range(k+1):
        for j in range(k+1):
            u,v=2*i/k-1,2*j/k-1
            if i in(0,k) or j in(0,k):
                ang=math.atan2(v,u) if not(abs(u)==abs(v)) else math.atan2(v,u)
                # walk the square's edge at even steps
                if j==0:s=i
                elif i==k:s=k+j
                elif j==k:s=2*k+(k-i)
                else:s=3*k+(k-j)
                grid[(i,j)]=c+(s-k//2-k)%n if False else c+int(round((s+n*5/8)%n))%n
            else:
                x=u*math.sqrt(1-v*v/2)*R;y=v*math.sqrt(1-u*u/2)*R;grid[(i,j)]=len(vs);vs.append(m@beat(Vector((x,y,z)),0,0))
    for i in range(k):
        for j in range(k):fs.append([grid[(i,j)],grid[(i+1,j)],grid[(i+1,j+1)],grid[(i,j+1)]])
    K.add(vs,fs,'Hammer','plate',size=1.7);K.turned=(m.inverted(),.93)
    # The reinforced ring that holds it, with a step, a groove and sixteen sunk bolts; four of its clamps are keyed over it.
    K.add(*lathe(m,[(1.0,-.52),(1.045,-.48),(1.045,-.40),(1.01,-.385),(1.01,-.33),(1.09,-.30),(1.10,-.26),(1.10,-.03),(1.075,.01),(.935,.01),(.915,-.01),(.915,-.09)],96),'Hammer','ring',size=1.4)
    for i in range(16):
        a=TAU*i/16;r=1.005;pocketbolt(m@Vector((r*math.cos(a),r*math.sin(a),.012)),A,.036,'Hammer')
    for i in range(8):
        a=TAU*(i+.5)/8;q=m@Matrix.Rotation(a,4,'Z');K.add(*box(q@Matrix.Translation((1.12,0,-.17)),.09,.26,.36,.03),'Hammer','patch' if i==3 else 'steel',size=1.3)
        for z in(-.27,-.07):hexbolt(q@Vector((1.165,0,z)),(q.to_3x3()@Vector((1,0,0))),.036,.045,'Hammer')
    # Gussets that carry the blow from the ring into the drum's cage.
    for i in range(16):
        a=TAU*(i+.25)/16;q=m@Matrix.Rotation(a,4,'Z');K.add(*box(q@Matrix.Translation((.985,0,-.60)),.07,.05,.30,.015),'Hammer','steel')
    # Two swage bands and scorched collars about the burner's throat.
    for z,r in((-2.93,1.02),(-3.12,1.0)):K.add(*lathe(m,[(r-.07,z-.05),(r,z-.035),(r,z+.035),(r-.07,z+.05)],64),'Hammer','steel',heat=.85)

# ---- The furnace ----
def furnace():
    rnd=random.Random(11);bone='Core'
    # The lining: a half round of firebrick, laid course by course, some sprung, a few gone and the fire's own light behind.
    cx,cy,R=0,-.42,1.10;Z0,Z1=4.10,5.52;rows=9;h=(Z1-Z0)/rows
    K.add(*lathe(Matrix.Translation((cx,cy,0)),[(R+.20,Z1),(R+.20,Z0)],28,a0=-.28,a1=math.pi+.28),bone,'brick','Coals',glow=.9)
    for j in range(rows):
        n=15;off=(j%2)*.5
        for i in range(n+1):
            a=-.26+(math.pi+.52)*(i+off)/(n+.5)
            if rnd.random()<.045:continue
            q=Matrix.Translation((cx,cy,Z0+(j+.5)*h))@Matrix.Rotation(a,4,'Z')@Matrix.Translation((R+.10-rnd.uniform(-.012,.035),0,0))@Matrix.Rotation(rnd.uniform(-.03,.03),4,'X')
            K.add(*box(q,.15,(math.pi+.52)*R/(n+.5)-.022,h-.022,.018,.006,rnd),bone,'brick','Coals',glow=.03+.16*max(0,1-j/3.2),seed=rnd.random())
    # The sill the slag stands behind.
    pts=[(x,-1.33+.26*(x/1.06)**2) for x in [-1.10+2.2*i/20 for i in range(21)]];vs=[];fs=[]
    for x,y in pts:vs+=[(x,y-.05,4.02),(x,y-.05,4.175),(x,y-.02,4.20),(x,y+.05,4.20),(x,y+.07,4.10)]
    for i in range(20):
        for j in range(4):fs.append([i*5+j,(i+1)*5+j,(i+1)*5+j+1,i*5+j+1])
    K.add(vs,fs,bone,'grate','Coals',glow=.05)
    # Iron hoops that hold it, and the arch.
    for z in(4.62,5.16):K.add(*lathe(Matrix.Translation((cx,cy,z)),[(R+.02,-.045),(R-.03,-.03),(R-.03,.03),(R+.02,.045)],28,a0=-.28,a1=math.pi+.28),bone,'grate','Coals',glow=.05)
    # Floor: a trough of slag, the bars over it, and the bearer they lie on.
    K.add(*lathe(Matrix.Translation((cx,cy,4.13)),[(R+.12,0),(.75,.012),(.4,.018),(.001,.02)],28,a0=-.4,a1=math.pi+.4),bone,'slag','Slag')
    vs=[];nx=16;ny=5
    for j in range(ny+1):
        for i in range(nx+1):x=-1.06+2.12*i/nx;f=-1.30+.26*(x/1.06)**2;vs.append((x,f+(-.40-f)*j/ny,4.145))
    K.add(vs,[[j*(nx+1)+i,j*(nx+1)+i+1,(j+1)*(nx+1)+i+1,(j+1)*(nx+1)+i] for j in range(ny) for i in range(nx)],bone,'slag','Slag')
    for i in range(13):
        x=-1.02+2.04*i/12;f=-1.24+.24*(x/1.06)**2;e=min(.6,-.42+math.sqrt(max(.01,1.04**2-x*x)));sag=rnd.uniform(0,.03)
        q=Matrix.Translation((x,(f+e)/2,4.27-sag))@Matrix.Rotation(rnd.uniform(-.02,.02),4,'Z');K.add(*box(q,.058,e-f,.085,.014),bone,'grate','Coals',glow=.10)
    for y in(-.95,-.1):K.add(*box(Matrix.Translation((0,y,4.21)),2.0,.09,.07,.014),bone,'grate','Coals',glow=.14)
    # The fire bed: lumps of coal, small and glowing at the heart, large and black at the edges.
    import bmesh
    made=0
    for i in range(400):
        if made>=104:break
        x=rnd.uniform(-.98,.98);y=rnd.uniform(-1.05,.42)
        if y>-.42+math.sqrt(max(0,.96**2-x*x)):continue
        d=math.hypot(x/.95,(y+.3)/.7);top=.34*max(0,1-d*d);s=rnd.uniform(.075,.15)*(1+.35*d)
        z=4.36+(.10 if y>-.75 else 0)+rnd.uniform(0,1)*top+s*.35
        bm=bmesh.new();bmesh.ops.create_icosphere(bm,subdivisions=2 if s>.12 else 1,radius=s);sd=rnd.uniform(0,99)
        q=Matrix.Translation((x,y,z))@Matrix.Rotation(rnd.uniform(0,6),4,Vector((rnd.random(),rnd.random(),rnd.random()+.1)).normalized())@Matrix.Diagonal((rnd.uniform(.8,1.3),rnd.uniform(.7,1.1),rnd.uniform(.6,.95),1))
        vs=[]
        for v in bm.verts:
            p=v.co.normalized();c=max(abs(p.x)*1.05,abs(p.y),abs(p.z)*1.1,abs(p.x+p.y+p.z)*.66);vs.append(q@(p*s*(.62+.42/c*.72+.16*noise.noise(p*2.1+Vector((sd,0,0))))))
        bm.verts.index_update();fs=[[v.index for v in f.verts] for f in bm.faces];bm.free()
        K.add(vs,fs,bone,'coal','Coals',glow=max(.12,1.0-.8*d)*rnd.uniform(.45,1.1),seed=sd,size=1.25);made+=1
    # Slag that has run over the lip and set, and icicles of it under the arch.
    for i in range(7):
        x=rnd.uniform(-.85,.85);f=-1.31+.26*(x/1.06)**2;l=rnd.uniform(.08,.26);w=rnd.uniform(.035,.07)
        K.add(*lathe(frame((x,f-.02,4.20-l),(0,-.12,1)),[(.004,0),(w*.55,.05),(w*.4,l*.5),(w,l*.86),(w*.7,l)],8,True,True),bone,'coal','Coals',glow=.8,seed=i)
    # Working parts in the fire: the draught wheel on the back wall, the crank bar that shakes the grate, two burner pipes.
    c=Vector((0,.42,5.02));m=frame(c,(0,-1,0));r='FireWheel'
    K.add(*cyl(m,.13,-.05,.20,16,.03),r,'grate','Coals',glow=.05);K.add(*cyl(m,.06,.20,.26,8),r,'brass','Coals',glow=0)
    K.add(*lathe(m,[(.44,-.02),(.50,-.02),(.50,.06),(.44,.06),(.44,-.02)],32),r,'grate','Coals',glow=.05)
    for i in range(7):K.add(*box(m@Matrix.Rotation(TAU*i/7,4,'Z')@Matrix.Translation((.28,0,.02))@Matrix.Rotation(.6,4,'X'),.34,.15,.022,.008),r,'grate','Coals',glow=.06)
    for s in(-1,1):
        tube(curve((s*1.02,.10,5.50),(s*1.0,.05,5.2),(s*.98,-.1,4.95),(s*.74,-.25,4.72)),.062,bone,'copper',10,'Coals',glow=0,heat=.6)
        q=frame((s*.74,-.25,4.72),(-s*.75,-.35,-.6));K.add(*lathe(q,[(.075,-.06),(.095,-.04),(.095,.05),(.07,.13),(.05,.13),(.05,.02)],12),bone,'brass','Coals',glow=.25,heat=.9)
        # tooth racks at the mouth's sides, on which the doors' weight hangs
        for k in range(6):K.add(*box(Matrix.Translation((s*1.12,-1.02,4.42+k*.18)),.09,.12,.09,.015),bone,'steel','Coals',glow=0,heat=.7)

# ---- What carries him ----
STRUTS=[(-90-52,'spring'),(-90+52,'spring'),(20,'ram'),(160,'ram'),(90,'ram')]
def leg(side,seed):
    L='L' if side>0 else 'R';rnd=random.Random(seed);cx,cy=2.08*side,-.22;foot='Foot'+L;col='Collar'+L;c=Matrix.Translation((cx,cy,0))
    at=lambda a,r,z:Vector((cx+r*math.cos(a),cy+r*math.sin(a),z))
    A=math.radians
    # The sole: separate shoes round the rim, each worn and broken its own way, and bars beneath.
    n=18
    for i in range(n):
        a=TAU*(i+.5)/n;deg=(math.degrees(a)+360)%360
        if 62<deg<118:continue
        h=.33+rnd.uniform(-.03,.05);w=TAU*1.78/n-.07;q=c@Matrix.Rotation(a,4,'Z')@Matrix.Translation((1.71,0,h/2-.03))@Matrix.Rotation(rnd.uniform(-.02,.02),4,'X')
        K.add(*box(q,.30,w*rnd.uniform(.94,1),h,.045,.014,rnd),foot,'patch' if rnd.random()<.12 else 'tread')
        hexbolt(q@Vector((.15,0,.0)),q.to_3x3()@Vector((1,0,0)),.05,.05,foot)
    for y in range(-3,4):
        l=2*math.sqrt(max(.1,1.42**2-(y*.42)**2));K.add(*box(c@Matrix.Translation((0,y*.42,-.005)),l,.22,.07,.02,.008,rnd),foot,'tread')
    # Toe: three plates that ride over one another like a gauntlet's fingers.
    F=A(-90)
    for k,(r0,z0,r1,z1,half) in enumerate(((1.93,.34,1.86,.78,34),(1.84,.68,1.68,1.10,29),(1.66,1.00,1.42,1.42,23))):
        h=A(half);shell(cx,cy,[(r0+.03,z0),(r0+.03,z0+.07),(r0-.01,z0+.09),(r0*.5+r1*.5+.02,(z0+z1)/2+.03),(r1,z1)],.085,F-h,F+h,16,foot,'patch' if (side>0 and k==1) else 'iron',jag=.045,seed=seed+k)
        for t in(-.8,-.27,.27,.8):
            a=F+h*t;hexbolt(at(a,r0+.02,z0+.045),(math.cos(a),math.sin(a),0),.04,.045,foot)
    # Heel: a block that takes the landing first, its two cheeks, and the pin its ram stands on.
    H=A(90)
    shell(cx,cy,[(1.98,-.02),(2.0,.05),(1.98,.40),(1.86,.62)],.40,H-A(26),H+A(26),12,foot,'tread',jag=.02,seed=seed+9)
    for s in(-1,1):K.add(*box(c@Matrix.Translation((s*.24,1.76,.74)),.11,.42,.52,.04),foot,'steel')
    K.add(*cyl(frame((cx-.36,cy+1.80,.84),(1,0,0)),.085,0,.72,16,.02),foot,'chrome')
    # The ankle: a greased bearing on the boot, and above it a collar that slides on the shin and rides on the struts.
    K.add(*lathe(c,[(.86,1.86),(1.14,1.80),(1.20,1.84),(1.20,1.93),(1.13,1.97),(1.13,2.02),(1.02,2.05),(.86,2.05)],48),foot,'barrel',size=1.1)
    K.add(*lathe(c@Matrix.Translation((.02*side,-.05,0)),[(1.13,2.10),(1.30,2.12),(1.34,2.16),(1.34,2.40),(1.30,2.44),(1.13,2.46)],48),col,'steel',size=1.1)
    for i in range(12):a=TAU*(i+.5)/12;hexbolt(at(a,1.32,2.28),(math.cos(a),math.sin(a),0),.042,.05,col)
    bones=[('Collar'+L,'Shin'+L,(cx,cy,2.28),(cx,cy,2.6))]
    for i,(deg,kind) in enumerate(STRUTS):
        a=A(deg if side>0 else 180-deg);heel=deg==90
        top=at(a,1.47,2.30);bot=at(a,1.80,.84) if heel else at(a,1.66,1.10)
        T,B=f'Strut{L}{i}T',f'Strut{L}{i}B';d=(bot-top);l=d.length;d.normalize();o=(math.cos(a),math.sin(a),0);tan=(-math.sin(a),math.cos(a),0)
        bones+=[(T,col,tuple(top),tuple(top+d*.4)),(B,foot,tuple(bot),tuple(bot-d*.4))]
        # clevises
        for t in(-.115,.115):
            K.add(*box(frame(top+Vector(tan)*t-Vector(o)*.05,(0,0,1),o),.25,.06,.24,.025),col,'steel')
            if not heel:K.add(*box(frame(bot+Vector(tan)*t-Vector(o)*.06,(0,0,1),o),.30,.06,.24,.025),foot,'steel')
        for p,b in((top,col),(bot,foot)):
            if not(heel and b==foot):K.add(*cyl(frame(p-Vector(tan)*.18,tan),.05,0,.36,12,.012),b,'chrome')
        m=frame(top,d,o);u=frame(bot,-d,o)
        K.add(*cyl(frame(top-Vector(tan)*.08,tan),.10,0,.16,16,.02),T,'barrel');K.add(*cyl(frame(bot-Vector(tan)*.08,tan),.10,0,.16,16,.02),B,'barrel')
        if kind=='ram':
            R=.115 if not heel else .14
            K.add(*lathe(m,[(R*.7,.05),(R,.09),(R,l*.56),(R*1.14,l*.565),(R*1.14,l*.64),(R*.75,l*.66),(R*.62,l*.62)],20,True),T,'barrel')
            K.add(*lathe(m,[(R*1.16,l*.20),(R*1.16,l*.24)],20),T,'brass');K.add(*lathe(m,[(R*.98,l*.19),(R*1.12,l*.195),(R*1.12,l*.245),(R*.98,l*.25)],20),T,'brass')
            K.add(*lathe(u,[(R*.62,.05),(R*.62,l*.80)],16,True,True),B,'chrome')
            # its oil line, up under the collar
            p=m@Vector((R*.9,0,l*.16));tube(curve(p,p+Vector(o)*.16,top+Vector(o)*.12+Vector((0,0,.10)),top-Vector(o)*.06+Vector((0,0,.17))),.026,T,'copper',7)
        else:
            K.add(*lathe(m,[(.09,.05),(.09,l*.5)],16,True,True),T,'barrel');K.add(*lathe(u,[(.055,.05),(.055,l*.75)],12,True,True),B,'chrome')
            K.add(*lathe(m,[(.10,.10),(.185,.11),(.185,.15),(.10,.16)],20),T,'steel');K.add(*lathe(u,[(.10,.10),(.185,.11),(.185,.15),(.10,.16)],20),B,'steel')
            C=f'Coil{L}{i}';bones.append((C,T,tuple(top+d*.16),tuple(top+d*(l-.16))))
            turns=5.5;s=l-.34;K_n=int(turns*12);tube([m@Vector((.142*math.cos(TAU*turns*t/K_n),.142*math.sin(TAU*turns*t/K_n),.17+s*t/K_n)) for t in range(K_n+1)],.032,C,'spring',6)
    # One boot was mended: a plate that does not match, strapped on with a chain's worth of bolts. The other has lost a shoe's edge.
    if side<0:
        shell(cx,cy,[(1.74,.42),(1.72,.62),(1.62,.92),(1.56,1.08)],.05,A(176),A(214),8,foot,'patch',jag=.05,seed=3)
        for t in range(5):
            for z,r in((.47,1.74),(1.02,1.57)):a=A(179+t*8);hexbolt(at(a,r,z),(math.cos(a),math.sin(a),0),.032,.04,foot)
    return bones
def governor():
    # A steam governor behind his head: two weights that swing out as the pressure rises.
    p=Vector((0,.72,6.95));K.add(*lathe(Matrix.Translation(p),[(.16,-.35),(.16,.0),(.11,.03),(.06,.05),(.045,.62),(.07,.64),(.07,.72),(.02,.76)],16,True,True),'Chest','brass')
    for s,b in((-1,'WeightR'),(1,'WeightL')):
        h=p+Vector((0,0,.62));tube([h+Vector((s*.03,0,0)),h+Vector((s*.17,0,-.32))],.02,b,'steel',7);c=h+Vector((s*.19,0,-.37))
        K.add(*lathe(Matrix.Translation(c),[(.005,-.10),(.06,-.085),(.10,0),(.06,.085),(.005,.10)],14),b,'brass')
    return [('Governor','Chest',tuple(p),tuple(p+Vector((0,0,.5)))),('WeightL','Governor',tuple(p+Vector((.03,0,.62))),tuple(p+Vector((.17,0,.3)))),('WeightR','Governor',tuple(p+Vector((-.03,0,.62))),tuple(p+Vector((-.17,0,.3))))]
def everything(arm):
    B=arm.data.bones;T=B['HammerTip'].head_local;A=(T-B['HammerJet'].head_local).normalized()
    hammer(T,A);furnace();bones=[('FireWheel','Core',(0,.42,5.02),(0,.02,5.02))]
    bones+=leg(1,21)+leg(-1,47)+governor()
    return K,bones
