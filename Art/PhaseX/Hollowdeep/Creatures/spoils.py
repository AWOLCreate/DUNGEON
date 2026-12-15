# Phase X creature spoils (physical loot and carving rewards). Run from the project root:
#   blender -b --factory-startup -P Art/PhaseX/Hollowdeep/Creatures/spoils.py -- Art/PhaseX/Hollowdeep/Creatures/Spoils
# Writes CreatureSpoils.blend and .fbx into that folder. Each object is one item, resting on its base at the origin.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../../../PhaseIII/forge.py')).read(),'forge','exec'))
out=os.path.abspath(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else os.path.join(here,'Spoils')
os.makedirs(out,exist_ok=True)
slab=mat('Slab','2c2d35');hide=mat('Basalt','4c4852');quartz=mat('Quartz','7fe0d6');gland=mat('Gland','62ffe9');nail=mat('Horn','3a3530')
models=[]
def done(label):
    o=join();parts.clear();o.name=label;o.data.name=label
    b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False);b.ops.uv.smart_project(island_margin=.01)
    b.ops.object.mode_set(mode='OBJECT')
    for p in o.data.polygons:p.use_smooth=True
    o.location=(len(models)*.6,0,0);models.append(o)
# Crystalback Scale: a thick curved slab, darker at the rim.
ball((0,0,.03),(.15,.11,.03),slab)
ball((0,0,.045),(.12,.085,.025),hide)
done('CrystalbackScale')
# Crystalback Horn: the crystal horn snapped at its root collar.
tube([(0,0,.0,.06),(0,.03,.12,.045),(0,.08,.24,.025),(0,.12,.32,.003)],quartz,'',8)
tube([(0,0,-.01,.075),(0,0,.04,.07)],nail,'',10)
done('CrystalbackHorn')
# Crystal Fragment: a short cluster of three points.
for dx,dy,h,lean in [(0,0,.16,0),(.04,.02,.1,22),(-.035,-.02,.09,-20)]:
    tx=dx+math.sin(math.radians(lean))*h
    tube([(dx,dy,0,.03),(tx,dy,h*.6,.024),(tx*1.1,dy,h,.002)],quartz,'',6)
done('CrystalFragment')
# Resonant Core: the throat gland, a glowing lens in a stone cup.
ball((0,0,.06),(.07,.07,.06),gland)
tube([(0,0,0,.085),(0,0,.045,.08),(0,0,.06,.06)],slab,'',12)
done('ResonantCore')
pale=mat('Pallor','d8cfc4');membrane=mat('Membrane','c97c86');claw=mat('Nail','4a4038')
# Burrower Claw: one hooked digging claw on a knuckle of pale hide.
ball((0,0,.03),(.04,.05,.03),pale)
tube([(0,.02,.03,.025),(0,.1,.05,.02),(0,.17,.03,.012),(0,.2,-.0,.002)],claw,'',8)
done('BurrowerClaw')
# Burrower Hide: a folded pale pelt.
ball((0,0,.025),(.17,.13,.025),pale)
ball((.03,.02,.05),(.12,.09,.018),pale)
done('BurrowerHide')
# Sensory Frill: the thin pink fan it reads the ground with.
for i in range(5):
    a=math.radians(-40+20*i)
    tube([(0,0,.01,.012),(.14*math.cos(a),.14*math.sin(a),.02,.01),(.2*math.cos(a),.2*math.sin(a),.012,.002)],membrane,'',5)
ball((.06,0,.015),(.07,.1,.008),membrane)
done('SensoryFrill')
ironm=mat('Iron','4a4f55');brassm=mat('Fitting','b08a3c');firem=mat('Furnace','ff6a1a');sootm=mat('Soot','1d1a18')
# Sentinel Plate: a curved riveted slab of old iron.
ball((0,0,.04),(.2,.16,.04),ironm)
for x,y in [(-.14,-.1),(.14,-.1),(-.14,.1),(.14,.1)]:ball((x,y,.075),(.015,.015,.012),brassm)
done('SentinelPlate')
# Furnace Core: a soot-black cage around a coal that never cools.
ball((0,0,.07),(.06,.06,.06),firem)
for a in range(6):
    r=math.radians(a*60)
    tube([(math.cos(r)*.075,math.sin(r)*.075,0,.008),(math.cos(r)*.085,math.sin(r)*.085,.07,.008),(math.cos(r)*.075,math.sin(r)*.075,.14,.008)],sootm,'',5)
