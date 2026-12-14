import os,sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from forge import *
folder=os.path.join(os.path.dirname(os.path.abspath(__file__)),'Loot')
ash=mat('Ash','999392')
jade=mat('Jade','288b83')
rift=mat('Rift','b550fa')
tin=mat('Tin','a4c7ce')
night=mat('Night','28283d')
bronze=mat('Bronze','b86937')
cam=b.data.cameras.new('Icon')
c=b.data.objects.new('View',cam);sc.collection.objects.link(c);sc.camera=c;cam.type='ORTHO'
sc.render.resolution_x=sc.render.resolution_y=160
def item(tag,scale):
    obj=join();parts.clear()
    obj.name=tag
    vs=obj.data.vertices
    low=V(min(v.co[i] for v in vs) for i in range(3));hi=V(max(v.co[i] for v in vs) for i in range(3))
    for v in vs:v.co=(v.co-(low+hi)/2)*scale/max(hi-low)
    select(obj)
    b.ops.export_scene.fbx(filepath=os.path.join(folder,tag+'.fbx'),use_selection=True,bake_anim=False)
    cam.ortho_scale=1.37*scale
    c.location=V((1,-2.45,1.55))
    c.rotation_euler=(-c.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=os.path.join(folder,tag+'.png')
    b.ops.render.render(write_still=True)
    obj.hide_render=True
    obj.location.x=len(b.data.meshes)*.18
def pointy(label,m,r,sweep,size,trim):
    path=[]
    for i in range(13):
        u=i/12
        path.append((sweep*u**2,0,1.55*u-(1.03 if label=='Horn' else .45)*u**3,max(.008,r*(1-u**1.35)*(1.1 if i%2==1 else 1))))
    tube(path,m,n=10)
    for i in ([0,2,4,6,8] if label=='Horn' else [1]):
        x,y,z,a=path[i]
        tube([(x,y,z,a*1.07),(x+.02,y,z+.062,a*1.035)],trim,n=10)
    item(label,size)
tube([(-.46,0,-.35,.19,.22),(-.31,0,-.12,.29,.29),(.09,0,.14,.245,.25),(.69,0,.46,.005)],skin)
tube([(-.37,-.233,-.25,.076),(-.21,-.262,-.075,.146,.152),(.135,-.197,.16,.132,.11),(.55,-.016,.38,.002)],rust)
ball((-.375,-.345,-.19),(.071,.067,.069),gold)
item('Ear',.197)
pointy('Crude',ivory,.338,.525,.162,bronze)
def scrap(z,m,width):
    pts=[(-.48,-.49),(-.32,-.43),(-.18,-.54),(.07,-.43),(.2,-.53),(.19,-.38),(.35,-.46),(.53,-.41),(.44,.26),(.58,.42),(.13,.38),(-.28,.5),(-.52,.33)]
    vs=[(x*width,y,z+t+.064*sin(8*x+4*y)) for t in [-.059,.059] for x,y in pts]
    l=len(pts)
    geo('edge',vs,[list(reversed(range(l))),list(range(l,l*2))]+[(j,(j+1)%l,l+(j+1)%l,l+j) for j in range(l)],m)
scrap(0,leather,1);scrap(.145,rust,.92)
item('Tattered',.35)
pointy('Hollow',ash,.273,.86,.284,ivory)
def roll(z,m,size=1):
    tube([(-.73,0,z,.181*size),(-.46,0,z,.224*size),(.034,0,z,.239*size),(.68,0,z,.208*size)],m)
    for x in [-.761,.701]:
        tube([(x,0,z,.152*size),(x+.012,0,z,.155*size)],coal)
        tube([(x-.006,0,z,.092*size),(x+.024,0,z,.093*size)],m)
    for x in [-.38,.3]:
        tube([(x,0,z,.24*size),(x+.08,0,z,.241*size)],sand)
sand=mat('Sand','cb995f')
roll(0,night)
for i in range(9):
    x=-.62+i*.15
    tube([(x,-.147,.015,.077),(x+.053,-.28,-.109-.054*(i%2),.005)],coal,n=5)
item('Beast',.412)
pointy('Claw',night,.24,1.16,.278,rift)
pointy('Horn',leather,.42,.984,.571,sand)
roll(.27,ash,1.28);roll(-.23,leather,1.26)
item('Thick',.526)
tube([(-.6,0,0,.224),(-.348,.04,0,.14),(0,.071,0,.126),(.48,0,0,.158),(.574,0,0,.226)],ivory)
for s in [-1,1]:
    for t in [-1,1]:ball((s*.575,0,t*.105),(.192,.214,.159),ivory,n=9)
item('Bone',.39)
def lathe(m,*rings,n=12):
    tube([(0,0,z,r) for z,r in rings],m,n=n)
lathe(leather,(0,.31),(.11,.46),(.38,.416),(.736,.167),(.944,.32))
lathe(gold,(.667,.227),(.758,.207))
for i in range(3):tube([(.34,-.32,.061*i,.17),(.34,-.32,.061*i+.056,.17)],gold)
item('Pouch',.238)
lathe(tin,(0,.31),(.06,.282),(.15,.09),(.42,.057),(.527,.216),(.735,.316),(.98,.344))
lathe(gold,(.9,.35),(.99,.358));lathe(coal,(.99,.316),(1,.314))
item('Goblet',.251)
def box(p,d,m):
    x,y,z=p;a,c,h=d
    vs=[(x+a*i,y+c*j,z+h*k) for k in [-1,1] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Panel',vs,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m)
box((0,0,0),(.42,.33,.08),jade)
box((0,0,.33),(.249,.177,.263),bronze)
ball((0,0,.757),(.344,.21,.326),jade,n=9)
for s in [-1,1]:
    ball((s*.128,-.173,.789),(.083,.042,.048),gold,n=7)
    ball((s*.269,-.114,.376),(.09,.108,.239),gold,n=7)
box((0,0,1.002),(.32,.181,.046),gold)
item('Idol',.314)
lathe(rift,(-.56,.024),(-.143,.312),(.276,.34),(.556,.05),n=6)
item('Gem',.146)
lathe(gold,(-.41,.32),(-.31,.35),(-.251,.215),(.216,.215),(.276,.335),(.34,.324),n=8)
lathe(jade,(-.24,.245),(.21,.245),n=8)
for i in range(8):
    a=pi*i/4
    ball((cos(a)*.241,sin(a)*.241,0),(.063,.062,.174),bronze,n=7)
ball((0,0,.33),(.211,.211,.209),rift,n=8)
item('Relic',.335)
box((0,0,.266),(.722,.42,.271),leather)
tube([(-.725,0,.54,.423,.271),(.725,0,.54,.423,.271)],rust,n=16)
for x in [-.57,.57]:
    tube([(x-.054,0,.541,.444,.297),(x+.054,0,.541,.444,.297)],bronze,n=16)
    box((x,0,.288),(.055,.444,.29),bronze)
    box((x,.431,.514),(.088,.058,.094),coal)
box((0,0,.519),(.735,.445,.04),bronze)
box((0,-.459,.477),(.112,.047,.109),gold)
ball((0,-.504,.477),(.029,.012,.044),coal)
item('Chest',1.18)
for obj in sc.objects:obj.hide_render=False
b.ops.wm.save_as_mainfile(filepath=os.path.join(folder,'Spoils.blend'))
