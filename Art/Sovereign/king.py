# The Last Sovereign of Kista. Builds him (rig.py), solves every clip (pose.py) and looks at, measures or exports the result.
#   blender -b --python king.py -- numbers [Clip ...]                 what every joint is asked to do, without the meshes
#   blender -b --python king.py -- sheet <folder> [Clip ...]          contact sheets to look at (options below)
#   blender -b --python king.py -- clash <folder> [Clip ...]          the clipping audit over every movement
#   blender -b --python king.py -- blade [Clip ...]                   every frame: does his own sword pass through him
#   blender -b --python king.py -- export <Assets/Resources/Kista>
# Every clip is authored in seconds. Each strike's mark holds when its blade is live: the game reads the same table.
import bpy,sys,os,math,json,time
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));sys.dont_write_bytecode=True
from mathutils import Vector as V
import rig,pose
from moves import CLIPS
argv=sys.argv[sys.argv.index('--')+1:]
opts={a.split('=')[0]:a.split('=')[1] for a in argv if '=' in a};argv=[a for a in argv if '=' not in a]
if argv[0] in('numbers','turn'):
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    arm=rig.armature()
else:arm=rig.build(skip=() if argv[0]=='export' else ('edge','socket','ember'))
king=pose.King(arm);king.why=opts.get('why')=='1'

def tris():
    for o in bpy.data.objects:
        if o.type=='MESH':o.data.calc_loop_triangles();print('MESH',o.name,len(o.data.loop_triangles),[m.name for m in o.data.materials])
def solve(names=None):
    for n,c in CLIPS.items():
        if names and n not in names:continue
        sol,T=king.run(n,c['keys'],loop=c.get('loop',False),travel=c.get('travel'),wind=c.get('wind',0),cape=argv[0] not in('numbers','turn'));yield n,c,sol,T
def bake(names=None):
    out={}
    for n,c,sol,T in solve(names):out[n]=king.bake(n,sol)
    print('\n'.join(king.report));return out

TINT=dict(Steel=(.50,.52,.55),Dark=(.30,.31,.33),Gold=(.70,.62,.42),Mail=(.24,.25,.26),Leather=(.20,.17,.15),Cloth=(.38,.12,.13),Visor=(.03,.03,.04),Gem=(.25,.45,.85),Gaze=(.5,.85,1),Blade=(.66,.68,.72),Lining=(.22,.10,.10),Fracture=(.7,.7,.7),Fire=(.3,.6,1))
def stage(W,H,gray=False):
    s=bpy.context.scene;s.render.engine='BLENDER_WORKBENCH';sh=s.display.shading;sh.light='STUDIO';sh.color_type='MATERIAL';sh.show_cavity=True;sh.cavity_type='BOTH';sh.show_shadows=True;sh.shadow_intensity=.3;s.display.render_aa='8'
    for m in bpy.data.materials:
        if m.name.startswith('Royal '):c=TINT[m.name[6:]];m.diffuse_color=(*((.5,.5,.5) if gray and m.name[6:] not in('Visor','Gaze') else c),1)
    def solid(kind,name,loc,scale,col):
        getattr(bpy.ops.mesh,'primitive_%s_add'%kind)(location=loc);o=bpy.context.object;o.scale=scale;o.name=name;m=bpy.data.materials.new(name);m.diffuse_color=(*col,1);o.data.materials.append(m);return o
    solid('cube','floor',(0,0,-.05),(9,9,.05),(.3,.3,.32));man=solid('cylinder','player',(0,-2.6,.9),(.3,.3,.9),(.2,.7,.3))
    seat=[solid('cube','seat',(0,1.07,.7),(1.5,1,.7),(.35,.33,.3)),solid('cube','back',(0,2.2,2.4),(1.5,.15,2.4),(.35,.33,.3))]
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));s.collection.objects.link(cam);s.camera=cam;s.render.resolution_x=W;s.render.resolution_y=H;s.render.film_transparent=False;cam.data.type='ORTHO'
    return cam,man,seat
