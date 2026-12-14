# Hollowdeep shell kit, first draft. Same slot names, footprints and pivots as the Kista kit
# (sizes in PHASE_X_ASSET_MANIFEST.md) so one builder serves both biomes.
# Run from the project root:  blender -b -P Art/PhaseX/Hollowdeep/kit.py
# Writes Hollowdeep.blend, Hollowdeep.fbx and Kit.png beside this file. Nothing is written into Assets.
import os,random
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../../PhaseIII/forge.py')).read(),'forge','exec'))
random.seed(4411)
R=random.uniform
rock=mat('Shale','4a4640')
seam=mat('Gritstone','6b6257')
pale=mat('Rubble','8a8072')
dark=mat('Soot','26231f')
timber=mat('Pitprop','6e4a2a')
old=mat('Greywood','584c3e')
iron=mat('Wrought','3b3d42')
ore=mat('Copper','b5673a')
lamp=mat('LampGlow','ffb04a')
models=[]
def box(x,y,z,w,d,h,m,tilt=0,rot=0):
    q=Q((0,0,1),rot)@Q((0,1,0),tilt)
    verts=[V((x,y,z))+q@V((a*w*.5,b*d*.5,c*h*.5)) for c in (-1,1) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Cut',verts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m)
def lathe(x,y,path,m,n=10):
    tube([(x,y,z,r) for z,r in path],m,'',n)
def done(label,bevel=.023):
    o=join();parts.clear();o.name=label;o.data.name=label
    if bevel:
        mod=o.modifiers.new('Hewn','BEVEL');mod.width=bevel;mod.segments=1;mod.use_clamp_overlap=False
    b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.uv.cube_project(cube_size=2)
    b.ops.object.mode_set(mode='OBJECT')
    o.location=(len(models)%6*7,len(models)//6*8,0);models.append(o)
# Tunnel lining, 4 x 5 x 0.84: a rock face in irregular courses behind a timber frame.
# Court: shallow works. Vault: deeper, darker rock. Moss: the same face carrying a copper seam.
for label,m,vein in [('Court',seam,None),('Vault',rock,None),('Moss',rock,ore)]:
    box(0,0,2.5,4,.44,5,dark)
    for j in range(7):
        z0=j*5/7;x=-2.0
        while x<2-.01:
            w=min(R(.55,1.25),2-x)
            if 2-(x+w)<.3:w=2-x
            pick=vein if vein and abs(j-3)<=1 and random.random()<.55 else random.choice([m,m,m,pale if m==seam else seam])
            box(x+w/2,0,z0+5/14,w-.02,R(.5,.74),5/7-.02,pick,0,R(-.03,.03))
            x+=w
    for s in (-1,1):box(s*1.82,-.3,2.5,.26,.24,5,timber)
    box(0,-.3,4.86,4,.24,.28,timber)
    box(0,-.3,.12,4,.2,.24,old)
    done(label)
# Floors, 4 x 0.25 x 4, top face at y 0. Flags: packed stone with sleeper timbers. Crypt: iron-shod plank deck.
for j in range(4):
    for i in range(4):box(i-1.5,j-1.5,-.125,1,1,.25,random.choice([seam,seam,rock,pale]))
for i in (-1,1):box(0,i*1,-.11,4,.22,.24,old)
done('Flags',.012)
for i in range(8):box(0,(i-3.5)*.5,-.125,4,.49,.25,random.choice([old,old,timber]))
for i in (-1,1):box(i*1.5,0,-.115,.16,4,.25,iron)
done('Crypt',.012)
# Door frames, 5.67 x 6.27 x 1.0 with a 4 m clear opening. Rib: a timber set. Crown: the same in riveted iron.
for label,post,cap in [('Rib',timber,old),('Crown',iron,ore)]:
    for s in (-1,1):
        box(s*2.4,0,2.75,.62,.84,5.5,post)
        box(s*2.4,0,.16,.86,1,.32,cap)
        box(s*1.72,0,4.75,.3,.6,1.9,post,s*.72)
    box(0,0,5.9,5.67,1,.74,post)
    for s in (-1,0,1):box(s*1.9,0,5.9,.2,1.02,.8,cap)
    done(label)
# Props, 1.75 x 6 x 1.75 and its broken stump: a banded timber post on a stone pad.
for name1,height in [('Pier',6),('Ruin',2.35)]:
    box(0,0,.18,1.75,1.75,.36,seam)
    box(0,0,height/2+.18,.62,.62,height-.36,timber)
    for z in [.7,height-.7]:box(0,0,z,.7,.7,.14,iron)
    if height>3:
        box(0,0,height-.14,1.75,1.75,.28,old)
        for s in (-1,1):box(s*.52,0,height-.8,.2,.5,1.3,timber,s*.75)
    else:box(.1,0,height-.1,.7,.66,.3,old,.35)
    done(name1,.014)
# Gate leaf and frontier seal, 4 x 5.5 x 0.6: plank gate with iron straps.
for i in range(10):box((i-4.5)*.4,0,2.75,.39,.3,5.5,random.choice([timber,old]))
for i in range(4):box(0,0,.5+i*1.5,4,.42,.2,iron)
for s in (-1,1):box(s*1.6,0,2.75,.14,.6,5.5,iron)
box(0,-.2,2.6,.5,.2,.5,ore,.7854)
done('Seal')
# Fallen rock.
for i in range(8):
    x,y=R(-1,1),R(-.6,.6);h=R(.3,1.4)
    lathe(x,y,[(-.35,h*.62),(.3*h,h*.6),(.78*h,h*.42),(h,h*.2)],random.choice([rock,seam,pale]),5)
done('Talus',0)
# Miner's lamp on a short iron stand, in the fire-cup slot (1.32 x 1.75 x 1.32).
lathe(0,0,[(0,.5),(.1,.5),(.16,.12),(1.05,.09),(1.12,.3),(1.18,.3)],iron,8)
lathe(0,0,[(1.18,.24),(1.52,.24)],lamp,8)
lathe(0,0,[(1.52,.32),(1.6,.3),(1.72,.06),(1.75,.06)],iron,8)
for i in range(4):
    a=i*pi/2+pi/4;box(.25*cos(a),.25*sin(a),1.35,.04,.04,.36,iron)
done('FireCup',.008)
b.ops.object.select_all(action='SELECT')
b.ops.wm.save_as_mainfile(filepath=here+'/Hollowdeep.blend')
b.ops.export_scene.fbx(filepath=here+'/Hollowdeep.fbx',object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
print('X kit pieces',len(models),[(o.name,[round(v,2) for v in o.dimensions],len(o.data.polygons)) for o in models])
cam=b.data.cameras.new('Review');cam.type='ORTHO';cam.ortho_scale=44
obj=b.data.objects.new('Review',cam);sc.collection.objects.link(obj);sc.camera=obj
obj.location=(19,-50,42);obj.rotation_euler=(V((17,6,1))-obj.location).to_track_quat('-Z','Y').to_euler()
sc.render.resolution_x=1300;sc.render.resolution_y=820;sc.render.filepath=here+'/Kit.png'
b.ops.render.render(write_still=True)
