# Phase IX M11: what sets the six creature variants apart to the eye, and what is carved from them. Run:
#   blender -b --factory-startup -P variants.py -- <output folder>
# Writes VariantKit.fbx and VariantKit.blend. Every worn piece is modelled in its creature's own model space (the
# coordinates of Art/PhaseIII/forge.py, hound.py and brute.py: Z up, the creature faces -Y) and is named
# <Piece>__<Bone>; the game parents it to that bone as it stands. Carving materials are small and centred.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../PhaseIII/forge.py')).read(),'forge','exec'))
out=os.path.abspath(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else os.path.join(here,'Variants')
os.makedirs(out,exist_ok=True)
iron=mat('ArmIron','4a4d55')
rivet=mat('VarRivet','8b8f9a')
cloth=mat('VarCloth','7a1f1c')
strap=mat('VarStrap','3a2618')
bonewhite=mat('VarBone','d8cfb4')
glare=mat('VarEye','9fe8ff')
stone=mat('VarStone','5c6652')
lichen=mat('VarLichen','7d8a3a')
rune=mat('VarRune','b46bff')
pelt=mat('VarPelt','17141d')
vein=mat('VarVein','c9953f')
made=[]
def box(x,y,z,w,d,h,m,tilt=0,rot=0,lean=0):
    q=Q((0,0,1),rot)@Q((0,1,0),tilt)@Q((1,0,0),lean)
    verts=[V((x,y,z))+q@V((a*w*.5,c*d*.5,e*h*.5)) for e in (-1,1) for a,c in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Cut',verts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m)
def spike(p,d,length,r,m,n=6):
    axis=V(d).normalized();x=axis.orthogonal().normalized();y=axis.cross(x)
    verts=[V(p)+x*r*cos(k*2*pi/n)+y*r*sin(k*2*pi/n) for k in range(n)]+[V(p)+axis*length]
    return geo('Spike',verts,[(k,(k+1)%n,n) for k in range(n)]+[list(reversed(range(n)))],m)
def done(label,bevel=.004):
    o=join();parts.clear();o.name=label;o.data.name=label
    if bevel:
        mod=o.modifiers.new('Hewn','BEVEL');mod.width=bevel;mod.segments=1;mod.use_clamp_overlap=False
    b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.uv.cube_project(cube_size=2)
    b.ops.object.mode_set(mode='OBJECT')
    made.append(o)

# --- Armored Scavenger: a dented pot helm with a nasal, a breastplate of scavenged plate, two mismatched pauldrons ---
tube([(0,-.15,1.16,.25,.215),(0,-.15,1.26,.24,.205),(0,-.15,1.335,.17,.15),(0,-.15,1.385,.03,.03)],iron,'',12)
tube([(0,-.15,1.15,.262,.227),(0,-.15,1.175,.262,.227)],rivet,'',12)
box(0,-.372,1.11,.05,.024,.2,iron)
for s in (-1,1):box(s*.235,-.16,1.09,.03,.16,.14,iron)
done('ScavHelm__Head')
tube([(0,.035,.66,.2,.17),(0,.025,.78,.245,.185),(0,.0,.93,.262,.19),(0,-.02,1.0,.18,.155)],iron,'',12)
box(0,-.19,.84,.2,.02,.22,rivet,0,0,.12)
for s in (-1,1):
    box(s*.12,-.185,.72,.05,.03,.05,rivet)
    box(s*.13,.045,.99,.07,.36,.03,strap)
done('ScavPlate__Chest')
ball((.3,0,.97),(.13,.12,.09),iron);box(.3,0,1.05,.04,.04,.04,rivet)
done('ScavPauldronL__ArmL')
ball((-.3,0,.96),(.11,.13,.08),rivet);spike((-.34,0,1.02),(-.5,0,1),.1,.03,iron)
done('ScavPauldronR__ArmR')

# --- Scavenger Trickster: a pointed red hood thrown back off the face, a mantle, a bandolier of little knives ---
tube([(0,-.09,1.08,.255,.21),(0,-.08,1.22,.25,.215),(0,-.04,1.34,.17,.15),(0,.08,1.42,.07,.06),(0,.2,1.4,.01,.01)],cloth,'',12)
done('TrickHood__Head')
tube([(0,.02,.88,.275,.2),(0,.0,.96,.25,.19),(0,-.03,1.03,.16,.14)],cloth,'',12)
box(0,-.17,.78,.42,.03,.05,strap,.62)
for k in range(3):
    spike((-.1+k*.1,-.2,.86-k*.075),(0,-.2,-1),.11,.014,rivet,4)
done('TrickMantle__Chest')

# --- Alpha Hollow Hound: a mane of bone spurs down the withers and spine, a brow crest ---
for y,z,l in [(-.42,.84,.2),(-.33,.82,.24),(-.23,.8,.22),(-.13,.78,.18)]:
    spike((0,y,z-.06),(0,.35,1),l,.04,bonewhite)
    for s in (-1,1):spike((s*.07,y+.03,z-.09),(s*.5,.3,1),l*.6,.028,bonewhite)
done('AlphaMane__Withers')
for y,z,l in [(-.02,.76,.16),(.1,.74,.14),(.22,.72,.11)]:
    spike((0,y,z-.06),(0,.4,1),l,.035,bonewhite)
done('AlphaRidge__Spine')
for s in (-1,1):spike((s*.07,-.55,.78),(s*.3,.2,1),.11,.026,bonewhite)
done('AlphaCrest__Skull')

# --- Shadow Hound: two cold eyes that never fade ---
for s in (-1,1):ball((s*.062,-.655,.705),(.024,.02,.02),glare,n=8)
done('ShadowEyes__Skull',0)

# --- Ancient Grave Brute: cairns of lichened stone grown on the shoulders, a broken crown, slabs down the back ---
for s,k in [(1,'L'),(-1,'R')]:
    box(s*.66,.04,2.26,.42,.4,.3,stone,s*.25,.2)
    box(s*.74,.0,2.46,.26,.26,.2,stone,s*.4,-.3)
    box(s*.56,.14,2.47,.16,.18,.16,lichen,.2,.5)
    box(s*.8,-.12,2.32,.14,.12,.1,lichen,.1,.3)
    done('AncientCairn'+k+'__Arm'+k)
for x,y,l in [(.22,-.3,.3),(-.2,-.34,.2),(.1,-.12,.34),(-.16,-.1,.26),(0,-.46,.16)]:
    spike((x,y,2.64),(x*.6,y*.2+.1,1),l,.07,stone,5)
done('AncientCrown__Head')
box(0,.4,1.95,.34,.16,.32,stone,0,0,.2);box(0,.37,1.6,.28,.14,.26,stone,0,.2,.1);box(.1,.43,2.12,.14,.1,.12,lichen)
done('AncientSpine__Chest')

# --- Cursed Grave Brute: shards of violet rune-glass driven through the back and shoulders, a brand on the brow ---
for p,d,l in [((.3,.3,2.08),(.3,.8,.7),.5),((-.26,.32,1.94),(-.3,.9,.4),.42),((0,.34,1.7),(0,1,.1),.36),((.52,.1,2.3),(.5,.3,1),.46),((-.56,.12,2.26),(-.6,.2,1),.38),((.1,.34,2.2),(.1,.7,1),.3)]:
    spike(p,d,l,.075,rune,4)
done('CursedShards__Chest',0)
box(0,-.63,2.45,.16,.03,.05,rune);box(0,-.63,2.45,.05,.03,.2,rune);box(0,-.628,2.52,.1,.03,.04,rune,0,0,0)
done('CursedBrand__Head',0)

# --- Carving materials -------------------------------------------------------------------------------------------
spike((0,0,-.02),(.25,0,1),.16,.03,bonewhite,6);tube([(0,0,-.05,.034,.034),(0,0,-.02,.03,.03)],vein,'',6)
done('AlphaFang',.002)
tube([(-.14,0,0,.07,.07),(.14,0,0,.07,.07)],pelt,'',10);tube([(-.06,0,0,.076,.076),(-.03,0,0,.076,.076)],strap,'',10);tube([(.04,0,0,.076,.076),(.07,0,0,.076,.076)],strap,'',10)
done('ShadowPelt',.003)
ball((0,0,0),(.09,.075,.07),stone,n=6);box(.02,0,.03,.19,.012,.012,vein,.5,.4);box(-.02,0,-.02,.012,.16,.012,vein,.3,.2);ball((.05,.03,.045),(.03,.03,.02),lichen,n=6)
done('Heartstone',.003)
tube([(-.13,0,0,.022,.022),(.13,0,0,.022,.022)],bonewhite,'',6);ball((-.14,0,0),(.04,.035,.035),bonewhite,n=6);ball((.14,0,0),(.04,.035,.035),bonewhite,n=6);tube([(-.05,0,0,.028,.028),(.05,0,0,.028,.028)],rune,'',6)
done('CursedMarrow',.002)
box(0,0,0,.22,.16,.016,iron,.08);box(.06,.03,.012,.03,.03,.012,rivet);box(-.07,-.04,.012,.03,.03,.012,rivet);box(.02,-.02,-.004,.1,.012,.03,rivet,0,.6)
done('ScrapPlate',.003)
ball((0,0,0),(.035,.035,.035),vein,n=8);tube([(0,0,.03,.006,.006),(0,0,.12,.006,.006)],strap,'',5);box(0,0,-.07,.05,.012,.09,cloth);ball((0,0,.13),(.016,.016,.016),bonewhite,n=6)
done('TrickCharm',.002)

b.ops.object.select_all(action='SELECT')
b.ops.wm.save_as_mainfile(filepath=out+'/VariantKit.blend')
b.ops.export_scene.fbx(filepath=out+'/VariantKit.fbx',object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
for o in made:
    bb=[o.matrix_world@V(c) for c in o.bound_box]
    print('VARIANT',o.name,'x %.2f..%.2f y %.2f..%.2f z %.2f..%.2f'%(min(v.x for v in bb),max(v.x for v in bb),min(v.y for v in bb),max(v.y for v in bb),min(v.z for v in bb),max(v.z for v in bb)),len(o.data.polygons),'faces')