done('FurnaceCore')
# Brass Fittings: a little heap of bolts and collars.
for i,(x,y) in enumerate([(-.04,0),(.03,.03),(.04,-.03),(0,.05)]):
    tube([(x,y,.0,.015),(x,y,.04,.015)],brassm,'',8);ball((x,y,.045),(.024,.024,.008),brassm)
done('BrassFittings')
plm=mat('Mineral','262a33');amb=mat('Amber','e0a040');lamp=mat('Lamp','5ff2d8');fangm=mat('Fang','d9ccb0')
# Deepcrawler Carapace: one dark mineral back plate with its two spines and amber glint.
ball((0,0,.04),(.2,.17,.05),plm)
for s in (-1,1):tube([(s*.08,0,.06,.04),(s*.12,.05,.16,.025),(s*.13,.08,.22,.003)],plm,'',6)
ball((0,-.08,.08),(.025,.025,.015),amb)
done('CrawlerCarapace')
# Mandible: a hooked fang.
tube([(0,0,.02,.03),(.04,.1,.02,.022),(-.01,.19,.015,.004)],fangm,'',8)
done('CrawlerMandible')
# Lamp Eye: a teal eye that keeps a faint light.
ball((0,0,.03),(.035,.035,.035),lamp)
ball((0,0,.0),(.045,.045,.012),plm)
done('LampEye')
# ---- The Iron Colossus's rewards (Phase X milestone 16, section 68) ----
ironm=mat('ColIron','4a4f55');steelm=mat('Hollowsteel','8a93a3');ember=mat('Ember','ff6a1a');heart=mat('Heart','ffb347');alloy=mat('Alloy','b7a4d8');sootm=mat('ColSoot','1d1a18')
# Colossus Core: the furnace sphere in its iron cage, still glowing.
ball((0,0,.16),(.14,.14,.14),ember)
for a in range(6):
    x,y=math.cos(a*math.pi/3)*.15,math.sin(a*math.pi/3)*.15
    tube([(x,y,.02,.015),(x*1.08,y*1.08,.16,.015),(x,y,.3,.015)],ironm,'',6)
tube([(0,0,.0,.17),(0,0,.03,.17)],ironm,'',12);tube([(0,0,.29,.12),(0,0,.32,.1)],ironm,'',12)
done('ColossusCore')
# Ancient Furnace Heart: a smaller ember-gold heart of slag wrapped in soot-black fins.
ball((0,0,.09),(.08,.07,.09),heart)
for a in range(5):
    x,y=math.cos(a*1.2566)*.07,math.sin(a*1.2566)*.07
    tube([(x,y,.02,.02),(x*1.5,y*1.5,.1,.012),(x,y,.17,.004)],sootm,'',5)
done('FurnaceHeart')
# Hollowsteel Plate: a broad curved plate, pale steel, rivets round the edge.
ball((0,0,.03),(.26,.18,.03),steelm)
for a in range(8):ball((math.cos(a*.785)*.22,math.sin(a*.785)*.15,.055),(.015,.015,.01),ironm)
done('HollowsteelPlate')
# Mechanical Joint Fragment: a toothed gear with a broken axle.
tube([(0,0,.0,.12),(0,0,.04,.12)],ironm,'',16)
for a in range(12):
    x,y=math.cos(a*math.pi/6),math.sin(a*math.pi/6)
    ball((x*.13,y*.13,.02),(.022,.022,.02),ironm)
tube([(0,0,.04,.03),(.01,0,.14,.025),(.03,.01,.17,.012)],steelm,'',8)
done('JointFragment')
# Emberstone Cluster: dark stone with glowing ember crystals pushing through.
ball((0,0,.04),(.11,.09,.05),sootm)
for dx,dy,h in [(0,0,.14),(.04,.03,.1),(-.05,.02,.09),(.02,-.05,.08)]:
    tube([(dx,dy,.04,.025),(dx*1.2,dy*1.2,.04+h,.002)],ember,'',6)
done('EmberstoneCluster')
# Resonant Alloy: a violet-sheened ingot.
ball((0,0,.03),(.12,.05,.03),alloy)
ball((0,0,.055),(.1,.04,.012),alloy)
done('ResonantAlloy')
b.ops.object.select_all(action='DESELECT')
for o in models:o.select_set(True)
b.ops.wm.save_as_mainfile(filepath=os.path.join(out,'CreatureSpoils.blend'))
b.ops.export_scene.fbx(filepath=os.path.join(out,'CreatureSpoils.fbx'),use_selection=True,object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
print('Spoils:',[o.name for o in models])
