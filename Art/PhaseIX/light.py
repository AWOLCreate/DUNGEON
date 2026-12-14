# Phase IX light sources: torch, lantern, glowstone. Built with the Phase III toolkit so they match the existing loot.
# blender -b -P Art/PhaseIX/light.py -- Loot
import os,sys
here=os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0,os.path.join(here,'..','PhaseIII'))
from forge import *
folder=os.path.join(here,'Light')
iron=mat('Iron','4a4a55')
pitch=mat('Pitch','1c1612')
cloth=mat('Wrap','8a6a45')
ember=mat('Flame','ffb347')
glass=mat('Pane','ffd98a')
shard=mat('Glow','7ff5e1')
cam=b.data.cameras.new('Icon')
c=b.data.objects.new('View',cam);sc.collection.objects.link(c);sc.camera=c;cam.type='ORTHO'
sc.render.resolution_x=sc.render.resolution_y=160
shown=[]
def item(tag,scale,view=(1,-2.45,1.55)):
    obj=join();parts.clear()
    obj.name=tag
    vs=obj.data.vertices
    low=V(min(v.co[i] for v in vs) for i in range(3));hi=V(max(v.co[i] for v in vs) for i in range(3))
    for v in vs:v.co=(v.co-(low+hi)/2)*scale/max(hi-low)
    select(obj)
    b.ops.export_scene.fbx(filepath=os.path.join(folder,tag+'.fbx'),use_selection=True,bake_anim=False)
    cam.ortho_scale=1.37*scale
    c.location=V(view)
    c.rotation_euler=(-c.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=os.path.join(folder,tag+'.png')
    b.ops.render.render(write_still=True)
    # A larger look for inspection.
    sc.render.resolution_x=sc.render.resolution_y=640
    for i,spot in enumerate([(1,-2.45,1.55),(-2.4,-1,.6),(.2,-.6,2.6)]):
        c.location=V(spot);c.rotation_euler=(-c.location).to_track_quat('-Z','Y').to_euler()
        sc.render.filepath=os.path.join(folder,'Review',f'{tag}_{i}.png')
        b.ops.render.render(write_still=True)
    sc.render.resolution_x=sc.render.resolution_y=160
    obj.hide_render=True
    obj.location.x=len(shown)*.5
    shown.append(obj)
    print('LIGHT',tag,len(obj.data.vertices),'verts',len(obj.data.polygons),'faces',[round(x,3) for x in obj.dimensions])
def lathe(m,*rings,n=12,x=0,y=0):
    tube([(x,y,z,r) for z,r in rings],m,n=n)
def box(p,d,m):
    x,y,z=p;a,cc,h=d
    vs=[(x+a*i,y+cc*j,z+h*k) for k in [-1,1] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Panel',vs,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m)

# --- Torch: a split ash stave, leather grip, iron collar, pitch-soaked wrapping. The flame itself is a game effect. ---
lathe(leather,(0,.030),(.02,.034),(.10,.033),(.42,.030),(.60,.034),(.74,.040),n=8)
for z in (.06,.11,.16,.21,.26):                       # grip binding
    lathe(coal,(z,.0365),(z+.022,.0365),n=8)
lathe(iron,(.70,.047),(.725,.052),(.76,.050),(.775,.044),n=10)           # collar
for i in range(4):                                     # collar tongues holding the head
    a=pi*i/2+.3
    box((cos(a)*.052,sin(a)*.052,.83),(.008,.008,.07),iron)
lathe(cloth,(.76,.050),(.80,.074),(.88,.082),(.96,.076),(1.02,.058),n=9)  # wrapping
for z,r in ((.815,.080),(.87,.087),(.925,.084),(.975,.073)):              # cord turns
    lathe(pitch,(z,r),(z+.018,r+.002),(z+.03,r-.004),n=9)
lathe(pitch,(1.0,.062),(1.05,.050),(1.085,.026),(1.10,.006),n=7)        # charred crown
item('Torch',.58)

# --- Lantern: iron frame, horn panes, hinged ring. ---
lathe(iron,(0,.20),(.03,.215),(.06,.20),(.075,.17),n=8)                  # foot
box((0,0,.09),(.155,.155,.015),iron)
for sx in (-1,1):
    for sy in (-1,1):
        box((sx*.14,sy*.14,.33),(.016,.016,.24),iron)                    # posts
box((0,0,.33),(.125,.125,.225),glass)                                     # panes (one lit volume)
for s in (-1,1):                                                          # cross bars over each pane
    box((s*.142,0,.33),(.006,.14,.012),iron)
    box((0,s*.142,.33),(.14,.006,.012),iron)
box((0,0,.575),(.17,.17,.018),iron)
lathe(iron,(.59,.19),(.66,.13),(.72,.07),(.75,.055),(.78,.062),n=8)       # hood
lathe(pitch,(.78,.045),(.80,.045),n=8)                                    # vent
ring=[]
for i in range(13):                                                       # carrying ring
    a=pi*i/12
    ring.append((cos(a)*.11,0,.80+sin(a)*.13,.011))
tube(ring,iron,n=6)
for s in (-1,1):ball((s*.11,0,.80),(.02,.02,.02),iron,n=6)
item('Lantern',.34)

# --- Glowstone: a rough crystal in a wire cage, to be thrown. ---
lathe(shard,(-.50,.02),(-.30,.24),(.05,.31),(.34,.22),(.55,.03),n=5)
ball((.17,.1,.12),(.13,.11,.2),shard,rot=.5,n=5)
ball((-.15,-.1,-.05),(.1,.12,.16),shard,rot=1.1,n=5)
for z,r in ((-.2,.285),(.2,.29)):
    lathe(iron,(z,r),(z+.035,r),n=5)
item('Glowstone',.10)
for obj in sc.objects:obj.hide_render=False
b.ops.wm.save_as_mainfile(filepath=os.path.join(folder,'Lights.blend'))