# name -> (from where, at what, metres across)
VIEWS=dict(quarter=((-9,-12,6),(0,-.6,2.6),9.2),side=((-16,-.6,2.6),(0,-.6,2.6),9.2),left=((16,-.6,2.6),(0,-.6,2.6),9.2),front=((0,-16,3.4),(0,0,2.7),7.6),back=((3,14,4.5),(0,0,2.7),7.6),top=((0,-.6,20),(0,-.6,0),9.2),other=((9,-12,6),(0,-.6,2.6),9.2),
 upper=((-5,-12,6.5),(0,-.4,3.9),4.6),upperleft=((5,-12,6.5),(0,-.4,3.9),4.6),upperback=((-5,12,6.5),(0,0,3.9),4.6),low=((-6,-12,3),(0,-.3,1.4),4.6),lowleft=((7,-11,3),(0,-.3,1.4),4.6))
def sheet(folder,names):
    """options: views=quarter,side  cells=8  w=300 h=330  at=.2,.5 (seconds)  gray=1"""
    import numpy as np
    os.makedirs(folder,exist_ok=True);W,H=int(opts.get('w',300)),int(opts.get('h',330));cam,man,seat=stage(W,H,opts.get('gray')=='1');s=bpy.context.scene;heap=[];stack=int(opts.get('stack',0));views=opts.get('views','quarter,side').split(',')
    for n,c,sol,T in solve(names):
        cells=int(opts.get('cells',c.get('cells',10)));last=len(sol)-1;king.last={}
        for x in seat:x.hide_render=not c.get('seat')
        man.hide_render=bool(c.get('seat')) or opts.get('man')=='0'
        at=[float(x) for x in opts['at'].split(',')] if 'at' in opts else [i/(cells-1)*T for i in range(cells)];rows=[[] for _ in views]
        for t in at:
            king.show(*sol[min(last,round(t*45))]);bpy.context.view_layer.update()
            for r,v in enumerate(views):
                # A view may follow a bone: HandR@quarter*1.2 looks at his right hand from the quarter, 1.2 m across.
                bone,v_=v.split('@') if '@' in v else (None,v);v_,z=(v_.split('*')+[0])[:2];e,a,k=VIEWS[v_];e,a=V(e),V(a);k=float(z) or k
                if bone:to=arm.pose.bones[bone].matrix.translation;e=e-a+to;a=to.copy()
                cam.location=e;cam.rotation_euler=(a-e).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=k
                s.render.filepath=folder+'/_c.png';bpy.ops.render.render(write_still=True);im=bpy.data.images.load(folder+'/_c.png');q=np.array(im.pixels[:]).reshape(H,W,4);bpy.data.images.remove(im);q[:,:2]=(1,1,1,1);rows[r].append(q)
        per=int(opts.get('per',len(at)));bands=[]
        for i in range(0,len(at),per):
            for r in rows:
                x=r[i:i+per];x=x+[np.ones_like(x[0])]*(per-len(x));bands.append(np.concatenate(x,1))
        big=np.concatenate(bands[::-1],0)
        if stack:
            heap.append((n,big))
            if len(heap)<stack and n!=(names or list(CLIPS))[-1]:continue
            print('STACK','_'.join(x[0] for x in heap));n='stack_%s'%heap[0][0];big=np.concatenate([x[1] for x in heap[::-1]],0);heap=[]
        im=bpy.data.images.new(n,big.shape[1],big.shape[0]);im.pixels=big.ravel().tolist();im.filepath_raw=folder+'/'+n+'.png';im.file_format='PNG';im.save()
    print('\n'.join(king.report))
    if os.path.exists(folder+'/_c.png'):os.remove(folder+'/_c.png')

if argv[0]=='numbers':
    t=time.time()
    for _ in solve(argv[1:] or None):pass
    print('\n'.join(king.report));print('SECONDS',round(time.time()-t,1))
