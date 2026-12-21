# The Last Sovereign of Kista. Builds the derived rig (rig.py), authors every clip (pose.py) and exports.
#   blender -b DUNGEON_Forsaken_King.blend --python king.py -- sheet <folder> [Clip ...]   contact sheets to look at
#   blender -b DUNGEON_Forsaken_King.blend --python king.py -- export <Assets/Resources/Kista>
# Every clip is authored in seconds. MARKS holds, for each strike, when its blade is live: the game reads the same table.
import bpy,sys,os,math,json
from math import sin,cos,pi
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from mathutils import Vector as V
import rig,pose
from moves import CLIPS

argv=sys.argv[sys.argv.index('--')+1:]
arm=rig.build()
king=pose.King(arm)

def tris():
    for o in bpy.data.objects:
        if o.type=='MESH':o.data.calc_loop_triangles();print('MESH',o.name,len(o.data.loop_triangles),[m.name for m in o.data.materials])

def bake(names=None):
    out={}
    for n,c in CLIPS.items():
        if names and n not in names:continue
        king.last={}
        act,sol=king.bake(n,c['keys'],loop=c.get('loop',False),travel=c.get('travel'),wind=c.get('wind',0))
        act.name=n;out[n]=act
    print('\n'.join(king.report))
    return out

def sheet(folder,names):
    import numpy as np
    os.makedirs(folder,exist_ok=True)
    acts=bake(names)
    s=bpy.context.scene
    s.render.engine='BLENDER_WORKBENCH';sh=s.display.shading
    sh.light='STUDIO';sh.color_type='MATERIAL';sh.show_cavity=True;sh.show_shadows=False
    look={'08':(.02,.02,.03),'16':(.3,.7,1),'14':(.1,.3,.8),'15':(.2,.5,1),'11':(.4,.03,.05),'Frayed':(.4,.2,.1),'05':(.6,.4,.12),'17':(.75,.78,.85)}
    for m in bpy.data.materials:
        for k,c in look.items():
            if m.name.startswith(k):m.diffuse_color=(*c,1)
        if m.name[:2] in('01','02'):m.diffuse_color=(.2,.23,.3,1)
    for n in('Socket','Ember','Edge'):bpy.data.objects[n].hide_render=True
    def solid(kind,name,loc,scale,col):
        getattr(bpy.ops.mesh,'primitive_%s_add'%kind)(location=loc);o=bpy.context.object;o.scale=scale;o.name=name
        m=bpy.data.materials.new(name);m.diffuse_color=(*col,1);o.data.materials.append(m);return o
    solid('cube','floor',(0,0,-.05),(7,7,.05),(.3,.3,.32))
    man=solid('cylinder','player',(0,-2.6,.9),(.3,.3,.9),(.2,.7,.3))
    seat=[solid('cube','seat',(0,1.07,.7),(1.5,1,.7),(.35,.33,.3)),solid('cube','back',(0,2.2,2.4),(1.5,.15,2.4),(.35,.33,.3))]
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));s.collection.objects.link(cam);s.camera=cam
    W,H=300,330;s.render.resolution_x=W;s.render.resolution_y=H;s.render.film_transparent=False
    cam.data.type='ORTHO';cam.data.ortho_scale=9.2
    views=[(V((-9,-12,6)),V((0,-.6,2.6))),(V((-16,-.6,2.6)),V((0,-.6,2.6))),(V((0,-.6,20)),V((0,-.6,0)))]
    for n,act in acts.items():
        arm.animation_data.action=act
        c=CLIPS[n];last=int(act.frame_range[1]);cells=c.get('cells',10)
        for x in seat:x.hide_render=not c.get('seat')
        man.hide_render=bool(c.get('seat'))
        rows=[]
        for eye,at in views[:c.get('views',2)]:
            cam.location=eye;cam.rotation_euler=(at-eye).to_track_quat('-Z','Y').to_euler()
            row=[]
            for i in range(cells):
                t=c['at'][i] if 'at' in c else i/(cells-1)*(last-1)/45
                s.frame_set(1+round(t*45))
                s.render.filepath=folder+'/_c.png';bpy.ops.render.render(write_still=True)
                im=bpy.data.images.load(folder+'/_c.png');a=np.array(im.pixels[:]).reshape(H,W,4);bpy.data.images.remove(im)
                a[:,:2]=(1,1,1,1);row.append(a)
            rows.append(np.concatenate(row,1))
        big=np.concatenate(rows[::-1],0)
        im=bpy.data.images.new(n,big.shape[1],big.shape[0]);im.pixels=big.ravel().tolist();im.filepath_raw=folder+'/'+n+'.png';im.file_format='PNG';im.save()
    if os.path.exists(folder+'/_c.png'):os.remove(folder+'/_c.png')

if argv[0]=='sheet':tris();sheet(argv[1],argv[2:] or None)
elif argv[0]=='export':
    import export;export.run(arm,king,bake,argv[1])