elif argv[0]=='turn':
    # Between his strikes the grip may turn in his hand a little: how far, key by key, so the wrist can follow. Prints the table kept in moves.py.
    import numpy as np
    for n in argv[1:]:
        c=CLIPS[n];ks=[list(k) for k in c['keys']];T=ks[-1][0];a,b=(c['mark'][0]-.01,c['mark'][0]+c['mark'][1]+.01) if 'mark' in c else (9,9)
        for k in ks:k[1]=dict(k[1],roll=0)
        def cost(only=None):
            king.run(n,[tuple(k) for k in ks],travel=c.get('travel'),cape=False);x=np.clip(king.cost['R']-1.5,0,None);return float(x.sum()+.25*np.clip(king.cost['L']-1.5,0,None).sum()+sum((k[1]['roll']/30)**2 for k in ks)*.4),x
        best,x=cost();first=best
        for turn in range(2):
            for i,k in enumerate(ks[1:-1],1):
                if a<=k[0]<=b:continue
                lo,hi=ks[i-1][0],ks[i+1][0]
                if x[round(lo*45):round(hi*45)+1].max()<.8 and not k[1]['roll']:continue
                for r in(-50,-38,-26,-14,0,14,26,38,50):
                    if r==k[1]['roll']:continue
                    old=k[1]['roll'];k[1]['roll']=r;v,y=cost()
                    if v<best-.05:best,x=v,y
                    else:k[1]['roll']=old
        print("TURN '%s':{%s},  # %.0f -> %.0f, worst %.1f"%(n,','.join('%d:%d'%(i,k[1]['roll']) for i,k in enumerate(ks) if k[1]['roll']),first,best,x.max()+1.5),flush=True)
elif argv[0]=='sheet':tris();sheet(argv[1],argv[2:] or None)
elif argv[0]=='spots':
    # Close looks at single moments: spots <file.png> Clip@seconds:Bone@view*metres ...   options: w= h= cols=
    import numpy as np
    W,H=int(opts.get('w',420)),int(opts.get('h',420));cam,man,seat=stage(W,H,opts.get('gray')=='1');s=bpy.context.scene;man.hide_render=True;done={};want=[]
    for a in argv[2:]:
        c,r=a.split(':');n,t=c.split('@');b,v=r.split('@');v,z=(v.split('*')+['1.4'])[:2];want.append((n,float(t),b,v,float(z)))
    for n,c,sol,T in solve(sorted({x[0] for x in want})):
        king.last={}
        for x in seat:x.hide_render=not c.get('seat')
        for i,(n_,t,b,v,z) in enumerate(want):
            if n_!=n:continue
            king.show(*sol[min(len(sol)-1,round(t*45))]);bpy.context.view_layer.update();e,a,_=VIEWS[v];to=arm.pose.bones[b].matrix.translation.copy();e=V(e)-V(a)+to
            cam.location=e;cam.rotation_euler=(to-e).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=z;f=argv[1]+'_c.png';s.render.filepath=f;bpy.ops.render.render(write_still=True)
            im=bpy.data.images.load(f);q=np.array(im.pixels[:]).reshape(H,W,4);bpy.data.images.remove(im);q[:,:2]=1;q[:2]=1;done[i]=q;os.remove(f)
    k=int(opts.get('cols',4));cells=[done[i] for i in range(len(want))];cells+=[np.ones((H,W,4))]*(-len(cells)%k);big=np.concatenate([np.concatenate(cells[i:i+k],1) for i in range(0,len(cells),k)][::-1],0)
    im=bpy.data.images.new('spots',big.shape[1],big.shape[0]);im.pixels=big.ravel().tolist();im.filepath_raw=argv[1];im.file_format='PNG';im.save()
elif argv[0]=='clash':
    import clash;a,b=[int(x) for x in opts.get('part','0/1').split('/')];clash.moves(argv[1],king,solve(argv[2:] or list(CLIPS)[a::b]),float(opts.get('every',.25)))
elif argv[0]=='blade':
    import clash;clash.blade(king,solve(argv[1:] or None))
elif argv[0]=='export':
    import export;export.run(arm,king,bake,argv[1])
